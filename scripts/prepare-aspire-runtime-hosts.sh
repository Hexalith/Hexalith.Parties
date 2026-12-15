#!/usr/bin/env bash
set -euo pipefail

script="${BASH_SOURCE[0]}"
if [[ "$script" != */* ]]; then
    script="./$script"
fi
exec python3 -- "${script%/*}/prepare_aspire_runtime_hosts.py" "$@"
