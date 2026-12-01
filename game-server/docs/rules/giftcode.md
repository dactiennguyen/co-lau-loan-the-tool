# Mã quà tặng

Luật thuần ở `crates/core/src/giftcode/`; gói ở `crates/server/src/handlers/giftcode.rs`. Mã khai trong
`data/world.toml` (`[[gift_code]]`; thêm, sửa, bỏ lúc chạy ở màn Mã quà tặng của trang quản trị, mục cấu hình `gift_codes`,
[admin.md](admin.md#dữ-liệu-thế-giới)), quà gửi vào [hòm thư](mail.md). Không có bảng riêng cho mã quà: mỗi thư quà có khoá
chống trùng `gift:<MÃ>` theo nhân vật (cột `mails.dedup_key`, lưu mãi trong bảng `mail_keys`), nên mỗi nhân vật nhận mỗi mã
đúng một lần, kể cả khi hai lần nhập chạy cùng lúc hay đã nhận quà rồi xoá thư.

Mẫu là game gốc, phiên G1 ([14-npc](../../../docs/app/events/14-npc.md#mã-quà-tặng)): `c2s/1223 str mã` →
`s2c/1223 u8 ok; str lời`, lỗi thì thêm `s2c/1256` cùng lời. Giao thức (c2s 123 GiftCode, s2c 123 GiftCodeResult)
là của project; lời và luật đếm theo game gốc.

## Khai mã

```toml
[[gift_code]]
code = "TANTHU"             # chữ hoa, không dấu cách, tối đa 32 ký tự
title = "Quà Tân Thủ"       # tiêu đề thư quà
body = "Chào mừng..."       # nội dung thư (không bắt buộc)
xu = 0
xu_khoa = 5000
luong = 0
items = [[1, 3]]            # [mã vật phẩm, số lượng]; món quà luôn khoá
until = "2026-12-31"        # ngày cuối còn dùng (giờ Việt Nam, tính cả ngày đó); bỏ trống là không hết hạn
min_level = 0               # cấp tối thiểu (project)
```

Kiểm lúc khởi động: mã trùng, mã có chữ thường hay dấu cách, quá 32 ký tự, thiếu tiêu đề, ngày sai, vật phẩm không có,
số lượng 0, quá 20 món, tiền quá `XU_MAX`, mã không có quà. `data/world.toml` hiện chưa có mã nào (nội dung do chủ
project đặt); `tests/sample-world.toml` có 3 mã mẫu cho test.

## Luật

| Việc | Luật | Nguồn |
|---|---|---|
| Chuẩn hoá | Bỏ dấu cách hai đầu, đổi chữ hoa ("  denbu " là "DENBU") | [Đo G1: client làm; Cẩm nang: không phân biệt hoa thường] |
| Mã trống | "Bạn chưa nhập mã quà tặng." (không tính là một lần nhập) | [Đo G1: câu của client] |
| Được | "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư"; rồi MailNew, MailUnread | [Đo G1] |
| Đã dùng | "Nhân vật này đã dùng mã rồi". Tính theo nhân vật | [Đo G1] |
| Mã không có (hay dài hơn 32 ký tự) | "Mã không tồn tại" | [Đo G1] |
| Hết hạn | "Mã đã hết hạn" | hạn dùng: Cẩm nang; câu: project |
| Chưa đủ cấp | "Chưa đủ cấp để dùng mã này" | project |
| Sai liền | 10 lần "Mã không tồn tại" liền thì chặn 5 phút: mọi mã (kể cả mã thật) nhận "Bạn nhập mã quá nhanh, vui lòng thử lại sau". Thử lúc bị chặn không kéo dài thời gian chặn | [Đo G1] |
| Đếm "liền" | Theo một lần đăng nhập (một kết nối). Một mã có thật (dùng được, đã dùng, hết hạn, chưa đủ cấp) đưa số đếm về 0 | theo lần đăng nhập [Đo G1]; về 0: project (G1 chưa phân biệt) |
| Khoảng tối thiểu | Hai lần nhập cách nhau dưới 3 giây: "Bạn nhập mã quá nhanh, vui lòng thử lại sau" | game gốc chặn ở 1,5 s, cho qua ở 8 s [Đo 1 lần]; 3 s là project |
| Lỗi | GiftCodeResult với `ok` 0, rồi Notice cùng lời | [Đo G1] |
| Trong trận | Dùng được | project |

## Chưa có

Mã tính theo tài khoản (Cẩm nang: "có mã tính theo tài khoản"), giới hạn tổng số lượt của một mã, thêm và sửa mã từ
trang quản trị không cần khởi động lại.
