"""Build and qualify the selected Aspire runtime projects."""

import argparse
import concurrent.futures
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import subprocess
import sys
import tempfile
import time
import xml.etree.ElementTree as ET
import zipfile
from dataclasses import dataclass


PACKAGED_GATEWAY = "tests/Hexalith.Parties.EventStoreGateway.TestHost/Hexalith.Parties.EventStoreGateway.TestHost.csproj"
NATIVE_GATEWAY = "references/Hexalith.EventStore/src/Hexalith.EventStore/Hexalith.EventStore.csproj"
PACKAGED_SAMPLE = "tests/Hexalith.Parties.EventStoreSample.TestHost/Hexalith.Parties.EventStoreSample.TestHost.csproj"
NATIVE_SAMPLE = "references/Hexalith.EventStore/samples/Hexalith.EventStore.Sample/Hexalith.EventStore.Sample.csproj"
NATIVE_ADMIN_UI = "references/Hexalith.EventStore/src/Hexalith.EventStore.Admin.UI/Hexalith.EventStore.Admin.UI.csproj"
PRIVATE_ADMIN_UI = "tests/Hexalith.Parties.EventStoreAdminUI.TestHost/Hexalith.Parties.EventStoreAdminUI.TestHost.csproj"
INTEGRATION_TESTS = "tests/Hexalith.Parties.IntegrationTests/Hexalith.Parties.IntegrationTests.csproj"
RUNTIME_INTEGRATION_TESTS = "tests/Hexalith.Parties.Runtime.IntegrationTests/Hexalith.Parties.Runtime.IntegrationTests.csproj"
CATALOG_PROJECT = "src/Hexalith.Parties.EventStoreExtensions/Hexalith.Parties.EventStoreExtensions.csproj"

PACKAGED_EVALUATION_PROPERTIES = (
    "HexalithEventStoreVersion,"
    "TargetFramework,"
    "HexalithCommonsVersion,"
    "HexalithCatalogEventStoreVersion,"
    "HexalithCatalogMcpCliVersion,"
    "HexalithEventStoreCatalogHostsSupported,"
    "HexalithTenantsVersion,"
    "HexalithMemoriesVersion,"
    "HexalithFrontComposerVersion,"
    "HexalithMcpCliVersion"
)


class QualificationError(Exception):
    """Raised when runtime cohort validation fails."""


_COHORT_MODULE = None


def load_cohort():
    global _COHORT_MODULE
    if _COHORT_MODULE is None:
        script_path = Path(__file__).resolve().with_name("validate-aspire-runtime-cohort.py")
        spec = importlib.util.spec_from_file_location("parties_runtime_cohort", script_path)
        module = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(module)
        _COHORT_MODULE = module
    return _COHORT_MODULE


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
            RUNTIME_INTEGRATION_TESTS,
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


def record_receipt(root, receipt, directory, configuration, version, framework, families, build_marker_path):
    cohort = load_cohort()
    private_ui = receipt_path(directory, PRIVATE_ADMIN_UI) if receipt.project == INTEGRATION_TESTS else None
    try:
        value = cohort.record(
            json.loads(receipt.metadata),
            root / receipt.project,
            configuration,
            version,
            receipt.started_ns,
            receipt.role,
            families,
            private_ui,
            framework,
            build_marker_path,
        )
        cohort.write(receipt.path, value)
    except (OSError, ValueError, KeyError, TypeError, zipfile.BadZipFile, ET.ParseError) as failure:
        raise QualificationError(str(failure)) from failure


def publish_manifest(directory, configuration, version, framework, families, receipts,
                     artifacts, solution_started_ns):
    cohort = load_cohort()
    with tempfile.NamedTemporaryFile(dir=directory, prefix="prepared.", delete=False) as candidate:
        manifest = Path(candidate.name)
    try:
        public_packages = [
            f"Hexalith.Tenants.Contracts={families['HexalithTenantsVersion']}",
            f"Hexalith.Tenants.Server={families['HexalithTenantsVersion']}",
            f"Hexalith.Memories.EventStore={families['HexalithMemoriesVersion']}",
            f"Hexalith.Memories.EventStoreExtensions={families['HexalithMemoriesVersion']}",
        ]
        try:
            value = cohort.complete(
                [receipt.path for receipt in receipts.values()],
                configuration,
                version,
                public_packages,
                directory / "public-archives",
                families,
                framework,
            )
            cohort.write(manifest, value)
        except (OSError, ValueError, KeyError, TypeError, zipfile.BadZipFile, ET.ParseError) as failure:
            raise QualificationError(str(failure)) from failure
        if solution_started_ns is not None:
            verify_build(configuration, artifacts, solution_started_ns, manifest)
        else:
            manifest.replace(directory / "prepared.json")
    finally:
        manifest.unlink(missing_ok=True)
        manifest.with_name(manifest.name + ".pending").unlink(missing_ok=True)


def _parallel_project_waves(projects):
    """Partition projects after the initial gateway gate into disjoint build groups and a final qualification wave."""
    if len(projects) <= 1:
        return [], []
    qualification = []
    groups = {}
    for project in projects[1:]:
        if project in (RUNTIME_INTEGRATION_TESTS, INTEGRATION_TESTS):
            qualification.append(project)
        elif project.startswith("src/Hexalith.Parties"):
            groups.setdefault("parties", []).append(project)
        elif project.startswith("references/Hexalith.Memories/"):
            groups.setdefault("memories", []).append(project)
        else:
            groups[project] = [project]
    # Start the longest dependency chains first to minimize parallel tail latency.
    priority = {
        "parties": 0,
        "memories": 1,
        PRIVATE_ADMIN_UI: 2,
        NATIVE_ADMIN_UI: 2,
    }
    ordered_groups = [
        group for _, group in sorted(groups.items(), key=lambda item: (priority.get(item[0], 10), item[0]))
    ]
    return ordered_groups, qualification


def prepare_packaged(root, options):
    configuration = options.configuration
    artifacts = Path(options.artifacts_path) if options.artifacts_path else root / "artifacts"
    directory = artifacts / "runtime-profile" / configuration
    directory.mkdir(parents=True, exist_ok=True)
    # A partial preparation must never inherit an earlier completed manifest.
    (directory / "prepared.json").unlink(missing_ok=True)
    solution_started_ns = None
    build_marker_path = None
    if options.reuse_build == "true":
        solution_started_ns = verify_build(configuration, artifacts)
        build_marker_path = directory / "solution-build-completed.json"

    projects = runtime_projects(PACKAGED_GATEWAY, PACKAGED_SAMPLE, options.include_memory_qualification == "true", True)
    for project in projects:
        require_project(root, project, "Aspire runtime/artifact")

    evaluated = json.loads(
        evaluated_property(root, PACKAGED_GATEWAY, configuration, PACKAGED_EVALUATION_PROPERTIES)
    )["Properties"]
    version = evaluated["HexalithEventStoreVersion"]
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version):
        raise ValueError(f"The packaged runtime requires one exact evaluated stable SDK version; received: {version}")
    framework = evaluated["TargetFramework"]
    if framework not in {"net10.0", "net11.0"}:
        raise ValueError(f"The packaged runtime requires a qualified evaluated target framework; received: {framework}")
    commons = evaluated["HexalithCommonsVersion"]
    catalog_sdk = evaluated["HexalithCatalogEventStoreVersion"]
    catalog_mcpcli = evaluated["HexalithCatalogMcpCliVersion"]
    catalog_hosts = evaluated["HexalithEventStoreCatalogHostsSupported"]
    if catalog_hosts == "true":
        require_project(root, PRIVATE_ADMIN_UI, "private Admin UI")
        projects[projects.index(NATIVE_ADMIN_UI)] = PRIVATE_ADMIN_UI
    families = {
        key: evaluated[key]
        for key in ("HexalithTenantsVersion", "HexalithMemoriesVersion", "HexalithFrontComposerVersion", "HexalithMcpCliVersion")
    }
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

    def build_one(project):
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
        return Receipt(project, receipt_path(directory, project), metadata, started_ns,
                       "catalog" if project == CATALOG_PROJECT else "runtime")

    receipts = {}
    if options.max_parallel <= 1:
        for project in projects:
            receipt = build_one(project)
            if project == INTEGRATION_TESTS and PRIVATE_ADMIN_UI in receipts:
                # The wrapper can rebuild the private owner's static asset manifests.
                record_receipt(root, receipts[PRIVATE_ADMIN_UI], directory, configuration, version, framework, families, build_marker_path)
            record_receipt(root, receipt, directory, configuration, version, framework, families, build_marker_path)
            receipts[project] = receipt
    else:
        # Always qualify the first declared host before launching parallel waves so restore drift stops immediately.
        first = projects[0]
        first_receipt = build_one(first)
        record_receipt(root, first_receipt, directory, configuration, version, framework, families, build_marker_path)
        receipts[first] = first_receipt

        groups, qualification = _parallel_project_waves(projects)

        def run_group(group_projects):
            group_receipts = []
            for project in group_projects:
                receipt = build_one(project)
                record_receipt(root, receipt, directory, configuration, version, framework, families, build_marker_path)
                group_receipts.append((project, receipt))
            return group_receipts

        if groups:
            with concurrent.futures.ThreadPoolExecutor(max_workers=min(options.max_parallel, len(groups))) as executor:
                futures = [executor.submit(run_group, group) for group in groups]
                for future in futures:
                    for project, receipt in future.result():
                        receipts[project] = receipt

        for project in qualification:
            receipt = build_one(project)
            if project == INTEGRATION_TESTS and PRIVATE_ADMIN_UI in receipts:
                record_receipt(root, receipts[PRIVATE_ADMIN_UI], directory, configuration, version, framework, families, build_marker_path)
            record_receipt(root, receipt, directory, configuration, version, framework, families, build_marker_path)
            receipts[project] = receipt

        # Keep receipt map in canonical declared project order for manifest generation.
        receipts = {project: receipts[project] for project in projects}

    # Qualification can rebuild dependencies. Bind their final bytes after all compilers succeed.
    if options.max_parallel <= 1:
        for receipt in receipts.values():
            record_receipt(root, receipt, directory, configuration, version, framework, families, build_marker_path)
    else:
        # Re-record non-integration receipts in parallel, then bind INTEGRATION_TESTS after PRIVATE_ADMIN_UI.
        primary = [receipt for project, receipt in receipts.items() if project != INTEGRATION_TESTS]
        with concurrent.futures.ThreadPoolExecutor(max_workers=min(options.max_parallel, max(1, len(primary)))) as executor:
            futures = [
                executor.submit(record_receipt, root, receipt, directory, configuration, version, framework, families, build_marker_path)
                for receipt in primary
            ]
            for future in futures:
                future.result()
        if INTEGRATION_TESTS in receipts:
            record_receipt(root, receipts[INTEGRATION_TESTS], directory, configuration, version, framework, families, build_marker_path)

    publish_manifest(directory, configuration, version, framework, families, receipts, artifacts,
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
    parser.add_argument("--max-parallel", type=int, default=1)
    options = parser.parse_args()
    if options.max_parallel < 1:
        parser.error("--max-parallel must be at least 1.")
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
    except QualificationError as error:
        print(f"Runtime SDK qualification failed: {error}", file=sys.stderr)
        return 1
    except (OSError, ValueError, KeyError, TypeError) as error:
        print(f"Runtime preparation failed: {error}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
