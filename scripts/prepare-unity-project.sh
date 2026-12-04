#!/usr/bin/env bash
set -euo pipefail

repository="$(cd "$(dirname "$0")/.." && pwd)"
mkdir -p "${1:?Pass a new Unity project directory}"
project="$(cd "$1" && pwd)"
if [[ -n "$(ls -A "$project")" ]]; then
    echo "Use an empty directory for the generated Unity project." >&2
    exit 1
fi

mkdir -p "$project/Assets/MiningTown/Generated"
cp -R "$repository/UnityProject/Packages" "$repository/UnityProject/ProjectSettings" "$project/"
cp "$repository/MiningTown_SavePrototype_v2/MiningTown.meta" "$project/Assets/"
rsync -a --exclude='.*' --exclude='MiningTownCainos*' --exclude='/Generated*' \
    "$repository/MiningTown_SavePrototype_v2/MiningTown/" "$project/Assets/MiningTown/"
cp "$repository/UnityProject/DemoScene.meta" "$project/Assets/MiningTown/Generated.meta"
cp "$repository/UnityProject/DemoScene/"* "$project/Assets/MiningTown/Generated/"
