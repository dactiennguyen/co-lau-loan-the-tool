# Đập trứng, mở rương

Luật thuần ở `crates/core/src/open/` (bảng `[[open]]`, chọn quà, đập), gói ở `crates/server/src/packets/open/`, nối với kết nối ở `crates/server/src/handlers/open.rs`. Danh mục món: [item-catalog.md](item-catalog.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Code]** đọc từ binary client 1.1.2, **[Đoán]**; "project đặt" là luật riêng của server này.

Game gốc thu phí hai trứng rẻ (Trứng Gà, Trứng Linh Điểu) và trả phần quà tiền của chúng bằng một loại tiền khoá riêng. Bản này đã bỏ loại tiền đó: phí và quà ấy là Xu, cùng số; các số đo dưới đây ghi là Xu.

## Luật

| Luật | Game gốc | Server |
|---|---|---|
| Nút | Món loại 29 (trứng, bảo rương) có nút **Mở** trong popup vật phẩm, gửi `c2s/51` i32 ô [Code `com.g.l.sqa.a` @0x321d238] | OpenItem `u8 ô` |
| Bảng phí | `s2c/1272`: `i16 n; n × {i32 mã; i32 phí; u8 tiền}` (1 Xu, 0 tiền khoá của game gốc), server đẩy lúc vào game; chỉ 5 trứng có phí, rương và Bình Huyết Linh (Đầy) không có [Code, mẫu ở 04-push.md; Đo 30/11] | OpenFees khi client hỏi (OpenFees rỗng); loại tiền theo mã của project (0 Xu, 2 Kim); chỉ món có phí > 0, như game gốc |
| Hỏi lại | Client hỏi "Đập 1 X mất N Xu. Bạn có muốn đập không?"; phí 0 hay món không có trong bảng thì gửi ngay [Code] | client tự hỏi; server không giữ bước xác nhận |
| Thiếu tiền | Client chặn: "Bạn không đủ Xu để đập trứng, Bạn có muốn nạp không" [Code] | server cũng kiểm, trả "Bạn không đủ Xu để đập trứng" (hay Kim; không nạp); phí trả đúng loại tiền của bảng |
| Thiếu chỗ | "Cần ít nhất 3 ô trống trong hành trang để đập trứng" [Đo] | cần 3 ô trống, cùng chữ |
| Kết quả | Trừ phí (`s2c/46`), "Bạn vừa nhận được 1 Huyết Thạch", món vào ô trống, "Đập Trứng Gà thành công, trừ 500 Xu"; mỗi lần đúng **một** phần quà [Đo 1.443 lần] | OpenResult, Notice "Bạn vừa nhận được …", Notice "Đập … thành công, trừ …", CharacterInfo, BagSlots. Món nhận được đã khoá giao dịch [Đoán: như đồ rơi, quà]. Món phí 0 (rương, Bình Huyết Linh (Đầy)): câu cuối "Mở X thành công" (project đặt: game gốc chưa đo) |
| Cấp | Bảo rương có cấp mặc 51 (Lam Thiết), 101 (Tử Kim, Xích Long) trong bảng `it1`; mô tả "Cần cấp 51 để dùng" [Mô tả game] | `level` của `[[open]]`: thấp hơn thì "Cần đạt cấp 51 mới mở được Lam Thiết Bảo Rương" (project đặt, theo câu Chế tạo đã đo "Cần đạt cấp 51 mới chế tạo được Áo Bậc II"), không mất gì |
| Bảo rương | "1 trang bị +12 đúng hệ, đúng giới tính nhân vật; cấp 51 đến 100 ra trang bị cấp 51, từ cấp 101 ra trang bị cấp 101" (Lam Thiết; Tử Kim +14, Xích Long +16, đồ cấp 101) [Mô tả game] | quà `gear` (xem [Cấu hình](#cấu-hình)): bảng theo cấp nhân vật, lọc giới tính, bốc đều; món ra mang hệ nhân vật, cường hoá `plus`, phẩm chất `quality` (mặc định 1 Hiếm như đồ rơi), mã bốc chỉ số mới như đồ rơi (món có khoảng trong `[gear]`), độ bền đầy, đã khoá. Notice "Bạn vừa nhận được 1 Nón Thần Long +12" |
| Sử dụng | Game gốc nhận `c2s/84` cho Trứng Gà cũng đập [Đo, app Rust] | UseItem trên món có trong `[[open]]` mà không có `use` đi đường đập (OpenResult như OpenItem). Cả 15 món đều loại 29, client remake hiện nút Mở và gửi OpenItem |
| Trong trận | | không được ("Đang trong trận") |
| Món không có trong bảng | | "X không mở được" (project đặt) |

Mọi bước chạy trong transaction của nhân vật (`act`): từ chối hay vượt trần tiền thì không đổi gì. Số ngẫu nhiên lấy từ `Rng` của kết nối (có seed khi test, như Pháp sư), hai số mỗi lần: một chọn phần quà theo `weight`, một chọn số lượng trong `min..=max`.

## Mở nhiều

Luật bản làm lại (project đặt 06/12, người dùng xin: "mở 1 lần 1 quả lâu lắm"); game gốc chỉ đập từng quả. Code: `open::open_many`
(`core/src/open/mod.rs`), gói OpenItem có số món và OpenBatch (`crates/server/src/packets/open/`), client `OpenBatch`,
`OpenQuantityWindow`.

| Luật | Server |
|---|---|
| Gói | OpenItem `u8 ô, u16 số món` (client cũ chỉ gửi `u8 ô`: đường mở một quả cũ, trả OpenResult như trước). Số món 0 là gói sai bố cục (đóng kết nối) |
| Giới hạn | **Tối đa 100 món một gói** (`open::MAX_BATCH`, project đặt, chống một gói làm quá nhiều việc); xin nhiều hơn thì mở 100. Số món cũng cắt theo số món cùng mã có trong túi |
| Món nào | Món cùng mã với món ở ô đã chọn: hết ô đó thì lấy tiếp ô nhỏ nhất còn món đó (khoá hay không đều được) |
| Phí | Kiểm **đủ phí cho cả số món** trước khi mở quả nào; thiếu thì "Bạn không đủ … để đập trứng", không mất gì |
| Quà | Mỗi món quay quà độc lập, đúng như mở một quả (ba số ngẫu nhiên mỗi món, cùng bảng, cùng luật 3 ô trống, cùng cấp) |
| Dừng giữa chừng | Món đầu không mở được: từ chối như mở một quả, không đổi gì. Món sau không mở được (còn dưới 3 ô trống, tiền đầy): dừng, **giữ các món đã mở**, món chưa mở còn nguyên và không trừ phí của chúng; Notice "<lý do>. Đã dừng, mở được 3/10" |
| Kết quả | OpenBatch (món, số xin mở, số đã mở, tổng phí, quà gộp theo món và cường hoá), Notice "Nhận: 1.250 Xu, 3 × Huyết Thạch, 1 × Nón Thần Long +12", Notice "Đập 5 Trứng Gà thành công, trừ 2.500 Xu" (phí 0: "Mở 5 Rương Đá Nâng Cấp thành công"), rồi lý do dừng nếu có; CharacterInfo, BagSlots. Không gửi lời "Bạn vừa nhận được …" của từng món |
| Lịch sử | Một dòng Lịch sử đập, mở cho cả lần: món đã tốn `n`, tổng phí, quà gộp |
| Client | Bấm Mở khi có từ 2 món cùng mã và đủ phí cho từ 2 món: hộp chọn số món (− số +, **Mở hết**, dòng "Tốn 2.500 Xu" theo số đã chọn, Mở / Hủy) thay cho câu hỏi "Đập 1 …". Mở hết = min(số món trong túi, số món đủ phí, 100). Chỗ trong túi không tính trước (client không biết quà: nhiều quà là Xu hay vào chồng có sẵn); server dừng và báo khi túi đầy. Một món (hay chỉ đủ phí một món) thì như cũ. Gửi một món vẫn là gói cũ `u8 ô` |

## Bảng quà

### Đã đo

Log đập của app desktop (`cllt.db`, 01–27/11, 2.037 lần đập ghép được câu quà, 15–16 nick). [Đo]

| Món | Phí | Quà (phần trăm số lần) |
|---|---|---|
| Trứng Gà (10003), 1.876 lần | 500 Xu | Xu 250–400 (bốc đều, trung bình 326,6, không gấp đôi sau 22/11) 63,4%; 1 Búa Sửa Chữa 16,6%; 1 Kim Đan Dược 5,9%; 1 Hoàn Linh Dược 5,1%; 1 Đá cấp 3 4,6%; 1 Kim Thạch 2,0%; 1 Huyết Thạch 0,85%; 1 Băng Tâm 0,75%; 1 Trứng Linh Điểu 0,69%. Món luôn số lượng 1 |
| Trứng Linh Điểu (10004), 157 lần | 2.000 Xu | Xu 1.302–2.195 56,7%; 3–4 Búa 17,2%; 2–3 Hoàn Linh 10,2%; 2–3 Kim Đan 7,6%; 1 Đá cấp 4 3,8%; 1–2 Kim Thạch 3,2%; 1 Băng Tâm 1,3%. Không ra thú cưng |
| Trứng Thần Ưng (5), 3 lần | 5.000 Xu | 1, 1 và 2 Đá cấp 6; bảng thật chắc có nhiều phần hơn [Đoán] |
| Trứng Phượng Hoàng (6), 1 lần | 15.000 Xu | 2 Đá cấp 6 (chưa đủ để khai, chưa mở được) |

- Bảng phí `s2c/1272` đọc lại ngày 30/11 (nick cấp 121): đúng 5 món 3, 4, 5, 6, 12 với phí như trên và Trứng Thần Long 35.000 Xu. Rương, Bình Huyết Linh (Đầy) không có trong bảng: client gửi ngay, không hỏi phí. [Đo]
- Bảng cũ (1.320 lần của F3) ghi Xu 250–434 và "2 Búa, 2 Hoàn Linh, 2 Kim Đan": không thấy trong 1.876 lần (434 có lẽ lẫn dòng nhặt tiền có VIP).
- Trứng Thần Ưng (ngoài Đá cấp 6), Phượng Hoàng, Thần Long, các rương, Bình Huyết Linh (Đầy): chưa đo bảng quà (không có trong log app); server dùng bảng suy luận dưới đây (measure-todo NV10).
- Game gốc gửi `c2s/84` (Sử dụng) cho Trứng Gà cũng đập được (app Rust làm vậy, 16-upgrade.md); client gốc dùng `c2s/51`.

### Project đặt

<a id="bảng-suy-luận"></a>Phí theo `s2c/1272` [Đo]; quà theo mô tả game [Mô tả game], **tỉ lệ, số lượng và danh sách món là suy luận** (người dùng nhờ suy 04/12; bảo rương và Rương Đá Nâng Cấp giữ bảng 03/12), sửa trong `[[open]]` của `data/world.toml`. Không cho thú cưng (627–630) hay món chưa dùng được.

Cách suy cho trứng, theo khuôn hai trứng đã đo:

- Khoảng 60% số lần là phần "hoàn vốn": Xu ở Trứng Gà, Linh Điểu; ở trứng trả bằng Xu là đá (ba lần Thần Ưng, một lần Phượng Hoàng đo được đều ra Đá cấp 6, nên giữ đúng các số đo đó trong khoảng).
- Phần còn lại giống hai trứng đã đo: Búa Sửa Chữa, Hoàn Linh, Kim Đan, Kim Thạch, Huyết Thạch, Băng Tâm, số lượng tăng theo phí; thêm một phần hiếm 1–2% ra đá cao hơn một cấp. Thần Long (đắt nhất) có thêm Lông Vũ, Vuốt Quỷ.
- Giá trị trung bình mỗi lần khoảng 40–55% phí (Đá cấp N = 4^(N−1) Đá cấp 1, Đá cấp 6 ≈ 2 Kim ≈ 2.200 Xu; Trứng Gà, Linh Điểu đo được khoảng 50–55%): Thần Ưng 46%, Phượng Hoàng 42%, Thần Long 43%.
- Bình Huyết Linh (Đầy): mô tả kể nhiều món nhưng gói OpenResult chỉ mang một món, nên vẫn một phần mỗi lần; bình đầy tốn Băng Kiếm (20 Băng Tâm) và một trận Bạch Hổ, nên phần Kim Thạch / Huyết Thạch lớn (cánh cần 100 mỗi loại) và 20% ra mảnh cánh.

| Món | Phí | Cấp | Quà (phần trăm, một phần mỗi lần) |
|---|---|---|---|
| Trứng Thần Ưng (5) | 5.000 Xu | | 1–2 Đá cấp 6 62% (khớp ba lần đo); 5–6 Búa 10%; 3–4 Hoàn Linh 8%; 3–4 Kim Đan 8%; 2–3 Kim Thạch 5,5%; 1–2 Huyết Thạch 3%; 1–2 Băng Tâm 2%; 1 Đá cấp 7 1,5% |
| Trứng Phượng Hoàng (6) | 15.000 Xu | | 2–5 Đá cấp 6 55% (khớp lần đo duy nhất: 2 Đá cấp 6); 1 Đá cấp 7 18%; 8–10 Búa 7%; 5–6 Hoàn Linh 5%; 5–6 Kim Đan 5%; 3–5 Kim Thạch 4%; 2–3 Huyết Thạch 3%; 3–4 Băng Tâm 2%; 1 Đá cấp 8 1% |
| Trứng Thần Long (12) | 35.000 Xu | | 2–3 Đá cấp 7 55%; 4–6 Đá cấp 6 15%; 5–8 Kim Thạch 8%; 3–5 Huyết Thạch 6%; 4–6 Băng Tâm 6%; 1 Lông Vũ 4%; 1 Vuốt Quỷ 4%; 1 Đá cấp 8 2% |
| Bình Huyết Linh (Đầy) (17) | 0 | | 15–30 Kim Thạch 40%; 15–30 Huyết Thạch 40%; 1 Lông Vũ 10%; 1 Vuốt Quỷ 10%. Mô tả game kể nhiều món ("nhận Kim Thạch, Huyết Thạch và có cơ hội nhận Lông Vũ hoặc Vuốt Quỷ"); server cho đúng một phần như mọi trứng đã đo (lệch có chủ ý, chưa đo) |
| Rương nguyên liệu hiếm (642) | 0 | | 1 Lông Vũ 50%; 1 Vuốt Quỷ 50% ("ngẫu nhiên một Lông Vũ hoặc Vuốt Quỷ") |
| Rương Đá Nâng Cấp (730) | 0 | | 1 Đá cấp 6 70%; 1 Đá cấp 7 25%; 1 Đá cấp 8 5% |
| Lam Thiết Bảo Rương (720) | 0 | 51 | 1 trang bị +12: cấp nhân vật 51–100 bốc trong 57 món cấp 51 của `[[drop_band]]` 51–100, từ 101 bốc trong 33 món cấp 101 |
| Tử Kim Bảo Rương (721) | 0 | 101 | 1 trang bị cấp 101 +14 |
| Xích Long Bảo Rương (722) | 0 | 101 | 1 trang bị cấp 101 +16 |
| Ngân Phượng, Hoàng Kim, Huyền Lôi, Thiên Long Bảo Rương (825–828) | 0 | 151 | 1 trang bị cấp 151 +17 / +18 / +19 / +20 ([Bảo rương 151](#bảo-rương-151)) |
| Hộp Như Ý +14, +16 (837, 838) | 0 | 101 | 1 trang bị ngẫu nhiên cấp 101 +14 / +16, **chọn loại đồ** ([Hộp chọn loại đồ](#hộp-chọn-loại-đồ)) |
| Hộp Như Ý +18, +20 (839, 840) | 0 | 151 | 1 trang bị ngẫu nhiên cấp 151 +18 / +20, **chọn loại đồ** |
| Hộp Như Ý Thú Cưng (915) | 0 | | **chọn** 1 trong Slime, Chồn nhỏ, Dơi nhỏ ([Hộp chọn món](#hộp-chọn-món)) |
| Hộp Như Ý Thần Thú (916) | 0 | | **chọn** 1 trong Linh Điểu, Thần Long, Kim Thiềm, Hồ Ly, Thỏ Ngọc, Kỳ Lân, Mèo Mây, Gấu Trúc |
| Hộp Như Ý Phi Vũ (917) | 0 | | **chọn** 1 trong Cánh Tiên, Cánh Quỷ |
| Hộp Như Ý Thiên Dực (918) | 0 | | **chọn** 1 trong Cánh Phượng Hoàng, Thanh Long, Tinh Hà, Liên Hoa, Điệp Vương |
| Rương Thú Cưng (744) | 0 | | 1 Thú cưng Slime (423) 100% ([Rương thú cưng](#rương-thú-cưng)) |
| Rương Thần Thú (745) | 0 | | 1 Thú cưng Slime (423) 100% |
| Rương Phi Vũ (746) | 0 | | 1 cánh: Cánh Tiên (393) 50%, Cánh Quỷ (396) 50% ([Rương cánh](#rương-cánh)) |
| Rương Thiên Dực (747) | 0 | | 1 cánh: Cánh Phượng Hoàng (734), Cánh Thanh Long (735), Cánh Tinh Hà (736), mỗi loại 1/3 |
| Rương Cải Trang (802) | 0 | | 1 bộ cải trang (799, 800, 801 ngang nhau): dùng 7 ngày 60%, 30 ngày 30%, vĩnh viễn 10% ([Rương cải trang](#rương-cải-trang)) |
| Rương Thiên Diện (803) | 0 | | 1 bộ cải trang (799, 800, 801 ngang nhau), luôn vĩnh viễn |
| Hộp Quà Tuyết Đỏ (823) | 0 | | [Sự kiện Noel](snow.md#hộp-quà), bảng ở `[snow_event]`, không ở `[[open]]` (project đặt): Xu 35%, Đá cấp 5–7 36%, Hoàn Linh Dược, Kim Đan Dược 17%, Vé may mắn, Kim Thạch, Huyết Thạch, Rương Thú Cưng 0,8%, Rương Cải Trang 0,2%. Mở xong còn bốc riêng Khối Tuyết |
| Hộp Quà Tuyết Xanh (824) | 0 | | như trên, quà cao hơn một bậc |

Trang bị cấp 101 của bảo rương: nón 84, 87, 90, 93 (nam), 138, 141, 144 (nữ); áo 183, 186, 189, 192 (nam), 240, 243 (nữ); vũ khí 282, 288, 294, 297, 300, 303; nhẫn 381, 384, 387, 390; giày 692–695 (nam), 697, 698 (nữ); dây chuyền 712–715. Bỏ món "❓ Chưa điều tra" (135, 234, 237, 696, 699), cánh (chế tạo) và nhẫn Luyện Ngục 408. Nam có 26 món, nữ 21 món để bốc.

### Rương thú cưng

Project đặt 11/12 (người dùng: hai rương ra thú cưng, admin chọn con nào và tỉ lệ). Game gốc không có hai món này: mã 744,
745 thêm vào `data/items.json`, loại 29 như bảo rương, icon i406, i407 vẽ mới (`design/pet-chest/`).

| Luật | Server |
|---|---|
| Mặc định | Cả hai rương ra Thú cưng Slime 100% (người dùng chọn 11/12); dự định: Rương Thú Cưng cho thú thường (Slime, Chồn nhỏ, Dơi nhỏ), Rương Thần Thú cho thú vẽ mới (Linh Điểu, Thần Long, Kim Thiềm), admin tự thêm |
| Quà | Quà `item` thường, mỗi lần 1 con (`min = max = 1`: thú cưng chồng 1); ra đã khoá giao dịch như mọi quà, `lock_rate` đổi được |
| Đổi con, tỉ lệ | Admin › **Mở hộp**: hộp 744 / 745, thêm hay bớt quà món, kéo vòng % (như mọi hộp). Thú cưng nào cũng được, kể cả bỏ vào hộp khác |
| Mô tả món | "Mở ra ngẫu nhiên 1 thú cưng." / "Mở ra ngẫu nhiên 1 thần thú.": không kể tên con để admin đổi bảng không làm sai chữ |
| Nguồn | Chưa có nguồn mặc định (không rơi, không bán): admin phát qua thư, giftcode, cửa hàng, rương rơi quái |
| Thứ tự deploy | Server và client cùng lúc: client cũ không biết món 744, 745 (không tên, không icon); server cũ không mở được |
| Production đã sửa Mở hộp | Bản sửa khoá `open` thay cả `[[open]]` nên hai hộp mới không tự có: vào Mở hộp, **Thêm hộp** 744 và 745 rồi thêm quà |

### Rương cánh

Project đặt 11/12 (người dùng: hai rương cánh như hai rương thú cưng, tên Rương Phi Vũ / Rương Thiên Dực). Game gốc không
có: mã 746, 747 trong `data/items.json`, loại 29, icon i408, i409 (`design/pet-chest/`, cùng bộ với rương thú cưng).

| Luật | Server |
|---|---|
| Mặc định | Phi Vũ: Cánh Tiên hay Cánh Quỷ (+0), mỗi loại 50%. Thiên Dực: Cánh Phượng Hoàng, Thanh Long, Tinh Hà, mỗi loại 1/3 (người dùng chọn 11/12) |
| Quà | Quà `item` thường, 1 cánh mỗi lần, đã khoá. Cánh vào túi với mã bốc 0 nên `items::give` bốc mới (`gear::ensure_roll`): có đủ `[gear.wing].lines` dòng như cánh chế tạo |
| Cấp | Không đòi cấp để mở; đeo cánh vẫn theo cấp của cánh |
| Mô tả món | "Mở ra ngẫu nhiên 1 đôi cánh." / "Mở ra ngẫu nhiên 1 đôi cánh quý.": không kể tên để admin đổi bảng không làm sai chữ |
| Đổi cánh, tỉ lệ, nguồn, deploy | Như [rương thú cưng](#rương-thú-cưng): admin › Mở hộp (hộp 746 / 747); chưa có nguồn mặc định; server và client cùng lúc; production đã sửa khoá `open` thì bấm nút **+ Rương Phi Vũ #746 (mặc định)** / **#747** (12/12: trang Mở hộp hiện một nút cho mỗi hộp có trong mặc định mà bản đang chạy chưa có, thêm với bảng quà mặc định; bản `open` v202 trên production thiếu cả 744–747) |

### Bảo rương 151

Project đặt 18/12 (người dùng: thêm rương đồ cộng cao như Bảo Rương, chỉ đồ cấp 151, mọi ô, chủ game chỉnh trong admin).
Game gốc không có: mã 825 Ngân Phượng (+17), 826 Hoàng Kim (+18), 827 Huyền Lôi (+19), 828 Thiên Long (+20) Bảo Rương, loại
29, cấp mở 151, icon i443–i446.

| Luật | Server |
|---|---|
| Mặc định | Quà `gear` như Xích Long Bảo Rương: một bảng `min_level = 151` gồm 6 vũ khí 738–743 và 48 món 6 bộ 750–797 (không nhẫn Luyện Ngục 748/749), bốc đều trong các món đúng giới tính; hệ nhân vật, Hiếm, đã khoá |
| Số + | Quà tới +16 ra đúng số đó như mọi Bảo Rương. Phần quá +16 chỉ món có trần Pháp sư cao hơn nhận (`GearGift::plus_of`, `smith::item_plus_cap`, bảng `plus_cap`, `weapon_plus_cap`): trang bị cấp 151 tới +20 (từ 20/12; trước đó chỉ vũ khí), món khác +16. Hạ cả hai bảng của cấp 151 dưới số + của rương thì lúc lưu sẽ bị từ chối với lỗi ở hộp 825–828. Bảng `plus_cap` đã lưu còn tới +16 thì áo, nón, giày ra +16. Lời báo và lịch sử ghi số + thật |
| Mô tả món | "Mở ra ngẫu nhiên 1 trang bị cấp 151 +N đúng hệ, đúng giới." |
| Đổi bảng, nguồn, deploy | Admin › Mở hộp (ô "+" tới 20, quá 16 thì bảng phải có trang bị cấp 151). Chưa có nguồn mặc định. Deploy server, admin, rồi bản game mới (tên, icon); production đã sửa khoá `open` thì bấm 4 nút thêm hộp mặc định |

### Hộp chọn loại đồ

Project đặt 21/12 (chủ game: mở hộp hiện menu chọn vũ khí, nhẫn, áo…, không chọn cụ thể món; món trong loại đó bốc ngẫu nhiên; bốn mức
+14, +16, +18, +20, chỉnh được trong admin). Game gốc không có: mã 837–840 Hộp Như Ý, loại 29, icon i455–i458
(`design/pet-chest/choose_cut.py`). Code: `open::choose` (`core/src/open/choose.rs`), client `ChooseGearWindow`.

| Luật | Server |
|---|---|
| `choose = true` | Hộp có đúng một quà, là quà `gear`. Người chơi chọn loại, server bốc một món của loại đó trong bảng theo cấp, đúng giới tính; mã lặp trong bảng là nhiều phần hơn, tính trong loại đã chọn |
| Mặc định | +14, +16: cấp 101, bốn bộ cấp 101 đủ nón, áo, giày, dây chuyền, nhẫn (mỗi loại 4 món) và 6 vũ khí, 26 món mỗi giới (có cả 5 món nữ 135, 234, 237, 696, 699 mà bảo rương chưa cho). Đồ 101 trần +16 nên hai mức cao dùng đồ 151: +18, +20 cấp 151, 6 vũ khí 738–743 và sáu bộ 750–797, mỗi loại 6 món. Đều Hiếm, hệ nhân vật, đã khoá |
| Các bước | Server gửi OpenChoosers (hộp nào, có loại gì) lúc vào game và khi admin đổi bảng. Nút Mở hiện menu các loại; chọn loại, xác nhận, gửi OpenChoose kèm mã hộp: ô đã đổi thì không mở nhầm. Đóng menu thì hộp còn nguyên. Vẫn cần 3 ô trống, đủ phí (mặc định 0), không trong trận, không khi [đồ đang khoá](pin-lock.md) |
| Client cũ | Không biết menu nên gửi OpenItem hay UseItem: bị từ chối "Hãy cập nhật bản game mới nhất để chọn loại đồ trong …", không mất hộp. Mở nhiều cũng bị từ chối: mỗi hộp chọn một lần |
| Admin | Mở hộp › **Người chơi chọn loại đồ**, bật tắt cho hộp bất kỳ (tắt là bốc cả bảng như bảo rương). Hộp một bảng, đồ cùng một cấp thì hiện form gọn: cấp đồ, số +, phẩm chất, khoá (Luôn khóa / Không khóa / Ngẫu nhiên với % kéo trên vòng tròn, ghi `lock_rate`), các loại trong menu; phí, từng món, tỉ lệ bốc ở **Sửa chi tiết** |
| Nguồn, deploy | Chưa có nguồn mặc định: phát qua thư, mã quà, cửa hàng, sự kiện. Deploy server, admin, rồi bản game mới; production đã sửa khoá `open` thì bấm 4 nút thêm hộp mặc định |

### Hộp chọn món

Project đặt 27/12 (chủ game: rương cho người chơi tự chọn thú cưng, tự chọn cánh, mỗi loại hai mức, chỉnh được trong admin). Game gốc
không có: mã 915 Hộp Như Ý Thú Cưng, 916 Hộp Như Ý Thần Thú, 917 Hộp Như Ý Phi Vũ, 918 Hộp Như Ý Thiên Dực, loại 29, cùng màu thân với rương
ngẫu nhiên cùng loại 744–747 (`design/pet-chest/pick_cut.py`). Code: `open::pick_item`, `open::picks` (`core/src/open/choose.rs`), client
`PickItemWindow` (cùng file `ChooseGearWindow.cs`), `HudPickItemSpec`.

| Luật | Server |
|---|---|
| `pick = true` | Người chơi chọn đúng một quà trong bảng và nhận quà đó; `weight` bỏ qua. Mọi quà là `item` (không `gear`, không tiền 40, 42), không lặp mã, tối đa **15 quà** (`open::PICK_MAX`: cửa sổ trong game 3 hàng 5 ô, khung ngang cao 500). Không bật cùng `choose` |
| Quà | Như quà món của hộp thường: số lượng bốc trong `min..=max`, `days` (cải trang), `lock_rate` (mặc định khoá). Cánh vào túi với mã bốc 0 nên có đủ dòng như cánh chế tạo ([Rương cánh](#rương-cánh)) |
| Mặc định | 915: Slime, Chồn nhỏ, Dơi nhỏ. 916: Linh Điểu, Thần Long, Kim Thiềm, Hồ Ly, Thỏ Ngọc, Kỳ Lân, Mèo Mây, Gấu Trúc (bỏ Thần Ưng 628, Phượng Hoàng 629: chưa có hình riêng). 917: Cánh Tiên, Cánh Quỷ. 918: Cánh Phượng Hoàng, Thanh Long, Tinh Hà, Liên Hoa, Điệp Vương. Không phí, không đòi cấp |
| Các bước | Server gửi OpenPickers (hộp nào, món nào, số lượng, số ngày) ngay sau OpenChoosers: lúc vào game và khi admin đổi bảng. Nút Mở hiện cửa sổ các món (icon, tên, "(7 ngày)" hay "×2–3"); chạm một món, xác nhận, gửi OpenPick kèm mã hộp và mã món: ô đã đổi thì không mở nhầm. Đóng cửa sổ thì hộp còn nguyên. Vẫn cần 3 ô trống, đủ phí, không trong trận, không khi [đồ đang khoá](pin-lock.md) |
| Bảng vừa đổi | Món đã chọn không còn trong hộp: "Hộp này không còn món bạn chọn, hãy mở lại", không mất gì |
| Client cũ | Gửi OpenItem hay UseItem: "Hãy cập nhật bản game mới nhất để chọn món trong …", không mất hộp. Mở nhiều cũng bị từ chối |
| Admin | Mở hộp › **Người chơi chọn món**, bật tắt cho hộp bất kỳ; bật thì tắt chọn loại đồ. Hộp chọn món ẩn cột % ra, Giá trị TB, vòng %; ô kỳ vọng đổi thành "Quà đáng giá nhất người chơi chọn được" (so với phí); nút Thêm quà trang bị tắt; danh sách có nhãn "chọn món" |
| Nguồn, deploy | Chưa có nguồn mặc định: phát qua thư, mã quà, cửa hàng, sự kiện. Deploy server, admin, rồi bản game mới (tên, icon, cửa sổ chọn); production đã sửa khoá `open` thì bấm 4 nút thêm hộp mặc định |

### Rương cải trang

Project đặt 16/12 (chủ game: rương ra cải trang, có hạn dùng; hai rương thường và quý như rương thú, rương cánh). Game gốc
không có: mã 802 Rương Cải Trang (icon i414) và 803 Rương Thiên Diện (icon i415), loại 29, hình `design/pet-chest/costume_cut.py`.

| Luật | Server |
|---|---|
| Mặc định | Ba bộ 799, 800, 801 ngang nhau. Rương Cải Trang: 60% dùng 7 ngày, 30% dùng 30 ngày, 10% vĩnh viễn. Rương Thiên Diện: luôn vĩnh viễn (chủ game 19/12). Mô tả món trong client ghi "cải trang vĩnh viễn" nên đừng thêm quà có hạn vào rương này |
| `days` | Số ngày dùng của quà `item`, 1–3650, chỉ khai được cho cải trang; không khai là vĩnh viễn ([hạn cải trang](items.md#hạn-cải-trang)). Lời báo ghi "Ninja Ảnh Sát (7 ngày)" |
| Đổi bộ, tỉ lệ, số ngày | Admin › Mở hộp, hộp 802 / 803, cột Hạn dùng |
| Nguồn, deploy | Như [rương thú cưng](#rương-thú-cưng): chưa có nguồn mặc định; production đã sửa khoá `open` thì bấm nút thêm hộp mặc định sau khi deploy |

## Cấu hình

**Mặc định trong code** (04/12, người dùng nhờ): `open::defaults()` (`core/src/open/config.rs`) giữ đúng các bảng ở trên, giống hệt
`[[open]]` của `data/world.toml` (test `the_builtin_world_uses_the_code_tables`). File thế giới không khai `[[open]]` nào thì server
dùng bảng trong code, bỏ bảng có món không có trong dữ liệu (`open::usable_defaults`); khai `open = []` thì không món nào đập được;
khai bảng nào thì chỉ dùng các bảng đã khai. Đổi bảng thì sửa cả hai chỗ (test báo khi lệch).

```toml
[[open]]
item = 10003          # món đập được
fee = 500
currency = 0          # 0 Xu, 2 Kim
gifts = [
  { weight = 634, item = 40, min = 250, max = 400 },   # 40: Xu vào ví
  { weight = 166, item = 10002 },                      # min, max mặc định 1
]
```

Bảo rương: `level` và quà `gear` (viết bằng bảng TOML nhiều dòng vì bảng inline không xuống dòng được):

```toml
[[open]]
item = 720
fee = 0
currency = 0
level = 51            # cấp nhân vật thấp nhất được mở; 0 hay bỏ là không đòi

[[open.gifts]]
weight = 1

[open.gifts.gear]
plus = 12             # cường hoá của món ra
# quality = 1         # mặc định 1 (Hiếm), như đồ rơi

[[open.gifts.gear.pools]]
min_level = 51        # bảng dùng cho nhân vật cấp ≥ 51 (tới bảng sau)
items = [60, 63, 111, 277]

[[open.gifts.gear.pools]]
min_level = 101
items = [84, 138, 282]
```

**Hộp chọn loại đồ** (`choose`, xem [luật](#hộp-chọn-loại-đồ)): như bảo rương, thêm một khoá ở `[[open]]`; không khai là bốc cả bảng.

```toml
[[open]]
item = 837
fee = 0
currency = 0
level = 101
choose = true
```

**Khoá từng quà** (`lock_rate`, project đặt 10/12 theo yêu cầu người dùng): phần vạn quà ra khoá giao dịch, 10 000 luôn khoá, 0 không
khoá, ở giữa thì mỗi món bốc riêng (nhận 5 Búa với 30% thì có thể ra hai chồng, một khoá một không; `items::locked_count`, hạt là số
ngẫu nhiên thứ ba của lần đập, quà `gear` dùng số đó xoay 32 bit để không dính mã bốc chỉ số). Không khai: luôn khoá như trước. Quà
tiền (40, 42) vào ví nên không khai được (server báo lỗi). Lịch sử đập ghi riêng phần khoá và phần không khoá.

```toml
gifts = [
  { weight = 46, item = 413, lock_rate = 7000 },   # Đá cấp 3: 70% khoá, 30% không
  { weight = 20, item = 9, lock_rate = 0 },        # Kim Thạch: không khoá
]
```

Một lần mở: bảng là dòng cuối có `min_level` ≤ cấp nhân vật; lọc món mặc được của giới tính nhân vật (`appearance[0]`, món không giới tính luôn được); bốc đều. Ba số ngẫu nhiên mỗi lần đập: chọn phần quà, chọn số lượng (hay món của quà `gear`), mã bốc chỉ số.

Lúc khởi động server kiểm: món có thật và không khai hai lần, `currency` 0 (Xu) hay 2 (Kim), phí tối đa 10⁹, `level` tối đa 1.000, 1–50 phần quà, mỗi phần quà `weight` > 0, `lock_rate` 0–10 000 và không khai ở quà tiền, mỗi phần quà đúng một trong `item`, `gear`; quà `item` có thật (hay tiền 40–42), `1 ≤ min ≤ max` (tối đa 1.000.000 với tiền; với món tối đa 999 và không quá số chồng tối đa `stack` của món). Quà `gear`: không khai `min`, `max`; `plus` 0–20 (quá 16 thì phải có món lên được tới đó, tức vũ khí cấp 151), `quality` 0–3; 1–20 bảng, `min_level` tăng dần, bảng đầu không cao hơn `level` của món; mỗi bảng 1–200 món, món là trang bị (không thú cưng, không cánh) có cấp mặc không quá `min_level`, có ít nhất một món cho nam và một món cho nữ. Hộp `choose` có đúng một quà và là quà `gear`. Hộp `pick` không bật cùng `choose`, tối đa 15 quà (`PICK_MAX`), chỉ quà `item`, không tiền 40, 42, không lặp món.

**Số trong world.toml là mặc định, admin sửa được** (04/12): khoá cấu hình `open` thay cả `[[open]]` lúc chạy, màn **Mở hộp**
(`/open`, [admin.md](admin.md#mở-hộp-trang-bị-quà-lên-cấp)), kiểm như trên. Lần đập sau dùng bảng mới; lưu xong mọi người online
nhận lại bảng phí OpenFees, danh sách hộp chọn loại đồ OpenChoosers và hộp chọn món OpenPickers (client chỉ hỏi một lần lúc vào game). Cảnh báo, không chặn (`open::warnings`, chỉ với hộp khác mặc định): % ra của quà hiếm (đá cấp
≥ 5, món đập được khác, trang bị Sử Thi) gấp hơn 3 lần mặc định hay mặc định không có; kỳ vọng mỗi lần mở
(`open::expected_value`; hộp chọn món: quà đáng giá nhất, không xét % ra) cao hơn phí. Kỳ vọng tính theo Xu: Xu 1; Kim theo `[kim_exchange]`; món theo `sell`,
không có thì giá rẻ nhất ở cửa hàng NPC; món chưa có giá tính 0 và quà trang bị lấy giá trung bình các món của bảng (chưa tính
+, phẩm chất), khi đó số in là "ước".
