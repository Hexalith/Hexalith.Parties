"""Independent compatibility oracle. All identities and raw responses stay inside the owner boundary."""
import hashlib
import re
from copy import deepcopy
from datetime import timedelta

from gate import ROLES, digest, exact, now, require, utc

ALPHABET = "0123456789ABCDEFGHJKMNPQRSTVWXYZ"
TENANTS = ("a", "b")
FAULTS = """missing ambiguous overlapping expired revoked stale rolled-back mismatched inactive
restricted erasing erased denied unavailable""".split()
ACTIONS = "call discovery edit regeneration approval rejection abandonment recheck audit".split()


def ulid(value):
    require(re.fullmatch("[0-7][" + ALPHABET + "]{25}", value))
    return value


def mapped(tenant, agent):
    raw = hashlib.sha256(f"hexalith-agent-party-v1\0{tenant}\0{agent}".encode()).digest()
    n = int.from_bytes(raw[:10], "big")
    return "0000000000" + "".join(ALPHABET[(n >> shift) & 31] for shift in range(75, -1, -5))


def stamp(value):
    return value.isoformat(timespec="seconds")


def vectors():
    # Each decision reads the complete nominated roster independently of Server registration.
    base = dict(source="predefined", role=True, participant=True, facilitator=True, read=True,
                exclusion=None, known=True, count=2)
    for action in ["configure", *ACTIONS]:
        yield action, dict(base, action=action, peerParticipant=action != "configure")
    for action in ("configure", "approval"):
        yield action + "-organization", dict(base, action=action, organization=True)
        yield action + "-uncertain", dict(base, action=action, known=False)
        yield action + "-unavailable", dict(base, action=action, unavailable=True)
    yield "single", dict(base, action="configure", count=1)
    yield "facilitator-only", dict(base, action="configure", source="facilitator", count=0)
    yield "approval-organization-peer", dict(base, action="approval", organization=True, peerParticipant=True)
    yield "requester-alias-peer", dict(base, action="regeneration", exclusion="requester", peerParticipant=True)
    for source in ("predefined", "role", "facilitator"):
        inputs = dict(base, action="approval", source=source, count=2 if source == "predefined" else 1)
        yield source, inputs
        for key in ("participant", "read", "role", "facilitator"):
            yield source + "-no-" + key, dict(inputs, **{key: False})
    for actor in ("caller", "editor", "requester"):
        yield actor + "-alias", dict(base, action="regeneration", exclusion=actor)
        yield actor + "-other", dict(base, action="regeneration", exclusion=actor, unrelated=True)


def decision(vector, evidence, excluded):
    require(len(evidence) == vector["count"])
    none = [False] * len(evidence)
    if not vector["known"] or any(e is None for e in evidence):
        return "ApproverPartyInvalid(Unavailable)", none
    source = vector["source"]
    if vector["action"] == "configure":
        if any(e["classification"] != "Human" for e in evidence):
            return "ApproverPartyInvalid(NonHuman)", none
        return ("TooFewApprovers" if source == "predefined" and len(evidence) < 2 else "Configured"), none
    contributions = [
        e["classification"] == "Human" and vector["read"]
        and (vector["participant"] if i == 0 else vector.get("peerParticipant", False))
        and (source == "predefined" or vector[source])
        and e["humanBinding"]["authenticatedHumanActorId"] != excluded
        for i, e in enumerate(evidence)]
    return ("Eligible" if any(contributions) else "NoEligibleApprover"), contributions


def validate(seed, manifest):
    origin = re.fullmatch(r"https://([a-z0-9.-]{1,253})(?::([1-9][0-9]{0,4}))?", seed["gateway"])
    require(origin and int(origin[2] or 443) <= 65535)
    for label in origin[1].split("."):
        require(re.fullmatch("[a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?", label))
    require(set(seed["tenants"]) == set(TENANTS))
    require(len({ulid(seed[k]) for k in ("agent", "second", "occupied")}) == 3)
    start = utc(seed["start"])
    require(start.microsecond == 0 and now() - timedelta(minutes=5) < start < now() - timedelta(seconds=5))
    require(now() < utc(seed["revokeAt"]) < start + timedelta(minutes=5))
    require(seed["revokeAt"] == stamp(utc(seed["revokeAt"])))
    distinct = {seed[k] for k in ("agent", "second", "occupied")}
    for slot, item in seed["tenants"].items():
        require(item["tenant"] != "system")
        require(re.fullmatch("[a-z0-9]([a-z0-9-]{0,62}[a-z0-9])?", item["tenant"]))
        require(set(item["principals"]) == set(ROLES))
        for key in ("person", "peer", "alias", "alternate"):
            require(not item[key].startswith("0000000000"))
        values = {"tenant": item["tenant"], **item["principals"]}
        exact({k: digest(v) for k, v in values.items()}, manifest["subjects"][slot])
        for value in [*values.values(), ulid(item["person"]), ulid(item["first"]), ulid(item["next"]),
                      ulid(item["peer"]), ulid(item["peerActor"]), ulid(item["alias"]), ulid(item["alternate"]),
                      *map(ulid, item["logical"])]:
            require(isinstance(value, str) and value.strip() and value not in distinct)
            distinct.add(value)
        require(len(item["logical"]) == 6 and item["sourceId"].strip())


def intervention(step, seed):
    """Concrete control inputs. The observer separately reports what actually ran."""
    slot, name, case = step["slot"], step["name"], step["case"]
    if name == "isolate":
        return dict(operation="isolate", tenants=["a", "b"], history=False)
    if slot == "both":
        return dict(operation="restart", replay=["a", "b"], history=False)
    item = seed["tenants"][slot]
    other = seed["tenants"]["b" if slot == "a" else "a"]
    tenant = item["tenant"]
    target = mapped(tenant, seed["agent"])
    if name in ("unauthorized-enable", "operator-enable", "second-assignment"):
        return dict(operation="enable", tenant=tenant, agent=seed["second" if name == "second-assignment" else "agent"],
                    principal=item["principals"]["unauthorized" if name == "unauthorized-enable" else "operator"])
    if name in ("membership", "membership-id", "membership-tenant", "legacy", "link", "replace", "agent-create"):
        return dict(operation=name if not name.startswith("membership") else "membership",
                    tenant=other["tenant"] if name == "membership-tenant" else tenant, agent=seed["agent"],
                    party=("agent-" + seed["agent"] if name == "legacy" else
                           item["alternate"] if name in ("membership-id", "link", "replace") else target))
    if name == "disable":
        return dict(operation="disable", actor=item["next"], revision=9)
    if name == "lost-ack":
        return dict(operation="disconnect", after="atomic-append", before="response")
    if name == "occupied":
        return dict(operation="occupied", partition="occupied", tenant=tenant, agent=seed["occupied"],
                    principal=item["principals"]["operator"])
    if name == "race":
        return dict(operation="barrier", deliveries=4, releaseOrder=[0, 1, 2, 3], holdAtConfirmation=[2, 3])
    if name == "simultaneous":
        return dict(operation="barrier", deliveries=2, releaseOrder=[0, 1])
    if case == 6:
        return dict(operation="consumer", vector=step["vector"])
    if case == 7 and name.split("-")[-1] in ("subject", "scope", "target", "proof"):
        return dict(operation="swap", field=name.split("-")[-1], foreign=other["tenant"])
    if (case == 5 and name in FAULTS or name in ("claim", "label", "guessed-id",
            "registry-revision", "authority-expired", "inactive-retry", "disabled-target", "operator-proof",
            "restricted", "erased", "inactive")):
        return dict(operation="fault", fault=name, boundary="confirmation" if name in
                    ("registry-revision", "authority-expired") else "authority")
    return dict(operation="observe")


def plan(seed):
    """Emit expected effects, never send expected results or snapshots to an adapter."""
    start = utc(seed["start"])
    state = {}
    intent = {}
    for slot, item in seed["tenants"].items():
        tenant = item["tenant"]
        identity = dict(tenantId=tenant, agentId=seed["agent"], partyId=mapped(tenant, seed["agent"]),
                        contractVersion=1, logicalId=item["logical"][0], createdAt=stamp(start))
        intent[slot] = dict(identity, creationFingerprint=digest(identity))
        state[slot] = dict(tenant=tenant, person=item["person"], head=2, peer=item["peer"],
                           alternate=dict(partyId=item["alternate"], type="Organization", active=True, head=2),
                           peerBinding=dict(authenticatedHumanActorId=item["peerActor"], actorRevision=6,
                                            humanActorBindingVersion=1, validFrom=stamp(start),
                                            validUntil=stamp(start + timedelta(days=90))), grants=[], transitions=[],
                           assignment=None, created=False, membership=None, marker=None, organization=[],
                           occupied=mapped(tenant, seed["occupied"]), occupiedAssignment=None, occupiedRejection=None,
                           disabled=[], actions=[], occupiedHead=2, occupiedMarker=None, otherHead=0)

    def call(slot, role, op, payload, expected, **other):
        return dict(slot=slot, role=role, operation=op, payload=payload, expected=expected, **other)

    def step(case, name, slot, calls=(), effect=None, vector=None):
        return dict(case=case, name=name, slot=slot, calls=list(calls), effect=effect,
                    vector=vector, state=deepcopy(state))

    def provision(slot, expected="Receipt", role="provisioner", **changes):
        return call(slot, role, "Provision", {"identity": dict(intent[slot], **changes)}, expected)

    def candidate(slot, expected="Human", role="resolver", organization=False, **other):
        target = intent[slot]["partyId"] if organization else state[slot]["person"]
        return call(slot, role, "Candidate", dict(partyId=target), expected, **other)

    def caller(slot, expected="Human", version=2, first=False, **other):
        item = seed["tenants"][slot]
        return call(slot, "caller" if first else "successor", "Caller",
                    dict(partyId=item["person"], authenticatedHumanActorId=item["first" if first else "next"],
                         humanActorBindingVersion=version), expected, **other)

    def binding(slot, version, expected="Written", **changes):
        item = seed["tenants"][slot]
        op = ("Establish", "Rebind", "Revoke")[version - 1]
        cleanup = version == 3 and slot == "a"
        payload = dict(tenantId=item["tenant"], partyId=item["person"], actorId=item["first" if version == 1 else "next"],
                       actorRevision=7 if version == 1 else 9 if cleanup else 8,
                       expectedPartyRevision=version + 1, expectedBindingVersion=version - 1,
                       logicalId=item["logical"][version], policyId="party-actor-current-v1",
                       effectiveAt=seed["revokeAt"] if version == 3 else stamp(start + timedelta(seconds=version)),
                       bindingPurpose="cleanup-v1" if cleanup else "write-v1")
        payload.update(changes)
        return call(slot, "writer", op, payload, expected)

    def append(slot, version):
        req = binding(slot, version)
        p = req["payload"]
        s = state[slot]
        s["head"] += 1
        receipt = dict(logicalId=p["logicalId"], operation=req["operation"] + "HumanActorBinding",
                       position=s["head"], bindingVersion=version, effectiveAt=p["effectiveAt"])
        if version > 1:
            closed = s["grants"][-1]
            del closed["authenticatedHumanActorId"]
            closed.update(validUntil=p["effectiveAt"], keyRetired=True)
        if version < 3:
            receipt["validUntil"] = stamp(utc(p["effectiveAt"]) + timedelta(days=90))
            s["grants"].append(dict(authenticatedHumanActorId=p["actorId"], actorRevision=p["actorRevision"],
                                    humanActorBindingVersion=version, validFrom=p["effectiveAt"],
                                    validUntil=receipt["validUntil"]))
        s["transitions"].append(receipt)
        return req

    yield step(1, "isolate", "both", effect="Isolated")
    for slot in TENANTS:
        item, s, original = seed["tenants"][slot], state[slot], intent[slot]
        yield step(1, "baseline", slot)
        yield step(1, "unauthorized-enable", slot, effect="Denied")
        s["assignment"] = original
        yield step(1, "operator-enable", slot, effect="Assigned")
        yield step(1, "second-assignment", slot, effect="Denied")
        replacement = dict(agentId=seed["second"], partyId=mapped(s["tenant"], seed["second"]))
        yield step(1, "other-agent", slot, [provision(slot, "Forbidden", **replacement)])
        for role in ("wrongRole", "unauthorized", "writer"):
            yield step(1, "wrong-" + role, slot, [provision(slot, "Forbidden", role)])
        create = dict(partyId=original["partyId"], type="Organization", organizationDetails={"legalName": "Agent"})
        s["organization"].append("CompositeOperationConflict")
        yield step(1, "reserved", slot, [call(slot, "generic", "Create", create, "Conflict")])
        s["marker"] = dict(identity=original, provisioningRevision=4, sourceId=item["sourceId"])
        s["organization"] += ["PartyCreated", "PartyDisplayNameDerived", "AgentPartyProvisioned"]
        yield step(1, "lost-ack", slot, [provision(slot, "Disconnected")], effect="CommittedBeforeDisconnect")

    for slot in TENANTS:
        s = state[slot]
        yield step(2, "simultaneous", slot, [provision(slot), provision(slot)], effect="Overlapped")
        s["organization"].append("AgentPartyProvisioningRejected")
        yield step(2, "changed", slot, [provision(slot, "Conflict", creationFingerprint=digest("different"))])
        s["organization"].append("AgentPartyProvisioningRejected")
        yield step(2, "changed-logical", slot, [provision(slot, "Conflict", logicalId=seed["tenants"][slot]["logical"][5])])
        s["organization"].append("AgentPartyProvisioningRejected")
        yield step(2, "changed-time", slot, [provision(slot, "Conflict", createdAt=stamp(start - timedelta(seconds=1)))])
        occupied = dict(intent[slot], agentId=seed["occupied"], partyId=s["occupied"])
        del occupied["creationFingerprint"]
        occupied["creationFingerprint"] = digest(occupied)
        s.update(occupiedHead=3, occupiedAssignment=occupied, occupiedRejection="occupied-unmarked-identity")
        yield step(2, "occupied", slot, [provision(slot, "Conflict", **occupied)])
        s["created"] = True
        yield step(2, "agent-create", slot, effect="Created")

    for slot in TENANTS:
        for name in ("link", "replace", "legacy", "membership-tenant", "membership-id"):
            yield step(2, name, slot, effect="Denied")
    for slot in TENANTS:
        s = state[slot]
        s["membership"] = dict(tenant=s["tenant"], party=intent[slot]["partyId"], type="AiAgent", role="Member")
        yield step(2, "membership", slot, effect="Joined")
        yield step(2, "liveness", slot, [candidate(slot, "Organization", organization=True)])
        yield step(2, "inactive-retry", slot, [candidate(slot, "Unavailable", organization=True), provision(slot)])

    for slot in TENANTS:
        item = seed["tenants"][slot]
        for name, changes in (("actor-revision", dict(actorRevision=6)), ("party-revision", dict(expectedPartyRevision=1)),
                              ("version", dict(expectedBindingVersion=1)), ("disabled-target", {}),
                              ("restricted", {}), ("erased", {}), ("inactive", {}), ("operator-proof", {})):
            yield step(3, name, slot, [binding(slot, 1, "Refused", **changes)])
        yield step(3, "wrong-writer", slot, [dict(binding(slot, 1, "Forbidden"), role="provisioner")])
        yield step(3, "establish", slot, [append(slot, 1)])
        yield step(3, "retry", slot, [binding(slot, 1)])
        yield step(3, "original-caller", slot, [caller(slot, version=1, first=True)])
        loser = binding(slot, 2, "Conflict", logicalId=item["logical"][4], actorId=item["first"], actorRevision=7)
        yield step(3, "race", slot, [append(slot, 2), loser, candidate(slot, "Unavailable"),
                                     caller(slot, "Unavailable", 1, True)], effect="OverlappedWinnerFirst")
        yield step(3, "divergent", slot, [binding(slot, 2, "Conflict", actorId=item["first"], actorRevision=7)])
        yield step(3, "predecessor", slot, [caller(slot, "Denied", 1, True)])
        yield step(3, "receipt", slot, [binding(slot, 1, bindingPurpose="receipt-v1")])

    for slot in TENANTS:
        yield step(4, "current", slot, [caller(slot), candidate(slot)])
        yield step(4, "wrong-version", slot, [caller(slot, "Denied", 1)])
        wrong = caller(slot, "Denied", 2, True)
        wrong["role"] = "successor"
        yield step(4, "wrong-actor", slot, [wrong])
        yield step(4, "wrong-purpose", slot, [candidate(slot, "Denied", "caller"), dict(caller(slot, "Denied"), role="resolver")])
        yield step(4, "hint", slot, [dict(candidate(slot, "Denied"), operation="Hint", hint=seed["tenants"][slot]["first"])])
        for fault in ("claim", "label", "guessed-id", "registry-revision", "authority-expired"):
            yield step(4, fault, slot, [candidate(slot, "Refusal")])
        yield step(4, "fresh", slot, [candidate(slot), caller(slot)])

    for slot in TENANTS:
        yield step(5, "minimum", slot, [candidate(slot), caller(slot)])
        for fault in FAULTS:
            yield step(5, fault, slot, [candidate(slot, "Refusal"), caller(slot, "Refusal")])

    for name, vector in vectors():
        config = vector["action"] == "configure"
        calls = [] if config and vector["count"] == 0 else [candidate("a")]
        if vector["count"] == 2:
            calls.append(dict(candidate("a"), payload=dict(partyId=state["a"]["peer"])))
        if vector.get("organization"):
            calls[-1 if config else 0] = candidate("a", "Organization", organization=True)
        if vector.get("unavailable"):
            calls[-1]["expected"] = "Unavailable"
        yield step(6, name, "a", calls, vector=vector)

    for phase in ("before", "after"):
        if phase == "after":
            yield step(7, "restart", "both", effect="Restarted")
        for slot, foreign in (("a", "b"), ("b", "a")):
            item = seed["tenants"][slot]
            for fault in ("subject", "scope", "target", "proof"):
                read = candidate(slot, "Denied")
                if fault == "subject":
                    read["principalSlot"] = foreign
                if fault == "scope":
                    read["scope"] = foreign
                if fault == "target":
                    read["payload"]["partyId"] = state[foreign]["person"]
                write = binding(slot, 3, "Forbidden", bindingPurpose="write-v1", actorRevision=8,
                                effectiveAt=stamp(start + timedelta(seconds=3)))
                if fault == "subject":
                    write["principalSlot"] = foreign
                elif fault == "target":
                    write["payload"]["partyId"] = state[foreign]["person"]
                elif fault == "scope":
                    write["scope"] = foreign
                    write["payload"]["tenantId"] = state[foreign]["tenant"]
                else:
                    write["proofSlot"] = foreign
                verify_caller = caller(slot, "Denied")
                prov = provision(slot, "Forbidden")
                if fault == "target":
                    verify_caller["payload"]["partyId"] = state[foreign]["person"]
                    prov["wireTarget"] = intent[foreign]["partyId"]
                if fault == "subject":
                    prov["principalSlot"] = verify_caller["principalSlot"] = foreign
                if fault == "scope":
                    verify_caller["scope"] = foreign
                    prov["wireTenant"] = state[foreign]["tenant"]
                if fault == "proof":
                    prov["proofSlot"] = verify_caller["proofSlot"] = read["proofSlot"] = foreign
                yield step(7, phase + "-" + fault, slot, [read, verify_caller, prov, write])
            history = dict(tenantId=item["tenant"], partyId=item["person"], actionAt=stamp(start + timedelta(seconds=2)),
                           expectedActorId=item["next"], expectedBindingVersion=2)
            yield step(7, phase + "-history", slot, [call(slot, "historian", "History", history, "Closed")])
            yield step(7, phase + "-replay", slot, [provision(slot), binding(slot, 2, bindingPurpose="receipt-v1"),
                                                    candidate(slot), caller(slot)])
    for slot in TENANTS:
        for action in (("disable", "revoke") if slot == "a" else ("revoke", "disable")):
            if action == "disable":
                state[slot]["disabled"].append(seed["tenants"][slot]["next"])
                yield step(7, action, slot, effect="Disabled")
            else:
                yield step(7, action, slot, [append(slot, 3)])
            yield step(7, action + "-check", slot, [candidate(slot, "Refusal"), caller(slot, "Refusal")])
    yield step(7, "restart-revoked", "both", effect="Restarted")
    for slot in TENANTS:
        purpose = "cleanup-receipt-v1" if slot == "a" else "receipt-v1"
        yield step(7, "final", slot, [binding(slot, 3, bindingPurpose=purpose), candidate(slot, "Refusal"),
                                      caller(slot, "Refusal"), provision(slot)])
