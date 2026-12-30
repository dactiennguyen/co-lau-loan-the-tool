Nhận xét màu của 8 quái mới

Cảm giác “rất AI” chủ yếu đến từ cách mô phỏng ánh sáng. Da, vải, bùn, nấm và kim loại đều được làm căng bóng gần giống nhau. Nhiều khối có tâm sáng, rìa tối, đốm trắng và một vệt sáng sát mép. Khi đứng cạnh nhau, chúng giống một bộ tượng nhựa được chiếu đèn studio. Đây là nhận xét về diện mạo, không phải bằng chứng về công cụ tạo ảnh.

Bộ gốc không hoàn toàn tô phẳng. Cóc số 5 và 11 có chuyển màu mềm; cua số 6 có bóng mạnh; nhiều quái tím, hồng, lửa rất bão hòa. Điểm khác là mảng màu chính vẫn rõ, bóng ít vụn, độ bóng thay đổi theo vật liệu. Người số 2, 3, 7 và cá sấu số 10 là mốc tốt để chỉnh bộ mới. Hai nhân vật có dấu * chỉ dùng tham khảo, không tính vào tám quái cần sửa.

Các hex và tỷ lệ dưới đây là mục tiêu đề xuất, không phải số đo đã lấy mẫu từ ảnh. Khi duyệt, đặt sprite trên cùng nền xám trung tính và ở cùng chiều cao khoảng 150 px. Nền xanh xám của bảng mới và nền xám của bảng gốc làm cảm nhận màu khác nhau. Không dùng số pixel của hai bảng đang hiển thị để so độ dày nét trực tiếp.

1. Độ bão hòa và độ sáng

Không nên giảm bão hòa cả bộ. Đỏ, vàng và các điểm sáng đang khá gắt; xanh lá lại ngả ô-liu, đục hơn cá sấu gốc. Mảng kem và da bị phủ nhiều ánh vàng. Quái mới thường đi từ gần trắng xuống bóng rất tối ngay trên một khối nhỏ. Vì thế chúng có vẻ bóng dù màu nền không quá rực.

| Nhóm màu | Điều nhìn thấy | Mục tiêu chỉnh |
| --- | --- | --- |
| Đỏ | Mũ nấm đỏ kiểu sơn bóng. Đầu rắn đỏ có đốm sáng gần trắng. Không phải mọi vùng đỏ đều quá bão hòa. | Dùng đỏ nền `#CC4946`, bóng `#963B42`, sáng `#E97869`. Giữ độ rực ở mảng chính; giảm bão hòa khoảng 10% riêng vùng đỏ sáng nếu vẫn chói. Bỏ ánh trắng trên da rắn. |
| Xanh lá | Cá sấu và lá trên đầu quái bùn thiên vàng nâu. Các gờ sáng màu kem làm xanh trông như đồng cũ. Cá sấu gốc số 10 xanh vàng tươi và đọc mảng rõ hơn. | Cá sấu: nền `#79AC32`, bóng `#47752B`, sáng `#ACD553`. Nâng sắc xanh ở vùng nền, không chỉ tăng độ sáng. Lá có thể trầm hơn nhưng bỏ ánh vàng kim. |
| Teal, xanh ngọc | Cóc có điểm sáng trắng xanh trên trán, vai và chân. Cánh ong, áo pháp sư cũng có độ bóng tương tự. Vấn đề chính là ánh sáng, không phải màu teal tự nó sai. | Nền `#429EAA`, bóng `#2B6978`, sáng `#80C5CA`. Giữ nền đủ rõ; thay các vệt gần trắng bằng xanh ngọc nhạt. Vải pháp sư dùng sắc tối hơn. |
| Vàng, vàng kim | Mắt, bụng ong, bụng rắn chúa, vương miện và đồ trang trí cùng tranh độ sáng. Dải trắng–vàng–cam tối làm nhiều chi tiết trông như mạ kim loại. | Vàng thường dùng `#E5BB46`; kim loại dùng nền `#D6AA42`, bóng `#936234`, sáng `#F2D87D`. Dành vàng rực nhất cho mắt và một điểm nhấn của boss. |
| Đen | Rắn chúa có lõi gần đen nhưng nhiều phản chiếu xanh thép lớn. Nó đọc như giáp kim loại. Báo đen gốc số 60 vẫn có ánh xám, nhưng mảng đen lớn hơn và ít lấp lánh. | Nền `#303541`, bóng `#1D2029`, sáng `#515D6B`. Giữ ít nhất khoảng 65% phần thân đen ở màu nền; bỏ phản chiếu trắng xanh kéo dài. |
| Da, bùn | Quái bùn có trán, bắp tay, bụng, đầu gối đều sáng bóng. Hốc và từng nốt sần lại có quầng nâu tối. Da nhìn vàng cam, tròn như bánh phủ men. | Bùn: nền `#B88758`, bóng `#865B43`, sáng `#D5AA76`. Da người có thể dùng `#E5B181`, bóng `#B97859`, sáng `#F1CDA0`. Không dùng cùng mức bóng cho bùn và da. |
| Kem, trắng ngà | Bụng cóc, bụng cá sấu và thân nấm có tâm sáng gần trắng, mép chuyển vàng nâu. Từng đốt bụng bị làm phồng riêng. | Nền `#E8D7A2`, bóng `#B9A06D`, sáng `#F3E7C5`. Giữ mảng kem rộng. Không tô một đốm trắng riêng trên mỗi đốt. |

2. Cách đổ bóng

Ở bộ gốc, mỗi khối nhỏ thường đọc thành khoảng 2–3 mảng: nền, bóng, đôi khi thêm sáng. Khối lớn hoặc vật liệu bóng có thể đọc thành 3–4 mảng, kể cả một vùng chuyển mềm. Đây là số mảng nhìn thấy, không phải số màu pixel; gradient và khử răng cưa vẫn tạo nhiều màu trung gian.

Bộ mới thường đọc thành khoảng 4–6 lớp trên một khối: nền, bóng chính, bóng hốc, sáng mềm, đốm lóe và đôi khi ánh sát mép. Điều này rõ ở đầu cóc, cá sấu và thân rắn chúa. Nhiều khối còn chuyển sáng liên tục như phun màu bằng cọ mềm.

Mục tiêu là 3 tông cho da, vải, lá, bùn và nấm. Khoảng 65–75% diện tích mỗi mảng là nền, 20–30% là bóng, tối đa 5–10% là sáng. Đây là điểm bắt đầu, không phải khuôn bắt buộc cho mọi bộ phận. Tóc, mắt, chất lỏng và kim loại có thể có thêm một tông.

Bóng nên thành mảng có hình rõ dưới cằm, dưới tay, dưới mũ và ở phía khuất sáng. Tránh làm tối đều quanh chu vi rồi làm sáng giữa khối. Cách đó khiến mỗi bộ phận giống một viên kẹo riêng. Nếu giữ chuyển mềm, giới hạn ở một vùng rộng trên khối lớn; không phun màu quanh mọi ngón tay, đốt bụng và nốt sần.

Đốm phản chiếu trắng đang quá phổ biến. Mũ nấm có nhiều hình bầu dục trắng; cần phân biệt chấm hoa văn với ánh lóe. Giữ chấm hoa văn, nhưng tô phẳng chúng. Bỏ phần lóe thừa trên nền đỏ. Trên cóc, giảm tổng diện tích đốm phản chiếu ít nhất 60%; trên cá sấu, lá và bùn, giảm khoảng 80–100%. Các mức này chỉ tính đốm lóe, không tính mảng sáng thông thường.

Giữ chấm sáng trong mắt. Giọt độc và bình thuốc được phép bóng. Trên kim loại, chỉ cần một nét lóe nhỏ ở một cạnh hướng sáng. Với vật liệu lì, dùng mảng sáng cùng họ màu, không dùng trắng. Loại bỏ phần lớn ánh xanh trắng sát mép thân rắn chúa; các vệt này đang gợi ánh đèn phụ trong cảnh 3D.

Bóng hốc tiếp xúc cũng cần gọn lại. Chỉ đặt ở chỗ hai phần chạm nhau. Ở sprite cao 150 px, phần tối nhất thường chỉ cần rộng 1–2 px tại kẽ tay, chân hoặc dưới phụ kiện. Không tạo một quầng nâu mềm quanh từng nốt trên người quái bùn. Chọn một hướng sáng từ trên trái và dùng nhất quán.

3. Nét viền và nét bên trong

Bộ gốc có viền ngoài tương đối chắc, thường dùng đen pha màu. Nét bên trong đơn giản hơn và không phải đường nào cũng đậm bằng viền ngoài. Bộ mới có cảm giác nét mảnh, nâu xám ở nhiều chỗ; các vệt sáng sát viền còn làm đường bao yếu đi. Boss có viền đen khá rõ, nên không cần tăng đậm đồng loạt.

Tại chiều cao 150 px, thử viền ngoài 2–3 px; nét trong 1–1,5 px. Nét trong nên khoảng 50–65% độ dày viền ngoài. Cho phép nét thay đổi theo đường cong. Đánh giá sau khi thu về kích thước chơi thật.

Dùng viền lạnh `#242733` cho teal và đen; viền đỏ nâu `#492D35` cho rắn và nấm; viền xanh sẫm `#30422A` cho cá sấu. Nét trong dùng sắc bóng của vật liệu hoặc tối hơn một chút. Không viền đen dày mọi nếp vải và mọi đốt bụng. Không tô lại pixel khử răng cưa bằng một ngưỡng màu chung, vì dễ sinh mép răng cưa hoặc quầng.

4. Viền vàng và màu nhấn

Bộ gốc vẫn có nhiều vàng trên giáp số 22, dê số 40–42 và các chiến binh. Vàng thường đọc thành mảng trang trí rõ. Ở bộ mới, vòng tay, đai, mép áo và đồ cầm tay cùng có ánh lóe nhỏ, khiến toàn bộ chi tiết đều muốn nổi lên.

Giữ hình trang trí hiện có. Tô lại phần lớn bằng ba màu vàng kim ở bảng trên, không thêm lõi trắng. Dây buộc và nan nón nên là rơm hoặc vải, không có cùng độ bóng với vương miện. Nón có thể dùng nền `#D8BE79`, bóng `#AA874B`, sáng `#EBDDAB`.

Mỗi quái thường chỉ cần một màu chủ đạo và một màu nhấn nổi bật. Với quái thường, thử giới hạn phần nhấn rất rực còn khoảng 5–10% diện tích nhân vật. Boss có thể nhiều hơn. Trên pháp sư, ưu tiên bình độc hoặc mắt; giảm sức hút của các đường vàng nhỏ. Trên quái bùn, để hoa sen là điểm nhấn, vòng tay dùng nâu đất.

5. Bóng dưới chân

Bóng của bộ mới đã khá gần bộ gốc: tối, bẹt và tương đối sắc cạnh. Đây không phải nguyên nhân chính gây cảm giác AI. Bộ gốc cũng dùng bóng đen hoặc tím đen rất đậm. Không nên đổi sang bóng xám mờ kiểu ảnh chụp.

Khác biệt nhỏ là vài bóng mới có dáng elip quá đều, như cùng một mẫu, nhất là bóng ong. Bộ gốc có nhiều bóng dẹt, méo nhẹ theo thế đứng và vùng tiếp đất.

Dùng một màu chung như `#211622`, cạnh rõ, không glow và không blur rộng. Với quái đứng, bắt đầu ở bề ngang bằng khoảng 70–95% bề ngang phần thân và chân; không tính vũ khí chìa ra. Chiều dày bóng khoảng 3–5% chiều cao sprite. Sau đó chỉnh theo các điểm chạm đất; đuôi rắn cần được tính riêng. Không để có khe sáng giữa bàn chân và bóng.

Ong cần bóng tách khỏi thân để báo đang bay. Bóng rộng khoảng 45–60% bề ngang thân ong, không tính cánh; dày khoảng 2–3% chiều cao toàn sprite. Có thể giữ vị trí hiện tại nếu cùng độ cao bay với các quái trong game.

6. Chỉnh cụ thể từng quái

| Quái | Hai chỉnh sửa ưu tiên |
| --- | --- |
| Cóc độc | Đổi các mảng lóe trắng trên da sang `#80C5CA`, giảm diện tích lóe ít nhất 60%. Bụng dùng nền kem `#E8D7A2` và một mảng bóng dưới bụng; bớt bóng tròn trên từng cục u. |
| Rắn san hô | Đầu và thân dùng đỏ `#CC4946`, bóng `#963B42`; bỏ đốm trắng trên trán. Các khoang bụng dùng kem phẳng, vạch ngăn nâu vừa phải; không làm mỗi khoang thành một vòng bóng riêng. |
| Cá sấu đầm lầy | Chuyển ô-liu sang xanh vàng gần cá sấu gốc số 10: nền `#79AC32`, bóng `#47752B`. Bỏ vệt kem trên đầu, vai và đuôi; bụng chỉ giữ nền kem và một lớp bóng chính. |
| Nấm độc đỏ | Giữ chấm trắng như hoa văn phẳng màu `#F3E7C5`; bỏ ánh lóe trắng riêng trên nền mũ. Thân dùng nền `#E8D7A2`, bóng `#B9A06D`, bỏ tâm bụng trắng bóng và quầng nâu quanh cả người. |
| Ong độc | Bụng vàng dùng `#E5BB46`, bóng `#B58A35`; giảm cảm giác kim loại ở từng đốt. Cánh dùng xanh nhạt `#A3D4D3` và một mảng bóng `#69A8AF`; bỏ các vệt trắng dài chạy sát mép. |
| Pháp sư đội nón | Áo dùng nền `#347F89`, bóng `#24535F`, sáng `#65A4AA`; chia nếp bằng mảng, bỏ ánh bóng trên vải. Nón và dây buộc chuyển sang màu rơm lì; chỉ bình thuốc giữ đốm phản chiếu rõ. |
| Quái bùn đội lá sen | Da chuyển sang bộ nâu bùn `#B88758` / `#865B43` / `#D5AA76`; bỏ chấm lóe và quầng tối riêng trên từng nốt sần. Lá dùng nền `#739447`, bóng `#496333`; vòng tay giảm vàng cam và độ bóng. |
| Boss rắn hổ mang đen | Thân dùng `#303541` / `#1D2029` / `#515D6B`; bỏ phần lớn ánh trắng xanh ở đầu và các vòng thân. Bụng vàng tô lì bằng `#D6AA42`; dành ánh lóe kim loại nhỏ cho vương miện và đinh ba, để mắt vẫn nổi bật. |

7. Năm thay đổi có tác động lớn nhất, theo thứ tự

1. **Vẽ lại bóng thành ba mảng rõ trên vật liệu lì.** Nền khoảng 70%, bóng 25%, sáng 5% là mẫu thử tốt. Bỏ cách tô sáng giữa và tối đều quanh mép. Có thể dùng bảng ba màu theo từng vùng vật liệu trong code; không posterize cả ảnh thành ba màu vì sẽ phá mắt, viền và hoa văn.

2. **Cắt độ bóng và ánh sát mép.** Giảm ít nhất 60% diện tích đốm phản chiếu trên da cóc; khoảng 80–100% trên bùn, lá và vải. Đổi phần sáng còn lại sang màu sáng cùng họ. Với bước thử bằng code, trên mặt nạ vật liệu lì, nếu HSV V > 0,90 thì đặt V' = 0,90 + 0,35 × (V − 0,90); giữ nguyên các pixel khác. Mức trắng tối đa thành 0,935. V ở đây là kênh Value của HSV, không phải độ chói cảm nhận. Phép này chỉ hạ đỉnh sáng; muốn bỏ hình đốm bóng vẫn cần sửa mảng.

3. **Chỉnh riêng họ màu, không giảm bão hòa toàn ảnh.** Dùng HSV, H tính bằng độ, S và V trong khoảng 0–1. Trên vùng vàng trang trí có H = 35–60°, S > 0,35, nhân S với 0,85. Trên vùng đỏ sáng có H = 0–15° hoặc 345–360°, S > 0,35 và V > 0,75, thử nhân S với 0,90. Riêng da cá sấu ô-liu có H = 60–95°, dịch H thêm 8° và nhân S với 1,10, chặn ở 1. Dùng chuyển tiếp mềm khoảng 5° ở biên dải màu. Chỉ áp dụng trong mặt nạ đã chọn; mắt, độc, rơm và hoa văn cần giữ bảng màu riêng.

4. **Làm chắc nét ở đúng kích thước game.** Vẽ viền ngoài khoảng 2–3 px và nét trong 1–1,5 px khi sprite cao 150 px. Dùng đen pha họ màu. Ưu tiên sửa những đoạn mảnh, nhạt hoặc bị vệt sáng ăn vào. Cách này cần sửa nét hoặc xuất lại từ vector; tăng tương phản toàn ảnh không thay thế được.

5. **Thống nhất vàng và giảm số điểm nhấn cạnh tranh.** Dùng `#D6AA42` / `#936234` / `#F2D87D` cho kim loại. Đồ vải, rơm, da bụng và bùn không nhận ánh lóe kim loại. Trong code, ánh xạ bảng màu riêng cho từng vật liệu; khi vẽ lại, giữ một điểm nhấn chính cho mỗi quái. Bóng chân chỉ cần chuẩn hóa nhẹ sau các bước này.

Mọi hiệu chỉnh bằng code phải loại nền, chữ tên, bóng đất và hai quái có dấu * ra khỏi vùng xử lý. Với sprite gốc có alpha, giữ alpha và bảo vệ mép khử răng cưa. Duyệt lại tám quái cạnh các mẫu gốc ở kích thước chơi thật; xem thêm bản thang xám để kiểm tra mắt và dáng còn nổi rõ sau khi giảm bóng.
