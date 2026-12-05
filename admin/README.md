# admin

Trang quản trị **Anh Hùng Loạn Thế** của game-server (bản Unity làm lại). Cùng bộ thư viện và cách chia thư mục với trang admin của ola (`/Volumes/D/ola/admin`): React 19, TypeScript 6, Vite 8, **antd 6** (+ `@ant-design/icons`), **@tanstack/react-query**, **axios**, **react-router-dom 7**, **zustand**, **dayjs**, **recharts**. Bản build (`dist/`) do chính game-server phát ở cổng quản trị, nên khi chạy thật chỉ có một tiến trình và một địa chỉ. API theo cùng quy ước với ola (tiền tố `/api/v1/admin`, envelope `{success, status, traceId, timestamp, path, data}`, camelCase, `limit`/`offset`); bảo mật và từng endpoint: [game-server/docs/rules/admin.md](../game-server/docs/rules/admin.md). Swagger UI: `http://127.0.0.1:7780/swagger/` (tài liệu OpenAPI: [game-server/docs/admin-openapi.json](../game-server/docs/admin-openapi.json)).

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
  routes/                createBrowserRouter; RequireAuth / RedirectIfAuthed theo authStore; route các màn cấu hình dựng từ config/pages.ts
  config/pages.ts        danh sách màn cấu hình game: đường dẫn, tên, biểu tượng, nhóm, trang, các khoá `tuning` nó sửa (menu, router, Tổng quan cấu hình cùng đọc)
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

Menu: Theo dõi, Lệnh, **Cấu hình game** (Tổng quan cấu hình, Mô phỏng trận), rồi các màn cấu hình theo phần của game: **Thế giới** (Bản đồ gồm NPC, cổng, chỗ quái; Quái; Nhiệm vụ), **Kinh tế** (Cửa hàng & Đổi Lượng, Pháp sư, Chế tạo, Mở hộp, Trang bị, Luật Chợ trời), **Phần thưởng** (Đồ rơi, Phúc lợi, Nhiệm vụ hằng ngày, Lật hình may mắn, Mã quà tặng, Quà lên cấp, Bảng EXP lên cấp), **Sự kiện & Boss** (Sự kiện, Boss thế giới, Boss bản đồ), rồi Nhật ký, Hệ thống. Các nhóm cấu hình đọc từ `config/pages.ts`: thêm màn cấu hình mới là thêm **một dòng** ở đó (đường dẫn, tên, biểu tượng, nhóm, trang, khoá); menu, route, tiêu đề đầu trang và Tổng quan cấu hình tự có. Đường dẫn các màn giữ như trước.

Màn **Tổng quan cấu hình** (`/config`): mọi khoá `GET /config` trả (khoá mới của server tự hiện, chưa có màn thì ghi "Khác"), theo nhóm như menu, trạng thái (Mặc định world.toml, Đang sửa, world.toml đã đổi, Không rõ gốc, Bản sửa lỗi), ai sửa lần cuối, lúc nào, ghi chú, tên mục dẫn tới màn sửa; lọc theo trạng thái; Xuất TOML cho mọi mục; Kiểm world.toml (trước đây ở màn Sự kiện).

Màn cấu hình sửa một **bản nháp** trong trình duyệt (`hooks/useConfigDraft.ts`); thanh `components/config/ConfigBar.tsx` có Kiểm tra (gửi `dryRun=true`, xem khác biệt từng ô, lỗi, cảnh báo), Áp dụng (có ghi chú, gửi `version` để server báo 409 khi có người vừa sửa), Bỏ nháp, So với mặc định (bản đang chạy so với world.toml, dry run của Về mặc định), Về mặc định, Lịch sử (quay lại bản cũ), Xuất TOML (các mục đang khác world.toml, chép hay tải file). Bản sửa làm trên world.toml cũ hơn thì có thẻ đỏ "world.toml đã đổi sau bản sửa này" và khung nhắc với So với mặc định, Chép mặc định vào nháp (nạp world.toml mới vào nháp, chưa lưu) và Giữ bản sửa (`POST /config/{key}/keep`, ghi chú bắt buộc); bản lưu trước khi có dấu thì thẻ "không rõ gốc" ([admin.md](../game-server/docs/rules/admin.md#báo-lệch-worldtoml)). Mọi màn cấu hình đặt đoạn giải thích trước, rồi thanh cấu hình, rồi nội dung. Còn nháp mà rời trang thì hỏi lại. Màn Đồ rơi có biểu đồ kỳ vọng mỗi trận theo cấp quái (đang chạy và bản nháp); Cửa hàng kéo dòng (hay phím mũi tên ở tay nắm) để đổi thứ tự, ô giữ nguyên. Màn Sự kiện sửa mức gốc (Xu khóa, EXP, tỉ lệ rơi) và lịch; ô "Đang áp dụng" là số lớn nhất của mức gốc và các sự kiện trong giờ.

Màn danh sách (Người chơi, Chợ trời, Lịch sử thao tác) lọc ở server bằng thanh `components/FilterBar.tsx` (component của antd: ô chữ chờ ngừng gõ 400 ms, khoảng số, Tất cả/Có/Không, chọn bản đồ, món, lệnh, khoảng ngày theo giờ Việt Nam) và sắp xếp bằng tiêu đề cột (`sorter` gửi `sort` lên server). Bộ lọc và trang nằm trên URL (`hooks/useUrlFilters.ts`), tải lại hay gửi link vẫn giữ. Không dùng @ant-design/pro-components: bản chạy với antd 6 mới là beta.

Lệnh nguy hiểm dùng `modal.confirm` hay Modal riêng ghi rõ làm gì với ai; gửi thư cho tất cả phải gõ lại số người nhận. Kết quả và lỗi hiện bằng `message` (câu `error` từ server). Tổng quan, Boss và đầu trang tự làm mới mỗi 5 giây.

## Màn và endpoint

| Màn | Đường dẫn | Endpoint |
|---|---|---|
| Đăng nhập | `/login` | `POST /auth/login`, `GET /auth/me` |
| Tổng quan | `/` | `GET /dashboard/overview`, `GET /maps` |
| Người chơi | `/players` | `GET /players?q=&minLevel=&maxLevel=&map=&online=&sort=&limit=&offset=`, `GET /maps` |
| Một người chơi | `/players/{id}` | `GET /players/{id}`, `POST /players/{id}/kick`, `PATCH /players/{id}`, `POST /accounts/{u}/lock`, `POST /accounts/{u}/unlock`, `GET /maps`; tab Lịch sử: `GET /players/{id}/battles`, `GET /players/{id}/items?source=&item=`, nút Hoàn (`pages/players/RestoreModal.tsx`): `POST /players/{id}/restore` (thử trước rồi gửi), `GET /history/sources`; tab Bạn bè: `GET /players/{id}/friends`; tab Thư: `GET /players/{id}/mails` |
| Cảnh báo bất thường | `/alerts` | `GET /alerts?status=&rule=&severity=&characterId=`, `PATCH /alerts/{id}`, `POST /alerts/scan`; số mới trên menu và Tổng quan (`hooks/useAlertCounts.ts`, mỗi phút) |
| Nhiệm vụ kẹt | `/quests/stuck` | `GET /quests/stuck` |
| Bảng xếp hạng | `/ranking` | `GET /ranking?tab=` |
| Gửi thư | `/mail` | `POST /mails`, `GET /players`, `GET /items?q=` |
| Thông báo | `/announce` | `POST /announcements` |
| Chợ trời | `/market` | `GET /market/listings?item=&seller=&minPrice=&maxPrice=&expired=&sort=&limit=&offset=`, `POST /market/listings/{id}/remove`, `GET /items?q=` |
| Boss thế giới | `/bosses` | `GET /bosses`, `POST /bosses/{spawn}/start` |
| Boss bản đồ | `/map-bosses` | `GET /map-bosses`, `POST /map-bosses/{spawn}/respawn`; bảng sửa như Cửa hàng với `map_bosses` (`PATCH /map-bosses/{spawn}` cho script) |
| Tổng quan cấu hình | `/config` | `GET /config`, `GET /config/export`, `POST /world/validate` |
| Sự kiện | `/events` | `GET /events`, `PUT /events`, `POST /events/schedule`, `PUT`, `DELETE /events/schedule/{id}` |
| Đồ rơi | `/drops` | `GET`, `PUT`, `DELETE /config/{drop_bands, mob_drops, drop_quality}`, `GET /config/{key}/history`, `POST /config/{key}/restore/{id}`, `POST /config/{key}/keep`, `GET /config/drops/mobs`, `GET`, `POST /config/drops/preview`, `POST /config/drops/curve`, `GET /config/export`, `GET /items?ids=`, `GET /items?q=` |
| Cửa hàng | `/shops` | như Đồ rơi với `shops`, `luong_exchange`; `GET /config/shops/npcs` |
| Quái | `/mobs` | như Đồ rơi với `mobs` (chỉ số); `GET /skills`, đọc `spawns` để hiện chỗ đứng |
| Nhiệm vụ | `/quests` | như Đồ rơi với `quests`; đọc `npcs`, `mobs`, `maps` cho ô chọn |
| Bản đồ | `/maps` | như Đồ rơi với `maps` (tên), `spawns`, `npcs`, `portals`; mỗi tab một thanh cấu hình |
| Mã quà tặng | `/gift-codes` | như Đồ rơi với `gift_codes`; `GET /gift-codes/usage`, `GET /gift-codes/{code}/players` |
| Mở hộp | `/open` | như Đồ rơi với `open`; đọc `luong_exchange`, `shops` để tính kỳ vọng mỗi lần mở (`pages/open/openMath.ts`, cùng cách tính với `open::expected_value` của server) |
| Trang bị | `/gear` | như Đồ rơi với `gear` (`[gear]` trừ phẩm chất đồ rơi); áp dụng xong server gửi lại CharacterInfo, túi, đồ đang mặc cho người online |
| Quà lên cấp | `/level-mail` | như Đồ rơi với `level_mail` |
| Bảng EXP lên cấp | `/level-exp` | như Đồ rơi với `level_exp` (EXP cần mỗi cấp, số dòng là cấp tối đa); áp dụng xong server gửi lại CharacterInfo cho người online |
| Luật Chợ trời | `/market-rules` | như Đồ rơi với `market` (`[market]`); áp dụng xong server gửi lại MarketInfo cho người online. Khác `/market` (tin đang bán, gỡ tin) |
| Ngưỡng cảnh báo | `/alert-rules` | như Đồ rơi với `alerts` (`[alerts]`) |
| Mô phỏng trận | `/sim` | `GET /mobs`, `POST /sim/battle` |
| Thống kê rơi | `/stats/drops` | `GET /stats/drops?days=&mobs=`, `GET /config/drops/mobs` |
| Lịch sử thao tác | `/audit-logs` | `GET /logs?action=&actor=&target=&ok=&from=&to=&limit=&offset=` |
| Tài khoản quản trị | `/admin-accounts` | `GET`, `POST /admin-accounts`, `PATCH /admin-accounts/{id}`, `POST /admin-accounts/{id}/password`; menu góc trên: `POST /auth/password` (đổi mật khẩu của mình) |
| (đầu trang) | | `GET /dashboard/overview` mỗi 5 giây, `POST /auth/logout` |

Thêm một endpoint: handler có `#[utoipa::path]` và struct `ToSchema` camelCase bên Rust (`game-server/crates/admin/src/`), một dòng `routes!` trong `crates/admin/src/lib.rs`, chạy `UPDATE_OPENAPI=1 cargo test -p game-admin openapi`; kiểu cùng tên trường ở `types/index.ts`, hàm trong `services/`, hook trong `hooks/` (hay cạnh màn), dữ liệu mẫu ở `api/sample.ts`, rồi màn ở `pages/` và một dòng trong `routes/router.tsx` và `layout/AdminLayout.tsx` (màn cấu hình game: một dòng trong `config/pages.ts` thay cho hai dòng đó).
