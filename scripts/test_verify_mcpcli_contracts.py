"""Focused controls for Parties' approval metadata boundary."""

from pathlib import Path
import runpy
import unittest


REQUIRE_APPROVAL = runpy.run_path(str(Path(__file__).with_name("verify-mcpcli-contracts.py")))["require_published_approval"]
APPROVAL = {
    "packageId": "Hexalith.Parties.Contracts",
    "module": "parties",
    "version": "3.1.1",
    "approvalReference": "evidence/approval.json",
}


class PublishedApprovalTests(unittest.TestCase):
    def test_published_receipt_allows_the_pinned_status_forms_and_case_insensitive_package_id(self):
        REQUIRE_APPROVAL(APPROVAL)
        REQUIRE_APPROVAL(APPROVAL | {"status": "approved-published-artifact", "packageId": "hexalith.parties.contracts"})

    def test_tampered_receipt_refuses_each_independent_metadata_change(self):
        mutations = (
            ({"status": "pending"}, "published-artifact"),
            ({"artifactHash": None}, "must not bind an artifact hash"),
            ({"packageId": "Hexalith.Other.Contracts"}, "must bind Hexalith.Parties.Contracts"),
            ({"packageId": None}, "must bind Hexalith.Parties.Contracts"),
            ({"module": "tenants"}, "must bind the parties module"),
            ({"version": ""}, "nonblank version"),
            ({"approvalReference": " "}, "nonblank approvalReference"),
        )
        for fields, reason in mutations:
            with self.subTest(fields=fields), self.assertRaisesRegex(RuntimeError, reason):
                REQUIRE_APPROVAL(APPROVAL | fields)
        with self.assertRaisesRegex(RuntimeError, "must be a JSON object"):
            REQUIRE_APPROVAL([])


if __name__ == "__main__":
    unittest.main()
