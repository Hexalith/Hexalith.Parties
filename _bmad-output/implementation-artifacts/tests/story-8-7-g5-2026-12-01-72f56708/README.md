# Story 8.7 G5 prerequisite receipt — 2026-12-01 (EventStore `72f56708a`)

Story 8.7 remains `blocked`; G5 remains `needs-additive-api`; `epic-8` remains
`done`. These are structural prerequisite checks and kept-package security
tests, not shared-provider, GDPR provider-parity, post-v2 rollback, KMS, or
production-readiness proofs.

The committed Parties baseline is `b4e70e8103907af867eecbceba385030e798ba85`.
`references/Hexalith.EventStore` was fast-forwarded and staged in the Parties
index (`git add references/Hexalith.EventStore`) with a clean checkout and no
nested submodules initialized to `origin/main`
`72f56708a3e5697456453e0a2a8324e30b0cdbb2` (`v5.8.0-29-g72f56708a`, four commits
past `40bd77cb`). Parties adopts the latest published EventStore package pin
`HexalithEventStoreVersion=5.8.0` (matching Builds default catalog `5.8.0`; tag
`v5.8.0`=`b100b81c756c257dd3b58fe21a465890323d1680`), so the EventStore gitlink
and package pin still diverge by 29 commits. Neither identity is G5 approval.
Committing or pushing the advanced `references/Hexalith.EventStore` gitlink
requires owner ratification in `.gitlink-signoff.tsv` for
`.github/workflows/rc-gate.yml`.

| Check | Result |
| --- | --- |
| `git -C references/Hexalith.EventStore fetch origin --tags --prune && git -C references/Hexalith.EventStore checkout 72f56708a3e5697456453e0a2a8324e30b0cdbb2 && git add references/Hexalith.EventStore` | Exit 0; clean checkout at `v5.8.0-29-g72f56708a`; no nested submodules initialized; gitlink staged in Parties index (`git ls-files -s references/Hexalith.EventStore` -> `160000 72f56708a3e5697456453e0a2a8324e30b0cdbb2`; uncommitted, so `git ls-tree HEAD` remains `40bd77cb` until committed). |
| `python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py` (pass `--write` to refresh `audit.json`) | Exit 0; read-only verification by default (prints JSON without modifying `audit.json`; `--write` refreshes `audit.json`). 32/32 G5 matrix commands; all 24 MOVE/KEEP/adapter files plus `CryptoKeyManagementCompatibilityHarnessTests.cs` and local DI byte-identical to `869bd043`; four local DI registrations; all `.gitmodules` root gitlinks/checkouts clean and non-EventStore gitlinks unchanged; no nested EventStore submodules; cohort pins (`5.8.0`/`3.0.4`/`8.1.1`/`6.2.0`/`4.1.4`) and CLI `6.9.1`; Builds default catalog `5.8.0`; `src/` and `.config/dotnet-tools.json` clean; DW-97 and Epic 7 crypto-retention `open`; blocked status. Output: `audit.json`. |
| `dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -p:Configuration=Release -getProperty:HexalithEventStoreVersion,HexalithCatalogEventStoreVersion,HexalithCommonsVersion,HexalithTenantsVersion,HexalithFrontComposerVersion,HexalithMemoriesVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences` | Exit 0; EventStore `5.8.0`, CatalogEventStore `5.8.0`, Commons `3.0.4`, Tenants `8.1.1`, FrontComposer `6.2.0`, Memories `4.1.4`; source selectors empty. Captured: `msbuild-release.properties.json`. |
| `dotnet test tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj --configuration Release -p:MinVerVersionOverride=1.0.0 --verbosity minimal` | Exit 0; 334 passed, 0 failed, 0 skipped (credited strictly to package `5.8.0`). Captured: `security-tests-release.txt`. |
| `dotnet tests/Hexalith.Parties.Security.Tests/bin/Release/net11.0/Hexalith.Parties.Security.Tests.dll -class Hexalith.Parties.Security.Tests.CryptoKeyManagementCompatibilityHarnessTests -nocolor` | Exit 0; 19 passed, 0 failed, 0 skipped (credited strictly to package `5.8.0`). Dual-provider, GDPR provider-parity, and post-v2 switch-back remain unrun. Captured: `harness-tests-release.txt`. |
| `dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -p:Configuration=Debug -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -getProperty:HexalithEventStoreVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences` | Exit 0; EventStore `5.8.0`; `HexalithEventStoreFromSource` empty; `UseHexalithProjectReferences=true`. Captured: `msbuild-debug.properties.json`. Executable tests are not credited against gitlink `72f56708a3e5697456453e0a2a8324e30b0cdbb2`. |
| `bash scripts/check-no-warning-override.sh` | Exit 0; no warning-override or nested-submodule regression. Captured: `check-no-warning-override.txt`. |
| `git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` and `--cached --check` | Exit 0 for both unstaged and staged diffs. Default `git diff --check` flags CR on added CRLF lines in tracked CRLF files; see captured default and CRLF-aware output in `git-diff-check.txt`. |

Run from the repository root:

```bash
git -C references/Hexalith.EventStore fetch origin --tags --prune
git -C references/Hexalith.EventStore checkout 72f56708a3e5697456453e0a2a8324e30b0cdbb2
git add references/Hexalith.EventStore

# Read-only verification (pass --write to refresh audit.json)
python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01-72f56708/audit.py

dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj \
  -p:Configuration=Release \
  -getProperty:HexalithEventStoreVersion,HexalithCatalogEventStoreVersion,HexalithCommonsVersion,HexalithTenantsVersion,HexalithFrontComposerVersion,HexalithMemoriesVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences

dotnet test tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj \
  --configuration Release -p:MinVerVersionOverride=1.0.0 --verbosity minimal

dotnet tests/Hexalith.Parties.Security.Tests/bin/Release/net11.0/Hexalith.Parties.Security.Tests.dll \
  -class Hexalith.Parties.Security.Tests.CryptoKeyManagementCompatibilityHarnessTests -nocolor

dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj \
  -p:Configuration=Debug -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false \
  -getProperty:HexalithEventStoreVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences

bash scripts/check-no-warning-override.sh
git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check
git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --cached --check
```
