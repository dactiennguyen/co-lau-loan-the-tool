# Lật hình may mắn

Luật thuần ở `crates/core/src/lucky/` (bảng `[lucky_flip]`, bốc lưới, lật), gói ở `crates/server/src/packets/lucky/`, nối với kết nối ở `crates/server/src/handlers/lucky.rs`. Client Unity: `games/Assets/Games/Runtime/Core/Lucky/RemoteLuckyFlip.cs`, cửa sổ Sự kiện `EventsWindow.cs`.

Nhãn: **[Code]** đọc từ binary client 1.1.2 (tĩnh, không chạy game), **[Đoán]**; "project đặt" là luật riêng của server này. Bằng chứng (bảng lớp, gói, vị trí, trace): `captures/evidence-luckyflip-0212/README.md` (thư mục `captures/` không vào git).

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Cửa sổ | Nút Sự kiện mở cửa sổ "Lật hình may mắn" (`com.g.e.sqcp`): lưới 3 × 3 ô (`sqfs`, ô 48), khung chi tiết món bên phải, hai hàng quà (5 món một hàng), chữ kết quả, dòng "Số lượt lật còn lại của bạn là: N", nút **Chọn** và **Lật x10** [Code] | |
| Số lượt | N là số Vé may mắn (món **39**) trong túi (`com.mh.sqin.a(39)`); client không có lượt miễn phí [Code] | mỗi lượt trừ một món `ticket` (39) trong túi, khoá hay không đều được |
| Mua vé | Cửa hàng [Lượng] ô 306: Vé may mắn 5 Lượng (docs/app/events/15-shops.md) | dòng `slot = 306` của shop 8 |
| Chọn ô | Chưa chọn ô: cả hai nút chỉ báo "Vui lòng chọn 1 ô để lật", không gửi gì [Code] | ô ngoài 0–8: từ chối cùng chữ |
| Nút | Chọn gửi `c2s/1189 u8 0, i32 ô`, Lật x10 gửi `u8 1, i32 ô`, rồi hiện màn chờ; client **không** kiểm số vé [Code] | LuckyFlip `u8 chế độ, u8 ô` |
| Kết quả | `s2c/1189`: `u8 trạng thái, i32 ô, i32 n, n × {i32 món, i32, bool}` (9 thẻ), rồi nếu còn byte `i16 m, m × {i32 món, i32 số lượng, bool}` (quà); trạng thái ≠ 0 thì client bỏ qua cả gói, màn chờ không tắt [Code] | LuckyResult (bảng Giao thức); không được thì vẫn trả LuckyResult `u8 0` kèm lời để client tắt màn chờ |
| Sau kết quả | Ô đã lật được chọn, nút Chọn đổi thành "Tiếp tục"; bấm "Tiếp tục" hay "Lật x10" lúc này chỉ đặt lại cửa sổ, không gửi gì [Code] | |
| Chữ kết quả | "Bạn nhận được: " + "tên x số lượng" nối bằng ", ", cùng tên thì gộp và cộng số lượng, số có dấu chấm ngăn nghìn ("Xu khóa x1.500") [Code `com.mh.s.sqs.a(String[], int[])`, `com.mh.v.sqb.e`] | server gửi sẵn chữ này (cùng cách ghép) |
| Bảng quà | **chưa đo** | `[lucky_flip].prizes` (project chốt 03/12/2026, dưới đây) |
| Chia lưới | **chưa đo**: 9 thẻ có trùng không | mỗi ô bốc độc lập theo `weight` (có thể trùng); quà là thẻ của ô đã chọn [Đoán] |
| Lật x10 | **chưa đo** | `batch` (10) lượt liền trên cùng ô, mỗi lượt một lưới mới; trả lưới của lượt cuối và mọi quà [Đoán] |
| Thiếu vé | **chưa đo** | Chọn: "Bạn không có Vé may mắn"; Lật x10 cần đủ `batch` vé trước khi lật: "Cần ít nhất 10 Vé may mắn để lật x10" (project đặt; Cẩm nang của remake cũng ghi "cần có ít nhất 10 vé") |
| Túi, ví đầy | **chưa đo** | lượt đầu không nhận được quà: từ chối, không mất vé; Lật x10 dừng ở lượt đầu không nhận được, giữ các lượt trước, Notice "{lý do}. Đã dừng sau N lượt" (project đặt) |
| Giới hạn ngày | không thấy trong client | `daily_max` lượt mỗi ngày giờ Việt Nam, 0 là không giới hạn (mặc định 0): "Hôm nay bạn đã lật đủ N lượt, hãy quay lại vào ngày mai" (project đặt) |
| Khoá giao dịch | `bool` của quà (`f[i]` → món `.t`) chưa rõ nghĩa | món nhận được khoá theo `locked` của quà (mặc định khoá) [Đoán: như quà, đồ rơi] |
| Trong trận | | không được ("Đang trong trận") |
| Tắt | | `prizes` trống: "Sự kiện Lật hình may mắn chưa mở" |

Mọi bước của một lần bấm (trừ vé, nhận quà, đếm lượt trong ngày) chạy trong transaction của nhân vật (`act`, `Store::update_player`): từ chối thì không đổi gì. Số lượt trong ngày lưu ở `character_welfare.lucky_day`, `lucky_flips` (migration 0030), đặt lại lúc 00:00 giờ Việt Nam như Phúc lợi. Số ngẫu nhiên: mỗi lần bấm lấy một số của `Rng` của kết nối (có seed khi test) làm hạt cho mọi lượt của lần đó; mỗi ô hai số (một chọn quà theo `weight`, một chọn số lượng trong `min..=max`).

Tần suất: không có giới hạn riêng; mỗi lần bấm là một gói của thùng token chung của kết nối ([limits.md](limits.md)), và client gốc chờ kết quả (màn chờ) trước khi cho bấm tiếp. Lịch sử thao tác: nguồn `lucky` (trang Lịch sử của quản trị); mỗi lần bấm (cả Lật x10) là một dòng [Lịch sử đập, mở](admin.md#lịch-sử-đập-mở) `lucky`: số vé đã tốn, quà gộp theo món.

## Cấu hình

```toml
[lucky_flip]
ticket = 39          # món trừ mỗi lượt (Vé may mắn)
batch = 10           # số lượt của Lật x10 (1–10: hai hàng quà của cửa sổ chứa 10 món)
daily_max = 0        # lượt tối đa mỗi ngày, 0 là không giới hạn
prizes = [
  { weight = 300, item = 41, min = 1000, max = 3000 },   # 41: Xu khóa vào ví
  { weight = 20, item = 417 },                           # min, max mặc định 1, locked mặc định true
]
```

Sửa lúc chạy: khoá cấu hình `lucky_flip` của trang quản trị ([admin.md](admin.md)). Lúc khởi động và khi sửa, server kiểm: `prizes` trống thì tắt (bỏ qua các kiểm khác); bật thì `ticket` là món có thật, `batch` 1–10, tối đa 100 quà, `weight` > 0, quà có thật (hay tiền 40–42), không khai trùng, `1 ≤ min ≤ max` (tối đa 999 với món, 1.000.000 với tiền).

### Bảng quà project chốt (03/12/2026)

`data/world.toml` có 10 quà **do project đặt** (không phải số của game gốc), người dùng duyệt giữ nguyên ngày 03/12/2026, cùng `batch` 10 và không giới hạn lượt mỗi ngày (`daily_max` 0). Đổi bảng thì sửa ở trang quản trị:

| Quà | Số lượng | weight |
|---|---|---|
| Xu khóa (41) | 1.000–3.000 | 300 |
| Hoàn Linh Dược (0) | 3–5 | 150 |
| Kim Đan Dược (10001) | 3–5 | 150 |
| Búa Sửa Chữa (10002) | 2–3 | 100 |
| Đá cấp 5 (415) | 1–2 | 120 |
| Đá cấp 6 (416) | 1 | 60 |
| Đá cấp 7 (417) | 1 | 20 |
| Tăng Kinh Nghiệm (7) | 1 | 40 |
| Bùa bảo vệ sơ cấp (35) | 1 | 30 |
| Vé may mắn (39) | 1 | 30 |

## Còn mở (cần đo trên game gốc)

1. 9 thẻ của game gốc có trùng nhau không (bảng quà đã chốt theo project, không cần đo nữa).
2. Lật x10 trên server gốc: 10 lượt độc lập trên cùng ô? lưới trả về là của lượt nào?
3. Thiếu vé (dưới 1, dưới 10 với Lật x10), túi đầy: server gốc trả gì, câu báo nào.
4. Có giới hạn lượt mỗi ngày không (project chốt: không giới hạn).
5. Nghĩa của `bool` mỗi quà (khoá giao dịch?) và `i32`, `bool` không dùng của mỗi thẻ.
6. Server gốc gửi gì khi trạng thái ≠ 0 (client 1.1.2 không làm gì, kể cả tắt màn chờ).
7. Khung chi tiết `sqcn` vẽ thẻ thế nào (remake hiện tên và mô tả món).
