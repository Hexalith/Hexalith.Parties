"""Registered owner command. No endpoint, executable or authority overrides."""
import os
import secrets
import socket
import struct
import sys
from concurrent.futures import ThreadPoolExecutor
from datetime import timedelta
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gate
import scenarios

from gate import (BASE, HERE, MODES, RUN, canonical, digest, exact, now, parse, pin,
                  require, sha, utc)


def exchange(channel, payload):
    with socket.socket(socket.AF_UNIX) as connection:
        connection.settimeout(60)
        connection.connect(str(RUN / channel))
        _, uid, _ = struct.unpack("3i", connection.getsockopt(socket.SOL_SOCKET, socket.SO_PEERCRED, 12))
        require(uid == 0)
        connection.sendall(canonical(payload) + b"\n")
        with connection.makefile("rb") as stream:
            raw = stream.readline(2**20)
            require(raw.endswith(b"\n"))
            return parse(raw)


def describe(plan):
    return [[dict(name=s["name"], slot=s["slot"],
                  calls=[[c["operation"], c["role"], c["expected"]] for c in s["calls"]],
                  effect=s["effect"], vector=s["vector"]) for s in plan if s["case"] == case]
            for case in range(1, 8)]


def check_result(call, response, state, sent, received):
    status, result, want = response["status"], response["result"], call["expected"]
    require(type(status) is int)
    if want == "Disconnected":
        require(status == 0)
        exact(result, {"outcome": want})
    elif want in ("Conflict", "Forbidden", "Refused"):
        require(status in {"Conflict": (409, 422), "Forbidden": (403,), "Refused": (403, 409, 422)}[want])
        exact(result, {"outcome": "Rejected"})
    elif want in ("Receipt", "Written"):
        require(status in (200, 201, 202))
        expected = state["marker"] if want == "Receipt" else state["transitions"][call["payload"]["expectedBindingVersion"]]
        exact(result, expected)
    elif want == "Closed":
        require(status == 200)
        exact(result, dict(outcome="Unavailable", contractVersion=1, tenantId=state["tenant"],
                           partyId=state["person"], actionAt=call["payload"]["actionAt"],
                           sourcePosition=0, bindingSourcePosition=0))
    elif want in ("Denied", "Unavailable", "Refusal"):
        require(status == 200 or status == 403 and result["outcome"] == "Denied")
        require(result["outcome"] in ("Denied", "Unavailable") if want == "Refusal" else result["outcome"] == want)
        exact(result, {"outcome": result["outcome"]})
    else:
        require(want in ("Organization", "Human") and status == 200)
        observed = result["evidence"]["observedAt"]
        require(sent <= utc(observed) <= received < sent + timedelta(seconds=30))
        evidence = dict(contractVersion=1, tenantId=state["tenant"], partyId=call["payload"]["partyId"],
                        classification=want, isActive=True, isRestricted=False, isErasingOrErased=False,
                        sourcePosition=state["head"] if want == "Human" else len(state["organization"]),
                        observationId=response["delivery"], observedAt=observed)
        if want == "Human":
            if evidence["partyId"] == state["peer"]:
                grant = state["peerBinding"]
                evidence["sourcePosition"] = 3
            else:
                grant = state["grants"][-1]
            require(utc(grant["validFrom"]) <= utc(observed) and received < utc(grant["validUntil"]))
            evidence["humanBinding"] = grant
        exact(result, dict(outcome="Resolved", evidence=evidence))
    return [status, result.get("outcome", want)]


def prepare(mode, seed, manifest, call, permit, nonce, grant):
    slot = call.get("principalSlot", call["slot"])
    tenant = seed["tenants"][call.get("scope", call["slot"])]["tenant"]
    principal = manifest["subjects"][slot][call["role"]]
    credential = "bearer" if call["role"] in ("caller", "successor", "generic") else "workload"
    require(permit["principal"] == principal and permit["credential"] == credential)
    require(permit["ticket"].isascii() and permit["ticket"].isprintable() and permit["ticket"].strip())
    require(now() < utc(permit["expires"]))
    payload = call["payload"].copy()
    if "bindingPurpose" in payload:
        require(permit["operatorProof"].strip())
        exact(grant, dict(operator=permit["operator"], proof=digest(permit["operatorProof"]),
                          issued=permit["issued"], expires=permit["proofExpires"]))
        proof_slot = call.get("proofSlot", call["slot"])
        require(permit["operator"] == manifest["subjects"][proof_slot]["operator"])
        issued, expires = utc(permit["issued"]), utc(permit["proofExpires"])
        require(issued <= now() < expires <= issued + timedelta(minutes=5))
        if "receipt" not in payload["bindingPurpose"]:
            require(issued <= utc(payload["effectiveAt"]) <= now())
        payload["operatorProof"] = permit["operatorProof"]
    loaded = manifest["clients"][mode]["loaded"]
    return dict(credential=credential, nonce=nonce, tenant=tenant, ticket=permit["ticket"], gateway=seed["gateway"],
                   certificate=manifest["targets"]["certificate"], loaded=loaded,
                operation=call["operation"], payload=payload, hint=call.get("hint"),
                wireTenant=call.get("wireTenant"), wireTarget=call.get("wireTarget"))


def execute(mode, request):
    response = gate.probe(BASE / "runtime/dotnet", BASE / mode, request)
    exact(response["loaded"], request["loaded"])
    return response


def consumer(step, seed, replies, context, actions):
    vector = step["vector"]
    item = seed["tenants"][step["slot"]]
    alias = {"party": item["alias"], "actor": item["next"]} if vector["exclusion"] else None
    if vector.get("unrelated"):
        alias = {"party": item["peer"], "actor": item["peerActor"]}
    results = [r["result"] for r in replies]
    observations = [r.get("evidence") for r in results]
    outcome, contributions = scenarios.decision(vector, observations, alias and alias["actor"])
    actual = exchange("control", dict(context, phase="evaluate", results=results, vector=vector, alias=alias))
    exact(actual, dict(nonce=context["nonce"], decision=outcome, contributions=contributions, results=digest(results)))
    for call, e, contributes in zip(step["calls"], observations, contributions, strict=True):
        actions.append(dict(action=vector["action"], party=call["payload"]["partyId"], decision=outcome,
                            contributes=contributes, binding=e.get("humanBinding") if e else None))
    return outcome


def summary(state):
    return {slot: dict(snapshot=digest(s), marker=digest(s["marker"]) if s["marker"] else None,
                       markerRevision=s["marker"]["provisioningRevision"] if s["marker"] else None,
                       source=digest(s["marker"]["sourceId"]) if s["marker"] else None,
                       position=len(s["organization"]), personHead=s["head"], actionLog=digest(s["actions"]),
                       transitions=[{k: v for k, v in t.items() if k != "logicalId"} for t in s["transitions"]],
                       intervals=[dict(version=g["humanActorBindingVersion"], start=g["validFrom"],
                                       end=g["validUntil"], keyRetired=g.get("keyRetired", False),
                                       actor=digest(g["authenticatedHumanActorId"]) if "authenticatedHumanActorId" in g else None)
                                  for g in s["grants"]])
            for slot, s in state.items()}


def refusals(step, ids):
    """Require the observer to locate each refusal in the actual delivery trace."""
    causes = {}
    for call, delivery in zip(step["calls"], ids, strict=True):
        if call["expected"] in ("Denied", "Refusal", "Unavailable", "Forbidden", "Refused", "Conflict"):
            name = step["name"]
            reason = {"occupied": "occupied-unmarked-identity", "disable-check": "disabled",
                      "revoke-check": "revoked", "final": "revoked", "inactive-retry": "inactive",
                      "configure-unavailable": "unavailable", "approval-unavailable": "unavailable"}.get(name, name)
            if name == "race":
                reason = "changed-binding" if call["operation"] in ("Candidate", "Caller") else "conflict"
            if name == "disable-check" and step["slot"] == "b":
                reason = "revoked"
            causes[delivery] = dict(operation=call["operation"], cause=reason)
    return causes


def run_mode(mode, record, manifest, seed, steps, deliveries, links, guard, progress=None):
    run = secrets.token_hex(32)
    actions = []
    boot = None
    disabled = None
    for index, step in enumerate(steps):
        if progress is not None:
            progress.update(mode=mode, case=step["case"], step=step["name"], completed=index)
        guard()
        started = now()
        context = dict(run=run, mode=mode, nonce=secrets.token_hex(32), inputs=record["inputs"],
                       case=step["case"], name=step["name"], slot=step["slot"])
        calls = step["calls"]
        public = [{k: v for k, v in c.items() if k != "expected"} for c in calls]
        intervention = scenarios.intervention(step, seed)
        ready = exchange("control", dict(context, phase="prepare", calls=public, intervention=intervention))
        exact(ready["context"], context)
        exact(ready["targets"], manifest["targets"])
        exact(ready["dependencies"], manifest["dependencies"])
        require(ready["transport"] == "installed" and len(ready["permits"]) == len(calls))
        requests = []
        expiries = []
        for call, permit in zip(calls, ready["permits"], strict=True):
            key = gate.grant_id(mode, step, call)
            grant = record["operatorGrants"].get(key)
            purpose = call["payload"].get("bindingPurpose", "")
            if purpose.startswith("cleanup"):
                grant = gate.cleanup_grant(grant, key, context["nonce"], disabled,
                                           call["payload"]["effectiveAt"], "receipt" in purpose)
            requests.append(prepare(mode, seed, manifest, call, permit, context["nonce"], grant))
            expiries.append(utc(permit["expires"]))
            if grant:
                expiries.append(utc(grant["expires"]))
        guard()
        sent = now()
        require(all(sent < expiry for expiry in expiries))
        with ThreadPoolExecutor(max_workers=4) as pool:
            jobs = [pool.submit(execute, mode, request) for request in requests]
            replies = [job.result() for job in jobs]
        received = now()
        require(all(received < expiry for expiry in expiries))
        decisions, ids = [], []
        for call, reply in zip(calls, replies, strict=True):
            delivery = reply["delivery"]
            require(isinstance(delivery, str) and delivery.strip() and delivery not in deliveries)
            deliveries.add(delivery)
            ids.append(delivery)
            decisions.append(check_result(call, reply, step["state"][call["slot"]], sent, received))
        guard()
        if step["vector"]:
            decisions.append(consumer(step, seed, replies, context, actions))
            require(all(now() < expiry for expiry in expiries))
            guard()
        # Never pass expected state, outcomes, fault facts or client responses to the reader.
        proof = exchange("observer", context)
        exact(proof["context"], context)
        exact(proof["targets"], manifest["targets"])
        exact(proof["dependencies"], manifest["dependencies"])
        exact(proof["security"], dict(installed=True, authenticated=True, protected=True, complete=True,
                                      historyCustody=False, retainedReaders=False, consumerRoutes=False))
        require(received <= utc(proof["observedAt"]) <= now())
        require(pin(proof["receipt"]) not in links)
        links.add(proof["receipt"])
        restart = step["effect"] == "Restarted"
        current = pin(proof["boot"])
        require(boot is None or (current != boot) == restart)
        boot = current
        exact(proof["effect"], step["effect"])
        if step["effect"] == "Denied":
            exact(proof["controlRefusal"], {
                "unauthorized-enable": "operator-required", "second-assignment": "already-assigned",
                "legacy": "legacy-id", "link": "immutable-party", "replace": "immutable-party",
                "membership-id": "party-mismatch", "membership-tenant": "tenant-mismatch",
            }[step["name"]])
        if step["name"] == "disable" and step["slot"] == "a":
            disabled = utc(proof["observedAt"])
            require(disabled < utc(seed["revokeAt"]))
        if step["name"].endswith("-history"):
            exact(proof["history"], dict(delivery=ids[0], admitted=True, custody=False,
                                         retainedReader=False, currentFallback=False))
        exact(proof["deliveries"], ids)
        exact(proof["refusals"], refusals(step, ids))
        exact(proof["access"]["foreignReads"], [])
        exact(proof["access"]["foreignWrites"], [])
        exact(proof["access"]["tenants"], ["a", "b"])
        require(proof["access"]["complete"] is True)
        expected = {key: dict(value, actions=actions if key == "a" else []) for key, value in step["state"].items()}
        exact(proof["persisted"], expected)
        # Compare actual scoped authority, fault and access observations, including denied attempts.
        expected_calls = [dict(operation=c["operation"], request=digest(p), wire=pin(r["requestHash"]),
                               principal=manifest["subjects"][c.get("principalSlot", c["slot"])][c["role"]],
                               status=r["status"]) for c, p, r in zip(calls, public, replies, strict=True)]
        exact(proof["gateway"], expected_calls)
        exact(proof["intervention"], intervention)
        if step["effect"] == "Isolated":
            exact(proof["partition"], dict(run=run, root=manifest["targets"]["isolation"], empty=True))
        if step["name"] == "occupied":
            exact(proof["partition"], dict(run=run, root=manifest["targets"]["isolation"], name="occupied",
                                           independent=True, assignedBeforeDispatch=True))
        if step["name"] == "lost-ack":
            exact(proof["atomicBatch"], [2, 3, 4])
        if step["effect"] in ("Overlapped", "OverlappedWinnerFirst"):
            first, second = proof["windows"]
            require(sent <= utc(first[0]) <= utc(second[0]) < utc(first[1]) <= utc(second[1]) <= received)
        if step["name"] == "race":
            exact(proof["writers"], [dict(delivery=d, head=3) for d in ids[:2]])
            for delivery, read in zip(ids[2:], proof["heldReads"], strict=True):
                exact(read["delivery"], delivery)
                exact(read["version"], 1)
                require(sent <= utc(read["selected"]) < utc(proof["commit"]) <= utc(read["refused"]) <= received)
            require(utc(second[0]) < utc(proof["commit"]) <= utc(first[1]))
        if step["name"] == "lost-ack":
            require(sent <= utc(proof["commit"]) < utc(proof["disconnect"]) <= received)
        require(proof["exercise"] == step["name"] and proof["verified"] is True)
        yield dict(case=step["case"], name=step["name"], slot=step["slot"], decisions=decisions,
                   persisted=summary(proof["persisted"]), effect=step["effect"], restart=restart,
                   access=dict(tenants=2, foreignReads=0, foreignWrites=0), boot=current,
                   intervention=digest(intervention), receipt="urn:sha256:" + proof["receipt"],
                   started=started.isoformat(), ended=now().isoformat())


def compare(steps, results):
    exact(list(results), list(MODES))
    require({s["case"] for s in steps} == set(range(1, 8)))
    for step, left, right in zip(steps, *results.values(), strict=True):
        exact([step["case"], step["name"], step["slot"]], [left["case"], left["name"], left["slot"]])
        require(left["decisions"] or left["effect"] or left["name"] == "baseline")
        def semantic(row):
            return {k: v for k, v in row.items() if k not in ("started", "ended", "receipt", "boot")}
        exact(semantic(left), semantic(right))


def preflight():
    record, manifest, seed = gate.enroll()
    seed = dict(seed, start=record["start"], revokeAt=record["revokeAt"])
    scenarios.validate(seed, manifest)
    steps = list(scenarios.plan(seed))
    deadline = gate.grants(record, manifest, steps, now())
    exact(parse((HERE / "cases.json").read_bytes()), describe(steps))

    def guard():
        exact(parse(gate.protected(BASE / "acceptance.json").read_bytes()), record)
        current = sha(gate.protected(BASE / "inputs.json").read_bytes())
        instant = now()
        gate.authorize(record, manifest, current, os.getuid(), instant)
        require(instant < deadline)

    guard()
    return record, manifest, seed, steps, guard


def collect(record, manifest, seed, steps, guard, progress):
    results, deliveries, links = {m: [] for m in MODES}, set(), set()
    report = dict(inputs=record["inputs"], harness=manifest["verifier"], environment=manifest["targets"]["environment"],
                  installation=record["installation"], cases=manifest["cases"], started=now().isoformat(),
                  clients={m: digest(c) for m, c in manifest["clients"].items()}, results=results)
    if progress is not None:
        progress.update(report)
    # Advance both isolated partitions before the shared revocation boundary.
    runs = {m: run_mode(m, record, manifest, seed, steps, deliveries, links, guard, progress) for m in MODES}
    for _ in steps:
        for mode, run in runs.items():
            results[mode].append(next(run))
    compare(steps, results)
    final_record, final_manifest, _ = gate.enroll()
    exact(final_record, record)
    exact(final_manifest, manifest)
    guard()
    return dict(report, ended=now().isoformat())


def main(progress=None):
    require(sys.argv[1:] in (["installed"], ["check"]))
    accepted = preflight()
    if sys.argv[1] == "check":
        print('{"status":"PreparedNotQualified"}')
        return
    print(canonical(dict(collect(*accepted, progress), level=4, status="Passed")).decode())


if __name__ == "__main__":
    progress = {"status": "Refused", "qualified": False}
    try:
        main(progress)
    except Exception:
        print(canonical(progress).decode())
        sys.exit(1)
