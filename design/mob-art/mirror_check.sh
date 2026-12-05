#!/bin/bash
# Xem quái mới trong game thật (mirror Unity, KHÔNG BAO GIỜ trong games/): tạm chép tấm mới đè lên Gà Điên (100000, con đầu
# của M1 mà mock màn đánh dùng), chụp màn đánh + map M1, rồi trả lại tấm gốc từ games/.
#   design/mob-art/mirror_check.sh <thư mục có 100000.png 100009.fx.bytes 100008.png 100008.fx.bytes> <thư mục ảnh ra>
# Dựng thư mục vào bằng build.py của quái với số tấm 100000, ví dụ: python3 ai/khi_da/build.py 100000 /tmp/x
set -euo pipefail
SRC=$(cd "$1" && pwd); mkdir -p "$2"; OUT=$(cd "$2" && pwd)          # tuyệt đối: script cd vào mirror trước khi chụp
REPO=$(cd "$(dirname "$0")/../.." && pwd)
MIRROR=/Volumes/D/TEST/unity-mirror-maps
MOBS=$MIRROR/Assets/GameAssets/mobs
FILES="100000.png 100009.fx.bytes 100008.png 100008.fx.bytes"
mkdir -p "$OUT"
pgrep -f "projectPath $MIRROR|projectPath \. .*unity-mirror" >/dev/null && { echo "Unity đang mở mirror, đóng trước"; exit 1; }
restore() { for f in $FILES; do cp "$REPO/games/Assets/GameAssets/mobs/$f" "$MOBS/$f"; done; echo "đã trả tấm Gà Điên gốc"; }
trap restore EXIT
for f in $FILES; do cp "$SRC/$f" "$MOBS/$f"; done
cd "$MIRROR"
CLLT_MAPS_DIR=$REPO/game-server/data/maps CLLT_MOCK_OUT=$OUT \
CLLT_MOCK_SCREENS="${SCREENS:-battle,battle-mobattack:2,battle-mobattack:5,battle-mobattack:8,battle-mobattack:14,battle-attack:6,battle-attack:14,world:M1+x=400+y=640}" \
  /Volumes/D/Unity/2022.3.62f3/Unity.app/Contents/MacOS/Unity -batchmode -projectPath . \
  -executeMethod Games.EditorTools.UiMock.Batch -logFile "$OUT/unity.log" || true
cat "$OUT/mock.txt"
