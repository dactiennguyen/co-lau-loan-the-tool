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
GAME_ADMIN_ADDR=127.0.0.1:7780 GAME_ADMIN_TOKEN="<ít nhất 32 ký tự>" cargo run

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
GAME_ADMIN_ADDR=127.0.0.1:7780 GAME_ADMIN_TOKEN="<token>" GAME_ADMIN_UI=../admin/dist cargo run
# mở http://127.0.0.1:7780, dán token
```

Từ máy khác: `ssh -L 7780:127.0.0.1:7780 <máy chủ>`, rồi mở `http://127.0.0.1:7780` trên máy mình. Không commit `node_modules/`, `dist/` hay token (kể cả trong `sample.ts`, README, ảnh chụp).

## Cấu trúc

```
src/
  main.tsx               QueryClientProvider, ConfigProvider (theme, locale vi_VN), antd App, RouterProvider
  theme.ts               BRAND (vàng đồng, nền giấy, thanh bên nâu mực) và token antd cho từng component
  routes/                createBrowserRouter; RequireAuth / RedirectIfAuthed theo authStore
  layout/AdminLayout.tsx Sider + Menu tối theo nhóm, Header (tên trang, số online, dropdown Đăng xuất)
  api/http.ts            axios: baseURL /api/v1/admin, withCredentials (cookie phiên), X-Admin: 1 cho request ghi, bóc `data` khỏi envelope, lỗi (`error`) → ApiError, 401 → về /login
  api/sample.ts          dữ liệu giả cho npm run sample (adapter axios, chỉ nạp ở mode sample)
  services/              mỗi nhóm API một object (AdminPlayerService, AdminMailService…)
  hooks/                 hook React Query (usePlayers, usePlayerDetail, useKickPlayer…), useDebounce
  store/authStore.ts     zustand persist: chỉ nhớ "đã đăng nhập" (actor, hạn); quyền thật là cookie HttpOnly
  lib/                   apiError, format (dayjs giờ Việt Nam, số vi-VN), constants (giới hạn API, ô trang bị, hệ)
  components/            ô dùng chung: tên món, dòng chỉ số, trạng thái online, chọn người chơi
  pages/<màn>/           mỗi màn một thư mục; modal của màn nằm cạnh (LockAccountModal, EditPlayerModal)
  types/index.ts         kiểu TS khớp JSON của API (camelCase, cùng tên với schema trong admin-openapi.json)
```

Khác ola: đăng nhập bằng một token quản trị (server chưa có tài khoản admin), phiên là cookie HttpOnly do server đặt nên không có access/refresh token trong localStorage; font tự host vì CSP của cổng admin chỉ cho `'self'`.

Màn cấu hình (Đồ rơi, Cửa hàng) sửa một **bản nháp** trong trình duyệt (`hooks/useConfigDraft.ts`); thanh `components/config/ConfigBar.tsx` có Kiểm tra (gửi `dryRun=true`, xem khác biệt từng ô, lỗi, cảnh báo), Áp dụng (có ghi chú, gửi `version` để server báo 409 khi có người vừa sửa), Bỏ nháp, Về mặc định, Lịch sử (quay lại bản cũ). Còn nháp mà rời trang thì hỏi lại. Màn Sự kiện sửa mức gốc (Xu khóa, EXP, tỉ lệ rơi) và lịch; ô "Đang áp dụng" là số lớn nhất của mức gốc và các sự kiện trong giờ.

Lệnh nguy hiểm dùng `modal.confirm` hay Modal riêng ghi rõ làm gì với ai; gửi thư cho tất cả phải gõ lại số người nhận. Kết quả và lỗi hiện bằng `message` (câu `error` từ server). Tổng quan, Boss và đầu trang tự làm mới mỗi 5 giây.

## Màn và endpoint

| Màn | Đường dẫn | Endpoint |
|---|---|---|
| Đăng nhập | `/login` | `POST /auth/login`, `GET /auth/me` |
| Tổng quan | `/` | `GET /dashboard/overview`, `GET /maps` |
| Người chơi | `/players` | `GET /players?q=&limit=&offset=` |
| Một người chơi | `/players/{id}` | `GET /players/{id}`, `POST /players/{id}/kick`, `PATCH /players/{id}`, `POST /accounts/{u}/lock`, `POST /accounts/{u}/unlock`, `GET /maps` |
| Nhiệm vụ kẹt | `/quests/stuck` | `GET /quests/stuck` |
| Gửi thư | `/mail` | `POST /mails`, `GET /players`, `GET /items?q=` |
| Thông báo | `/announce` | `POST /announcements` |
| Chợ trời | `/market` | `GET /market/listings?limit=&offset=`, `POST /market/listings/{id}/remove` |
| Boss | `/bosses` | `GET /bosses`, `POST /bosses/{spawn}/start` |
| Sự kiện và dữ liệu | `/events` | `GET /events`, `PUT /events`, `POST /events/schedule`, `PUT`, `DELETE /events/schedule/{id}`, `POST /world/validate` |
| Đồ rơi | `/drops` | `GET`, `PUT`, `DELETE /config/{drop_bands, mob_drops, drop_quality}`, `GET /config/{key}/history`, `POST /config/{key}/restore/{id}`, `GET /config/drops/mobs`, `GET`, `POST /config/drops/preview`, `GET /items?ids=`, `GET /items?q=` |
| Cửa hàng | `/shops` | như Đồ rơi với `shops`, `luong_exchange`; `GET /config/shops/npcs` |
| Mô phỏng trận | `/sim` | `GET /mobs`, `POST /sim/battle` |
| Lịch sử thao tác | `/audit-logs` | `GET /logs?limit=&offset=` |
| (đầu trang) | | `GET /dashboard/overview` mỗi 5 giây, `POST /auth/logout` |

Thêm một endpoint: handler có `#[utoipa::path]` và struct `ToSchema` camelCase bên Rust (`game-server/crates/admin/src/`), một dòng `routes!` trong `crates/admin/src/lib.rs`, chạy `UPDATE_OPENAPI=1 cargo test -p game-admin openapi`; kiểu cùng tên trường ở `types/index.ts`, hàm trong `services/`, hook trong `hooks/` (hay cạnh màn), dữ liệu mẫu ở `api/sample.ts`, rồi màn ở `pages/` và một dòng trong `routes/router.tsx` và `layout/AdminLayout.tsx`.
