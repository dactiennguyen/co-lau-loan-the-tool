# Luyện Ngục

Luyện Ngục 1–6 (M18–M23) là nơi luyện cấp: đánh quái ở đó cần Nhẫn Luyện Ngục, được gấp đôi EXP. Tầng 5, 6 là của bản làm
lại (12/12, [project đặt, chủ game chọn]): game gốc có bản đồ M22, M23 nhưng không có quái, không có nhẫn tầng 5, 6
([Tầng 5, 6](#tầng-5-6)). Code:
`crates/core/src/luyen_nguc/`. Số đo của game gốc: [19-luyen-nguc](../../../docs/app/events/19-luyen-nguc.md),
[06-map-mobs](../../../docs/app/events/06-map-mobs.md) (HB1, 02/12).

## Tầng và nhẫn

| Bản đồ | Tầng | Nhẫn đánh được |
|---|---|---|
| M18 Luyện Ngục 1 | 1 | 375, 402, 405, 408, 748, 749 |
| M19 Luyện Ngục 2 | 2 | 402, 405, 408, 748, 749 |
| M20 Luyện Ngục 3 | 3 | 405, 408, 748, 749 |
| M21 Luyện Ngục 4 | 4 | 408, 748, 749 |
| M22 Luyện Ngục 5 | 5 | 748, 749 |
| M23 Luyện Ngục 6 | 6 | 749 |

Nhẫn tầng N là phần tử thứ N của `smith.ring_tiers` (375 Tầng 1, 402 Tầng 2, 405 Tầng 3, 408 Tầng 4, 748 Tầng 5, 749 Tầng 6, như Ghép Nhẫn
Luyện Ngục, [smith.md](smith.md)). Nhẫn tầng cao dùng được ở tầng thấp, như mô tả món của game gốc [Bảng 29].
Cổng Luyện Ngục (M15) và Hang Bạch Hổ (M24) không cần nhẫn.

### Icon nhẫn theo tầng

Game gốc vẽ cả 4 nhẫn bằng cùng icon 157 (nhẫn đầu lâu tím) [Bảng 29]. Bản làm lại [project đặt, chủ game chọn]: giữ
dáng nhẫn, mỗi tầng một màu, không ghi số. Icon mới đổi màu dải nhẫn từ i157 bằng
`design/ring-ln/recolor.py` (i157 không sửa); số icon chỉ thêm mới, không ghi đè.

| Tầng | Món | Icon | Màu |
|---|---|---|---|
| 1 | 375 | 157 (ảnh gốc) | tím |
| 2 | 402 | 401 | xanh lam |
| 3 | 405 | 402 | đỏ |
| 4 | 408 | 403 | vàng kim |
| 5 | 748 | 404 | bạc |
| 6 | 749 | 405 | đen ánh đỏ |

Tầng mới: thêm một dòng vào `TIERS` của script, lấy số icon trống kế tiếp, đặt `icon` của món trong `data/items.json`,
chạy `npm run export:items` (client) và tạo `data/icons/i<icon>.webp` (admin). Chỉ client đổi; server không gửi số icon.

## Vào tầng

Đi tới tầng N (qua cổng của M15 hay Bản đồ thế giới) mà **không đeo** nhẫn tầng ≥ N còn độ bền thì server gửi Notice
"**Cần đeo Nhẫn Luyện Ngục N trở lên còn độ bền để đánh quái ở đây**" ngay sau gói Map. Vẫn vào được, đi lại được.

Game gốc lúc vào gửi "Cần Nhẫn Luyện Ngục N trở lên còn độ bền, không thì vào trận là thua ngay" (LN1, HB1) [Đo]. Bản
làm lại không cho vào trận khi thiếu nhẫn (mục dưới), nên dùng câu lúc thách đấu của game gốc cho cả lúc vào.
Đeo đủ nhẫn thì không báo [project đặt]: game gốc chưa đo lúc có nhẫn.

## Đánh quái

Thách đấu quái đứng ở tầng N (gói Challenge, cả khi Tự động) mà không đeo nhẫn tầng ≥ N còn độ bền (độ bền 0 là hỏng)
thì **bị chặn**: Notice "Cần đeo Nhẫn Luyện Ngục N trở lên còn độ bền để đánh quái ở đây", không mở trận, không mất gì.

Game gốc gửi đúng câu này rồi **mở trận và thua ngay ở nước 0** (quái đánh đúng bằng HP, không trừ EXP; HB1 26 trận ở
cả bốn tầng) [Đo]. Người dùng chọn chặn thay vì thua ngay (04/12).

Có nhẫn thì vào **trận tính giờ** như Bạch Hổ ([battle.md](battle.md#trận-tính-giờ)): mình đi liên tục, quái không đổi
viên mà cứ 25–31 s đánh một đòn bằng một nước 3 kiếm của nó (người dùng 04/12; trận thua ngay của HB1 cũng đến bằng
`s2c/21`, gói đòn theo giờ). Mỗi người một con, không máu chung, không quà theo sát thương: thắng thì thưởng như quái
thường (EXP x2, mục dưới). Quái ở `s2c/43`, thách đấu bằng `c2s/15` như quái thường, cả Ngưu Ma Thống Lĩnh (cấp 150, một
con ở M21) [Đo HB1].

## Độ bền nhẫn

Nhẫn Luyện Ngục mất **đúng 1 độ bền mỗi trận** (thắng, thua, bỏ chạy, ở bất cứ đâu), không mất thêm theo lượt của
quái như món khác ([items.md](items.md#độ-bền)) [project đặt: người dùng 04/12, game gốc chưa đo]. Độ bền tối đa 60, 80,
120, 150, 180, 210 (Tầng 1–6), không sửa được (búa 0). Về 0 thì Notice "X đã hỏng", không cộng sinh lực, không đánh được ở
Luyện Ngục nữa.

## EXP

Thắng quái đứng ở M18–M23: EXP nhân `exp_percent`% (mặc định **200**, x2 so với quái ngoài; người dùng 04/12)
[project đặt]. Nhân trên EXP của trận (EXP gốc theo chênh cấp, sao, giọt), trước % của thú cưng, x2 của Tăng Kinh
Nghiệm và sự kiện của server ([battle.md](battle.md#thắng)). Trận với quái của NPC không tính.

<a id="xu"></a>

## Xu

Thắng quái đứng ở M18–M23: Xu của trận (Xu gốc của quái) và điểm [thanh vàng](gold-bar.md) của trận (thỏi vàng ăn được ×
`points_per_gold`) cùng nhân `xu_percent`% (mặc định **100**, như quái ngoài; chủ game 08/12, [project đặt]); Xu làm tròn
xuống, điểm thanh vàng làm tròn gần nhất (điểm nhỏ: tròn xuống thì 1 thỏi ở 40% thành 0). Tính theo bản đồ của chỗ đứng như EXP. Trước khi có thanh vàng, thỏi vàng trả Xu và % này nhân vào Xu đó.

<a id="đồ-rơi"></a>

## Đồ rơi

Đồ riêng của từng con (`drops` của `[[mob]]`) rơi như quái ngoài. Bảng rơi theo cấp của quái Luyện Ngục là bảng riêng
([dưới đây](#bảng-rơi-riêng)), không phải `[[drop_band]]`: tỉ lệ ra mỗi dòng (bảng kiểu rương: tỉ lệ ra mỗi rương, phần các nhóm giữ nguyên trừ rương có cả nhóm Xu khóa và nhóm khác khi có sự kiện, [drops.md](drops.md#rương-rơi))
nhân `band_drop_percent`% (mặc định **100**), sau % sự kiện, không quá 100 %; **0** là không bốc
bảng cấp, quái chỉ rơi đồ riêng (chủ game 08/12, [project đặt]). Bốc đồ chỉ biết loại quái nên "quái Luyện Ngục" là quái
có chỗ đứng ở một tầng (`luyen_nguc::floor_mob`); 19 loại quái Luyện Ngục không đứng ở bản đồ nào khác. Xem trước đồ rơi
của trang quản trị (`ground::expect`) tính cùng luật.

<a id="bảng-rơi-riêng"></a>

### Bảng rơi riêng

`drop_bands` của `[luyen_nguc]` là bảng rơi theo cấp riêng của quái Luyện Ngục, cùng dạng và cùng phép kiểm với
`[[drop_band]]` ([drops.md](drops.md#cấu-hình), kiểu rương hay kiểu dòng cũ). Hai bảng **tách hẳn** (chủ game 10/12,
[project đặt]): quái Luyện Ngục chỉ bốc bảng này (`ground::band_of`), không bao giờ bốc `[[drop_band]]`; quái ngoài không
bốc bảng này; sửa bảng nào chỉ đổi quái bên đó. Trang quản trị không có nút chép bảng chung sang.

- **world.toml có sẵn bảng** (10/12): mỗi tầng một nhóm cấp, phủ kín 1–250, mỗi nhóm Rương đồ + Rương tiền:

  | Nhóm cấp | Tầng, quái | Rương đồ 85% | Rương tiền 50% |
  |---|---|---|---|
  | 1–59 | 1: cấp 30–50 | Đá cấp 3–4, Trang bị cấp 21, Nguyên liệu Bậc 1 ×3–8, Linh Châu, Bùa bảo vệ sơ cấp, Trứng Gà, Trứng Linh Điểu, Bình Huyết Linh | Xu khóa 550–850 |
  | 60–89 | 2: cấp 60–80 | Đá cấp 4–5, Trang bị cấp 51, Nguyên liệu Bậc 2 ×3–8, Linh Châu, Bùa sơ/trung cấp, Chuyển hoá sơ cấp, trứng, bình | Xu khóa 1000–1300 |
  | 90–119 | 3: cấp 90–110 | Đá cấp 5–6, Trang bị cấp 51, Nguyên liệu Bậc 3 ×3–8, Linh Châu, Bùa trung/cao cấp, Chuyển hoá sơ/trung cấp, Lam Thiết Bảo Rương, trứng, bình | Xu khóa 1400–1800 |
  | 120–250 | 4: cấp 120–150 | Đá cấp 6–7, Trang bị cấp 101, Nguyên liệu Bậc 3 ×3–8, Linh Châu, Bùa cao/siêu cấp, Chuyển hoá trung/cao cấp, Lam Thiết / Tử Kim Bảo Rương, trứng, bình | Xu khóa 1800–2400 |

  So với bảng chung cùng cấp: Rương đồ ra nhiều hơn (85% so với ~77%), đá cao hơn một bậc, nguyên liệu ×3–8 thay ×2–6,
  thêm Linh Châu, Bùa bảo vệ, Chuyển hoá, Bảo rương; Rương tiền 50% so với 40%, Xu khóa ~1,5 lần. Phần (weight) từng nhóm
  ghi trong world.toml.
- **Bản sửa đã lưu không có bảng** (lưu trước khi có bảng này trong world.toml, hay admin xoá hết nhóm rồi lưu): server
  chạy bảng của world.toml (`tuning::pinned::luyen_nguc_applied`), không báo `locked`. Bảng rỗng không bao giờ có nghĩa
  "dùng bảng chung"; muốn quái Luyện Ngục không rơi đồ theo cấp thì đặt `band_drop_percent` 0.
- Cấp của quái không nằm trong bậc nào của bảng riêng thì không bốc bảng cấp (như một khoảng cấp trống của
  `[[drop_band]]`); lưu như vậy thì server trả cảnh báo (`luyen_nguc::warnings`), không chặn.
- `band_drop_percent` và % sự kiện vẫn nhân tỉ lệ của bảng riêng; quyền lợi giữ châu "Đá rơi" cũng vậy.
- Đồ riêng của từng con (`drops` của `[[mob]]`) rơi thêm, không đổi.
- Câu báo lỗi mang tên bảng: `luyen_nguc.drop_bands 30–40: ...`.

**Hạ server về bản trước 10/12:** bản cũ đọc được `[[luyen_nguc.drop_bands]]` kiểu rương của world.toml mới (bảng riêng
có từ 09/12, rương từ 09/12). Nhưng bản cũ coi bảng rỗng là "dùng bảng chung", nên một bản sửa `luyen_nguc` đã lưu mà
không có bảng sẽ cho quái Luyện Ngục rơi theo bảng chung.

Test: `own_drop_bands_replace_the_level_band_for_floor_mobs_only`.

<a id="chỉ-số-quái"></a>

## Chỉ số quái

**Khác game gốc, chủ game đặt** [project đặt]: Máu, Tấn công, P.Thủ của 19 quái Luyện Ngục lấy theo quái thường ngoài
Luyện Ngục cùng tầm cấp, không theo số đo của game gốc (game gốc chỉ đo được Máu, hai chỉ số kia từng là số ước theo cấp).

Cách tính, cho quái Luyện Ngục cấp `L`: lấy mọi quái thường ngoài Luyện Ngục của world.toml (có chỗ đứng, không phải boss,
không `drop_one`, không phải quái của Sứ quân) có cấp `l` trong `L − 5 … L + 5`; mỗi chỉ số là trung bình của
`chỉ số × L / l`, làm tròn. Số tính một lần trên world.toml lúc đặt và ghi thẳng vào `[[mob]]` (bảng `REMAKE_STATS` của
`tools/world-from-data.py`), không tự đổi khi quái ngoài đổi.

| Mã | Quái | Cấp | Trước (Máu / Tấn công / P.Thủ) | Đang dùng | Số quái ngoài lấy trung bình |
|---|---|---|---|---|---|
| 259 | Ma Binh Nhất Cấp | 30 | 786 / 84 / 32 | **627 / 80 / 25** | 4 |
| 260 | Ma Binh Nhị Cấp | 40 | 820 / 126 / 37 | **870 / 132 / 28** | 3 |
| 261 | Ma Tướng Nhất Cấp | 50 | 1030 / 172 / 42 | **1263 / 168 / 49** | 5 |
| 262 | Ma Binh Tam Cấp | 60 | 1802 / 222 / 46 | **1436 / 248 / 55** | 6 |
| 263 | Ma Binh Tứ Cấp | 70 | 1615 / 275 / 50 | **1712 / 315 / 54** | 7 |
| 264 | Ma Tướng Nhị Cấp | 80 | 1686 / 331 / 54 | **1840 / 401 / 52** | 7 |
| 265 | Ác Ma Nhất Cấp | 90 | 2022 / 391 / 57 | **1956 / 426 / 53** | 7 |
| 266 | Ác Ma Nhị Cấp | 100 | 2164 / 452 / 60 | **2346 / 390 / 61** | 6 |
| 267 | Hỏa Hồng Trư | 110 | 3169 / 517 / 63 | **2608 / 673 / 54** | 3 |
| 268 | Ác Ma Tam Cấp | 120 | 2617 / 584 / 66 | **3365 / 747 / 60** | 5 |
| 269 | Ác Ma Tứ Cấp | 130 | 3722 / 653 / 69 | **4123 / 939 / 68** | 5 |
| 272 | Đại Địa Cự Hùng | 140 | 4966 / 724 / 72 | **5087 / 906 / 81** | 7 |
| 274 | Ngưu Ma Thống Lĩnh | 150 | 5491 / 797 / 75 | **4356 / 869 / 79** | 4 |
| 331 | Huyết Liên Yêu | 160 | (mới) | **4430 / 978 / 78** | 4 |
| 332 | Quỷ Mặt Tuồng | 170 | (mới) | **4904 / 1213 / 82** | 4 |
| 333 | Huyết Xích Ma Tướng | 180 | (mới) | **4703 / 1107 / 83** | 4 |
| 334 | Ma Trơi | 190 | (mới) | **4648 / 1240 / 85** | 4 |
| 335 | Cốt Binh U Minh | 200 | (mới) | **5609 / 1035 / 87** | 4 |
| 336 | U Minh Phán Quan | 210 | (mới) | **6194 / 1432 / 93** | 3 |

Sáu con tầng 5, 6 tính cùng cách trên world.toml ngày 12/12 (quái ngoài lúc đó gồm M16, M17, M30, M31 vẽ mới), số ghi ở
`LN_STATS` của `design/mob-art/wire.py`, không ở `REMAKE_STATS`.

Sửa lúc chạy như mọi quái: tab Chỉ số quái của trang quản trị, lọc "Chỉ quái Luyện Ngục" (khoá `mobs`). Bản sửa `mobs` đã
lưu trên server thì vẫn chạy số đã lưu cho những con có trong bản sửa; trang báo world.toml đã đổi (`defaultChanged`).

## Cấu hình

`[luyen_nguc]` của `data/world.toml` (không khai thì dùng mặc định):

```toml
[luyen_nguc]
floors = [[18, 1], [19, 2], [20, 3], [21, 4], [22, 5], [23, 6]]   # [bản đồ, tầng]
exp_percent = 200          # % EXP
xu_percent = 100           # % Xu
band_drop_percent = 100    # % tỉ lệ bảng rơi theo cấp, 0 = không bốc

# Bảng rơi riêng của quái Luyện Ngục, kiểu rương như [[drop_band]] (mỗi tầng một nhóm cấp, xem world.toml)
[[luyen_nguc.drop_bands]]
min_level = 1
max_level = 59

[[luyen_nguc.drop_bands.chests]]
name = "Rương đồ"
chance = 0.85
groups = [
  { name = "Đá", weight = 20, items = [413, 413, 414] },
  { name = "Linh Châu", weight = 4, item_group = "linh_chau" },
  # ...
]
```

Sửa lúc chạy: khoá `luyen_nguc` của trang quản trị (08/12, quyền Thế giới; tab **Luyện Ngục** của Quái & đồ rơi,
`/mobs/luyen-nguc`): ba % và bảng rơi riêng sửa được, có tác dụng từ trận sau; `floors` chỉ sửa trong world.toml (`tuning/pinned.rs`, gửi
khác thì bị từ chối) vì đi cùng bản đồ và nhẫn của Ghép Nhẫn. Tab có danh sách quái Luyện Ngục (EXP, Xu trước và sau %,
đồ rơi riêng, đang dùng nhóm cấp nào của bảng riêng), mục "Bảng rơi theo cấp riêng của Luyện Ngục" (cùng ô sửa kiểu rương
với tab Bảng rơi theo cấp, cảnh báo quái không nằm trong nhóm nào, báo bản nháp không còn nhóm nào thì lưu xong chạy bảng
world.toml; không có nút chép bảng chung hay dùng lại bảng chung), ô Xem trước tính cả bản nháp của tab (`draft.luyen_nguc` của `/config/drops/preview`) và nút sang tab Chỉ số quái đã lọc sẵn "Chỉ quái Luyện Ngục" (`?ln=1`) để sửa chỉ số, EXP, Xu từng con.

Kiểm lúc khởi động và lúc lưu: `exp_percent` 1–10.000, `xu_percent` và `band_drop_percent` 0–10.000, `drop_bands` như `[[drop_band]]`, tầng 1 tới số nhẫn của `smith.ring_tiers`, mỗi bản đồ một lần. Vì vậy bỏ bớt
tầng của `smith.ring_tiers` (hay để trống để tắt Ghép Nhẫn) thì phải bớt `floors` theo, không thì cấu hình bị từ chối.

<a id="tầng-5-6"></a>

## Tầng 5, 6

Của bản làm lại, chủ game chọn 12/12 [project đặt]; game gốc vào M22, M23 ba lần đều không có quái, cổng ra bị chặn
([mob-paths](../../../docs/app/mob-paths.md)).

- **Quái** (vẽ mới, `design/mob-art/ai/ln56.py`, [mob-art](../../../docs/remake/mob-art.md#5-gắn-vào-game-designmob-artwirepy-0512)):
  LN5 Huyết Ngục: Huyết Liên Yêu 160 Hỏa, Quỷ Mặt Tuồng 170 Lôi, tướng Huyết Xích Ma Tướng 180 Hỏa; LN6 U Minh: Ma Trơi
  190 Thủy, Cốt Binh U Minh 200 Lôi, tướng U Minh Phán Quan 210 Thủy. Mỗi tầng 16 con như Luyện Ngục 1 (5 + 5 + 6 tướng),
  hồi 15 s; làn và chỗ đứng do `wire.py` đặt (cấp thấp ở trên gần tượng cổng, tướng ở đáy). Chỉ số: [Chỉ số quái](#chỉ-số-quái).
- **Nhẫn**: 748 Luyện Ngục Tầng 5 (cấp 151, sinh lực 250, độ bền 180), 749 Luyện Ngục Tầng 6 (cấp 151, sinh lực 300,
  độ bền 210): sinh lực +50 mỗi tầng như 1–4. Chỉ có bằng Ghép Nhẫn ở Pháp sư: 2 nhẫn Tầng 4 ra Tầng 5, 2 nhẫn Tầng 5 ra
  Tầng 6 (`smith.ring_tiers`, 50 %); Tầng 6 là tầng cao nhất ("… là tầng cao nhất").
- **Bảng rơi riêng**: tầng 5, 6 rơi y như tầng 4 [chủ game chọn 12/12]: bảng rơi riêng chỉ có 3 nhóm cấp của chủ game
  (30–50, 51–100, 101–250), quái tầng 5, 6 (cấp 160–210) rơi theo nhóm 101–250 như quái tầng 4. Bản đầu (b1772ae3) có hai
  nhóm riêng 155–184, 185–250 nhích hơn tầng 4 một bậc (đá cấp 7 / 8, Nguyên liệu Bậc 4, Linh Châu 7 / 8, Xích Long ở tầng
  6), đã bỏ cả trên production (luyen_nguc v280) lẫn world.toml.
- **Cổng**: hai tượng trống ở sàn dưới M15 cạnh Hang Bạch Hổ thành cổng 100415 Luyện Ngục 5 (x 321) và 100515 Luyện Ngục
  6 (x 513), y 425; cổng ra 2122, 2223 trong M22, M23 (game gốc chặn) đưa về trước tượng đó (366 / 558, 448). Vẫn vào được
  bằng Bản đồ thế giới.

## Chưa đo

Tấn công, P.Thủ của 13 loại quái ở game gốc (bản làm lại dùng số của chủ game, [Chỉ số quái](#chỉ-số-quái)), EXP và đồ rơi ở game gốc, độ bền nhẫn mất mỗi trận ở game gốc:
cần nhân vật đeo nhẫn còn độ bền ([mob-paths](../../../docs/app/mob-paths.md#còn-cần-bot)).
