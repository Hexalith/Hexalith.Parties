"""Reproduce the closed G5 prerequisite receipt at EventStore 72f56708a; grants no provider parity."""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import shlex
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[4]
previous_receipt = "869bd04362f914a05a010c039227f668c8ad903f"
expected_eventstore_sha = "72f56708a3e5697456453e0a2a8324e30b0cdbb2"
expected_eventstore_package = "5.8.0"
expected_package_pins = {
    "HexalithEventStoreVersion": "5.8.0",
    "HexalithCatalogEventStoreVersion": "$(HexalithEventStoreVersion)",
    "HexalithCommonsVersion": "3.0.4",
    "HexalithTenantsVersion": "8.1.1",
    "HexalithFrontComposerVersion": "6.2.0",
    "HexalithMemoriesVersion": "4.1.4",
}
evidence_dir = Path(__file__).resolve().parent


def git(*args: str, cwd: Path = root, strip_leading: bool = True) -> str:
    output = subprocess.check_output(["git", *args], cwd=cwd, text=True)
    return output.strip() if strip_leading else output.rstrip("\r\n")


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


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


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--write",
        action="store_true",
        help="Write the generated audit payload to audit.json (default is read-only verification).",
    )
    args = parser.parse_args()

    matrix = (root / "_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md").read_text()
    row = next(line for line in matrix.splitlines() if line.startswith("| Payload protection engine package |"))
    assert row.split("|")[3].strip() == "needs-additive-api"
    classification = next(
        line for line in matrix.splitlines() if line.startswith("| I2/I19a policy-hook classification |")
    )
    classification_decision = classification.split("|")[5].strip()
    assert classification_decision.startswith("Pending;"), classification_decision

    commands = re.findall(r"`(rg -n -F [^`]+|test ! -f [^`]+)`(\s*\(expected no matches\))?", row)
    assert len(commands) == 32, len(commands)
    results = []
    for command, absent in commands:
        result = subprocess.run(shlex.split(command), cwd=root, capture_output=True, text=True)
        expected = 1 if absent else 0
        assert result.returncode == expected, (command, result.returncode, result.stderr)
        results.append(
            {
                "command": command,
                "expected_exit": expected,
                "actual_exit": result.returncode,
            }
        )

    story = (root / "_bmad-output/implementation-artifacts/8-7-data-protection-extraction.md").read_text()
    inventory = story.split("### File Ownership and Change Boundaries")[1].split("Likely UPDATE/rebind surfaces")[0]
    paths = re.findall(r"^- `(src/[^`]+\.cs)`", inventory, re.M)
    assert len(paths) == 24 and all((root / path).is_file() for path in paths)
    harness = "tests/Hexalith.Parties.Security.Tests/CryptoKeyManagementCompatibilityHarnessTests.cs"
    assert (root / harness).is_file()
    di_path = "src/Hexalith.Parties/Extensions/PartiesServiceCollectionExtensions.cs"
    di = (root / di_path).read_text()
    markers = [
        "AddSingleton<IKeyStorageBackend, LocalDevKeyStorageBackend>()",
        "AddSingleton<PartyPayloadProtectionService>()",
        "AddSingleton<EventStorePartyPayloadProtectionAdapter>()",
        "AddSingleton<IEventPayloadProtectionService>(sp => sp.GetRequiredService<EventStorePartyPayloadProtectionAdapter>())",
    ]
    assert all(marker in di for marker in markers)

    retained_paths = paths + [harness, di_path]
    baseline_comparison = {}
    for path in retained_paths:
        current = (root / path).read_bytes()
        try:
            original = subprocess.check_output(
                ["git", "show", f"{previous_receipt}:{path}"],
                cwd=root,
                stderr=subprocess.PIPE,
            )
            unchanged = current == original
        except subprocess.CalledProcessError as error:
            unchanged = False
            baseline_comparison[path] = {
                "matches_previous_receipt": False,
                "error": error.stderr.decode() if error.stderr else str(error),
            }
            continue
        baseline_comparison[path] = {"matches_previous_receipt": unchanged}

    core = ET.parse(
        root
        / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/Hexalith.EventStore.PayloadProtection.csproj"
    )
    azure = ET.parse(
        root
        / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection.AzureKeyVault/Hexalith.EventStore.PayloadProtection.AzureKeyVault.csproj"
    )
    assert core.find(".//IsPackable").text == "false"
    assert azure.find(".//IsPackable").text == "false"

    admission = (
        root
        / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/PayloadProtectionServiceCollectionExtensions.cs"
    ).read_text()
    assert 'throw new InvalidOperationException("Payload protection startup admission is unavailable.")' in admission
    server_di = (
        root / "references/Hexalith.EventStore/src/Hexalith.EventStore.Server/Configuration/ServiceCollectionExtensions.cs"
    ).read_text()
    assert "TryAddSingleton<IEventPayloadProtectionService, NoOpEventPayloadProtectionService>()" in server_di

    owner_sprint = (
        root / "references/Hexalith.EventStore/_bmad-output/implementation-artifacts/sprint-status.yaml"
    ).read_text()
    owner_status = {
        "8-6-azure-key-vault-production-adapter-conformance": "in-progress",
        "8-7-server-persistence-and-snapshot-integration": "in-progress",
        "8-8-package-and-release-integration": "backlog",
        "8-9-parties-dual-provider-parity": "backlog",
        "8-10-post-v2-write-rollback-rehearsal": "backlog",
        "8-11-g5-evidence-and-approval-closure": "backlog",
        "8-12-dapr-kubernetes-cryptography-and-wrapped-key-conformance": "done",
    }
    for key, expected in owner_status.items():
        assert re.search(rf"^\s*{re.escape(key)}:\s*{re.escape(expected)}\s*$", owner_sprint, re.M), (key, expected)
    assert not (
        root
        / "references/Hexalith.EventStore/_bmad-output/implementation-artifacts/8-11-g5-evidence-and-approval-closure.md"
    ).exists()

    submodule_entries = git("config", "-f", ".gitmodules", "--get-regexp", r"^submodule\..*\.path$").splitlines()
    submodule_paths = sorted(line.split(None, 1)[1] for line in submodule_entries if line.strip())
    assert submodule_paths, "No submodules declared in root .gitmodules"
    references = {}
    for rel in submodule_paths:
        name = Path(rel).name
        listing = git("ls-files", "-s", rel)
        assert listing, rel
        pin = listing.split()[1]
        head_listing = git("ls-tree", "HEAD", rel)
        committed_pin = head_listing.split()[2] if head_listing else None
        checkout = git("-C", rel, "rev-parse", "HEAD")
        status = git("-C", rel, "status", "--porcelain", strip_leading=False)
        describe = git("-C", rel, "describe", "--tags", "--always")
        references[name] = {
            "root_gitlink": pin,
            "committed_gitlink": committed_pin,
            "checkout": checkout,
            "describe": describe,
            "clean": pin == checkout and not status,
            "status_porcelain": status,
        }

    eventstore_ref = references["Hexalith.EventStore"]
    assert eventstore_ref["root_gitlink"] == expected_eventstore_sha, eventstore_ref
    assert eventstore_ref["checkout"] == expected_eventstore_sha, eventstore_ref
    assert eventstore_ref["clean"], eventstore_ref
    for name, info in references.items():
        assert name == "Hexalith.EventStore" or info["root_gitlink"] == info["committed_gitlink"], (name, info)

    nested_submodule_lines = [
        line
        for line in git("-C", "references/Hexalith.EventStore", "submodule", "status").splitlines()
        if line.strip()
    ]
    nested_initialized = [line for line in nested_submodule_lines if not line.startswith("-")]
    nested_populated_dirs = [
        str(child.relative_to(root))
        for parent in sorted((root / "references/Hexalith.EventStore/references").iterdir())
        if parent.is_dir()
        for child in parent.iterdir()
    ]
    assert not nested_initialized, nested_initialized
    assert not nested_populated_dirs, nested_populated_dirs

    selectors = {
        "Directory.Packages.props": first_prop(root / "Directory.Packages.props", "HexalithEventStoreVersion"),
        "references/Hexalith.Builds/Props/Directory.Packages.props": default_catalog_prop(
            root / "references/Hexalith.Builds/Props/Directory.Packages.props",
            "HexalithEventStoreVersion",
        ),
    }
    assert selectors["Directory.Packages.props"] == expected_eventstore_package, selectors

    package_pins = {
        name: first_prop(root / "Directory.Packages.props", name)
        for name in expected_package_pins
    }
    assert package_pins == expected_package_pins, package_pins

    tools = json.loads((root / ".config/dotnet-tools.json").read_text())
    module_cli = tools["tools"]["hexalith.builds.module.cli"]
    assert module_cli["version"] == "6.9.1" and module_cli["rollForward"] is False, module_cli

    protected_paths_status = git(
        "status",
        "--porcelain",
        "--",
        "src",
        ".config/dotnet-tools.json",
        strip_leading=False,
    )
    assert not protected_paths_status, protected_paths_status

    ledger = (root / "_bmad-output/implementation-artifacts/sprint-status.yaml").read_text()
    for key, expected in (
        ("epic-8", "done"),
        ("8-6-projection-and-query-sdk-migration", "done"),
        ("8-7-data-protection-extraction", "blocked"),
    ):
        assert re.search(rf"^\s*{re.escape(key)}:\s*{re.escape(expected)}\s*$", ledger, re.M), (key, expected)
    crypto_retention_match = re.search(
        r'^\s*action:\s*"Keep Parties crypto/key-management implementation[^"]*"\r?\n'
        r'^\s*owner:\s*"[^"]*"\r?\n'
        r"^\s*status:\s*open\s*$",
        ledger,
        re.M,
    )
    assert crypto_retention_match is not None, "Epic 7 crypto-retention action is not status: open"

    deferred_work = (root / "_bmad-output/implementation-artifacts/deferred-work.md").read_text()
    dw97_match = re.search(r"^### DW-97:.*?(?=^### DW-|\Z)", deferred_work, re.M | re.S)
    assert dw97_match is not None and re.search(r"^status:\s*open\s*$", dw97_match.group(0), re.M), "DW-97 is not open"

    assert all(item["matches_previous_receipt"] for item in baseline_comparison.values())
    assert all(item["clean"] for item in references.values())

    package = selectors.get("Directory.Packages.props")
    gitlink = eventstore_ref["root_gitlink"]
    package_tag = None
    if package:
        for candidate in (package, f"v{package}"):
            result = subprocess.run(
                ["git", "-C", str(root / "references/Hexalith.EventStore"), "rev-parse", f"{candidate}^{{commit}}"],
                capture_output=True,
                text=True,
            )
            if result.returncode == 0:
                package_tag = result.stdout.strip()
                break
    diverged = package_tag is None or gitlink != package_tag

    dirty = git("status", "--porcelain", strip_leading=False)
    payload = {
        "date": "2026-12-01",
        "parties_commit": git("rev-parse", "HEAD"),
        "previous_receipt": previous_receipt,
        "expected_eventstore_sha": expected_eventstore_sha,
        "expected_eventstore_package": expected_eventstore_package,
        "working_tree_dirty": bool(dirty),
        "working_tree_status": dirty,
        "protected_paths_clean": True,
        "gate": "needs-additive-api",
        "story_status": "blocked",
        "dw_97_status": "open",
        "epic_7_crypto_retention_status": "open",
        "policy_hook_classification": "pending",
        "policy_hook_decision": classification_decision,
        "eventstore_package_tag": package_tag,
        "eventstore_gitlink_vs_package_diverged": diverged,
        "eventstore_nested_submodules_initialized": nested_initialized,
        "source_identities": references,
        "package_selectors": selectors,
        "package_pins": package_pins,
        "module_cli": module_cli,
        "owner_sprint_status": owner_status,
        "payload_protection_packable": False,
        "server_defaults_to_noop": True,
        "enabled_true_admission": "unavailable",
        "interaction_payload_protection_extensions_present": (
            root
            / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/InteractionPayloadProtectionServiceCollectionExtensions.cs"
        ).is_file(),
        "matrix_checks": results,
        "retained_files": {path: sha256(root / path) for path in paths},
        "harness_and_di": {path: sha256(root / path) for path in retained_paths[-2:]},
        "baseline_comparison": baseline_comparison,
        "local_di_markers": markers,
        "product_or_dual_provider_parity_credited": False,
    }
    rendered = json.dumps(payload, indent=2) + "\n"
    print(rendered, end="")
    if args.write:
        with evidence_dir.joinpath("audit.json").open("w", encoding="utf-8", newline="\r\n") as handle:
            handle.write(rendered)


if __name__ == "__main__":
    main()
