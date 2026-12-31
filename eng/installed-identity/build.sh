#!/usr/bin/env bash
# Build the two probe directories from an isolated Parties copy and a nominated feed.
set -euo pipefail
: "${TMPDIR:?Use run-with-temp}"
feed=$1
client=$2
contracts=$3
for version in "$client" "$contracts"; do
    [[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]]
done
for mode in source released; do
    dest="$TMPDIR/build-$mode"
    mkdir "$dest"
    cp eng/installed-identity/*.cs global.json "$dest/"
    cat > "$dest/Probe.csproj" <<EOF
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
            echo "    <ProjectReference Include=\"$PWD/src/$name/$name.csproj\" />"
        else
            version=$client; if [[ "$package" == Contracts ]]; then version=$contracts; fi
            echo "    <PackageReference Include=\"$name\" Version=\"[$version]\" />"
        fi
    done >> "$dest/Probe.csproj"
    echo '  </ItemGroup></Project>' >> "$dest/Probe.csproj"
    config=Debug
    opts=()
    if [[ "$mode" == released ]]; then
        config=Release
        opts=("-p:RestorePackagesPath=$dest/packages" "-p:RestoreAdditionalProjectSources=$feed")
    fi
    dotnet build "$dest/Probe.csproj" -c "$config" -v:q -m:1 -p:MinVerVersionOverride=1.0.0 "${opts[@]}"
    output="$TMPDIR/$mode"
    mkdir "$output"
    cp -R "$dest/bin/$config/net11.0/." "$output/"
    cp "$dest/obj/project.assets.json" "$output/"
done
cp "$feed/Hexalith.Parties.Client.$client.nupkg" "$output/Hexalith.Parties.Client.nupkg"
cp "$feed/Hexalith.Parties.Contracts.$contracts.nupkg" "$output/Hexalith.Parties.Contracts.nupkg"
