"""Run the isolated SDK inventory ACL control and always publish sanitized results."""
import argparse
import http.client
import http.server
import json
import os
import pathlib
import secrets
import signal
import socket
import stat
import subprocess
import tempfile
import threading
import time
import uuid
from contextlib import closing


FIXTURE_ENV_PREFIX = "PARTIES_INVENTORY_FIXTURE_"
SDK_LOG = "inventory-runtime-tests.log"
SDK_TEST_ASSEMBLY = "Hexalith.Parties.Runtime.IntegrationTests"
SDK_TEST_METHOD = (
    "Hexalith.Parties.Tests.Search.PartyMemoryPersistenceRuntimeTests."
    "ActualSdkHealthDetectsInventoryPrefixAclDenialAndRepairInBothModes"
)


class CommandFailure(RuntimeError):
    """Keep command diagnostics and credentials out of the public receipt."""

    def __init__(self, code=1):
        super().__init__("Owned command failed")
        self.code = code if 0 < code < 126 else 1


def stop_group(process):
    """Bound teardown of the owned session, including descendants after parent exit."""
    try:
        os.killpg(process.pid, signal.SIGTERM)
    except ProcessLookupError:
        pass
    try:
        process.wait(timeout=5)
    except subprocess.TimeoutExpired:
        pass
    finally:
        try:
            os.killpg(process.pid, signal.SIGKILL)
        except ProcessLookupError:
            pass
        process.wait(timeout=5)


def run_owned(command, *, timeout=30, check=True, input=None, stdin=None, **kwargs):
    """Run each command in its own group with a deadline and unconditional teardown."""
    if input is not None:
        if stdin not in (None, subprocess.PIPE):
            raise ValueError("Command input requires a pipe")
        stdin = subprocess.PIPE
    with subprocess.Popen(command, start_new_session=True, stdin=stdin, **kwargs) as process:
        try:
            out, err = process.communicate(input=input, timeout=timeout)
            result = subprocess.CompletedProcess(command, process.returncode, out, err)
            if check and result.returncode:
                raise CommandFailure(result.returncode)
            return result
        finally:
            stop_group(process)


def run(*command, timeout=30, check=True):
    return run_owned(command, timeout=timeout, check=check, text=True,
                     stdout=subprocess.PIPE, stderr=subprocess.PIPE)


def port():
    with socket.socket() as listener:
        listener.bind(("127.0.0.1", 0))
        return listener.getsockname()[1]


def execute_tests(args, config, receipt, *, username, password, token):
    log = args.output_directory / SDK_LOG
    fd = os.open(log, os.O_WRONLY | os.O_CREAT | os.O_NOFOLLOW | os.O_NONBLOCK, 0o600)
    with os.fdopen(fd, "w") as handle:
        info = os.fstat(handle.fileno())
        if not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
            raise CommandFailure()
        os.fchmod(handle.fileno(), 0o600)
        handle.truncate(0)
        result = run_owned(
            ["dotnet", f"tests/{SDK_TEST_ASSEMBLY}/bin/{args.configuration}/net11.0/{SDK_TEST_ASSEMBLY}.dll",
             "-method", SDK_TEST_METHOD, "-failSkips"],
            timeout=args.test_timeout, check=False, cwd=str(args.workspace.resolve()),
            env=dict(os.environ, PARTIES_MEMORIES_INVENTORY_ACL_CONFIG=str(config),
                     PARTIES_MEMORIES_INVENTORY_DAPR_API_TOKEN=token),
            text=True, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
        output = result.stdout or ""
        for credential in (username, password, token):
            if credential:
                output = output.replace(credential, "[redacted]")
        handle.write(output)
    receipt["sdkHealthTestExitCode"] = result.returncode
    if result.returncode:
        raise CommandFailure(result.returncode)


def set_acl(name, username, *rules, timeout):
    """Send fixture-generated, whitespace-free ACL fields over stdin."""
    for field in (username, *rules):
        if not field or any(char.isspace() or char in "'\"\\\0" for char in field):
            raise ValueError("Invalid fixture ACL field")
    result = run_owned(
        ["docker", "exec", "-i", name, "redis-cli", "-e"],
        timeout=timeout, input=" ".join(("ACL", "SETUSER", username, *rules)) + "\n",
        text=True, stdout=subprocess.PIPE, stderr=subprocess.PIPE)
    if result.stdout.strip() != "OK":
        raise CommandFailure()


def write_components(directory, redis_port):
    directory.mkdir()
    (directory / "secrets.yaml").write_text(
        'apiVersion: dapr.io/v1alpha1\nkind: Component\nmetadata:\n  name: inventory-fixture-secrets\nspec:\n'
        '  type: secretstores.local.env\n  version: v1\n  metadata:\n'
        f'  - name: prefix\n    value: "{FIXTURE_ENV_PREFIX}"\n')
    (directory / "state.yaml").write_text(
        'apiVersion: dapr.io/v1alpha1\nkind: Component\nmetadata:\n  name: statestore\nspec:\n'
        '  type: state.redis\n  version: v1\n  metadata:\n'
        f'  - name: redisHost\n    value: "127.0.0.1:{redis_port}"\n'
        '  - name: redisUsername\n    secretKeyRef:\n      name: REDIS_USERNAME\n'
        '  - name: redisPassword\n    secretKeyRef:\n      name: REDIS_PASSWORD\n'
        '  - name: enableTLS\n    value: "false"\n'
        'auth:\n  secretStore: inventory-fixture-secrets\n')


def qualify(args, receipt, owned):
    name = owned["name"]
    username = "parties-probe-" + uuid.uuid4().hex[:8]
    command = lambda *parts: run(*parts, timeout=args.command_timeout).stdout.strip()
    command("docker", "run", "--rm", "-d", "--name", name, "-p", "127.0.0.1::6379",
            "redis:7.4-alpine", "redis-server", "--save", "", "--appendonly", "no")
    receipt["loopbackRedisBinding"] = False
    try:
        bindings = json.loads(command("docker", "inspect", name))[0]["NetworkSettings"]["Ports"]["6379/tcp"]
        if not isinstance(bindings, list) or len(bindings) != 1 or bindings[0]["HostIp"] != "127.0.0.1":
            raise CommandFailure()
        redis_port = int(bindings[0]["HostPort"])
    except (IndexError, KeyError, TypeError, ValueError):
        raise CommandFailure() from None
    if not 0 < redis_port < 65536:
        raise CommandFailure()
    receipt["loopbackRedisBinding"] = True
    deadline = time.monotonic() + 25
    while True:
        try:
            if run("docker", "exec", name, "redis-cli", "ping",
                   timeout=min(args.command_timeout, max(.1, deadline - time.monotonic()))).stdout.strip() == "PONG":
                break
        except (CommandFailure, subprocess.TimeoutExpired):
            pass
        if time.monotonic() >= deadline:
            raise TimeoutError("Redis readiness deadline")
        time.sleep(.1)
    password = secrets.token_urlsafe(32)
    set_acl(name, username, "on", "~*parties:memory-mapping:*", "+@all", ">" + password,
            timeout=args.command_timeout)
    directory = pathlib.Path(owned["temporary"].name)
    write_components(directory / "components", redis_port)
    http_port, grpc_port, internal_port = port(), port(), port()
    token = secrets.token_urlsafe(32)
    dapr_env = {key: value for key, value in os.environ.items() if not key.startswith(FIXTURE_ENV_PREFIX)}
    dapr_env.update({
        FIXTURE_ENV_PREFIX + "REDIS_USERNAME": username,
        FIXTURE_ENV_PREFIX + "REDIS_PASSWORD": password,
        "DAPR_API_TOKEN": token,
    })
    owned["process"] = subprocess.Popen(
        [str(args.daprd), "--app-id", name, "--dapr-http-port", str(http_port), "--dapr-grpc-port", str(grpc_port),
         "--dapr-listen-addresses", "127.0.0.1", "--dapr-internal-grpc-listen-address", "127.0.0.1",
         "--dapr-internal-grpc-port", str(internal_port), "--resources-path", str(directory / "components"), "--enable-metrics=false"],
        start_new_session=True, env=dapr_env, stdout=subprocess.DEVNULL, stderr=subprocess.STDOUT)
    deadline = time.monotonic() + 25
    while True:
        try:
            with closing(http.client.HTTPConnection("127.0.0.1", http_port, timeout=.5)) as connection:
                connection.request("GET", "/v1.0/healthz/outbound", headers={"dapr-api-token": token})
                if connection.getresponse().status == 204:
                    break
        except Exception:
            pass
        if owned["process"].poll() is not None or time.monotonic() >= deadline:
            raise TimeoutError("Dapr readiness deadline")
        time.sleep(.1)
    receipt["authenticatedNonDefaultAclUser"] = any(
        "user=" + username in line for line in command("docker", "exec", name, "redis-cli", "CLIENT", "LIST").splitlines())
    if not receipt["authenticatedNonDefaultAclUser"]:
        raise CommandFailure()

    class Repair(http.server.BaseHTTPRequestHandler):
        def do_GET(self):
            if self.path != "/grant-inventory":
                self.send_error(404)
                return
            try:
                set_acl(name, username, "~*parties:memory-ingestion:*", timeout=args.command_timeout)
                receipt["inventoryPrefixGrantApplied"] = True
                self.send_response(204)
                self.end_headers()
            except Exception:
                self.send_error(500)

        def log_message(self, *arguments):
            pass

    controller = http.server.ThreadingHTTPServer(("127.0.0.1", 0), Repair)
    controller.daemon_threads = True
    controller.block_on_close = False
    owned["controller"] = controller
    owned["thread"] = threading.Thread(target=controller.serve_forever, kwargs={"poll_interval": .1}, daemon=True)
    owned["thread"].start()
    config = directory / "private.json"
    config.write_text(json.dumps({"daprHttpEndpoint": f"http://127.0.0.1:{http_port}", "daprGrpcEndpoint": f"http://127.0.0.1:{grpc_port}",
                                 "stateStoreName": "statestore",
                                 "inventoryAclRepairEndpoint": f"http://127.0.0.1:{controller.server_port}/grant-inventory"}))
    config.chmod(0o600)
    execute_tests(args, config, receipt, username=username, password=password, token=token)
    if not receipt.get("inventoryPrefixGrantApplied"):
        raise CommandFailure()
    receipt["allReservedSentinelsAbsent"] = not command("docker", "exec", name, "redis-cli", "KEYS", "*parties:memory-*")
    if not receipt["allReservedSentinelsAbsent"]:
        raise CommandFailure()
    receipt["daprdVersion"] = command(str(args.daprd), "--version")
    receipt["redisVersion"] = command("docker", "exec", name, "redis-cli", "INFO", "server").split("redis_version:")[1].splitlines()[0]


def finalize(args, receipt, owned):
    """Attempt every cleanup even when an earlier cleanup failed."""
    errors = []
    for key in ("controller", "process", "temporary"):
        resource = owned.get(key)
        if resource is None:
            continue
        try:
            if key == "controller":
                resource.shutdown()
                resource.server_close()
                owned["thread"].join(timeout=2)
            elif key == "process":
                stop_group(resource)
                receipt["ownedDaprStopped"] = resource.poll() is not None
            else:
                receipt["privateConfigurationRemoved"] = False
                resource.cleanup()
                receipt["privateConfigurationRemoved"] = not pathlib.Path(resource.name).exists()
                if not receipt["privateConfigurationRemoved"]:
                    errors.append("PrivateConfigurationCleanupUnverified")
        except Exception as error:
            errors.append(type(error).__name__)
    try:
        removed = run("docker", "rm", "-f", owned["name"], timeout=args.command_timeout, check=False)
        inspected = run("docker", "inspect", owned["name"], timeout=args.command_timeout, check=False)
        receipt["ownedRedisRemoved"] = inspected.returncode != 0 and "no such object:" in (inspected.stderr or "").casefold()
        if not receipt["ownedRedisRemoved"]:
            errors.append("ContainerCleanupUnverified")
    except Exception as error:
        errors.append(type(error).__name__)
    receipt["cleanupErrors"] = errors
    return not errors


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--workspace", type=pathlib.Path, required=True)
    parser.add_argument("--output-directory", type=pathlib.Path, required=True)
    parser.add_argument("--daprd", type=pathlib.Path, default=pathlib.Path.home() / ".dapr/bin/daprd")
    parser.add_argument("--configuration", choices=("Debug", "Release"), default="Debug")
    parser.add_argument("--command-timeout", type=float, default=30)
    parser.add_argument("--test-timeout", type=float, default=90)
    args = parser.parse_args(argv)
    if args.command_timeout <= 0 or args.test_timeout <= 0:
        parser.error("Deadlines must be positive")
    args.output_directory.mkdir(parents=True, exist_ok=True)
    receipt = {"status": "failed"}
    owned = {"name": "parties-owner-inventory-" + uuid.uuid4().hex[:12]}
    code = 1
    try:
        (args.output_directory / SDK_LOG).unlink(missing_ok=True)
        owned["temporary"] = tempfile.TemporaryDirectory(prefix="parties-owner-inventory-")
        qualify(args, receipt, owned)
        code = 0
    except Exception as error:
        receipt["failureType"] = type(error).__name__
        code = error.code if isinstance(error, CommandFailure) else 1
    finally:
        try:
            cleaned = finalize(args, receipt, owned)
        except Exception as error:
            receipt["cleanupErrors"] = [type(error).__name__]
            cleaned = False
        if not cleaned and code == 0:
            code = 1
        receipt["status"] = "passed" if code == 0 else "failed"
        receipt["exitCode"] = code
        (args.output_directory / "inventory-runtime.json").write_text(json.dumps(receipt, indent=2) + "\n")
        print(json.dumps(receipt, indent=2))
    return code


if __name__ == "__main__":
    raise SystemExit(main())
