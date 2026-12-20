#!/usr/bin/env bash
# Give the parallel source builds their own systemd user scope on shared Linux hosts.
set -euo pipefail
cd -- "$(dirname -- "${BASH_SOURCE[0]}")/.."

# Prefer side-by-side installations for this launch only. The runner validates versions.
aspire="$HOME/.hexalith/aspire/17.0.1"
dapr="$HOME/.hexalith/dapr/cli-1.19.1-runtime-1.19.3"
if [[ -x "$aspire/aspire" ]]; then
    export PATH="$aspire:$PATH"
fi
if [[ -x "$dapr/tools/dapr" ]]; then
    export HEXALITH_DAPR_HOME="$dapr"
fi

# Affinity reaches the SDK workers even when the runner filters environment variables.
cpus=$(python3 -c 'import os; print(",".join(map(str, sorted(os.sched_getaffinity(0))[:24])))')
exec systemd-run --user --scope --quiet taskset -c "$cpus" \
    dotnet tool run hexalith-module -- debug --manifest module/hexalith.module-manifest.v2.json "$@"
