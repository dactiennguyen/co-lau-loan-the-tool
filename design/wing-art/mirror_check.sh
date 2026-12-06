#!/bin/bash
# Xem cánh mới trong game: chỉ trên bản sao Unity (unity-mirror-maps), không bao giờ chạy Unity trong games/.
# Cánh chưa gắn: đè tạm ảnh + .fx của cánh mới lên ô 130000 (Cánh Tiên) / 130100 (Cánh Quỷ) của bản sao (mã tấm trong .fx
# đổi theo ô), chụp bản đồ đứng, chạy và trận, rồi trả tệp từ games/ và cmp. docs/remake/wing-pet-art.md mục 6.
#
#   mirror_check.sh <thư mục ra> <khoá ở ô 130000> [khoá ở ô 130100]
# Mock trận (battle-wing-*) luôn mặc 130000, nên cánh muốn chụp trận phải ở ô 130000: chạy hai lần, mỗi khoá một lần.
set -euo pipefail
HERE=$(cd "$(dirname "$0")" && pwd)
ROOT=$(cd "$HERE/../.." && pwd)
OUT=${1:?thư mục ra}; K0=${2:?khoá ô 130000}; K1=${3:-}
MIRROR=/Volumes/D/TEST/unity-mirror-maps
SRC=$ROOT/games
UNITY=/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity
PW=Assets/GameAssets/pets-wings
FILES="130000.png 130099.fx.bytes 130100.png 130199.fx.bytes"
IT=Assets/GameAssets/items   # ICONS=1: icon mới (ai/icons/i341, i342) đè tạm lên i163 / i164 để xem trong cửa sổ Chế tạo cánh, Bản thân

if pgrep -fl "Unity.*unity-mirror-maps" >/dev/null; then echo "Unity đang mở bản sao $MIRROR, chờ" >&2; exit 2; fi

rsync -a --delete "$SRC/Assets/Games/" "$MIRROR/Assets/Games/"
rsync -a "$SRC/Assets/GameAssets/" "$MIRROR/Assets/GameAssets/"
rsync -a "$SRC/Packages/" "$MIRROR/Packages/"
rsync -a "$SRC/ProjectSettings/" "$MIRROR/ProjectSettings/"

mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd)
restore() {
  for f in $FILES; do
    cp -p "$SRC/$PW/$f" "$MIRROR/$PW/$f"; cp -p "$SRC/$PW/$f.meta" "$MIRROR/$PW/$f.meta"
    cmp "$SRC/$PW/$f" "$MIRROR/$PW/$f"; cmp "$SRC/$PW/$f.meta" "$MIRROR/$PW/$f.meta"
  done
  for f in i163.png i164.png; do
    cp -p "$SRC/$IT/$f" "$MIRROR/$IT/$f"; cp -p "$SRC/$IT/$f.meta" "$MIRROR/$IT/$f.meta"
    cmp "$SRC/$IT/$f" "$MIRROR/$IT/$f"; cmp "$SRC/$IT/$f.meta" "$MIRROR/$IT/$f.meta"
  done
  cmp "$SRC/Assets/Games/Content/CharacterExtraArt.asset" "$MIRROR/Assets/Games/Content/CharacterExtraArt.asset"
  echo "bản sao khớp games/ (tệp cánh + CharacterExtraArt)"
}
trap restore EXIT
/usr/bin/python3 "$HERE/wing_art.py" slot "$K0" 130000 "$MIRROR/$PW"
[ -n "$K1" ] && /usr/bin/python3 "$HERE/wing_art.py" slot "$K1" 130100 "$MIRROR/$PW"
if [ -n "${ICONS:-}" ]; then cp "$HERE/ai/icons/i341.png" "$MIRROR/$IT/i163.png"; cp "$HERE/ai/icons/i342.png" "$MIRROR/$IT/i164.png"; fi

W='M1+cx=0+cy=604+x=240+y=672+gender=1'
SCREENS="world:$W+wing=130000,world:$W+wing=130000+run=1,world:$W+wing=130000+run=0"
[ -n "$K1" ] && SCREENS="$SCREENS,world:$W+wing=130100,world:$W+wing=130100+run=1,world:$W+wing=130100+run=0"
SCREENS="$SCREENS,attack:6:$W+wing=130000,attack:10:$W+wing=130000,move:20:r:$W+wing=130000,move:20:l:$W+wing=130000"
SCREENS="$SCREENS,battle-wing-attack:4,battle-wing-attack:8,battle-wing-attack:14,battle-wing-attack:22,battle-wing-hurt:12,battle-wing-cast:6"
SCREENS=${SCREENS_OVERRIDE:-$SCREENS}
export CLLT_MAPS_DIR="$ROOT/game-server/data/maps"
set +e
CLLT_MOCK_OUT="$OUT" CLLT_MOCK_SCREENS="$SCREENS" "$UNITY" -batchmode -projectPath "$MIRROR" \
  -executeMethod Games.EditorTools.UiMock.Batch -logFile "$OUT/unity.log"
CODE=$?
set -e
[ -f "$OUT/mock.txt" ] && cat "$OUT/mock.txt" || grep -E "error CS|Exception" "$OUT/unity.log" | head -20
exit $CODE
