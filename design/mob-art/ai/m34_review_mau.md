Nhận xét màu dáng đứng M34 bản 1 (30/12)

Chủ game xem bản 1: "ok rồi đó nhưng nhận xét hết màu sắc ... làm như vẽ tay". Dáng giữ, chỉ đổi cách tô. Bảng màu đích của
từng con nằm ở `ai/m34.py` (`TAY`) và `design/npc-art/npcs_m34.py` (`TAY_M34`), prompt tô tay `prompts/stand_tay.txt` (cách
"tô tay" của skill icon-art: nét bút lông, mỗi phần một tông nền + một tông bóng cạnh rõ, không phun màu, không bóng nhựa).

## Chung cả bộ

- Codex tô kiểu phun màu: mỗi khối chuyển sáng tối liên tục, tâm sáng mép tối, nhìn như tượng nhựa. Đây là chỗ "AI" nhất.
- Nét viền mảnh, đều tăm tắp, nâu xám; chỗ có vệt sáng sát mép thì viền bị ăn mất. Cần một nét đậm màu tối của chính mảng,
  dày ở phía bóng, mảnh ở phía sáng.
- Vàng là vàng chanh có lõi sáng ở mọi vòng tay, đai, mép áo: chi tiết nào cũng tranh nhau nổi. Đổi sang vàng đất
  `#DDA63F` / `#A86F2C`, lì.
- Hai cặp màu bị coi là màu AI (skill icon-art mục 0): cam đặt cạnh xanh ngọc rực (Rái Cá: khăn cam + áo xanh) và xanh
  hoàng gia (váy Dạ Xoa, váy Ngư Long). Khăn Rái Cá đổi đỏ gạch, váy đổi lam thép.
- NPC: Codex tự in hoa văn vàng (hoa sen trên áo Bà Từ bản 1, dải vàng ở thắt lưng lão ngư, hoa trên áo chị lái đò): bỏ.
- Bóng dưới chân đã đặc và tối như quái gốc, không đổi.

## Từng con

| Hình | Thấy | Sửa |
| --- | --- | --- |
| Hải Âu Tặc | Trắng có bóng xám phun, mỏ vàng chanh rực, khăn đỏ tươi chói nhất hình | Trắng `#EEF1F0` bóng `#B9C3C9` cạnh rõ; mỏ vàng đất; khăn đỏ gạch |
| Rái Cá Xiên Cá | Lông nâu chuyển mượt, khăn cam cạnh áo xanh ngọc | Nâu hạt dẻ 2 tông; áo xanh biển trầm; khăn đỏ gạch |
| Bạch Tuộc Mực | Đỏ cam rực như sơn bóng, giác hút hồng | Đỏ cam `#D0603F` bóng `#9A3C2E`, một mảng sáng nhỏ; giác hút kem phẳng |
| Sứa Điện | Chuông xanh trời bóng như thạch, xúc tu vàng chanh | Chuông xanh trời đục 2 tông; xúc tu vàng đất |
| Cá Nóc Gai | Bản 1 ngả ô liu (S thân bị kéo về 0,48) | `soft_s` 0,62 đã sửa; tô tay vàng nghệ `#E2B548`, gai kem |
| Sa Ngư Đao Khách | Bước cắt nhận quần xám là bóng (đã sửa `shadow_floor`); da xám lam ổn, áo đỏ ổn | Giữ màu, chỉ bỏ phun màu trên da và kiếm |
| Dạ Xoa Long Cung | Bản 1 tóc đỏ thành hồng (đã sửa `soft_s` 0,62); váy xanh hoàng gia | Tóc đỏ gạch, giáp vàng đất, váy lam thép |
| Ngư Long Vương | Đỏ, vàng, trắng, lam cùng rực; nhiều vảy nhỏ | Đỏ cam 2 tông, vảy là mảng to viền màu bóng; vàng đất; váy lam thép |
| Lão Ngư Ông Hải | Ổn; thắt lưng có dải hoa văn vàng | Áo chàm 2 tông, bỏ hoa văn |
| Chị Lái Đò Sương | Ổn; áo có hoa in vàng | Áo xanh ngọc trầm, bỏ hoa |
| Bà Từ Lăng Ông | Bản 1 sai: khoá `ba_tu` trùng NPC thợ may Bà Tư map 1 (npcs_m1.py ghi đè), Codex vẽ thợ may; đổi khoá `ba_tu_lang` | Vẽ lại (áo dài trắng cổ xanh biển, cầm nhang và tràng hạt), rồi tô tay |
| Nữ Hiệp Sóng Bạc | Ổn; vài hoa văn vàng trên áo | Trắng + xanh biển 2 tông, bỏ hoa văn |
| Hải Khấu Râu Đỏ | Ổn, hơi rực | Râu, khăn đỏ gạch; áo gi lê đen than |

## Soát kỹ sau lượt tô tay (30/12 tối)

Claude soi 3×, cỡ game, đo màu; một agent soát độc lập (chỉ biết đường dẫn ảnh). Lỗi đã kiểm lại bằng mắt:

- NPC (cả 5): viền ánh tím hồng của nền quanh nét ngoài, gấp 2–6 lần NPC M33 khi thu về cỡ tấm; Lão Ngư còn mảng hồng đặc trong
  lỗ đan giỏ và khe sau bắp chân, Chị Lái Đò trong khe tóc tết; Chị Lái Đò, Nữ Hiệp, Hải Khấu có bóng đất (NPC không có bóng);
  viền dày 7–10 px ở ×3 (gia_ban ~5,5), một màu cho cả hình.
- Sa Ngư: viền đúp quanh đầu, vây (một nét mảnh ngoài nét chính, cách một dải sáng: 15,8 % mép, bản 1 là 2,2 %); to hơn con canh
  Dạ Xoa (khuôn 100290 to); chấm xanh lạc ở chân.
- Dạ Xoa: đầu dưới cán kích cụt ngay trên khố, vẽ đè trước thân.
- Rái Cá: ria bên trái là 3 nét lơ lửng tách khỏi mõm; chấm bẩn ở chóp đuôi, giữa hai chân.
- Còn vệt bóng sáng mềm: vòm Sứa Điện, trán Bạch Tuộc, đầu Rái Cá; 4 tia sét của Sứa giống hệt nhau.
- Vàng còn tươi (#F0B030–#F8C048) ở Hải Âu, Bạch Tuộc, Dạ Xoa, Ngư Long; trắng tinh #FFFFFF ở Hải Âu, Bà Từ.
- Nhỏ: lỗ 1 px vây Cá Nóc; găng trắng của Ngư Long; cần câu Lão Ngư không có dây.
- Không thấy ốc, vỏ sò, sao biển, san hô. 8 quái không sót nền, không lỗ thủng sai chỗ.
