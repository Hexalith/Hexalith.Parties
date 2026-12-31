#!/usr/bin/env bash
set -euo pipefail
: "${TMPDIR:?Use run-with-temp}"
mkdir -p "$TMPDIR/parties/references" "$TMPDIR/feed"
rsync -a --exclude bin --exclude obj src *.props *.targets .editorconfig global.json README.md .gitmodules eng "$TMPDIR/parties/"
ln -s "$PWD/references/Hexalith.Builds" "$TMPDIR/parties/references/Hexalith.Builds"
(
    cd "$TMPDIR/parties"
    version="1.0.$RANDOM"
    for part in Contracts Client; do
        dotnet pack "src/Hexalith.Parties.$part" -c Release -o "$TMPDIR/feed" -v:q -m:1 \
            -p:HexalithSourceMappingMode=package -p:PackageVersion="$version" -p:MinVerVersionOverride="$version"
    done
    bash eng/installed-identity/build.sh "$TMPDIR/feed" "$version" "$version"
    echo "$version" > "$TMPDIR/version"
)
openssl req -x509 -newkey rsa:2048 -nodes -days 1 -subj '/CN=localhost' -addext 'subjectAltName=DNS:localhost' \
    -keyout "$TMPDIR/key.pem" -out "$TMPDIR/cert.pem" 2>/dev/null
python3 -B -m unittest discover -s tests/installed-identity -v
