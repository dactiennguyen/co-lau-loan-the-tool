#!/usr/bin/env bash
# Đóng bộ cài Windows (.exe) từ thư mục build Unity StandaloneWindows64 bằng NSIS (games/README.md mục "Bộ cài Windows").
#   games/installer/build-windows.sh <thư mục build> <file .exe ra> <phiên bản a.b.c, ví dụ 1.0.1> <production|dev>
# Cần makensis (gói nsis); có wrestool (gói icoutils) thì bộ cài dùng icon của game, không có thì icon mặc định của NSIS.
set -euo pipefail

src=$(cd "$1" && pwd)
out=$(mkdir -p "$(dirname "$2")" && cd "$(dirname "$2")" && pwd)/$(basename "$2")
version=$3
flavor=$4
here=$(cd "$(dirname "$0")" && pwd)
exe=ThapNhiSuQuan

[ -f "$src/$exe.exe" ] || { echo "Không thấy $src/$exe.exe"; exit 1; }
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+$ ]] || { echo "Phiên bản phải dạng X.Y.Z: $version"; exit 1; }

tmp=$(mktemp -d)
trap 'rm -rf "$tmp"' EXIT

# Macro RemoveFiles: từng mục cấp đầu của bản build (trừ *_DoNotShip, ký hiệu debug không đưa cho người chơi).
{
  echo '!macro RemoveFiles'
  for p in "$src"/*; do
    n=$(basename "$p")
    case "$n" in *_DoNotShip) continue ;; esac
    case "$n" in *'"'* | *'$'*) echo "Tên file lạ: $n" >&2; exit 1 ;; esac
    if [ -d "$p" ]; then printf '  RMDir /r "$INSTDIR\\%s"\n' "$n"; else printf '  Delete "$INSTDIR\\%s"\n' "$n"; fi
  done
  echo '!macroend'
} > "$tmp/files.nsh"

args=()
if command -v wrestool > /dev/null && wrestool -x -t 14 -o "$tmp/" "$src/$exe.exe" 2> /dev/null; then
  ico=$(ls "$tmp"/*.ico 2> /dev/null | head -1 || true)
  if [ -n "$ico" ]; then args+=("-DICON=$ico"); else echo "::warning::$exe.exe không có icon: bộ cài dùng icon mặc định"; fi
else
  echo "::warning::Không lấy được icon từ $exe.exe (thiếu wrestool?): bộ cài dùng icon mặc định"
fi
[ "$flavor" = dev ] && args+=(-DDEV)

size_kb=$(du -sk --exclude='*_DoNotShip' "$src" | cut -f1)
makensis -V2 -INPUTCHARSET UTF8 \
  "-DVERSION=$version" "-DSRC=$src" "-DOUT=$out" "-DSIZE_KB=$size_kb" "-DFILES=$tmp/files.nsh" "${args[@]}" \
  "$here/windows.nsi"
ls -la "$out"
