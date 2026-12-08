#!/usr/bin/env bash
# Chạy trên máy chủ, do job "Deploy" của .github/workflows/game-server.yml gửi lên cùng docker-compose*.yml và
# deploy/Caddyfile (game-server/README.md, mục "CI/CD"): `deploy-vps.sh production` hay `deploy-vps.sh development`
# (push main chỉ chạy development; production phải chạy tay workflow). Mỗi môi trường một thư mục:
#   /opt/ahlt/production   docker-compose.yml + docker-compose.production.yml + .env (image tag latest)
#   /opt/ahlt/development  docker-compose.yml + .env (image tag dev)
# Mỗi thư mục: chép compose mới, sửa .env cho khớp (fix_env, add_web, cổng game và API công khai), pull image, up -d
# --wait. Thư mục chưa có .env thì bỏ qua: file env và mật khẩu trong đó chỉ tạo trên máy chủ, không đi qua CI. Lần
# production cập nhật thêm Caddy (/opt/ahlt/proxy, update_proxy): Caddyfile chung cho mọi tên miền, sửa nó có thể làm
# hỏng production nên không để lần development đụng vào.
# Không in giá trị nào trong .env.
set -euo pipefail

target="${1:-}"
case "$target" in
  production | development) ;;
  *)
    echo "::error::Dùng: deploy-vps.sh production|development"
    exit 2
    ;;
esac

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

# File .env viết tay có thể thiếu xuống dòng ở cuối: thêm trước khi ghi nối, kẻo biến mới dính vào biến cuối.
ensure_nl() {
  [ ! -s "$1" ] || [ -z "$(tail -c1 "$1")" ] || echo >>"$1"
}

# .env tạo trước khi admin chuyển sang username/password còn GAME_ADMIN_TOKEN (server mới từ chối nó). Bỏ dòng đó và,
# nếu chưa có GAME_ADMIN_USER, thêm tài khoản quản trị đầu tiên "admin" với mật khẩu tạm ở trên (server chỉ dùng khi
# database chưa có tài khoản nào; đổi trong trang quản trị). Chỉ làm khi còn GAME_ADMIN_TOKEN: sau khi drop_seed xoá
# GAME_ADMIN_USER / GAME_ADMIN_PASSWORD thì lần deploy sau không thêm lại.
fix_env() {
  local f="$1"
  grep -q '^GAME_ADMIN_TOKEN=' "$f" || return 0
  cp -p "$f" "$f.bak-$(date +%Y%m%d%H%M%S)"
  sed -i '/^GAME_ADMIN_TOKEN=/d' "$f"
  echo "  .env: bỏ GAME_ADMIN_TOKEN (bản cũ lưu ở $f.bak-*)"
  if ! grep -q '^GAME_ADMIN_USER=.' "$f"; then
    local pw="$seed"
    # Gán riêng để set -e dừng script khi openssl lỗi, thay vì ghi mật khẩu rỗng.
    [ -n "$pw" ] || pw="$(openssl rand -hex 16)"
    sed -i '/^GAME_ADMIN_USER=/d;/^GAME_ADMIN_PASSWORD=/d' "$f"
    ensure_nl "$f"
    printf 'GAME_ADMIN_USER=admin\nGAME_ADMIN_PASSWORD=%s\n' "$pw" >>"$f"
    if [ -n "$seed" ]; then
      echo "  .env: thêm GAME_ADMIN_USER=admin, GAME_ADMIN_PASSWORD = GAME_ADMIN_SEED_PASSWORD"
    else
      echo "  .env: thêm GAME_ADMIN_USER=admin và GAME_ADMIN_PASSWORD ngẫu nhiên"
    fi
  fi
  chmod 600 "$f" "$f".bak-* 2>/dev/null || true
}

# .env tạo trước khi có trang giới thiệu (web/) chưa có WEB_IMAGE / WEB_PORT: thêm, image cùng user và tag với
# SERVER_IMAGE (ahlt-server → ahlt-web), cổng theo môi trường (khớp deploy/Caddyfile).
add_web() {
  local f="$1" port="$2" img
  ensure_nl "$f"
  if ! grep -q '^WEB_IMAGE=.' "$f"; then
    img="$(sed -n 's/^SERVER_IMAGE=//p' "$f" | tail -1)"
    case "$img" in
      *ahlt-server*)
        printf 'WEB_IMAGE=%s\n' "${img/ahlt-server/ahlt-web}" >>"$f"
        echo "  .env: thêm WEB_IMAGE=${img/ahlt-server/ahlt-web}"
        ;;
      *) echo "::warning::$f: không suy được WEB_IMAGE từ SERVER_IMAGE, tự thêm WEB_IMAGE" ;;
    esac
  fi
  if ! grep -q '^WEB_PORT=.' "$f"; then
    printf 'WEB_PORT=%s\n' "$port" >>"$f"
    echo "  .env: thêm WEB_PORT=$port"
  fi
}

# Khoá ký access token của trang quản trị (JWT): chưa có thì sinh 32 byte ngẫu nhiên ngay trên máy chủ (không rời máy,
# không in ra). Không có khoá server vẫn chạy với khoá ngẫu nhiên mỗi lần khởi động, nhưng giữ cố định thì deploy không
# làm access token đang dùng hết hạn sớm.
add_jwt_secret() {
  local f="$1"
  grep -q '^GAME_ADMIN_JWT_SECRET=.' "$f" && return 0
  sed -i '/^GAME_ADMIN_JWT_SECRET=/d' "$f"
  ensure_nl "$f"
  printf 'GAME_ADMIN_JWT_SECRET=%s\n' "$(od -An -tx1 -N32 /dev/urandom | tr -d ' \n')" >>"$f"
  chmod 600 "$f"
  echo "  .env: thêm GAME_ADMIN_JWT_SECRET ngẫu nhiên"
}

# Khoá ký phiên đăng nhập trên web (GAME_PUBLIC_SESSION_SECRET, game-server/docs/rules/public-api.md): như khoá JWT ở
# trên, chưa có thì sinh 32 byte ngẫu nhiên ngay trên máy chủ (không rời máy, không in ra). Giữ cố định thì deploy không
# đăng xuất người chơi; xoá dòng này khỏi .env rồi deploy là đổi khoá (mọi phiên web hết dùng).
add_session_secret() {
  local f="$1"
  grep -q '^GAME_PUBLIC_SESSION_SECRET=.' "$f" && return 0
  sed -i '/^GAME_PUBLIC_SESSION_SECRET=/d' "$f"
  ensure_nl "$f"
  printf 'GAME_PUBLIC_SESSION_SECRET=%s\n' "$(od -An -tx1 -N32 /dev/urandom | tr -d ' \n')" >>"$f"
  chmod 600 "$f"
  echo "  .env: thêm GAME_PUBLIC_SESSION_SECRET ngẫu nhiên"
}

# Khoá webhook ủng hộ (GAME_PUBLIC_DONATE_SECRET, game-server/docs/rules/donate.md#webhook): SieuThiCode gửi khoá này ở
# header `signature`. Lấy từ file donate-secret đi kèm (secret GAME_PUBLIC_DONATE_SECRET của CI); không có thì giữ giá trị
# đang có trong .env (không có: webhook tắt, trả 503). Không in giá trị.
donate=""
if [ -s "$src/donate-secret" ]; then
  donate="$(cat "$src/donate-secret")"
  # .env không đặt trong nháy: `$`, ` #`, nháy hay xuống dòng làm docker compose đọc sai khoá (webhook trả 401 mãi).
  if ! [[ $donate =~ ^[A-Za-z0-9._~+/=-]+$ ]]; then
    echo "::error::GAME_PUBLIC_DONATE_SECRET chỉ được có chữ, số và . _ ~ + / = - (giữ khoá đang có trong .env)"
    donate=""
  fi
fi
set_donate_secret() {
  local f="$1" cur
  [ -n "$donate" ] || return 0
  # So bằng sed để khoá không nằm trong argv (ps).
  cur="$(sed -n 's/^GAME_PUBLIC_DONATE_SECRET=//p' "$f" | tail -1)"
  [ "$cur" = "$donate" ] && return 0
  sed -i '/^GAME_PUBLIC_DONATE_SECRET=/d' "$f"
  ensure_nl "$f"
  printf 'GAME_PUBLIC_DONATE_SECRET=%s\n' "$donate" >>"$f"
  chmod 600 "$f"
  echo "  .env: đặt GAME_PUBLIC_DONATE_SECRET theo secret của CI"
}

# Cổng game mở ra ngoài cho bản Unity (NetConfig: game.anhhungloanthe.com:7777, game-dev.anhhungloanthe.com:17777):
# GAME_BIND_IP=0.0.0.0 và GAME_PORT theo môi trường, ghi đè giá trị cũ trong .env. Chưa có TLS: mật khẩu đi dạng chữ
# thường (docs/remake/client-server-plan.md, bước 7).
set_env() {
  local f="$1" key="$2" value="$3"
  if grep -q "^$key=$value\$" "$f"; then return 0; fi
  if grep -q "^$key=" "$f"; then
    sed -i "s|^$key=.*|$key=$value|" "$f"
  else
    ensure_nl "$f"
    printf '%s=%s\n' "$key" "$value" >>"$f"
  fi
  echo "  .env: $key=$value"
}

open_game_port() {
  set_env "$1" GAME_BIND_IP 0.0.0.0
  set_env "$1" GAME_PORT "$2"
}

# API công khai (đăng ký từ trang web, game-server/docs/rules/public-api.md): cổng theo môi trường, khớp deploy/Caddyfile
# (<tên miền>/api/*). Chỉ nghe 127.0.0.1 (Caddy cùng máy): server tin X-Forwarded-For của Caddy, mở ra ngoài thì ai cũng
# giả được IP. Không mở ở tường lửa.
set_public_port() {
  set_env "$1" GAME_PUBLIC_PORT "$2"
  set_env "$1" PUBLIC_BIND_IP 127.0.0.1
}

# Tường lửa của máy chủ (ufw hay firewalld, nếu đang bật): mở cổng game. Docker tự mở cổng đã publish qua iptables,
# đây chỉ cho chắc khi tường lửa chặn trước Docker. Tường lửa ở trang quản lý của nhà cung cấp VPS thì phải mở tay.
open_firewall() {
  local p
  if command -v ufw >/dev/null 2>&1 && ufw status 2>/dev/null | grep -q '^Status: active'; then
    for p in "$@"; do ufw allow "$p/tcp" >/dev/null && echo "  ufw: mở $p/tcp"; done
  elif command -v firewall-cmd >/dev/null 2>&1 && firewall-cmd --state >/dev/null 2>&1; then
    for p in "$@"; do firewall-cmd -q --permanent --add-port="$p/tcp"; done
    firewall-cmd -q --reload && echo "  firewalld: mở $*"
  else
    echo "  tường lửa: không thấy ufw/firewalld đang bật"
  fi
}

# Sau khi up xong (chạy trong thư mục môi trường): database đã có tài khoản quản trị thì server bỏ qua GAME_ADMIN_USER /
# GAME_ADMIN_PASSWORD, nên xoá cả hai khỏi .env (phải xoá cùng nhau: server từ chối khi chỉ đặt một biến) để mật khẩu
# tạm không nằm lại trên đĩa. Không đọc được database thì để nguyên.
drop_seed() {
  grep -q '^GAME_ADMIN_PASSWORD=.' .env || return 0
  local n
  # shellcheck disable=SC2016  # biến của container postgres, mở rộng bên trong container
  n="$(docker compose exec -T postgres sh -c \
    'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -tAc "SELECT count(*) FROM admin_accounts"' 2>/dev/null | tr -d '[:space:]')" || n=""
  case "$n" in
    '' | *[!0-9]* | 0) echo "  .env: giữ GAME_ADMIN_USER / GAME_ADMIN_PASSWORD (chưa thấy tài khoản quản trị trong database)" ;;
    *)
      sed -i '/^GAME_ADMIN_USER=/d;/^GAME_ADMIN_PASSWORD=/d' .env
      echo "  .env: database đã có $n tài khoản quản trị, bỏ GAME_ADMIN_USER / GAME_ADMIN_PASSWORD"
      ;;
  esac
}

# deploy <tên thư mục> <cổng web> <cổng game> <cổng API công khai> <file compose…> -- <cờ thêm cho up>
deploy() {
  local name="$1" dir="$root/$1" web_port="$2" game_port="$3" public_port="$4"
  shift 4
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
  add_web "$dir/.env" "$web_port"
  add_jwt_secret "$dir/.env"
  add_session_secret "$dir/.env"
  set_donate_secret "$dir/.env"
  open_game_port "$dir/.env" "$game_port"
  set_public_port "$dir/.env" "$public_port"
  # Nối bằng &&: bên trong "( … ) ||" bash bỏ qua set -e, viết từng dòng thì pull hay up lỗi vẫn chạy tiếp và báo xanh.
  (
    cd "$dir" &&
      docker compose pull --quiet &&
      docker compose up -d --remove-orphans --wait --wait-timeout 300 "${up[@]}" &&
      docker compose ps --format 'table {{.Name}}\t{{.Image}}\t{{.Status}}' &&
      drop_seed
  ) || { echo "::error::Deploy $name lỗi"; failed=1; }
}

# Tên các site (dòng mở khối ở cột đầu, tách theo dấu phẩy/khoảng trắng) và "(global)" cho khối { … } đầu file.
caddy_sites() {
  grep -E '^[^#[:space:]][^{]*\{|^\{' "$1" | sed -E 's/\{.*//; s/^$/(global)/' | tr -s ', ' '\n' | sed '/^$/d' | sort -u
}

# Caddy (/opt/ahlt/proxy: docker-compose.yml + Caddyfile gắn vào /etc/caddy/Caddyfile). Caddyfile mới khác bản đang
# chạy thì: caddy validate, ghi đè tại chỗ (giữ inode: gắn kiểu một file thì thay file mới container sẽ không thấy), caddy
# reload; reload lỗi thì trả bản cũ. Bản cũ lưu Caddyfile.bak-<giờ>. In diff (chỉ tên miền và cổng, không có bí mật).
# Bản trên máy chủ có site hay khối toàn cục ({ … } đầu file) mà deploy/Caddyfile không có (ai đó thêm tay) thì dừng,
# không ghi đè: thêm phần đó vào deploy/Caddyfile rồi push lại.
update_proxy() {
  local dir="$root/proxy" svc
  echo "== proxy ($dir)"
  if [ ! -f "$dir/Caddyfile" ] || [ ! -f "$dir/docker-compose.yml" ]; then
    echo "  chưa có $dir/Caddyfile hay docker-compose.yml: bỏ qua"
    return 0
  fi
  if cmp -s "$src/Caddyfile" "$dir/Caddyfile"; then
    echo "  Caddyfile không đổi"
    return 0
  fi
  cd "$dir" || return 1
  svc="$(docker compose ps --services --status running | head -1)"
  if [ -z "$svc" ]; then
    echo "::error::Caddy trong $dir không chạy"
    return 1
  fi
  if ! docker compose exec -T "$svc" cat /etc/caddy/Caddyfile | cmp -s - Caddyfile; then
    echo "::error::$dir/Caddyfile không phải file Caddy đang dùng (/etc/caddy/Caddyfile): không cập nhật"
    return 1
  fi
  local missing
  missing="$(comm -23 <(caddy_sites Caddyfile) <(caddy_sites "$src/Caddyfile"))"
  if [ -n "$missing" ]; then
    echo "::error::Caddyfile trên máy chủ có phần deploy/Caddyfile không có: $(echo "$missing" | tr '\n' ' ')— không ghi đè"
    diff -u Caddyfile "$src/Caddyfile" | sed 's/^/  /' || true
    return 1
  fi
  if ! docker compose exec -T "$svc" caddy validate --adapter caddyfile --config /dev/stdin <"$src/Caddyfile"; then
    echo "::error::Caddyfile mới không hợp lệ: giữ bản cũ"
    return 1
  fi
  local bak
  bak="Caddyfile.bak-$(date +%Y%m%d%H%M%S)"
  cp -p Caddyfile "$bak"
  diff -u "$bak" "$src/Caddyfile" | sed 's/^/  /' || true
  cat "$src/Caddyfile" >Caddyfile
  if docker compose exec -T "$svc" caddy reload --adapter caddyfile --config /etc/caddy/Caddyfile; then
    echo "  Caddy đã nạp Caddyfile mới (bản cũ: $dir/$bak)"
  else
    echo "::error::caddy reload lỗi: trả Caddyfile cũ"
    cat "$bak" >Caddyfile
    docker compose exec -T "$svc" caddy reload --adapter caddyfile --config /etc/caddy/Caddyfile || true
    return 1
  fi
}

if [ "$target" = production ]; then
  open_firewall 7777
  deploy production 3000 7777 7781 docker-compose.yml docker-compose.production.yml --
  ( update_proxy ) || failed=1
else
  open_firewall 17777
  deploy development 13000 17777 17781 docker-compose.yml -- --no-build
fi

# Image cũ (bản trước của ahlt-*, postgres cũ…) chiếm đĩa: xoá mọi image không container nào dùng. Không đụng volume
# (dữ liệu Postgres) hay container đang chạy.
docker image prune -af | tail -1

exit "$failed"
