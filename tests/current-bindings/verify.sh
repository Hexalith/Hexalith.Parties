#!/usr/bin/env bash
# From the Parties root, run with run-with-temp bash tests/current-bindings/verify.sh.
set -euo pipefail
: "${TMPDIR:?Use run-with-temp}"
root=$PWD
for repo in parties tenants platform eventstore; do
    from="$root/../$repo"
    dest="$TMPDIR/$repo"
    mkdir -p "$dest/references"
    (cd "$from" && rsync -a --exclude bin --exclude obj --exclude node_modules --exclude TestResults \
        src *.props *.targets global.json .gitmodules "$dest/")
    for path in .editorconfig tests/Directory.Build.props eng module; do
        if test -e "$from/$path"; then
            (cd "$from" && rsync -aR --exclude bin --exclude obj --exclude node_modules "$path" "$dest/")
        fi
    done
    ln -sfn "$from/references/Hexalith.Builds" "$dest/references/Hexalith.Builds"
done
rsync -aR --exclude bin --exclude obj tests/current-bindings tests/Hexalith.Parties.IntegrationTests/Identity "$TMPDIR/parties/"
cp README.md "$TMPDIR/parties/"
cp ../agents/tests/identity/PredefinedApproverExample.cs "$TMPDIR/parties/tests/current-bindings/consumer/"
cd "$TMPDIR/parties"
dotnet build tests/current-bindings/CurrentBindings.Tests.csproj -c Release -m:1 -v:q \
    -p:HexalithEventStoreRoot="$TMPDIR/eventstore" -p:HexalithPlatformRoot="$TMPDIR/platform" \
    -p:HexalithTenantsRoot="$TMPDIR/tenants" -p:HexalithSourceMappingMode=package -p:MinVerVersionOverride=1.0.0
bash tests/current-bindings/consumers.sh
dotnet tests/current-bindings/bin/Release/net11.0/CurrentBindings.Tests.dll "$@"
