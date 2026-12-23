#!/bin/bash
# Xem thú mới trong game: chỉ trên bản sao Unity (unity-mirror-maps), không bao giờ chạy Unity trong games/.
# Thú đã gắn (wire.py --write): đồng bộ games/ sang bản sao như mock.sh, chụp bằng mã thật (pet=9310…), rồi cmp các tệp
# thú trong bản sao với games/. docs/remake/pet-art.md.
#
#   mirror_check.sh <thư mục ra> [mã thú ...]     (mặc định 9310 9311 9312)
#   TRY_DIR=ai/kim_thiem/out mirror_check.sh <thư mục ra> 9312   thử tấm chưa gắn, chỉ trong bản sao
#   ICONS=1 mirror_check.sh <thư mục ra>          thêm icon túi mới chỉ trong bản sao (mirror_icons.py) + chụp Thợ rèn
#                                                 Khai Linh / Tẩy / xem món (smith-spirit-*), rồi trả bản sao như games/
set -euo pipefail
HERE=$(cd "$(dirname "$0")" && pwd)
ROOT=$(cd "$HERE/../.." && pwd)
OUT=${1:?thư mục ra}
shift
IDS=${*:-9310 9311 9312}
MIRROR=/Volumes/D/TEST/unity-mirror-maps
SRC=$ROOT/games
UNITY=/Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity
PW=Assets/GameAssets/pets-wings

if pgrep -f "projectPath.*$MIRROR" >/dev/null; then echo "Unity đang mở bản sao $MIRROR, chờ" >&2; exit 2; fi

rsync -a --delete "$SRC/Assets/Games/" "$MIRROR/Assets/Games/"
rsync -a "$SRC/Assets/GameAssets/" "$MIRROR/Assets/GameAssets/"
rsync -a "$SRC/Packages/" "$MIRROR/Packages/"
rsync -a "$SRC/ProjectSettings/" "$MIRROR/ProjectSettings/"

mkdir -p "$OUT"
OUT=$(cd "$OUT" && pwd)
IT=Assets/GameAssets/items
# TRY_DIR=<thư mục có pet_<mã>.png / .pet.bytes>: thử tấm chưa gắn (không đụng games/), chỉ chép vào bản sao; cuối lệnh
# trả về như games/ và cmp như mọi lần
if [ -n "${TRY_DIR:-}" ]; then
  for f in "$TRY_DIR"/pet_*.png "$TRY_DIR"/pet_*.pet.bytes; do [ -f "$f" ] && cp "$f" "$MIRROR/$PW/"; done
fi
if [ -n "${ICONS:-}" ]; then
  /usr/bin/python3 "$HERE/mirror_icons.py" "$MIRROR" "$OUT/icon_root"
fi
rm -f "$OUT/mock.txt"
W='world:M1+cx=0+cy=604+x=240+y=672+gender=1'
SCREENS=""
for id in $IDS; do
  P="$W+pet=$id"
  [ -n "${ONLY_TICKS:-}" ] || SCREENS="$SCREENS,$P,$P+petmode=5,$P+petmode=2,$P+petjump=20,fix08b:pet:$id"
  # chạy theo: nhiều độ dài để bắt các bước nhảy (Kim Thiềm nhảy có lift). Phải đặt y=600: ở y=672 nhân vật rơi xuống
  # làn dưới khi chạy, thú mọi loại (cả Slime, Chồn gốc) ở trạng thái jump suốt; y=600 nhân vật chạy trên cỏ, thú ở move
  R='world:M1+cx=0+cy=604+x=240+y=600+gender=1'"+pet=$id"
  for t in ${TICKS:-26 28 30 32 34 36 38 40}; do SCREENS="$SCREENS,$R+petticks=$t+petdir=1"; done
done
[ -z "${ICONS:-}" ] || SCREENS="$SCREENS,smith-spirit-info,smith-spirit-open,smith-spirit-wash,mock-bag-actions"
SCREENS=${SCREENS#,}
export CLLT_MAPS_DIR="$ROOT/game-server/data/maps"
set +e
CLLT_MOCK_OUT="$OUT" CLLT_MOCK_SCREENS="$SCREENS" "$UNITY" -batchmode -projectPath "$MIRROR" \
  -executeMethod Games.EditorTools.UiMock.Batch -logFile "$OUT/unity.log"
CODE=$?
set -e
[ -f "$OUT/mock.txt" ] && cat "$OUT/mock.txt" || grep -E "error CS|Exception" "$OUT/unity.log" | head -20

# Unity ghi thêm khối iPhone vào .meta khi nhập: trả .meta của thú về như games/, rồi cmp
for id in $IDS; do
  for f in png png.meta pet.bytes pet.bytes.meta; do
    cp -p "$SRC/$PW/pet_$id.$f" "$MIRROR/$PW/pet_$id.$f"
    cmp "$SRC/$PW/pet_$id.$f" "$MIRROR/$PW/pet_$id.$f"
  done
done
cmp "$SRC/Assets/Games/Content/CharacterExtraArt.asset" "$MIRROR/Assets/Games/Content/CharacterExtraArt.asset"
if [ -n "${ICONS:-}" ]; then
  # icon chỉ để xem: bỏ khỏi bản sao (dời sang thư mục ra), trả ItemArt.asset + ItemCatalog.txt như games/
  mkdir -p "$OUT/removed"
  for ic in 343 344 345; do
    [ -f "$SRC/$IT/i$ic.png" ] && continue
    for f in png png.meta; do [ -f "$MIRROR/$IT/i$ic.$f" ] && mv "$MIRROR/$IT/i$ic.$f" "$OUT/removed/"; done
  done
  rsync -a --delete "$SRC/Assets/Games/" "$MIRROR/Assets/Games/"
  cmp "$SRC/Assets/Games/Content/ItemArt.asset" "$MIRROR/Assets/Games/Content/ItemArt.asset"
  cmp "$SRC/Assets/Games/Resources/ItemCatalog.txt" "$MIRROR/Assets/Games/Resources/ItemCatalog.txt"
  echo "bản sao: icon thử đã bỏ, ItemArt + ItemCatalog khớp games/"
fi
echo "bản sao khớp games/ (tệp thú + CharacterExtraArt)"
exit $CODE
