# AI Assistant Instructions

This is a location-independent baseline. Its normalized text is intentionally
shared by Codex, Claude, Cursor, and GitHub Copilot entry points in the
superproject and its root-declared submodules. It contains shared safeguards
only; repository documentation and configuration remain authoritative for
repository-specific rules.

## Required Hexalith LLM Baseline

Before working in a Hexalith repository, locate, read, and follow
`hexalith-llm-instructions.md`.

- If the current repository contains that file at its root, read that copy.
- Otherwise, use `git rev-parse --show-superproject-working-tree` to locate an
  enclosing superproject. When it returns no path, use the current repository
  root as the workspace. Then read
  `<workspace>/references/Hexalith.AI.Tools/hexalith-llm-instructions.md`.
- Before using that workspace copy, confirm its root `.gitmodules` declares
  `references/Hexalith.AI.Tools` as a root submodule.
- Do not initialize or update a nested submodule to locate this file. If no
  permitted location exists, stop and report the missing baseline as a blocker.

## Working in a Repository

- Work from the repository that owns the change.
- Before changing code, configuration, data, or documentation, inspect the
  relevant tracked repository guidance and configuration, including build files,
  `.editorconfig`, `.gitattributes`, tests, and architecture documentation.
- Preserve user changes. Do not revert, overwrite, clean, stage, commit, push,
  branch, or update dependencies unless the task explicitly requires it.
- Validate changes with the narrowest relevant checks and report any blocker
  with the exact command and result.

## Agent Skills

- A repository-local agent skill is a `SKILL.md` manifest and its supporting
  files.
- Never discover, load, or execute an agent skill located in a repository's
  `references/` directory. This restriction does not prevent reading ordinary
  source files or documentation in that directory when the task requires it.
- If a requested skill is available only from `references/`, explain that it is
  unavailable and use an allowed alternative.

## Git and Submodules

- Before Git work, inspect the current repository's branch, working tree,
  remotes, and recent history.
- Any commit message an assistant creates, suggests, or uses, including Claude,
  Codex, Cursor, GitHub Copilot, and supported Visual Studio Copilot commit-message
  generation, must follow Conventional Commits and satisfy both the owning
  repository's effective commitlint policy and its tracked Git guidance.
- Before presenting or using a message, an assistant capable of running repository tooling must validate the exact full candidate with the owning repository's pinned commitlint CLI and preserve successful validation evidence.
  If validation rejects the candidate, report the rule violations, revise the message, and revalidate it; if the validator cannot run, report the exact command and blocker and do not present or use the candidate until validation succeeds. Never bypass commit validation.
- When repository instructions are enabled, Visual Studio 2026 version 18.6 and later reads `.github/copilot-instructions.md`; older, disabled, or unsupported cases are not controlled by this file.
  These instructions guide generation but cannot execute commitlint or guarantee compliance; the installed commit-message hook and blocking CI commitlint gate remain enforcement layers.
- In an umbrella workspace, initialize or update only dependencies declared by
  the top-level workspace `.gitmodules` file.
- Never initialize or update a submodule's nested submodules unless the user
  explicitly requests that nested work. Never use recursive or remote submodule
  updates by default.
- If nested submodules were initialized accidentally, deinitialize them before
  continuing.

## Commit Message Generation

When generating or suggesting a commit message for Claude, Codex, Cursor, GitHub
Copilot, or Visual Studio:

- Inspect the active repository's commitlint configuration and Git instructions
  before composing a candidate; repository-specific rules override generic
  defaults.
- Use `<type>[optional scope][!]: <description>`. Select the narrowest accurate
  type (`feat`, `fix`, `perf`, `docs`, `refactor`, `test`, `revert`, `build`,
  `ci`, or `style`) by release impact and never use `chore`. A documentation-only
  change uses `docs`, for example `docs: align commit guidance`.
- Start the description lowercase, write it in imperative mood, and omit a
  trailing period. Honor configured header and body limits; under Hexalith
  policy, prefer a subject near 50 characters and body lines near 72 characters.
  Mark breaking changes with `!` or a `BREAKING CHANGE:` footer.
- Reject plain-English or default-shaped subjects such as `Update ...`,
  `Add ...`, `Fix ...`, and `Bump ...`. Reject merge, fixup, squash,
  version-only, and Git-generated revert subjects even when commitlint ignores
  them and exits successfully. Intentional reverts use `revert: ...`.
- Validate the exact candidate, including any body and footers, with the
  repository-pinned commitlint when tooling is available. Revise it until both
  commitlint and the stricter Hexalith policy pass. If tooling is unavailable,
  explicitly report that commitlint validation was not run; never claim
  tool-verified compliance.

## Shared Entry Points

- Keep `AGENTS.md`, `CLAUDE.md`, and `.github/copilot-instructions.md`
  synchronized as normalized text when intentionally updating this shared
  baseline.
- Keep repository-specific instructions in repository documentation,
  configuration, or the managed `<!-- bmad:context -->` block in `AGENTS.md`,
  not in the shared baseline text.

For repository-specific `Hexalith.Parties` rules, commands, and pitfalls, read `AGENTS.md` (`<!-- bmad:context -->`).
