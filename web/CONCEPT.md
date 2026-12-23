# Thập Nhị Sứ Quân: concept trang giới thiệu

Trang web của game Thập Nhị Sứ Quân (tên cũ: Anh Hùng Loạn Thế). Giao diện làm lại toàn bộ ngày 23/12/2026: tên mới, tranh
mới, bố cục khác hẳn bản cũ. Mã nguồn và cách chạy ở [README.md](README.md).

## 1. Tinh thần và giọng văn

**Giang hồ chibi giữa thời loạn mười hai sứ quân.** Người chơi là một anh hùng nhỏ, tụ họp bằng hữu dưới một lá cờ, lập sứ
quân và tranh mười hai châu. Trang chỉ giới thiệu game là gì; không liệt kê số liệu, bản đồ, quái hay cho chơi thử.

- Gọi người đọc là "bạn". Câu ngắn, động từ rõ: tụ họp, khởi binh, giữ châu, lên đường.
- Chỉ nói điều server đã có (`game-server/docs/rules/`). Không ghi giờ, số lượt, quà hay lịch: quản trị chỉnh được.
- Không ghi lời "miễn phí", "phi thương mại", "không nạp tiền". Cảnh báo lừa đảo thì giữ.
- Chữ viết mới hoàn toàn, không dùng lại câu, khẩu hiệu hay tiêu đề của web cũ.
- Tên game viết đủ "Thập Nhị Sứ Quân"; ở tiêu đề lớn chia hai dòng "Thập Nhị" / "Sứ Quân". Khẩu hiệu: "Mười hai sứ quân,
  một cõi giang sơn".

## 2. Ngôn ngữ hình

**Tranh khắc gỗ trên giấy dó.** Nền giấy ngà xen nền xanh núi đêm; viền mực đậm 2,5 đến 3 px; bóng đổ cứng lệch góc phải
dưới (không quầng sáng mềm, không kính mờ); mặt nút và thẻ phẳng một màu. Cờ đuôi nheo là họa tiết lặp lại: dấu đầu dòng,
nhãn "Tải game", mép răng cưa chỗ nền tối chuyển sang nền giấy.

### Bảng màu (`src/app/globals.css`)

| Tên | Hex | Dùng cho |
| --- | --- | --- |
| Xanh núi đêm | `#061517`, `#091c1e`, `#0e282b` | cột điều hướng, phần tối, chân trang |
| Giấy dó | `#f8f1e0`, mặt thẻ `#fffaf0` | nền sáng của trang chủ và các trang tài khoản |
| Mực | `#132526`, mực nhạt `#46605d` | chữ và viền trên nền giấy |
| Vàng đồng | `#ffe9a8`, `#fbcd62`, `#f2b23a` | nút chính, chữ tiêu đề trên nền tối, viền thẻ tối |
| Đỏ son | `#d9432b`, đậm `#a32a17` | nhãn, dấu nhấn, bóng đổ của tranh |
| Ba hệ | Hỏa `#e4572e`, Lôi `#7a4fd6`, Thủy `#1f9bb5` | viền và nhãn của ba tấm tranh hệ |

### Chữ

- Tiêu đề và tên game: [Grenze](https://fonts.google.com/specimen/Grenze) 700 đến 900 (có đủ dấu tiếng Việt). Tên game ở
  hero tô chuyển sắc vàng đồng, viền nâu sẫm tròn góc làm bằng 16 bóng chữ, thêm một bóng lệch xuống.
- Nội dung: [Be Vietnam Pro](https://fonts.google.com/specimen/Be+Vietnam+Pro) 400 đến 700, cỡ 17 px (16 px trên điện thoại).

### Điều hướng

Màn rộng (từ 1100 px): một cột dọc cố định ở mép trái, gồm icon và tên game, mục lục, nút tài khoản, nút Tải game. Màn hẹp:
một thanh cố định ở đáy với nút Tải game là đĩa vàng nhô lên ở giữa; "Mục lục" mở bảng các phần. Không có thanh ngang ở
đầu trang, không có nút nổi ở mép màn hình và không có hộp thoại tự bật.

## 3. Cấu trúc trang chủ

| Phần | Nền | Bố cục |
| --- | --- | --- |
| Hero | tranh `hero` | chỉ có tên game và một dòng khẩu hiệu, bên trái trên nền trời có lớp sương sáng; bảy nhân vật bên phải. Điện thoại: tên ở trên, tranh dọc neo đáy. Không nút, không đoạn văn |
| Dải tải game | thẻ giấy | nằm vắt giữa hero và phần kế: nhãn cờ đỏ, bốn nền tảng một hàng, nhãn tuổi |
| Giới thiệu | giấy | tiêu đề bên trái, hai đoạn lời bên phải sau một vạch đỏ |
| Sứ quân | tranh `camp` phủ tối | bốn thẻ đánh số (lập sứ quân, tiễu phỉ, công thành, tranh bá), dưới là hàng mười hai lá cờ mang tên mười hai châu |
| Ba hệ | giấy | ba tấm tranh đứng cạnh nhau, tấm đang chọn mở rộng và hiện lời tả (radio, không cần JS) |
| Tính năng | giấy | trang sổ hai cột, mỗi dòng một việc có số thứ tự, không đóng thẻ |
| Hỏi đáp | giấy | tiêu đề bên trái, các câu hỏi mở đóng bên phải, cuối là cảnh báo lừa đảo |
| Tải game | tranh `night` | huy hiệu, tiêu đề, bốn nút tải, đăng ký, mạng xã hội, canh giữa |

Các trang tài khoản (`/dang-ky`, `/dang-nhap`, `/quen-mat-khau`, `/tai-khoan`) và pháp lý: cùng điều hướng, một
dải tranh `night` mang tiêu đề, mép dưới răng cưa, nội dung là các thẻ giấy viền mực nằm đè lên mép dải tranh.

## 4. Tranh

Mọi tranh do Codex (model `gpt-6.3-astra`, công cụ tạo ảnh tích hợp) vẽ ngày 23/12/2026, mỗi tấm một lần chạy
`codex exec -m gpt-6.3-astra -s workspace-write -i <ảnh mẫu> - < prompt.txt`, rồi thu về đúng cỡ và lưu WebP.

**Chỉ dẫn chung:** tranh 2D cho game chibi, nét viền sạch có màu (sắc tối của màu tô, không đen tuyền), màu tươi nhưng tự
nhiên, tô bóng mềm, một hướng sáng; không ảnh thật, không 3D, không hạt, không nhòe, không lóa. Bối cảnh: miền Bắc Việt Nam
thế kỷ 10, núi đá vôi phủ xanh, sông uốn, đồng lau, trại gỗ có hàng rào cọc, mái tranh và mái ngói sẫm, trống đồng. Cờ là cờ
vải trơn. Không chữ, không ký tự, không logo.

| File | Cỡ | Nội dung |
| --- | --- | --- |
| `hero.webp` | 1664 × 936 | Bình minh trên thung lũng. Nửa phải: bảy nhân vật trên mỏm đá cỏ giữa đám lau, mỗi người cầm vũ khí của mình, sau lưng có hai lá cờ vải vàng và lục. Nửa trái để thoáng cho chữ: trời, núi xa, sông và vài trại nhỏ. Không ai cầm cờ. |
| `hero-tall.webp` | 936 × 1872 | Cùng cảnh cho điện thoại: 40% trên là trời thoáng, bảy nhân vật đứng hai hàng ở nửa dưới. |
| `camp.webp` | 1664 × 936 | Doanh trại sứ quân lúc chiều: cổng gỗ và chòi canh bên trái, lều chỉ huy đỏ kem bên phải, trống đồng, giá giáo, hình nộm rơm. |
| `night.webp` | 1664 × 936 | Trại đêm bên sông dưới trăng tròn: lau, thuyền, đuốc, đèn lồng; giữa tranh là trời đêm yên. |
| `realm-fire.webp`, `realm-thunder.webp`, `realm-water.webp` | 1664 × 936 | Ba miền Hỏa (núi lửa, dung nham, trại cờ đỏ), Lôi (đỉnh núi trên biển mây giông), Thủy (hồ ngọc, làng nhà sàn, thác). |
| `flags.webp` | 1824 × 260 | Mười hai lá cờ đuôi nheo, mỗi lá một màu và một hình (mặt trời, lửa, sao, bông lúa, lá tre, sóng, mây, trăng, sét, núi, trống, dấu chân hổ), tô tay hai tông phẳng với nét mực nâu. Vẽ trên nền hồng phẳng rồi tách nền, xếp một hàng. |
| `crest.webp` | 512 × 512 | Huy hiệu: mặt trống đồng có sao mười hai cánh, hai ngọn giáo bắt chéo phía sau, dải lụa đỏ phía dưới. |

Bản đầu của tranh hero có nhân vật tóc đỏ cầm cây cờ lau; chủ game yêu cầu bỏ hẳn cờ lau nên Codex sửa lại trên chính tấm đó
(chế độ sửa ảnh: chỉ gỡ cây cờ, giữ nguyên phần còn lại). Huy hiệu cũng đổi hai cây cờ lau thành hai ngọn giáo.

## 5. Nhân vật trong tranh hero

Bảy nhân vật là nhân vật của game: ghép từ sprite trong `game-assets/characters` bằng `node scripts/compose-character.mjs`
(động tác đứng, khung đầu), xếp thành một tấm mẫu rồi đưa Codex vẽ lại thành tranh, giữ màu tóc, áo và vũ khí:

| Nhân vật | Mặt | Tóc / mũ (màu tóc) | Áo | Vũ khí |
|---|---|---|---|---|
| Nam hệ Hỏa | 60300 | 92400 (`#d84a2a`) | 74300 | 89300 |
| Nữ hệ Lôi | 60100 | 97400 (`#8a4ae8`) | 78200 | 82600 |
| Nam hệ Thủy | 60200 | 94000 (`#40406a`) | 74000 | 83100 |
| Nữ hệ Thủy | 60000 | 96100 (`#2a9ad8`) | 76200 | 83200 |
| Nữ hệ Hỏa | 60800 | 95800 (`#e8742a`) | 75800 | 81100 |
| Nam tóc tím có sừng | 60700 | 94100 (`#4a3a7a`) | 74100 | 80900 |
| Du hiệp nón lá | 60500 | 90200 (`#8a6a3a`) | 71600 | 81800 |
