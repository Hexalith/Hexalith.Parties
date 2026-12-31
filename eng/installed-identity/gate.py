"""Offline enrollment and executable provenance. No transport in this module."""
import hashlib
import json
import os
import re
import stat
import subprocess
import sys
import zipfile
from datetime import UTC, datetime, timedelta
from pathlib import Path
from xml.etree import ElementTree

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BASE = Path("/etc/hexalith/parties-identity")
RUN = Path("/run/hexalith/parties-identity")
COMMAND = "/usr/bin/python3 -ISB eng/installed-identity/verify.py installed"
RUNTIME = "11.0.1"
MODES = ("source", "released")
PACKAGES = ("Client", "Contracts")
TARGETS = """environment serverImage serverSource gateway sdk extensions catalog platform host
registry issuer audience workloadTrust proof permissions acl profile subjectMapping
tenants membership roles globalAdministrators agentsServer agentsConsumer conversations
isolation restart faults reader accessObserver control protection replay release sourceRoot
packageRoot certificate""".split()
ROLES = "operator provisioner writer historian caller successor resolver generic unauthorized wrongRole".split()
REQUIRED = {"EXT-HOST-BASE-1", "EXT-SECRETS-BASE-1", "EXT-CONV-AI-1"}
FILES = "verify.py gate.py scenarios.py Probe.cs GatewayTrace.cs build.sh cases.json".split()


def require(condition):
    if not condition:
        raise ValueError("qualification refused")


def exact(actual, expected):
    require(canonical(actual) == canonical(expected))


def canonical(value):
    return json.dumps(value, sort_keys=True, separators=(",", ":"), allow_nan=False).encode()


def sha(data):
    return hashlib.sha256(data).hexdigest()


def digest(value):
    return sha(canonical(value))


def pin(value):
    require(isinstance(value, str) and re.fullmatch("[0-9a-f]{64}", value) and len(set(value)) > 1)
    return value


def parse(data):
    def unique(pairs):
        obj = dict(pairs)
        require(len(obj) == len(pairs))
        return obj
    return json.loads(data, object_pairs_hook=unique, parse_constant=lambda _: require(False))


def utc(value):
    require(re.fullmatch(r"\d{4}-\d\d-\d\dT\d\d:\d\d:\d\d(?:\.\d{1,7})?(?:Z|\+00:00)", value))
    return datetime.fromisoformat(value)


def now():
    return datetime.now(UTC)


def protected(path):
    # The independent registrar owns the full path, including every parent.
    for item in (path, *path.parents):
        info = item.lstat()
        require(info.st_uid == 0 and not stat.S_ISLNK(info.st_mode) and not info.st_mode & 0o022)
    return path


def harness():
    return digest({name: sha((HERE / name).read_bytes()) for name in FILES})


def bundle(path):
    def fail(error):
        raise error
    files = [root / name for root, dirs, names in path.walk(on_error=fail) for name in dirs + names]
    require(all(not f.is_symlink() and (f.is_file() or f.is_dir()) for f in files))
    return digest({f.relative_to(path).as_posix(): sha(f.read_bytes()) for f in files if f.is_file()})


def probe(dotnet, folder, request=None):
    command = [dotnet, folder / "Probe.dll"]
    if request is None:
        command.append("inspect")
    result = subprocess.run(command, input=b"" if request is None else canonical(request) + b"\n",
                            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, check=True, timeout=35,
                            env={"DOTNET_EnableDiagnostics": "0", "DOTNET_MULTILEVEL_LOOKUP": "0"},
                            cwd=folder)
    return parse(result.stdout)


def provenance(path, mode, config, packages, dotnet):
    require(bundle(path) == pin(config["bundle"]))
    graph = (path / "project.assets.json").read_bytes()
    require(sha(graph) == pin(config["graph"]))
    assets = parse(graph)
    libs = assets["libraries"]
    deps = parse((path / "Probe.deps.json").read_bytes())["libraries"]
    released = mode == "released"
    if released:
        require(all(entry["type"] == "package" for entry in libs.values()))
        require(all(entry["type"] == "package" for name, entry in deps.items() if not name.startswith("Probe/")))
    actual = probe(dotnet, path)
    exact(actual, config["loaded"])
    require(actual["runtime"] == RUNTIME)
    for part in PACKAGES:
        name = "Hexalith.Parties." + part
        [key] = [k for k in libs if k.split("/")[0].lower() == name.lower()]
        kind = "package" if released else "project"
        require(libs[key]["type"] == deps[key]["type"] == kind)
        dll = name + ".dll"
        binary = (path / dll).read_bytes()
        loaded = actual[part.lower()]
        require(loaded["name"].startswith(name + ", Version=") and sha(binary) == loaded["sha256"])
        if not released:
            require(libs[key]["path"].replace("\\", "/").endswith("/src/" + name + "/" + name + ".csproj"))
            continue
        spec = packages[part]
        version = spec["version"]
        require(re.fullmatch(r"(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)\.(?:0|[1-9]\d*)", version))
        require(key == name + "/" + version)
        archive = path / (name + ".nupkg")
        require(sha(archive.read_bytes()) == pin(spec["sha256"]))
        with zipfile.ZipFile(archive) as z:
            require(len(z.namelist()) == len(set(z.namelist())))
            meta = ElementTree.fromstring(z.read(name + ".nuspec")).find("{*}metadata")
            require(meta.findtext("{*}id") == name and meta.findtext("{*}version") == version)
            require(z.read("lib/net11.0/" + dll) == binary)


def authorize(record, manifest, raw_digest, uid, instant):
    require(record["id"] == "EXT-PARTIES-IDENTITY-1" and record["status"] == "Committed")
    require(record["owner"] == "Parties Maintainer" and record["repository"] == "Hexalith.Parties")
    require(record["command"] == COMMAND and record["directory"] == str(ROOT))
    require(record["nineFieldsAccepted"] is True and record["executionPermitted"] is True)
    require(type(record["level"]) is int and record["level"] == 4 and type(record["uid"]) is int and record["uid"] == uid != 0)
    require(utc(record["acceptedAt"]) <= utc(record["from"]) <= instant < utc(record["until"]))
    require(utc(record["integrationDate"]) >= instant)
    require(type(record["operatorGroup"]) is int and record["operatorGroup"] > 0)
    pin(record["registerDecision"])
    require(pin(record["inputs"]) == raw_digest and pin(record["installation"]) == digest(manifest["targets"]))
    require(record["verifier"] == manifest["verifier"] == harness())
    require(manifest["cases"] == sha((HERE / "cases.json").read_bytes()))
    require(manifest["schema"] == "installed-identity-v1" and manifest["runtime"] == RUNTIME)
    require(set(manifest["targets"]) == set(TARGETS))
    for value in manifest["targets"].values():
        pin(value)
    pin(manifest["inventory"])
    pin(manifest["dotnet"])
    pin(manifest["runtimeTree"])
    require(set(manifest["clients"]) == set(MODES) and set(manifest["packages"]) == set(PACKAGES))
    require(set(manifest["subjects"]) == {"a", "b"})
    references = []
    for group in manifest["subjects"].values():
        require(set(group) == {"tenant", *ROLES})
        references.extend(pin(v) for v in group.values())
    require(len(references) == len(set(references)))
    # This protocol always uses the host and credential service. No joint procedure is enrolled.
    dependencies = manifest["dependencies"]
    require(REQUIRED <= dependencies.keys() and set(record["dependencies"]) == set(dependencies))
    for name, target in dependencies.items():
        require(re.fullmatch("EXT-[A-Z0-9-]+-[0-9]+", name))
        evidence = record["dependencies"][name]
        require(evidence["target"] == pin(target) and evidence["installation"] == record["installation"])
        require(evidence["status"] == "Available" and evidence["passed"] is True)
        require(utc(evidence["verifiedAt"]) <= instant < utc(evidence["expires"]))
        pin(evidence["receipt"])


def grant_id(mode, step, call):
    return digest([mode, step["case"], step["name"], step["slot"],
                   {k: v for k, v in call.items() if k != "expected"}])


def grants(record, manifest, steps, instant):
    # Pin every intent up front. A cleanup authorization must follow actual disablement.
    needed = set()
    approvals = set()
    deadline = min(utc(record["until"]), utc(record["integrationDate"]),
                   *(utc(d["expires"]) for d in record["dependencies"].values()))
    for mode in MODES:
        for step in steps:
            for call in step["calls"]:
                p = call["payload"]
                if "bindingPurpose" not in p:
                    continue
                key = grant_id(mode, step, call)
                needed.add(key)
                grant = record["operatorGrants"][key]
                slot = call.get("proofSlot", call["slot"])
                require(grant["operator"] == manifest["subjects"][slot]["operator"])
                if p["bindingPurpose"].startswith("cleanup"):
                    approval = pin(grant["approval"])
                    require(set(grant) == {"operator", "approval"} and approval not in approvals)
                    approvals.add(approval)
                    continue
                pin(grant["proof"])
                issued, expires = utc(grant["issued"]), utc(grant["expires"])
                require(issued <= instant < expires <= issued + timedelta(minutes=5))
                deadline = min(deadline, expires)
                if "receipt" not in p["bindingPurpose"]:
                    require(issued <= utc(p["effectiveAt"]) < expires)
    require(set(record["operatorGrants"]) == needed)
    require(instant < utc(record["revokeAt"]) < deadline)
    return deadline


def cleanup_grant(grant, key, nonce, disabled, effective, lookup):
    # Independent registrar release, bound to this run's request and exact operator intent.
    release = parse(protected(BASE / "approvals" / (grant["approval"] + ".json")).read_bytes())
    exact(release["grant"], key)
    exact(release["nonce"], nonce)
    exact(release["operator"], grant["operator"])
    exact(release["disabledRevision"], 9)
    require(disabled is not None and disabled <= utc(release["disabledObservedAt"]) <= utc(release["issued"]))
    require(utc(release["issued"]) <= now() and (lookup or utc(release["issued"]) <= utc(effective)))
    pin(release["proof"])
    return {k: release[k] for k in ("operator", "proof", "issued", "expires")}


def check_socket(path, gid):
    protected(path.parent)
    info = path.lstat()
    require(stat.S_ISSOCK(info.st_mode) and info.st_uid == 0 and info.st_gid == gid)
    require(stat.S_IMODE(info.st_mode) == 0o660 and os.access(path, os.W_OK, effective_ids=True))


def enroll():
    require(Path.cwd() == ROOT and sys.version_info[:3] == (3, 14, 4))
    raw = protected(BASE / "inputs.json").read_bytes()
    manifest = parse(raw)
    record = parse(protected(BASE / "acceptance.json").read_bytes())
    authorize(record, manifest, sha(raw), os.getuid(), now())
    inventory = protected(BASE / "inventory.json").read_bytes()
    require(sha(inventory) == manifest["inventory"])
    require(protected(BASE / "approvals").is_dir())
    runtime = protected(BASE / "runtime")
    for file in runtime.rglob("*"):
        protected(file)
    require(bundle(runtime) == manifest["runtimeTree"])
    dotnet = protected(runtime / "dotnet")
    require(sha(dotnet.read_bytes()) == manifest["dotnet"])
    for mode in MODES:
        folder = protected(BASE / mode)
        for file in folder.rglob("*"):
            protected(file)
        provenance(folder, mode, manifest["clients"][mode], manifest["packages"], dotnet)
    for name in ("control", "observer"):
        check_socket(RUN / name, record["operatorGroup"])
    return record, manifest, parse(inventory)
