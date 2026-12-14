#!/usr/bin/env python3
"""Resolve evaluated MSBuild properties for repository packaging scripts."""

from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
from collections.abc import Mapping
from pathlib import Path


REPO_ROOT = Path(__file__).resolve().parents[1]
CENTRAL_VERSION_PROJECT = REPO_ROOT / "src/Hexalith.Parties.Client/Hexalith.Parties.Client.csproj"
MSBUILD_TIMEOUT_SECONDS = 30
MAX_DIAGNOSTIC_LENGTH = 500
MAX_PROPERTY_VALUE_DIAGNOSTIC_LENGTH = 120
UNRESOLVED_MSBUILD_MARKERS = ("$(", "$[", "%(", "@(")
SOURCE_MAPPING_MODE_PATTERN = re.compile(r"^[A-Za-z0-9_-]+$")
ISOLATED_CONSUMER_SCRUBBED_ENV_KEYS = (
    "CustomBeforeDirectoryBuildProps",
    "CustomAfterMicrosoftCommonProps",
    "CustomBeforeDirectoryBuildTargets",
    "CustomAfterDirectoryBuildTargets",
    "AfterMicrosoftNETSdkTargets",
    "HEXALITH_SOURCE_MAPPING_HASH",
    "HexalithSourceMappingMode",
    "Configuration",
)
NUGET_VERSION_PATTERN = re.compile(
    r"^(0|[1-9][0-9]*)(\.(0|[1-9][0-9]*)){1,3}"
    r"(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?"
    r"(\+[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$"
)


class MsbuildPropertyResolutionError(RuntimeError):
    """Raised when an evaluated MSBuild property is unavailable or unresolved."""


def bounded_diagnostic(value: object, limit: int = MAX_DIAGNOSTIC_LENGTH) -> str:
    """Return single-line diagnostic text capped to a safe length."""
    diagnostic = str(value).replace("\r", "\\r").replace("\n", "\\n")
    return diagnostic if len(diagnostic) <= limit else f"{diagnostic[:limit]}..."


def validate_msbuild_property(property_name: str, value: object) -> str:
    """Return a concrete MSBuild property value or fail with a bounded diagnostic."""
    if not isinstance(value, str) or not value.strip():
        raise MsbuildPropertyResolutionError(
            f"MSBuild property '{property_name}' evaluated to an empty value."
        )

    if value != value.strip():
        raise MsbuildPropertyResolutionError(
            f"MSBuild property '{property_name}' contained leading or trailing whitespace."
        )
    if "\r" in value or "\n" in value:
        raise MsbuildPropertyResolutionError(
            f"MSBuild property '{property_name}' returned multiline output."
        )
    if any(marker in value for marker in UNRESOLVED_MSBUILD_MARKERS):
        raise MsbuildPropertyResolutionError(
            f"MSBuild property '{property_name}' remained unresolved: "
            f"'{bounded_diagnostic(value, MAX_PROPERTY_VALUE_DIAGNOSTIC_LENGTH)}'."
        )
    if NUGET_VERSION_PATTERN.fullmatch(value) is None:
        raise MsbuildPropertyResolutionError(
            f"MSBuild property '{property_name}' was not a valid NuGet version: "
            f"'{bounded_diagnostic(value, MAX_PROPERTY_VALUE_DIAGNOSTIC_LENGTH)}'."
        )

    return value


def remove_single_line_ending(value: str) -> str:
    """Remove the one line ending emitted by dotnet msbuild without hiding multiline output."""
    if value.endswith("\r\n"):
        return value[:-2]
    if value.endswith("\n"):
        return value[:-1]
    return value


def _query_msbuild_property(
    project_file: Path,
    property_name: str,
    *,
    configuration: str = "Release",
    working_directory: Path | None = None,
    timeout_seconds: float = MSBUILD_TIMEOUT_SECONDS,
) -> str:
    """Execute dotnet msbuild -getProperty and return the raw single-line value."""
    project_file = project_file.resolve()
    if not project_file.is_file():
        raise MsbuildPropertyResolutionError(f"MSBuild project was not found: {project_file}")

    try:
        result = subprocess.run(
            [
                "dotnet",
                "msbuild",
                str(project_file),
                "-nologo",
                f"-p:Configuration={configuration}",
                f"-getProperty:{property_name}",
            ],
            cwd=working_directory or project_file.parent,
            env={**os.environ, "DOTNET_CLI_TELEMETRY_OPTOUT": "1", "DOTNET_NOLOGO": "1"},
            check=True,
            capture_output=True,
            text=True,
            timeout=timeout_seconds,
        )
    except subprocess.TimeoutExpired as exc:
        diagnostic = bounded_diagnostic(exc.stderr or exc.stdout or "no diagnostic output")
        raise MsbuildPropertyResolutionError(
            f"Timed out after {timeout_seconds:g} seconds while evaluating MSBuild property "
            f"'{property_name}' from {bounded_diagnostic(project_file)}: {diagnostic}"
        ) from exc
    except subprocess.CalledProcessError as exc:
        diagnostic = bounded_diagnostic(exc.stderr or exc.stdout or "no diagnostic output")
        raise MsbuildPropertyResolutionError(
            f"Could not evaluate MSBuild property '{property_name}' from {bounded_diagnostic(project_file)}: "
            f"dotnet msbuild exited with code {exc.returncode}: {diagnostic}"
        ) from exc
    except OSError as exc:
        raise MsbuildPropertyResolutionError(
            f"Could not launch dotnet msbuild while evaluating property '{property_name}' from "
            f"{bounded_diagnostic(project_file)}: {bounded_diagnostic(exc)}"
        ) from exc

    return remove_single_line_ending(result.stdout)


def resolve_msbuild_property(
    project_file: Path,
    property_name: str,
    *,
    configuration: str = "Release",
    working_directory: Path | None = None,
    timeout_seconds: float = MSBUILD_TIMEOUT_SECONDS,
) -> str:
    """Query one evaluated MSBuild property from a project."""
    raw_value = _query_msbuild_property(
        project_file,
        property_name,
        configuration=configuration,
        working_directory=working_directory,
        timeout_seconds=timeout_seconds,
    )
    return validate_msbuild_property(property_name, raw_value)


def scrub_isolated_consumer_environment(env: Mapping[str, str] | None = None) -> dict[str, str]:
    """Return an environment copy without parent source-mapping or configuration overrides."""
    cleaned = dict(os.environ if env is None else env)
    for key in ISOLATED_CONSUMER_SCRUBBED_ENV_KEYS:
        cleaned.pop(key, None)
    return cleaned


def validate_source_mapping_mode(value: object) -> str:
    """Validate an evaluated HexalithSourceMappingMode value or normalize unset to 'unset'."""
    if not isinstance(value, str):
        raise MsbuildPropertyResolutionError(
            "MSBuild property 'HexalithSourceMappingMode' evaluated to a non-string value."
        )
    if value == "":
        return "unset"
    if not value.strip():
        raise MsbuildPropertyResolutionError(
            "MSBuild property 'HexalithSourceMappingMode' evaluated to whitespace."
        )
    if value != value.strip():
        raise MsbuildPropertyResolutionError(
            "MSBuild property 'HexalithSourceMappingMode' contained leading or trailing whitespace."
        )
    if "\r" in value or "\n" in value:
        raise MsbuildPropertyResolutionError(
            "MSBuild property 'HexalithSourceMappingMode' returned multiline output."
        )
    if any(marker in value for marker in UNRESOLVED_MSBUILD_MARKERS):
        raise MsbuildPropertyResolutionError(
            "MSBuild property 'HexalithSourceMappingMode' remained unresolved: "
            f"'{bounded_diagnostic(value, MAX_PROPERTY_VALUE_DIAGNOSTIC_LENGTH)}'."
        )
    if SOURCE_MAPPING_MODE_PATTERN.fullmatch(value) is None:
        raise MsbuildPropertyResolutionError(
            "MSBuild property 'HexalithSourceMappingMode' was not a valid mapping mode: "
            f"'{bounded_diagnostic(value, MAX_PROPERTY_VALUE_DIAGNOSTIC_LENGTH)}'."
        )
    return value


def resolve_source_mapping_mode(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the evaluated HexalithSourceMappingMode ('unset' when empty)."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    raw_value = _query_msbuild_property(
        project_file,
        "HexalithSourceMappingMode",
        working_directory=repository_root,
    )
    return validate_source_mapping_mode(raw_value)


def resolve_hexalith_commons_version(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the central Hexalith Commons version used by package publication."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    return resolve_msbuild_property(
        project_file,
        "HexalithCommonsVersion",
        working_directory=repository_root,
    )


def resolve_hexalith_event_store_version(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the central Hexalith EventStore version used by package publication."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    return resolve_msbuild_property(
        project_file,
        "HexalithEventStoreVersion",
        working_directory=repository_root,
    )


def resolve_hexalith_front_composer_version(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the central Hexalith FrontComposer version used by package publication."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    return resolve_msbuild_property(
        project_file,
        "HexalithFrontComposerVersion",
        working_directory=repository_root,
    )


def resolve_hexalith_tenants_version(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the central Hexalith Tenants version used by package publication."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    return resolve_msbuild_property(
        project_file,
        "HexalithTenantsVersion",
        working_directory=repository_root,
    )


def resolve_hexalith_mcp_cli_version(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the central Hexalith McpCli version used by package publication."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    return resolve_msbuild_property(
        project_file,
        "HexalithMcpCliVersion",
        working_directory=repository_root,
    )


def resolve_hexalith_memories_version(repository_root: Path = REPO_ROOT) -> str:
    """Resolve the central Hexalith Memories version used by package evaluation."""
    project_file = repository_root / CENTRAL_VERSION_PROJECT.relative_to(REPO_ROOT)
    return resolve_msbuild_property(
        project_file,
        "HexalithMemoriesVersion",
        working_directory=repository_root,
    )


def main() -> int:
    """Resolve a requested property for command-line diagnostics and tests."""
    parser = argparse.ArgumentParser(description="Resolve an evaluated MSBuild property.")
    parser.add_argument("project_file", type=Path, help="MSBuild project to evaluate.")
    parser.add_argument("property_name", help="Property name to resolve.")
    parser.add_argument("--configuration", default="Release", help="MSBuild configuration to evaluate.")
    args = parser.parse_args()

    print(
        resolve_msbuild_property(
            args.project_file,
            args.property_name,
            configuration=args.configuration,
            working_directory=REPO_ROOT,
        )
    )
    return 0


if __name__ == "__main__":
    try:
        raise SystemExit(main())
    except MsbuildPropertyResolutionError as exc:
        print(f"MSBuild property resolution failed: {exc}", file=sys.stderr)
        raise SystemExit(1)
