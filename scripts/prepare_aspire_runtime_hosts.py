"""Build and qualify the selected Aspire runtime projects serially."""

import argparse
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time
from dataclasses import dataclass


PACKAGED_GATEWAY = "tests/Hexalith.Parties.EventStoreGateway.TestHost/Hexalith.Parties.EventStoreGateway.TestHost.csproj"
NATIVE_GATEWAY = "references/Hexalith.EventStore/src/Hexalith.EventStore/Hexalith.EventStore.csproj"
PACKAGED_SAMPLE = "tests/Hexalith.Parties.EventStoreSample.TestHost/Hexalith.Parties.EventStoreSample.TestHost.csproj"
NATIVE_SAMPLE = "references/Hexalith.EventStore/samples/Hexalith.EventStore.Sample/Hexalith.EventStore.Sample.csproj"
NATIVE_ADMIN_UI = "references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.UI/Hexalith.EventStore.Admin.UI.csproj"
PRIVATE_ADMIN_UI = "tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj"
INTEGRATION_TESTS = "tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj"
CATALOG_PROJECT = "src/Hexalith.Parties.EventStoreExtensions/Hexalith.Parties.EventStoreExtensions.csproj"


@dataclass(frozen=True)
class Receipt:
    project: str
    path: Path
    metadata: str
    started_ns: int
    role: str


def require_project(root, project, description):
    if not (root / project).is_file():
        raise ValueError(f"Missing declared {description} project: {project}")


def runtime_projects(gateway, sample, include_memory, packaged):
    projects = [
        gateway,
        "references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.Server.Host/Hexalith.EventStore.Admin.Server.Host.csproj",
        NATIVE_ADMIN_UI,
        "references/Hexalith.Tenants/src/Hexalith.Tenants/Hexalith.Tenants.csproj",
        "references/Hexalith.Memories/src/Hexalith.Memories.Server/Hexalith.Memories.Server.csproj",
        "references/Hexalith.Memories/src/Hexalith.Memories.DomainService/Hexalith.Memories.DomainService.csproj",
        sample,
        "references/Hexalith.EventStore/samples/Hexalith.EventStore.Sample.BlazorUI/Hexalith.EventStore.Sample.BlazorUI.csproj",
    ]
    if include_memory:
        projects.extend([
            "tests/Hexalith.Parties.Runtime.IntegrationTests/Hexalith.Parties.Runtime.IntegrationTests.csproj",
            INTEGRATION_TESTS,
        ])
    if packaged:
        projects.extend([
            "src/Hexalith.Parties/Hexalith.Parties.csproj",
            "src/Hexalith.Parties.UI/Hexalith.Parties.UI.csproj",
            CATALOG_PROJECT,
        ])
    return projects


def evaluated_property(root, project, configuration, names):
    return subprocess.check_output([
        "dotnet", "msbuild", project, "-nologo", f"-p:Configuration={configuration}", f"-getProperty:{names}",
    ], cwd=root, text=True).rstrip("\n")


def receipt_path(directory, project):
    return directory / (hashlib.sha256(project.encode()).hexdigest() + ".json")


def verify_build(configuration, artifacts, expected_start=None, manifest=None):
    publish = []
    if manifest is not None:
        publish = ["--expected-start", str(expected_start), "--publish-manifest", str(manifest)]
    output = subprocess.check_output([
        sys.executable, str(Path(__file__).resolve().with_name("runtime-build-marker.py")),
        "verify", "--configuration", configuration, "--artifacts-path", str(artifacts), *publish,
    ], cwd=Path(__file__).resolve().parents[1], text=True)
    return int(output)


def record_receipt(receipt, directory, configuration, version, framework, families_json, build_marker):
    private_ui = []
    if receipt.project == INTEGRATION_TESTS:
        private_ui = ["--private-admin-ui-receipt", str(receipt_path(directory, PRIVATE_ADMIN_UI))]
    subprocess.run([
        sys.executable, str(Path(__file__).resolve().with_name("validate-aspire-runtime-cohort.py")),
        "--record", str(receipt.path), "--project", receipt.project, "--metadata-json", receipt.metadata,
        "--configuration", configuration, "--version", version, "--target-framework", framework,
        "--build-started-ns", str(receipt.started_ns), "--role", receipt.role, "--families-json", families_json,
        *build_marker, *private_ui,
    ], cwd=Path(__file__).resolve().parents[1], check=True)


def publish_manifest(directory, configuration, version, framework, families_json, families, receipts,
                     artifacts, solution_started_ns):
    with tempfile.NamedTemporaryFile(dir=directory, prefix="prepared.", delete=False) as candidate:
        manifest = Path(candidate.name)
    try:
        receipt_arguments = [argument for receipt in receipts.values() for argument in ("--receipt", str(receipt.path))]
        subprocess.run([
            sys.executable, str(Path(__file__).resolve().with_name("validate-aspire-runtime-cohort.py")),
            "--complete-manifest", str(manifest), "--configuration", configuration, "--version", version,
            "--target-framework", framework, "--families-json", families_json, *receipt_arguments,
            "--archive-cache", str(directory / "public-archives"),
            "--public-package", f"Hexalith.Tenants.Contracts={families['HexalithTenantsVersion']}",
            "--public-package", f"Hexalith.Tenants.Server={families['HexalithTenantsVersion']}",
            "--public-package", f"Hexalith.Memories.EventStore={families['HexalithMemoriesVersion']}",
            "--public-package", f"Hexalith.Memories.EventStoreExtensions={families['HexalithMemoriesVersion']}",
        ], cwd=Path(__file__).resolve().parents[1], check=True)
        if solution_started_ns is not None:
            verify_build(configuration, artifacts, solution_started_ns, manifest)
        else:
            manifest.replace(directory / "prepared.json")
    finally:
        manifest.unlink(missing_ok=True)
        manifest.with_name(manifest.name + ".pending").unlink(missing_ok=True)


def prepare_packaged(root, options):
    configuration = options.configuration
    artifacts = Path(options.artifacts_path) if options.artifacts_path else root / "artifacts"
    directory = artifacts / "runtime-profile" / configuration
    directory.mkdir(parents=True, exist_ok=True)
    # A partial preparation must never inherit an earlier completed manifest.
    (directory / "prepared.json").unlink(missing_ok=True)
    solution_started_ns = None
    build_marker = []
    if options.reuse_build == "true":
        solution_started_ns = verify_build(configuration, artifacts)
        build_marker = ["--build-marker", str(directory / "solution-build-completed.json")]

    projects = runtime_projects(PACKAGED_GATEWAY, PACKAGED_SAMPLE, options.include_memory_qualification == "true", True)
    for project in projects:
        require_project(root, project, "Aspire runtime/artifact")

    version = evaluated_property(root, PACKAGED_GATEWAY, configuration, "HexalithEventStoreVersion")
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version):
        raise ValueError(f"The packaged runtime requires one exact evaluated stable SDK version; received: {version}")
    framework = evaluated_property(root, PACKAGED_GATEWAY, configuration, "TargetFramework")
    if framework not in {"net10.0", "net11.0"}:
        raise ValueError(f"The packaged runtime requires a qualified evaluated target framework; received: {framework}")
    commons = evaluated_property(root, PACKAGED_GATEWAY, configuration, "HexalithCommonsVersion")
    catalog_sdk = evaluated_property(root, PACKAGED_GATEWAY, configuration, "HexalithCatalogEventStoreVersion")
    catalog_mcpcli = evaluated_property(root, PACKAGED_GATEWAY, configuration, "HexalithCatalogMcpCliVersion")
    catalog_hosts = evaluated_property(root, PACKAGED_GATEWAY, configuration, "HexalithEventStoreCatalogHostsSupported")
    if catalog_hosts == "true":
        require_project(root, PRIVATE_ADMIN_UI, "private Admin UI")
        projects[projects.index(NATIVE_ADMIN_UI)] = PRIVATE_ADMIN_UI
    families = json.loads(evaluated_property(root, PACKAGED_GATEWAY, configuration,
        "HexalithTenantsVersion,HexalithMemoriesVersion,HexalithFrontComposerVersion,HexalithMcpCliVersion"))["Properties"]
    families_json = json.dumps(families)
    mcpcli = families["HexalithMcpCliVersion"]

    output_arguments = []
    if options.artifacts_path:
        output_arguments += ["-p:UseArtifactsOutput=true", f"-p:ArtifactsPath={options.artifacts_path}"]
    cohort_arguments = [
        f"-p:HexalithPartiesRuntimeTargetFramework={framework}",
        f"-p:CustomAfterMicrosoftCommonProps={root / 'scripts/PartiesHostedRuntime.props'}",
        f"-p:HexalithEventStoreVersion={version}", "-p:HexalithUsePublishedSdkForHostedTests=true",
        f"-p:HexalithCommonsVersion={commons}", f"-p:HexalithTenantsVersion={families['HexalithTenantsVersion']}",
        f"-p:HexalithMemoriesVersion={families['HexalithMemoriesVersion']}",
        f"-p:HexalithFrontComposerVersion={families['HexalithFrontComposerVersion']}", f"-p:HexalithMcpCliVersion={mcpcli}",
    ]
    if catalog_sdk == version:
        cohort_arguments += [f"-p:HexalithCatalogEventStoreVersion={catalog_sdk}"]
    if catalog_mcpcli and catalog_mcpcli == mcpcli:
        cohort_arguments += [f"-p:HexalithCatalogMcpCliVersion={catalog_mcpcli}"]
    if solution_started_ns is not None:
        cohort_arguments += ["-p:HexalithPartiesReuseRuntimeGraph=true", "-p:BuildingSolutionFile=true"]

    receipts = {}
    for project in projects:
        print(f"Preparing Aspire runtime/artifact: {project}", flush=True)
        started_ns = solution_started_ns
        if started_ns is None:
            started_ns = time.time_ns()
            subprocess.run([
                "dotnet", "build", project, "--configuration", configuration, "--disable-build-servers",
                "-t:Rebuild", "-m:1", "-p:BuildInParallel=false", "-p:CopyLocalLockFileAssemblies=true", "-warnaserror",
                *output_arguments, *cohort_arguments,
            ], cwd=root, check=True)
        metadata = subprocess.check_output([
            "dotnet", "msbuild", project, "-nologo", f"-p:Configuration={configuration}",
            *output_arguments, *cohort_arguments,
            "-getProperty:TargetPath,ProjectAssetsFile,Configuration,HexalithEventStoreVersion,TargetFramework,"
            "HexalithPartiesRuntimeTargetFramework,CustomAfterMicrosoftCommonProps",
        ], cwd=root, text=True).rstrip("\n")
        receipt = Receipt(project, receipt_path(directory, project), metadata, started_ns,
                          "catalog" if project == CATALOG_PROJECT else "runtime")
        if project == INTEGRATION_TESTS and PRIVATE_ADMIN_UI in receipts:
            # The wrapper can rebuild the private owner's static asset manifests.
            record_receipt(receipts[PRIVATE_ADMIN_UI], directory, configuration, version, framework, families_json, build_marker)
        record_receipt(receipt, directory, configuration, version, framework, families_json, build_marker)
        receipts[project] = receipt

    # Qualification can rebuild dependencies. Bind their final bytes after all compilers succeed.
    for receipt in receipts.values():
        record_receipt(receipt, directory, configuration, version, framework, families_json, build_marker)
    publish_manifest(directory, configuration, version, framework, families_json, families, receipts, artifacts,
                     solution_started_ns)


def prepare_native(root, options):
    projects = runtime_projects(NATIVE_GATEWAY, NATIVE_SAMPLE, options.include_memory_qualification == "true", False)
    for project in projects:
        require_project(root, project, "Aspire runtime/artifact")
    output_arguments = []
    if options.artifacts_path:
        output_arguments += ["-p:UseArtifactsOutput=true", f"-p:ArtifactsPath={options.artifacts_path}"]
    for project in projects:
        print(f"Preparing Aspire runtime/artifact: {project}", flush=True)
        subprocess.run([
            "dotnet", "build", project, "--configuration", options.configuration, "--disable-build-servers",
            "-m:1", "-p:BuildInParallel=false", "-warnaserror", *output_arguments,
        ], cwd=root, check=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__, prog="prepare-aspire-runtime-hosts.sh", allow_abbrev=False)
    parser.add_argument("--gateway-profile", choices=("packaged", "native"), default="packaged")
    parser.add_argument("--configuration", choices=("Release", "Debug"), default="Release")
    parser.add_argument("--artifacts-path", default="")
    parser.add_argument("--include-memory-qualification", choices=("true", "false"), default="false")
    parser.add_argument("--reuse-build", choices=("true", "false"), default="false")
    options = parser.parse_args()
    if options.artifacts_path and not Path(options.artifacts_path).is_absolute():
        parser.error("The isolated artifacts path must be absolute.")
    if options.reuse_build == "true" and options.gateway_profile != "packaged":
        parser.error("Build reuse requires the declared packaged runtime graph.")
    root = Path(__file__).resolve().parents[1]
    try:
        if options.gateway_profile == "packaged":
            prepare_packaged(root, options)
        else:
            prepare_native(root, options)
    except subprocess.CalledProcessError as error:
        return error.returncode if error.returncode >= 0 else 128 - error.returncode
    except (OSError, ValueError, KeyError, TypeError) as error:
        print(f"Runtime preparation failed: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
