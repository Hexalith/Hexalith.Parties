import os
import shutil
import socket
import subprocess
import sys
import unittest
from copy import deepcopy
from pathlib import Path
from unittest.mock import patch

from support import enrollment, inventory, gate, scenarios, verify, digest, sha, now, HERE


class AdmissionTests(unittest.TestCase):
    def test_command_refuses_without_enrollment(self):
        for verb in ("installed", "check", "--fixture"):
            # Run from an isolated copy with a deliberately absent registrar.
            with patch.object(gate, "BASE", Path(os.environ["TMPDIR"]) / "absent"), \
                    patch.object(sys, "argv", ["verify.py", verb]), patch.object(verify, "exchange") as contact:
                with self.assertRaises((ValueError, FileNotFoundError)):
                    verify.main()
                contact.assert_not_called()
        p = subprocess.run(gate.COMMAND.split() + ["raw-identifier"], capture_output=True)
        self.assertEqual(p.returncode, 1)
        self.assertEqual(gate.parse(p.stdout), dict(status="Refused", qualified=False))
        self.assertFalse(p.stderr)

    def test_every_authority_must_match_before_contact(self):
        seed = inventory()
        record, manifest = enrollment(seed)

        def admit(r, m):
            gate.authorize(r, m, digest(m), os.getuid(), now())
            gate.exact(r["start"], seed["start"])
            gate.grants(r, m, list(scenarios.plan(seed)), now())

        admit(record, manifest)
        for key in record:
            with self.subTest(missing=key), self.assertRaises((KeyError, ValueError)):
                admit({k: v for k, v in record.items() if k != key}, manifest)
        for key in ("issued", "expires", "proof", "operator"):
            r = deepcopy(record)
            next(iter(r["operatorGrants"].values()))[key] = ""
            with self.assertRaises(ValueError):
                admit(r, manifest)
        for change in (dict(status="Available"), dict(uid=0), dict(executionPermitted=1),
                       dict(until=record["acceptedAt"]), dict(command="another"), dict(inputs=digest(1)),
                       dict(level=5), dict(nineFieldsAccepted=False), dict(directory=".")):
            with self.subTest(change=change), self.assertRaises(ValueError):
                admit(dict(record, **change), manifest)
        for key in manifest["targets"]:
            m = deepcopy(manifest)
            m["targets"].pop(key)
            with self.subTest(missing=key), self.assertRaises(ValueError):
                r = deepcopy(record)
                r.update(inputs=digest(m), installation=digest(m["targets"]))
                for d in r["dependencies"].values():
                    d["installation"] = r["installation"]
                admit(r, m)
        for dep in manifest["dependencies"]:
            for change in (dict(target=digest("other")), dict(passed=False), dict(status="Committed"),
                           dict(installation=digest("drift")), dict(expires=record["acceptedAt"])):
                r = deepcopy(record)
                r["dependencies"][dep].update(change)
                with self.subTest(dep=dep, change=change), self.assertRaises(ValueError):
                    admit(r, manifest)
        for key in ("cases", "verifier", "inventory", "dotnet", "runtimeTree"):
            m = dict(manifest, **{key: ""})
            with self.assertRaises(ValueError):
                admit(dict(record, inputs=digest(m)), m)

    def test_runtime_drift_before_probe(self):
        root = Path(os.environ["TMPDIR"]) / "drift"
        runtime = root / "runtime"
        (runtime / "shared").mkdir(parents=True)
        (root / "approvals").mkdir()
        (runtime / "dotnet").write_bytes(b"launcher")
        shared = runtime / "shared" / "library.dll"
        shared.write_bytes(b"nominated")
        seed = inventory()
        record, manifest = enrollment(seed)
        manifest.update(dotnet=sha(b"launcher"), runtimeTree=gate.bundle(runtime))
        record["inputs"] = digest(manifest)
        for name, value in (("acceptance", record), ("inputs", manifest), ("inventory", seed)):
            (root / (name + ".json")).write_bytes(gate.canonical(value))
        shared.write_bytes(b"changed")
        with patch.object(gate, "BASE", root), patch.object(gate, "protected", lambda p: p), \
                patch.object(gate, "provenance") as inspect, self.assertRaises(ValueError):
            gate.enroll()
        inspect.assert_not_called()

    def test_cleanup_authority_is_mandatory_at_admission(self):
        seed = inventory()
        record, manifest = enrollment(seed)
        steps = list(scenarios.plan(seed))
        approvals = [g for g in record["operatorGrants"].values() if "approval" in g]
        self.assertEqual(len(approvals), 4)
        approvals[0]["approval"] = approvals[1]["approval"]
        with self.assertRaises(ValueError):
            gate.grants(record, manifest, steps, now())
        approvals[0].pop("approval")
        with self.assertRaises(KeyError):
            gate.grants(record, manifest, steps, now())

    def test_owner_socket_permissions_and_peer(self):
        path = Path(os.environ["TMPDIR"]) / "observer"
        with socket.socket(socket.AF_UNIX) as server:
            server.bind(str(path))
            server.listen()
            path.chmod(0o660)
            real = path.lstat()
            # Simulate root metadata only. The kernel still identifies this untrusted peer.
            info = os.stat_result((*real[:4], 0, real.st_gid, *real[6:]))
            with patch.object(gate, "protected"), patch.object(Path, "lstat", return_value=info):
                gate.check_socket(path, os.getgid())
                with self.assertRaises(ValueError):
                    gate.check_socket(path, os.getgid() + 1)
            with patch.object(verify, "RUN", path.parent), self.assertRaises(ValueError):
                verify.exchange("observer", {"unused": True})
            with server.accept()[0] as peer:
                self.assertEqual(peer.recv(1), b"")

    def test_registered_entry_preflight_blocks_incomplete_grants_before_contact(self):
        seed = inventory()
        record, manifest = enrollment(seed)
        record["operatorGrants"].popitem()
        with patch.object(gate, "enroll", return_value=(record, manifest, seed)), \
                patch.object(sys, "argv", ["verify.py", "installed"]), patch.object(verify, "exchange") as contact:
            with self.assertRaises(KeyError):
                verify.main()
            contact.assert_not_called()

    def test_invalid_installed_coordinates_before_contact(self):
        for name in ("bad-port", "bad-tenant", "system-a", "system-b"):
            seed = inventory()
            if name == "bad-port":
                seed["gateway"] = "https://localhost:99999"
            elif name.startswith("system-"):
                seed["tenants"][name[-1]]["tenant"] = "system"
            else:
                seed["tenants"]["a"]["tenant"] = "tenant-"
            _, manifest = enrollment(seed)
            with self.subTest(name=name), patch.object(verify, "exchange") as contact:
                with self.assertRaises(ValueError):
                    scenarios.validate(seed, manifest)
                contact.assert_not_called()

    def test_exact_inputs(self):
        seed = inventory()
        _, manifest = enrollment(seed)
        scenarios.validate(seed, manifest)
        for key, value in (("agent", seed["agent"].lower()), ("gateway", "http://localhost"),
                           ("start", "2026-01-01T10:00:00+01:00")):
            with self.assertRaises(ValueError):
                scenarios.validate(dict(seed, **{key: value}), manifest)
        with self.assertRaises(ValueError):
            gate.parse('{"passed":true,"passed":false}')
        for value in (True, 1.0, "1"):
            with self.assertRaises(ValueError):
                gate.exact(value, 1)
        self.assertEqual(scenarios.mapped("tenant-a", seed["agent"]), "0000000000TXYDY097JGTSDVEX")
        self.assertEqual(scenarios.mapped("tenant-b", seed["agent"]), "0000000000T5XCJN74D4TBDG0Y")
        self.assertEqual(verify.describe(list(scenarios.plan(seed))), gate.parse((HERE / "cases.json").read_bytes()))
        pending = gate.parse((HERE / "inputs.pending.json").read_bytes())
        self.assertEqual(pending["verifier"], gate.harness())
        self.assertEqual(pending["cases"], sha((HERE / "cases.json").read_bytes()))
        self.assertEqual(set(pending), set(manifest))

    def test_loaded_bytes_and_project_fallback(self):
        root = Path(os.environ["TMPDIR"])
        dotnet = Path(shutil.which("dotnet")).resolve()
        version = (root / "version").read_text().strip()
        packages = {p: dict(version=version, sha256=sha((root/"released"/f"Hexalith.Parties.{p}.nupkg").read_bytes()))
                    for p in gate.PACKAGES}

        def inspect(folder, mode):
            config = dict(bundle=gate.bundle(folder), graph=sha((folder / "project.assets.json").read_bytes()),
                          loaded=gate.probe(dotnet, folder))
            gate.provenance(folder, mode, config, packages, dotnet)
        for mode in gate.MODES:
            inspect(root / mode, mode)
        with self.assertRaises(ValueError):
            inspect(root / "source", "released")
        for part in gate.PACKAGES:
            folder = root / ("fallback" + part)
            shutil.copytree(root / "released", folder)
            dll = "Hexalith.Parties." + part + ".dll"
            shutil.copyfile(root / "source" / dll, folder / dll)
            with self.assertRaises(ValueError):
                inspect(folder, "released")
