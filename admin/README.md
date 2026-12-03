# admin

Trang quản trị của game-server (bản Unity làm lại). Cùng bộ thư viện và cách chia thư mục với trang admin của ola (`/Volumes/D/ola/admin`): React 19, TypeScript 6, Vite 8, **antd 6** (+ `@ant-design/icons`), **@tanstack/react-query**, **axios**, **react-router-dom 7**, **zustand**, **dayjs**, **recharts**. Bản build (`dist/`) do chính game-server phát ở cổng quản trị, nên khi chạy thật chỉ có một tiến trình và một địa chỉ. API theo cùng quy ước với ola (tiền tố `/api/v1/admin`, envelope `{success, status, traceId, timestamp, path, data}`, camelCase, `limit`/`offset`); bảo mật và từng endpoint: [game-server/docs/rules/admin.md](../game-server/docs/rules/admin.md). Swagger UI: `http://127.0.0.1:7780/swagger/` (tài liệu OpenAPI: [game-server/docs/admin-openapi.json](../game-server/docs/admin-openapi.json)).

## Cài

```sh
cd admin
npm install
```

## Phát triển

Chạy game-server có cổng quản trị (terminal 1), rồi Vite (terminal 2). Vite chuyển `/api/v1/admin` và `/swagger` sang `127.0.0.1:7780`.

```sh
cd game-server
GAME_ADMIN_ADDR=127.0.0.1:7780 GAME_ADMIN_USER=quantri GAME_ADMIN_PASSWORD='<ít nhất 12 ký tự>' cargo run

cd admin
npm run dev            # http://localhost:5180 (Vite chuyển /api/v1/admin, /swagger sang game-server)
```

## Xem mẫu (không cần server)

```sh
npm run sample         # mode "sample": src/api/sample.ts trả dữ liệu giả cho mọi endpoint
```

Vào thẳng bảng điều khiển (không cần đăng nhập). Dữ liệu mẫu chỉ có tên giả; bản build thật chỉ nạp nó ở mode sample.

## Build và chạy thật

```sh
npm run build          # tsc -b && vite build → dist/
cd ../game-server
GAME_ADMIN_ADDR=127.0.0.1:7780 GAME_ADMIN_UI=../admin/dist cargo run
# mở http://127.0.0.1:7780, đăng nhập (lần đầu cần GAME_ADMIN_USER / GAME_ADMIN_PASSWORD như trên)
```

Từ máy khác: `ssh -L 7780:127.0.0.1:7780 <máy chủ>`, rồi mở `http://127.0.0.1:7780` trên máy mình. Không commit `node_modules/`, `dist/` hay mật khẩu quản trị thật (kể cả trong `sample.ts`, README, ảnh chụp).

## Cấu trúc

```
src/
  main.tsx               QueryClientProvider, ConfigProvider (theme, locale vi_VN), antd App, RouterProvider
  theme.ts               kiểu Data-Dense Dashboard nền tối: BRAND (slate, xanh lá cho hành động chính), CHART (màu dữ liệu), chartProps (recharts), token antd (darkAlgorithm) cho từng component
  routes/                createBrowserRouter; RequireAuth / RedirectIfAuthed theo authStore
  layout/AdminLayout.tsx Sider + Menu tối theo nhóm, Header (tên trang, số online, dropdown Đăng xuất)
  api/http.ts            axios: baseURL /api/v1/admin, access token (JWT 15 phút) trong bộ nhớ gắn `Authorization: Bearer`, tự gọi /auth/refresh (cookie HttpOnly) khi chưa có token, sắp hết hạn hay gặp 401 rồi gửi lại, bóc `data` khỏi envelope, lỗi (`error`) → ApiError, refresh hỏng → về /login
  api/sample.ts          dữ liệu giả cho npm run sample (adapter axios, chỉ nạp ở mode sample)
  services/              mỗi nhóm API một object (AdminPlayerService, AdminMailService…)
  hooks/                 hook React Query (usePlayers, usePlayerDetail, useKickPlayer…), useDebounce
  store/authStore.ts     zustand persist: chỉ nhớ "đã đăng nhập" (tên); quyền thật là access token trong bộ nhớ và refresh token trong cookie HttpOnly
  lib/                   apiError, format (dayjs giờ Việt Nam, số vi-VN), constants (giới hạn API, ô trang bị, hệ)
  components/            ô dùng chung: tên món, dòng chỉ số, trạng thái online, chọn người chơi; FilterBar (thanh lọc màn danh sách)
  pages/<màn>/           mỗi màn một thư mục; modal của màn nằm cạnh (LockAccountModal, EditPlayerModal)
  types/index.ts         kiểu TS khớp JSON của API (camelCase, cùng tên với schema trong admin-openapi.json)
```

Khác ola: đăng nhập bằng tài khoản quản trị của game-server (tên + mật khẩu, không chia vai trò), access token (JWT) chỉ nằm trong bộ nhớ của tab, refresh token là cookie HttpOnly do server đặt (xoay vòng mỗi lần làm mới), không có token nào trong localStorage; font tự host (`@fontsource/fira-sans`, `@fontsource/fira-code`, đóng gói vào bản build) vì CSP của cổng admin chỉ cho `'self'`.

Giao diện: kiểu "Data-Dense Dashboard" nền tối chọn bằng skill ui-ux-pro-max (bảng màu slate `#0F172A`/`#1B2336`, xanh lá `#22C55E` cho hành động chính và trạng thái tốt, chữ Fira Sans, số và mã Fira Code qua lớp `.num`). Mọi màu lấy từ `theme.ts` (`BRAND`, `CHART`), không viết mã màu trong component; chữ trên nền xanh lá là `BRAND.onPrimary` (chữ trắng không đủ tương phản). Bảng dày (ô 8×12 px), thẻ chỉ số `.kpi` trong `index.css`, viền mảnh thay bóng đổ, tôn trọng `prefers-reduced-motion`.

Màn cấu hình (Đồ rơi, Cửa hàng, Quái, Nhiệm vụ, Bản đồ, Mã quà tặng, Boss bản đồ) sửa một **bản nháp** trong trình duyệt (`hooks/useConfigDraft.ts`); thanh `components/config/ConfigBar.tsx` có Kiểm tra (gửi `dryRun=true`, xem khác biệt từng ô, lỗi, cảnh báo), Áp dụng (có ghi chú, gửi `version` để server báo 409 khi có người vừa sửa), Bỏ nháp, Về mặc định, Lịch sử (quay lại bản cũ), Xuất TOML (các mục đang khác world.toml, chép hay tải file). Còn nháp mà rời trang thì hỏi lại. Màn Đồ rơi có biểu đồ kỳ vọng mỗi trận theo cấp quái (đang chạy và bản nháp); Cửa hàng kéo dòng (hay phím mũi tên ở tay nắm) để đổi thứ tự, ô giữ nguyên. Màn Sự kiện sửa mức gốc (Xu khóa, EXP, tỉ lệ rơi) và lịch; ô "Đang áp dụng" là số lớn nhất của mức gốc và các sự kiện trong giờ.

Màn danh sách (Người chơi, Chợ trời, Lịch sử thao tác) lọc ở server bằng thanh `components/FilterBar.tsx` (component của antd: ô chữ chờ ngừng gõ 400 ms, khoảng số, Tất cả/Có/Không, chọn bản đồ, món, lệnh, khoảng ngày theo giờ Việt Nam) và sắp xếp bằng tiêu đề cột (`sorter` gửi `sort` lên server). Bộ lọc và trang nằm trên URL (`hooks/useUrlFilters.ts`), tải lại hay gửi link vẫn giữ. Không dùng @ant-design/pro-components: bản chạy với antd 6 mới là beta.

Lệnh nguy hiểm dùng `modal.confirm` hay Modal riêng ghi rõ làm gì với ai; gửi thư cho tất cả phải gõ lại số người nhận. Kết quả và lỗi hiện bằng `message` (câu `error` từ server). Tổng quan, Boss và đầu trang tự làm mới mỗi 5 giây.

## Màn và endpoint

| Màn | Đường dẫn | Endpoint |
|---|---|---|
| Đăng nhập | `/login` | `POST /auth/login`, `GET /auth/me` |
| Tổng quan | `/` | `GET /dashboard/overview`, `GET /maps` |
| Người chơi | `/players` | `GET /players?q=&minLevel=&maxLevel=&map=&online=&sort=&limit=&offset=`, `GET /maps` |
| Một người chơi | `/players/{id}` | `GET /players/{id}`, `POST /players/{id}/kick`, `PATCH /players/{id}`, `POST /accounts/{u}/lock`, `POST /accounts/{u}/unlock`, `GET /maps`; tab Lịch sử: `GET /players/{id}/battles`, `GET /players/{id}/items?source=&item=`, `GET /history/sources`; tab Bạn bè: `GET /players/{id}/friends`; tab Thư: `GET /players/{id}/mails` |
| Nhiệm vụ kẹt | `/quests/stuck` | `GET /quests/stuck` |
| Bảng xếp hạng | `/ranking` | `GET /ranking?tab=` |
| Gửi thư | `/mail` | `POST /mails`, `GET /players`, `GET /items?q=` |
| Thông báo | `/announce` | `POST /announcements` |
| Chợ trời | `/market` | `GET /market/listings?item=&seller=&minPrice=&maxPrice=&expired=&sort=&limit=&offset=`, `POST /market/listings/{id}/remove`, `GET /items?q=` |
| Boss thế giới | `/bosses` | `GET /bosses`, `POST /bosses/{spawn}/start` |
| Boss bản đồ | `/map-bosses` | `GET /map-bosses`, `POST /map-bosses/{spawn}/respawn`; bảng sửa như Cửa hàng với `map_bosses` (`PATCH /map-bosses/{spawn}` cho script) |
| Sự kiện và dữ liệu | `/events` | `GET /events`, `PUT /events`, `POST /events/schedule`, `PUT`, `DELETE /events/schedule/{id}`, `POST /world/validate` |
| Đồ rơi | `/drops` | `GET`, `PUT`, `DELETE /config/{drop_bands, mob_drops, drop_quality}`, `GET /config/{key}/history`, `POST /config/{key}/restore/{id}`, `GET /config/drops/mobs`, `GET`, `POST /config/drops/preview`, `POST /config/drops/curve`, `GET /config/export`, `GET /items?ids=`, `GET /items?q=` |
| Cửa hàng | `/shops` | như Đồ rơi với `shops`, `luong_exchange`; `GET /config/shops/npcs` |
| Quái | `/mobs` | như Đồ rơi với `mobs` (chỉ số); `GET /skills`, đọc `spawns` để hiện chỗ đứng |
| Nhiệm vụ | `/quests` | như Đồ rơi với `quests`; đọc `npcs`, `mobs`, `maps` cho ô chọn |
| Bản đồ | `/maps` | như Đồ rơi với `maps` (tên), `spawns`, `npcs`, `portals`; mỗi tab một thanh cấu hình |
| Mã quà tặng | `/gift-codes` | như Đồ rơi với `gift_codes`; `GET /gift-codes/usage`, `GET /gift-codes/{code}/players` |
| Mô phỏng trận | `/sim` | `GET /mobs`, `POST /sim/battle` |
| Thống kê rơi | `/stats/drops` | `GET /stats/drops?days=&mobs=`, `GET /config/drops/mobs` |
| Lịch sử thao tác | `/audit-logs` | `GET /logs?action=&actor=&target=&ok=&from=&to=&limit=&offset=` |
| Tài khoản quản trị | `/admin-accounts` | `GET`, `POST /admin-accounts`, `PATCH /admin-accounts/{id}`, `POST /admin-accounts/{id}/password`; menu góc trên: `POST /auth/password` (đổi mật khẩu của mình) |
| (đầu trang) | | `GET /dashboard/overview` mỗi 5 giây, `POST /auth/logout` |

Thêm một endpoint: handler có `#[utoipa::path]` và struct `ToSchema` camelCase bên Rust (`game-server/crates/admin/src/`), một dòng `routes!` trong `crates/admin/src/lib.rs`, chạy `UPDATE_OPENAPI=1 cargo test -p game-admin openapi`; kiểu cùng tên trường ở `types/index.ts`, hàm trong `services/`, hook trong `hooks/` (hay cạnh màn), dữ liệu mẫu ở `api/sample.ts`, rồi màn ở `pages/` và một dòng trong `routes/router.tsx` và `layout/AdminLayout.tsx`.
