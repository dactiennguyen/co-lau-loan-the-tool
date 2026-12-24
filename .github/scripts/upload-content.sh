#!/usr/bin/env bash
# Đăng dữ liệu tải sau của game Unity (games/README.md mục "Dữ liệu tải sau") vào release assets-<nền tảng>-<đời><hậu tố>
# của repo tải game. Dùng chung cho game-publish.yml (bản thường), game-build.yml (bản dev, hậu tố -dev) và
# game-ios-testflight.yml (iOS).
#   upload-content.sh <thư mục dữ liệu> <nền tảng> [hậu tố tag]
# <thư mục dữ liệu> là ServerData/<nền tảng> của CiBuild: catalog_<đời>.json, catalog_<đời>.hash và các gói .bundle.
# Cần GH_TOKEN (quyền ghi repo tải game) và PUBLIC_REPO (owner/repo).
# Thứ tự: gói .bundle trước (gói đã có thì bỏ qua: tên có mã băm nội dung, cùng tên là giống hệt), danh mục .json rồi .hash
# sau cùng, để app không thấy danh mục mới khi gói chưa lên; xong mới xoá gói không còn dùng.
set -euo pipefail
dir=$1
platform=$2
suffix=${3:-}
: "${GH_TOKEN:?thiếu GH_TOKEN}" "${PUBLIC_REPO:?thiếu PUBLIC_REPO}"

catalog=$(cd "$dir" && ls catalog_*.json)
gen=${catalog#catalog_}
gen=${gen%.json}
[ -f "$dir/catalog_$gen.hash" ] || { echo "::error::$dir thiếu catalog_$gen.hash"; exit 1; }
tag="assets-$platform-$gen$suffix"
kind=${suffix:+ (bản dev)}

if ! gh release view "$tag" -R "$PUBLIC_REPO" >/dev/null 2>&1; then
  gh release create "$tag" -R "$PUBLIC_REPO" --latest=false --title "Dữ liệu game $platform ($gen$suffix)" \
    --notes "Dữ liệu game tải sau (hình ảnh, bản đồ, hiệu ứng) cho $platform, đời $gen$kind. Game tự tải khi mở, không tải tay."
fi
have=$(gh release view "$tag" -R "$PUBLIC_REPO" --json assets --jq '.assets[].name')
uploaded=0
for f in "$dir"/*.bundle; do
  n=$(basename "$f")
  if ! grep -qxF "$n" <<<"$have"; then
    gh release upload "$tag" "$f" -R "$PUBLIC_REPO" --clobber
    uploaded=$((uploaded + 1))
  fi
done
gh release upload "$tag" "$dir/$catalog" -R "$PUBLIC_REPO" --clobber
gh release upload "$tag" "$dir/catalog_$gen.hash" -R "$PUBLIC_REPO" --clobber
gh release view "$tag" -R "$PUBLIC_REPO" --json assets --jq '.assets[].name' | while read -r n; do
  if [ ! -e "$dir/$n" ]; then
    echo "Xoá gói cũ $n"
    gh release delete-asset "$tag" "$n" -R "$PUBLIC_REPO" --yes
  fi
done
echo "$tag: $(ls "$dir" | wc -l | tr -d ' ') file, $(du -sh "$dir" | cut -f1), tải lên $uploaded gói mới"
if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
  echo "- \`$tag\`: tải lên $uploaded gói mới, danh mục $catalog" >> "$GITHUB_STEP_SUMMARY"
fi
