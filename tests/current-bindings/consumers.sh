#!/usr/bin/env bash
# Called from the isolated Parties copy in verify.sh.
set -euo pipefail
: "${TMPDIR:?Use run-with-temp}"
version="1.0.0-current.$RANDOM.$RANDOM"
mkdir "$TMPDIR/feed"
for package in Contracts Client; do
    dotnet pack "src/Hexalith.Parties.$package" -c Release -o "$TMPDIR/feed" -v:q \
        -p:HexalithSourceMappingMode=package -p:PackageVersion="$version" -p:MinVerVersionOverride=1.0.0
done
for mode in source candidate; do
    dest="$TMPDIR/$mode"
    mkdir "$dest"
    cp tests/current-bindings/consumer/*.cs global.json "$dest/"
    cat > "$dest/Consumer.csproj" <<EOF
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <OutputType>Exe</OutputType>
    <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
EOF
    for package in Client Contracts; do
        name="Hexalith.Parties.$package"
        if [[ "$mode" == source ]]; then
            echo "    <ProjectReference Include=\"../parties/src/$name/$name.csproj\" />"
        else
            echo "    <PackageReference Include=\"$name\" Version=\"[$version]\" />"
        fi
    done >> "$dest/Consumer.csproj"
    echo '  </ItemGroup></Project>' >> "$dest/Consumer.csproj"
    config=Debug
    opts=()
    if [[ "$mode" == candidate ]]; then
        config=Release
        opts=("-p:RestorePackagesPath=$dest/packages" "-p:RestoreAdditionalProjectSources=$TMPDIR/feed")
    fi
    dotnet build "$dest/Consumer.csproj" -c "$config" -v:q -m:1 -p:MinVerVersionOverride=1.0.0 "${opts[@]}"
    cp -r "$dest/bin/$config/net11.0" "$dest/probe"
done
python3 - "$TMPDIR" "$version" <<'CHECK'
import json, sys, zipfile, hashlib
from pathlib import Path
root, version = Path(sys.argv[1]), sys.argv[2]
for mode in ["source", "candidate"]:
    graph = json.loads((root/mode/"obj/project.assets.json").read_text())["libraries"]
    if mode == "candidate" and any(v["type"] != "package" for v in graph.values()):
        raise SystemExit("Project fallback in candidate")
    for package in ["Hexalith.Parties.Contracts", "Hexalith.Parties.Client"]:
        [key] = [k for k in graph if k.startswith(package + "/")]
        if mode == "source":
            if graph[key]["type"] != "project": raise SystemExit("Source not selected")
            continue
        file = root/"feed"/f"{package}.{version}.nupkg"
        dll = package + ".dll"
        if key != package + "/" + version or zipfile.ZipFile(file).read("lib/net11.0/"+dll) != (root/mode/"probe"/dll).read_bytes():
            raise SystemExit("Candidate bytes differ")
        print(key, hashlib.sha256(file.read_bytes()).hexdigest())
CHECK
