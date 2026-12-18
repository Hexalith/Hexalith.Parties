"""Focused runner failure/deadline tests; never contact Docker or expose credentials."""
import argparse
import importlib.util
import io
import json
import os
import pathlib
import subprocess
import sys
import tempfile
import time
import unittest
from contextlib import redirect_stdout
from unittest.mock import Mock, patch

SPEC = importlib.util.spec_from_file_location("inventory_runtime", pathlib.Path(__file__).with_name("inventory-runtime.py"))
RUNNER = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(RUNNER)


class InventoryRuntimeTests(unittest.TestCase):
    def invoke(self, qualify, finalize=lambda *args: True, *, previous_sdk_log=None):
        with tempfile.TemporaryDirectory() as directory:
            output = io.StringIO()
            if previous_sdk_log is not None:
                (pathlib.Path(directory) / RUNNER.SDK_LOG).write_text(previous_sdk_log)
            def cleanup(args, receipt, owned):
                try:
                    return finalize(args, receipt, owned)
                finally:
                    owned["temporary"].cleanup()
            with patch.object(RUNNER, "qualify", qualify), patch.object(RUNNER, "finalize", cleanup), redirect_stdout(output):
                code = RUNNER.main(["--workspace", directory, "--output-directory", directory, "--configuration", "Release"])
            receipt = json.loads((pathlib.Path(directory) / "inventory-runtime.json").read_text())
            self.assertNotIn("private-password", output.getvalue())
            return code, receipt

    def test_nonzero_csharp_exit_is_preserved_after_receipt_and_cleanup(self):
        cleaned = []
        def qualify(args, receipt, owned):
            with patch.object(RUNNER, "run_owned", return_value=subprocess.CompletedProcess([], 7)) as command:
                try:
                    RUNNER.execute_tests(args, pathlib.Path("private.json"), receipt, username="", password="", token="")
                finally:
                    self.assertEqual(command.call_args.args[0][1],
                                     "tests/Hexalith.Parties.Runtime.IntegrationTests/bin/Release/net11.0/"
                                     "Hexalith.Parties.Runtime.IntegrationTests.dll")
                    self.assertEqual(command.call_args.args[0][2:], ["-method", RUNNER.SDK_TEST_METHOD, "-failSkips"])
        code, receipt = self.invoke(qualify, lambda *args: cleaned.append(True) or True)
        self.assertEqual((code, receipt["sdkHealthTestExitCode"], receipt["status"]), (7, 7, "failed"))
        self.assertTrue(cleaned)

    def test_acl_provisioning_uses_stdin_and_configs_use_secret_references(self):
        username, password = "fixture-test-user", "fixture-test-value"
        with patch.object(RUNNER, "run_owned", return_value=subprocess.CompletedProcess([], 0, "OK\n")) as run:
            RUNNER.set_acl("test-container", username, "on", ">" + password, timeout=1)
        self.assertNotIn(username, " ".join(run.call_args.args[0]))
        self.assertNotIn(password, " ".join(run.call_args.args[0]))
        self.assertEqual(run.call_args.kwargs["input"], f"ACL SETUSER {username} on >{password}\n")
        with tempfile.TemporaryDirectory() as directory:
            components = pathlib.Path(directory) / "components"
            RUNNER.write_components(components, 12345)
            secrets = (components / "secrets.yaml").read_text()
            state = (components / "state.yaml").read_text()
        self.assertIn("type: secretstores.local.env", secrets)
        self.assertEqual(RUNNER.FIXTURE_ENV_PREFIX, "PARTIES_INVENTORY_FIXTURE_")
        self.assertIn('name: prefix\n    value: "PARTIES_INVENTORY_FIXTURE_"', secrets)
        self.assertIn("secretStore: inventory-fixture-secrets", state)
        self.assertIn("secretKeyRef:\n      name: REDIS_USERNAME", state)
        self.assertIn("secretKeyRef:\n      name: REDIS_PASSWORD", state)
        self.assertNotIn(username, secrets + state)
        self.assertNotIn(password, secrets + state)

    def test_run_owned_delivers_input_to_real_child(self):
        message = "fixture stdin\n"
        result = RUNNER.run_owned(
            [sys.executable, "-c", "import sys; sys.stdout.write(sys.stdin.read())"],
            input=message, text=True, stdout=subprocess.PIPE,
        )
        self.assertEqual(result.stdout, message)
        with self.assertRaisesRegex(ValueError, "requires a pipe"):
            RUNNER.run_owned([sys.executable], input=message, stdin=subprocess.DEVNULL)

    def test_acl_rejects_non_ok_and_invalid_fields(self):
        with patch.object(RUNNER, "run_owned", return_value=subprocess.CompletedProcess([], 0, "ERR\n")) as run:
            with self.assertRaises(RUNNER.CommandFailure):
                RUNNER.set_acl("test-container", "fixture-user", "on", timeout=1)
            run.reset_mock()
            for field in ("", "two words", "line\nbreak", 'double"quote', "single'quote", "back\\slash", "nul\0byte"):
                with self.subTest(field=field), self.assertRaises(ValueError):
                    RUNNER.set_acl("test-container", "fixture-user", field, timeout=1)
            run.assert_not_called()

    def test_qualify_rejects_missing_invalid_or_non_loopback_bindings(self):
        for ports in (None, {}, {"6379/tcp": None}, {"6379/tcp": []},
                      {"6379/tcp": [{"HostIp": "0.0.0.0", "HostPort": "12345"}]},
                      {"6379/tcp": [{"HostIp": "127.0.0.1"}]}):
            with self.subTest(ports=ports):
                inspect = json.dumps([{"NetworkSettings": {"Ports": ports}}])
                with patch.object(RUNNER, "run", side_effect=[Mock(stdout="container"), Mock(stdout=inspect)]):
                    with patch.object(RUNNER, "set_acl") as acl:
                        code, receipt = self.invoke(RUNNER.qualify)
                self.assertEqual((code, receipt["failureType"], receipt["loopbackRedisBinding"]),
                                 (1, "CommandFailure", False))
                acl.assert_not_called()

    def test_qualify_isolates_credentials_and_requires_acl_repair(self):
        run_qualification = RUNNER.qualify
        for repaired in (False, True):
            with self.subTest(repaired=repaired):
                def qualify(args, receipt, owned):
                    inspect = json.dumps([{"NetworkSettings": {"Ports": {
                        "6379/tcp": [{"HostIp": "127.0.0.1", "HostPort": "12345"}],
                    }}}])
                    def run(*command, **kwargs):
                        if command[-1] == "LIST":
                            return Mock(stdout="user=" + acl.call_args.args[1])
                        return Mock(stdout=responses[command[-1]])
                    responses = {"no": "container", owned["name"]: inspect, "ping": "PONG", "*parties:memory-*": "",
                                 "--version": "daprd fixture", "server": "redis_version:fixture\n"}

                    def execute(command, *, env, **kwargs):
                        config = pathlib.Path(env["PARTIES_MEMORIES_INVENTORY_ACL_CONFIG"]).read_text()
                        components = pathlib.Path(env["PARTIES_MEMORIES_INVENTORY_ACL_CONFIG"]).parent / "components"
                        written = config + (components / "secrets.yaml").read_text() + (components / "state.yaml").read_text()
                        for credential in (acl.call_args.args[1], "fixture-password", "fixture-token"):
                            self.assertNotIn(credential, written)
                        self.assertNotIn("daprApiToken", config)
                        self.assertNotIn("fixture-token", config)
                        self.assertEqual(env["PARTIES_MEMORIES_INVENTORY_DAPR_API_TOKEN"], "fixture-token")
                        self.assertNotIn("fixture-password", env.values())
                        if repaired:
                            receipt["inventoryPrefixGrantApplied"] = True
                        return subprocess.CompletedProcess(command, 0, "fixture-password fixture-token")

                    connection = Mock()
                    connection.getresponse.return_value.status = 204
                    with (
                        patch.object(RUNNER, "run", side_effect=run),
                        patch.object(RUNNER, "set_acl") as acl,
                        patch.object(RUNNER.secrets, "token_urlsafe", side_effect=["fixture-password", "fixture-token"]),
                        patch.dict(os.environ, {RUNNER.FIXTURE_ENV_PREFIX + "INHERITED": "parent-value"}),
                        patch.object(RUNNER.subprocess, "Popen") as dapr,
                        patch.object(RUNNER.http.client, "HTTPConnection", return_value=connection) as readiness,
                        patch.object(RUNNER.http.server, "ThreadingHTTPServer", return_value=Mock(server_port=12346)),
                        patch.object(RUNNER, "port", side_effect=[12347, 12348, 12349]),
                        patch.object(RUNNER.threading, "Thread"),
                        patch.object(RUNNER, "run_owned", side_effect=execute),
                    ):
                        args.daprd = pathlib.Path("daprd")
                        try:
                            run_qualification(args, receipt, owned)
                        finally:
                            dapr_env = dapr.call_args.kwargs["env"]
                            self.assertNotIn(RUNNER.FIXTURE_ENV_PREFIX + "INHERITED", dapr_env)
                            self.assertEqual(dapr_env[RUNNER.FIXTURE_ENV_PREFIX + "REDIS_USERNAME"], acl.call_args.args[1])
                            self.assertEqual(dapr_env[RUNNER.FIXTURE_ENV_PREFIX + "REDIS_PASSWORD"], "fixture-password")
                            self.assertEqual(dapr_env["DAPR_API_TOKEN"], "fixture-token")
                            readiness.assert_called_once_with("127.0.0.1", 12347, timeout=.5)
                            connection.request.assert_called_once_with(
                                "GET", "/v1.0/healthz/outbound", headers={"dapr-api-token": "fixture-token"})
                            connection.close.assert_called_once()
                            self.assertEqual((args.output_directory / "inventory-runtime-tests.log").read_text(),
                                             "[redacted] [redacted]")
                code, receipt = self.invoke(qualify)
                if repaired:
                    self.assertEqual(code, 0)
                    self.assertTrue(receipt["allReservedSentinelsAbsent"])
                else:
                    self.assertEqual((code, receipt["failureType"]), (1, "CommandFailure"))

    def test_sdk_test_log_redacts_fixture_credentials(self):
        credentials = {"username": "", "password": "fixture-test-value", "token": "fixture-test-token"}
        def qualify(args, receipt, owned):
            output = subprocess.CompletedProcess([], 0, "diagnostic fixture-test-value fixture-test-token")
            with patch.object(RUNNER, "run_owned", return_value=output):
                RUNNER.execute_tests(args, pathlib.Path("private.json"), receipt, **credentials)
            log = (args.output_directory / "inventory-runtime-tests.log").read_text()
            self.assertEqual(log, "diagnostic [redacted] [redacted]")
        code, receipt = self.invoke(qualify)
        self.assertEqual((code, receipt["sdkHealthTestExitCode"]), (0, 0))

    def test_sdk_test_timeout_clears_previous_log_in_reused_directory(self):
        def qualify(args, receipt, owned):
            log = args.output_directory / "inventory-runtime-tests.log"
            log.write_text("previous SDK test passed")

            def timeout(command, **kwargs):
                self.assertEqual(log.read_text(), "")
                self.assertEqual(log.stat().st_mode & 0o777, 0o600)
                raise subprocess.TimeoutExpired(command, kwargs["timeout"], output="private-password")

            with patch.object(RUNNER, "run_owned", side_effect=timeout):
                try:
                    RUNNER.execute_tests(args, pathlib.Path("private.json"), receipt,
                                         username="", password="private-password", token="")
                finally:
                    self.assertEqual(log.read_text(), "")

        code, receipt = self.invoke(qualify)
        self.assertEqual((code, receipt["status"], receipt["failureType"]), (1, "failed", "TimeoutExpired"))

    def test_sdk_test_log_does_not_follow_symlink(self):
        def qualify(args, receipt, owned):
            target = args.output_directory / "other.log"
            target.write_text("unchanged")
            (args.output_directory / "inventory-runtime-tests.log").symlink_to(target)
            with patch.object(RUNNER, "run_owned") as execute:
                try:
                    RUNNER.execute_tests(args, pathlib.Path("private.json"), receipt, username="", password="", token="")
                finally:
                    execute.assert_not_called()
                    self.assertEqual(target.read_text(), "unchanged")
        code, receipt = self.invoke(qualify)
        self.assertEqual((code, receipt["failureType"]), (1, "OSError"))

    def test_exception_writes_sanitized_failure_and_cleanup_receipt(self):
        def qualify(args, receipt, owned):
            self.assertFalse((args.output_directory / RUNNER.SDK_LOG).exists())
            raise RuntimeError("private-password")
        def finalize(args, receipt, owned):
            receipt["ownedRedisRemoved"] = True
            owned["temporary"].cleanup()
            return True
        code, receipt = self.invoke(qualify, finalize, previous_sdk_log="previous SDK test passed")
        self.assertEqual(code, 1)
        self.assertTrue(receipt["ownedRedisRemoved"])
        self.assertEqual(receipt["failureType"], "RuntimeError")

    def test_cleanup_failure_turns_success_into_failure(self):
        code, receipt = self.invoke(lambda *args: None, lambda *args: False)
        self.assertEqual((code, receipt["status"]), (1, "failed"))

    def test_cleanup_exception_does_not_replace_primary_exit(self):
        def qualify(*args):
            raise RUNNER.CommandFailure(9)
        def finalize(*args):
            raise RuntimeError("private-password")
        code, receipt = self.invoke(qualify, finalize)
        self.assertEqual(code, 9)
        self.assertEqual(receipt["cleanupErrors"], ["RuntimeError"])

    def test_finalize_accepts_case_insensitive_object_absence(self):
        for diagnostic in ("error: no such object: owned-container", "Error: No such object: owned-container"):
            with self.subTest(diagnostic=diagnostic):
                receipt = {}
                results = [subprocess.CompletedProcess([], 0, "", ""),
                           subprocess.CompletedProcess([], 1, "", diagnostic)]
                with patch.object(RUNNER, "run", side_effect=results):
                    cleaned = RUNNER.finalize(argparse.Namespace(command_timeout=1), receipt, {"name": "owned-container"})
                self.assertTrue(cleaned)
                self.assertTrue(receipt["ownedRedisRemoved"])
                self.assertEqual(receipt["cleanupErrors"], [])

    def test_finalize_keeps_unrelated_inspect_errors_unverified(self):
        for code, diagnostic in ((1, "permission denied"), (1, "Cannot connect to the Docker daemon"),
                                 (1, "error: no such image: owned-container"), (1, None),
                                 (0, "error: no such object: owned-container")):
            with self.subTest(code=code, diagnostic=diagnostic):
                receipt = {}
                results = [subprocess.CompletedProcess([], 0, "", ""),
                           subprocess.CompletedProcess([], code, "", diagnostic)]
                with patch.object(RUNNER, "run", side_effect=results):
                    cleaned = RUNNER.finalize(argparse.Namespace(command_timeout=1), receipt, {"name": "owned-container"})
                self.assertFalse(cleaned)
                self.assertFalse(receipt["ownedRedisRemoved"])
                self.assertEqual(receipt["cleanupErrors"], ["ContainerCleanupUnverified"])

    def test_finalize_reports_private_config_removal_and_cleanup_failure(self):
        for fail_cleanup in (False, True):
            with self.subTest(fail_cleanup=fail_cleanup), tempfile.TemporaryDirectory() as directory:
                temporary = tempfile.TemporaryDirectory(dir=directory)
                config = pathlib.Path(temporary.name) / "private.json"
                config.touch()
                receipt = {}
                results = [Mock(returncode=0), Mock(returncode=1, stderr="no such object: owned")]
                cleanup = argparse.Namespace(
                    name=temporary.name, cleanup=Mock(side_effect=OSError) if fail_cleanup else temporary.cleanup)
                with patch.object(RUNNER, "run", side_effect=results):
                    cleaned = RUNNER.finalize(argparse.Namespace(command_timeout=1), receipt,
                                              {"name": "owned", "temporary": cleanup})
                self.assertEqual(cleaned, not fail_cleanup)
                self.assertEqual(receipt["privateConfigurationRemoved"], not fail_cleanup)
                self.assertEqual(receipt["cleanupErrors"], ["OSError"] if fail_cleanup else [])
                self.assertEqual(config.exists(), fail_cleanup)
                self.assertTrue(receipt["ownedRedisRemoved"])
                temporary.cleanup()

    @unittest.skipUnless(os.name == "posix", "Owned process groups require POSIX")
    def test_timeout_terminates_owned_child_group(self):
        with tempfile.TemporaryDirectory() as directory:
            pidfile = pathlib.Path(directory) / "child.pid"
            script = "import subprocess,time,pathlib,sys; p=subprocess.Popen([sys.executable,'-c','import time;time.sleep(60)']);pathlib.Path(sys.argv[1]).write_text(str(p.pid));time.sleep(60)"
            with self.assertRaises(subprocess.TimeoutExpired):
                RUNNER.run_owned([sys.executable, "-c", script, str(pidfile)], timeout=.3,
                                 stdout=subprocess.PIPE, stderr=subprocess.PIPE)
            child = int(pidfile.read_text())
            deadline = time.monotonic() + 2
            while time.monotonic() < deadline:
                stat = pathlib.Path(f"/proc/{child}/stat")
                if not stat.exists() or stat.read_text().split(") ", 1)[1].startswith("Z"):
                    break
                time.sleep(.05)
            else:
                self.fail("Owned child survived command deadline")


if __name__ == "__main__":
    unittest.main()
