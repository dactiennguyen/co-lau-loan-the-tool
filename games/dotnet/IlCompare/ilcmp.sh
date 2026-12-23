#!/bin/bash
# So IL của Core + Runtime + Dev giữa hai bản code, dùng khi refactor (docs/remake/unity-refactor.md):
# đổi tên thuần (trường, hàm, kiểu, alias) không tạo khác biệt vì định nghĩa trong assembly được so theo vị trí, không theo tên.
#   ilcmp.sh [--ignore-namespace] <git-rev-trước> [thư-mục-repo-sau (mặc định: repo chứa script)]
# Ra "differences: 0" khi hai bản biên dịch ra cùng logic. Dời file hay đổi thứ tự khai báo làm lệch vị trí: khi đó dùng
# --ignore-namespace (ghép kiểu theo tên đơn giản, thành viên theo tên + chữ ký, bỏ namespace; đổi tên kiểu hay thành viên thì hiện ra là khác).
# Cần Unity 2022.3.62f3 ở /Volumes/D/Unity (thư viện UnityEngine) và một mirror có Library (UNITY_LIB).
set -euo pipefail
MODE=(); if [ "${1:-}" = "--ignore-namespace" ]; then MODE=(--ignore-namespace); shift; fi
HERE=$(cd "$(dirname "$0")" && pwd); REPO=${2:-$(cd "$HERE/../../.." && pwd)}; REV=$1
UNITY_MANAGED=${UNITY_MANAGED:-/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/Managed}
UNITY_LIB=${UNITY_LIB:-/Volumes/D/TEST/unity-mirror-main/Library}
OUT=$(mktemp -d); trap 'rm -rf "$OUT"' EXIT
git -C "$REPO" archive "$REV" games/Assets/Games | tar -x -C "$OUT"; mkdir -p "$OUT/before" "$OUT/after"
proj() { cat > "$2/All.csproj" <<P
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>netstandard2.1</TargetFramework><LangVersion>9.0</LangVersion><EnableDefaultCompileItems>false</EnableDefaultCompileItems>
    <DefineConstants>UNITY_EDITOR;CLLT_MOCK;UNITY_2022_3_OR_NEWER;UNITY_ANDROID</DefineConstants>
    <Deterministic>true</Deterministic><NoWarn>\$(NoWarn);CS0618;CS0414;CS0649;CS0169;CS0067;CS8981</NoWarn><AllowUnsafeBlocks>true</AllowUnsafeBlocks>
  </PropertyGroup>
  <ItemGroup><Compile Include="$1/Core/**/*.cs;$1/Runtime/**/*.cs;$1/Dev/**/*.cs" /></ItemGroup>
  <ItemGroup>
    <Reference Include="$UNITY_MANAGED/UnityEngine/*.dll" Private="false" />
    <Reference Include="$UNITY_LIB/ScriptAssemblies/Unity*.dll" Private="false" />
    <Reference Include="$UNITY_LIB/ScriptAssemblies/Firebase*.dll" Private="false" />
  </ItemGroup>
</Project>
P
(cd "$2" && dotnet build -nologo -v q -o out >/dev/null) || { echo "build lỗi: $2"; exit 1; }; }
proj "$OUT/games/Assets/Games" "$OUT/before"; proj "$REPO/games/Assets/Games" "$OUT/after"
dotnet run --project "$HERE/ilcmp.csproj" -c Release -- ${MODE[@]+"${MODE[@]}"} "$OUT/before/out/All.dll" "$OUT/after/out/All.dll" | grep -v '^rename type\|^move type'
