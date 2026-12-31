# admin

Trang quản trị **Thập Nhị Sứ Quân** của game-server (bản Unity làm lại). Cùng bộ thư viện và cách chia thư mục với trang admin của ola (`/Volumes/D/ola/admin`): React 19, TypeScript 6, Vite 8, **antd 6** (+ `@ant-design/icons`), **@tanstack/react-query**, **axios**, **react-router-dom 7**, **zustand**, **dayjs**, **recharts**. Bản build (`dist/`) do chính game-server phát ở cổng quản trị, nên khi chạy thật chỉ có một tiến trình và một địa chỉ. API theo cùng quy ước với ola (tiền tố `/api/v1/admin`, envelope `{success, status, traceId, timestamp, path, data}`, camelCase, `limit`/`offset`); bảo mật và từng endpoint: [game-server/docs/rules/admin.md](../game-server/docs/rules/admin.md). Swagger UI: `http://127.0.0.1:7780/swagger/` (tài liệu OpenAPI: [game-server/docs/admin-openapi.json](../game-server/docs/admin-openapi.json)).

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

Ô **Xem như** trên đầu trang (chỉ có ở chế độ mẫu, `components/SampleRoleSelect.tsx`) đổi vai trò của tài khoản mẫu (Chủ, Vận hành, Cân bằng game, Chỉ xem; lưu ở localStorage `cllt.admin.sampleRole`): `/auth/me` mẫu trả quyền của vai trò đó, và `api/sampleAccess.ts` từ chối 403 `forbidden` như server (bảng đường dẫn → quyền chép theo server) để chụp menu, nút khoá và trang "Không có quyền".

## Test

```sh
npm test               # node --test src/lib/*.test.ts (Node ≥ 22.18 tự bỏ kiểu TypeScript; không cần cài thêm gì)
npm run lint           # ESLint (eslint.config.js): luật JS/TS khuyên dùng + rules-of-hooks, exhaustive-deps; cảnh báo cũng là lỗi
```

CI (job Admin của `.github/workflows/game-server.yml`) chạy lint, test rồi build.

Test các hàm thuần trong `src/lib/` (chia lại % của bảng chọn theo trọng số, tìm không dấu, dạng đồ rơi riêng `{drops, none}` và tiền không có % không khóa, bảng quyền `lib/perms.ts`: vai trò, Sửa kéo theo Xem, khoá cấu hình → nhóm, thư có quà cần Tặng đồ/tiền). File `*.test.ts` không vào bản build (`tsconfig.app.json` loại ra).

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
  routes/                createBrowserRouter; RequireAuth / RedirectIfAuthed theo authStore, RequirePerm theo quyền xem; mọi route (kể cả tab, đường dẫn cũ chuyển sang tab) dựng từ config/pages.ts
  config/pages.ts        menu: nhóm, màn, tab (đường dẫn, tên, biểu tượng, trang, các khoá `tuning` mỗi màn hay tab sửa); menu, router, tiêu đề đầu trang, Tổng quan cấu hình cùng đọc. Mỗi trang là `lazyPage(() => import(…), 'TênTrang')` (React.lazy): tải chunk riêng khi mở lần đầu, chờ thì `components/PageFallback.tsx` (Suspense ở AdminLayout, TabbedLayout, trang đăng nhập). Thư viện nạp lúc mở trang tách ra chunk `react`, `antd`, `vendor` (`build.rolldownOptions` trong `vite.config.ts`, chỉ module `$initial`): deploy mà thư viện không đổi thì trình duyệt giữ bản cũ, chỉ tải lại `index-*.js` của trang
  layout/AdminLayout.tsx Sider + Menu tối, nhóm gập được, Header (tên trang, số online, dropdown Đăng xuất)
  components/PageTabs.tsx thanh tab của màn gộp (mỗi tab một đường dẫn con)
  api/http.ts            axios: baseURL /api/v1/admin, access token (JWT 15 phút) trong bộ nhớ gắn `Authorization: Bearer`, tự gọi /auth/refresh (cookie HttpOnly) khi chưa có token, sắp hết hạn hay gặp 401 rồi gửi lại, bóc `data` khỏi envelope, lỗi (`error`) → ApiError, refresh hỏng → về /login
  api/sample.ts          dữ liệu giả cho npm run sample (adapter axios, chỉ nạp ở mode sample)
  services/              mỗi nhóm API một object (AdminPlayerService, AdminMailService…)
  hooks/                 hook React Query (usePlayers, usePlayerDetail, useKickPlayer…), useDebounce
  store/authStore.ts     zustand persist: chỉ nhớ "đã đăng nhập" (tên); quyền thật là access token trong bộ nhớ và refresh token trong cookie HttpOnly
  lib/                   apiError, format (dayjs giờ Việt Nam, số vi-VN), constants (giới hạn API, ô trang bị, hệ), rebalance (% của bảng chọn theo trọng số), text (tìm không dấu: `fold`, `matchesFolded`, `startsWithFolded`, `searchFilter` cho mọi ô chọn có tìm: `<Select showSearch={searchFilter} />`, nhãn ReactNode thì thêm `searchText`)
  components/            ô dùng chung: tên món, dòng chỉ số, trạng thái online, chọn người chơi; FilterBar (thanh lọc màn danh sách)
  pages/<màn>/           mỗi màn một thư mục; modal của màn nằm cạnh (LockAccountModal, EditPlayerModal)
  types/index.ts         kiểu TS khớp JSON của API (camelCase, cùng tên với schema trong admin-openapi.json)
```

Khác ola: đăng nhập bằng tài khoản quản trị của game-server (tên + mật khẩu, vai trò + quyền: mục Quyền dưới đây), access token (JWT) chỉ nằm trong bộ nhớ của tab, refresh token là cookie HttpOnly do server đặt (xoay vòng mỗi lần làm mới), không có token nào trong localStorage; font tự host (`@fontsource/fira-sans`, `@fontsource/fira-code`, đóng gói vào bản build) vì CSP của cổng admin chỉ cho `'self'`.

Giao diện: kiểu "Data-Dense Dashboard" nền tối chọn bằng skill ui-ux-pro-max (bảng màu slate `#0F172A`/`#1B2336`, xanh lá `#22C55E` cho hành động chính và trạng thái tốt, chữ Fira Sans, số và mã Fira Code qua lớp `.num`). Mọi màu lấy từ `theme.ts` (`BRAND`, `CHART`), không viết mã màu trong component; chữ trên nền xanh lá là `BRAND.onPrimary` (chữ trắng không đủ tương phản). Bảng dày (ô 8×12 px), thẻ chỉ số `.kpi` trong `index.css`, viền mảnh thay bóng đổ, tôn trọng `prefers-reduced-motion`.

Menu (`config/pages.ts`, 38 mục, trước là 39): nhóm **gập được**, chỉ nhóm của trang đang xem mở sẵn (mở thêm nhóm khác thì giữ; cột thu gọn thì nhóm mở thành menu nổi; số cảnh báo mới hiện cạnh Cảnh báo, cạnh tên nhóm Theo dõi khi nhóm đang gập, chấm đỏ trên icon khi cột thu gọn). Nhóm: **Theo dõi** (Tổng quan, Người chơi, Cảnh báo, Bảng xếp hạng, Sứ quân), **Lệnh** (Gửi thư, Thông báo), **Cấu hình game** (Tổng quan cấu hình, Mô phỏng trận), **Thế giới** (Bản đồ, Quái & đồ rơi, Nhiệm vụ, Bảng EXP, Trận & nhân vật), **Kinh tế** (Cửa hàng & Đổi Kim, Chợ trời, Pháp sư, Mở hộp, Trang bị, Donate), **Phần thưởng** (Phúc lợi, Nhiệm vụ hằng ngày, Lật hình may mắn, Mốc tiêu, Mốc nạp, Mã quà tặng, Quà lên cấp, Năng động & tự động, Thanh vàng), **Sự kiện & Boss** (Sự kiện, Boss, Đấu Trường, Thập Nhị Ải, Luật Sứ quân), **Nhật ký** (Thống kê, Lịch sử), **Hệ thống** (Tài khoản quản trị, Bảo vệ tài khoản: bốn tab Đăng ký, Đăng nhập (có công tắc xác minh Gmail), Xác minh Gmail (giới hạn mã, tra tài khoản), Gửi email (Resend, Brevo); đường dẫn cũ `/register-guard`, `/email-verify`, `/email` tự chuyển sang tab mới). Bảng EXP (`/level` ← `/level-exp`) và Quà lên cấp (`/level/mail` ← `/level-mail`) là hai mục riêng. Màn cùng chủ đề gộp thành **tab**, mỗi tab một đường dẫn con (link, tải lại, nút Lùi giữ tab; chuyển tab bỏ bộ lọc của tab cũ); đường dẫn cũ tự chuyển sang tab mới (`REDIRECTS`, giữ `?…`): Cảnh báo (`/alerts`, Ngưỡng `/alerts/rules` ← `/alert-rules`), Thông báo (Gửi ngay `/announce`, Hẹn giờ `/announce/scheduled`), Chợ trời (Rao bán `/market`, Luật `/market/rules` ← `/market-rules`, Giá `/market/prices` ← `/stats/market`), Quái & đồ rơi (Chỉ số `/mobs`, Đồ rơi riêng `/mobs/drops` ← `/drops`, Bảng rơi theo cấp `/mobs/bands`, Phẩm chất `/mobs/quality`, Trên đất `/mobs/ground`), Nhiệm vụ (`/quests`, Nhiệm vụ kẹt `/quests/stuck`), Pháp sư (Nâng cấp `/smith`, Luyện đá, Tách đá, Đổi hệ, Ghép Nhẫn, Linh thú, Chế tạo `/smith/crafts` ← `/crafts`), Boss (thế giới `/bosses`, Cấu hình boss thế giới `/bosses/world`, bản đồ `/bosses/map` ← `/map-bosses`, Yêu Ma Loạn Thế `/bosses/roam`, Lịch sử `/bosses/history`), Thống kê (Vận hành `/stats` ← `/stats/ops`, Rơi đồ `/stats/drops`, Dòng tiền `/stats/economy`), Lịch sử (Pháp sư, mở hộp `/history` ← `/stats/actions`; nút "Lịch sử người chơi" trên các tab Pháp sư, Chế tạo, Mở hộp, Lật hình mở sẵn trang này lọc theo việc, và thẻ "Thống kê thật" (gập sẵn, tiêu đề có số lần và số nhóm lệch) cho tỉ lệ thành công thật so với tỉ lệ đã dùng ngay trên màn, Đăng nhập `/history/logins` ← `/stats/logins`, Thao tác quản trị `/history/admin` ← `/audit-logs`), Donate (ủng hộ chuyển khoản: Giao dịch `/donate`, Thống kê `/donate/stats`, Cài đặt `/donate/settings` = khoá `donate`; docs/rules/donate.md), Trận & nhân vật (Luật trận `/battle`, Chỉ số nhân vật `/battle/character`), Năng động & tự động (Điểm năng động `/activity`, Giờ tự động `/activity/auto`), Luật Sứ quân của Sự kiện & Boss (Doanh Trại `/clan-rules`, Tiễu phỉ `/clan-rules/raid`, 12 châu `/clan-rules/siege`, Tranh Bá Sứ Quân `/clan-rules/war`, Tranh Bá: trực tiếp `/clan-rules/war-live`; khác Sứ quân `/clans` của Theo dõi). Thêm màn là thêm **một dòng** (hay một tab) trong `config/pages.ts`; menu, route, tiêu đề đầu trang và Tổng quan cấu hình tự có.

Màn **Tổng quan cấu hình** (`/config`): mọi khoá `GET /config` trả (khoá mới của server tự hiện, chưa có màn thì ghi "Khác"), theo nhóm như menu, dẫn tới đúng màn và tab (ghi "Màn › tab" dưới khoá), trạng thái (Mặc định world.toml, Đang sửa, world.toml đã đổi, Không rõ gốc, Bản sửa lỗi), ai sửa lần cuối, lúc nào, ghi chú, tên mục dẫn tới màn sửa; lọc theo trạng thái; Xuất TOML cho mọi mục; Kiểm world.toml (trước đây ở màn Sự kiện).

Màn cấu hình sửa một **bản nháp** trong trình duyệt (`hooks/useConfigDraft.ts`); thanh `components/config/ConfigBar.tsx` có Kiểm tra (gửi `dryRun=true`, xem khác biệt từng ô, lỗi, cảnh báo), Áp dụng (có ghi chú, gửi `version` để server báo 409 khi có người vừa sửa), Bỏ nháp, So với mặc định (bản đang chạy so với world.toml, dry run của Về mặc định), Về mặc định, Lịch sử (quay lại bản cũ), Xuất TOML (các mục đang khác world.toml, chép hay tải file). Bản sửa làm trên world.toml cũ hơn thì có thẻ đỏ "world.toml đã đổi sau bản sửa này" và khung nhắc với So với mặc định, Chép mặc định vào nháp (nạp world.toml mới vào nháp, chưa lưu) và Giữ bản sửa (`POST /config/{key}/keep`, ghi chú bắt buộc); bản lưu trước khi có dấu thì thẻ "không rõ gốc" ([admin.md](../game-server/docs/rules/admin.md#báo-lệch-worldtoml)). Mọi màn cấu hình đặt đoạn giải thích trước, rồi thanh cấu hình, rồi nội dung. Còn nháp mà rời trang thì hỏi lại. Màn **Quái & đồ rơi** giữ bốn bản nháp (`mobs`, `mob_drops`, `drop_bands`, `drop_quality`) nên chuyển tab không mất nháp (chỉ hỏi khi ra khỏi `/mobs`), mỗi tab một thanh cấu hình; cột Đồ rơi của bảng quái và nút trong ngăn kéo sửa quái mở tab Đồ rơi riêng của đúng quái đó (`/mobs/drops?mob=`); các tab đồ rơi có xem trước mỗi trận và biểu đồ kỳ vọng theo cấp quái (đang chạy và bản nháp). **Ô chọn món** (`components/config/ItemSelect.tsx`) tải cả bảng vật phẩm một lần (`GET /items/all`), lọc theo loại (Trang bị, Đá, Bùa, Dùng được, Khác, Tiền), tìm theo tên không dấu ("ao giap" ra "Áo Giáp") hay mã, trang bị hiện cấp và nam/nữ; tiền chỉ có ở đồ rơi, Mở hộp, Lật hình, phần quà boss lang thang (prop `money`). Tab Trang bị lọc thêm theo ô mặc (trường `slot` của server: Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền, Cánh, Thú), khoảng cấp (mỗi 30 cấp từ cấp thật của bảng, từ 121 gộp một) và Nam / Nữ / Cả hai, mỗi chip có số món; bộ lọc và hàng **Vừa dùng** (8 món chọn gần nhất, bấm là chọn) nhớ theo trình duyệt (`localStorage` `cllt.admin.itemPicker.*`, luật thuần ở `lib/itemPicker.ts`). Mỗi dòng có **icon** của món (`components/ItemIcon.tsx`, ô 22 px, tải khi cuộn tới, ô trống khi không có): file `data/icons/i<icon>.webp` ở gốc repo, số là **mã icon** của bảng món gốc `data/items.json` (không phải mã món; `lib/itemIcons.ts` tìm theo mã món, không có thì theo tên, như client game). Không chép vào admin/: plugin `gameData` của `vite.config.ts` phát `/game-icons/*` lúc `npm run dev`, chép vào `dist/game-icons/` lúc build (thư mục `ADMIN_GAME_DATA`, mặc định `../data`); image tnsq-admin lấy bằng ngữ cảnh có tên `data` (admin/Dockerfile), thiếu thì vẫn build, chỉ không có icon. **Bảng chọn theo trọng số** (ra đúng một dòng: quà Mở hộp, Lật hình, phẩm chất đồ rơi, dòng phụ trang bị, Khai Linh, quái `drop_one`, kèm dòng cuối "Không rơi gì" mặc định 0%) sửa bằng % luôn cộng đủ 100% (`components/config/ShareInput.tsx`, `lib/rebalance.ts`): sửa một dòng thì các dòng chưa ghim (ổ khoá) co giãn theo tỉ lệ, thêm dòng lấy phần từ các dòng chưa ghim, bỏ dòng trả lại; lưu trọng số theo phần vạn (100% = 10.000, số "w" nhỏ bên cạnh), server không đổi. Tỉ lệ độc lập (dòng của bảng rơi theo cấp, đồ rơi quái thường) có dòng nhắc mỗi dòng bốc riêng. Cột **% không khóa** (Đồ rơi riêng, Bảng rơi theo cấp) là phần số lần dòng ra mà món nhặt lên không khóa giao dịch, riêng từng dòng, không vào % của bảng chọn; tiền thì tắt. Mỗi nhóm trong rương có khung "Rơi ra": vòng tròn **Khóa / Không khóa** của cả nhóm (nhóm danh sách: đặt cùng tỉ lệ cho mọi món, món đang khác nhau thì nút "Đặt chung cho cả nhóm"; sửa riêng từng món ở "Sửa từng món") và, nếu nhóm ra trang bị, **Phẩm chất trang bị ra**: "Một phẩm chất" hay "Theo %" (vòng 4 phẩm chất, `qualities`, thay bảng Phẩm chất đồ rơi theo cấp cho nhóm đó). Luật thuần: `sharedUnlocked`, `setUnlockedAll`, `startQualities`, `stopQualities` trong `lib/dropChests.ts`. Đồ rơi riêng của một quái trong bản nháp là danh sách hay `{drops, none}` (`lib/mobDrops.ts`). Xem trước có "% trận không ra món nào" (kèm không rơi gì cả, kể cả tiền) và "Món không khóa", tính trên trận thắng được rơi đồ. Cửa hàng: đầu trang có câu "Người chơi nói chuyện với … → chọn … → thấy N món"; đổi thứ tự bằng tay nắm kéo thả (`components/config/SortableTable.tsx`, thư viện dnd-kit: chuột, hay Tab tới tay nắm rồi Space + mũi tên) hoặc gõ số ở cột Vị trí, ô (số gửi khi mua) giữ nguyên và ẩn sau "Hiện cột Ô (nâng cao)"; nút Sắp xếp (giá tăng / giảm gom theo loại tiền, cấp món, tên, thứ tự mặc định) và công tắc "Luôn sắp theo giá" (`sort_price`, server tự xếp; tắt kéo thả); cột Tiền chọn riêng từng dòng cả ở cửa hàng trả bằng vật phẩm; cột Khóa bốn kiểu (Theo tiền trả, Luôn khóa, Không khóa, Ngẫu nhiên: vòng tròn kéo %, `lock_rate` phần vạn; Theo tiền trả là trả bằng vật phẩm thì khóa, trả Xu hay Kim thì không) (luật thuần ở `lib/shops.ts`, [shops.md](../game-server/docs/rules/shops.md#khoá-tiền-riêng-từng-dòng-sắp-theo-giá)). Màn Sự kiện sửa mức gốc (Xu, EXP, tỉ lệ rơi) và lịch; ô "Đang áp dụng" là số lớn nhất của mức gốc và các sự kiện trong giờ.

**Tỉ lệ % (quy tắc, chủ game đặt 10/12):** chỗ nào cấu hình một bộ tỉ lệ % chia phần cộng đủ 100% (phẩm chất ra, khóa / không khóa, các nhóm của rương, quà Mở hộp…) thì **vẽ vòng tròn %** và **cho kéo tỉ lệ** như rương rơi của quái (tab Quái & đồ rơi): vòng tròn bên trái, mỗi phần một thanh kéo % bên phải, kéo một phần thì các phần chưa ghim co giãn theo, có đinh ghim. Dùng `components/config/ShareDonut.tsx`: `ShareWheel` (vòng + thanh kéo, trọng số phần vạn qua `ShareInput`) hay chỉ `ShareDonut` (vòng để xem). Không làm ô số trơn hay công tắc bật/tắt cho tỉ lệ. Một % đứng riêng (tỉ lệ thành công, % ra rương) dùng `PercentSlider`. Đang dùng: Chế tạo (phẩm chất 4 phần, Khóa / Không khóa theo bậc và từng món), rương rơi (`pages/drops/ChestsEditor.tsx`, vòng hai lớp riêng), Mở hộp và Lật hình may mắn (vòng các quà `components/config/GiftWheel.tsx`, thanh kéo ở từng dòng của bảng). Ô **Khóa** của một dòng (Cửa hàng, Mở hộp, Lật hình may mắn) dùng chung `components/config/LockCell.tsx` (bốn kiểu, Ngẫu nhiên mở vòng Khóa / Không khóa; luật thuần `lib/lock.ts`); quà Mở hộp mặc định luôn khóa, quà tiền không có khóa ([open.md](../game-server/docs/rules/open.md#cấu-hình)). Lật hình chỉ có ba kiểu (Luôn khóa / Không khóa / Ngẫu nhiên, bốc một lần cho cả ô, [lucky.md](../game-server/docs/rules/lucky.md#cấu-hình)).

Màn danh sách (Người chơi, Chợ trời, Lịch sử thao tác) lọc ở server bằng thanh `components/FilterBar.tsx` (component của antd: ô chữ chờ ngừng gõ 400 ms, khoảng số, Tất cả/Có/Không, chọn bản đồ, món, lệnh, khoảng ngày theo giờ Việt Nam) và sắp xếp bằng tiêu đề cột (`sorter` gửi `sort` lên server). Bộ lọc và trang nằm trên URL (`hooks/useUrlFilters.ts`), tải lại hay gửi link vẫn giữ. Không dùng @ant-design/pro-components: bản chạy với antd 6 mới là beta.

Lệnh nguy hiểm dùng `modal.confirm` hay Modal riêng ghi rõ làm gì với ai; gửi thư cho tất cả phải gõ lại số người nhận. Kết quả và lỗi hiện bằng `message` (câu `error` từ server). Tổng quan, Boss và đầu trang tự làm mới mỗi 5 giây.

## Quyền

Tài khoản quản trị có hai loại: **Super admin** (mọi quyền, người duy nhất tạo, khoá, đổi quyền tài khoản admin) và **Admin
thường** (đúng các quyền được tích; mới tạo thì Xem mọi nhóm). Không có mẫu quyền. Quyền là
nhóm menu × Xem/Sửa (Theo dõi, Lệnh, Thế giới, Kinh tế, Phần thưởng, Sự kiện & Boss; Cấu hình game và Nhật ký chỉ có Xem),
cộng **Tặng đồ/tiền** (thư có đồ hay tiền, thêm đồ, sửa tiền, hoàn đồ, tạo, mở lại, xem mã của lô mã quà tặng, mã dùng chung)
và **Quản lý tài khoản admin** (menu Hệ thống, chỉ Super admin). Bảng đầy đủ, quyền của từng đường dẫn:
[admin.md](../game-server/docs/rules/admin.md#vai-trò-và-quyền). **Server là chốt chặn thật** (403 `forbidden`); giao diện
chỉ ẩn, khoá cho đỡ bấm nhầm.

- `lib/perms.ts`: mã quyền, hai loại tài khoản, `effective` (như server), khoá cấu hình → nhóm (`CONFIG_KEY_GROUP`, chép theo server), `normalize` (Sửa
  kéo theo Xem, bỏ Xem thì bỏ Sửa), `needName` ("Thế giới (Sửa), Tặng đồ/tiền"). Test: `lib/perms.test.ts`; test Rust
  `the_admin_ui_copies_the_same_permission_tables` (game-admin) đọc file này, đỏ khi `CONFIG_KEY_GROUP` lệch server. Chế
  độ mẫu: ô "Xem như" (`api/sampleRole.ts`) đổi bộ quyền của tài khoản mẫu (Super admin, Admin chỉ xem, lệnh, cân bằng).
- `hooks/usePerms.ts`: `useMe()` đọc `GET /auth/me` (loại, `perms`) khi vào trang, mỗi 2 phút và ngay sau mỗi 403
  (`api/http.ts` `setOnForbidden` → `main.tsx`), nên quyền bị đổi có hiệu lực trên giao diện mà không cần đăng nhập lại.
  `useCan(quyền | [quyền…])` (cần đủ cả; chưa tải quyền thì `false`), `useCanEditKey(key)` cho màn cấu hình.
- `config/pages.ts`: mỗi mục có `perm` (quyền Xem), tab có thể có `perm` riêng (Chợ trời › Luật là `economy.view`). Menu
  (`visibleMenu`) ẩn mục, tab, nhóm không xem được; bấm mục có tab mở tab đầu tiên xem được. Mở thẳng đường dẫn không có quyền
  thì `routes/RequirePerm.tsx` vẽ `components/NoAccess.tsx` ("Không có quyền", ghi quyền thiếu, nút về trang đầu tiên xem
  được); `/` thiếu quyền thì chuyển sang trang đầu tiên xem được. Khung chờ có quyền rồi mới vẽ trang.
- Nút ghi: `components/Guarded.tsx` (`<Guarded need="commands.edit"><Button …/></Guarded>`: thiếu quyền thì nút khoá kèm
  chú thích "Cần quyền …", `hide` để ẩn hẳn) hay `disabled={!can}` + `needTip`. `ConfigBar` khoá Kiểm tra, Áp dụng, Về mặc
  định, Giữ bản sửa, Quay lại theo quyền Sửa của nhóm của khoá và hiện thẻ "Chỉ xem"; Xuất TOML cần Cấu hình game (Xem) +
  Tặng đồ/tiền. Gửi thư: thiếu Tặng đồ/tiền thì phần tiền, vật phẩm khoá (vẫn gửi được thư chữ); Sửa người chơi khoá ô tiền.
  Truy vấn của đầu trang (`useStatus`, `useAlertCounts`) và số liệu vận hành chỉ chạy khi có quyền xem.
- Hệ thống › Tài khoản quản trị: cột Loại (Super admin có vương miện) và cột Quyền ("Sửa: …", "Xem: …", thẻ Tặng đồ/tiền),
  tạo tài khoản có chọn loại (mặc định Admin thường), nút **Quyền** mở lưới (`pages/admin-accounts/PermissionsDrawer.tsx`):
  chọn Super admin (lưới khoá, tích hết) hay Admin thường rồi tích từng ô Xem/Sửa và Tặng đồ/tiền; cảnh báo khi tự hạ mình
  hay nâng người khác lên Super admin; lưu bằng `PUT /admin-accounts/{id}/permissions`. Server từ chối 409 khi không còn
  Super admin nào đang mở.

## Màn và endpoint

| Màn | Đường dẫn | Endpoint |
|---|---|---|
| Đăng nhập | `/login` | `POST /auth/login`, `GET /auth/me` |
| Tổng quan | `/` | `GET /dashboard/overview`, `GET /maps` |
| Người chơi | `/players` | `GET /players?q=&minLevel=&maxLevel=&map=&online=&element=&minXu=&maxXu=&minKim=&maxKim=&minGoldBar=&maxGoldBar=&locked=&clan=&platform=&ip=&sort=&limit=&offset=`, `GET /maps`, `GET /clans?limit=100` (ô Sứ quân) |
| Một người chơi | `/players/{id}` | `GET /players/{id}`, `POST /players/{id}/kick`, `PATCH /players/{id}`, `POST /accounts/{u}/lock`, `POST /accounts/{u}/unlock`, `GET /maps`; tab Lịch sử: `GET /players/{id}/battles`, `GET /players/{id}/items?source=&item=`, nút Hoàn (`pages/players/RestoreModal.tsx`): `POST /players/{id}/restore` (thử trước rồi gửi), `GET /history/sources`; tab Bạn bè: `GET /players/{id}/friends`; tab Thư: `GET /players/{id}/mails` |
| Cảnh báo › Cảnh báo | `/alerts` | `GET /alerts?status=&rule=&severity=&characterId=`, `PATCH /alerts/{id}`, `POST /alerts/scan`; số mới trên menu và Tổng quan (`hooks/useAlertCounts.ts`, mỗi phút) |
| Nhiệm vụ › Nhiệm vụ kẹt | `/quests/stuck` | `GET /quests/stuck` |
| Bảng xếp hạng | `/ranking` | `GET /ranking?tab=` |
| Sứ quân | `/clans`, `/clans/:id` | `GET /clans`, `GET /clans/{id}`, `POST /clans/{id}/notice`, `/rename`, `/kick`, `/leader`, `/adjust`, `/clear-chat`, `/disband` |
| Gửi thư | `/mail` | `POST /mails`, `GET /players`, `GET /items/all` |
| Thông báo › Gửi ngay | `/announce` | `POST /announcements` |
| Chợ trời › Rao bán | `/market` | `GET /market/listings?item=&seller=&minPrice=&maxPrice=&expired=&sort=&limit=&offset=`, `POST /market/listings/{id}/remove`, `GET /items/all` |
| Boss › Boss thế giới | `/bosses` | `GET /bosses`, `POST /bosses/{spawn}/start`; mở một dòng: `GET /bosses/{spawn}/board` |
| Boss › Lịch sử | `/bosses/history` | `GET /bosses/history?spawn=&limit=&offset=` (mọi phiên boss thế giới đã xong, server giữ mãi; khác game gốc, chủ game chọn 08/12), `GET /bosses/history/{id}` (ngăn kéo chi tiết, mã trên URL `?id=`), `GET /bosses` (lọc theo boss khi có hơn một) |
| Boss › Boss bản đồ | `/bosses/map` | `GET /map-bosses`, `POST /map-bosses/{spawn}/respawn`; bảng sửa như Cửa hàng với `map_bosses` (`PATCH /map-bosses/{spawn}` cho script) |
| Boss › Yêu Ma Loạn Thế | `/bosses/roam?boss=` | như Boss bản đồ: cùng khoá `map_bosses`, chỉ các dòng có `roam`, mỗi lần xem một con |
| Tổng quan cấu hình | `/config` | `GET /config`, `GET /config/export`, `POST /world/validate` |
| Sự kiện | `/events` | `GET /events`, `PUT /events`, `POST /events/schedule`, `PUT`, `DELETE /events/schedule/{id}` |
| Quái & đồ rơi › Đồ rơi riêng, Bảng rơi theo cấp, Phẩm chất, Trên đất | `/mobs/drops`, `/mobs/bands`, `/mobs/quality`, `/mobs/ground` | `GET`, `PUT`, `DELETE /config/{drop_bands, mob_drops, drop_quality, ground}` (Trên đất đọc thêm `GET /events` cho mức Xu đang chạy), `GET /config/{key}/history`, `POST /config/{key}/restore/{id}`, `POST /config/{key}/keep`, `GET /config/drops/mobs`, `GET`, `POST /config/drops/preview`, `POST /config/drops/curve`, `GET /config/export`, `GET /items?ids=`, `GET /items/all` |
| Cửa hàng | `/shops` | như Đồ rơi với `shops`, `kim_exchange`; `GET /config/shops/npcs` |
| Quái & đồ rơi › Chỉ số quái | `/mobs` | như Đồ rơi với `mobs` (chỉ số); `GET /skills`, đọc `spawns` để hiện chỗ đứng, `GET /config/drops/mobs` và nháp `mob_drops` cho cột Đồ rơi |
| Nhiệm vụ › Nhiệm vụ | `/quests` | như Đồ rơi với `quests`; đọc `npcs`, `mobs`, `maps` cho ô chọn |
| Bản đồ | `/maps` | như Đồ rơi với `maps` (tên), `spawns`, `npcs`, `portals`; mỗi tab một thanh cấu hình |
| Menu NPC | `/npc-menu` | mỗi nút của hộp thoại NPC một công tắc (khoá `npc_menu`); cây nút đọc từ `npcs` |
| Mã quà tặng | `/gift-codes` | như Đồ rơi với `gift_codes`; `GET /gift-codes/usage`, `GET /gift-codes/{code}/players` |
| Mở hộp | `/open` | như Đồ rơi với `open`; đọc `kim_exchange`, `shops` (và giá Chợ trời 30 ngày khi có quyền Lệnh) để tính kỳ vọng mỗi lần mở (`pages/open/openMath.ts`, cùng cách tính với `open::expected_value` của server, trừ món chỉ có giá Chợ trời: server tính 0, trang gắn nhãn "có giá Chợ trời") |
| Trang bị | `/gear` | như Đồ rơi với `gear` (`[gear]` trừ phẩm chất đồ rơi, gồm tab Cánh `[gear.wing]`); áp dụng xong server gửi lại CharacterInfo, túi, đồ đang mặc cho người online |
| Trận & nhân vật › Luật trận, Chỉ số nhân vật | `/battle`, `/battle/character` | như Đồ rơi với `battle`, `character` (`pages/rules/`); `character` áp dụng xong server gửi lại CharacterInfo cho người online |
| Năng động & tự động › Điểm năng động, Giờ tự động | `/activity`, `/activity/auto` | như Đồ rơi với `activity`, `auto` |
| Thanh vàng › Cài đặt | `/gold-bar` | như Đồ rơi với `gold_bar` (`pages/gold-bar/`, hàm thuần `lib/goldBar.ts`): điểm mỗi thỏi vàng, mức đầy, kỳ (tuần, tháng), thưởng lần đầu trong kỳ và các lần sau, gửi qua thư (mặc định) hay cộng thẳng vào ví; có tác dụng từ trận thắng sau |
| Thanh vàng › Lịch sử đổi | `/gold-bar/history` | `GET /gold-bar/history?characterId=&name=&username=&from=&to=&limit=&offset=` (mọi lần server tự đổi Thanh vàng ra thưởng, mới nhất trước; bộ lọc và trang trên URL). Điểm đang có của một nhân vật: thẻ Thanh vàng ở trang người chơi (`goldBar` của `GET /players/{id}`, chỉ xem) |
| Đấu Trường | `/arena` | như Đồ rơi với `arena` (`[arena]`, `[arena.ranked]`) |
| Luật Sứ quân › Doanh Trại, Tiễu phỉ | `/clan-rules`, `/clan-rules/raid` | như Đồ rơi với `clan_camp`, `clan_raid`; `GET /items?ids=` cho tên món Quân nhu |
| Luật Sứ quân › Tranh Bá Sứ Quân, Tranh Bá: trực tiếp | `/clan-rules/war`, `/clan-rules/war-live` | khoá `clan_war` (cảnh báo khi trùng giờ `clan_siege`, cả hai trang); trang cấu hình chia 6 tab (Lịch & khu, Chỗ đứng: toạ độ `spots` / `boss_spots`, Đại Thú Vương, Tàn Sát, Quà theo hạng, Server & phần khoá), tab có ô sai có dấu `!`; `GET /clan-war/live`, `/clan-war/weeks`, `/clan-war/weeks/{week}/mails` |
| Lên cấp › Quà lên cấp | `/level/mail` | như Đồ rơi với `level_mail` |
| Lên cấp › Bảng EXP | `/level` | như Đồ rơi với `level_exp` (EXP cần mỗi cấp, số dòng là cấp tối đa); áp dụng xong server gửi lại CharacterInfo cho người online |
| Chợ trời › Luật | `/market/rules` | như Đồ rơi với `market` (`[market]`); áp dụng xong server gửi lại MarketInfo cho người online. Khác tab Rao bán (tin đang bán, gỡ tin) |
| Cảnh báo › Ngưỡng cảnh báo | `/alerts/rules` | như Đồ rơi với `alerts` (`[alerts]`) |
| Mô phỏng trận | `/sim` | `GET /mobs`, `POST /sim/battle` |
| Trước khi PK (trong tab Chỉ số của người chơi, trang Chỉ số nhân vật) | `/players/:id`, `/battle/character` | `POST /sim/pvp` |
| Thống kê › Rơi đồ | `/stats/drops` | `GET /stats/drops?days=&mobs=`, `GET /config/drops/mobs` |
| Lịch sử › Thao tác quản trị | `/history/admin` | `GET /logs?action=&actor=&target=&ok=&from=&to=&limit=&offset=` |
| Tài khoản quản trị | `/admin-accounts` | `GET`, `POST /admin-accounts`, `PATCH /admin-accounts/{id}`, `POST /admin-accounts/{id}/password`, `PUT /admin-accounts/{id}/permissions`, `GET /admin-accounts/roles`; menu góc trên: `POST /auth/password` (đổi mật khẩu của mình); mọi màn: `GET /auth/me` (vai trò, quyền) |
| Bảo vệ tài khoản › Gửi email | `/account-guard/email` | `GET`, `PUT /email-settings` (công tắc chung, địa chỉ gửi, `providers`: Resend và Brevo, mỗi dịch vụ một công tắc và một key; server chỉ trả 4 ký tự cuối; `apiKey` bỏ trống giữ key, `""` xoá key), `POST /email-settings/test` (thư thử bằng bản đã lưu, qua một dịch vụ hay như thư thật; dịch vụ từ chối thì hiện `details.reply`). Mỗi dịch vụ một thẻ: công tắc, key, thẻ "Vừa lỗi, xếp sau N phút" và lời lỗi gần nhất. Chỉ Super admin (`accounts`); kiểm trước khi gửi và các câu tả ở `lib/email.ts` (chép `game_core::recover`) |
| (đầu trang) | | `GET /dashboard/overview` mỗi 5 giây, `POST /auth/logout` |

Thêm một endpoint: handler có `#[utoipa::path]` và struct `ToSchema` camelCase bên Rust (`game-server/crates/admin/src/`), một dòng `routes!` trong `crates/admin/src/lib.rs`, chạy `UPDATE_OPENAPI=1 cargo test -p game-admin openapi`; kiểu cùng tên trường ở `types/index.ts`, hàm trong `services/`, hook trong `hooks/` (hay cạnh màn), dữ liệu mẫu ở `api/sample.ts`, rồi màn ở `pages/` và một dòng (hay một tab) trong `config/pages.ts` (menu, route, tiêu đề cùng đọc từ đó).
