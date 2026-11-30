# Cửa sổ HUD của remake (games/)

Các cửa sổ mở từ HUD bản đồ (`games/Assets/Games/Runtime/UI/Screens/World/Hud/`), so với game 1.1.2 (vc9). Nhãn:
**[Đo-bin]** đọc từ binary (jadx hoặc `libgdx-flashds.so`), **[Đo-ảnh]** đo trên ảnh chụp máy, **[Suy luận]** chưa kiểm được.

## Cách đọc chữ và bố cục từ binary

- **Chữ của một lớp.** Chuỗi trong `libgdx-flashds.so` để nguyên UTF-8. Mỗi lớp có hàm `__ngen_register_methods` tạo các chuỗi
  nó dùng (NewStringUTF từ vùng chuỗi gốc `0x3a1b300`) rồi cất vào bảng riêng của lớp ở một chỉ số cố định (`str x0, [bảng, idx]`).
  Hàm khác đọc lại bằng `ldr x?, [bảng, idx]`. `scratchpad/hudart/strref.py` (gitignored) dựng chỉ mục:
  `strref.py index`, rồi `strref.py str "Bạn bè"` (lớp nào dùng chuỗi), `strref.py table '__ngen_com_g_e_sqbe_1034::'` (bảng
  chuỗi của lớp, kèm chỉ số). Ví dụ: `com.mh.ae.sqe.<clinit>` ghi mảng tab `f7404a[0..3]` = bảng chỉ số 16–19 =
  "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa".
- **Ảnh một lớp dùng.** Tên trường tĩnh của `com.mh.q.sqh` (ví dụ `dU`) nằm trong bảng chuỗi của lớp; đổi sang tên ảnh bằng
  `captures/cc1-2026-11-29/sqh-images.txt` (`dU=iap_card`).
- **Bố cục.** Hàm dựng Java còn nguyên ở nhiều lớp (Sổ danh hiệu, Tự động, các lớp con của `com.g.g.sqf`). Lớp chỉ có native thì
  dùng `native.py consts` để lấy hằng số; số thực (float) và lề 9 mảnh của skin (`com.g.sqe.a()`, 309 KB) chưa đọc được.
- **Thêm ảnh vào HudArt.asset.** `scratchpad/hudart/hudart-add.py KEY...` (thay script sinh đã mất), ví dụ
  `hudart-add.py unclassified/iap_card items/i210`.

Các cửa sổ nhóm A đã so với ảnh máy `captures/ui2-2026-11-30/` (p10–p18, chụp chiều 30/11) bằng `compare.py`. Số đo ảnh là
đơn vị stage (1080 px ÷ 500 = 2,16 px), sai số khoảng ±1. Đo bằng `scratchpad/hudart/scan.py` (chỗ màu đổi dọc một hàng hay cột)
và `scratchpad/hudart/ink.py` (màu chữ). Mock so ảnh: `captures/ui2-2026-11-30/mock2/`, ảnh chồng: `captures/ui2-2026-11-30/cmp/`.

## Khung chung (nhóm A)

`com.g.e.sqba(String tiêuĐề)` là lớp nền của Sổ danh hiệu, Tự động và Sứ quân [Đo-bin Java]. Gồm:
- nền `draw-bg-dlg-white` và viền góc `sqas` 36;
- tấm tiêu đề `sqiu(draw-title-bg, 240, 24)` kéo lên trên mép (`padTop(-topHeight - 14)`);
- bảng nội dung `f2599b`, rồi dòng trống 12 ở đáy;
- nút `btn-close` 36 × 36.

Nhiệm vụ (`sqir`) và Bạn bè (`sqbe`) tự dựng `Dialog`, nhưng dùng cùng các chuỗi skin [Đo-bin bảng chuỗi].

Remake: `HudWindows.Win(tên, tiêu đề, trái, trên, rộng, cao)` đặt khung đúng hộp ngoài đo trên ảnh. Trên ảnh [Đo-ảnh p18, p10]:
- **Thanh xanh:** cao 35,6 tính từ mép ngoài.
- **Tấm tiêu đề:** thấy rộng 231 (vẽ 235 × 35), lồi 4 trên mép.
- **Nút đóng:** 32–34, cách mép phải 2–37, mép trên 2–34.
- **Nội dung:** trong sqba lùi 20 hai bên, bắt đầu 44 dưới mép trên (Tự động: 460 rộng, chữ đầu ở y 58 với mép 13,9).
- **Vị trí:** khung không ở đúng giữa stage mà cao hơn giữa chừng 4.

Hộp ngoài từng cửa sổ (trái…phải × trên…dưới) [Đo-ảnh]:

| Cửa sổ | Khung |
|---|---|
| Tự động | 284,7…784,3 × 13,9…478,7 |
| Sổ danh hiệu | 208,3…861,6 × 5,6…487,5 |
| Nhiệm vụ | 232,9…833,8 × 61,6…427,6 |
| Bạn bè | 300,9…766,7 × 66,7…421,7 |
| Sứ quân | 274,1…792,6 × 12,5…476,5 |
| Nạp Lượng (khung gift_frame) | 33,8…1030,6 × 42,1…494,4 |

Màu chữ đo được [Đo-ảnh]:
- nhãn đậm, tên: `0c1c5a`;
- số liệu, cáo thị: `34405b`;
- dòng phụ: `727e95`.

## Nạp Lượng (com.g.g.sqag)

- **Mở từ:** nút Nạp trên HUD (`btn_topup`), Menu → Nạp Lượng (id 18, chỉ khi bật IAP), nút + cạnh Xu trong Bản thân.
  Remake: `HudWindows.TopUp()`, mock `hud-nap`.
- **Lớp:** `com.g.g.sqag` kế thừa `com.g.g.sqf`, cùng lớp nền với Phúc lợi: khung thiết kế 1000 × 590 thu theo màn [Đo-bin Java].
  Nạp **không có tab bên phải** [Đo-ảnh p16].
- **Khung** [Đo-ảnh p16]:
  - Khung kem `gift_frame` 33,8…1030,6 × 42,1…494,4.
  - Tấm tiêu đề **cam** `gift_title_orange` 372…703, vẽ đúng tỉ lệ ảnh (331 × 88), chữ trắng "Nạp Lượng".
  - Nút `gift_btn_close` 1011…1047 × 28…64.
- **Đầu cửa sổ** [Đo-ảnh p16]:
  - Nhãn vàng `gift_label_gold` 58…233 × 82…108 ghi "Lượng hiện có:" (đậm, nâu `5d2f16`), sau đó số Lượng và thỏi vàng `m-gold`.
  - Dòng "Lượng được gửi vào hộp thư sau khi thanh toán." căn phải tới 1010 (đậm 16, nâu đỏ `82331f`).
- **Thẻ** [Đo-ảnh p16]:
  - Máng `gift_trough` 60…1008 × 126…475.
  - 6 thẻ `iap_card` rộng 141,7, cao 329, bước 154,2 từ (77,8; 137,5).
  - Trên tấm thẻ là tên gói "Gói n" (`4b2c18`).
  - Hình `iap_pile_n` vẽ gần nguyên cỡ (136 × 116), tâm cách đỉnh thẻ 98,5.
  - Số Lượng và thỏi vàng, tâm y cách đỉnh thẻ 188.
  - Nút giá `btn_yellow` 122 × 43, cách đỉnh thẻ 270,5, chữ trắng viền tối ("20.000 đ").
- **Công thức `com.g.g.sqai`** [Đo-bin Java]: dải đầu 48, thẻ rộng `min(146, (W − 60) / 6)`, cao trong khoảng 272…360. Khoảng
  cách thật giữa hai thẻ là 12,5, không phải 8 [Đo-ảnh]. Remake dùng số đo; với hơn 6 gói thì thẻ hẹp lại [Suy luận].
- **Chưa thấy trên máy:** `iap_card_hot` với dải `iap_ribbon` "HOT", thẻ đã mua `iap_card_off` "Đã mua", nhãn `iap_bonus`
  "Tặng thêm n". Remake vẽ chúng ở chỗ ước lượng [Suy luận].
- **Chữ** [Đo-bin bảng chuỗi `sqag`]: "Nạp Lượng", "Lượng hiện có:", "Số dư:", "Tặng thêm ", "Chưa có giá", "Đã mua",
  "Đang xử lý", "Chờ duyệt", "Thử lại", "Đang tải danh sách gói...", "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.",
  "Chưa tải được giá từ cửa hàng.", "Lượng được gửi vào hộp thư sau khi thanh toán.",
  " giao dịch đang xử lý, Lượng sẽ về hộp thư.", "Nợ ", " Lượng vì đơn nạp bị hoàn tiền; …".
- **Gói server:** `s2c/1249` (`com.mh.iap.sqb.f7959a = 1249`) mang `bool mở; sqc[] gói; String ghi chú`. Mỗi gói `com.mh.iap.sqc`:
  `String sảnPhẩm, int lượng, int tặngThêm, String tên, String nhãn, int thứ tự, bool hot, bool đãMua` [Đo-bin Java; thứ tự byte:
  Suy luận].
- **Dữ liệu giả** `HudState.topUpPacks`: 6 gói như ảnh, Gói 1–6, 16 / 40 / 80 / 160 / 240 / 412 Lượng, giá 20.000–500.000 đ.
  Bấm thẻ không làm gì. Không bao giờ bấm mua trên máy thật.

## Tự động (com.g.b.sqa)

- **Mở từ:** nút "Tự động" của hàng sự kiện trên HUD. Remake: `HudWindows.Auto()`; mock `hud-auto` (so p18), `hud-auto-bottom`
  (cuộn xuống cuối, chưa có ảnh).
- **Bố cục** theo hàm dựng Java `com.g.b.sqa`, `sqp`, `sql`, `sqi` [Đo-bin]. Một cột rộng 460 (`f2356c`) trong ScrollPane, từ trên
  xuống (số trong ngoặc là padTop):
  - Hai dòng trạng thái (10, 2).
  - "Chọn quái đánh (bản đồ đang đứng):" (10), rồi danh sách cao 180 (4).
  - "Kỹ năng tự dùng khi đủ nội lực (chọn 1):" (8), rồi dải cao 70 (4), rồi dòng chú thích (2).
  - Ô tích "Dùng bình máu khi HP dưới", ô số 64 × 36, "%" (4).
  - "Thứ tự ưu tiên ăn quân:" (12), rồi khối `sqp`: lời dẫn, hàng quân, dòng trạng thái, nút "< Trước", "Sau >" (100 × 36),
    "Mặc định" (110 × 36), ô tích "Ưu tiên ăn hàng 4, 5 (được thêm lượt)" kèm lời chú (thụt 24), ô tích "HP thấp thì ưu tiên ăn tim".
  - "Chỉ tự dừng khi hết giờ tự động." (8).
  - "Nhặt rương, sửa đồ (miễn phí):" (12), rồi khối `sql`: lời chú, "Tự nhặt rương rơi trong tầm", "Tự sửa đồ hỏng sau trận", bảy
    ô sửa đồ 4 cột.
  - Nút "Bắt đầu" (`blue-bd-2-16`); đang chạy là "Dừng" (`btn-red-bd-16`).
- **Đo trên ảnh p18** [Đo-ảnh]:
  - **Cột và vùng cuộn:** cột bắt đầu ở (20, 44) trong khung; vùng cuộn cao 349 nên ảnh dừng ngay dưới dải kỹ năng.
  - **Chữ:** cao dòng 16, đậm, màu `0c1c5a`; remake vẽ chelthm đậm cỡ 14,5 cho khớp bề rộng.
  - **Danh sách quái:** 304,5…764 × 132…311.
  - **Khi map không có quái:** "Bản đồ này không có quái thường." nằm ở góc trên-trái danh sách (lùi 18,5, xuống 20), không căn giữa.
  - **Dải kỹ năng:** icon 41 bước 52, mỗi icon có **ô tích 17 bên dưới** (không có khung chọn).
  - **Nút "Bắt đầu":** 130 × 38 ở (184,8; 401,4).
- **Dòng trạng thái** [Đo-bin bảng chuỗi `com.mh.a.sqf` + Đo-ảnh]:
  - Dòng một: "Giờ tự động còn: " + `H:MM:SS` (ảnh: "0:00:00").
  - Dòng hai, một trong ba: "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", hoặc "Miễn phí hôm nay: a / b (đặt lại lúc 0:00)",
    hoặc "Đạt cấp n để dùng tự động.".
- **Chữ khác** [Đo-bin]: "Đã chọn: ", "Hãy chọn ít nhất một loại quái.", "Chưa học kỹ năng nào.",
  "Không dùng kỹ năng (chạm vào một kỹ năng để chọn).", ", cần … thành nội lực".
- **Thanh trạng thái trên HUD** (`com.g.b.sqj`, 320 × 52): "Đang tự động - còn ", "Tạm dừng - còn ", "Tiếp tục", "Dừng".
- **Tên** [Đo-bin]: ô sửa đồ (`com.mh.a.sqo.f6863c`, bit `1 << i`): Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền. Quân
  (`com.mh.a.sqs`): Thanh kiếm, Trái tim, Âm dương, Trái đào, Giọt nước, Ngôi sao, Thỏi vàng, ảnh `chess_piece_0…6` khung đầu.
- **Dữ liệu giả** `HudState.auto*`: 0 giờ, không có quái (M24), 7 kỹ năng Lôi đã học (`autoSkillIds` 2000–2004, 2006, 2007 như ảnh).
  Icon là ô `mã % 1000` của `skills/skill<mã / 1000>`.
- **Chưa có ảnh:** cách vẽ dòng quái khi map có quái, và mọi phần dưới dải kỹ năng [Suy luận].

## Sổ danh hiệu (com.g.r.sqa)

- **Mở từ:** Menu → Danh hiệu (id 14). Remake: `HudWindows.Titles()`, mock `hud-titles` (so p10).
- **Theo Java** [Đo-bin]: tab `com.g.t.sqfj` "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa"; danh sách trái và cột phải gồm đầu 72,
  khung chi tiết `com.g.r.sqk`, nút "Đeo" (`btn-yellow-bd-16`) / "Tháo" (`btn-red-bd-16`) 120 × 40; ảnh danh hiệu vẽ ×0,45
  (`com.g.r.sqm.f5075d`).
- **Đo trên ảnh p10** [Đo-ảnh]. Cỡ thật nhỏ hơn số trong Java (list 340, cột phải 308) vì nền ScrollPane lùi vào.
  - **Tab:** cao 29,5, ở y 42,7, rộng 106 / 128 / 107 / 106 (theo chữ), cách nhau 3,5, căn giữa khung.
  - **Danh sách:** `panel_list` (17,6; 81,9) 317,6 × 367,6.
  - **Dòng:** 260,6 × 55, bước 61,7, lùi 28,3 so với mép danh sách, xuống 16,9 so với đỉnh. Dòng đang chọn dùng `row_card_selected`
    (vàng), dòng khác `row_card_dim` (xám).
  - **Trong dòng:** icon 46 tối đi khi chưa có; tên đậm (`5f6b85` khi chưa có), dòng dưới "Chưa có" (`767c87`).
  - **Ảnh danh hiệu:** khung đầu của sheet `vfx/battle/<graphic>` (cỡ khung đọc từ `<graphic>.fx.bytes`, bản ghi đầu ở byte 12)
    vẽ ×0,45, tâm (490,2; 111,9). Ví dụ 9260: 262 × 118 → 118 × 53.
  - **Khung chi tiết:** `panel_list` (346,8; 150,4) 288 × 252,8. Trong đó: tên đậm căn giữa, trạng thái căn giữa, mô tả lấy từ
    bảng vật phẩm (`3d4964`, lùi 12), "Cách lấy: …" màu cam `d17b2e`.
  - Danh hiệu chưa có thì không có nút Đeo.
- **Chưa thấy trên ảnh:** chỗ nút "Đeo" / "Tháo" (dưới khung chi tiết, theo Java) và màu khi đã có hay sắp hết hạn
  (`1f8a3a`, `d06a10` trong bảng chuỗi) [Suy luận].
- **Chữ** [Đo-bin]: "Sổ danh hiệu", "Danh hiệu #" (khi không có tên), "Chưa có danh hiệu nào trong nhóm này.", "Cách lấy: ",
  "Đang tải...", "Chưa tải được Sổ danh hiệu.", "Máy chủ chưa phản hồi. Vui lòng thử lại!" (chờ 10 s).
  Thời hạn (`com.mh.ae.sqe`): "Vĩnh viễn", "Đã hết hạn", "Còn dưới 1 phút", "Còn … ngày … giờ … phút", "Đang đeo · ", "Chưa có".
- **Dữ liệu:** sổ `com.mh.ae.sqa(int đangĐeo, sqb[])`. Mỗi danh hiệu `com.mh.ae.sqb(int mãVậtPhẩm, int nhóm, bool đãCó, long hạn,
  String cáchLấy)`. Gói đọc: `com.g.r.sqi.a(sqm, int)`, opcode [Chưa rõ].
- **Tên, mô tả, icon, hình:** remake lấy ở `TitleEntry`, thiếu thì tra `ItemArt.Catalog`. Hình danh hiệu chỉ có trong HudArt cho
  9260–9264, 9276, 9288, 9289; muốn thêm thì chạy `hudart-add.py vfx/battle/<id>`.
- **Dữ liệu giả** `HudState.titles`: nhóm Chung như ảnh (427, 428, 429, 430, 723, 724, đều chưa có), nhóm Sứ quân / Châu có 658
  (đã có, còn 3 ngày).

## Nhiệm vụ (com.g.e.sqir)

- **Mở từ:** Menu → Nhiệm vụ (id 3). Remake: `HudWindows.Quests(tab)`; mock `hud-quests` (so p11), `hud-quests-side`.
- **Lớp:** `Dialog` riêng với `sqiu` "Nhiệm vụ", tab `com.g.t.sqfj` "Chính" / "Phụ", khung `inventory-detail` chứa `com.g.t.sqcn`
  [Đo-bin]. Hằng 420, 300 trong `sqir.a()` không phải cỡ màn ngang: nội dung thật rộng 560.
- **Đo trên ảnh p11** [Đo-ảnh]:
  - **Khung:** 232,9…833,8 × 61,6…427,6.
  - **Tab:** 114 × 30,6 ở (183,8 / 301,5; 47,8), căn giữa.
  - **Khung nội dung:** `panel_list` (21,1; 80,1) 560,5 × 266,3.
  - **Tên nhiệm vụ:** chữ thường cỡ 18, **đỏ** `fd0d0e`, căn giữa (tâm y 104).
  - **Các bước:** "- …" cỡ 16, lùi 33,8, tâm y 125,1 + 20 × n. Bước xong xám `c1c2c3`, bước đang làm xanh `309232` có "(n/m)", bước
    sau đen `0d0e0f`.
  - **Mô tả:** đen, ngay sau bước cuối, xuống dòng ở khoảng 520.
- **Tab Phụ:** "Chưa có thông tin nhiệm vụ." [Đo 11-panels.md + bảng chuỗi; chỗ căn: Suy luận].
- **Dữ liệu:** `s2c/39`, mở bảng không gửi gói. `HudState.quest*` có đúng các trường của gói. Dữ liệu giả là nhiệm vụ trong ảnh
  ("Chúa Tể Nguyệt Đàm", 5 bước).

## Bạn bè (com.g.e.sqbe)

- **Mở từ:** Menu → Bạn bè (id 6). Remake: `HudWindows.Friends()`, mock `hud-friends` (so p12).
- **Đo trên ảnh p12** [Đo-ảnh]:
  - **Khung:** 300,9…766,7 × 66,7…421,7.
  - **Danh sách:** `panel_list` (19,7; 47,3) 427,7 × 290.
  - **Không có nền dòng.**
  - **Mỗi bạn:** tên cỡ 18 màu `0e1e5c` lùi 22,2 (tâm y 24,3); dòng hai "Lv 140 - Đang online" xanh `2f9131` cỡ 16 (tâm y 46);
    chấm `online` 13 ở (389,5; 29,5).
- **Chữ dòng** (`com.g.a.sqc`) [Đo-bin]: "Lv " + cấp + " - Đang online" / " - Đang offline".
- **Chưa thấy trên ảnh** [Suy luận]: chiều cao dòng (60, theo `com.g.t.sqbn.f5474a`; ảnh chỉ có một bạn), màu dòng offline, chấm
  `stat8_offline`, popup khi chạm.
- **Chữ khác** [Đo-bin]: "Bạn bè", "Chưa có bạn bè.", "Chat với ", "Xóa", "Xóa ", " khỏi danh sách bạn bè?", "Hủy".
- **Popup:** `com.g.h.sqbe` dùng ảnh `popup_nub`, `popup_item_*`, `ic_action_*` [Đo-bin tên trường].
- **Dữ liệu:** `c2s/1196` → `s2c/1196` (`i32 n` + bản ghi `com.mh.sqfd(int id, String tên, int cấp, bool online)`) [thứ tự byte:
  Suy luận]. Dữ liệu giả: `HudState.friends` (NguoiChoiA/B/C). Xóa hỏi lại rồi chỉ xóa trên máy, không gửi gì.

## Sứ quân (com.g.p.sqi)

- **Mở từ:** Menu → Sứ quân (id 12). Remake: `HudWindows.Clan(tab)`.
- **Mock:** `hud-clan` (chưa vào sứ quân, chưa có ảnh), `hud-clan-member` (so p13), `hud-clan-activity` (p13-suquan-hoatdong),
  `hud-clan-members` (p13-suquan-thanhvien), `hud-clan-log` (p13-suquan-nhatky). Dữ liệu giả `HudWindows.DemoClan`, tên là chỗ giữ chỗ.
- **Khung:** 274,1…792,6 × 12,5…476,5; nội dung lùi 24,9, rộng 470,4 [Đo-ảnh p13].
- **Tab** của thành viên thường: **"Tổng quan", "Hoạt động", "Thành viên", "Nhật ký"**, 113,3 × 30,5, bước 118,2, từ (24,9; 50,3)
  [Đo-ảnh]. Tab "Đơn xin" không có ở tài khoản thành viên, nên có lẽ chỉ người có quyền mới thấy [Suy luận].
- **Tổng quan** [Đo-ảnh p13]:
  - Cờ lớn `sq_banner_n` 63 × 79 ở (28,5; 91,9).
  - Tên đậm 18 `0c1c5a`; "Cấp 3, 28 / 30 quân"; "Chủ soái: …" (`38445e`).
  - Bốn dòng chỉ số, tâm y 194,2 + 30 × n, mỗi dòng có icon 24 và nhãn 16,5 `192863`:
    - Thanh thế (`sq_icon_prestige`), có thanh `bar_prestige`;
    - Quân lương (`sq_icon_fund`), có thanh `hud_bar_exp`;
    - Quân công tuần (`sq_icon_merit`);
    - Duy trì / tuần (`m-xu`).
  - Thanh 150 × 14 ở x 188,7. Số căn phải tới 490: "12.692 / 9.500", "123.011 / 150.000", "30  (góp 0 / 50)", "15.000 Xu".
  - Ô cáo thị `row_card` (24,9; 309,5) 470,4 × 73,6, chữ căn giữa theo chiều dọc.
  - Nút **"Góp"** (vàng) và **"Rời"** (đỏ), 121 × 37,2, ở y 389,2.
- **Hoạt động** [Đo-ảnh]: cuộn từ y 90, gồm các thẻ `row_card` 470,4 × 58,2:
  - Tiễu phỉ (`sq_act_raid`) và Phỉ tướng (`sq_act_boss`), dòng phụ "Còn a / b lượt tuần này".
  - Tranh hùng 12 châu (`sq_tag_n`), dòng phụ "Công thành Chủ nhật 19:00 đến 21:00", nút "Xem" 87 × 31,5.
  - Thẻ "Chưa có lượt nào đang diễn ra" / "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).".
  - "Mục tiêu tuần", rồi mỗi mục tiêu: `sq_goal_n`, tên, "Bạn góp n", thanh 149,5 × 11, "Đã đạt" xanh `31934b`.
- **Thành viên** [Đo-ảnh]:
  - Đầu cột đậm 17: "Thành viên", "Cấp", "Chức", "Quân công".
  - Danh sách `panel_list` (20,3; 112,5) 479,5 × 264.
  - Dòng `row_card` 431,7 × 39, bước 46,1. Mỗi dòng: chấm online 14, mũ theo chức (Chủ soái `sq_role_4` vàng, Tinh binh `sq_role_1`
    đồng), tên đậm (Chủ soái `0c1c5a`, còn lại cam `d06b11`), cấp, chức, `sq_icon_merit` + số.
- **Nhật ký** [Đo-ảnh]:
  - Danh sách `panel_list` (20,3; 88,5) 479,5 × 339,7.
  - Dòng `row_card` 448 × 46,3, bước 52,8. Giờ "HH:mm dd/MM" xám 14, nội dung 16.
- **Chưa vào sứ quân** (`c2s/1265 00` → 16 byte 0) [Đo-bin bảng chuỗi; Suy luận chỗ đặt, chưa có ảnh]:
  - Ô "Tìm theo tên sứ quân" và nút "Tìm".
  - Mỗi dòng sứ quân: cờ, tên, "Cấp n, a / b quân", "Chủ soái: …", nút "Xin vào" (đã gửi đơn: "Huỷ đơn").
  - Dưới cùng: "<", "Trang n", ">", "12 châu", "Lập sứ quân".
- **Chưa thấy:** nút của Chủ soái ("Nâng cấp", "Cáo thị", "Giải tán", "Mời", "Đổi chức", "Nhường", "Trục xuất", "Duyệt", "Từ chối")
  [Đo-bin chuỗi, chưa vẽ].
- **Gói:** `c2s/1265` với lệnh 0 (sứ quân của mình) hoặc 1 + 6 byte (danh sách) → `s2c/1265`; từng trường [Chưa rõ]. Trường giả mới
  (thêm, không đổi trường cũ): `clanLeader`, `clanCapacity`, `clanPrestigeNext`, `clanFundMax`, `clanDonated`, `clanDonateMax`,
  `clanRaid*`, `clanBoss*`, `clanGoals`, `clanLogs`, `ClanMember.online`.

## Bản thân: thứ tự ảnh chờ ô trang bị

Đã kiểm ngày 30/11 trên `captures/ui1-2026-11-29/01-avatar.png`: so icon các món đang mặc với `data/icons` và `data/items.json`.

| Ô | Món đang mặc | Loại |
|---|---|---|
| Trái hàng 1 (trông như dây chuyền) | Vòng Anh Hùng (mã 130, icon 73) | 0 Nón |
| Phải hàng 2 (trông như mũ tím) | Nhẫn Quỷ (mã 366, icon 154) | 3 Nhẫn |
| Phải hàng 3 | Dây Chuyền Chữ Thập (mã 711, icon 311) | 9 Dây chuyền |

Thứ tự đúng là: trái Nón, Áo, Giày, Tóc, Huy hiệu; phải Vũ khí, Nhẫn, Dây chuyền, Cánh, Thú. Các ô trống thấy trên ảnh (tóc,
huy hiệu, cánh, thú) khớp ảnh chờ. Mã trong `HudSelfWindow.cs` (`EquipLeft = {0, 1, 8, 2, 3}`, `EquipRight = {4, 5, 9, 6, 7}`,
chỉ số ô của `equip_slot_placeholders`) đã đúng thứ tự này, nên không đổi mã. [Đo-ảnh + bảng vật phẩm] Chỉ còn ảnh chờ của các ô
đang có đồ là chưa thấy trên máy.

<!-- Nhóm B thêm các mục của mình (Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, Phúc lợi) bên dưới. -->

## Nhóm B: Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, các tab Phúc lợi

Làm ngày 30/11 trên game 1.1.2 (jadx `captures/apk-1.1.2-vc9/`, `lib/libgdx-flashds.so`). Có hai đợt:

1. **Đọc binary**, lúc điện thoại không chạy game. Chữ lấy từ bảng chuỗi riêng của từng lớp trong file `.so`: mỗi lớp native có một vùng chuỗi kết thúc bằng `special_clinit_<id>_…`, chuỗi đã gộp chung giữa các lớp nên có chữ nằm ở lớp khác. Cỡ lấy từ hằng Java và hằng float/int trong native.
2. **Ảnh máy** cùng ngày, `captures/ui2-2026-11-30/` (p04 Bảo Các, p06 Thế Giới, p07/p08-wel-* Phúc lợi, p15 Cộng đồng, p17 BXH, p20 Cẩm nang). Máy 2400 × 1080, **lỗ camera bên phải** ở các ảnh này, nên đơn vị stage = px × 500 / 1080 (không trừ 93 như ảnh UI1). Đo từng mép trên ảnh rồi chồng mock bằng `compare.py --crop 0,0,2307,1080`; mọi cửa sổ khớp mép trong khoảng ±2 đơn vị. Màu chữ lấy ở điểm tối nhất của vùng chữ.

Nhãn: **[Đo-bin]** đọc từ mã, **[Đo ảnh]** đo trên ảnh máy 30/11, **[Đo]** đo trên gói, **[Suy luận]** còn ước lượng.

Mã: `games/Assets/Games/Runtime/UI/Screens/World/Hud/HudWindowsB.cs` (Thế Giới, Cộng đồng, Bảo Các, BXH), `HudGuide.cs` (Cẩm nang), `HudWelfareB.cs` (tab Phúc lợi, hộp Nạp đầu), `HudStateB.cs` (dữ liệu theo hình gói). Mở bằng `WorldHud.Open`: `world`, `world-empty`, `chat-near`, `community`, `market`, `market-sell`, `market-selling`, `ranking`, `ranking-N`, `guide`, `guide-N`, `welfare-online`, `welfare-thanks`, `welfare-groupbuy`, `welfare-giftcode`, `welfare-firstcharge`, `firstcharge`. Mock: `hud-<tên>` (khối `// HUD group B` trong `UiMock.cs`, số liệu xếp theo các ảnh). Thêm hình vào `Resources/HudArt.asset` bằng `scratchpad/hud-b/hud-art-add.py KEY…`.

Toạ độ dưới đây là đơn vị stage. Với cửa sổ có khung sqba ("Khung" = hộp truyền cho `Dialog`), toạ độ phần tử tính từ góc trên-trái khung.

### Thế Giới: cửa sổ "Trò chuyện"

Menu id 5 → `com.g.e.sqkb` (chuỗi lớp 1261), hằng 720 × 436 [Đo-bin]. Menu mở ở tab Thế giới [Đo ảnh p06]; nút mở rộng của khung chat nhỏ mở ở tab Lân cận [Suy luận].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 157…911 × 14…477 (754 × 463), giữa màn | [Đo ảnh] |
| Tab | Chung, Lân cận, Thế giới, Sứ quân, Riêng, Hệ thống; 114 × 30, bước 117,8, từ (23,4; 46); hình kênh `ui/chat_ch_*` 18 bên trái chữ | [Đo ảnh] thứ tự, cỡ; [Đo-bin] chữ |
| Danh sách | `panel_list` xanh nhạt (deebf6) ở (17,8; 83), 718 × 280; rỗng: "Chưa có tin nhắn nào." đen 16, cao hơn tâm 10 | [Đo ảnh] |
| Ô ẩn chat | ô 19 ở (18,4; 375); "Ẩn chat thế giới trên màn chơi" đậm 0c1c5a 14,5 | [Đo ảnh] |
| Ô nhập | (17,8; 407) 620,6 × 38; gợi ý Thế giới "Chat thế giới mất N lượng / tin" (404041, 16), N = 1 trên ảnh | [Đo ảnh] |
| Gửi | `btn_blue` (648,4; 408) 87 × 37 | [Đo ảnh] |
| Gợi ý kênh khác | "Tab Chung chỉ để xem; chọn một kênh để chat", "Nhập để chat lân cận", "Nhập để chat sứ quân", "Chọn một tin riêng để trả lời", "Kênh Hệ thống chỉ để xem; chọn một kênh để chat" | [Đo-bin], chưa chụp |
| Màu tin | ảnh không có tin nào; remake dùng bản đậm của màu kênh khung chat nhỏ | [Suy luận] |
| Gói | nhận Lân cận `s2c/1174`, Thế giới `s2c/1205`, Riêng `s2c/1199`; gửi Thế giới chưa bắt (09-players-chat.md) | [Đo] |

Tên và chữ chat chèn ký tự rộng 0 sau `<` trước khi vào Text rich text (`NoTags`), nên tin server không thành thẻ được.

### Cộng đồng

Menu id 16 → `com.g.e.sqai extends sqba("Cộng đồng")`, lưới 3 cột, ô 124 [Đo-bin].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 305…763 × 147…347 (458 × 200), giữa màn | [Đo ảnh p15] |
| Ô | hình 63 × 63, tâm cột x 105 + 124·i, đỉnh 73,5; nhãn đậm 0c1c5a 14,5, tâm dưới đỉnh hình 74 | [Đo ảnh] |
| Link | `s2c/1271`: `u8 n; n × {u8 loại; i32 ?; string tên; string url}`; loại 1 Fanpage `icon_fb_page`, 2 Nhóm Facebook `icon_fb_group`, 3 Zalo `icon_zalo`, khác "Cộng đồng" `icon_social` | [Đo] byte, [Đo-bin] chữ/hình, [Đo ảnh] thứ tự |

### Bảo Các: cửa sổ "Chợ trời"

Menu id 17 mở "Chợ trời" `com.g.e.sqdi` (lớp 1104, rộng `f2913a` 560) [Đo ảnh p04, Đo-bin].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 89…978 × 22…472 (889 × 450) | [Đo ảnh] |
| Tab | Mua / Bán / Đang bán 114 × 31, bước 117,8, từ (19,4; 43,6); trên máy mỗi tab có hình (giỏ, túi, thẻ giá) | [Đo ảnh]; tên ảnh hình tab chưa tìm được |
| Hàng mục | chip `ui/x1/btn_yellow` (đang chọn) / `btn_gray` 116 × 25,6, bước 122, từ (20,5; 83,6), chữ trắng đậm viền | [Đo ảnh] |
| Danh sách | `panel_list` (19,4; 115,8) 853 × 228; vùng cuộn hụt 12 ở đáy; món 2 cột, thẻ `row_card` 396 × 66,7 ở x 36 / 441,6, bước 76 | [Đo ảnh] |
| Thẻ món | ô hình 47 ở (9,4; 9,4); tên 0c1c5a 17 ở x 63,9 tâm y 16; "Giá: N" ff0101 17 tâm y 36 + hình Xu 22; thời gian còn ("23h:51m:25s") fe7f01 17 canh phải x 387. Không có tên người bán | [Đo ảnh] |
| Trang | "Trang n/N" fe0505 17 tâm (444; 373); mũi tên vàng `unclassified/arrow` 22 × 25 ở x 502,7 (trang trước: lật ngang, ẩn ở trang 1) | [Đo ảnh]; [Đo-bin] tên `sqh.t` |
| Làm mới | `btn_blue` (733; 353,6) 137 × 39 | [Đo ảnh] |
| Tiền | 3 ô `box_money` 159,5 × 31 ở x 18 / 187,7 / 358, y 407,5; hình 23, số 020202 17 | [Đo ảnh] |
| Tab Bán, Đang bán | "Chọn vật phẩm trong hành trang để rao bán", "Bạn chưa ký gửi vật phẩm nào.", dòng `com.g.a.sqi` "Rút về", "Hết hạn, sẽ về hộp thư" | [Đo-bin]; bố cục [Suy luận], chưa chụp |
| Gói | mở: `c2s/116` → `s2c/116`; trang: `c2s/1192 (u8 0; i32 mục; i32 trang)` (14-npc.md) | [Đo CT1] |

Remake chỉ dựng UI: Mua, lật trang, Làm mới, Rút về đều báo "Chưa nối máy chủ".

### BXH: "Bảng xếp hạng"

`com.g.e.sqfr` (lớp 1145), dòng `com.g.a.sqj` (lớp 925) [Đo-bin].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Khung | 288…779 × 44…447 (491 × 403) | [Đo ảnh p17] |
| Tab | 114 × 30,5, bước 117,8, từ (19,4; 45); hàng tab rộng 453,6, cuộn ngang (7 tab) | [Đo ảnh] |
| Panel | `panel_list` (18,4; 77) 455 × 308,5 | [Đo ảnh] |
| Đầu bảng | đậm 0c1c5a 16, tâm y 101: "Hạng" tâm x 63,7, "Tên nhân vật" 212, cột số (tên cột của tab) 383,7 | [Đo ảnh] |
| Dòng | thẻ `row_card` trắng 405,6 × 38 ở x 33, bước 43,9 từ y 117 | [Đo ảnh] |
| Hạng | top 3: `rank_medal_1..3` 51 × 30,6 ở (5,6; 3,5), số trắng đè giữa; hạng khác: số đậm đen 22 | [Đo ảnh] |
| Tên | ở giữa cột, 0c1c5a 17; "Đạt lúc dd/MM/yyyy HH:mm" 808080 14 bên dưới | [Đo ảnh] |
| Số | 18, tâm x 350,7 trong dòng | [Đo ảnh] |
| Dòng của mình | (33; 328,8) 405,6 × 38, nền vàng `row_card_selected`; chưa có hạng: "Bạn chưa có tên trong bảng" 18 giữa | [Đo ảnh] |
| Gói | `c2s/1254 00` → tab + tab 0; đổi tab `c2s/1254 01 <tab>` (11-panels.md) | [Đo] |

Ảnh có thanh cuộn dọc bên phải danh sách. Remake chưa vẽ nó.

### Cẩm nang

`com.g.e.sqbw` (lớp 1048), danh sách `com.g.i.sqh`, nội dung `com.g.i.sqd`, dữ liệu `offline/cam-nang.json` (`com.g.i.sqa.f4317a`; bản CDN chép vào `Resources/CamNang.json`, 6 tab, 30 mục) [Đo-bin]. Bố cục Java: toàn màn, danh sách rộng min(330, 0,42 × (W − 24)), nội dung rộng W − 24 − 330 − 8, cách nhau 8. Ảnh p20 khớp: panel trái 12…342, panel phải 351…1056, cả hai từ y 86 tới y 485 [Đo-bin + Đo ảnh].

| Phần | Giá trị | Nguồn |
|---|---|---|
| Nền | `ui/bg_fullscreen` phủ màn | [Đo ảnh] |
| Tiêu đề | tấm 234 × 34 ở y 3, giữa màn; nút đóng 32 ở (1017, 21), không sát góc | [Đo ảnh] |
| Tab | 113 × 29, bước 118, cả hàng giữa màn, y 44,4 | [Đo ảnh] |
| Dòng mục | thẻ `row_card` 268 × 44,4 cách mép panel 31, bước 52 từ y +23; đang chọn `row_card_selected` (vàng); icon 30 ở x 10,7, chữ đậm 0c1c5a 16 ở x 52,3 | [Đo ảnh] |
| Nội dung | tiêu đề đậm 0c1c5a 22,5 ở x 27, tâm y 32,7; đường kẻ cbab74 rộng W − 54 ở y 56 với hình thoi e8bb5f giữa | [Đo ảnh] |
| Chữ | 3e3e3e 17, bước dòng ~26; phần `**…**` cam đậm c45d13; dòng "- **X:** …" in cam cả "- X:"; dòng xuống không thụt; ngắt ở bề rộng W − 46 | [Đo ảnh] |
| Lưới icon | luôn 4 cột chia đều bề rộng; icon 40; nhãn đậm 0c1c5a 14 dưới đỉnh icon 39; bước hàng 72 | [Đo ảnh] |
| Hình mã icon | `art:x` → `unclassified/x`, `chess:n` → khung đầu `chess_piece_n`, `element:n` → ô n của `elementsicon`, `skill:n` → `battle_skill` | [Đo ảnh] cho `chess:` và `art:`; còn lại [Suy luận] |

Remake đặt bố cục theo màn 1068 × 500, thu nhỏ đều khi màn hẹp hơn [Suy luận]. Không gửi gói. Đổi tab giữ được dòng tô vàng: `Clear` tách con khỏi cha trước khi Destroy.

### Phúc lợi: các tab ngoài Điểm danh

Khung chung `com.g.g.sqc` (lớp 1291) dựng mảng tab `sqab`: 0 Online `sqv`, 1 Tri ân `sqae`, 2 Mua chung `sqs`, 3 Điểm danh `sql`, 4 Giftcode `sqn`, 5 Nạp đầu = `null` [Đo-bin]. **Tab Nạp đầu mở hộp riêng** `com.g.g.sqb` "Quà Nạp Đầu", không có cột tab [Đo ảnh p08-wel-napdau].

Toạ độ trong bảng là toạ độ của trang Phúc lợi (= stage − (18, 9)).

**Tấm tiêu đề** đo lại ở p07, dùng chung cho mọi tab: ảnh 600 × 160 vẽ giãn 352,4 × 77,8 ở stage (304,7; 5,1). Dải tím nằm ở 14,8…53,7, chữ ở giữa dải [Đo ảnh]. Bản trước vẽ 327,7 × 57,7, lệch. Ảnh tấm: Online `gift_title_orange`, Nạp đầu `gift_title_red`, các tab khác `gift_title_plum`. Tiêu đề: "Quà Online", "Quà Tri Ân", "Quà Mua Chung", "Điểm Danh", "Giftcode", "Quà Nạp Đầu" [Đo ảnh].

**Phần tử chung** [Đo ảnh]:

- Trang cuộn dọc ở (0, 46, 922, 428).
- Hàng đầu mỗi phần: nhãn `gift_label_gold` hay `gift_label_plum` 161 × 30 ở x 26,4; chữ tiến độ 82331f đậm 16 ở x 203; nút "Nhận quà" 140,5 × 35 ở x 762,6.
- Nút "Nhận quà" vẽ tối 50 % khi không còn mốc nhận được: nâu = `btn_red` × 0,5, tím = `btn_plum` × 0,5.
- Máng `gift_trough` 889 rộng ở x 19,8, hàng thẻ cuộn ngang.
- Thẻ mốc: `gift_card_done` (đã nhận, có dấu tích), `gift_card_on`, `gift_card_off`, `gift_card_lock` (gói chưa mở). Nhãn thẻ nâu đậm 17 ở 12 % chiều cao.
- Ô quà 47 cách nhau 52, hai ô một hàng; ô tối khi thẻ đã nhận hay bị khoá. Ổ khoá `lock2` ở góc trên-trái. Luôn ghi số lượng ở góc dưới-phải, kể cả "1"; ≥ 10.000 viết "10K", ≥ 1.000.000 viết "1.5M".

| Tab | Bố cục [Đo ảnh] | Chữ | Gói |
|---|---|---|---|
| Online (`sqv`) | "Quà thăng cấp:" nhãn vàng, "Cấp hiện tại: N", nút đỏ, thẻ 141 × 196 bước 150, nhãn "Lv.N", ô quà ở y +89. "Quà online:" nhãn tím, "Hôm nay đã online N phút", nút tím, thẻ 124 × 172 bước 134, nhãn "N'". Hàng cuộn tới thẻ đầu chưa nhận; hết thì cuộn tới cuối (ảnh: cuộn sát phải, thẻ đầu bị che) [quy tắc Suy luận] | [Đo-bin sqv] | `LEVEL_UP` (65), `ONLINE_DAILY` (21); Nhận quà `c2s/1233 i64 sự kiện` |
| Tri ân (`sqae`) | "Quà nạp:" và "Quà tiêu:" đều nhãn vàng, nút đỏ; "Đã nạp N" / "Đã tiêu N" + thỏi vàng; "Chưa đạt mốc" 96291f khi chưa đủ mốc nạp nào. Thẻ 126,7 × 174,4 bước 134, nhãn "N [thỏi vàng]", ô quà ở y +75. Hộp xám 87 % × 40 dưới quà, chữ trắng đậm hai dòng ("+10% EXP / +5% Xu khóa") | [Đo-bin sqae]; "Chưa đạt mốc" [Đo ảnh] | `RECHARGE_TOTAL`, `SPEND_TOTAL`; dòng thêm vào `Milestone.note` |
| Mua chung (`sqs`) | "Mở bán đến hết ngày dd-MM-yyyy" 5d2f17 đậm 16 bên trái; "Càng nhiều người mua, quà càng nhiều." 82331f 14 bên phải. Huy hiệu `gift_medal` 60 và thanh `gift_bar_track`/`gift_bar_fill` 583 × 24 ghi "n/N" (N = mốc lớn nhất). Mỗi gói: nhãn vàng "Tên:", máng có thẻ gói `gift_pack_gold` 164 × 157 (tên, 2 ô quà, nút vàng "Mở khoá"/"Mua thêm") rồi thẻ mốc 129 × 176,7 bước 136, nhãn số người mua; khối mỗi gói cao 249 | [Đo-bin sqs] | `com.mh.m.sqe` (chưa bắt gói); quà thẻ gói vào `GroupPack.rewards` |
| Giftcode (`sqn`) | Máng trái 378 × 393, có vé `gift_ic_ma_qua` 64, "Nhập mã quà tặng của bạn:" 5c2e16 đậm 18, ô `gift_input` 330,6 × 54 (gợi ý 826450 16), hai dòng "Lưu ý…" 82321e đậm 14, "Phần thưởng…" 826450 14, nút vàng "Xác nhận" 140,5 × 34. Máng phải 497 × 393, có nhãn vàng "Danh sách mã quà" và dòng `gift_row_dim` 472 × 72; mã đã nhập ghi xám 96877d, "Đã nhập" bên phải | [Đo-bin sqn] | `c2s/1278 u8 0` lúc mở Phúc lợi [Suy luận: danh sách mã] |
| Nạp đầu (`sqb`, hộp riêng) | khung `gift_frame` 996 × 450 ở (36, 44); nút đóng (1012, 28); mỗi mốc một cột `gift_column_red` 245,6 × 359, bước 290 từ x 121; nhãn `gift_price_tab` 188 × 43 ("20K", 5d2901 đậm 20); ô quà quanh giữa cột; nút vàng "Nạp" 140,5 × 34 | "Quà Nạp Đầu", "Nạp" [Đo-bin] | `FIRST_CHARGE` |

G1 (01/11) đo được khoá 5 phút sau 10 lần nhập sai, khác dòng "quá 5 lần… 24h" của cửa sổ. Không nút nào gửi gói: Nhận quà, Mở khoá, Xác nhận, Nạp chỉ báo trên máy.

**Trường mới trong `HudState`** (chỉ thêm, không đổi tên trường cũ):

- `Milestone.note`;
- `GroupPack.rewards`;
- `worldChatPrice` mặc định 1 (theo ảnh).

### Còn thiếu (nhóm B)

- Hình tab của Chợ trời (giỏ, túi, thẻ giá): chưa tìm ra tên ảnh.
- Thanh cuộn dọc của BXH và Chợ trời.
- Bố cục tab Bán và Đang bán của Chợ trời: chưa chụp.
- Màu chữ tin chat: ảnh không có tin nào.
- Quy tắc cuộn hàng thẻ Phúc lợi: mới thấy một trường hợp (hết thẻ chưa nhận thì cuộn tới cuối).
- Hình vật phẩm: remake chỉ thêm vào HudArt các hình `items/i<n>` mà dữ liệu giả dùng; cần nạp hình theo mã cho mọi món.
- Tab Điểm danh (của nhóm trước): các ô quà trên ảnh p07 có hình và số lượng, nhưng remake còn để ô trống.

<a id="dữ-liệu-giả"></a>

## Dữ liệu giả (client chạy không có server)

Khi chưa nối server, client vẫn có đủ dữ liệu để xem mọi cửa sổ với **đồ thật của game**. Chạy cả trong game thật (Play, bản build), không chỉ trong UiMock.

| Phần | Ở đâu |
|---|---|
| Bảng vật phẩm | `Resources/ItemCatalog.txt`: 731 món của `data/items.json` (bảng `it1` bản 32: mã, loại, icon, hình trên người, cấp mặc, giới tính, xếp chồng, độ bền tối đa, tên, mô tả) và 31 mẫu chỉ số `it0` ("# phòng thủ"). Đọc bằng `Games.Core.Items.ItemCatalog` |
| Hình vật phẩm | `Resources/ItemArt.asset`: hình `GameAssets/items/i<N>.png` theo số icon (341 hình), tra bằng `ItemArt.Icon(n)`, `ItemArt.ForItem(mã)`. `Hu.Img` tự lấy khoá `items/i<N>` từ đây khi HudArt không có, nên mọi cửa sổ (Sổ danh hiệu, Chợ trời, Phúc lợi…) hiện đủ hình |
| Sinh lại hai file trên | `npm run export:items` (`src/cli/export-item-art.ts`) sau khi `data/items.json` hay bộ icon đổi |
| Bản ghi vật phẩm | `ItemStack`: mã, số lượng, độ bền, hệ, cường hoá (`field0`), khoá (`field1`), phẩm chất (`field4`), dòng chỉ số, như bản ghi `s2c/9`, `s2c/1187` ([12](events/12-skills-items.md#bản-ghi-vật-phẩm)) |
| Số liệu giả | `Runtime/App/MockWorld.cs`: `MockWorld.Fill(HudState, CharacterRecord)`, gọi trong `WorldScreen.Open` một lần cho mỗi HudState |
| Trường mới của HudState, cách vẽ | `Hud/HudMock.cs`: `bagItems` (ô túi), `equipped` (10 ô Bản thân), `mailExtras` (nội dung, quà của thư); ô vật phẩm, bảng chi tiết, phần chi tiết thư |

Nội dung giả:
- Nhân vật được nâng lên **cấp 55** (đủ mặc đồ cấp 51), thẻ sứ quân "SuQuanA". Mặc bộ Anh Hùng theo giới tính (Vòng Anh Hùng, Giáp/Áo Anh Hùng, Kiếm Anh Hùng +6, Nhẫn Quỷ, Giày Anh Hùng, Dây Chuyền Chữ Thập, Cánh Quỷ, Thú cưng Chồn nhỏ), như nhân vật trong ảnh 01. Nón, áo, vũ khí đổi luôn tấm đồ của `CharacterRecord` (`hat`, `clothing`, `weapon` = `graphic` trong bảng vật phẩm; `weaponLevel`, `weaponElement` theo vũ khí), nên nhân vật trên bản đồ mặc đúng đồ.
- Túi 42 ô mở (8 ô khoá như ảnh 01), 36 món: bình, búa, đá cấp 5–9, trứng, bùa, nguyên liệu bậc 2, linh châu, rương, đồ chưa mặc (có một món hỏng, một món cấp 101 chưa mặc được), cánh, thú cưng. Game chỉ có một lưới túi, không có tab.
- Nhiệm vụ chính 7 "Quét Sạch Sơn Trại" (`data/quests.json`), đang ở bước diệt Chỉ Huy Sơn Tặc 1/4; tab Phụ là nhiệm vụ hằng ngày.
- Hòm thư 5 thư, 3 thư có quà (Xu khóa, đá, Tăng Kinh Nghiệm, nón, bình, danh hiệu). Chạm thư hiện nội dung và quà; **Nhận**/**Nhận hết** đưa quà vào túi (Xu khóa vào ví).
- Chợ trời (vũ khí cấp 51/101 đủ ba phẩm chất), Sổ danh hiệu (10 danh hiệu thật), Phúc lợi, BXH (tên `NguoiChoiA`… là tên giữ chỗ), vài dòng chat.

**Bảng chi tiết vật phẩm** (chạm một ô trong Bản thân hay quà trong thư). Nội dung theo popup đã thấy trên máy ngày 31/10 ([12](events/12-skills-items.md#hiển-thị-vật-phẩm)): hình, biểu tượng hệ, tên +N màu theo phẩm chất (Hiếm xanh lá, Quý xanh dương, Sử Thi tím; mã màu là Suy luận), "Phẩm chất: …", loại và yêu cầu cấp (đỏ khi chưa đủ cấp), độ bền (đỏ khi 0, kèm "Cần 1 búa để sửa chữa"), dòng chỉ số theo mẫu `it0`, "Bộ cùng hệ (n/4)" tính trên nón, áo, vũ khí, nhẫn (bốn ô nào: Suy luận), số lượng, mô tả của vật phẩm thường. Nút: đồ đang mặc **Cởi ra**, **Sửa chữa** (tốn 1 Búa Sửa Chữa); đồ trong túi **Trang bị**, **Vứt bỏ** (hỏi lại); bình, Tăng Kinh Nghiệm, trứng **Sử dụng**. Nút **Sắp xếp** dồn túi. Mọi nút chỉ đổi dữ liệu trên máy. Khung, cỡ, chỗ đặt của bảng là Suy luận: chưa đọc lớp popup trong `.so` (`com.mh.s.sqm` chỉ giữ chuỗi "Phẩm chất: " và bảng màu phẩm chất trong code native).

Chưa có: cánh và thú cưng không vẽ trên người (CharacterRig chưa có lớp cánh); mã nhân vật không có trong gói server của bản làm lại.

UiMock: kịch bản `mock-world`, `mock-world-male`, `mock-self`, `mock-item`, `mock-item-worn`, `mock-item-potion`, `mock-equip` (mặc ba món từ túi rồi về bản đồ), `mock-mail`, `mock-self-stats`, `mock-quests`, `mock-titles`, `mock-market`, `mock-welfare`, `mock-ranking` (khối `// ===== MOCK DATA` trong UiMock.cs). Các kịch bản khác của UiMock tắt dữ liệu giả (`MockWorld.Enabled = false`) để giữ số so ảnh của mình.
