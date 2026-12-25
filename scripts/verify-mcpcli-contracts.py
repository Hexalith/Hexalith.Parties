#!/usr/bin/env python3
"""Verify a newly packed Parties Contracts candidate using the pinned McpCli tools."""

import argparse
import os
from pathlib import Path
import sys
import tempfile
import xml.etree.ElementTree as ET
import zipfile


ROOT = Path(__file__).resolve().parents[1]
MCPCLI = ROOT / "references/Hexalith.McpCli"
TOOLS = MCPCLI / "tools/conformance-vectors/v1"
PARTIES_CONTRACTS = "Hexalith.Parties.Contracts"


def require_published_approval(receipt: object) -> None:
    """Apply the pinned enrollment metadata policy before reading approved bytes."""
    if not isinstance(receipt, dict):
        raise RuntimeError("The Parties approval receipt must be a JSON object.")
    if receipt.get("status") not in (None, "approved-published-artifact"):
        raise RuntimeError("Parties vectors require published-artifact owner approval.")
    if "artifactHash" in receipt:
        raise RuntimeError("The approval receipt must not bind an artifact hash.")
    package_id = receipt.get("packageId")
    if not isinstance(package_id, str) or package_id.casefold() != PARTIES_CONTRACTS.casefold():
        raise RuntimeError("The approval receipt must bind Hexalith.Parties.Contracts.")
    if receipt.get("module") != "parties":
        raise RuntimeError("The approval receipt must bind the parties module.")
    for key in ("version", "approvalReference"):
        if not isinstance(receipt.get(key), str) or not receipt[key].strip():
            raise RuntimeError(f"The approval receipt requires a nonblank {key}.")


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("artifact", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()

    if not (TOOLS / "verify_artifact.py").is_file():
        parser.error("The root-declared Hexalith.McpCli reference must be checked out.")
    sys.path.insert(0, str(TOOLS))
    from check_enrolled import approved_inventory, approved_vectors
    from validate import _load_json, package_identity, validate_vectors
    from verify_artifact import verify

    historical = sorted((ROOT / "tests/conformance-vectors/mcpcli-v1").glob("*.json"))
    approval_dir = TOOLS / "current/modules" / PARTIES_CONTRACTS
    inventory = MCPCLI / "tools/inventory-coverage/v1/parties-approved.json"
    artifact = args.artifact.resolve()
    try:
        findings = validate_vectors(historical, artifact)
        if findings:
            raise RuntimeError("Historical Parties vector validation failed:\n" + "\n".join(findings))
        approval = _load_json(approval_dir / "approval.json")
        require_published_approval(approval)
        _, candidate_version = package_identity(artifact)
        if approval["version"] != candidate_version:
            print(f"reported: {PARTIES_CONTRACTS}: approval receipt version {approval['version']} differs from "
                  f"the producer candidate version {candidate_version}; reported, not failed.", file=sys.stderr)
        inventory_hash = approved_inventory(inventory, approval)
        vectors = approved_vectors(approval_dir, approval)
        vector_hashes = {
            str(path.resolve()): approval["vectorFilesSha256"][path.relative_to(approval_dir).as_posix()]
            for path in vectors
        }
        unique_ids_version = None
        with zipfile.ZipFile(artifact) as archive:
            nuspec_name = next(name for name in archive.namelist() if name.endswith(".nuspec"))
            nuspec_root = ET.fromstring(archive.read(nuspec_name))
            for dep in nuspec_root.iter():
                if dep.tag.endswith("dependency") and dep.attrib.get("id") == "Hexalith.Commons.UniqueIds":
                    unique_ids_version = dep.attrib.get("version")
                    break
        managed_hooks = (
            "CustomBeforeDirectoryBuildProps",
            "CustomAfterDirectoryBuildProps",
            "CustomAfterMicrosoftCommonProps",
            "CustomBeforeDirectoryBuildTargets",
            "CustomAfterDirectoryBuildTargets",
            "AfterMicrosoftNETSdkTargets",
            "HEXALITH_SOURCE_MAPPING_HASH",
        )
        saved_env = {key: os.environ.get(key) for key in (*managed_hooks, "DOTNET_CLI_TELEMETRY_OPTOUT", "DOTNET_NOLOGO")}
        try:
            for key in managed_hooks:
                os.environ.pop(key, None)
            os.environ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1"
            os.environ["DOTNET_NOLOGO"] = "1"
            with tempfile.TemporaryDirectory(prefix="parties-mcpcli-align-") as align_dir:
                align_props = Path(align_dir) / "align-verifier-dependencies.props"
                project = ET.Element("Project")
                group = ET.SubElement(project, "ItemGroup")
                if unique_ids_version:
                    ET.SubElement(group, "PackageVersion", Update="Hexalith.Commons.UniqueIds",
                                  Version=unique_ids_version)
                # The McpCli 6.0.4 replay host pins 11.0.0. ModelContextProtocol.Core 2.5.0
                # requires 11.1.0. Only adjust that old pin in this disposable verifier.
                ai = ET.SubElement(group, "PackageVersion", Update="Microsoft.Extensions.AI.Abstractions")
                ET.SubElement(ai, "Version", Condition="'%(PackageVersion.Version)' == '11.0.0'").text = "11.1.0"
                ET.ElementTree(project).write(align_props, encoding="utf-8")
                os.environ["CustomAfterDirectoryBuildProps"] = str(align_props)
                verify(MCPCLI, artifact, [path.resolve() for path in vectors], args.output.resolve(), inventory,
                       expected_inventory_hash=inventory_hash, expected_vector_hashes=vector_hashes)
        finally:
            for key, value in saved_env.items():
                if value is None:
                    os.environ.pop(key, None)
                else:
                    os.environ[key] = value
    except (RuntimeError, ValueError, OSError) as exc:
        print(str(exc), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
