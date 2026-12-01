#!/usr/bin/env bash
# Chạy trên máy chủ, do job "Deploy" của .github/workflows/game-server.yml gửi lên cùng docker-compose*.yml
# (game-server/README.md, mục "CI/CD"). Cập nhật hai môi trường, mỗi môi trường một thư mục:
#   /opt/ahlt/production   docker-compose.yml + docker-compose.production.yml + .env (image tag latest)
#   /opt/ahlt/development  docker-compose.yml + .env (image tag dev)
# Mỗi thư mục: chép compose mới, sửa .env cho khớp (xem fix_env), pull image, up -d --wait. Thư mục chưa có .env thì
# bỏ qua: file env và mật khẩu trong đó chỉ tạo trên máy chủ, không đi qua CI.
# Không in giá trị nào trong .env.
set -euo pipefail

src="$(cd "$(dirname "$0")" && pwd)"
root="${AHLT_ROOT:-/opt/ahlt}"
failed=0

# Mật khẩu tạm cho tài khoản quản trị đầu tiên: file admin-seed đi kèm (secret GAME_ADMIN_SEED_PASSWORD của CI), không
# có hay ngắn hơn 12 ký tự (server từ chối) thì sinh ngẫu nhiên.
seed=""
if [ -s "$src/admin-seed" ]; then
  seed="$(cat "$src/admin-seed")"
  if [ "${#seed}" -lt 12 ]; then
    echo "::warning::GAME_ADMIN_SEED_PASSWORD ngắn hơn 12 ký tự: dùng mật khẩu ngẫu nhiên"
    seed=""
  fi
fi

# .env tạo trước khi admin chuyển sang username/password còn GAME_ADMIN_TOKEN (server mới từ chối nó). Bỏ dòng đó; chưa
# có GAME_ADMIN_USER thì thêm tài khoản quản trị đầu tiên "admin" với mật khẩu tạm ở trên (chỉ dùng khi database chưa có
# tài khoản nào; đổi trong trang quản trị). Xem trên máy chủ: grep '^GAME_ADMIN_' <thư mục>/.env
fix_env() {
  local f="$1" changed=0
  if grep -q '^GAME_ADMIN_TOKEN=' "$f"; then
    cp -p "$f" "$f.bak-$(date +%Y%m%d%H%M%S)"
    sed -i '/^GAME_ADMIN_TOKEN=/d' "$f"
    echo "  .env: bỏ GAME_ADMIN_TOKEN (bản cũ lưu ở $f.bak-*)"
    changed=1
  fi
  if ! grep -q '^GAME_ADMIN_USER=.' "$f"; then
    [ "$changed" = 1 ] || cp -p "$f" "$f.bak-$(date +%Y%m%d%H%M%S)"
    local pw="$seed"
    # Gán riêng để set -e dừng script khi openssl lỗi, thay vì ghi mật khẩu rỗng.
    [ -n "$pw" ] || pw="$(openssl rand -hex 16)"
    sed -i '/^GAME_ADMIN_USER=/d;/^GAME_ADMIN_PASSWORD=/d' "$f"
    printf 'GAME_ADMIN_USER=admin\nGAME_ADMIN_PASSWORD=%s\n' "$pw" >>"$f"
    if [ -n "$seed" ]; then
      echo "  .env: thêm GAME_ADMIN_USER=admin, GAME_ADMIN_PASSWORD = GAME_ADMIN_SEED_PASSWORD"
    else
      echo "  .env: thêm GAME_ADMIN_USER=admin và GAME_ADMIN_PASSWORD ngẫu nhiên"
    fi
  fi
  chmod 600 "$f" "$f".bak-* 2>/dev/null || true
}

# deploy <tên thư mục> <file compose…> -- <cờ thêm cho up>
deploy() {
  local name="$1" dir="$root/$1"
  shift
  local files=() up=()
  while [ $# -gt 0 ] && [ "$1" != "--" ]; do files+=("$1"); shift; done
  [ $# -gt 0 ] && shift
  up=("$@")

  echo "== $name ($dir)"
  if [ ! -f "$dir/.env" ]; then
    echo "  chưa có $dir/.env: bỏ qua"
    return 0
  fi
  for f in "${files[@]}"; do install -m 644 "$src/$f" "$dir/$f"; done
  fix_env "$dir/.env"
  (
    cd "$dir"
    docker compose pull --quiet
    docker compose up -d --remove-orphans --wait --wait-timeout 300 "${up[@]}"
    docker compose ps --format 'table {{.Name}}\t{{.Image}}\t{{.Status}}'
  ) || { echo "::error::Deploy $name lỗi"; failed=1; }
}

deploy production docker-compose.yml docker-compose.production.yml --
deploy development docker-compose.yml -- --no-build

# Image cũ không còn tag (sau mỗi lần pull) chiếm đĩa; chỉ xoá image lơ lửng, không đụng volume.
docker image prune -f >/dev/null

exit "$failed"
