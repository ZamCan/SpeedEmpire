#!/usr/bin/env bash
# Compile the project against Unity's exact 2022.3.62f1 assemblies and bundled uGUI source.
set -euo pipefail
base_dir="$(pwd)"
scratch_dir="$(mktemp -d)"
trap 'rm -rf "$scratch_dir"' EXIT
editor_url='https://download.unity3d.com/download_unity/4af31df58517/LinuxEditorInstaller/Unity-2022.3.62f1.tar.xz'
curl --fail --location --retry 2 "$editor_url" -o "$scratch_dir/editor.tar.xz"
tar -xJf "$scratch_dir/editor.tar.xz" -C "$scratch_dir" --wildcards --wildcards-match-slash '*/Data/Managed/*' '*/Data/Resources/PackageManager/BuiltInPackages/com.unity.ugui/*'
rm "$scratch_dir/editor.tar.xz"
python3 "$base_dir/Tools/CI/compile_unity.py" "$scratch_dir" "$base_dir"
