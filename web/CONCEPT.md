# Anh Hùng Loạn Thế — Concept landing page

## 1. Tinh thần thương hiệu

**Kiếm hiệp rực rỡ, đấu trí từng nước.** Anh Hùng Loạn Thế đưa người chơi vào một giang hồ chibi có mái ngói cong, đèn lồng ấm, hoa đào và những miền nguyên tố đầy màu sắc. Điểm nhận diện phải xuất hiện ngay từ màn đầu: đây là game nhập vai kiếm hiệp **đánh trận bằng bàn xếp kim cương match-3**.

Ba cảm xúc dẫn đường: **thích mắt khi bước vào — tò mò khi nhìn bàn đấu — muốn trở lại vì hành trình và bằng hữu**. Nhân vật chibi có thần thái anh hùng; cảnh vật tròn, gọn, sáng rõ; hiệu ứng mạnh ở điểm nhấn nhưng vẫn giữ ánh sáng mềm của assets gốc.

Nguồn hình ảnh thuộc chủ dự án theo [giấy xác nhận quyền sở hữu](../game-assets/LICENSE.txt). Bộ nền mới phục vụ truyền thông, không phải ảnh chụp màn hình hay bản đồ được xác nhận có trong game. Các vùng đất Hỏa / Lôi / Thủy là cách diễn giải mỹ thuật cho ba hệ.

### Giọng văn

- Gần gũi, lanh lợi, có khí chất kiếm hiệp. Gọi người đọc là “bạn”; dùng “giang hồ”, “bằng hữu”, “xuất chiêu” vừa đủ.
- Câu ngắn, động từ rõ: xếp, chọn, bước vào, khám phá, thử sức. Mỗi đoạn mở bằng điều người chơi được trải nghiệm.
- Hào hứng nhưng không khoe quá đà; không tự thêm lời hứa về quà, tỉ lệ rơi đồ, chế độ tổ đội, sức mạnh hay lịch boss.
- Dùng thống nhất “Hỏa / Lôi / Thủy”, “kim cương”, “boss thế giới”, “boss bản đồ”, “chợ trời”. Băng giá là ngôn ngữ hình ảnh của Thủy, không tạo thêm hệ Băng.

### Khẩu hiệu

**Chính: “Xếp kim cương, viết huyền thoại.”**

1. “Một nước xếp, một bước thành danh.”
2. “Giang hồ chibi, đấu trí từng nước.”

## 2. Ngôn ngữ hình ảnh

Nền rộng như một sân khấu: kiến trúc và chi tiết nằm ở hai bên, khoảng giữa dành cho chữ. Viền nét màu tím than hoặc nâu trầm, mảng màu rõ, bóng đổ mềm; tránh độ bóng kim loại kiểu ảnh thật. Đỏ son và vàng đèn lồng nối các phần thành cùng một thế giới, ngay cả khi màu nền đổi từ đêm tím sang ngày xanh.

Năm nền ngang không có chữ hay nhân vật. Khi triển khai trang, nhân vật hoặc quái lấy từ assets thật và đặt thành lớp riêng; tiêu đề luôn là chữ HTML. Huy hiệu dùng như dấu trang trí nhỏ hoặc nền đỡ tên game, không thay cho bàn kim cương ở phần lối chơi.

### Bảng màu

Các màu gốc dưới đây được lấy mẫu từ assets; màu ứng dụng là sắc độ đề xuất để dùng nhất quán trên giao diện.

| Màu | Hex | Nguồn / cách chọn | Vai trò |
| --- | --- | --- | --- |
| Tím đêm | `#43437F` | Bầu trời `ui/x1/bg_login.jpg` | Nền thương hiệu, Hero |
| Chàm hang sâu | `#030422` | Vùng tối `maps/10045.png` | Nền Footer, lớp phủ giúp đọc chữ |
| Vàng đèn lồng | `#ECBB5E` | Đèn trên thành trong `bg_login.jpg` | Nút chính, viền huy hiệu, điểm nhấn |
| Kem ánh trăng | `#E8CD9E` | Mặt trăng trong `bg_login.jpg` | Tiêu đề trên nền đêm |
| Đỏ cờ | `#AF3B60` | Cờ trong `bg_login.jpg` | Điểm nối giữa đêm tím và đỏ son |
| Đỏ son | `#C8493D` | Sắc ứng dụng từ cầu đỏ, cổng thành và đèn lồng | Nền nút phụ, dấu ấn kiếm hiệp |
| Ngọc lam | `#2A837E` | Mặt nước trong `unclassified/bkplay.png` | Điểm nhấn Thủy, đường viền và chi tiết |
| Xanh trời | `#5B9FE0` | Bầu trời `ui/x1/splash_portrait.jpg` | Phần Thế giới, nền sáng |
| Hồng đào | `#D27379` | Hoa đào trong `splash_portrait.jpg` | Trang trí phần làng và tính năng |
| Tím điện | `#9E19FA` | `vfx/world/wfx_89299_lightning.png` | Hệ Lôi, hào quang nhỏ |
| Xanh băng | `#B4DBF1` | `vfx/world/wfx_89299_frost.png` | Hệ Thủy, viền sáng và sương |
| Cam Hỏa | `#FF913D` | Sắc ứng dụng từ `wfx_89299_fire.png` | Hệ Hỏa, tia lửa và viên kim cương |
| Trắng ngà | `#FFF7E7` | Sắc ứng dụng từ vùng sáng của trăng và mây | Chữ chính trên nền tối, mặt thẻ |

Ưu tiên tím/chàm làm nền, vàng/kem dẫn mắt, đỏ và màu nguyên tố dùng có chọn lọc. Nút vàng dùng chữ chàm; mặt thẻ sáng dùng chữ chàm. Chữ trên tranh có lớp phủ chàm cục bộ, không phủ tối toàn bộ hình; kiểm tra tương phản khi ghép bố cục thực tế. Mỗi hệ có cả tên và biểu tượng ngọn lửa / tia sét / giọt nước để không phụ thuộc riêng vào màu.

### Chữ

- **Tiêu đề: [Phudu](https://fonts.google.com/specimen/Phudu), 700–900.** Dáng chữ chắc, gọn, vui, hợp chất chibi; dùng tên game ở 800–900, tiêu đề phần ở 700. Font có bộ ký tự tiếng Việt theo [metadata chính thức của Google Fonts](https://github.com/google/fonts/blob/main/ofl/phudu/METADATA.pb).
- **Nội dung: [Be Vietnam Pro](https://fonts.google.com/specimen/Be+Vietnam+Pro), 400–600.** Dùng 400 cho đoạn văn, 500–600 cho nút và nhãn. Font có bộ ký tự tiếng Việt theo [metadata chính thức của Google Fonts](https://github.com/google/fonts/blob/main/ofl/bevietnampro/METADATA.pb).
- Gợi ý kích thước: tên game 48–80 px ở desktop, 36–48 px trên mobile; tiêu đề phần 30–48 px; nội dung 16–18 px, giãn dòng 1,6. Chừa chiều cao cho dấu tiếng Việt, không cắt dấu bằng khung chữ quá sát.
- Dòng kiểm tra trước khi bàn giao giao diện: “Anh Hùng Loạn Thế — Hỏa, Lôi, Thủy; bằng hữu, chợ trời, xếp hạng.” Fallback: `sans-serif`; tải font với `display=swap`.

## 3. Cấu trúc trang một trang

Nhịp cuộn: **đêm mở hội → ngày khám phá → ba miền nguyên tố → bàn đấu → thử thách boss → đời sống giang hồ → tải game**. Thanh điều hướng gọn: Thế giới · Ba hệ · Lối chơi · Boss · Tính năng · Tải game. Trên điện thoại, ưu tiên một cột và một nút tải luôn dễ tìm, không che nội dung.

### 01 — Hero

**Tiêu đề:** Anh Hùng Loạn Thế  
**Khẩu hiệu:** Xếp kim cương, viết huyền thoại.

**Nội dung hiển thị:** Bước vào giang hồ chibi, nơi những trận chiến diễn ra trên bàn xếp kim cương. Khám phá ba hệ Hỏa, Lôi, Thủy và thử sức trước những boss đầy thách thức.

**Lời mời:** “Tải game” dẫn tới phần tải; “Khám phá lối chơi” dẫn tới bàn đấu.

**Hình ảnh:** `hero-night.png` tràn chiều ngang; trăng, mái cong và đèn lồng ôm lấy tên game ở giữa. `emblem.png` đặt nhỏ phía trên tên game; giữ sân đá phía dưới thoáng. Có thể ghép nhân vật thật ở hai mép khi dựng web, không đưa nhân vật trở lại file nền.

**Chuyển động:** Ánh đèn thở nhẹ trong 4–6 giây, vài đốm sáng bay chậm ở rìa. Tiêu đề hiện một lần trong 400–600 ms; nền không rung hay zoom liên tục.

### 02 — Thế giới

**Tiêu đề:** Qua cầu đỏ, mở lối giang hồ

**Nội dung hiển thị:** Từ mái thành dưới ánh trăng đến hồ sen bên những cành đào, giang hồ mở ra bằng những sắc màu thân thuộc. Đi xa hơn để khám phá cảnh mới và gặp những thử thách mới.

**Hình ảnh:** `world-day.png` mở ra khoảng nghỉ sáng sau Hero. Cầu đỏ và hoa đào tạo khung; phần nội dung nằm trên vùng trời giữa. Dùng nhịp mây núi của `lobby0.png` làm tham chiếu cho đường chuyển cảnh giữa các phần.

**Chuyển động:** Vài cánh đào rơi ở mép, mây trôi chậm. Một sprite quái nhỏ từ assets thật có thể chạy qua chân cầu bằng CSS, không đi ngang chữ và nút.

### 03 — Ba hệ phái

**Tiêu đề:** Ba hệ tỏa sắc, giang hồ bừng sáng

**Nội dung hiển thị:** Hỏa rực rỡ, Lôi chớp sáng, Thủy trong xanh — ba dấu ấn làm nên sắc màu của những trận chiến. Khám phá từng hệ để tìm cảm hứng cho hành trình của bạn.

| Hệ | Tiêu đề thẻ | Nội dung hiển thị | Hình ảnh và chuyển động |
| --- | --- | --- | --- |
| Hỏa | Rực lửa giữa giang hồ | Sắc lửa cuộn quanh mỗi đường chiêu, thắp lên khí thế giữa trận đấu. | `realm-fire.png`; viền cam, ngọn lửa; dùng frame VFX Hỏa thật làm điểm nhấn ngắn khi chọn thẻ. |
| Lôi | Sấm động tầng mây | Ánh điện tím xé màn mây, để mỗi lần xuất chiêu đều mang sắc thái đầy uy lực. | `realm-thunder.png`; viền tím, tia sét; một vệt sáng chạy dọc mép, tránh chớp trắng toàn màn hình. |
| Thủy | Sắc xanh giữa băng hồ | Làn nước và ánh băng xanh mở ra một miền giang hồ trong trẻo, huyền ảo. | `realm-water.png`; viền ngọc lam, giọt nước; sương và hạt băng trôi nhẹ ở chân thẻ. |

**Bố cục:** Ba thẻ ngang trên desktop, xếp dọc trên mobile; chọn thẻ để xem nền lớn và đoạn mô tả tương ứng. Tên hệ luôn hiển thị, không bắt người dùng rê chuột mới đọc được. Chuyển nền bằng hòa mờ khoảng 300 ms; giữ vị trí nội dung ổn định.

**Ghi chú biên tập:** “Ba hệ phái” là tên phần theo brief; nội dung gọi là “ba hệ”. Không suy diễn đây là ba lớp nhân vật hoặc tự gán hồi máu, tốc độ, sát thương, quan hệ khắc chế khi chưa có dữ liệu xác nhận.

### 04 — Lối chơi

**Tiêu đề:** Bàn kim cương, trận đấu của bạn

**Nội dung hiển thị:** Quan sát bàn đấu, xếp kim cương và đưa trận chiến tiến lên qua từng nước đi. Chất nhập vai kiếm hiệp kết hợp lối chơi match-3 để mỗi trận đều có điều đáng cân nhắc.

**Hình ảnh:** Bàn kim cương là tâm điểm, lớn và rõ hơn các chi tiết trang trí. Ghép ảnh hoặc video gameplay thật với nhân vật, đối thủ và hiệu ứng đúng game; khung bao gợi đá thành và viền vàng. Trên mobile đặt bàn đấu trước đoạn giải thích để người xem hiểu cơ chế ngay.

**Chuyển động:** Đoạn minh họa ngắn đi theo thứ tự “Quan sát bàn đấu → Xếp kim cương → Theo dõi trận chiến”. Chỉ mô phỏng thao tác và kết quả đã kiểm chứng trong game; nếu chưa có bản ghi thì dùng khung tĩnh có nhãn “Minh họa lối chơi”. Có nút “Xem lại”, không buộc chơi thử hay tự động phát âm thanh.

### 05 — Boss

**Tiêu đề:** Gặp boss lớn, thử bản lĩnh

**Nội dung hiển thị:** Boss bản đồ chờ bạn trên đường khám phá; boss thế giới mở ra những thử thách khác của giang hồ. Bước vào trận, quan sát bàn kim cương và thử sức với từng đối thủ.

**Hình ảnh:** Hai khung ghi rõ “Boss bản đồ” và “Boss thế giới”, dùng đúng sprite tương ứng sau khi đối chiếu dữ liệu game. Nền hang xanh từ `realm-water.png` tạo chiều sâu, ánh vàng mảnh giữ liên hệ thương hiệu. Dành khoảng riêng cho boss và khoảng riêng cho chữ.

**Chuyển động:** Sprite boss chạy vòng idle hoặc động tác xuất chiêu ngắn bằng CSS theo frame thực tế; chỉ hoạt động khi phần này trong khung nhìn. Một vòng sáng dưới chân giúp tách boss khỏi nền. Không dùng số HP, lịch xuất hiện hoặc phần thưởng giả để trang trông “đang trực tiếp”.

### 06 — Tính năng

**Tiêu đề:** Giang hồ còn có bằng hữu

**Nội dung hiển thị:** Ngoài những trận đấu, hãy dành thời gian cho bằng hữu, ghé chợ trời và xem vị trí của mình trên bảng xếp hạng. Thư và mã quà tặng cũng có chỗ riêng trên hành trình của bạn.

| Tính năng | Tiêu đề thẻ | Nội dung hiển thị | Ý tưởng hình ảnh |
| --- | --- | --- | --- |
| Bạn bè | Thêm bằng hữu, thêm niềm vui | Kết bạn để hành trình giang hồ có thêm những gương mặt thân quen. | Hai chân dung chibi từ assets thật trong khung tròn. |
| Thư | Có thư gửi đến bạn | Mở hộp thư để xem những nội dung được gửi đến. | Phong thư và dấu son, không hiện thông báo giả. |
| Chợ trời | Ghé chợ, tìm món vừa ý | Dạo chợ trời và khám phá các món đồ đang được bày bán. | Sạp nhỏ mái đỏ cùng vật phẩm thật của game. |
| Mã quà tặng | Nhập mã, mở niềm vui | Dùng mã quà tặng hợp lệ trong game để nhận quà theo điều kiện của mã. | Hộp quà viền vàng; không tự tạo mã hoặc số quà. |
| Bảng xếp hạng | Xem tên mình trên bảng | Theo dõi bảng xếp hạng và đặt mục tiêu cho chặng đường tiếp theo. | Bảng gỗ và huy hiệu; dùng dữ liệu thật nếu hiển thị thứ hạng. |

**Bố cục:** Năm thẻ cân đối trên nền sáng gợi giấy ngà; phần dưới thấp thoáng cây, mái ngói của `world-day.png`. Mỗi thẻ có một biểu tượng và một câu, không dồn thành danh sách dài trong đoạn văn.

**Chuyển động:** Thẻ nhấc nhẹ 3–4 px khi hover hoặc focus; biểu tượng thư mở nắp, hộp quà lóe sáng một lần. Trên cảm ứng, mọi nội dung hiện sẵn; không cần hover để hiểu tính năng.

### 07 — Tải game

**Tiêu đề:** Giang hồ đang đợi nước đi của bạn

**Nội dung hiển thị:** Bắt đầu hành trình trong Anh Hùng Loạn Thế và khám phá những trận chiến trên bàn kim cương. Chọn bản tải phù hợp để bước vào giang hồ.

**Lời mời:** “Tải game” hoặc tên nền tảng đúng với bản phát hành đã có.

**Hình ảnh:** Trở lại nền `hero-night.png`, dùng vùng trời thoáng làm sân khấu cho lời mời cuối. Huy hiệu vàng đỏ đặt trên tiêu đề; các nút tải nằm thành một nhóm rõ ràng. Chỉ hiện huy hiệu cửa hàng, QR và liên kết tải khi có địa chỉ chính thức; chưa có thì ghi “Thông tin tải game sẽ được cập nhật”, không đặt nút dẫn tới địa chỉ giả.

**Chuyển động:** Một lượt sáng mềm trên viền nút khi phần tải xuất hiện. Sau đó giữ yên để người dùng dễ chọn và quét QR nếu có.

### 08 — Footer

**Tiêu đề:** Anh Hùng Loạn Thế

**Nội dung hiển thị:** Giang hồ chibi, đấu trí từng nước. Hẹn gặp bạn trong Anh Hùng Loạn Thế.

**Hình ảnh:** Nền chàm hang sâu, đường mái thành tím và một đèn lồng nhỏ. Tên game, thông tin chủ thể phát hành và các liên kết Hỗ trợ / Điều khoản / Quyền riêng tư chỉ dùng nội dung, địa chỉ đã được cung cấp.

**Chuyển động:** Giữ tĩnh để kết thúc trang nhẹ nhàng. Liên kết “Về đầu trang” có trạng thái focus rõ.

## 4. Chỉ dẫn chuyển động và bố cục khi triển khai

- **Sprite quái:** Đọc metadata của sprite trước để biết thứ tự frame, kích thước cắt và điểm neo. Nếu các frame đều nhau trên một hàng, dùng `background-position` với `steps(số-frame)` và khung nhìn đúng kích thước một frame; dùng lớp bọc riêng để quái chạy qua cảnh bằng `transform`. Khoảng 8–12 frame/giây là nhịp thử ban đầu, điều chỉnh theo animation gốc.
- **Atlas không đều:** Ba tấm `wfx_89299_fire.png`, `wfx_89299_lightning.png`, `wfx_89299_frost.png` có frame kích thước khác nhau; không chia lưới đều bằng mắt. Dùng tọa độ và điểm neo từ dữ liệu thật, hoặc chuẩn hóa frame ở bước triển khai sau. Không hiển thị cả sprite sheet như một hiệu ứng.
- **Điểm nhấn:** Ưu tiên một chuyển động chính mỗi khung nhìn. Dừng animation khi ra ngoài màn hình; hỗ trợ `prefers-reduced-motion` bằng frame tĩnh, không parallax và không cuộn cưỡng bức.
- **Vùng đặt chữ:** Năm nền chừa khoảng giữa; nên đặt headline trong khoảng 30–70% chiều ngang và 20–50% chiều cao. Khi cần nhiều chữ, đặt đoạn dài lên mặt thẻ riêng thay vì che hết tranh.
- **Mobile:** Cắt nền có chủ đích để giữ khoảng trời thoáng. Các miền nguyên tố nên hiện ảnh 16:9 riêng phía trên thẻ; tránh ép toàn cảnh vào một nền dọc rồi mất hết đền, cầu và thác.
- **Phân cấp:** Mỗi phần có một tiêu đề, một đoạn giới thiệu ngắn, một điểm nhìn chính. Nút tải lặp ở Hero và phần tải; chữ và nút luôn là lớp giao diện riêng, không được đóng vào PNG.

## 5. Đặc tả bộ ảnh đã tạo

**Công cụ:** `image_gen` tích hợp; tạo riêng từng ảnh, không dùng CLI/API dự phòng. Hero được vẽ lại trực tiếp từ `bg_login.jpg`; các ảnh còn lại được tạo mới theo đặc tả và phong cách các assets trong hội thoại. Dưới đây là bản tiếng Việt của bộ chỉ dẫn tạo ảnh đã dùng.

**Chỉ dẫn chung:** Minh họa game kiếm hiệp chibi 2D, nét viền sạch có màu, hình khối gọn, màu tươi, tô bóng mềm; không ảnh thật, không 3D. Nền phong cảnh ngang 16:9, chi tiết tập trung hai bên và phần dưới, vùng giữa khoảng 45% thoáng để chèn tiêu đề bằng HTML. Không chữ, ký tự, logo, watermark, giao diện, người, nhân vật, sinh vật hoặc tượng.

1. **`hero-night.png`:** Vẽ lại cảnh `bg_login.jpg`, xóa toàn bộ sáu nhân vật và vũ khí; phục hồi nền thành, sân đá phía sau. Giữ trời đêm tím, trăng tròn phía trên bên phải, đèn lồng đỏ, mái cung điện cong ở mép, núi xa phân lớp và sân đá phía trước; ánh đèn ấm, khoảng giữa yên và rộng.
2. **`realm-fire.png`:** Miền Hỏa có núi lửa, dòng dung nham cam ở rìa dưới, đền đá đỏ son mái cong viền vàng trên vách bên cạnh. Đá đỏ than, trời mận chín, sương xa và ánh dung nham mềm; vùng trời giữa ít chi tiết, không lửa hoặc vật thể lớn chắn tiêu đề.
3. **`realm-thunder.png`:** Đỉnh núi tím trên biển mây, chùa mái tím xanh viền vàng bên vách, sét xanh trắng ở hai rìa. Đá tiền cảnh gọn, cửa chùa sáng ấm, ánh sáng dịu; vùng giữa là trời và sương tím thoáng, sét không cắt qua vùng chữ.
4. **`realm-water.png`:** Hồ băng ngọc lam trong hang xanh rộng, gợi nhũ băng, cột băng và sương thấp của `map 10045`. Băng ôm các góc, thác trắng xanh bên phải đổ vào vùng nước nối với mặt hồ, núi tuyết xa; giữa là sương xanh và mặt hồ yên, không cột băng lớn che chữ.
5. **`world-day.png`:** Làng kiếm hiệp ban ngày theo tinh thần `bkplay` và `splash_portrait`: cầu gỗ đỏ qua hồ sen, hoa đào ôm hai mép, nhà mái ngói xanh tường kem, đường đá, cỏ và thành xa dưới núi ngọc. Trời xanh rộng giữa tranh, nắng mềm, kiến trúc và hoa tập trung hai bên và phía dưới.
6. **`emblem.png`:** Huy hiệu tròn nhìn chính diện, viền vàng dày với họa tiết mây cuộn, lòng đỏ son trống, nét hoạt hình gọn, ánh vàng tô mềm. Không chữ hay ký hiệu; có khoảng đệm quanh huy hiệu. Yêu cầu nền khóa màu xanh phẳng để tách nếu cần; kết quả công cụ trả về đã có alpha trong suốt nên giữ alpha và thu về 1024 × 1024.

**Hoàn thiện:** Năm ảnh nền do công cụ trả về ở 1672 × 941 px; cắt rất nhẹ ở mép về 1664 × 936 px để đạt đúng 16:9, không kéo giãn. Huy hiệu được thu từ 1254 × 1254 px về 1024 × 1024 px. Đã xem từng ảnh để kiểm tra nội dung, vùng giữa thoáng, không chữ và không nhân vật; kiểm tra định dạng, kích thước và alpha của file cuối.

## 6. Danh sách file ảnh đã tạo và kích thước

| File | Kích thước | Tỉ lệ | Định dạng / nền | Vị trí dùng |
| --- | --- | --- | --- | --- |
| [web/public/art/hero-night.png](public/art/hero-night.png) | 1664 × 936 px | 16:9 | PNG RGB, nền kín | Hero, Tải game |
| [web/public/art/realm-fire.png](public/art/realm-fire.png) | 1664 × 936 px | 16:9 | PNG RGB, nền kín | Hệ Hỏa |
| [web/public/art/realm-thunder.png](public/art/realm-thunder.png) | 1664 × 936 px | 16:9 | PNG RGB, nền kín | Hệ Lôi |
| [web/public/art/realm-water.png](public/art/realm-water.png) | 1664 × 936 px | 16:9 | PNG RGB, nền kín | Hệ Thủy, nền phần Boss |
| [web/public/art/world-day.png](public/art/world-day.png) | 1664 × 936 px | 16:9 | PNG RGB, nền kín | Thế giới, Tính năng |
| [web/public/art/emblem.png](public/art/emblem.png) | 1024 × 1024 px | 1:1 | PNG RGBA, nền trong suốt | Huy hiệu trang trí (đã bỏ: trang dùng icon của game) |

## 7. Ảnh hero

Hero dùng [hero-game.png](public/art/hero-game.png) (1664 × 936 px, 16:9) trên màn rộng và
[hero-game-portrait.png](public/art/hero-game-portrait.png) (936 × 1664 px, 9:16) trên điện thoại. Cảnh "Bình minh nơi sơn
môn": quảng trường đá trên núi, biển mây, thác nước, hoa đào, cầu đỏ, cổng tam quan, hạc bay, bốn viên kiếm, tim, âm dương,
đào phát sáng lơ lửng. Bản ngang chia nhân vật hai cụm (ba trái, bốn phải), chừa 40% chiều ngang ở giữa cho tiêu đề; bản dọc
dồn cả nhóm xuống 45% dưới ảnh.

Bảy nhân vật là nhân vật của game: ghép từ sprite trong `game-assets/characters` bằng `node scripts/compose-character.mjs`
(động tác đứng, khung đầu), rồi đưa Codex làm mẫu để vẽ lại thành tranh, giữ màu tóc, áo và vũ khí:

| Nhân vật | Mặt | Tóc / mũ (màu tóc) | Áo | Vũ khí |
|---|---|---|---|---|
| Nam hệ Hỏa | 60300 | 92400 (`#d84a2a`) | 74300 | 89300 |
| Nữ hệ Lôi | 60100 | 97400 (`#8a4ae8`) | 78200 | 82600 |
| Nam hệ Thủy | 60200 | 94000 (`#40406a`) | 74000 | 83100 |
| Nữ hệ Thủy | 60000 | 96100 (`#2a9ad8`) | 76200 | 83200 |
| Nữ hệ Hỏa | 60800 | 95800 (`#e8742a`) | 75800 | 81100 |
| Nam tóc tím có sừng | 60700 | 94100 (`#4a3a7a`) | 74100 | 80900 |
| Du hiệp nón lá | 60500 | 90200 (`#8a6a3a`) | 71600 | 81800 |

Hai bản trước đã thay: hoàng hôn đồi cờ lau với sáu anh hùng của màn đăng nhập, và bình minh với nhân vật tự thiết kế (không
phải nhân vật của game).
