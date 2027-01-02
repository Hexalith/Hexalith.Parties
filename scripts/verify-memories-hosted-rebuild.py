#!/usr/bin/env python3
"""Compare the pinned Memories server against two published package families.

Run with run-with-temp. Explicit versions are diagnostic only. This check does
not change the catalog or grant refresh, runtime or release qualification.
"""

from collections import Counter
import os
from pathlib import Path
import re
import runpy
import signal
import subprocess
import tempfile


ROOT = Path(__file__).resolve().parents[1]
SERVER = "Hexalith.Memories.Server"
OWNER = ROOT / "references/Hexalith.Memories"
REVISION = "f816920c839893ced2eefa924e9ab67d160dd6f1"
EVENTSTORE_VERSION = "8.2.2"
PROJECT = OWNER / "src" / SERVER / (SERVER + ".csproj")
COHORT = runpy.run_path(str(ROOT / "scripts/validate-aspire-runtime-cohort.py"))


def verify_owner() -> None:
    link = subprocess.check_output(
        ["git", "rev-parse", "HEAD:references/Hexalith.Memories"], cwd=ROOT, text=True).strip()
    head = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=OWNER, text=True).strip()
    dirty = subprocess.check_output(["git", "status", "--porcelain", "--untracked-files=all"], cwd=OWNER)
    if link != REVISION or head != REVISION or dirty:
        raise ValueError(f"Expected clean Memories {REVISION}, got gitlink {link}, checkout {head}, dirty={bool(dirty)}")
    print("Verified clean Memories source", head)


def rebuild(directory: Path, version: str, commit: str) -> None:
    artifacts = directory / version
    verify_owner()
    command = [
        "dotnet", "build", str(PROJECT), "-c", "Release", "--artifacts-path", str(artifacts),
        "--disable-build-servers", "-t:Rebuild", "-m:1", "-warnaserror",
        "-p:HexalithUsePublishedSdkForHostedTests=true", "-p:HexalithPartiesRuntimeTargetFramework=net11.0",
        f"-p:CustomAfterMicrosoftCommonProps={ROOT / 'scripts/PartiesHostedRuntime.props'}",
        f"-p:HexalithEventStoreVersion={EVENTSTORE_VERSION}", f"-p:HexalithMemoriesVersion={version}",
        "-p:HexalithCommonsVersion=3.0.10",
    ]
    environment = dict(os.environ, HexalithSourceMappingMode="package", DOTNET_CLI_UI_LANGUAGE="en-US")
    log = directory / (version + ".log")
    execute = runpy.run_path(str(ROOT / "scripts/verify-catalog-runtime.py"))["execute"]
    status = 0
    try:
        execute(command, environment, log)
    except subprocess.CalledProcessError as error:
        status = error.returncode
    output = log.read_text()
    print(output)
    print(f"{SERVER} with Memories {version}: exit {status}")
    verify_owner()
    assets = COHORT["validate"](artifacts / "obj" / SERVER / "project.assets.json", EVENTSTORE_VERSION, PROJECT)
    families = {"HexalithMemoriesVersion": version}
    COHORT["validate_families"](assets, families)
    for name in ("Contracts", "EventStore", "ServiceDefaults", "Telemetry"):
        package = "Hexalith.Memories." + name
        library = assets["libraries"][package + "/" + version]
        if library["type"] != "package":
            raise ValueError(f"{package} must be a published package")
        official = COHORT["public_archive"](package + "=" + version, directory / "public")
        restored = [Path(folder) / library["path"] / Path(official["path"]).name for folder in assets["packageFolders"]]
        hashes = [COHORT["digest"](path) for path in restored if path.is_file()]
        if hashes != [official["sha256"]] or official["commit"] != commit:
            raise ValueError(f"Unexpected restored bytes or package source for {package}")
        print(package, version, commit, official["sha256"])

    target = artifacts / "bin" / SERVER / "release" / (SERVER + ".dll")
    if version == "4.6.0":
        # MSBuild repeats diagnostics in the failure summary.
        errors = set(line for line in output.splitlines() if ": error " in line)
        expected = Counter({("CS0246", "TenantDeletionEvidence"): 7, ("CS0246", "IPubSubAdmissionFreshness"): 1,
                            ("SYSLIB1030", "TenantDeletionEvidence"): 1})
        actual = Counter()
        for line in errors:
            match = re.search(r": error (\w+): [^']*'([^']+)'", line)
            if not match:
                raise ValueError(f"Unexpected build error: {line}")
            actual[match.groups()] += 1
        if status != 1 or target.exists() or actual != expected:
            raise ValueError(f"Unexpected baseline failure: {actual}")
    else:
        if status != 0:
            raise subprocess.CalledProcessError(status, command)
        if not target.is_file():
            raise ValueError("The hosted rebuild did not produce the server")
        COHORT["sdk_proof"](assets, target, EVENTSTORE_VERSION, families)


def cancelled(number, _frame):
    # Let the catalog runner quiesce its SDK process group before scratch cleanup.
    for event in (signal.SIGINT, signal.SIGTERM):
        signal.signal(event, signal.SIG_IGN)
    raise SystemExit(128 + number)


if __name__ == "__main__":
    for event in (signal.SIGINT, signal.SIGTERM):
        signal.signal(event, cancelled)
    with tempfile.TemporaryDirectory(prefix="parties-memories-") as work:
        rebuild(Path(work), "4.6.0", "a276183a4dcd3d92202ba6265d991620ff904448")
        rebuild(Path(work), "4.7.0", "f816920c839893ced2eefa924e9ab67d160dd6f1")
