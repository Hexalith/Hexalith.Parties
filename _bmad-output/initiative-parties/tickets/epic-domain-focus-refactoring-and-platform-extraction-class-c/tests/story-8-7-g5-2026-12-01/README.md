# Story 8.7 G5 prerequisite receipt — 2026-12-01

Story 8.7 remains blocked. These are structural prerequisite checks, not
shared-provider, GDPR, rollback, KMS, or production-readiness proofs.
The committed Parties baseline is `89323c5181fdd11fb1a490c22e4f492cc84bf501`.
The EventStore root gitlink `40bd77cb897df63c0d5ef635d762162e9e20a941`
(`v5.8.0-25-g40bd77cb8`) diverges from the default Release package pin
`HexalithEventStoreVersion=5.6.0`. Neither identity is G5 approval.

| Check | Result |
| --- | --- |
| `python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01/audit.py` | Exit 0; 32/32 G5 matrix commands; all 24 MOVE/KEEP/adapter files plus harness and DI still present and byte-identical to `869bd043`; four local DI registrations; matching clean root gitlinks/checkouts. Output: `audit.json`. |
| `dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -p:Configuration=Release -getProperty:HexalithEventStoreVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences,HexalithFrontComposerVersion` | Exit 0; EventStore `5.6.0`; source selectors empty; FrontComposer `6.2.0`. Captured: `msbuild-release.properties.json`. |
| `dotnet test tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj --configuration Release -p:MinVerVersionOverride=1.0.0 --verbosity minimal` | Exit 0; 334 passed, 0 failed, 0 skipped. Captured: `security-tests-release.txt`. |
| `dotnet tests/Hexalith.Parties.Security.Tests/bin/Release/net11.0/Hexalith.Parties.Security.Tests.dll -class Hexalith.Parties.Security.Tests.CryptoKeyManagementCompatibilityHarnessTests` | Exit 0; 19 passed, 0 failed, 0 skipped. Dual-provider, GDPR provider-parity, and post-v2 switch-back remain unrun. Captured: `harness-tests-release.txt`. |
| `dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj -p:Configuration=Debug -p:UseHexalithProjectReferences=true -p:UseNuGetDeps=false -getProperty:HexalithEventStoreVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences` | Exit 0; EventStore `5.6.0`; `HexalithEventStoreFromSource` empty; `UseHexalithProjectReferences=true`. Captured: `msbuild-debug.properties.json`. Executable tests are not credited against the EventStore gitlink. |
| `bash scripts/check-no-warning-override.sh` | Exit 0; no warning-override or nested-submodule regression. Captured: `check-no-warning-override.txt`. The CRLF-aware whitespace check is in `git-diff-check.txt`. |
| `git -c core.whitespace=blank-at-eol,blank-at-eof,space-before-tab,cr-at-eol diff --check` | Exit 0. Default `git diff --check` flags CR on added lines in CRLF `sprint-status.yaml`; that is the existing file encoding, not blank-at-EOL. |

Run from the repository root:

```bash
python3 _bmad-output/implementation-artifacts/tests/story-8-7-g5-2026-12-01/audit.py

dotnet msbuild tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj \
  -p:Configuration=Release \
  -getProperty:HexalithEventStoreVersion,HexalithEventStoreFromSource,UseHexalithProjectReferences,HexalithFrontComposerVersion

dotnet test tests/Hexalith.Parties.Security.Tests/Hexalith.Parties.Security.Tests.csproj \
  --configuration Release -p:MinVerVersionOverride=1.0.0 --verbosity minimal

dotnet tests/Hexalith.Parties.Security.Tests/bin/Release/net11.0/Hexalith.Parties.Security.Tests.dll \
  -class Hexalith.Parties.Security.Tests.CryptoKeyManagementCompatibilityHarnessTests

bash scripts/check-no-warning-override.sh
```
