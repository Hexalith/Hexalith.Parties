"""Offline protocol tests only. No installation, enrollment or qualification."""
import os
import shutil
import ssl
import subprocess
import threading
import sys
from io import StringIO
from unittest.mock import Mock
from datetime import timedelta
import unittest
from copy import deepcopy
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path
from unittest.mock import patch

from support import enrollment, inventory, gate, scenarios, verify, digest, sha, now, MODES


def reply(step, call, delivery):
    outcome = call["expected"]
    state = step["state"][call["slot"]]
    if outcome == "Disconnected":
        return 0, dict(outcome="Disconnected")
    if outcome in ("Forbidden", "Conflict", "Refused"):
        return (409 if outcome == "Conflict" else 403), dict(outcome="Rejected")
    if outcome == "Receipt":
        return 200, state["marker"]
    if outcome == "Written":
        return 200, state["transitions"][call["payload"]["expectedBindingVersion"]]
    if outcome == "Closed":
        return 200, dict(outcome="Unavailable", contractVersion=1, tenantId=state["tenant"],
                         partyId=state["person"], actionAt=call["payload"]["actionAt"],
                         sourcePosition=0, bindingSourcePosition=0)
    if outcome in ("Human", "Organization"):
        e = dict(contractVersion=1, tenantId=state["tenant"], partyId=call["payload"]["partyId"],
                 classification=outcome, isActive=True, isRestricted=False, isErasingOrErased=False,
                 sourcePosition=len(state["organization"]) if outcome == "Organization" else state["head"],
                 observationId=delivery, observedAt=now().strftime("%Y-%m-%dT%H:%M:%S.%f").rstrip("0").rstrip(".") + "+00:00")
        if outcome == "Human":
            if call["payload"]["partyId"] == state["peer"]:
                e.update(sourcePosition=3, humanBinding=state["peerBinding"])
            else:
                e["humanBinding"] = state["grants"][-1]
        return 200, dict(outcome="Resolved", evidence=e)
    return 200, dict(outcome="Unavailable" if outcome == "Refusal" else outcome)


class Protocol:
    def __init__(self):
        self.seed = inventory()
        self.record, self.manifest = enrollment(self.seed)
        self.steps = list(scenarios.plan(self.seed))
        self.damage = lambda proof: None
        self.actions = []
        self.generation = 1
        self.offset = timedelta()

    def clock(self):
        return now() + self.offset

    def registrar(self, path):
        if path.name == "acceptance.json":
            value = self.record
        elif path.name == "inputs.json":
            value = self.manifest
        else:
            assert path.stem == digest(["approval", self.release["grant"]])
            value = self.release
        return Mock(read_bytes=lambda: gate.canonical(value))

    def exchange(self, channel, data):
        if channel == "observer":
            step = self.step
            if step["effect"] == "Restarted":
                self.generation += 1
            state = deepcopy(step["state"])
            state["a"]["actions"] = self.actions.copy()
            proof = dict(context=data, targets=self.manifest["targets"], dependencies=self.manifest["dependencies"],
                         observedAt=self.clock().isoformat(), boot=digest(self.generation), receipt=digest(data),
                         deliveries=self.ids, effect=step["effect"], persisted=state, gateway=self.requests,
                         exercise=step["name"], verified=True, refusals=verify.refusals(step, self.ids),
                         access=dict(tenants=["a", "b"], foreignReads=[], foreignWrites=[], complete=True),
                         security=dict(installed=True, authenticated=True, protected=True, complete=True,
                                       historyCustody=False, retainedReaders=False, consumerRoutes=False))
            proof.update(partition=dict(run=data["run"], root=self.manifest["targets"]["isolation"], empty=True),
                         atomicBatch=[2, 3, 4], intervention=self.intervention,
                         windows=[[self.times[0], self.times[-1]] for _ in range(2)],
                         commit=self.times[0], disconnect=self.times[-1])
            if step["effect"] == "Denied":
                proof["controlRefusal"] = {"unauthorized-enable": "operator-required", "second-assignment": "already-assigned",
                                           "legacy": "legacy-id", "link": "immutable-party", "replace": "immutable-party",
                                           "membership-id": "party-mismatch", "membership-tenant": "tenant-mismatch"}[step["name"]]
            if step["name"] == "occupied":
                proof["partition"] = dict(run=data["run"], root=self.manifest["targets"]["isolation"],
                                          name="occupied", independent=True, assignedBeforeDispatch=True)
            if step["name"] == "race":
                proof["commit"] = self.times[2]
                proof["writers"] = [dict(delivery=d, head=3) for d in self.ids[:2]]
                proof["heldReads"] = [dict(delivery=d, version=1, selected=self.times[0], refused=self.times[-1])
                                      for d in self.ids[2:]]
            if step["name"].endswith("-history"):
                proof["history"] = dict(delivery=self.ids[0], admitted=True, custody=False,
                                        retainedReader=False, currentFallback=False)
            self.damage(proof)
            return proof
        if data["phase"] == "evaluate":
            v = data["vector"]
            observations = [r.get("evidence", {}) for r in data["results"]]
            contributions = [False] * len(observations)
            if not v["known"] or not all(observations):
                decision = "ApproverPartyInvalid(Unavailable)"
            elif v["action"] == "configure":
                decision = ("ApproverPartyInvalid(NonHuman)" if any("humanBinding" not in o for o in observations) else
                            "TooFewApprovers" if v["count"] == 1 else "Configured")
            else:
                decision = "NoEligibleApprover"
                participants = (v["participant"], v.get("peerParticipant", False))
                for i, obs in enumerate(observations):
                    if not participants[i] or not v["read"] or not v.get(v["source"], True):
                        continue
                    if "humanBinding" not in obs or data["alias"] and data["alias"]["actor"] == obs["humanBinding"]["authenticatedHumanActorId"]:
                        continue
                    contributions[i] = True
                    decision = "Eligible"
            for c, e, contributes in zip(self.step["calls"], observations, contributions, strict=True):
                self.actions.append(dict(action=v["action"], party=c["payload"]["partyId"],
                                         decision=decision, contributes=contributes, binding=e.get("humanBinding")))
            return dict(nonce=data["nonce"], decision=decision, contributions=contributions, results=digest(data["results"]))
        context = data.copy()
        context.pop("phase")
        calls = context.pop("calls")
        self.intervention = context.pop("intervention")
        self.times = [None]
        self.step = next(s for s in self.steps if all(s[k] == data[k] for k in ("case", "slot", "name")))
        if data["name"] == "revoke":
            self.offset = max(self.offset, gate.utc(self.seed["revokeAt"]) - now() + timedelta(seconds=1))
        self.requests, self.ids, permits = [], [], []
        for i, c in enumerate(calls):
            slot = c.get("principalSlot", c["slot"])
            p = self.manifest["subjects"][slot][c["role"]]
            credential = "bearer" if c["role"] in ("caller", "successor", "generic") else "workload"
            expires = (gate.utc(self.seed["start"]) + timedelta(minutes=5)).isoformat()
            permits.append(dict(principal=p, ticket=str(i), operatorProof="synthetic", credential=credential,
                                issued=self.seed["start"], expires=expires, proofExpires=expires,
                                operator=self.manifest["subjects"][c.get("proofSlot", c["slot"])]["operator"]))
            if c["payload"].get("bindingPurpose", "").startswith("cleanup"):
                issued = self.seed["revokeAt"] if data["name"] == "revoke" else self.clock().isoformat()
                permits[-1]["issued"] = issued
                self.release = dict(grant=gate.grant_id(data["mode"], self.step, c), nonce=data["nonce"],
                                    issued=issued, disabledObservedAt=issued, disabledRevision=9, expires=expires,
                                    operator=permits[-1]["operator"], proof=digest("synthetic"))
            self.requests.append(dict(operation=c["operation"], request=digest(c), principal=p, status=None))
            self.ids.append(None)
        return dict(context=context, targets=self.manifest["targets"], dependencies=self.manifest["dependencies"],
                    transport="installed", permits=permits)

    def simulate(self, request, delivery, wire=None):
        i = int(request["ticket"])
        self.times.append(self.clock().isoformat())
        self.times[0] = self.times[1]
        call = self.step["calls"][i]
        self.ids[i] = delivery
        status, result = reply(self.step, call, delivery)
        self.requests[i]["status"] = status
        self.times.append(self.clock().isoformat())
        self.requests[i]["wire"] = wire or digest(request)
        return dict(status=status, delivery=delivery, requestHash=self.requests[i]["wire"],
                    result=result, loaded=request["loaded"])

    def run(self, mode, steps=None):
        self.actions = []
        self.offset = timedelta()
        with patch.object(verify, "exchange", self.exchange), patch.object(gate, "protected", self.registrar), \
                patch.object(verify, "now", self.clock), patch.object(gate, "now", self.clock):
            return list(verify.run_mode(mode, self.record, self.manifest, self.seed, steps or self.steps,
                                        set(), set(), lambda: None))


class EvidenceTests(unittest.TestCase):
    def setUp(self):
        self.p = Protocol()
        for m in MODES:
            self.p.manifest["clients"][m] = dict(loaded={"mode": m})
        fake = patch.object(gate, "probe", lambda dotnet, folder, request:
                            self.p.simulate(request, request["nonce"] + request["ticket"]))
        fake.start()
        self.addCleanup(fake.stop)

    def test_all_steps_and_incomplete_or_different_runs(self):
        results = {m: self.p.run(m) for m in MODES}
        verify.compare(self.p.steps, results)
        for word in ("tenant-a", "01HX", "synthetic", "sourceId", "ticket", "operatorProof"):
            self.assertNotIn(word, str(results))
        for index in range(1, 8):
            other = [r for r in results["released"] if r["case"] != index]
            with self.assertRaises(ValueError):
                verify.compare(self.p.steps, dict(results, released=other))
        for key in ("decisions", "persisted", "effect", "restart"):
            damaged = deepcopy(results)
            damaged["released"][-1][key] = "changed"
            with self.assertRaises(ValueError):
                verify.compare(self.p.steps, damaged)

    def test_false_passes(self):
        for name, damage in (
                ("lost-ack", lambda p: p["persisted"]["a"]["marker"].update(sourceId="replacement")),
                ("establish", lambda p: p["persisted"]["a"].update(head=True)),
                ("race", lambda p: p["persisted"]["a"]["grants"][0].update(validUntil="wrong")),
                ("current", lambda p: p["security"].update(installed=False)),
                ("current", lambda p: p["gateway"].clear()),
                ("current", lambda p: p["gateway"][0].update(wire=digest("wrong"))),
                ("isolate", lambda p: p.pop("partition")),
                ("before-history", lambda p: p["history"].update(admitted=False)),
                ("after-history", lambda p: p["history"].update(currentFallback=True)),
                ("lost-ack", lambda p: p.update(atomicBatch=[1, 2, 3])),
                ("race", lambda p: p.pop("windows")),
                ("race", lambda p: p.update(windows=[[p["commit"], p["commit"]]] * 2)),
                ("race", lambda p: p["heldReads"][0].update(selected=p["commit"])),
                ("race", lambda p: p["heldReads"][1].update(version=2)),
                ("race", lambda p: p["writers"][1].update(head=4)),
                ("race", lambda p: p["persisted"]["a"]["grants"][0].update(authenticatedHumanActorId="retired")),
                ("race", lambda p: p["persisted"]["a"]["grants"][0].update(keyRetired=False)),
                ("lost-ack", lambda p: p.update(commit=p["disconnect"])),
                ("occupied", lambda p: p["partition"].update(independent=False)),
                ("occupied", lambda p: p["persisted"]["a"].update(occupiedRejection="intent-conflict")),
                ("rolled-back", lambda p: p["refusals"].clear()),
                ("disable-check", lambda p: p["refusals"].update({p["deliveries"][0]: "wrong-purpose"})),
                ("current", lambda p: p["access"].update(foreignReads=["b"])),
                ("current", lambda p: p["persisted"]["b"].update(head=99)),
                ("current", lambda p: p.update(verified=False)),
                ("current", lambda p: p.update(targets={})),
                ("current", lambda p: p.pop("receipt")),
                ("restart", lambda p: p.pop("boot")),
                ("caller-alias", lambda p: p["persisted"]["a"]["actions"][0].update(decision="Eligible")),
                ("final", lambda p: p["persisted"]["a"]["transitions"].pop())):
            self.p.damage = damage
            step = next(s for s in self.p.steps if s["name"] == name)
            with self.subTest(name=name), self.assertRaises((ValueError, KeyError)):
                self.p.run("source", [step])

    def test_boot_must_change_only_on_restart(self):
        baseline = next(s for s in self.p.steps if s["name"] == "baseline")
        for name in ("restart", "operator-enable"):
            self.p.generation = 1
            def damage(proof):
                if proof["exercise"] == name:
                    proof["boot"] = digest(1 if name == "restart" else 2)
            self.p.damage = damage
            with self.subTest(name=name), self.assertRaises(ValueError):
                self.p.run("source", [baseline, next(s for s in self.p.steps if s["name"] == name)])

    def test_cleanup_needs_fresh_independently_released_proof(self):
        original = self.p.exchange
        steps = [s for s in self.p.steps if s["slot"] == "a" and s["name"] in ("disable", "revoke")]
        for key, value in (("nonce", "stale"), ("disabledRevision", 8), ("proof", digest("other")),
                           ("disabledObservedAt", self.p.seed["start"])):
            def corrupt(channel, data):
                response = original(channel, data)
                if data["name"] == "revoke":
                    self.p.release[key] = value
                return response
            self.p.exchange = corrupt
            with self.subTest(key=key), patch.object(gate, "probe") as contact, self.assertRaises(ValueError):
                self.p.run("source", steps)
            contact.assert_not_called()

    def test_permit_expires_before_completion(self):
        step = next(s for s in self.p.steps if s["name"] == "establish")
        simulate = self.p.simulate
        def delayed(*args):
            result = simulate(*args)
            self.p.offset = timedelta(minutes=6)
            return result
        self.p.simulate = delayed
        with self.assertRaises(ValueError):
            self.p.run("source", [step])

    def test_offline_preflight_and_sanitized_collection(self):
        # The two adapters own separate partitions. Never invoke the installed command or emit a qualification.
        p = self.p
        other = Protocol()
        other.seed, other.manifest, other.record, other.steps = p.seed, p.manifest, p.record, p.steps
        p.record["inputs"] = digest(p.manifest)
        accepted = (p.record, p.manifest, p.seed)
        def exchange(channel, data):
            self.p = p if data["mode"] == "source" else other
            return self.p.exchange(channel, data)
        with patch.object(gate, "enroll", return_value=accepted) as enroll, \
                patch.object(gate, "protected", lambda path: self.p.registrar(path)), \
                patch.object(gate, "now", lambda: self.p.clock()), patch.object(verify, "now", lambda: self.p.clock()), \
                patch.object(verify, "exchange", side_effect=exchange) as contact:
            with patch.object(sys, "argv", ["verify.py", "check"]), patch("sys.stdout", new_callable=StringIO) as out:
                verify.main()
                self.assertEqual(gate.parse(out.getvalue()), {"status": "PreparedNotQualified"})
                contact.assert_not_called()
            prepared = verify.preflight()
            report = verify.collect(*prepared, {})
            self.assertEqual(set(report), {"inputs", "harness", "environment", "installation", "cases",
                                           "started", "ended", "clients", "results"})
            encoded = gate.canonical(report)
            for raw in (b"tenant-a", b"01HX", b"synthetic", b"sourceId", b"ticket", b"operatorProof"):
                self.assertNotIn(raw, encoded)
            progress = {"qualified": False}
            p.offset = other.offset = timedelta()
            p.actions.clear()
            other.actions.clear()
            enroll.return_value = (dict(p.record, executionPermitted=False), p.manifest, p.seed)
            with self.assertRaises(ValueError):
                verify.collect(*prepared, progress)
            self.assertFalse(progress["qualified"])
            self.assertEqual(len(progress["results"]["released"]), len(p.steps))
            self.assertNotIn(b"01HX", gate.canonical(progress))

    def test_authority_drift_stops_dispatch(self):
        p = self.p
        p.record["inputs"] = digest(p.manifest)
        with patch.object(gate, "enroll", return_value=(deepcopy(p.record), p.manifest, p.seed)), \
                patch.object(gate, "protected", p.registrar), patch.object(verify, "now", p.clock), \
                patch.object(gate, "probe") as probe:
            record, manifest, seed, steps, guard = verify.preflight()
            step = next(s for s in steps if s["name"] == "establish")
            def revoke(channel, data):
                p.record["executionPermitted"] = False
                return p.exchange(channel, data)
            with patch.object(verify, "exchange", revoke), self.assertRaises(ValueError):
                next(verify.run_mode("source", record, manifest, seed, [step], set(), set(), guard))
            probe.assert_not_called()
            p.record["executionPermitted"] = True
            p.offset = timedelta(minutes=6)
            with patch.object(verify, "exchange") as contact, self.assertRaises(ValueError):
                next(verify.run_mode("released", record, manifest, seed, steps, set(), set(), guard))
            contact.assert_not_called()

    def test_malformed_positive_and_negative_evidence(self):
        step = next(s for s in self.p.steps if s["name"] == "minimum")
        call = step["calls"][0]
        sent = now()
        for change in ({"sourcePosition": 99}, {"humanBinding": None}, {"profile": "name"},
                       {"observationId": "replay"}, {"observedAt": "2000-01-01T00:00:00Z"}):
            _, result = reply(step, call, "id")
            result["evidence"].update(change)
            with self.assertRaises(ValueError):
                verify.check_result(call, dict(status=200, result=result, delivery="id"), step["state"]["a"], sent, now())
        for result in ({"outcome": "Unavailable"}, {"outcome": "Denied", "evidence": {}}):
            with self.assertRaises((ValueError, KeyError)):
                verify.check_result(call, dict(status=200, result=result), step["state"]["a"], sent, now())


    def test_history_refusal_and_failed_capture(self):
        for name, result, status in (
                ("before-history", None, 200), ("denied", dict(outcome="Unavailable"), 403)):
            step = next(s for s in self.p.steps if s["name"] == name)
            call = step["calls"][0]
            if result is None:
                _, result = reply(step, call, "id")
                result.update(sourcePosition=9, observationId="replay")
            with self.subTest(name=name), self.assertRaises(ValueError):
                verify.check_result(call, dict(status=status, result=result), step["state"]["a"], now(), now())

    def test_invalid_second_permit_prevents_entire_batch(self):
        exchange = self.p.exchange
        def damaged(channel, data):
            result = exchange(channel, data)
            if channel == "control":
                result["permits"][1]["principal"] = "wrong"
            return result
        self.p.exchange = damaged
        step = next(s for s in self.p.steps if s["name"] == "race")
        with patch.object(gate, "probe") as contact:
            with self.assertRaises((ValueError, KeyError)):
                self.p.run("source", [step])
            self.assertEqual(contact.call_count, 0)

    def test_stream_heads_and_swaps(self):
        for step in self.p.steps:
            if step["name"] == "occupied":
                slot = step["slot"]
                state = step["state"][slot]
                self.assertEqual(step["calls"][0]["payload"]["identity"], state["occupiedAssignment"])
                self.assertEqual(state["occupiedRejection"], "occupied-unmarked-identity")
                self.assertNotEqual(state["occupiedAssignment"], state["assignment"])
            if step["case"] == 7 and step["name"].endswith(("-proof", "-target", "-scope", "-subject")):
                slot = step["slot"]
                other = step["state"]["b" if slot == "a" else "a"]
                provision = step["calls"][2]
                self.assertEqual(provision["payload"]["identity"], step["state"][slot]["assignment"])
                self.assertEqual(provision.get("wireTarget"), other["marker"]["identity"]["partyId"]
                                 if step["name"].endswith("-target") else None)
                self.assertEqual(provision.get("wireTenant"), other["tenant"]
                                 if step["name"].endswith("-scope") else None)
                req = step["calls"][-1]
                self.assertEqual(req["operation"], "Revoke")
                self.assertEqual(req["payload"]["bindingPurpose"], "write-v1")
            if step["name"] == "final":
                self.assertEqual([r["position"] for r in step["state"]["a"]["transitions"]], [3, 4, 5])

    def test_unrelated_alias_keeps_eligible_actor(self):
        rows = self.p.run("source", [s for s in self.p.steps if s["vector"] and s["vector"]["exclusion"]
                                     and not s["vector"].get("peerParticipant")])
        self.assertEqual([r["decisions"][-1] for r in rows], ["NoEligibleApprover", "Eligible"] * 3)

    def test_configuration_and_denial_coverage(self):
        facilitator = next(s for s in self.p.steps if s["name"] == "facilitator-only")
        self.assertEqual(facilitator["calls"], [])
        config = next(s for s in self.p.steps if s["name"] == "configure")
        self.assertEqual(len({c["payload"]["partyId"] for c in config["calls"]}), 2)
        for action in ("configure", "approval"):
            self.assertTrue(any(s["vector"] and s["vector"]["action"] == action and
                                s["calls"][-1]["expected"] == "Unavailable" for s in self.p.steps))

    def test_every_predefined_party_is_rechecked_and_only_eligible_actors_contribute(self):
        steps = [s for s in self.p.steps if s["vector"] and s["vector"]["source"] == "predefined"]
        for step in steps:
            self.assertEqual(len(step["calls"]), step["vector"]["count"])
        cases = [next(s for s in steps if s["name"] == name) for name in
                 ("requester-alias", "requester-alias-peer", "approval-organization-peer", "approval-unavailable")]
        rows = self.p.run("source", cases)
        self.assertEqual([r["decisions"][-1] for r in rows],
                         ["NoEligibleApprover", "Eligible", "Eligible", "ApproverPartyInvalid(Unavailable)"])
        self.assertEqual([a["contributes"] for a in self.p.actions], [False, False, False, True, False, True, False, False])

    def test_membership_substitutions_start_with_both_agents_unjoined(self):
        for step in self.p.steps:
            if step["name"] not in ("membership-tenant", "membership-id"):
                continue
            for state in step["state"].values():
                self.assertTrue(state["created"])
                self.assertIsNone(state["membership"])
            if step["name"] == "membership-id":
                alternate = step["state"][step["slot"]]["alternate"]
                self.assertEqual(scenarios.intervention(step, self.p.seed)["party"], alternate["partyId"])
                self.assertTrue(alternate["active"] and alternate["type"] == "Organization")
        self.p.damage = lambda proof: proof.update(controlRefusal="already-joined")
        with self.assertRaises(ValueError):
            self.p.run("source", [next(s for s in self.p.steps if s["name"] == "membership-tenant")])

    def test_racing_writer_must_start_before_commit(self):
        self.p.damage = lambda proof: proof["windows"][1].__setitem__(0, proof["commit"])
        with self.assertRaises(ValueError):
            self.p.run("source", [next(s for s in self.p.steps if s["name"] == "race")])


class LocalGateway(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def do_POST(self):
        p = self.server.protocol
        raw = self.rfile.read(int(self.headers["Content-Length"]))
        body = gate.parse(raw)
        bearer = self.headers.get("Authorization")
        workload = self.headers.get("X-Hexalith-Workload-Assertion")
        ticket = bearer.split()[1] if bearer else workload
        call = p.step["calls"][int(ticket)]
        assert bool(bearer) != bool(workload)
        assert bool(bearer) == (call["role"] in ("caller", "successor", "generic"))
        assert body["tenant"] == call.get("wireTenant", p.seed["tenants"][call.get("scope", call["slot"])]["tenant"])
        payload = deepcopy(call["payload"])
        if "bindingPurpose" in payload:
            payload["operatorProof"] = "synthetic"
        if call["operation"] == "Hint":
            payload["actorId"] = call["hint"]
        if "identity" in payload:
            payload["logicalId"] = payload["identity"]["logicalId"]
        if "organizationDetails" in payload:
            payload["organizationDetails"]["isNaturalPerson"] = False
        assert body["domain"] == "party" and body["payload"] == payload
        assert body["aggregateId"] == call.get("wireTarget", payload.get("identity", payload)["partyId"])
        if self.path == "/api/v1/commands":
            assert body["messageId"] == body["correlationId"]
        elif call["operation"] != "History":
            assert self.headers["X-Correlation-ID"]
        nonce = self.headers["X-Qualification-Nonce"]
        delivery = self.headers.get("X-Correlation-ID", body.get("messageId", nonce))
        if self.server.bad_response == "duplicate":
            self.send_response(403)
            self.end_headers()
            self.wfile.write(b'{"status":403,"status":403}')
            return
        result = p.simulate(dict(ticket=ticket, loaded=None), delivery, sha(raw))
        status = result["status"]
        if status == 0:
            self.close_connection = True
            return
        if status >= 400:
            rejection = {"Create": "CompositeOperationConflict", "Provision": "AgentPartyProvisioningRejected"}
            response = dict(status=status, title="Rejected", detail="Denied", instance=self.path, tenantId=body["tenant"],
                            rejectionType=rejection.get(call["operation"], "HumanActorBindingRejected"))
        elif self.path == "/api/v1/commands":
            response = dict(correlationId=delivery, resultPayload=result["result"])
        else:
            assert self.path == "/api/v1/queries"
            response = dict(correlationId=delivery, success=True, payload=result["result"])
            if call["operation"] == "History":
                response["metadata"] = dict(provenance="Unknown", lifecycle="Unknown", servedAt=now().isoformat(),
                                            isStale=False, isDegraded=False, paging=None)
            if self.server.bad_response == "command":
                response = dict(resultPayload=result["result"])
            if self.server.bad_response == "profile":
                response["metadata"]["profile"] = "unexpected"
        self.send_response(status)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(gate.canonical(response))


class ClientTests(unittest.TestCase):
    def test_local_tls_in_both_processes(self):
        p = Protocol()
        root = Path(os.environ["TMPDIR"])
        cert = root / "cert.pem"
        dotnet = Path(shutil.which("dotnet")).resolve()
        tls = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER)
        tls.load_cert_chain(cert, root / "key.pem")
        server = ThreadingHTTPServer(("127.0.0.1", 0), LocalGateway)
        server.protocol = p
        server.socket = tls.wrap_socket(server.socket, server_side=True)
        worker = threading.Thread(target=server.serve_forever)
        worker.start()
        self.addCleanup(server.server_close)
        self.addCleanup(worker.join)
        self.addCleanup(server.shutdown)
        p.seed["gateway"] = f"https://localhost:{server.server_port}"
        p.manifest["targets"]["certificate"] = sha(ssl.PEM_cert_to_DER_cert(cert.read_text()))
        run = subprocess.run

        def local(cmd, **kwargs):
            kwargs["env"]["SSL_CERT_FILE"] = str(cert)
            return run([dotnet, *cmd[1:]], **kwargs)
        results = {}
        with patch.object(verify, "BASE", root), patch.object(subprocess, "run", local):
            for m in MODES:
                p.manifest["clients"][m] = dict(loaded=gate.probe(dotnet, root / m))
                server.bad_response = False
                results[m] = p.run(m)
                for bad, name in (("duplicate", "denied"), ("command", "unavailable"), ("profile", "before-history")):
                    server.bad_response = bad
                    refusal = next(s for s in p.steps if s["name"] == name)
                    with self.subTest(mode=m, bad=bad), self.assertRaises(subprocess.CalledProcessError):
                        p.run(m, [refusal])
        verify.compare(p.steps, results)
