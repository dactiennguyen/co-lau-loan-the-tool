# Bảo thạch: kế hoạch làm (25/12/2026)

Luật đã chốt ở [bao-thach-plan.md](bao-thach-plan.md). Bản này nói **làm thế nào**: số mặc định, cấu hình admin, dữ liệu
trên món, gói tin, migration, việc của server / admin / app, thứ tự lên. Trạng thái: **chủ game duyệt 25/12 (mục 9: theo đề xuất), đang làm code** (nhánh bao-thach). Trước đó:
server. App đã nối gói tin (mục 7), chờ server để thử thật.

Mọi số dưới đây là **mặc định [đề xuất]**, nằm trong cấu hình `smith.gem` và sửa ở admin (Pháp sư › tab Bảo thạch).

## 1. Số mặc định

So sánh để đặt số: vũ khí 151 có Tấn Công 39, tiềm năng 28 mỗi dòng, Chí mạng 6; nón 101 có Phòng Thủ 36, Sinh lực ~230.
Phí đập +19→+20 là 206 539 Xu (nón, áo, giày) và 683 300 Xu (vũ khí). Shop Kim bán Kim Thạch, Huyết Thạch 2 Kim/viên.

### 1.1 Chỉ số bảo thạch (cộng thẳng, mọi bậc đồ như nhau)

| Loại | Cấp 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Cường Lực, Thân Pháp, Nội Lực, Thể Lực | 1 | 2 | 4 | 6 | 9 | 12 |
| Tấn Công | 2 | 4 | 6 | 9 | 13 | 18 |
| Phòng Thủ | 2 | 4 | 6 | 9 | 13 | 18 |
| Sinh Lực | 20 | 40 | 70 | 110 | 160 | 220 |
| Chí Mạng, Né Tránh, Chính Xác | 1 | 1 | 2 | 3 | 4 | 6 |

Lưu ý cân bằng: vì **cho khảm trùng loại**, một món khảm được 6 viên Tấn Công cấp 6 = +108 Tấn Công, gần gấp 3 vũ khí 151.
7 món × 6 lỗ = 42 viên. Đá cấp 6 tốn 1024 + 1024 nguyên liệu (≈ 4 096 Kim nếu mua shop), nên chỉ người nạp nhiều mới tới.
Số ở trên cố ý thấp; tăng dần ở admin khi thấy cần.

### 1.2 Chế Tạo Bảo Thạch

| Cấp | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Huyết Thạch + Kim Thạch (mỗi loại) | 1 | 4 | 16 | 64 | 256 | 1024 |
| Xu | 5 000 | 20 000 | 60 000 | 200 000 | 600 000 | 1 500 000 |

10 loại, trọng số đều (admin sửa được trọng số từng loại).

### 1.3 Đục lỗ

| Lỗ | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Búa | 1 Búa Đục Lỗ | 2 | 3 | 4 | 5 | 1 Búa Đặc Biệt |
| Xu | 10 000 | 30 000 | 60 000 | 120 000 | 250 000 | 500 000 |

### 1.4 Khảm và tháo (theo cấp đá)

| Cấp đá | 1 | 2 | 3 | 4 | 5 | 6 |
|---|---|---|---|---|---|---|
| Khảm (Xu) | 2 000 | 5 000 | 15 000 | 40 000 | 100 000 | 250 000 |
| Tháo (Kim) | 1 | 2 | 3 | 4 | 5 | 6 |

### 1.5 Nâng sao (mỗi sao +1%)

| Sao | 1 | 2 | 3 | 4 | 5 | 6 | 7 | 8 | 9 | 10 |
|---|---|---|---|---|---|---|---|---|---|---|
| Đá Tăng Sao | 1 | 1 | 2 | 2 | 3 | 3 | 4 | 5 | 6 | 8 |
| Xu | 10 000 | 20 000 | 40 000 | 60 000 | 90 000 | 130 000 | 180 000 | 250 000 | 350 000 | 500 000 |

### 1.6 Dung hợp

Tỉ lệ 2 / 3 / 4 viên = 50 / 75 / 100%, miễn phí, thất bại còn 1 viên cùng cấp (đã chốt).

### 1.7 Nguồn

| Vật phẩm | Shop Kim (giá) | Mốc nạp | Quái rơi |
|---|---|---|---|
| Búa Đục Lỗ | 5 Kim | có thể thêm vào mốc (admin) | tỉ lệ admin, mặc định tắt |
| Búa Đục Lỗ Đặc Biệt | 100 Kim | không | không |
| Đá Tăng Sao | 10 Kim | có thể thêm vào mốc (admin) | tỉ lệ admin, mặc định tắt |
| Bảo thạch | không bán thẳng; mua Kim Thạch + Huyết Thạch (đã có, 2 Kim) rồi chế | có thể thêm (cấp 1) | tỉ lệ admin, mặc định tắt |

Ví dụ một món đủ 6 lỗ: 15 Búa + 1 Búa Đặc Biệt = 175 Kim và 970 000 Xu. Đủ 10 sao: 35 Đá Tăng Sao = 350 Kim và 1,63 triệu Xu.

**Khoá theo nguồn** dùng sẵn cơ chế của từng nguồn, không thêm công tắc mới:
- Shop: cột `lock_rate` từng dòng (đã sửa được ở admin Cửa hàng).
- Mốc nạp: cờ `locked` từng món quà.
- Quái rơi: tỉ lệ `unlocked` từng dòng rơi.

Chủ game chốt 25/12 (mục 9): **Shop Kim khoá** (`lock_rate = 10000` như mọi dòng Shop Kim; không khoá thì đổi được Kim ra Xu
qua Chợ trời), Mốc nạp khoá, quái rơi khoá. Đổi ở admin từng dòng.

## 2. Cấu hình `smith.gem` (admin)

Nằm trong khoá cấu hình `smith` đang có (không thêm khoá mới, không thêm quyền, không thêm đường dẫn API), kiểu
`Option<GemRules>`. Bản lưu cũ không có `gem` thì lấy mặc định trong world.toml (như `gear.wing`), nên lên server không làm
"world.toml đã đổi".

| Trường | Kiểu | Mặc định |
|---|---|---|
| `max_level` | u8 | 6 |
| `allow_same_kind` | bool | true |
| `stats` | 10 dòng × `max_level` số (mục 1.1) | |
| `craft` | `max_level` dòng {blood, gold, fee} | mục 1.2 |
| `craft_weights` | 10 số | 1 mỗi loại |
| `holes` | 6 dòng {item, count, fee} | mục 1.3 |
| `inlay_fee` | `max_level` số Xu | mục 1.4 |
| `unsocket_kim` | `max_level` số Kim | 1…6 |
| `stars` | 10 dòng {count, fee, pct} | mục 1.5, pct = 1 |
| `fuse_rates` | 3 số % (2, 3, 4 viên) | 50, 75, 100 |
| `items` | {gem_first, hammer, hammer_top, star_stone, blood, gold} | 900, 910, 911, 912, 10 (Huyết Thạch), 9 (Kim Thạch) |

Kiểm tra khi lưu: số dòng khớp `max_level`, vật phẩm tồn tại, trọng số không toàn 0, pct ≤ 100. Nâng `max_level` lên 7 thì
phải điền thêm cột cấp 7 ở mọi bảng.

Admin React: thêm tab "Bảo thạch" ở trang Pháp sư (pages.ts, SmithPage `TABS`), các bảng sửa số như tab Luyện đá.

## 3. Dữ liệu trên món

Thêm vào `BagItem`, `Equipped`, `Grant`, `MailItem`, `history::Delta`, `ActionItem`, `restore::Lost` một trường
`gems: Gems` (giữ `Copy`):

```rust
pub struct Gems { pub holes: u8, pub stars: u8, pub sockets: [u8; 6] }   // socket = loại(4 bit) << 4 | cấp(4 bit), 0 = trống
```

- **Đá rời** (vật phẩm 900–909, mỗi loại một mã): cấp lưu ở `plus` (1–6), như app đang làm. Chồng đúng theo loại + cấp +
  khoá (`same_stack` đã so `plus`). Nguồn ngoài (shop, mốc nạp, quái, quà) trao đá với `plus = 0` thì máy chủ đặt thành
  cấp 1 ở một chỗ (`add_grants`), nên không phải thêm trường cấp cho từng nguồn.
- **Món có đá** không bị `items::remove` lấy trước (craft, nhiệm vụ, shop đổi đồ): sắp món có `gems` sau cùng.

### Migration `0004_gems.sql`

Thêm `holes smallint, stars smallint, gems bigint` (mặc định 0, NOT NULL) vào: bag_items, equipment, stash_items,
mail_items, sent_mail_items, market_listings. Thêm `item_gems bigint` vào action_log và item_log để nhật ký và Khôi phục
giữ được đá. `gems` gói 6 ô × 8 bit. Hàng cũ = 0, không cần chép dữ liệu.

## 4. Gói tin (giao thức 21)

App và server phải lên **cùng lúc**: `PROTOCOL_VERSION = MIN_PROTOCOL_VERSION = 21` ở cả hai, người chơi bản cũ bị bắt cập
nhật. Đây là **nguồn chung** cho server và app; sửa ở đây trước khi sửa code.

**Mã việc** (`Job` ở server, `SmithJob` ở app, đã có ở app): Socket (đục lỗ) = 11, StarUp = 12, Inlay (khảm) = 13,
Unsocket (tháo) = 14, GemCraft = 15, GemFuse = 16.

**Đuôi đá trong bản ghi món.** Mọi bản ghi món (Bag 9, BagSlots 42, Equipment 21, kho, thư, chợ, xem trước trong SmithQuote,
SmithResult, đồ đang mặc trong PlayerInfo 230) có thêm, ngay sau 4 byte `u8 locked, u8 plus, u8 element, u8 quality` và
**trước** các dòng chỉ số:

```
u8 holes (0–6), u8 stars (0–10), holes × { u8 kind (0 = lỗ trống, 1–10 như GemKind), u8 level }
```

Đá rời trong túi: `holes = 0`, `stars = 0`, cấp nằm ở `plus`. Loại đá theo mã vật phẩm: 900 + (kind − 1).

Nói chính xác (app làm theo, 25/12): đuôi đá nằm **ngay trước các dòng chỉ số** (`u8 n, n × {u8 mã, u32 tổng}`) ở **mọi** bản ghi
có dòng chỉ số, tức là đúng chỗ server gọi `stat_lines`. Ở Bag, BagSlots, Equipment, PlayerInfo, Kho, thư, SmithQuote, SmithResult
chỗ đó trùng với "sau 4 byte thuộc tính". Riêng **chợ** (MarketPage 91) giữa `u8 quality` và dòng chỉ số còn `u32 độ bền, u32 tối đa,
u64 giá, u8 tiền, u64 hết hạn`: đuôi đá nằm sau `u64 hết hạn`, trước dòng chỉ số. **GroundList** (đồ trên đất) cũng có đuôi, luôn
`u8 0, u8 0`. Bản ghi bên C2S (không có) không đổi.

**C2S 125 `SMITH_GEM`** (một mã cho cả 6 việc):

```
u8 start (0 = hỏi giá, 1 = làm), u8 job (11–16), u16 seq, u8 item (ô túi của món, 255 = không có),
u8 target (ô túi viên đá khi khảm, 255 = không có), u8 hole (lỗ khi tháo, 0-based, 255 = không có),
u8 level (cấp khi chế), u8 use_locked (chế: 1 = được dùng nguyên liệu khoá), u8 n × { u8 slot, u16 qty },
chỉ khi start = 1: u64 fee, u64 kim, u8 rate, u8 n × {u32 item, u8 plus, u32 qty}   (giá người chơi đã thấy)
```

- Giá đã thấy (26/12, theo review Codex): lấy từ báo giá đang hiện (`fee`, `kim`, `rate`, `materials`); Tháo không hỏi giá nên app
  gửi `kim` theo `GemRules.unsocket_kim`, `rate` 100, còn lại 0. Server tính lại theo luật hiện tại (`smith::gem_at_price`); khác
  (admin vừa đổi phí, loại / số nguyên liệu, tỉ lệ mà app chưa nhận GemRules mới) thì từ chối "Giá vừa thay đổi…", không trừ gì,
  gửi lại GemRules hiện tại; app hỏi giá lại. Hỏi lại sau một kết quả mà giá khác giá vừa làm thì báo giá hiện dưới lời kết quả.
  Bấm "Bắt đầu" trong bảng chi tiết món mà giá đã đổi lúc bảng che bảng giá: app không gửi, báo "Giá vừa thay đổi…". SmithGem không
  quá hạn chờ ở app khi kết nối còn sống (server luôn trả lời theo thứ tự; mất kết nối thì nhả như mọi yêu cầu), hộp bận của việc bảo
  thạch không tự đóng, nên không có kết quả hay lời từ chối về trễ bị gán cho yêu cầu sau. Phòng xa: kết quả về khi hộp bận đã đóng thì
  cửa sổ dọn hết món (túi đã theo server) và hiện lời kết quả. Báo giá của lần hỏi gửi trước một kết quả không bật nút. GemRules mới cũng cập
  nhật cấp tối đa của Chế Tạo đang mở.

- Đục lỗ, nâng sao: `item` = món, danh sách = búa hoặc Đá Tăng Sao người chơi đặt. Lỗ/sao kế tiếp là holes + 1 / stars + 1,
  không gửi.
- Khảm: `item` = món, `target` = viên đá; server khảm vào **lỗ trống đầu tiên**.
- Tháo: `item` = món, `hole`.
- Chế: `level`, `use_locked`; không có ô.
- Dung hợp: danh sách = 2–4 ô đá cùng loại, cùng cấp; `item = 255`.

**S2C 110 SmithQuote** cho việc bảo thạch: khung như cũ (`u8 job, u8 ready, str text, u8 rate, u64 fee, u8 currency,
u64 kim, u8 n × xem trước`), rồi **luôn** `u8 0` (không có lựa chọn), `u16 seq` lặp lại số của lần hỏi và `u8 n × {u32 mã vật phẩm, u8 cấp, u32 số}` (các nguyên liệu
việc này lấy, gộp theo mã + cấp, xếp tăng dần: búa, Đá Tăng Sao, Huyết Thạch + Kim Thạch, viên đá; rỗng khi không có; app chỉ gửi lại nguyên văn khi làm, server so từng dòng, không băm). App bỏ mọi trả lời
có `seq` khác lần hỏi mới nhất. `text` ghi sẵn giá và tỉ lệ cho người đọc.

**S2C 111 SmithResult**: khung không đổi. Đục lỗ, nâng sao, khảm, tháo: món đầu tiên là món sau khi làm (tháo: thêm viên đá
tháo ra). Chế, dung hợp: viên đá nhận được.

**S2C 113 `GEM_RULES`** (mới), gửi khi vào thế giới và khi admin lưu cấu hình `smith`:

```
u8 max_level, u8 allow_same_kind, u8 max_holes, u8 max_stars,
u32 gem_first, u32 hammer, u32 hammer_top, u32 star_stone,
u8 n × u32 unsocket_kim   (n = max_level, Kim tháo đá cấp 1..n),
u8 k × { u8 stat_code, u8 n × u32 value }   (k = 10 loại theo thứ tự kind 1..10; chỉ số đá cấp 1..n)
```

App dùng để chặn trước (khảm trùng loại, đầy lỗ, cấp tối đa), hiện giá tháo và chỉ số đá rời; không tự đặt số.

**Từ chối**: dùng S2C 254 Refused như các việc Pháp sư khác, với opcode 125.

Server đã làm (25/12, nhánh bao-thach):
- GemRules gửi lúc vào game ngay sau Durability (trước DeviceCheck), và khi admin lưu khoá `smith` (cùng lúc gửi lại bản ghi món,
  CharacterInfo như khi lưu `gear`).
- SmithGem sai bố cục (việc ngoài 11–16, thiếu byte, thừa byte) là đóng kết nối như mọi gói sai bố cục.
- Đục lỗ, Nâng sao: danh sách ô rỗng thì server lấy búa / Đá Tăng Sao trong túi (khoá trước); có ô thì chỉ lấy từ các ô đó.
- Chế: báo giá không có món xem trước (loại đá chỉ biết khi làm); túi phải còn chỗ cho mọi loại.
- ItemDetail 150 và UpgradePreview 151 không đổi bố cục: cột "phần cường hoá" gồm cả bảo thạch và % sao. Dòng chỉ số tối đa
  16 (`LINES_MAX`, đá có thể thêm dòng mới).
- Vector chung `game-server/tests/vectors/protocol.txt` có thêm `c2s SmithGem(inlay)`, `c2s SmithGem(drill)`, `c2s SmithGem(craft)`,
  `s2c GemRules`, `s2c SmithQuote(gem)`.

NPC 161 (Pháp sư) trong world.toml thêm mục "Bảo thạch" và 5 mục con, chữ khớp `ServerTextSpec` của app ("Bảo thạch",
"Đục lỗ", "Khảm bảo thạch", "Nâng sao", "Chế Tạo Bảo Thạch", "Dung hợp bảo thạch"). Mục này lên cùng gói tin.
27/12: thêm "Gỡ bảo thạch" sau "Khảm bảo thạch"; "Nâng sao" dời sang mục "Nâng cấp" (sau "Nâng cấp [Cẩn thận]") theo chủ game.

## 5. Luật trong server

| Chỗ | Làm |
|---|---|
| Chỉ số | `gear::lines` thêm dòng đá (gộp vào dòng cùng chỉ số), rồi nhân `(100 + tổng pct sao) / 100` cho cả gốc, +N, đá, dòng món; làm tròn xuống. Mọi nơi dùng `lines` (gói tin, chi tiết món, admin, tổng chỉ số) tự có. Kích hệ (`set_percent`) tính sau, không bị nhân |
| Đúng hệ | thưởng "Đúng hệ" của từng món hiện tính từ `lines`. Đề xuất: tính trên gốc + +N như hiện nay, **không** cộng đá, không nhân sao |
| Khoá | đục lỗ, khảm, nâng sao thành công đặt `locked = true` cho món; đá tháo ra luôn khoá |
| Chuyển hoá | nguồn +0 bị từ chối (app hiện "Không thể chuyển"); đích có lỗ hoặc sao bị từ chối; +N theo trần bùa; lỗ, đá, sao chuyển hết |
| Tách đá, Đổi hệ, Tẩy cánh | không động tới `gems` |
| Bán NPC, vứt, Ghép Nhẫn, làm nguyên liệu chế tạo | cho làm, `gems` mất theo món (app cảnh báo). Nhật ký ghi đá bị mất |
| Hành trang đầy | tháo đá, chế, dung hợp kiểm chỗ trước khi trừ tiền |
| Nhật ký (ActionKind) | thêm 6 mã: drill, star_up, inlay, unsocket, gem_craft, gem_fuse; admin "Lịch sử thao tác" hiện được |

## 6. Admin

- Tab cấu hình Bảo thạch (mục 2).
- Chi tiết món của người chơi (`ItemOut`): thêm lỗ, sao, từng viên đá; hiện ở Hành trang, Trang bị, Kho, Chợ.
- Tặng đồ: chọn cấp cho đá rời. Không cho tặng món có sẵn lỗ, sao (tránh sai số).
- Khôi phục: mang theo `gems`.
- 6 vật phẩm mới trong world.toml và `data/items.json` (icon webp cho admin).

**Admin React đã làm (25/12, nhánh bao-thach, chưa thử với server thật):** tab Pháp sư › **Bảo thạch** (`/smith/gem`,
`admin/src/pages/smith/GemTab.tsx`) sửa `smith.gem` trong bản nháp chung của khoá `smith`: Chung (cấp đá tối đa, đổi thì mọi
bảng theo cấp thêm / bớt cột; khảm trùng loại), Dung hợp (3 thanh kéo %), chỉ số 10 loại × cấp, Chế Tạo (nguyên liệu, Xu theo
cấp; vòng tròn % ra từng loại = `craft_weights`), Đục lỗ, Khảm / Tháo, Nâng sao, Vật phẩm. Bản đang chạy không có `gem` thì hiện
mặc định (`GEM_DEFAULT` ở `admin/src/lib/gems.ts`, chép `GemRules::default`); lỗi kiểm trước như server (`gemProblems`). Món
hiện sao, "Lỗ đã khảm/đã đục", từng viên đá và phần `gem` của dòng chỉ số (`GameCells`); đá rời hiện "cấp N" thay "+N". Lịch sử
người chơi có 6 việc mới; Thêm đồ với đá rời có ô "Cấp đá" 1–`max_level`. Nhật ký (`ActionItem`) admin chưa nhận `gems` nên
chưa hiện đá trong Lịch sử.

## 7. App (giao diện đã có, cần nối)

| Việc | Ghi chú |
|---|---|
| Mã gói | 6 việc gửi C2S 125, có `seq`; bỏ `Opcode = −1` |
| Đọc đuôi đá | `ReadItem`, `ReadEquipment`, PlayerInfo, chợ, thư → `ItemStack.Holes/Stars/Gems` |
| Sửa lỗi sẵn có | `SmithResultItem.From` đang chép lỗ, sao, đá cũ của món trong túi; phải lấy theo gói |
| Khảm trùng loại | bỏ chặn cứng `GemSpec.HasKind`, theo `allow_same_kind` của `GEM_RULES` |
| Giá tháo | lấy ở `GEM_RULES`, bỏ `level × 1` |
| Cảnh báo | bán NPC, vứt, Ghép Nhẫn, đặt làm nguyên liệu khi món có đá: hộp xác nhận "Đá trên món sẽ mất" |
| Chuyển hoá | nguồn +0: hộp "Không thể chuyển" |
| Tên, icon | 912 đổi thành **Đá Tăng Sao**, icon i474 (i473 Bụi Sao bỏ) |
| Bản mock | sửa số trong MockSmith theo mục 1 (đục lỗ, sao 100%; dung hợp miễn phí; khảm tốn Xu theo cấp; chế 1/4/16…) |
| Test | GemTests: test "không gửi" thành test gói; test chặn trùng loại theo công tắc |

**Đã nối (25/12, nhánh bao-thach, chưa thử với server thật).** Chỗ trong app:

- Gói: `Opcodes` giao thức 21, `C2S.SmithGem = 125`, `S2C.GemRules = 113`; `SmithMessages.Request` (nhánh SmithGem), `Quote` (đọc `u8 0` +
  `u16 seq` khi mã việc 11–16), `GemRules`; đuôi đá `ItemGemTail` (Core/Items/GemSocket.cs) dùng ở `CharacterMessages` (Bag, BagSlots,
  Equipment, PlayerInfo, Kho, SmithQuote, SmithResult), `MailMessages`, `MarketMessages`, `GroundMessages` (đọc rồi bỏ).
- `GemSpec.Rules` giữ GemRules server gửi (RemoteSmith nghe 113, đăng xuất về `GemRules.Default()` = số mục 1); bàn Pháp sư dùng cho cấp
  tối đa, số lỗ / sao tối đa, khảm trùng loại, Dung hợp đá cấp tối đa (`SmithError.GemMaxLevel`); bảng chi tiết món dùng cho chỉ số đá rời
  (khi bản ghi không có dòng chỉ số) và Kim tháo. Mã vật phẩm (900–912) app vẫn đọc từ hằng `GemSpec`, không theo `items` của GemRules.
- Báo giá cũ: `SmithBench` bỏ cách đếm lần hỏi, chỉ nhận SmithQuote có `seq` bằng lần hỏi mới nhất (số chung mọi bàn, nên mở lại cửa sổ
  cũng đúng).
- Cảnh báo B7: vứt (bảng chi tiết món), Ghép Nhẫn (cửa sổ 2 ô và Ghép nhanh), Chế tạo (khi chỉ đủ nguyên liệu nếu tính món có đá).
  Bán cho NPC (C2S 20) app chưa có nút nào gửi, nên chưa có chỗ cảnh báo.
- Chuyển hoá: món +0 có lỗ hoặc sao đặt vào cửa sổ thì hộp "Không thể chuyển" (`SmithError.TransmuteGems`); app tự xếp +0 làm đích nên
  một lời cho cả hai trường hợp A5a và "đích có lỗ, sao".
- 900–912 có trong `data/items.json` (loại 22 như Kim Thạch, chồng 999, icon i461–i472, i474), `npm run export:items` đã chạy.

## 8. Thứ tự làm và lên

1. Server: dữ liệu `Gems` + migration + gói tin 21 + 6 việc + chỉ số + cấu hình + test (lõi, TCP, Postgres trên CI).
2. Admin: tab cấu hình, chi tiết món, nhật ký.
3. App: nối gói, cảnh báo, sửa mock, test.
4. Vật phẩm, NPC menu, dòng Shop Kim (`world.toml`, `items.json`).
5. Review toàn bộ, chạy đủ test, hỏi commit.
6. Lên **dev** trước: server dev + bản Dev, thử đủ 6 việc trên máy thật.
7. Production: server trước, admin sau, rồi đăng app (giao thức 21 bắt cập nhật). Hỏi chủ game trước từng bước.

Khối lượng: khoảng 8 bảng DB, ~200 chỗ dựng bản ghi món trong code (`BagItem {`, `Grant {`, `MailItem {`, `Equipped {`),
mọi bản ghi món trong gói tin. Không kịp an toàn trước giờ mở game 27/12 8h; đề xuất làm xong, thử trên dev rồi lên sau
khi mở, chấp nhận một lần bắt cập nhật app.

## 9. Chủ game duyệt (25/12: cả 4 theo đề xuất)

1. Các bảng số mục 1 (hoặc "để vậy, sửa sau ở admin").
2. Shop Kim bán búa, Đá Tăng Sao: **khoá** như mọi dòng Shop Kim hiện nay (đề xuất), hay không khoá như đã chốt trước?
3. "Đúng hệ" của từng món: không cộng đá, không nhân sao (đề xuất)?
4. Lên sau giờ mở game 27/12 (bắt cập nhật app một lần), hay cố trước giờ mở?
