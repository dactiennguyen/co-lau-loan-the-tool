# Đấu Trường xếp hạng: kế hoạch (05/12/2026)

Số đo của game gốc: [20-dau-truong](../app/events/20-dau-truong.md) (phiên DT5 05/12: 6 trận xếp hạng, BXH, danh sách trận,
đóng phiên, thư thưởng). Bản làm lại hiện có khiêu chiến tự do và xem trận
([arena.md](../../game-server/docs/rules/arena.md)).

## Quyết định (người dùng chốt 05/12)

| Việc | Chốt |
|---|---|
| Cộng/trừ điểm | Elo K = 20 (project đặt). 6 trận DT5 khớp khi đoán điểm đối thủ; gói cấu hình `0x64` có số 20. Phiên 07/12 đo thêm để kiểm |
| Đợt 1 | Lõi + thưởng ngày: báo danh, hàng chờ, ghép, trận, điểm, BXH 4 tab, tab "Đấu" trên bảng nhiệm vụ, thẻ VS, thư thưởng ngày, tin chạy đóng phiên |
| Đợt 2 | Thưởng tuần (top 10, luật 2k người), cửa hàng Lôi Đài (tiền là vật phẩm 716, giới hạn tuần) |
| Đợt 3 (08/12) | Thẻ danh hiệu (723–726, 737 cho hạng 4–10), Võ sĩ Lôi Đài (726, từ 16/12 là Dũng Sĩ Lôi Đài) ở cửa hàng, danh vọng ngày/tuần, danh hiệu trên đầu và dòng 3 hộp VS (giao thức 13; [arena.md](../../game-server/docs/rules/arena.md#danh-hiệu)) |
| Cách làm | Worktree dưới `.claude/worktrees/`, merge vào main sau khi phiên đổi luật tên nhân vật commit |

## Luật đợt 1

| Luật | Game gốc (DT5) | Remake |
|---|---|---|
| Phiên | 20:00–20:45, đóng thật lúc 20:44:59; Chủ nhật 06/12 không có phiên ("Phiên kế: thứ Hai, 07/12") | lịch theo thứ trong tuần + giờ, cấu hình được; mặc định thứ Hai–thứ Bảy 20:00, 45 phút |
| Bậc | theo cấp hiện tại: 30-50, 51-100, 101-150, 151+ (mã 1–4) | như vậy |
| Điểm | 1.000 đầu tuần; thắng cộng, thua trừ, mỗi trận một khác (5–13) | Elo K = 20, làm tròn; điểm cao nhất tuần + "đạt lúc" cho BXH |
| Hàng chờ | ghép trong 6–21 giây, khác khu vẫn ghép, chênh tới 47 cấp cùng bậc | một hàng mỗi bậc cho cả server; ưu tiên chênh điểm nhỏ, chờ lâu thì nới khoảng điểm (project đặt) |
| Sau trận | ~5 giây sau tự vào lại hàng chờ; không trần số trận ("6/3") | như vậy |
| Trận | như khiêu chiến (s2c/22 byte 1 = 0), 30 giây/lượt, không bình | trận khiêu chiến có cờ xếp hạng |
| Lỡ lượt | lỡ 2 lượt: "Bạn đã bỏ lỡ 2 lượt, bỏ lỡ lượt thứ 3 sẽ bị xử thua" | lỡ 3 lượt = thua (chỉ trận xếp hạng; khiêu chiến giữ luật cũ) |
| Kết thúc sớm | Luật: "Kết thúc sớm: bên thắng không được điểm" | đầu hàng/rớt mạng: bên kia không được điểm, bên bỏ vẫn bị trừ (project đặt phần trừ); trận chỉ tính cho bên ở lại, không tính cho bên bỏ (không cày thưởng ngày bằng đầu hàng) [project đặt, người dùng chốt 06/12] |
| Đóng phiên | không ghép nữa; tin chạy "Đấu trường đã đóng, hẹn gặp lại ở phiên sau"; trạng thái mang giờ phiên kế | như vậy; trận đang đánh dở đánh tiếp và vẫn tính điểm (project đặt) |
| Thưởng ngày | đủ 3 trận trong phiên: thư "Quà Đấu trường" của Hệ Thống, "Bạn đã hoàn thành 3 trận Đấu trường hôm nay", Xu khóa theo bậc (800/1.300/2.000/2.800) + 3 Lệnh bài (716), đều khoá; đánh 6 trận vẫn chỉ một thư | như vậy |

## Các bước

1. **Luật thuần** `crates/core/src/arena/ranked/`: bậc, Elo, lịch, ghép, tuần mới, thưởng ngày. Test đơn vị.
2. **Lưu trữ**: migration mới (số kế tiếp lúc merge, hiện 0048) bảng điểm tuần của nhân vật (tuần, bậc, điểm, điểm cao nhất, đạt
   lúc, trận hôm nay/tuần, ngày, các đối thủ). MemoryStore + Postgres.
3. **Server**: dòng Lôi Đài Quan (Báo danh, Rời hàng chờ, Điểm của tôi, BXH), hàng chờ, mở trận, hết trận, tự vào lại hàng,
   lỡ 3 lượt, đóng phiên (thư, tin chạy). Tin chạy "[Đấu trường] X (Lv.N) đang thi đấu với Y (Lv.M)" khi trận bắt đầu.
4. **Giao thức 8**, khối mới 240–249 (220–229 chỉ còn 226–229): trạng thái Đấu Trường (như `0x07`/`0x69`), ghép được trận (thẻ VS),
   dòng WatchList thêm `xếpHạng, bậc`, BXH mở theo bộ tab Đấu Trường (tab 7–10, không hiện ở BXH chung).
5. **Unity** (REA từ binary + mock-ui từng màn): tab thứ ba "Đấu" của bảng nhiệm vụ (`sqee`/`sqef`, hud-windows.md), đồng hồ
   "Tìm đối thủ... 0:xx" + Rời hàng, thẻ VS, khiên bậc trong danh sách trận, BXH 4 tab, màn dọc. Đã làm 05/12 trên nhánh
   arena-ranked (chưa commit): [hud-windows.md#tab-đấu](../app/hud-windows.md#tab-đấu) mục Remake; báo danh từ tab bằng gói
   ArenaSignup (C2S 242, đứng đâu trong M29 cũng được, xem [arena.md](../../game-server/docs/rules/arena.md#client-unity-xếp-hạng)).
6. **Xong**: test TCP, `arena.md`, admin sửa lịch/thưởng, deploy server + Game publish cùng lúc.

## Chỗ dễ xung đột

- Phiên đổi luật tên nhân vật đang sửa (chưa commit) ~70 file test, có `arena_tcp.rs`, `arena_watch_tcp.rs`, `ranking_tcp.rs`,
  `mail_tcp.rs`.
- Giao thức 7 (Cánh 3 dòng 683b9580) chưa push: giao thức 8 phát hành cùng.
- Số migration: phiên admin cũng thêm migration; kiểm số lúc merge.
- Luật trận tách theo kiểu trận: khiêu chiến hết giờ chỉ chuyển lượt, đầu hàng tính thua; xếp hạng khác.
- BXH hiện cố định tab 0–6: tab Đấu Trường chỉ mở từ NPC.
- `HudQuest` mới sửa bởi tìm đường nhiệm vụ (75cb6b7a) và màn dọc.
- Lịch theo thứ là kiểu mới (Bạch Hổ chỉ có "mỗi ngày"); khoá admin mới có thể đụng phiên admin.

## Đợt 2 (07/12, worktree `arena-batch2`, chưa merge)

Giao thức 10 (chưa phát hành, gộp cùng Sứ quân đợt 2), migration 0054. Luật và số: [arena.md#thưởng-tuần](../../game-server/docs/rules/arena.md#thưởng-tuần),
[arena.md#cửa-hàng-lôi-đài](../../game-server/docs/rules/arena.md#cửa-hàng-lôi-đài), [shops.md#giới-hạn-tuần](../../game-server/docs/rules/shops.md#giới-hạn-tuần).

| Việc | Trạng thái |
|---|---|
| Cửa hàng Lôi Đài (NPC 169, mã 14) | xong: 5 món theo DT1/DS1, trả bằng 716 (khoá trừ trước), món khoá, giới hạn tuần theo nhân vật (0 giờ thứ Hai), Shop gửi lại sau khi mua; không bán 726 |
| Thưởng tuần | xong: sau phiên cuối tuần theo lịch, 15 trận + 5 đối thủ, hạng trong số người đủ điều kiện, luật 2k, Xu / Lệnh bài / Kim Thạch / Huyết Thạch / trứng, một thư mỗi tuần, trả bù và thử lại, dấu tuần đã trả |
| Unity | xong: ô "còn/giới hạn", "Hết", hình tối, ô Lệnh bài, ô thông tin, giữ dòng sau khi mua (REA 1.2.0, mock `shop-14*`) |
| Admin | chưa: màn Cửa hàng chưa sửa được `pay_item`, `week` (sửa world.toml) |
| Deploy | deploy server + Game publish cùng lúc (giao thức 10). Production có bản sửa Cửa hàng của admin thì bản sửa thay cả danh sách: cửa hàng 14 không hiện tới khi xoá bản sửa hay thêm cửa hàng 14 vào |

## Còn mở

- Đo phiên 07/12: điểm đối thủ trước mỗi trận (mở BXH) để kiểm Elo K = 20; luật ghép; trận dở lúc 20:45.
- Đợt 2 chưa đo: thư thưởng tuần thật (tiêu đề, lời, số Kim Thạch / Huyết Thạch / trứng, có khoá không), giờ làm mới lượt mua
  (game gốc ghi "sáng thứ Hai"), mua quá lượt, thiếu Lệnh bài, mua nhiều món một lần.
- Đợt 3 còn mở: nguồn chữ "Đại Hiệp" ở dòng 3 hộp VS, chỗ game gốc hiện danh vọng và "Xếp hạng Danh vọng", gói đọc Sổ danh hiệu
  và gói Đeo / Tháo của game gốc. BXH Danh vọng của bản làm lại đã có 09/12: tab 11 của BXH chung, tự đặt
  ([ranking.md](../../game-server/docs/rules/ranking.md#tab-danh-vọng)). Sổ danh hiệu (nhiều danh hiệu, Đeo / Tháo, hết hạn báo
  ngay) đã có 09/12, giao thức 14, gói tự đặt ([arena.md](../../game-server/docs/rules/arena.md#danh-hiệu)).
