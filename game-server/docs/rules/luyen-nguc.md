# Luyện Ngục

Luyện Ngục 1–4 (M18–M21) là nơi luyện cấp: đánh quái ở đó cần Nhẫn Luyện Ngục, được gấp đôi EXP. Code:
`crates/core/src/luyen_nguc/`. Số đo của game gốc: [19-luyen-nguc](../../../docs/app/events/19-luyen-nguc.md),
[06-map-mobs](../../../docs/app/events/06-map-mobs.md) (HB1, 02/12).

## Tầng và nhẫn

| Bản đồ | Tầng | Nhẫn đánh được |
|---|---|---|
| M18 Luyện Ngục 1 | 1 | 375, 402, 405, 408 |
| M19 Luyện Ngục 2 | 2 | 402, 405, 408 |
| M20 Luyện Ngục 3 | 3 | 405, 408 |
| M21 Luyện Ngục 4 | 4 | 408 |

Nhẫn tầng N là phần tử thứ N của `smith.ring_tiers` (375 Tầng 1, 402 Tầng 2, 405 Tầng 3, 408 Tầng 4, như Ghép Nhẫn
Luyện Ngục, [smith.md](smith.md)). Nhẫn tầng cao dùng được ở tầng thấp, như mô tả món của game gốc [Bảng 29].
Cổng Luyện Ngục (M15), Luyện Ngục 5, 6 (M22, M23, không có quái) và Hang Bạch Hổ (M24) không cần nhẫn.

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
120, 150 (Tầng 1–4), không sửa được (búa 0). Về 0 thì Notice "X đã hỏng", không cộng sinh lực, không đánh được ở
Luyện Ngục nữa.

## EXP

Thắng quái đứng ở M18–M21: EXP nhân `exp_percent`% (mặc định **200**, x2 so với quái ngoài; người dùng 04/12)
[project đặt]. Nhân trên EXP của trận (EXP gốc theo chênh cấp, sao, giọt), trước % của thú cưng, x2 của Tăng Kinh
Nghiệm và sự kiện của server ([battle.md](battle.md#thắng)). Trận với quái của NPC không tính.

<a id="xu"></a>

## Xu

Thắng quái đứng ở M18–M21: Xu của trận (Xu gốc của quái) và điểm [thanh vàng](gold-bar.md) của trận (thỏi vàng ăn được ×
`points_per_gold`) cùng nhân `xu_percent`% (mặc định **100**, như quái ngoài; chủ game 08/12, [project đặt]), mỗi số làm
tròn xuống. Tính theo bản đồ của chỗ đứng như EXP. Trước khi có thanh vàng, thỏi vàng trả Xu và % này nhân vào Xu đó.

<a id="đồ-rơi"></a>

## Đồ rơi

Đồ riêng của từng con (`drops` của `[[mob]]`) rơi như quái ngoài. Bảng rơi theo cấp (`[[drop_band]]`) với quái Luyện
Ngục: tỉ lệ ra mỗi dòng nhân `band_drop_percent`% (mặc định **100**), sau % sự kiện, không quá 100 %; **0** là không bốc
bảng cấp, quái chỉ rơi đồ riêng (chủ game 08/12, [project đặt]). Bốc đồ chỉ biết loại quái nên "quái Luyện Ngục" là quái
có chỗ đứng ở một tầng (`luyen_nguc::floor_mob`); 13 loại quái Luyện Ngục không đứng ở bản đồ nào khác. Xem trước đồ rơi
của trang quản trị (`ground::expect`) tính cùng luật.

## Cấu hình

`[luyen_nguc]` của `data/world.toml` (không khai thì dùng mặc định):

```toml
[luyen_nguc]
floors = [[18, 1], [19, 2], [20, 3], [21, 4]]   # [bản đồ, tầng]
exp_percent = 200          # % EXP
xu_percent = 100           # % Xu
band_drop_percent = 100    # % tỉ lệ bảng rơi theo cấp, 0 = không bốc
```

Sửa lúc chạy: khoá `luyen_nguc` của trang quản trị (08/12, quyền Thế giới; tab **Luyện Ngục** của Quái & đồ rơi,
`/mobs/luyen-nguc`): ba % sửa được, có tác dụng từ trận sau; `floors` chỉ sửa trong world.toml (`tuning/pinned.rs`, gửi
khác thì bị từ chối) vì đi cùng bản đồ và nhẫn của Ghép Nhẫn. Tab có danh sách quái Luyện Ngục (EXP, Xu trước và sau %,
đồ rơi riêng) và nút sang tab Chỉ số quái đã lọc sẵn "Chỉ quái Luyện Ngục" (`?ln=1`) để sửa chỉ số, EXP, Xu từng con.

Kiểm lúc khởi động và lúc lưu: `exp_percent` 1–10.000, `xu_percent` và `band_drop_percent` 0–10.000, tầng 1 tới số nhẫn của `smith.ring_tiers`, mỗi bản đồ một lần. Vì vậy bỏ bớt
tầng của `smith.ring_tiers` (hay để trống để tắt Ghép Nhẫn) thì phải bớt `floors` theo, không thì cấu hình bị từ chối.

## Chưa đo

Tấn công, P.Thủ của 13 loại quái (đang ước theo cấp), EXP và đồ rơi ở game gốc, độ bền nhẫn mất mỗi trận ở game gốc:
cần nhân vật đeo nhẫn còn độ bền ([mob-paths](../../../docs/app/mob-paths.md#còn-cần-bot)).
