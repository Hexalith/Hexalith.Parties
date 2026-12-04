"""Reproduce the closed Story 8.8 runtime-boundary receipt at Parties 761655e8; grants no adoption or rollback-deletion authority."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[4]
baseline_commit = "761655e80c89334f97defccf92e5a9ea40c63d9b"
evidence_dir = Path(__file__).resolve().parent

expected_submodules = {
    "Hexalith.AI.Tools": "cf31b84df92786c37593b6d3d31a27cde1366cf7",
    "Hexalith.Builds": "6d560cb3726c95ce3d2a574cb2bf692d8dda6223",
    "Hexalith.CiCd": "1a324ddd652828e6878066e93f8dae174370e51c",
    "Hexalith.Commons": "15c616edc7b0a3f7d4360fff3456f6e92445a081",
    "Hexalith.EventStore": "72f56708a3e5697456453e0a2a8324e30b0cdbb2",
    "Hexalith.FrontComposer": "b75bcdf59345cda130bc84feff8231e9f5240ee0",
    "Hexalith.McpCli": "4dea2534d4b5e20765acb16753f884e43bb6160d",
    "Hexalith.Memories": "85b44f3118ca568ef7b66ef132b2512c635da081",
    "Hexalith.Platform": "e1be7961807b90743f46f5cb88c44540e200e258",
    "Hexalith.PolymorphicSerializations": "225b7ddfea73b69be5f168c58544d615f20b3776",
    "Hexalith.Tenants": "a8a1c272abf973c5363db41f90f14a1d73f6ab53",
}

expected_package_pins = {
    "HexalithEventStoreVersion": "5.8.0",
    "HexalithCatalogEventStoreVersion": "$(HexalithEventStoreVersion)",
    "HexalithCommonsVersion": "3.0.4",
    "HexalithTenantsVersion": "8.1.1",
    "HexalithFrontComposerVersion": "6.2.0",
    "HexalithMemoriesVersion": "4.1.4",
    "HexalithAspireAppHostSdkVersion": "17.0.0",
}

expected_evaluated_release_properties = {
    "TargetFramework": "net11.0",
    "HexalithEventStoreVersion": "5.8.0",
    "HexalithCatalogEventStoreVersion": "5.8.0",
    "HexalithCommonsVersion": "3.0.4",
    "HexalithTenantsVersion": "8.1.1",
    "HexalithFrontComposerVersion": "6.2.0",
    "HexalithMemoriesVersion": "4.1.4",
    "HexalithMcpCliVersion": "5.0.1",
    "HexalithAspireAppHostSdkVersion": "17.0.0",
    "HexalithEventStoreFromSource": "",
    "HexalithCommonsFromSource": "",
    "HexalithFrontComposerFromSource": "",
    "HexalithTenantsFromSource": "",
    "HexalithMemoriesFromSource": "",
    "UseHexalithProjectReferences": "false",
    "UseNuGetDeps": "true",
}

expected_evaluated_package_mode_properties = {
    "TargetFramework": "net11.0",
    "HexalithSourceMappingMode": "package",
    "HexalithEventStoreVersion": "5.8.0",
    "HexalithCatalogEventStoreVersion": "5.8.0",
    "HexalithCommonsVersion": "3.0.5",
    "HexalithTenantsVersion": "8.1.1",
    "HexalithFrontComposerVersion": "6.2.0",
    "HexalithMemoriesVersion": "4.1.4",
    "HexalithMcpCliVersion": "5.0.1",
    "HexalithAspireAppHostSdkVersion": "17.0.0",
    "HexalithEventStoreFromSource": "",
    "HexalithCommonsFromSource": "",
    "HexalithFrontComposerFromSource": "",
    "HexalithTenantsFromSource": "",
    "HexalithMemoriesFromSource": "",
    "UseHexalithProjectReferences": "false",
    "UseNuGetDeps": "true",
}

expected_builds_catalog = {
    "HexalithEventStoreVersion": "5.8.0",
    "HexalithCommonsVersion": "3.0.5",
    "HexalithTenantsVersion": "8.1.2",
    "HexalithFrontComposerVersion": "6.4.0",
    "HexalithMemoriesVersion": "4.1.5",
    "HexalithMcpCliVersion": "5.0.1",
}

retained_local_files = [
    "src/Hexalith.Parties.Client/HttpPartiesCommandClient.cs",
    "src/Hexalith.Parties.Client/HttpPartiesQueryClient.cs",
    "src/Hexalith.Parties.Client/Extensions/PartiesClientServiceCollectionExtensions.cs",
    "src/Hexalith.Parties.Client/Paging/PartiesPagedResultAdapter.cs",
    "src/Hexalith.Parties.Client/PartiesClientOptions.cs",
    "src/Hexalith.Parties.Client/PartiesClientException.cs",
    "src/Hexalith.Parties.Mcp/Program.cs",
    "src/Hexalith.Parties.Mcp/McpContextForwardingHandler.cs",
    "src/Hexalith.Parties.Mcp/PartiesMcpRequestContext.cs",
    "src/Hexalith.Parties.Mcp/Tools/PartiesMcpTools.cs",
    "src/Hexalith.Parties.AdminPortal/Services/AdminPortalEventStoreAdminLinks.cs",
    "src/Hexalith.Parties.AdminPortal/Services/PartiesAdminPortalApiClient.cs",
    "src/Hexalith.Parties.Authentication/PartiesClaimsTransformation.cs",
    "src/Hexalith.Parties.Authentication/Hexalith.Parties.Authentication.csproj",
    "src/Hexalith.Parties.AppHost/Program.cs",
    "src/Hexalith.Parties.AppHost/DaprComponents/accesscontrol.parties.yaml",
    "src/Hexalith.Parties/Program.cs",
    "src/Hexalith.Parties/HealthChecks/PartiesHealthCheckExtensions.cs",
    "src/Hexalith.Parties/HealthChecks/DaprSidecarHealthCheck.cs",
    "src/Hexalith.Parties/HealthChecks/DaprStateStoreHealthCheck.cs",
    "src/Hexalith.Parties/HealthChecks/DaprPubSubHealthCheck.cs",
    "src/Hexalith.Parties/Middleware/DegradedResponseMiddleware.cs",
]

protected_paths = [
    "src",
    "tests",
    "scripts",
    "Hexalith.Parties.slnx",
    "Hexalith.Parties.Standalone.slnx",
    ".gitmodules",
    "Directory.Build.props",
    "Directory.Build.targets",
    "Directory.Packages.props",
    "Directory.Solution.targets",
    ".config/dotnet-tools.json",
    "global.json",
]


def git(*args: str, cwd: Path = root, strip_leading: bool = True) -> str:
    output = subprocess.check_output(["git", *args], cwd=cwd, text=True, stderr=subprocess.PIPE)
    return output.strip() if strip_leading else output.rstrip("\r\n")


def first_prop(path: Path, name: str) -> str | None:
    try:
        element = ET.parse(path).find(f".//{name}")
    except ET.ParseError:
        return None
    return None if element is None else element.text


def default_catalog_prop(path: Path, name: str) -> str | None:
    """Return the top-level PropertyGroup value (skipping Choose/When overrides)."""
    try:
        project = ET.parse(path).getroot()
    except ET.ParseError:
        return None
    for group in project.findall("PropertyGroup"):
        element = group.find(name)
        if element is not None and element.text:
            return element.text
    return None


def rg_fixed(pattern: str, *targets: str) -> list[str]:
    result = subprocess.run(
        ["rg", "-n", "-F", pattern, *targets],
        cwd=root,
        capture_output=True,
        text=True,
    )
    assert result.returncode in (0, 1), (pattern, targets, result.returncode, result.stderr)
    return [line for line in result.stdout.splitlines() if line]


def matrix_row_status(matrix_text: str, surface: str) -> str:
    start_marker = "<!-- platform-api-prerequisite-matrix:start -->"
    end_marker = "<!-- platform-api-prerequisite-matrix:end -->"
    assert start_marker in matrix_text and end_marker in matrix_text, "Matrix markers missing"
    section = matrix_text.split(start_marker, 1)[1].split(end_marker, 1)[0]
    prefix = f"| {surface} |"
    matches = [line for line in section.splitlines() if line.startswith(prefix)]
    assert len(matches) == 1, (surface, len(matches))
    return matches[0].split("|")[3].strip()


def i20_row_decision(matrix_text: str, decision_name: str) -> str:
    heading = "### I20 approval table"
    assert heading in matrix_text, "I20 heading missing"
    after_heading = matrix_text.split(heading, 1)[1]
    section = re.split(r"\r?\n##", after_heading, maxsplit=1)[0]
    prefix = f"| {decision_name} |"
    matches = [line for line in section.splitlines() if line.startswith(prefix)]
    assert len(matches) == 1, (decision_name, len(matches))
    return matches[0].split("|")[5].strip()


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--write",
        action="store_true",
        help="Write the generated deterministic audit payload to audit.json (default verifies on-disk audit.json read-only).",
    )
    args = parser.parse_args()

    # 1. Discover and verify all 11 root submodules via .gitmodules
    submodule_entries = git("config", "-f", ".gitmodules", "--get-regexp", r"^submodule\..*\.path$").splitlines()
    submodule_paths = sorted(line.split(None, 1)[1] for line in submodule_entries if line.strip())
    assert len(submodule_paths) == len(expected_submodules), (len(submodule_paths), submodule_paths)

    references: dict[str, dict[str, object]] = {}
    nested_summary: dict[str, dict[str, object]] = {}
    for rel in submodule_paths:
        name = Path(rel).name
        assert name in expected_submodules, name
        listing = git("ls-files", "-s", rel)
        assert listing, rel
        pin = listing.split()[1]
        head_listing = git("ls-tree", "HEAD", rel)
        committed_pin = head_listing.split()[2] if head_listing else None
        checkout = git("-C", rel, "rev-parse", "HEAD")
        status = git("-C", rel, "status", "--porcelain", strip_leading=False)
        describe = git("-C", rel, "describe", "--tags", "--always")

        expected_sha = expected_submodules[name]
        assert pin == expected_sha, (name, pin, expected_sha)
        assert committed_pin == expected_sha, (name, committed_pin, expected_sha)
        assert checkout == expected_sha, (name, checkout, expected_sha)
        assert status == "", (name, status)

        references[name] = {
            "path": rel,
            "root_gitlink": pin,
            "committed_gitlink": committed_pin,
            "checkout": checkout,
            "describe": describe,
            "clean": pin == checkout and committed_pin == pin and status == "",
            "status_porcelain": status,
        }

        # Zero nested submodules across all 11 root submodules (recursive status + all .gitmodules paths + references/)
        nested_lines = [
            line
            for line in git("-C", rel, "submodule", "status", "--recursive", strip_leading=False).splitlines()
            if line.strip()
        ]
        nested_initialized = [line for line in nested_lines if not line.startswith("-")]
        nested_populated: set[str] = set()
        nested_gitmodules = root / rel / ".gitmodules"
        declared_nested_paths: list[str] = []
        if nested_gitmodules.is_file():
            gm_out = git(
                "-C",
                rel,
                "config",
                "-f",
                ".gitmodules",
                "--get-regexp",
                r"^submodule\..*\.path$",
            )
            declared_nested_paths = sorted(line.split(None, 1)[1] for line in gm_out.splitlines() if line.strip())
            for nested_rel in declared_nested_paths:
                nested_dir = root / rel / nested_rel
                if nested_dir.is_dir():
                    for child in nested_dir.iterdir():
                        nested_populated.add(str(child.relative_to(root)))
        ref_dir = root / rel / "references"
        if ref_dir.is_dir():
            for parent in sorted(ref_dir.iterdir()):
                if parent.is_dir():
                    for child in parent.iterdir():
                        nested_populated.add(str(child.relative_to(root)))
        nested_populated_list = sorted(nested_populated)
        assert not nested_initialized, (rel, nested_initialized)
        assert not nested_populated_list, (rel, nested_populated_list)
        nested_summary[name] = {
            "declared": len(nested_lines),
            "gitmodules_declared": len(declared_nested_paths),
            "initialized": nested_initialized,
            "populated_dirs": nested_populated_list,
        }

    # 2. Verify cohort pins, evaluated MSBuild properties, SDK, TargetFramework, and module CLI
    global_json = json.loads((root / "global.json").read_text(encoding="utf-8"))
    sdk_version = global_json["sdk"]["version"]
    assert sdk_version == "11.0.100", sdk_version

    target_framework = first_prop(root / "Directory.Build.props", "TargetFramework")
    treat_warnings_as_errors = first_prop(root / "Directory.Build.props", "TreatWarningsAsErrors")
    assert target_framework == "net11.0", target_framework
    assert treat_warnings_as_errors == "true", treat_warnings_as_errors

    package_pins = {
        name: first_prop(root / "Directory.Packages.props", name)
        for name in expected_package_pins
    }
    assert package_pins == expected_package_pins, package_pins

    msbuild_release = json.loads((evidence_dir / "msbuild-release.properties.json").read_text(encoding="utf-8"))[
        "Properties"
    ]
    for key, expected_val in expected_evaluated_release_properties.items():
        assert msbuild_release.get(key) == expected_val, (key, msbuild_release.get(key), expected_val)

    msbuild_pkg_mode = json.loads(
        (evidence_dir / "msbuild-release-package-mode.properties.json").read_text(encoding="utf-8")
    )["Properties"]
    for key, expected_val in expected_evaluated_package_mode_properties.items():
        assert msbuild_pkg_mode.get(key) == expected_val, (key, msbuild_pkg_mode.get(key), expected_val)

    builds_catalog_path = root / "references/Hexalith.Builds/Props/Directory.Packages.props"
    builds_catalog = {
        name: default_catalog_prop(builds_catalog_path, name)
        for name in expected_builds_catalog
    }
    assert builds_catalog == expected_builds_catalog, builds_catalog

    tools = json.loads((root / ".config/dotnet-tools.json").read_text(encoding="utf-8"))
    module_cli = tools["tools"]["hexalith.builds.module.cli"]
    assert module_cli["version"] == "6.9.1" and module_cli["rollForward"] is False, module_cli

    # 3. Verify Story 8.3 matrix statuses & all 9 Pending I20 entries
    matrix = (root / "_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md").read_text(
        encoding="utf-8"
    )
    expected_matrix_statuses = {
        "EventStore degraded response and DAPR health checks": "needs-additive-api",
        "Payload protection engine package": "needs-additive-api",
        "EventStore client envelopes/freshness/error codes": "needs-additive-api",
        "Tenant claims transformation": "needs-additive-api",
        "Aspire publish helpers": "needs-additive-api",
        "MCP, deep-link, and search probes": "needs-additive-api",
        "Commons HTTP helpers": "available",
        "Builds shared props/targets": "available",
        "Package publishing/source-mode CI": "available",
    }
    actual_matrix_statuses = {
        surface: matrix_row_status(matrix, surface)
        for surface in expected_matrix_statuses
    }
    assert actual_matrix_statuses == expected_matrix_statuses, actual_matrix_statuses

    i20_pending_rows = [
        "I1 route-list change",
        "I1a successor AppHost and deferral re-approval",
        "I2/I19a policy-hook classification",
        "I5/I7 intentional public/certificate versioning and erasure doors",
        "I10 freshness dialect",
        "I17 activation handover",
        "I18 successor tests",
        "I19 store reclassification / class-(b) test set",
        "§2 divergence from Epic 7",
    ]
    i20_decisions = {name: i20_row_decision(matrix, name) for name in i20_pending_rows}
    for name, decision in i20_decisions.items():
        assert decision.startswith("Pending;"), (name, decision)

    # 4. Upstream 8.8 gap assertions
    # G1/G2: EventStore DomainService lacks degraded GET middleware and sidecar/pubsub checks
    domain_service_dir = "references/Hexalith.EventStore/src/Hexalith.EventStore.DomainService"
    assert rg_fixed("AddEventStoreDomainStateStoreHealthCheck", domain_service_dir)
    assert not rg_fixed("DegradedResponseMiddleware", domain_service_dir)
    assert not rg_fixed("X-Service-Degraded", domain_service_dir)
    assert not rg_fixed("DaprSidecarHealthCheck", domain_service_dir)
    assert not rg_fixed("DaprPubSubHealthCheck", domain_service_dir)

    # G6: EventStore.Client lacks requestCustomizer and redaction
    es_client_dir = "references/Hexalith.EventStore/src/Hexalith.EventStore.Client"
    assert not rg_fixed("requestCustomizer", es_client_dir)
    assert not rg_fixed("RequestCustomizer", es_client_dir)
    assert not rg_fixed("Redact", es_client_dir)

    # Commons HTTP: BoundedProblemDetailsReader passes raw response stream to JsonDocument.ParseAsync without JsonDocumentOptions/MaxDepth; HttpCorrelation uses Guid.TryParse
    bounded_reader = (
        root / "references/Hexalith.Commons/src/libraries/Hexalith.Commons.Http/BoundedProblemDetailsReader.cs"
    ).read_text(encoding="utf-8")
    http_correlation = (
        root / "references/Hexalith.Commons/src/libraries/Hexalith.Commons.Http/HttpCorrelation.cs"
    ).read_text(encoding="utf-8")
    assert re.search(
        r"JsonDocument\.ParseAsync\(\s*await\s+response\.Content\.ReadAsStreamAsync\(",
        bounded_reader,
    ), "Expected unbounded ReadAsStreamAsync passed directly to JsonDocument.ParseAsync"
    assert "JsonDocumentOptions" not in bounded_reader
    assert "MaxDepth" not in bounded_reader
    assert "Guid.TryParse(" in http_correlation

    # G7/G9: no EventStore.Authentication pkg, internal TenantClaimType, no AggregateIdentity.IsValid(string) / UniqueIdHelper.IsValidUlid(string)
    es_auth_pkg_exists = (root / "references/Hexalith.EventStore/src/Hexalith.EventStore.Authentication").exists()
    assert not es_auth_pkg_exists
    es_claims = (
        root / "references/Hexalith.EventStore/src/Hexalith.EventStore/Authentication/EventStoreClaimsTransformation.cs"
    ).read_text(encoding="utf-8")
    assert 'internal const string TenantClaimType = "eventstore:tenant";' in es_claims
    agg_identity = (
        root / "references/Hexalith.EventStore/src/Hexalith.EventStore.Contracts/Identity/AggregateIdentity.cs"
    ).read_text(encoding="utf-8")
    assert "IsValid(" not in agg_identity
    unique_id = (
        root / "references/Hexalith.Commons/src/libraries/Hexalith.Commons.UniqueIds/UniqueIdHelper.cs"
    ).read_text(encoding="utf-8")
    assert "IsValidUlid(" not in unique_id

    # G8-A: ValidAudiences env key mismatch
    es_security = (
        root / "references/Hexalith.EventStore/src/Hexalith.EventStore.Aspire/HexalithEventStoreSecurityExtensions.cs"
    ).read_text(encoding="utf-8")
    parties_apphost = (root / "src/Hexalith.Parties.AppHost/Program.cs").read_text(encoding="utf-8")
    assert "Authentication__JwtBearer__ValidAudiences__" in es_security
    assert "Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__" not in es_security
    assert "Authentication__JwtBearer__TokenValidationParameters__ValidAudiences__0" in parties_apphost

    # G8-B: EventStore.Client exposes generic gateway client registration only
    es_reg = (
        root / "references/Hexalith.EventStore/src/Hexalith.EventStore.Client/Registration/EventStoreServiceCollectionExtensions.cs"
    ).read_text(encoding="utf-8")
    assert "AddEventStoreGatewayClient(" in es_reg
    assert "AddEventStoreDaprServiceInvocation(" in es_reg
    assert "AddEventStoreCommandClient" not in es_reg
    assert "AddEventStoreQueryClient" not in es_reg

    # G8-C: FrontComposer.AppHost and Platform apphost/src omit parties-mcp, standalone parties-ui, accesscontrol.parties.yaml, PUBLISH_TARGET
    g8c_targets = [
        "references/Hexalith.FrontComposer/src/Hexalith.FrontComposer.AppHost",
        "references/Hexalith.Platform/apphost.cs",
        "references/Hexalith.Platform/src",
    ]
    g8c_markers = ["parties-mcp", "parties-ui", "accesscontrol.parties.yaml", "PUBLISH_TARGET"]
    for marker in g8c_markers:
        assert not rg_fixed(marker, *g8c_targets), (marker, g8c_targets)

    # G11-A / PS05: McpCli enrolls Parties.Contracts but keeps PS05 retirement-blocked with scoped SM-3 deadline 2027-02-05; FrontComposer.Mcp has no outbound relay handler
    mcpcli_csproj = (root / "references/Hexalith.McpCli/src/Hexalith.McpCli/Hexalith.McpCli.csproj").read_text(
        encoding="utf-8"
    )
    assert 'Include="Hexalith.Parties.Contracts" HexalithContracts="true"' in mcpcli_csproj
    mcpcli_status = (root / "references/Hexalith.McpCli/docs/release/migration-status.md").read_text(encoding="utf-8")
    ps05_matches = [line for line in mcpcli_status.splitlines() if line.startswith("| PS05 |")]
    assert len(ps05_matches) == 1, len(ps05_matches)
    assert "Retirement blocked by G01–G06" in ps05_matches[0], ps05_matches[0]
    assert re.search(
        r"for Parties;\s*SM-3 remains pending,\s*not\s+met,\s*with deadline\s+\*\*2027-02-05\*\*",
        mcpcli_status,
    ), "Scoped Parties SM-3 2027-02-05 deadline not found"
    fc_mcp_dir = "references/Hexalith.FrontComposer/src/Hexalith.FrontComposer.Mcp"
    assert not rg_fixed("DelegatingHandler", fc_mcp_dir)
    assert not rg_fixed("McpContextForwarding", fc_mcp_dir)

    # G11-B/C: FrontComposer, Platform, and Commons.Http lack EventStore Admin link builder and bounded named-health capability probe
    g11bc_targets = [
        "references/Hexalith.FrontComposer/src",
        "references/Hexalith.Platform/src",
        "references/Hexalith.Commons/src/libraries/Hexalith.Commons.Http",
    ]
    for marker in ("BuildCorrelationLink", "AdminLinks", "RichSearch", "NamedHealth"):
        assert not rg_fixed(marker, *g11bc_targets), (marker, g11bc_targets)

    # Builds: inspect Hexalith.Build.props, Props/Directory.Packages.props, Props/ContainerProvenance.targets, and Props/Logging.Build.targets for concrete parity deltas
    builds_props = (root / "references/Hexalith.Builds/Hexalith.Build.props").read_text(encoding="utf-8")
    builds_packages = builds_catalog_path.read_text(encoding="utf-8")
    builds_container_targets = (root / "references/Hexalith.Builds/Props/ContainerProvenance.targets").read_text(
        encoding="utf-8"
    )
    builds_logging_targets = (root / "references/Hexalith.Builds/Props/Logging.Build.targets").read_text(
        encoding="utf-8"
    )
    parties_build_props = (root / "Directory.Build.props").read_text(encoding="utf-8")
    parties_build_targets = (root / "Directory.Build.targets").read_text(encoding="utf-8")

    # Hexalith.Build.props lacks local root probing, cohort DefineConstants, and does not import ContainerProvenance.targets
    for missing in ("Hexalith1BuildPackageProps", "HEXALITH_EVENTSTORE_CATALOG_API", "ContainerProvenance.targets"):
        assert missing not in builds_props, missing
    assert "ContainerProvenance.targets" not in builds_packages

    # Props/ContainerProvenance.targets defines ValidateContainerProvenanceCreated + RebindContainerProvenanceLabels but lacks Parties' full ValidateContainerProvenanceInputs SHA/SemVer/tag/HTTPS-URL rules
    assert 'Name="ValidateContainerProvenanceCreated"' in builds_container_targets
    assert 'Name="RebindContainerProvenanceLabels"' in builds_container_targets
    assert 'Name="ValidateContainerProvenanceInputs"' in parties_build_targets
    for missing_rule in (
        "ValidateContainerProvenanceInputs",
        "ContainerImageTag",
        "_ContainerProvenanceHttpsUrlPattern",
        "^[0-9a-f]{40}$",
    ):
        assert missing_rule not in builds_container_targets, missing_rule

    # Props/Logging.Build.targets removes Microsoft.Extensions.Logging.Generators (opposite of Parties removing Microsoft.Gen.Logging)
    assert 'Name="HexalithRemoveReplacedLoggingSourceGenerator"' in builds_logging_targets
    assert "%(Analyzer.Filename)' == 'Microsoft.Extensions.Logging.Generators'" in builds_logging_targets
    assert 'Name="RemoveDuplicateLoggingSourceGenerator"' in parties_build_props
    assert "%(Filename)' == 'Microsoft.Gen.Logging'" in parties_build_props

    # Observed Standalone.slnx default-mode cohort conflict: RuntimeArtifacts (when HexalithSourceMappingMode != 'package') compiles Tenants whose Directory.Build.targets requires McpCli 5.0.0 vs Builds default 5.0.1
    runtime_artifacts = (root / "tests/Hexalith.Parties.RuntimeArtifacts/Hexalith.Parties.RuntimeArtifacts.csproj").read_text(
        encoding="utf-8"
    )
    assert "'$(HexalithSourceMappingMode)' != 'package'" in runtime_artifacts
    tenants_targets = (root / "references/Hexalith.Tenants/Directory.Build.targets").read_text(encoding="utf-8")
    assert "'$(HexalithMcpCliVersion)' != '5.0.0'" in tenants_targets

    # G5/8.7 blocked check (safe XML access + AzureKeyVault + release-packages.json + EventStore sprint-status.yaml)
    es_payload_core_packable = first_prop(
        root
        / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/Hexalith.EventStore.PayloadProtection.csproj",
        "IsPackable",
    )
    es_payload_akv_packable = first_prop(
        root
        / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection.AzureKeyVault/Hexalith.EventStore.PayloadProtection.AzureKeyVault.csproj",
        "IsPackable",
    )
    assert es_payload_core_packable == "false", es_payload_core_packable
    assert es_payload_akv_packable == "false", es_payload_akv_packable

    es_release_packages = (root / "references/Hexalith.EventStore/tools/release-packages.json").read_text(
        encoding="utf-8"
    )
    assert "Hexalith.EventStore.PayloadProtection" not in es_release_packages

    es_owner_sprint = (
        root / "references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml"
    ).read_text(encoding="utf-8")
    expected_owner_g5_status = {
        "8-6-azure-key-vault-production-adapter-conformance": "in-progress",
        "8-7-server-persistence-and-snapshot-integration": "in-progress",
        "8-8-package-and-release-integration": "backlog",
        "8-9-parties-dual-provider-parity": "backlog",
        "8-10-post-v2-write-rollback-rehearsal": "backlog",
        "8-11-g5-evidence-and-approval-closure": "backlog",
        "8-12-dapr-kubernetes-cryptography-and-wrapped-key-conformance": "done",
    }
    for key, expected in expected_owner_g5_status.items():
        assert re.search(rf"^\s*{re.escape(key)}:\s*{re.escape(expected)}\s*$", es_owner_sprint, re.M), (key, expected)
    assert not (
        root
        / "references/Hexalith.EventStore/_bmad-output/implementation-artifacts/8-11-g5-evidence-and-approval-closure.md"
    ).exists()

    # 5. Verify retained local files exist and match baseline_commit byte-for-byte
    retained_hashes: dict[str, str] = {}
    baseline_comparison: dict[str, dict[str, object]] = {}
    for path in retained_local_files:
        full_path = root / path
        assert full_path.is_file(), path
        current_bytes = full_path.read_bytes()
        retained_hashes[path] = hashlib.sha256(current_bytes).hexdigest()
        original_bytes = subprocess.check_output(
            ["git", "show", f"{baseline_commit}:{path}"],
            cwd=root,
            stderr=subprocess.PIPE,
        )
        matches = current_bytes == original_bytes
        assert matches, path
        baseline_comparison[path] = {"matches_baseline": matches}

    # 6. Verify protected paths are clean in both working tree AND committed diff since baseline_commit
    protected_paths_status = git(
        "status",
        "--porcelain",
        "--",
        *protected_paths,
        strip_leading=False,
    )
    assert protected_paths_status == "", protected_paths_status
    protected_paths_diff = git(
        "diff",
        "--name-only",
        baseline_commit,
        "--",
        *protected_paths,
        strip_leading=False,
    )
    assert protected_paths_diff == "", protected_paths_diff

    # 7. Verify anchored sprint-status.yaml and deferred-work.md tracking states (bounded at any markdown heading)
    sprint_status = (root / "_bmad-output/implementation-artifacts/sprint-status.yaml").read_text(encoding="utf-8")
    for key, expected in (
        ("epic-8", "done"),
        ("8-6-projection-and-query-sdk-migration", "done"),
        ("8-7-data-protection-extraction", "blocked"),
        ("8-8-client-mcp-apphost-build-and-deploy-cleanup", "blocked"),
    ):
        assert re.search(rf"^\s*{re.escape(key)}:\s*{re.escape(expected)}\s*$", sprint_status, re.M), (key, expected)

    deferred_work = (root / "_bmad-output/implementation-artifacts/deferred-work.md").read_text(encoding="utf-8")
    for dw_id in ("DW-97", "DW-98"):
        dw_match = re.search(rf"^### {dw_id}:.*?(?=^#{{1,6}}\s|\Z)", deferred_work, re.M | re.S)
        assert dw_match is not None and re.search(r"^status:\s*open\s*$", dw_match.group(0), re.M), f"{dw_id} is not open"

    payload = {
        "date": "2026-12-01",
        "baseline_commit": baseline_commit,
        "protected_paths": protected_paths,
        "protected_paths_clean": True,
        "protected_paths_unchanged_since_baseline": True,
        "story_8_7_status": "blocked",
        "story_8_8_status": "blocked",
        "epic_8_status": "done",
        "dw_97_status": "open",
        "dw_98_status": "open",
        "sdk_version": sdk_version,
        "target_framework": target_framework,
        "treat_warnings_as_errors": True,
        "package_pins": package_pins,
        "evaluated_release_properties": msbuild_release,
        "evaluated_release_package_mode_properties": msbuild_pkg_mode,
        "builds_default_catalog": builds_catalog,
        "module_cli": module_cli,
        "matrix_statuses": actual_matrix_statuses,
        "i20_pending_decisions": i20_decisions,
        "eventstore_owner_g5_sprint_status": expected_owner_g5_status,
        "source_identities": references,
        "nested_submodules": nested_summary,
        "upstream_gaps_confirmed": {
            "g1_g2_domainservice_missing_degraded_and_sidecar_pubsub_checks": True,
            "g5_payload_protection_core_packable": False,
            "g5_payload_protection_akv_packable": False,
            "g5_payload_protection_in_release_packages": False,
            "g5_owner_8_11_closure_present": False,
            "g6_eventstore_client_lacks_customizer_and_redaction": True,
            "commons_http_unbounded_problemdetails_stream_and_guid_correlation": True,
            "g7_g9_auth_pkg_missing_internal_claim_no_validators": True,
            "g8_a_valid_audiences_env_key_mismatch": True,
            "g8_b_client_lacks_granular_module_registration": True,
            "g8_c_platform_and_frontcomposer_omit_parties_mcp_ui_acl_publish": True,
            "g11_a_frontcomposer_mcp_lacks_outbound_relay": True,
            "g11_bc_frontcomposer_platform_commons_lack_links_and_named_health": True,
            "mcpcli_ps05_enrolled_but_retirement_blocked_sm3_2027_02_05": True,
            "builds_lacks_local_probes_cohort_defines_and_container_provenance_import": True,
            "builds_container_provenance_targets_lacks_sha_semver_tag_https_url_rules": True,
            "builds_logging_targets_removes_framework_generator_opposite_of_parties": True,
            "standalone_slnx_default_mode_tenants_mcpcli_version_conflict_5_0_1_vs_5_0_0": True,
        },
        "retained_local_files": retained_hashes,
        "baseline_comparison": baseline_comparison,
        "replacement_or_switchback_parity_credited": False,
    }
    rendered = json.dumps(payload, indent=2) + "\n"
    audit_json_path = evidence_dir / "audit.json"
    if args.write:
        with audit_json_path.open("w", encoding="utf-8", newline="\r\n") as handle:
            handle.write(rendered)
    else:
        assert audit_json_path.is_file(), f"Missing {audit_json_path}; run with --write first."
        on_disk = audit_json_path.read_text(encoding="utf-8").replace("\r\n", "\n")
        assert on_disk == rendered, "On-disk audit.json differs from live audit output; rerun with --write to inspect drift."
    print(rendered, end="")


if __name__ == "__main__":
    main()
