#!/usr/bin/env bash
# Đăng file bản cài -Dev của game Unity lên release game-dev của repo tải game, với tên cố định (bỏ số phiên bản): nút tải
# của https://dev.thapnhisuquan.com trỏ vào các tên đó (game-server.yml, matrix.game). Mỗi job build của flavor dev gọi
# một lần (game-build.yml), chạy song song nên release có thể vừa được job khác tạo.
#   release-dev-upload.sh <phiên bản> <file>...
# Cần GH_TOKEN (quyền ghi repo tải game) và PUBLIC_REPO (owner/repo).
# Release game-dev là bản prerelease và tag không bắt đầu bằng v: Game publish (xoá các bản v* cũ, đặt Latest cho bản
# người chơi) không đụng tới, và link releases/latest của người chơi không bao giờ trỏ vào bản dev. Chỉ --latest=false thì
# chưa đủ: khi repo chưa có bản nào được đặt Latest, GitHub tự gắn Latest cho release thường mới nhất (24/12/2026).
set -euo pipefail
version=$1
shift
: "${GH_TOKEN:?thiếu GH_TOKEN}" "${PUBLIC_REPO:?thiếu PUBLIC_REPO}"
tag=game-dev
title="Thập Nhị Sứ Quân Dev $version"

if ! gh release view "$tag" -R "$PUBLIC_REPO" >/dev/null 2>&1; then
  notes="Bản dev để thử với server Dev, không phải bản cho người chơi. Mở lên mặc định Offline: ở màn Đăng nhập bấm dòng \"Chế độ\" góc dưới bên trái để đổi sang server Dev. Mỗi bản mới đăng đè file cũ."
  gh release create "$tag" -R "$PUBLIC_REPO" --prerelease --title "$title" --notes "$notes" ||
    gh release view "$tag" -R "$PUBLIC_REPO" >/dev/null
fi
tmp=$(mktemp -d)
for f in "$@"; do
  n=$(basename "$f")
  n=${n/-$version/}
  cp "$f" "$tmp/$n"
  gh release upload "$tag" "$tmp/$n" -R "$PUBLIC_REPO" --clobber
  echo "$tag: $n ($(du -h "$tmp/$n" | cut -f1))"
  if [ -n "${GITHUB_STEP_SUMMARY:-}" ]; then
    echo "- [$n](https://github.com/$PUBLIC_REPO/releases/download/$tag/$n)" >> "$GITHUB_STEP_SUMMARY"
  fi
  rm -f "$tmp/$n"
done
gh release edit "$tag" -R "$PUBLIC_REPO" --title "$title" --prerelease >/dev/null
