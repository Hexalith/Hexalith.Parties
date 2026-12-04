"""Reproduce the closed G5 prerequisite receipt; grants no provider parity."""

from __future__ import annotations

import hashlib
import json
import re
import shlex
import subprocess
import xml.etree.ElementTree as ET
from pathlib import Path

root = Path(__file__).resolve().parents[4]
previous_receipt = "869bd04362f914a05a010c039227f668c8ad903f"
evidence_dir = Path(__file__).resolve().parent


def git(*args: str, cwd: Path = root) -> str:
    return subprocess.check_output(["git", *args], cwd=cwd, text=True).strip()


def sha256(path: Path) -> str:
    return hashlib.sha256(path.read_bytes()).hexdigest()


def first_prop(path: Path, name: str) -> str | None:
    try:
        element = ET.parse(path).find(f".//{name}")
    except ET.ParseError:
        return None
    return None if element is None else element.text


matrix = (root / "_bmad-output/implementation-artifacts/story-8-3-platform-api-prerequisite-matrix.md").read_text()
row = next(line for line in matrix.splitlines() if line.startswith("| Payload protection engine package |"))
assert row.split("|")[3].strip() == "needs-additive-api"
classification = next(
    line for line in matrix.splitlines() if line.startswith("| I2/I19a policy-hook classification |")
)
classification_decision = classification.split("|")[5].strip()
assert classification_decision.startswith("Pending;"), classification_decision

commands = re.findall(r"`(rg -n -F [^`]+|test ! -f [^`]+)`(\s*\(expected no matches\))?", row)
assert len(commands) == 32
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
        original = subprocess.check_output(["git", "show", f"{previous_receipt}:{path}"], cwd=root)
        unchanged = current == original
    except subprocess.CalledProcessError as error:
        unchanged = False
        original = b""
        baseline_comparison[path] = {
            "matches_previous_receipt": False,
            "error": error.stderr.decode() if error.stderr else str(error),
        }
        continue
    baseline_comparison[path] = {"matches_previous_receipt": unchanged}

core = ET.parse(
    root / "references/Hexalith.EventStore/src/Hexalith.EventStore.PayloadProtection/Hexalith.EventStore.PayloadProtection.csproj"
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
}
for key, expected in owner_status.items():
    assert f"{key}: {expected}" in owner_sprint, (key, expected)
assert not (
    root
    / "references/Hexalith.EventStore/_bmad-output/implementation-artifacts/8-11-g5-evidence-and-approval-closure.md"
).exists()

references = {}
for path in sorted(p.name for p in (root / "references").iterdir() if p.is_dir()):
    rel = f"references/{path}"
    listing = git("ls-files", "-s", rel)
    if not listing:
        continue
    pin = listing.split()[1]
    checkout = git("-C", rel, "rev-parse", "HEAD")
    status = git("-C", rel, "status", "--porcelain")
    describe = git("-C", rel, "describe", "--tags", "--always")
    references[path] = {
        "root_gitlink": pin,
        "checkout": checkout,
        "describe": describe,
        "clean": pin == checkout and not status,
        "status_porcelain": status,
    }

selectors = {
    "Directory.Packages.props": first_prop(root / "Directory.Packages.props", "HexalithEventStoreVersion"),
    "references/Hexalith.Builds/Props/Directory.Packages.props": first_prop(
        root / "references/Hexalith.Builds/Props/Directory.Packages.props",
        "HexalithEventStoreVersion",
    ),
}
package_pins = {
    name: first_prop(root / "Directory.Packages.props", name)
    for name in (
        "HexalithEventStoreVersion",
        "HexalithCatalogEventStoreVersion",
        "HexalithCommonsVersion",
        "HexalithTenantsVersion",
        "HexalithFrontComposerVersion",
        "HexalithMemoriesVersion",
    )
}

tools = json.loads((root / ".config/dotnet-tools.json").read_text())
module_cli = tools["tools"]["hexalith.builds.module.cli"]

ledger = (root / "_bmad-output/implementation-artifacts/sprint-status.yaml").read_text()
assert "8-6-projection-and-query-sdk-migration: done" in ledger
assert "8-7-data-protection-extraction: blocked" in ledger
assert all(item["matches_previous_receipt"] for item in baseline_comparison.values())
assert all(item["clean"] for item in references.values())

package = selectors.get("Directory.Packages.props")
gitlink = references.get("Hexalith.EventStore", {}).get("root_gitlink")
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

dirty = git("status", "--porcelain")
payload = {
    "date": "2026-12-01",
    "parties_commit": git("rev-parse", "HEAD"),
    "previous_receipt": previous_receipt,
    "working_tree_dirty": bool(dirty),
    "working_tree_status": dirty,
    "gate": "needs-additive-api",
    "story_status": "blocked",
    "policy_hook_classification": "pending",
    "policy_hook_decision": classification_decision,
    "eventstore_package_tag": package_tag,
    "eventstore_gitlink_vs_package_diverged": diverged,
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
print(json.dumps(payload, indent=2))
evidence_dir.joinpath("audit.json").write_text(json.dumps(payload, indent=2) + "\n")
