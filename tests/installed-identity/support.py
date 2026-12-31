import json
import os
import sys
from pathlib import Path
from datetime import timedelta

sys.path.insert(0, str(Path("eng/installed-identity").resolve()))
import verify
import scenarios
import gate
from gate import digest, now, sha, HERE, MODES


def inventory():
    start = scenarios.stamp(now() - timedelta(seconds=20))
    tenants = {}
    for n, slot in enumerate("ab", start=1):
        ids = [f"01HX{n}{i:021d}" for i in range(13)]
        tenants[slot] = dict(tenant="tenant-" + slot, person=ids[0], first=ids[1], next=ids[2],
                             alias=ids[3], peer=ids[10], peerActor=ids[11], alternate=ids[12],
                             logical=ids[4:10], sourceId="provision-" + slot,
                             principals={r: slot + "-" + r for r in gate.ROLES})
    return dict(agent="01HX0000000000000000000001", second="01HX0000000000000000000002",
                occupied="01HX0000000000000000000003", tenants=tenants, start=start,
                revokeAt=scenarios.stamp(now() + timedelta(seconds=230)),
                gateway="https://localhost")


def enrollment(seed):
    subjects = {k: {r: digest(v) for r, v in dict(tenant=t["tenant"], **t["principals"]).items()}
                for k, t in seed["tenants"].items()}
    targets = {k: digest(k) for k in gate.TARGETS}
    dependencies = {k: digest(k) for k in [*gate.REQUIRED, "EXT-ADDITIONAL-1"]}
    manifest = dict(schema="installed-identity-v1", runtime=gate.RUNTIME, verifier=gate.harness(),
                    cases=sha((HERE / "cases.json").read_bytes()), inventory=digest(seed),
                    targets=targets, subjects=subjects, dependencies=dependencies, dotnet=digest("dotnet"),
                    runtimeTree=digest("runtime"),
                    clients={m: {} for m in MODES}, packages={p: {} for p in gate.PACKAGES})
    past = (now() - timedelta(days=1)).isoformat()
    future = (now() + timedelta(days=1)).isoformat()
    record = dict(id="EXT-PARTIES-IDENTITY-1", status="Committed", owner="Parties Maintainer",
                  repository="Hexalith.Parties", command=gate.COMMAND, directory=str(gate.ROOT),
                  nineFieldsAccepted=True, executionPermitted=True, level=4, operatorGroup=1000, uid=os.getuid(),
                  acceptedAt=past, until=future, integrationDate=future, registerDecision=digest("approval"),
                  inputs=digest(manifest), installation=digest(targets), verifier=gate.harness(),
                  dependencies={k: dict(target=v, installation=digest(targets), status="Available", passed=True,
                                        verifiedAt=past, expires=future, receipt=digest("receipt"+k))
                                for k, v in dependencies.items()})
    record["from"] = past
    record["start"] = seed["start"]
    record["revokeAt"] = seed["revokeAt"]
    record["operatorGrants"] = {}
    for mode in MODES:
        for step in scenarios.plan(seed):
            for call in step["calls"]:
                if "bindingPurpose" in call["payload"]:
                    slot = call.get("proofSlot", call["slot"])
                    key = gate.grant_id(mode, step, call)
                    if call["payload"]["bindingPurpose"].startswith("cleanup"):
                        record["operatorGrants"][key] = dict(approval=digest(["approval", key]),
                                                             operator=manifest["subjects"][slot]["operator"])
                        continue
                    record["operatorGrants"][key] = dict(
                        proof=digest("synthetic"), operator=manifest["subjects"][slot]["operator"],
                        issued=seed["start"], expires=(gate.utc(seed["start"]) + timedelta(minutes=5)).isoformat())
    return record, manifest
