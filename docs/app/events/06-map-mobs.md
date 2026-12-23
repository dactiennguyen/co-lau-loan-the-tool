# Bản đồ, khu vực và quái: liệt kê, di chuyển, va chạm

Mốc: APK 1.0.3, bản đồ M1 "Làng Thanh Khê". Nguồn:
- Phiên **B1** (spawn, khu 0).
- Phiên **B2** (29/10/2026, attach vào cùng tiến trình, khu 20): hook packet như [05-battle](05-battle.md), cộng hook tại các hàm dựng gói trong `com.mh.sqlq`, và đọc object quái trong bộ nhớ bằng reflection qua JNI.
- Phiên **S1** (30/10/2026, bot Node, không cần điện thoại): thử xin dữ liệu map khác, thử từng cổng, rồi quét mọi map vào được bằng `npm run scan` ([Bản đồ đã quét](#atlas)).
- Phiên **Z1** (31/10/2026, bot TS `npm run zone`, manina ở M2): xem danh sách khu, đổi sang khu 4, đăng nhập lại ([Đổi khu](#đổi-khu-vực-trong-cùng-map)).
- Phiên **S2** (01/11/2026, `npm run scan` với tiheo1 = symap cấp 42, đứng ở M5 Lạc Cốc): quét lại, học thêm M4 Hồng Giang và M5 Lạc Cốc, cập nhật M10 Cửu Phong ([Bản đồ đã quét](#atlas)).

Nhãn: **[Đo]**, **[Suy luận]**, **[Chưa rõ]** như các file khác.

## Tóm tắt

| Câu hỏi | Trả lời |
|---|---|
| Map có những quái nào? | `c2s/43 (mapId)` → `s2c/43`: danh sách đủ `mobId`, tên, cấp của **khu hiện tại**. M1 có 5 loại, 33 con mỗi khu; M2 có 6 loại, 31 con; M4 có 6 loại, 31 con; M5 có 5 loại, 26 con; M10 có 5 loại, 30 con; M25 không có quái ([Bản đồ đã quét](#atlas)). [Đo] |
| Xem được map chưa vào không? | **Không.** Server chỉ trả map đang đứng: `c2s/11` với map khác bị từ chối ("Không thể chuyển khu vực"), `c2s/43` với map khác vẫn trả quái của map đang đứng. Muốn biết NPC, cổng, quái của map nào thì phải vào map đó qua cổng. [Đo S1] |
| Vị trí quái? | Server **không gửi** cho quái thường. Client tự đặt và cho quái đi lại. Muốn có toạ độ phải đọc trong bộ nhớ: `sqhz.J.e` chứa mọi entity. Boss thì có ô đứng trong `s2c/1177`; NPC và cổng có toạ độ trong `s2c/11`. [Đo] |
| Di chuyển? | Client tự di chuyển trên lưới va chạm của `s2c/11` và báo vị trí bằng `c2s/1169` (x, y, trạng thái). Server nhận cả vị trí do bot Node tự gửi và lưu lại. Sang bản đồ khác: đứng ở cổng, bấm "Vào" → `c2s/13 (mapId, id cổng)` ([10-quests](10-quests.md#cổng)). [Đo] |
| Đổi khu cùng map? | `c2s/1173 (u8 khu)` → `s2c/13 (mapId, khu)` → `c2s/11 (mapId, khu)` → `s2c/11` → `c2s/43` → `s2c/43`. Bot TS làm được (`npm run zone -- --zone=N`, Z1). Đăng nhập lại thì về khu 0. [Đo] |
| Code nào chạy khi va chạm quái? | `com.mh.sqhz.a18(mob, bool)` → `sqhz.a17(mob, bool, int)` → `sqlq.a67(mobId, false)` → `c2s/15`. [Đo] |
| Nút tấn công (game 1.1.2) làm gì? | Chém tại chỗ (trạng thái 4, động tác 2, 9 tick). Hộp đánh 39 × 48 trước mặt chạm quái thì thách đấu: `sqir.a(sqkf, bool)` → `sqnh.a(mobId, bool)` → `c2s/15` (cờ 1). Không có quái thì chỉ chém. Đến gần quái thì tự chọn nó (dấu iconfocus, thẻ "tên lv cấp"). [Đo code + Frida + video; vào trận ở 1.1.2 chưa thử, xem [Tấn công](#tấn-công)] |

## Quái của M1

Mỗi khu có cùng 5 loại và cùng số lượng; chỉ `mobId` đổi theo khu. [Đo khu 0 và khu 20]

| Loại | Cấp | Số con/khu | mobId khu 0 | mobId khu 20 | Hitbox (đơn vị server) |
|---|---:|---:|---|---|---|
| Gà Điên | 1 | 8 | `mob10`…`mob17` | `mob1160`…`mob1167` | 24×20 |
| Heo Mọi | 7 | 6 | `mob2800`…`mob2805` | `mob2920`…`mob2925` | 25×20 |
| Kẻ Gây Rối | 7 | 6 | `mob31400`…`mob31405` | `mob31520`…`mob31525` | 29×20 |
| Sơn Tặc | 9 | 6 | `mob42000`…`mob42005` | `mob42120`…`mob42125` | 29×20 |
| Chỉ Huy Sơn Tặc | 10 | 7 | `mob872600`…`mob872606` | `mob872740`…`mob872746` | 25×20 |

Các khu đã thấy (0, 1, 20) đều khớp quy luật `"mob" + mãLoại + (gốc + khu × sốCon + i)`, ghép chuỗi: Gà Điên `1|0+20·8`, Heo Mọi `2|800+20·6`, Kẻ Gây Rối `3|1400+20·6`, Sơn Tặc `4|2000+20·6`, Chỉ Huy `87|2600+20·7`. Gà Điên khu 1 là `mob18`, `mob19`, `mob110`…`mob115` (mã loại `1`, số 8…15). `mãLoại` = loại quái trong bước nhiệm vụ + 1 ([mã quái](#mã-quái)). [Suy luận]

Boss Thủ Lĩnh Sơn Tặc (`mob86100001`) không có trong 43; nó đến riêng qua s2c/1177.

### Ảnh chụp vị trí, khu 20

Toạ độ đổi về đơn vị server (= bộ nhớ ÷ 1,5). Đây là một thời điểm duy nhất lúc 17:25:03; quái luôn đi lại, nên không dùng làm toạ độ cố định. [Đo]

| mobId | Tên | Cấp | x | y | hitbox x,y,w,h |
|---|---|---:|---:|---:|---|
| `mob1160` | Gà Điên | 1 | 3296 | 588 | 3304,620,24,20 |
| `mob1161` | Gà Điên | 1 | 1470 | 620 | 1478,652,24,20 |
| `mob1162` | Gà Điên | 1 | 4020 | 620 | 4023,652,24,20 |
| `mob1163` | Gà Điên | 1 | 4056 | 364 | 4066,396,24,20 |
| `mob1164` | Gà Điên | 1 | 2793 | 140 | 2797,172,24,20 |
| `mob1165` | Gà Điên | 1 | 4350 | 236 | 4358,268,24,20 |
| `mob1166` | Gà Điên | 1 | 591 | 620 | 599,652,24,20 |
| `mob1167` | Gà Điên | 1 | 3247 | 172 | 3255,204,24,20 |
| `mob2920` | Heo Mọi | 7 | 2819 | 667 | 2827,684,25,20 |
| `mob2921` | Heo Mọi | 7 | 4845 | 635 | 4853,652,25,20 |
| `mob2922` | Heo Mọi | 7 | 2817 | 667 | 2821,684,25,20 |
| `mob2923` | Heo Mọi | 7 | 2373 | 91 | 2381,108,25,20 |
| `mob2924` | Heo Mọi | 7 | 1901 | 603 | 1905,620,25,20 |
| `mob2925` | Heo Mọi | 7 | 3741 | 251 | 3750,268,25,20 |
| `mob31520` | Kẻ Gây Rối | 7 | 4623 | 361 | 4631,396,29,20 |
| `mob31521` | Kẻ Gây Rối | 7 | 1091 | 425 | 1101,460,29,20 |
| `mob31522` | Kẻ Gây Rối | 7 | 1107 | 233 | 1109,268,29,20 |
| `mob31523` | Kẻ Gây Rối | 7 | 724 | 137 | 727,172,29,20 |
| `mob31524` | Kẻ Gây Rối | 7 | 1213 | 425 | 1217,460,29,20 |
| `mob31525` | Kẻ Gây Rối | 7 | 1759 | 649 | 1762,684,29,20 |
| `mob42120` | Sơn Tặc | 9 | 2809 | 393 | 2817,428,29,20 |
| `mob42121` | Sơn Tặc | 9 | 4507 | 617 | 4517,652,29,20 |
| `mob42122` | Sơn Tặc | 9 | 203 | 297 | 213,332,29,20 |
| `mob42123` | Sơn Tặc | 9 | 1891 | 73 | 1901,108,29,20 |
| `mob42124` | Sơn Tặc | 9 | 1324 | 617 | 1330,652,29,20 |
| `mob42125` | Sơn Tặc | 9 | 2159 | 201 | 2161,236,29,20 |
| `mob872740` | Chỉ Huy Sơn Tặc | 10 | 4165 | 603 | 4169,620,25,20 |
| `mob872741` | Chỉ Huy Sơn Tặc | 10 | 2095 | 219 | 2103,236,25,20 |
| `mob872742` | Chỉ Huy Sơn Tặc | 10 | 2135 | 603 | 2143,620,25,20 |
| `mob872743` | Chỉ Huy Sơn Tặc | 10 | 3635 | 603 | 3645,620,25,20 |
| `mob872744` | Chỉ Huy Sơn Tặc | 10 | 1072 | 251 | 1081,268,25,20 |
| `mob872745` | Chỉ Huy Sơn Tặc | 10 | 1871 | 283 | 1879,300,25,20 |
| `mob872746` | Chỉ Huy Sơn Tặc | 10 | 640 | 635 | 643,652,25,20 |

<a id="atlas"></a>

## Bản đồ đã quét (S1, S2)

Bảng gom mọi map, kiểu khoá và gói đi lại (đo lại MT1 03/12 với Tiheo2 cấp 105): [map-travel](../map-travel.md).

**Kết luận: ở cấp 19 chỉ vào được 3 map: M1, M2, M25.** Mọi cổng khác bị server từ chối: hoặc vì cấp, hoặc vì chưa xong nhiệm vụ. Server cũng không trả dữ liệu của map mình chưa đứng trong đó, nên chưa lấy được NPC, cổng, quái của 22 map còn lại. [Đo S1]

**Ở cấp 42 (symap, nhiệm vụ 23) vào được 6 map: M1, M2, M4, M5, M10, M25.** Atlas có thêm M4 Hồng Giang và M5 Lạc Cốc. Ba cổng còn khoá theo nhiệm vụ (Bạch Nham 1011, Phong Nguyên 1012, Tiên Cốc 1021), bốn cổng khoá theo cấp (Tam Khê 80, Nguyệt Đàm 100, Tân Trạch 110, Cổ Phong 130). Bot không thử lại cổng đã biết cần cấp cao hơn nhân vật. Quét mất 16 giây. [Đo S2]

**Ở cấp 79 (S3, 01/11, symap, nhiệm vụ 25 bước 3) vẫn chỉ 6 map ấy.** Bạch Nham, Phong Nguyên và Tiên Cốc vẫn trả lời "Bạn cần hoàn thành nhiệm vụ trước khi tới đây", nên chúng mở theo nhiệm vụ chính chứ không theo cấp; Tam Khê cần cấp 80. Không có quái hay boss mới, chỉ ô đứng của boss đổi. Chín boss còn lại (Tướng Thiết Kích, Tướng Trấn Vũ, Tướng Vũ Kình, Tướng Nham Hổ, Đàm Xuyên, Thạch Khôi, Lôi Tướng, Nguyễn Bá Dực, Vệ Xích) mới biết tên qua `s2c/45`. Lên cấp bằng đánh quái cũng không được: quái ở 6 map này cao nhất cấp 58, thấp hơn symap quá 20 cấp nên không cho EXP. [Đo S3]

**Ở cấp 98 (MP1, 22/11, manina3 = mania4, nhiệm vụ "Phá Cổng Thành Đông", Hỏa Điểu 4/10) vào được 17 map**, atlas ghi đủ (`npm run scan`, rồi một script thử thêm Bản đồ thế giới và các cổng loại 1; log ở `captures/mp1-2026-11-22/`): M1, M2, M4, M5, M8, M10, **M11 Tiên Cốc** (mới), M13, M15, **M18–M23 Luyện Ngục 1–6** (mới trong atlas), M24, M25. [Đo]
- **M11 Tiên Cốc** (cổng 1021 ở Cửu Phong, cổng 10 Bản đồ, 1018 Nguyệt Đàm, 1020 Cửu Phong): Quái Điểu 80, Yêu Cáo Chiến Binh 82, Báo Hồng 83, **Hỏa Điểu 83**, Mộc Linh 85, Thanh Xà 89; boss Tướng Vũ Kình 85; NPC Thống Lĩnh Định Phong, Lính Tiên Cốc, Phó Tướng Trịnh Mộc, Tướng hộ vệ. Trước đây atlas thiếu M11, nên nhiệm vụ "Tiêu diệt Hỏa Điểu" của app đi dò sang Tam Khê, bị từ chối rồi dừng với câu "Không thấy quái của bước này ở khu này" (manina3, 22/11 04:40).
- **M22 Luyện Ngục 5, M23 Luyện Ngục 6**: nhảy thẳng qua Bản đồ thế giới được (dòng 21, 22), không có quái nào lúc 05:03, mỗi map một cổng ra (21, 22 "Cổng Luyện Ngục", loại 1).
- Bị từ chối: M12 Tam Khê và M14 Huyền Hồ (cả cổng 1022, 1023 lẫn Bản đồ thế giới) "Bạn cần hoàn thành nhiệm vụ trước khi tới đây"; M7 Nguyệt Đàm "Bạn phải đạt cấp 100 mới vào được Nguyệt Đàm", M6 Tân Trạch cấp 110, M9 Lam Lĩnh cấp 120, M3 Cổ Phong cấp 130 (cổng 1018, 1017, 1019, 1010 trả lời giống hệt); M16, M17 "Khu vực này hiện tại chưa mở".
- **MP2 (22/11, manina3 đã lên cấp 100, `npm run scan`, log ở `captures/mp2-2026-11-22/`)**: Nguyệt Đàm không còn đòi cấp mà đòi nhiệm vụ: cổng 1018 ở cả M11 lẫn M4 trả lời "Bạn cần hoàn thành nhiệm vụ trước khi tới đây". Vẫn 9 map đi bộ được (M11, M10, M8, M5, M1, M2, M25, M4, M13), Tam Khê và Huyền Hồ vẫn khoá theo nhiệm vụ; Tân Trạch (110), Lam Lĩnh (120), Cổ Phong (130) bot không thử vì cấp. Quét ở khu 1 cho thấy mã quái khu 1 giờ là `mob` + loại + (i × 100 + khu) giống khu 0, 6, 8 (Gà Điên `mob11`, `mob1101`…), khác số cũ `mob18`, `mob19`… của atlas; atlas đã thay. [Đo]
- **MP3 (22/11 08:23, tiheo1 cấp 98, đứng ở Huyền Hồ, `npm run scan`, log và trace ở `captures/mp3-2026-11-22/`)**: 11 map, thêm hai map mới vào atlas [Đo]:
  - **M12 Tam Khê** (cổng 1022 ở Cửu Phong và Phong Nguyên; cổng 11 Bản đồ, 1020 Cửu Phong, 1012 Phong Nguyên): Quái Nhân Đầu Trọc 89, Quái Nhân 90, Độc Điểu 93, Lão Yêu Dê 95, Độc Hoa 95, Hổ Nanh Kiếm 101; boss Tướng Nham Hổ 95 (`mob109100010`, ô 16, 14); NPC Lính Tam Khê, Tướng thủ thành, Tướng Tạ Hùng, Thống Lĩnh Hắc Lang.
  - **M14 Huyền Hồ** (cổng 1023 ở Phong Nguyên; cổng 13 Bản đồ, 1012 Phong Nguyên): Quái Nhân Đầu Trọc 89, Độc Hoa 95, Hổ Nanh Kiếm 101, Huyết Độc Hoa 105, Thủy Xà 108, Hồng Xà 114; boss Đàm Xuyên 105 (`mob113100011`, ô 139, 3); NPC Lính Huyền Hồ, Lính thành Vọng Nguyệt, Hà Văn Dực, Tướng Hoàng Nghị, Thống Lĩnh Thiết Kích.
  - Nguyệt Đàm (cấp 100) không thử vì tiheo1 mới cấp 98.
  - Ảnh: trận của app (tiheo1) cho Quái Nhân `100630`, Quái Nhân Đầu Trọc `100640` (lệch +1 so với loại, như Báo Đen), Độc Điểu, Độc Hoa, Lão Yêu Dê, Hổ Nanh Kiếm, Huyết Độc Hoa đúng tấm theo loại, Tướng Nham Hổ `101050` (vị tướng tóc đỏ). Thủy Xà (53), Hồng Xà (54) và quái Luyện Ngục (Ma Binh, Ma Tướng 67–72, Ác Ma 74–77, Hỏa Hồng Trư 47, Đại Địa Cự Hùng 29, Ngưu Ma Thống Lĩnh 22) lấy tấm theo loại, chưa có trận để kiểm; rắn, heo, gấu, bò ma khớp hình. Đàm Xuyên chưa có ảnh.
- **MP4 (24/11 18:00, minika cấp khoảng 120, server 24, `npm run scan`)**: 13 map, thêm **M6 Tân Trạch** vào atlas; cổng 1017 hết khoá (cấp 110 trên bản đồ thế giới) [Đo]:
  - Cổng: 5 Bản đồ (32, 1040), 1013 Lạc Cốc (32, 208), 1015 Vân Sơn (32, 592), 1016 Hồng Giang (3168, 944), 1018 Nguyệt Đàm (3168, 272). NPC: 157 Đội Trưởng Hà Bá, 128 Thống Lĩnh Thiết Phong, 139 Lính Tân Trạch.
  - Quái: Gà Lửa 61, Báo Đen 62, Mãnh Hổ 73, Quái Điểu 80, Thanh Xà 89, Thủy Xà 108, Hồng Xà 114, Mầm Yêu 120, Cam Xà 125, Tiểu Mã Diện 125, Báo Nâu 132; boss Lôi Tướng 130 (`mob120100013`, ô 74, 27).
  - Ảnh (`npm run mobs -- --battles`, trận của minika trong app): Mầm Yêu `100130`; Cam Xà, Tiểu Mã Diện, Báo Nâu lấy tấm theo loại (55, 43, 61). Lôi Tướng chưa có ảnh (chưa trận nào đánh nó). Ảnh `.webp` giữ bản cũ từ `pc-a2`, chỉ `names.json` đổi.
- **HB1 (02/12 11:24, hoangbt = Hhhhhh cấp 146, đứng ở M5, script nhảy qua Bản đồ thế giới, trace ở `captures/hb1-2026-12-02/`)**: lấy thêm lưới (`s2c/11`) của **M6 Tân Trạch, M9 Lam Lĩnh, M22 Luyện Ngục 5, M23 Luyện Ngục 6** cho `game-server/data/maps/` [Đo]:
  - Nhảy qua Bản đồ thế giới là `c2s/11 ("M99", 0, -1)` rồi `c2s/13 ("M99", dòng)`, dòng = thứ tự map (M6 5, M9 8, M22 21, M23 22). Gửi `c2s/13 (map đang đứng, dòng)` thì server trả "Không thể thực hiện" cho mọi dòng.
  - Từ chối: M3 Cổ Phong "Bạn cần hoàn thành nhiệm vụ trước khi tới đây" (cấp 146, đang ở nhiệm vụ 59, bản đồ thế giới ghi khoá, cấp 130; nhận nhiệm vụ 60 thì vào được, [map-travel](../map-travel.md#map-nào-khoá-khoá-thế-nào)); M16, M17 "Khu vực này hiện tại chưa mở".
  - M9 Lam Lĩnh: Cá Sấu 31, Voi Điên 70… (12 con đầu của `s2c/43`); M22, M23 không có quái. Lưới M21, M22, M23 giống hệt nhau từng byte.
  - Bản đồ thế giới chỉ có M1–M25; biển Sơn Vi (1008) mở Bản đồ thế giới chứ không dẫn tới map riêng. Còn thiếu lưới: M3, M16, M17.
  - M9 đủ 7 loại (thêm Cam Xà 125, Tiểu Mã Diện 125, Báo Nâu 132, **Khỉ Đầu Đàn 137, Báo Xanh 143**) và boss **Nguyễn Bá Dực 135** (`mob123100014`, ô 3, 17); ghi vào atlas từ trace.
  - 11:35 `npm run quest -- --farm="Khỉ Đầu Đàn" --fights=3 --no-pickup` ở M9: thắng 3/3, 0 EXP. Lúc đăng nhập server báo hoangbt **đang bị cấm nhận kinh nghiệm**: "Xử lý vi phạm lần 1 … Sử dụng phần mềm thứ 3 can thiệp trò chơi. Thời hạn: tới 18:01 08/12" (7 ngày, tức bắt đầu khoảng 18:01 01/12, trước lần đăng nhập đầu của HB1). Dừng đánh ở đây.
  - Khỉ Đầu Đàn (3 trận, `captures/battles/2026-12-02/`, công thức của `game-server/tools/mobs-from-battles.ts`): HP 4900, hệ 1, Tấn công 768 (3 mẫu đều 768), P.Thủ khoảng 54 (5 mẫu 54, −59, 131, −31, 54: còn ít).
  - 18:40–18:52 người dùng cho đánh tiếp trên hoangbt dù đang cấm EXP. M9: Khỉ Đầu Đàn thêm 2 (thắng 2/2), Báo Xanh 4 + 2 (thắng 6/6; 4 trận đầu với `--potions=300` nhưng bot không uống), boss Nguyễn Bá Dực 3 lần với `--potions=100` (thua, thắng, thua). Mọi trận 0 EXP. [Đo]
  - Boss Nguyễn Bá Dực: **185000 HP**, máu boss giữ giữa các trận (trận 2 mở ở 178487/185000 sau 6513 sát thương của trận 1). Trận thắng dài 312 s, 47 kỹ năng, bot uống Hoàn Linh Dược khi HP xuống; thắng được 357 xu. Thắng xong boss có lại ngay, đủ 185000 (trận 3 mở ở 185000/185000). [Đo]
  - Thua trận: `s2c/1256` "Thua trận, mất 542 kinh nghiệm" (EXP 24527612 → 24526528 sau 2 trận thua, tức vẫn bị trừ EXP lúc đang cấm nhận). Sau khi thua, HP về đầy (5210/5210) ở trận sau và lần đăng nhập sau. HP không tự hồi giữa các lần đăng nhập (1477 → 1477). [Đo]
  - Bảng chỉ số đo (`captures/battles/2026-12-02/`, mob-stats theo công thức `mobs-from-battles.ts`; Tấn công tính từ đòn chém của quái, P.Thủ từ đòn chém của mình) [Đo]:

    | Tên | Cấp | HP | Hệ | Tấn công | P.Thủ | Trận / mẫu công / mẫu thủ |
    |---|---:|---:|---:|---:|---:|---|
    | Khỉ Đầu Đàn | 137 | 4900 | 1 | 768 | 54 (54, −59, 131, −31, 54, −31, 54: tản) | 5 / 4 / 7 |
    | Báo Xanh | 143 | 3917 | 4 | 1225 | 52? (−32, 52: quá ít) | 6 / 4 / 2 |
    | Nguyễn Bá Dực (boss) | 135 | 185000 | 2 | 1809 (14/17 mẫu đúng 1809; lệch 727, 1296, 1852) | 32 (7, 32, 41) | 3 / 17 / 3 |
  - Túi Hhhhhh (`s2c/42`) có 3 Nhẫn Luyện Ngục Tầng 4 (408), cả 3 **độ bền 0**, không đeo (đeo Nhẫn Tử Thần). Theo [19-luyen-nguc](19-luyen-nguc.md) không có nhẫn còn độ bền thì "vào trận là thua ngay". [Đo]
  - 18:53 nhảy `c2s/13 ("M99", 17)` thẳng vào **M18 Luyện Ngục 1** (dòng 17 của Bản đồ thế giới vào được, không cần qua M15). Đánh thử Ma Binh Nhất Cấp không nhẫn: server gửi `s2c/1256` "Cần đeo Nhẫn Luyện Ngục 1 trở lên còn độ bền để đánh quái ở đây", trận mở bình thường (gói mở trận có HP và hệ quái) rồi kết thúc ngay ở nước 0: quái "đánh" 4803 = đúng HP của mình, HP về 0, thua, 0 lượt của mình. Thua kiểu này **không trừ EXP** (24526528 giữ nguyên, không có "Thua trận, mất … kinh nghiệm") và HP về đầy ở lần đăng nhập sau. Vì vậy ở Luyện Ngục chỉ đo được HP và hệ, không có mẫu Tấn công / P.Thủ. [Đo]
  - M18 (mỗi loại 2 trận thua ngay, HP giống nhau ở cả 2 con) [Đo]:

    | Tên | Cấp | HP | Hệ (gói mở trận) | Tấn công | P.Thủ | Trận / mẫu công / mẫu thủ |
    |---|---:|---:|---:|---:|---:|---|
    | Ma Binh Nhất Cấp | 30 | 786 | 1 | — | — | 2 / 0 / 0 |
    | Ma Binh Nhị Cấp | 40 | 820 | 2 | — | — | 2 / 0 / 0 |
    | Ma Tướng Nhất Cấp | 50 | 1030 | 4 | — | — | 2 / 0 / 0 |

    Hệ của Ma Binh Nhất Cấp trong gói mở trận là 1, còn cột `a` của `s2c/43` ([19-luyen-nguc](19-luyen-nguc.md)) ghi 0; hai loại kia khớp (2, 4). [Đo]
  - 18:57 **M19 Luyện Ngục 2** qua `c2s/13 ("M99", 18)`, server báo "Cần Nhẫn Luyện Ngục 2 trở lên…". Mỗi loại 2 trận thua ngay, không trừ EXP [Đo]:

    | Tên | Cấp | HP | Hệ (gói mở trận) | Tấn công | P.Thủ | Trận / mẫu công / mẫu thủ |
    |---|---:|---:|---:|---:|---:|---|
    | Ma Binh Tam Cấp | 60 | 1802 | 1 | — | — | 2 / 0 / 0 |
    | Ma Binh Tứ Cấp | 70 | 1615 | 2 | — | — | 2 / 0 / 0 |
    | Ma Tướng Nhị Cấp | 80 | 1686 | 4 | — | — | 2 / 0 / 0 |

    Ma Binh Tứ Cấp (70) ít HP hơn Ma Binh Tam Cấp (60): đúng như gói mở trận, cả 2 con mỗi loại. [Đo]
  - 19:00 **M20 Luyện Ngục 3** qua `c2s/13 ("M99", 19)`. Mỗi loại 2 trận thua ngay, không trừ EXP [Đo]:

    | Tên | Cấp | HP | Hệ (gói mở trận) | Tấn công | P.Thủ | Trận / mẫu công / mẫu thủ |
    |---|---:|---:|---:|---:|---:|---|
    | Ác Ma Nhất Cấp | 90 | 2022 | 2 | — | — | 2 / 0 / 0 |
    | Ác Ma Nhị Cấp | 100 | 2164 | 4 | — | — | 2 / 0 / 0 |
    | Hỏa Hồng Trư | 110 | 3169 | 1 | — | — | 2 / 0 / 0 |

    Mọi loại mà `s2c/43` ghi `a` = 0 (Ma Binh Nhất, Tam Cấp, Hỏa Hồng Trư) thì gói mở trận ghi hệ 1; `a` 2, 4 thì giống nhau. [Đo]
  - 19:02 **M21 Luyện Ngục 4** qua `c2s/13 ("M99", 20)` (dòng 17–20 đều vào thẳng, không cần cổng M15). Mỗi loại 2 trận thua ngay, không trừ EXP; Ngưu Ma Thống Lĩnh là `mob231500`, đánh bằng `c2s/15` như quái thường, cả 2 trận cùng con đó [Đo]:

    | Tên | Cấp | HP | Hệ (gói mở trận) | Tấn công | P.Thủ | Trận / mẫu công / mẫu thủ |
    |---|---:|---:|---:|---:|---:|---|
    | Ác Ma Tam Cấp | 120 | 2617 | 2 | — | — | 2 / 0 / 0 |
    | Ác Ma Tứ Cấp | 130 | 3722 | 4 | — | — | 2 / 0 / 0 |
    | Đại Địa Cự Hùng | 140 | 4966 | 1 | — | — | 2 / 0 / 0 |
    | Ngưu Ma Thống Lĩnh | 150 | 5491 | 1 | — | — | 2 / 0 / 0 |
  - Hết HB1: Hhhhhh đứng ở M21 Luyện Ngục 4, HP đầy 5210/5210 (sau trận thua cuối, như mọi lần đăng nhập sau thua), EXP 24526528. Không có thông báo vi phạm mới (chỉ có "lần 1" lúc đăng nhập). Số đo gom ở `captures/hb1-2026-12-02/mob-stats.json`. Tấn công / P.Thủ của 13 loại Luyện Ngục còn thiếu: cần nhân vật đeo Nhẫn Luyện Ngục còn độ bền. [Đo]
  - **M3 Cổ Phong (tối 02/12, hoangbt, nhiệm vụ 60–62, trace `captures/hb1-2026-12-02/quest/`)**: đánh đủ 8 loại quái và boss, mỗi loại ít nhất một trận (`npm run quest -- --farm=… --fights=1`). Số đo gom bằng `game-server/tools/mobs-from-battles.ts captures/battles/2026-12-02` vào `data/mobs-bot.json` [Đo]:

    | Quái | Cấp | Máu | Hệ | Sprite | Trận |
    |---|---:|---:|---:|---:|---|
    | Tiểu Mã Diện | 125 | 4630 | 1 | 100430 | 41 |
    | Heo Tinh | 154 | 4377 | 4 | 100470 | 23 |
    | Thỏ Tím | 167 | 4785 | 2 | 100500 | 21 (nhiệm vụ gọi "Lão Thỏ Tinh") |
    | Tê Giác Tinh | 185 | 4842 | 4 | 100510 | 26 |
    | Thủy Linh | 190 | 5169 | 2 | 100270 | 23 (nhiệm vụ 62) |
    | Tê Giác Yêu Vương | 202 | 5097 | 4 | 100510 | 4, thua cả 4 |
    | Hỏa Linh Chiến Binh | 205 | 6733 | 1 | 100650 | 1, thắng (5 lượt) |
    | Độc Xà | 209 | 5485 | 2 | 100520 | 1, thua (vào trận còn 410 HP) |
    | Vệ Xích (boss, `mob126100015`) | 150 | 200000 | 2 | 101050 | 1, thua sau 10 lượt (gây 31062) |

    Nick mặc đồ hỏng (Nón Thần Long, Nhẫn Tử Thần hết độ bền, máu tối đa còn 3314) nên Tấn công tính từ đòn quái có thể lệch, P.Thủ ra âm: `world-from-data.py` ước P.Thủ theo cấp. Thua không bị cấm thêm, 0 EXP (đang cấm tới 08/12).

**Cấp trên bản đồ thế giới và cấp cổng đòi.** Ở S1 (cấp 19), `s2c/11 "M99"` ghi M25 cấp 20 mà không khoá, và cổng Rìa Hồng Giang vẫn cho vào; M4 (cấp 20) thì khoá vì nhiệm vụ. Ở S2 (cấp 42), M10 (30) và M4 hết khoá, M8 (50) còn khoá. Lạc Cốc (40), Tam Khê (80), Nguyệt Đàm (100), Tân Trạch (110), Cổ Phong (130): cấp trong lời từ chối của cổng bằng đúng cấp trên bản đồ thế giới. Vì vậy bot TS và app Rust không đi qua map mà bản đồ thế giới ghi cấp cao hơn cấp nhân vật quá 1. Cổng cũng giữ cấp nó từng đòi, cả khi nhân vật cấp cao hơn đã đi qua: atlas dùng chung cho mọi tài khoản, mà S2 đã xoá mất cấp 40 của Lạc Cốc (đã ghi lại vào [data/maps.json](../../../data/maps.json)). Hộp Đổi map hiện "Cần cấp N" cho những map đó (features). [Đo S1, S2; giới hạn "quá 1" chỉ dựa vào M25]

Cách quét: `npm run scan` (quest-bot) đăng nhập, xin bản đồ thế giới `c2s/11 "M99"`, rồi đi lần lượt qua từng cổng vào được. Ở mỗi map nó xin `c2s/11` (map, NPC, cổng) và `c2s/43` (quái), nhận `s2c/1177` (boss), rồi quay về map ban đầu. Kết quả ghi vào [data/maps.json](../../../data/maps.json); bot nhiệm vụ đọc file này để biết đường đi qua các lần chạy ([src/bot/atlas.ts](../../../src/bot/atlas.ts)). Lệnh chỉ gửi `c2s/11`, `c2s/13`, `c2s/43`: không đánh, không chat, không mua bán.

| Thử | Server trả | Kết luận |
|---|---|---|
| `c2s/11 "M1"` khi đang ở M2 | `s2c/1256` "Không thể chuyển khu vực", không có `s2c/11` | Chỉ xin được map đang đứng. Vị trí lưu vẫn là M2. [Đo] |
| `c2s/43 "M1"` khi đang ở M2 | `s2c/43` của M2 | Server bỏ qua mapId. [Đo] |
| `c2s/13` cổng chưa đủ cấp | `s2c/1256` "Bạn phải đạt cấp 40 mới vào được Lạc Cốc" | Khoá theo cấp. Trước đây bot ghi nhầm là "cổng không trả lời" vì chưa đọc gói này (Q15). [Đo] |
| `c2s/13` cổng Hồng Giang từ M25 | `s2c/1256` "Bạn cần hoàn thành nhiệm vụ trước khi tới đây" | Khoá theo nhiệm vụ. Ở S1 (nhiệm vụ 9) cổng từ chối; ngày 31/10, wangpt ở bước "Trinh sát Thành Hồng Giang" của nhiệm vụ 14 thì vào được M4 ([N5](10-quests.md#trinh-sát)). Mốc mở chính xác [Chưa rõ]. [Đo] |
| `c2s/13` cổng vào được | `s2c/13 (mapId, thứ tự map, 0, 0xff)` | Số sau mapId là thứ tự map trong bản đồ thế giới (M1 0, M2 1, M4 3, M25 24), không phải khu. Khu là byte `area` của `s2c/11` sau đó, khớp với mã quái. [Đo] |
| Gửi `c2s/13` từ xa cổng | Được nhận | Không cần đứng ở cổng: bot gửi từ chỗ đăng nhập. [Đo] |

Id cổng là id của **map đích**, giống nhau ở mọi map: 1013 là Lạc Cốc ở cả M1 và M2, 1015 là Vân Sơn ở cả M1 và M25. [Đo]

| Cổng | Tên | Kết quả ở cấp 19 (S1) | Kết quả ở cấp 42 (S2) |
|---:|---|---|---|
| 1010 | Cổ Phong | Cần cấp 130 | Không thử lại (cần cấp 130) |
| 1011 | Bạch Nham | Chưa thấy | Cần xong nhiệm vụ (cổng ở M5 và M10) |
| 1012 | Phong Nguyên | Chưa thấy | Cần xong nhiệm vụ (cổng ở M10) |
| 1013 | Lạc Cốc | Cần cấp 40 | → M5 |
| 1014 | Làng Thanh Khê | → M1 | → M1 |
| 1015 | Vân Sơn | → M2 | → M2 |
| 1016 | Hồng Giang | Cần xong nhiệm vụ; ở nhiệm vụ 14 thì → M4 ([N5](10-quests.md#trinh-sát)) | → M4 |
| 1017 | Tân Trạch | Cần cấp 110 | Không thử lại (cần cấp 110); MP4 (24/11) vào được, M6 có trong atlas |
| 1018 | Nguyệt Đàm | Chưa thấy | Cần cấp 100 (cổng ở M4) |
| 1020 | Cửu Phong | Chưa thấy | → M10 |
| 1021 | Tiên Cốc | Chưa thấy | Cần xong nhiệm vụ (cổng ở M10) |
| 1022 | Tam Khê | Chưa thấy | Cần cấp 80 (cổng ở M10) |
| 1024 | Rìa Hồng Giang | → M25 (bản đồ thế giới ghi cấp 20, nhưng cấp 19 vẫn vào được) | → M25 |

### NPC và cổng

Toạ độ là góc trên-trái của ô, đơn vị server (ô 32). Cổng "Bản đồ" (id 0 ở M1, 1 ở M2) là nút mở bản đồ thế giới, không phải cổng thật. [Đo]

| Map | NPC (id, x, y) | Cổng (id, x, y) |
|---|---|---|
| M1 Làng Thanh Khê | 102 Hương Lão Trần Bá (336, 576); 103 Bà Tư Hạnh (700, 608); 104 Ngọc Nga (915, 544); 106 Lái Buôn (576, 416); 111 Vệ Binh Lê Dũng (1167, 672); 129 Thành Chủ Nguyễn Khang (1472, 416); 161 Pháp sư (712, 512) | 1010 Cổ Phong (34, 336); 1013 Lạc Cốc (4960, 336); 1015 Vân Sơn (4960, 656) |
| M2 Trại Vân Sơn | 127 Trại Chủ Phạm Hùng (1600, 800); 141 Võ Quan Đinh Mộc (1730, 800); 142 Dân Phu Vân Sơn (1830, 736) | 1013 Lạc Cốc (32, 624); 1014 Làng Thanh Khê (32, 464); 1017 Tân Trạch (2848, 304); 1024 Rìa Hồng Giang (2848, 880) |
| M25 Rìa Hồng Giang | 162 Tướng Quân Lê Viễn (960, 352) | 1015 Vân Sơn (32, 400); 1016 Hồng Giang (1504, 624) |
| M4 Hồng Giang | 143 Tiên phong Hồng Giang (1008, 352); 131 Lính Hồng Giang (1072, 352); 121 Tướng Xích Vũ (1936, 160); 144 Phó Tướng Hồng Giang (2032, 160); 131 Lính Hồng Giang (2128, 160) | 1020 Cửu Phong (32, 144); 1024 Rìa Hồng Giang (32, 400); 1017 Tân Trạch (3808, 176); 1018 Nguyệt Đàm (3808, 656); nút Bản đồ id 3 |
| M5 Lạc Cốc | 146 Tướng quân Lạc Cốc (1494, 256); 133 Lính Lạc Cốc (1219, 160), (1697, 224), (950, 384) | 1014 Làng Thanh Khê (34, 112); 1015 Vân Sơn (34, 560); 1017 Tân Trạch (4959, 144); 1011 Bạch Nham (4959, 592) |
| M10 Cửu Phong | 145 Tướng phe Thiết Hổ (2448, 224); 132 Lính Cửu Phong (2032, 224), (2192, 448) | 1011 Bạch Nham (32, 624); 1012 Phong Nguyên (32, 176); 1016 Hồng Giang (4960, 624); 1021 Tiên Cốc (4960, 112); 1022 Tam Khê (4960, 400) |

### Quái và boss của M2

Quái của M1 ở [bảng trên](#quái-của-m1). M25 không có quái và không có boss. [Đo]

| Loại | Cấp | Số con/khu | mobId khu 0 | mobId khu 1 |
|---|---:|---:|---|---|
| Kẻ Quấy Phá | 20 | 5 | `mob80`…`mob84` | `mob85`…`mob89` |
| Cua Càng | 15 | 5 | `mob7500`…`mob7504` | `mob7505`…`mob7509` |
| Cóc Xanh | 13 | 5 | `mob61000`…`mob61004` | `mob61005`…`mob61009` |
| Sói Xám | 11 | 6 | `mob51500`…`mob51505` | `mob51506`…`mob51511` |
| Sơn Tặc | 9 | 5 | `mob42100`…`mob42104` | `mob42105`…`mob42109` |
| Heo Mọi | 7 | 5 | `mob22600`…`mob22604` | `mob22605`…`mob22609` |

| Boss | Map | Cấp | mobId khu 0 | mobId khu 1 | Ô đứng lần cuối thấy (cột, hàng) |
|---|---|---:|---|---|---|
| Thủ Lĩnh Sơn Tặc | M1 | 11 | `mob86100001` | `mob86100101` | (115, 8) ở khu 1 |
| Hào Trưởng phía Bắc | M2 | 21 | `mob89100002` | `mob89100102` | (51, 14) ở khu 0 |
| Hào Trưởng phía Nam | M2 | 21 | `mob90100003` | `mob90100103` | (14, 30) ở khu 0 |

Boss đổi ô sau mỗi lần rời đi (`s2c/1177` field 1 rồi field 0 với ô mới, [04-push](04-push.md#s2c-1177)), nên ô chỉ đúng tại lúc quét. [Đo]

<a id="đánh-boss"></a>

### Đánh boss (B6)

B6 (01/11, người dùng nhờ thử): bot TS với symap cấp 79 (tiheo1) đánh Thủ Lĩnh Sơn Tặc cấp 11 ở M1 khu 0 hai trận, trận 1 từ chỗ đang đứng, trận 2 sau khi dịch chuyển lên ô của boss. [Đo B6]

| Câu hỏi | Kết quả |
|---|---|
| Thách đấu từ xa được không? | **Được.** symap đứng ở (698, 512), boss ở ô (74, 3) = (2368, 96), cách khoảng 1.700 đơn vị; `c2s/1178` vẫn mở trận, `s2c/22` đến sau 2,2 s. Không cần đi tới boss. |
| Dịch chuyển tới boss được không? | **Được.** Một gói `c2s/1169` (x 1984, y 96, state 0, cờ 0) đặt nhân vật lên ô của boss ngay, không cần đi từng bước: `s2c/1262` phát lại đúng toạ độ sau chưa tới 100 ms. Thách đấu sau đó mở trận sau 2,6 s, như khi đứng xa, nên đánh boss không cần dịch chuyển. |
| HP boss dùng chung với ai? | Với mọi người chơi của khu: lúc trận 1 mở, boss chỉ còn 74/5000 vì người khác đã đánh trước. |
| Hạ boss thì sao? | Hết HP thì server gửi `s2c/1177` field 1 (boss rời ô) cùng lúc với nước kết thúc trận; không có thông báo, `s2c/45` hay gói thưởng riêng. Khoảng 13 s sau boss hiện lại (`s2c/1177` field 0) ở ô khác, **đầy HP**: trận 2 mở với 5000/5000, symap hạ trong 2 lượt (5.249 sát thương). |
| Được gì? | Cả hai trận 0 EXP, 0 Xu, không rơi đồ. Boss thấp hơn symap 68 cấp, mà Cẩm nang ghi quái thấp hơn quá 20 cấp thì không có kinh nghiệm, vàng và đồ rơi. Hạ boss ở cấp gần mình được gì thì [Chưa rõ]. |
| Độ bền | Trừ như trận quái thường: vũ khí 60 → 59 → 56, áo 34 → 32 → 31 sau hai trận. |

App Rust cũng đã đánh 15 trận boss thật khi tự làm nhiệm vụ (31/10: Thủ Lĩnh Sơn Tặc 2 trận, Hào Trưởng phía Bắc 6, phía Nam 7, các nick cấp 18–27), thua cả, 0 EXP, theo bảng `battles` của `cllt.db`. Bot TS và app Rust đợi boss đổi chỗ 5 s, tối đa 6 lần, nên sau khi hạ boss chúng đợi được tới lúc boss hiện lại rồi đánh tiếp. Dữ liệu thô và script đo ở `captures/b6-2026-11-01/` (chỉ trên máy, không vào git); hai trận ghi ở `captures/battles/2026-11-01/`.

### Quái và boss của M4, M5, M10 (S2)

Chỉ có khu 0: bot quét không đổi khu. Chim Điên và Hỏa Hầu của nhiệm vụ 15 ở M4; Heo Tím và Báo Đốm của nhiệm vụ 23 ở M5 ([10-quests](10-quests.md)). [Đo S2]

| Map | Loại | Cấp | Số con/khu | mobId khu 0 |
|---|---|---:|---:|---|
| M4 | Sơn Tặc | 9 | 5 | `mob40`…`mob44` |
| M4 | Chim Điên | 25 | 5 | `mob9500`…`mob9504` |
| M4 | Hỏa Hầu | 29 | 5 | `mob101000`…`mob101004` |
| M4 | Cá Sấu | 31 | 6 | `mob111500`…`mob111505` |
| M4 | Cóc Tía | 35 | 5 | `mob122100`…`mob122104` |
| M4 | Huyết Lang | 40 | 5 | `mob132600`…`mob132604` |
| M5 | Báo Đốm | 51 | 6 | `mob45500`…`mob45505` |
| M5 | Heo Tím | 51 | 5 | `mob172100`…`mob172104` |
| M5 | Hổ Vằn | 53 | 5 | `mob570`…`mob574` |
| M5 | Voi Mập | 56 | 5 | `mob181100`…`mob181104` |
| M5 | Tiểu Yêu Dê | 58 | 5 | `mob411600`…`mob411604` |
| M10 | Thỏ Hồng | 39 | 6 | `mob491800`…`mob491805` |
| M10 | Huyết Lang | 40 | 6 | `mob132400`…`mob132405` |
| M10 | Heo Lửa | 46 | 6 | `mob150`…`mob155` |
| M10 | Báo Đốm | 51 | 6 | `mob451200`…`mob451205` |
| M10 | Thỏ Xanh | 53 | 6 | `mob50600`…`mob50605` |

| Boss | Map | Cấp | mobId khu 0 | Ô đứng lúc quét (cột, hàng) |
|---|---|---:|---|---|
| Tướng Xích Vũ | M4 | 35 | `mob93100004` | (49, 19) |
| Tướng Thiết Hổ | M10 | 45 | `mob96100005` | (41, 12) |
| Tướng Hùng Liệt | M5 | 55 | `mob98100006` | (126, 3) |

<a id="mã-quái"></a>

### Mã quái

`mobId` = `"mob"` + (loại quái + 1) + số thứ tự, ghép chuỗi. "Loại quái" là `thamSố` của bước diệt quái trong `s2c/39` ([10-quests](10-quests.md#s2c-39)). Số thứ tự của quái trước game 1.1.0 là `gốc + khu × sốCon + i`; từ game 1.1.0 là `(đầu + i) × 100 + khu`, `đầu` nối tiếp qua các loại quái của map (Tam Khê: Quái Nhân Đầu Trọc `mob640`…`mob641000`, Quái Nhân `mob631100`…) [Đo MP2, MP3]; của boss là `100000 + khu × 100 + n`. `mobTypes` (`npm run mobs`) đọc được cả hai dạng. [Suy luận: 8/8 loại đã có trong nhiệm vụ khớp]

| Quái | Loại trong nhiệm vụ | Đầu mã | Ví dụ |
|---|---:|---|---|
| Gà Điên | 0 | `mob1` | `mob10` = 1 + "0" |
| Heo Mọi | 1 | `mob2` | `mob2800` (M1), `mob22600` (M2) |
| Kẻ Gây Rối | 2 | `mob3` | `mob31400` |
| Sơn Tặc | 3 | `mob4` | `mob42000` (M1), `mob42100` (M2) |
| Sói Xám | 4 | `mob5` | `mob51500` |
| Cóc Xanh | 5 | `mob6` | `mob61000` |
| Thủ Lĩnh Sơn Tặc (boss) | 85 | `mob86` | `mob86100001` |
| Chỉ Huy Sơn Tặc | 86 | `mob87` | `mob872600` |
| Cua Càng, Kẻ Quấy Phá, Hào Trưởng phía Bắc, phía Nam | chưa gặp trong nhiệm vụ | `mob7`, `mob8`, `mob89`, `mob90` | loại 6, 7, 88, 89 theo quy luật [Suy luận] |
| Gà Trống Yêu Tinh (M8) | 21 | `mob22` | `mob221800` |
| Tướng Thiết Kích (boss M8) | chưa gặp trong nhiệm vụ | `mob101` | `mob101100007`: loại 100, boss thứ 7 ở khu 0 [Suy luận theo quy luật boss] |

Vì ghép chuỗi nên mã có thể nhập nhằng (`mob110` là Gà Điên số 10, không phải loại 10). Bot so tên quái, không tách mã.

Gốc của các nhóm quái trong một map nối thành một dãy: nhóm đầu từ 0, nhóm sau bắt đầu ở gốc nhóm trước + 100 × số con mỗi khu. Ví dụ M4: Sơn Tặc 0 (5 con) → Chim Điên 500 (5) → Hỏa Hầu 1000 (5) → Cá Sấu 1500 (6) → Cóc Tía 2100 (5) → Huyết Lang 2600; M1: Gà Điên 0 (8) → Heo Mọi 800 → Kẻ Gây Rối 1400 → Sơn Tặc 2000 → Chỉ Huy Sơn Tặc 2600. [Đo: đúng ở M1, M4, M5, M10] Có đủ các nhóm của map thì dãy này tách được mã: `mob122100` chỉ có thể là loại 11 từ gốc 2100, không phải loại 121 từ gốc 100. `mobTypes` của [sprite.ts](../../../src/protocol/sprite.ts) làm như vậy và ra loại của cả 28 tên trong `data/maps.json`, khớp mọi loại đã biết từ nhiệm vụ. Một tên thiếu các nhóm còn lại của map mà vẫn đọc được hai cách thì bị bỏ, trừ khi một cách là loại tên khác đã chắc chắn có (Báo Đốm `mob45500` không thể là loại 3 của Sơn Tặc).

<a id="hệ-của-quái"></a>

### Hệ của quái

**Byte `a` của mỗi quái trong `s2c/43`, và của boss trong `s2c/1177`, là hệ của quái.** Bot biết hệ ngay từ danh sách quái, không cần vào trận. [Đo]

| `a` | Hệ | Số hệ ở `s2c/9`, `s2c/22`, vật phẩm | Ví dụ |
|---:|---|---:|---|
| 0 | Hỏa | 1 | Sơn Tặc, Kẻ Quấy Phá, Hỏa Hầu, Huyết Lang, Heo Lửa, Gà Lửa, Thủ Lĩnh Sơn Tặc, Tướng Xích Vũ |
| 2 | Lôi | 2 | Heo Mọi, Sói Xám, Chỉ Huy Sơn Tặc, Chim Điên, Báo Đen, Gà Trống Yêu Tinh, Tướng Thiết Kích |
| 4 | Thủy | 4 | Gà Điên, Cóc Xanh, Cua Càng, Cá Sấu, Cóc Tía, Thỏ Hồng, Voi Mập, Gà Tinh, Hào Trưởng phía Nam |

- **Cách đo (02/11):** đối chiếu `a` của mọi `s2c/43` và `s2c/1177` trong `captures/` với byte hệ của khối quái trong `s2c/22` (`mobBlock` của [battle.ts](../../../src/battle/battle.ts)) của các trận đã ghi trong `cllt.db`. Khớp 25/25 loại, khoảng 1.800 trận. Mỗi loại luôn có cùng một `a`. Hỏa là 0 ở đây nhưng là 1 ở mọi gói khác.
- Quái đấu với NPC (Võ Quan, Tiên phong, Lính…) không có trong `s2c/43`; hệ của chúng chỉ biết khi vào trận.
- Code: `mobElement` trong [world.ts](../../../src/protocol/world.ts), `Mob::element` trong `app/core/src/world.rs`. App hiện icon hệ ở mỗi dòng của danh sách Tự đánh (features).

**Quái không cho EXP.** Cẩm nang ghi: quái thấp hơn nhân vật quá 20 cấp thì không có kinh nghiệm, vàng và đồ rơi. Trận thắng trong `cllt.db` của app khớp với điều này: chênh 15–18 cấp vẫn có EXP; chênh từ 21 cấp trở lên thì 0 EXP ở mọi trận thắng: 57 trận chênh 21–25 cấp, cùng B6 (chênh 68) và B8 (chênh 21). Chưa có trận nào chênh đúng 19 hay 20 cấp. App đánh dấu "0 EXP" khi chênh hơn 20 cấp (`NO_EXP_GAP`). [Đo; ranh giới 20 theo Cẩm nang]

<a id="ảnh-quái"></a>

### Ảnh quái

Mỗi loại quái có một tấm sprite trong `files/dyncache/offline-a2` của game, giải bằng `decodeAsset` như icon vật phẩm ([13-drops-items](13-drops-items.md#cách-lấy-lại-dữ-liệu)). File `.fx` cùng số + 9 là bảng khung hình của tấm đó. Quái thường dùng tấm `<100000 + 10 × loại>.dat`: Gà Điên (loại 0) là `100000.dat` và `100009.fx`; Sơn Tặc (loại 3) là `100030.dat`. Boss, Báo Đen và Chỉ Huy Sơn Tặc dùng tấm khác; quái nào dùng tấm nào thì `s2c/22` ghi rõ ([tấm ảnh của quái](#tấm-ảnh-của-quái)). [Đo]

| File | Là gì |
|---|---|
| `100000`…`100780` (.dat, .fx) | Tấm 0–78, thiếu 59. Mỗi tấm 5–9 khung hình. Chưa quái nào đã gặp dùng tấm 59: Báo Đen, loại 59 theo mã, dùng `100600` |
| `101000`…`101070` | Tấm lớn hơn (tới 2048 px): hồ ly chín đuôi, hổ, hạc, chó ba đầu, người tuyết, người cầm kiếm. `101050` là vị tướng tóc đỏ cầm kiếm của Tướng Thiết Kích, Tướng Xích Vũ và Võ Quan Đinh Mộc; `101060` là của Tiên phong, Phó Tướng Hồng Giang và Tướng phe Thiết Hổ. Các tấm còn lại chưa biết của ai [Đo `s2c/22`] |
| `100850`, `100860`, `100880`…`100970` | Không có trên máy. Thủ Lĩnh Sơn Tặc (loại 85), Chỉ Huy Sơn Tặc (86), Hào Trưởng (88, 89) và Tướng Xích Vũ (92) không dùng tấm theo loại của mình; Tướng Thiết Hổ (95) và Tướng Hùng Liệt (97) chưa đánh trận nào nên chưa biết [Đo] |
| `1`…`13`, `10000`…`10045` | Không phải quái: tileset và ảnh nền của map |

Bố cục `.fx` (big endian), đọc hết tới byte cuối ở cả 86 file:

```text
u8 2; i32 số tấm; u16 rộng; u16 cao; u8 0; u16 số khung
số khung × (u16 x; u16 y; u16 w; u16 h)                    vị trí khung trên tấm
u8 số động tác
mỗi động tác: u8 id; u16 rộng; u16 cao; u8 neo (cờ J2ME: 36 đáy-trái, 0 trên-trái…); u8 lặp; u16 b (0 hay 512); u8 số bước
              số bước × (u8 số mảnh; số mảnh × (u16 khung; i16 dx; i16 dy))
              u16 n; n × i16 bước vẽ ở mỗi nhịp (−1: không vẽ)
```

**Game 1.1.0 (21/11):** tấm nằm ở `files/dyncache2/offline-a2`, mã hoá bằng khoá asset mới ([13-drops-items](13-drops-items.md#bảng-32)); `npm run mobs -- --adb=…` đọc thư mục này. Vẫn đúng 86 tấm `.fx` như trước, hình quái giống hệt bản 1.0.3. Quái của map chưa có trong atlas (Tiên Cốc) lấy tấm theo `s2c/22` của các trận đã ghi (`--battles`, cả cllt.db của app desktop): Mộc Linh tấm 26, Thanh Xà 28, Hỏa Điểu 30, Báo Hồng 46, Yêu Cáo Chiến Binh 39, Lính Tiên Cốc 66, Tướng quân Lạc Cốc 106. `names.json` giữ các tên đã có, nên chạy lại không có `--battles` cũng không mất. Boss chưa đánh trận nào (Tướng Vũ Kình) vẫn chưa có ảnh. [Đo]

Động tác 0 là quái đứng thở: Gà Điên lặp bước 0, 1, 2, 1, mỗi bước 7 nhịp. Ở Gà Điên, động tác 4 (không lặp) nháy bước 0 với −1, như lúc quái chết; các tấm `1010x0` có tới 8 động tác. Các động tác 1–3 chưa rõ là gì. Trên bản đồ quái không dùng tấm này mà dùng **tấm đi bộ `N + 8`** (`100008.png` + `100008.fx`, 2 động tác giống nhau, 16–24 khung, ~2 nhịp mỗi khung; cả 86 loại đều có), xem [map-entities](../map-entities.md#quái-sqkf-sqkg). Ở cả 86 tấm, bước đầu của động tác 0 chỉ có một mảnh, nên ảnh đứng yên là đúng một khung cắt ra.

<a id="tấm-ảnh-của-quái"></a>

#### Tấm ảnh của quái

**Số `i32` ngay sau cấp trong khối quái của `s2c/22` là tấm ảnh của quái.** Trước đây ghi là "i32 100000" chưa rõ. Quái thường có đúng `100000 + 10 × loại`. Boss, Báo Đen và các NPC đấu thì khác: [Đo]

| Quái | Loại theo mã | Tấm trong `s2c/22` | Icon |
|---|---:|---:|---|
| Báo Đen | 59 | `100600` | `60.webp`, con báo đen |
| Thủ Lĩnh Sơn Tặc (boss), Chỉ Huy Sơn Tặc | 85, 86 | `100070` | `7.webp`, như Kẻ Quấy Phá |
| Hào Trưởng phía Bắc, phía Nam (boss) | 88, 89 | `100660` | `66.webp` |
| Tướng Xích Vũ, Tướng Thiết Kích (boss) | 92, 100 | `101050` | `105.webp`, vị tướng tóc đỏ |
| NPC đấu: Lính Hồng Giang, Lính Bạch Nham | | `100660` | |
| NPC đấu: Võ Quan Đinh Mộc | | `101050` | |
| NPC đấu: Tiên phong Hồng Giang, Phó Tướng Hồng Giang, Tiên phong Bạch Nham, Tướng phe Thiết Hổ | | `101060` | |

- **Cách đo (02/11):** đọc `s2c/22` của 2.090 trận đã ghi (`captures/battles`, `app/cllt.db`, `cllt.db` của app đã cài) với 31 tên quái. Mỗi tên luôn một tấm. 20 loại quái thường có tấm đúng bằng loại; chỉ Báo Đen khác.
- **Quái không đổi giữa các trận.** Ở cùng 2.090 trận, mỗi loại luôn cùng cấp, cùng hệ, cùng máu và cùng 9 kỹ năng, từ 31/10 tới 02/11 và với mọi cấp nhân vật. Ví dụ Sơn Tặc luôn cấp 9, 248 máu, dù nhân vật cấp 8 hay 32. Boss có máu tối đa cố định nhưng vào trận với máu còn lại sau người đánh trước: Hào Trưởng phía Bắc từ 3.389 tới 20.000 trên 20.000, Thủ Lĩnh Sơn Tặc có lần 74 trên 5.000. [Đo]
- **Atlas:** mỗi quái và boss của `data/maps.json` có `sprite` khi bot đã đánh nó. `recordSprite` ([atlas.ts](../../../src/bot/atlas.ts)) ghi cho mọi quái cùng tên. Bot nhiệm vụ TS ghi khi vào trận; `npm run mobs -- --battles` ghi từ các trận đã lưu.
- Code: `sprite` của `mobBlock` ([battle.ts](../../../src/battle/battle.ts)) và `MobBlock` (`app/core/src/battle.rs`); `mobPictures` của [sprite.ts](../../../src/protocol/sprite.ts). Test: [sprite.test.ts](../../../test/sprite.test.ts) với khối quái thật của 4 quái.

Icon trong app: `npm run mobs -- --adb=<máy>` (mobs-run.ts) chép các tấm từ điện thoại (máy root, không mở game), cắt khung đầu của động tác 0, thu về cạnh dài 44 px (gấp đôi ô 22 px của danh sách) và lưu `data/icons/mobs/<n>.webp` cho tấm `100000 + 10 × n` (86 file, tổng 119 KB). Lệnh cũng ghi `data/icons/mobs/names.json`: số ảnh của từng tên quái trong `data/maps.json` (`mobPictures`). Có `sprite` thì lấy theo `sprite`; không có thì quái thường lấy theo loại, còn boss chưa đánh trận nào thì không có ảnh, vì boss dùng tấm khác loại. Sau khi bot gặp quái mới, chạy `npm run mobs` không tham số để ghi lại bảng tên mà không cần điện thoại. Thêm `--battles` để lấy `sprite` từ các trận đã lưu trước (`--battles=<thư mục hay cllt.db>,…` để chọn nguồn).
- Ngày 02/11, sau `npm run mobs -- --battles` trên mọi trận đã ghi, bảng có 32 tên và cả 32 có ảnh. Boss hiện đúng ảnh: Tướng Thiết Kích và Tướng Xích Vũ là vị tướng, Hào Trưởng là `66`, Thủ Lĩnh Sơn Tặc và Chỉ Huy Sơn Tặc là tên sơn tặc. Báo Đen là con báo đen `60`, có sẵn từ trước, nên không cần mở điện thoại.
- Tướng Thiết Hổ và Tướng Hùng Liệt chưa đánh trận nào nên chưa có trong bảng; đánh một trận rồi chạy `npm run mobs -- --battles` là có.
- App hiện ảnh ở đầu mỗi dòng của danh sách Tự đánh (features). Tên chưa có ảnh vẫn hiện vương miện (boss) hay thanh kiếm.

## Cách liệt kê toàn bộ bot của map

### 1. Qua gói tin

Gửi `c2s/43` với `string mapId`, nhận `s2c/43`. Bố cục ở [05-battle](05-battle.md#s2c-43-mobs):

```text
string mapId; u8 field
lặp tới hết payload: string mobId; string tên; i32 cấp; u8 a; i32 b; i32 c; u8 d
```

Client gửi 43 sau mỗi lần nhận map: lúc vào game, sau khi đổi khu, sau mỗi trận. Danh sách là của **khu đang đứng**. Khu 20 cho đúng 33 id, cùng thứ tự với danh sách trong bộ nhớ. [Đo]

Gói không có toạ độ. Theo luồng đã đo, `c2s/15` chỉ chứa `mobId`, và client chỉ gửi gói này khi hitbox chạm nhau. Server **không** kiểm tra khoảng cách: bot gửi 15 cho `mob10` khi nhân vật đứng xa, server vẫn mở trận, 3/3 lần. [Đo, xem [07-auto-battle](07-auto-battle.md)]

### 2. Qua bộ nhớ client

Đọc được bằng hook tại `sqhz.a17`, object `self` là `com.mh.sqhz`. [Đo]

| Đường dẫn | Kiểu | Nội dung |
|---|---|---|
| `sqhz.J` | `com.mh.sqil` | Quản lý entity |
| `sqhz.J.e.a` | `Object[]` (sức chứa 40) | Mọi entity của khu: phần tử 0 là nhân vật mình, sau đó 33 quái theo thứ tự `s2c/43` |
| `sqhz.J.j.a` | `Object[]` (10) | Entity đang trong khung camera |
| `sqhz.H.o` (phần tử 1) | — | Thông số lưới: ô `48×48` (đơn vị client), `23` hàng × `156` cột, rộng `7488`, cao `1104` |

Object quái là `com.mh.sqiz`, kế thừa `com.mh.sqfb`:

| Field | Ý nghĩa |
|---|---|
| `sqfb.A`, `sqfb.B` | x, y góc trên-trái sprite (đơn vị client) [Đo] |
| `sqfb.C`, `sqfb.D` | Kích thước sprite: Gà Điên 54×78, Heo Mọi/Chỉ Huy 56×56, Sơn Tặc/Kẻ Gây Rối 62×83 [Đo] |
| `sqfb.F` | `true` khi đang trong khung camera, khớp đúng các phần tử của `J.j` [Đo] |
| `sqiz.g` (`com.mh.sqlu`) | **Hitbox** `a,b,c,d` = x, y, w, h, nằm ở chân sprite [Đo] |
| `sqiz.h` (`com.mh.sqjb`) | Bản ghi s2c/43: `a`=mobId, `b`=tên, `d`=cấp, `c/e/f/g`=các trường còn lại của 43 [Đo] |
| `sqiz.t` (`com.mh.sqqk`) | `a,b` gần bằng x, y; `c=62028` [Chưa rõ] |
| `sqiz.o` (`com.mh.sqes`) | `o` đổi theo từng con (0–8), có thể là trạng thái AI hoặc hướng đi [Chưa rõ] |
| `sqiz.j` | `1` ở con đang bị thách đấu, `0` ở các con khác [Đo 1 lần] |

## Toạ độ và di chuyển

- **Hai hệ đơn vị.** Gói tin và map data dùng đơn vị server: ô 32, map 4992×736. Client vẽ bằng ô 48, nên toạ độ trong bộ nhớ = server × **1,5**. Ví dụ c2s/1169 cuối cùng là x=1315, y=640, còn trong bộ nhớ nhân vật có A=1973 (= 1315×1,5). [Đo]
- **c2s/1169** chỉ được gửi khi đang chạy, nhảy hoặc rơi (~100–130 ms/gói): `i32 x; i32 y; i32 state; 5 byte cờ`. State thấy được: 0 đứng, 1 chạy, 5 lên, 6 rơi. [Đo] Server không trả lời gói nào. Vị trí của người chơi khác đến qua s2c/1262.
- **MV1 (23/11, game 1.1.1, tiheo1 ở M1 khu 0, điện thoại có Frida, `captures/ml1-2026-11-23/move.jsonl` không đưa lên git)**: chạy phải 1,2 s, chạy trái 1,2 s, nhảy tại chỗ một lần bằng joystick và nút ⇑. [Đo]
  - Gói vẫn 17 byte như bản cũ. Cờ: `00 00 00 01 00` khi quay phải, `00 00 01 00 00` khi quay trái (byte 2 trái, byte 3 phải), `00 00 00 00 00` lúc nhảy không bấm hướng; gói chạm đất giữ hướng cũ. Đứng yên thì không gửi gì; lúc dừng gửi hai gói state 0 liền nhau (cách 1 ms).
  - **Chạy**: một gói mỗi 105–145 ms, mỗi gói đi 17–30 đơn vị x (thường 26), khoảng **230 đơn vị/giây** (hơn 7 ô 32). Lên dốc 45°: x và y cùng đổi 26 mỗi gói (704,398 → 730,372). Bước xuống mép nhỏ: state 6 rồi 7 (chạm đất) rồi 0.
  - **Nhảy**: y 416 → 400, 358, 325, 301, 286, 280 (state 5, mỗi gói chậm lại khoảng 9: trọng lực đều), rồi 288, 314, 357, 405 (state 6), 416 (state 0). Cao **136 đơn vị** (hơn 4 ô), cả cú nhảy khoảng **1,16 s**.
  - **Chân nằm đúng mép trên của ô**: đứng trên bục ở y 416 = hàng 13, bục y 352 = hàng 11. Trong 780 bản ghi `s2c/1262` của người chơi khác (314 gói, 3 phút), 118 bản ghi đứng yên có `y % 32 = 0`.
- **Lưới s2c/11.** Sau prefix là 3 lớp, mỗi lớp gồm `i32 n` và `n` byte. Số byte là `dimension1 × dimension2` (M1: 23 × 156 = 3588; M2: 35 × 90 = 3150).
  - `dimension1` là số hàng, `dimension2` là số cột. Lưới lưu theo từng hàng, từ hàng trên cùng xuống, mỗi byte là một ô 32 đơn vị server.
  - Vì vậy `x / 32` và `y / 32` của nhân vật (`s2c/11`), NPC và cổng chỉ thẳng vào ô của lưới. Ở M2 (2880 × 1120 đơn vị), cổng nằm ở x = 32 và x = 2848, đúng mép trái và mép phải. [Đo, `mapGrid` trong [world.ts](../../../src/protocol/world.ts)]

  | Lớp | Giá trị | Ý nghĩa |
  |---|---|---|
  | 1 | Nhiều mã (M2: 126 mã), 0 là ô trống | Hình vẽ của ô. Ở M2, bốn hàng cuối (31–34) có hình ở mọi cột: đó là mặt đất. Mã n là ô thứ n − 1 (đếm theo hàng) của ảnh tileset, ô 96 × 96 điểm ảnh, vẽ thành 48 đơn vị client (xem [Vẽ bản đồ](#vẽ-bản-đồ)). [Đo] |
  | 2 | M1: 15, 25, 26, 27, 47, 51, 89, 90; M2: 6 mã | **Loại ô cho di chuyển** (29/11, so chỗ từng mã với hình ở lớp 1 của M1): 15 ô trống (3066 ô), 27 mặt đất và bục (429 ô, nằm trên các ô cỏ 7, 8, 9, 10, 132), 47 thân thang (ô 11, 12), 51 đầu thang (ô 13), 89 và 90 dốc hai hướng (ô 123/16 và 122/14), 25 và 26 ở vài ô mép đất hàng 20–21. Mã khác nhau giữa các map: không khí (mã nhiều nhất) là 15 ở M1, 11 ở M4/M8/M11/M24/M25, 72 ở M7/M12/M15/M18–M21; đất là 27 hoặc 31. Sửa 30/11 (đọc code): client dùng thẳng mã thô làm lưới va chạm (`sqss.a` → `sqss.d`, không bảng tra theo tileset); mã là trường bit (0x10 đứng được, 0x20 thang, 0x08 đầu đi qua, 0x01/0x02/0x40 tường, dốc 0x41/0x42), xem [Đi lại](#đi-lại). [Đo vị trí và code] |
  | 3 | M1: `1` 3391 ô, `0` 164 ô, `2` 33 ô. M2: `1` 2937, `0` 182, `2` 31 | Ô `0`/`2` nằm thành từng đoạn ngang trùng với các bục vẽ ở lớp 1 (M2 hàng 30, cột 4–17), mỗi đoạn có một ô `2` (có thể là thang). Mặt đất ở hàng 31–34 lại có giá trị `1`, nên `1` không phải "ô trống" như từng suy luận. Nghĩa đúng của `1`/`0`/`2` [Chưa rõ]. MV1 (23/11): quanh chỗ tiheo1 chạy ở M1 (hàng 6–17, cột 12–30) lớp này toàn `1`, kể cả bục và dốc nhân vật đứng, nên **đây không phải lớp va chạm**. |

  **Đứng được ở đâu (MV1, 23/11):** do **mã hình ô của lớp 1** quyết định. Bục nổi ở M1 là dãy 35, 36, 39 (trái, giữa, phải; hàng 13, cột 17–19) và 35, 37, 37, 37 (hàng 11, cột 23–26), ô ngay trên đều là 0. Dốc là 126, 123, 132 (hàng 12) và 127 (hàng 13). Người chơi khác đứng yên chủ yếu trên ô 36, 35, 39, 33, 37, 34, 11, 126, và ô trên đầu gần như luôn là 0. Bảng "mã ô → đặc, bục, dốc" không có trong `s2c/11`. Logic va chạm nằm trong code native (`libgdx-flashds.so`), file map game lưu trên máy (`files/dyncache2/rs_mapM1.bin`, 35.760 byte) bị mã hoá. Muốn có bảng này: học từ chỗ đứng của người chơi trong `s2c/1262` ở từng map, hoặc gỡ code native. [Đo] (Sửa 30/11: đã gỡ code native: va chạm dùng **lớp 2** của `s2c/11`, không phải lớp 1; lớp 1 chỉ để vẽ, xem [Đi lại](#đi-lại).)

  App Rust vẽ bản đồ thu nhỏ từ lớp 1 (ô có hình) và lớp 3 (bục), rồi đặt nhân vật, NPC, cổng và boss vào theo cách quy đổi trên (App Rust).

- <a id="vẽ-bản-đồ"></a>**Vẽ bản đồ** (29/11, đối chiếu ảnh chụp M1 `captures/a1-2026-10-31/screens/s0s.png` với bản Unity). [Đo]
  - Ba số nguyên sau lớp 3 là **số ảnh tileset** và **hai ảnh nền** trong `GameAssets/maps`: M1 `1, 10019, 10020`; M12 `3, 10042, 10041`; M8 `4, 10040, 10039`; M15, M18–M21, M24 `5, 10045, 10045`.
  - Tileset là ảnh ×2: ô 96 px vẽ thành 48 đơn vị client (như ảnh nhân vật vẽ ×0,5). Tileset 1 rộng 960 × 1344 = 10 × 14 ô; mã lớn nhất ở M1 là 140.
  - <a id="toạ-độ-uv-của-ô"></a>**Toạ độ UV của ô** (REA 03/12): `sqss.a6` vẽ ô bằng `sql.a(Texture, 8 số nguyên)` (0x194d244) → `sql.a38`
    (0x2583a2c) gọi `sqz.a(II)F` / `sqz.a(III)F` cho bốn mép (0x2583fd4, 0x25840e0, 0x25841ec, 0x25842f8) rồi `SpriteBatch.draw` (0x2584948).
    `sqz.a(mép, cỡ ảnh)` = (mép + 0,25)/cỡ (0x2611068…0x2611078), `sqz.a(mép, dài, cỡ ảnh)` = (mép + dài − 0,25)/cỡ (0x2611108…0x261111c):
    lùi **0,25** điểm ảnh mỗi mép. Remake `TileLayer` + `MapViewSpec.TileUvInset` = 0,25 (trước 0,5).
  - Nền xa (`10019`, trời mây) và nền gần (`10020`, đảo và biển) cũng vẽ ở nửa cỡ, lặp ngang.
  - <a id="nền-gần"></a>**Nền gần phóng cùng hệ số với nền xa** (giả lập 06/12, 1.1.2, `captures/portrait-2026-12-03/emu/backdrop/far.py`, `near.py`): nền gần là `com.mh.squ`.
    `squ.b()` (0x73d8ec) lấy `s = sqos.a(cao stage)` như nền xa, rồi rộng `d = round(rộng ảnh·s)`, cao `e = round(cao ảnh·s)`
    (`sqos.a(IF)I` 0x1727ae8, ảnh đã chia nửa qua `q.sqh.a(II)` 0x1d633d0) và `i` = cao stage (`sqfr.f`); `squ.a(sql, int, int, sqno)` (0x73fd68)
    vẽ `sql.a(Texture, x, i, d, e, 36)`: neo trái-dưới ở **đáy stage**. Giả lập ra: stage 500 → 480×528 ở đáy 500 (mép trên −28, khớp ảnh);
    stage 1068 (dọc) → 854×940, mép trên 128; stage 967 → 774×851, mép trên 116. M1 10020 kín từ hàng 265 của ảnh ×2 (132,5 đơn vị·s), nên
    phần kín bắt đầu trên đáy nền xa (374 ở 1068, 338 ở 967): không có khe. Bản Unity trước 06/12 không phóng nền gần nên màn dọc hở một dải
    đen giữa dải trời (cao − 590) và mép trên nền gần (cao − 528), cộng phần trong suốt phía trên ảnh (`MapView.NearTop`). Bước trôi ngang
    của `squ.a(int, int)` (0x743618) ở màn dọc chưa đọc: bản Unity giữ 0,29 quãng camera, lặp theo rộng đã phóng. [Đo code]
  - Nền gần **bám đáy màn**: ở ba ảnh M1 với camera y 520, 568, 604, mép trên đều ở 500 − 528 = −28. Nó **trôi ~0,29** quãng camera đi ngang: camera x 524 → nền lệch 146, x 776 → 230 (camera tìm bằng `map-locate.py`, nền bằng so ảnh; sai số vài đơn vị). [Đo]
  - Ở M8 (ảnh `q26/a5.png`, camera x 6132 ở mép phải) nền lệch ~45 đơn vị so với công thức trên, và ảnh có lớp màu tối phủ (17h). Một ảnh chưa đủ để biết công thức ở xa mép trái là gì. [Chưa rõ]
  - <a id="nền-xa"></a>**Nền xa** (đọc code 30/11): là `com.mh.sqt.e`, ảnh nền **thứ nhất** của gói Map (`sqir.J` 0xee42f4 dựng `sqt` từ `sqjh.f`; ảnh thứ hai `sqjh.g` thành đối tượng `squ` ở 0xee7784, tức nền gần, vẽ trong `sqt.c(sql, int, int)` 0x728c70 qua `sqsq.a/b(IFIJ)`). `sqt.a()` (0x71db58) tính một lần: `s = sqos.a(cao stage)` (0x172797c: cao ≥ 601 thì cao/600, không thì 1), rộng `f = round(rộng·s)`, cao `g = round(cao·s)` (ảnh đã chia nửa), số bản `k` đủ phủ rộng stage, y đáy `j = sqos.a(sqt.a(600, cao), cao stage, s)` = `cao stage − round((634 − cao)·s)` (`sqt.a(int, int)` 0x72457c = a + b − 634; `sqos.a(int, int, float)` 0x1727d28 = b − round((600 − a)·s)). `sqt.b(sql, 0, 1)` (0x726218) vẽ `k` bản ở `(i·f, j)` neo trái-dưới (0x24) mà **không cộng camera**: nền xa đứng yên trên màn, mép trên ở `cao stage − round(634·s)` (stage 500: −134; M1 10019 cao 244 nên đáy ở 110). Unity `MapView.FarTop/FarScale` làm đúng vậy (trước đây ước lượng bám mép trên, trôi 0,1). [Đo code]
  - Camera dừng ở mép bản đồ: ở ảnh chụp, mép trái map trùng mép trái màn, mặt đất hàng 21 ở 404 đơn vị từ mép trên (stage cao 500, map cao 1104).
  - x, y của prefix là chỗ nhân vật lúc server gửi gói. Ở hai gói M1 đã bắt, y cộng 32 mới tới mặt đất/bục nhân vật đứng: (90, 640) → hàng 21, (900, 544) → hàng 18. [Đo 2 lần] Ở M7, M24 y = 5, ở M15 y = 32: nhân vật đặt ở mép trên map rồi rơi xuống; bản Unity cho rơi theo vật lý đọc trong code (trạng thái 6, chạm đất theo bit 0x10 của lớp 2, xem [Đi lại](#đi-lại)). [Đo giá trị và code]
  - Cả 13 map đã bắt (M1, M4, M7, M8, M11, M12, M15, M18–M21, M24, M25) ghép liền mạch với tileset của chúng; mã ô lớn nhất luôn nằm trong số ô của tileset (M1 và M11 đúng bằng ô cuối, 140 và 112). Đối chiếu với ảnh chụp: M1 ở ba vị trí camera và M8 khớp từng ô; các map khác chưa có ảnh chụp. [Đo]
  - Bản Unity: `npm run export:maps` xuất lưới của mọi gói `s2c/11` đã bắt ra `game-server/data/maps/<mã>.bin`; server gửi lưới trong gói Map (opcode 14, [game-server/README.md](../../../game-server/README.md)), client chỉ giữ ảnh (`Resources/MapArt.asset`) và một gói Map dựng sẵn của M1 (`Resources/OfflineMap.bytes`) để lúc chưa nối server vẫn có bản đồ. Bấm Đăng nhập (có nhân vật) là vào thẳng `WorldScreen`; màn vẽ lớp 1 bằng một mesh. NPC, cổng và quái: [map-entities](../map-entities.md) (lớp 3 là chỗ của quái).

- **NPC và cổng.** Cuối s2c/11 có danh sách `i32 n; n × {i32 id; string tên; u8 loại; i32 x; i32 y; i32 w; i32 h; u8; i32 p; i32 q}`, đơn vị server, rồi 12 byte chưa rõ. Đọc hết byte M1 và M2 (`mapData` trong [world.ts](../../../src/protocol/world.ts)). [Đo]

  | Loại | Tên (id) | x, y |
  |---|---|---|
  | 0 (cổng) | Cổ Phong (1010) | 34, 336 (mép trái) |
  | 0 | Lạc Cốc (1013) | 4960, 336 (mép phải) |
  | 0 | Vân Sơn (1015) | 4960, 656 (mép phải) |
  | 0 | Bản đồ (0) | 0, 656, w=64 [Chưa rõ] |
  | 2 (NPC) | Hương Lão Trần Bá 102, Vệ Binh Lê Dũng 111, Thành Chủ Nguyễn Khang 129, Bà Tư Hạnh 103, Lái Buôn 106, Pháp sư 161, Ngọc Nga 104 | 336,576 · 1167,672 · 1472,416 · 700,608 · 576,416 · 712,512 · 915,544 |

  Loại 0 là cổng: đứng ở cổng thì app hiện nút "Vào", bấm thì gửi `c2s/13 (mapId, id cổng)` và server chuyển sang map đích (B5: cổng Vân Sơn 1015 → M2). Xem [10-quests](10-quests.md#cổng). [Đo]

- <a id="đi-lại"></a>**Đi lại trên bản đồ** (game 1.1.2, đọc code 29–30/11, đối chiếu video `captures/ui1-2026-11-29/mv.mp4`: nhân vật chạy, nhảy). [Đo trừ chỗ ghi khác]
  - **Tick 40 ms** (`com.mh.sqes`, float 0.04 ở 0xbdbbe0), tối đa 2 tick mỗi khung hình. `sqes.a(float dt)` (0xbdbbe0): `e += Math.min(dt, 0.25f)` (0xbdc010, chuỗi `min`/`(FF)F`), rồi `while (e ≥ 0.04 && n ≠ 2) { e −= 0.04; n++ }` (0xbdc404, `cmp w8, 2` 0xbdc410), rồi `e ≥ 0.04` thì `e = fmodf(e, 0.04)` (0xbdcb08): phần tồn đọng bị bỏ. `sqla.render` (0x10e3fc8) gọi `r.a(dt)` (0x10e4f78) rồi gọi tick game `sqla.l()` đúng `n` lần (0x10e5748, đếm ở 0x10e55c8…0x10e560c), rồi `sqfr.b = r.a()` = `e/0.04` (hệ số nội suy, 0x10e608c). Mọi thứ của bản đồ (nhân vật, quái, người khác, thú) chạy trong tick đó nên cùng giới hạn. Unity: `FrameTicks` (dùng trong `PlatformBody.Update`; thú chạy theo `PlatformBody.AfterStep` nên cùng giới hạn; quái `MapEntities.Update` giới hạn 2 theo `Ticks.MaxPerUpdate`).
  - <a id="làm-mượt-khi-vẽ"></a>**Làm mượt khi vẽ** (đọc code 30/11): mỗi tick `sqlp.a(long t)` (0x123483c) ghi vị trí **trước** khi đi vào `sqlp.ad` (`sqsq.a(m.a, m.b, t)`, 0x19305d0). Lúc vẽ, `sqlp.a_(sql, x, y)` (0x1237ff4) đọc `sqfr.b` (α, 0x12385a8) và `sqfr.c` (tick, 0x12386a0), giới hạn `sqsp.a()` = 96 (0x12387a0), rồi `sqlp.a(F, I, J)` (0x1236bd4) = `ad.a(m.a, α, 96, t)` và `sqlp.b(F, I, J)` (0x12375e4) = `ad.b(m.b, α, 96, t)`: tick đã ghi = tick hiện tại thì cộng `sqsp.a(cũ, mới, α, 96)` = `rint((1 − kẹp01(α))·(cũ − mới))`, 0 khi bằng nhau hoặc lệch quá 96 (cách tính ở [character-sprites](../character-sprites.md#thú-cưng-vẽ)). Thân, mặt, mũ, áo, vũ khí, hiệu ứng vũ khí và tên vẽ chung trong `sqlp.b(sql, x, y)` (0x1292fa4, gọi ở 0x123a0dc) với cùng độ lệch. **Camera cũng được làm mượt** bằng `sqsq` riêng `sqt.r`: `sqt.a(long)` (0x72d2e4) ghi `(A, B)` của camera, `sqt.c` (0x728c70) và `sqt.b(sql, II)` (0x72b5d4) vẽ bằng `r.a(A, α, 96, t)`, `r.b(B, α, 96, t)` (0x729818, 0x729eac). Vậy nhân vật đi mượt mà vẫn đứng yên giữa màn. Unity: `MapView.HeroStepped` ghi vị trí cũ (`PlatformBody.PrevX/PrevY`) và camera cũ (camera tính từ chân cũ) mỗi tick vào hai `PetSmoothing`; `MapView.DrawnFeet` (nút `Hero`, gồm hình, tên, cánh, hào quang, quầng vũ khí) và `MapView.Follow` (camera) cộng độ lệch theo `PlatformBody.Alpha`. Vật lý, hộp đánh, thú (`Players.SetHero`) vẫn dùng vị trí tick. Sinh ra / sang bản đồ dựng `MapView` mới nên không nội suy tick đầu. Vật lý của nhân vật mình: `com.mh.sqcf.a(sqfk, sqt)` (0x8da148, 330 KB), `switch (sqlp.j)` ở 0x8dc0c4 (bảng nhảy 0x5c7e30). Đặt trạng thái: `sqlp.f(int)` (0x124b1e0) và `sqlp.d(trạng thái, hướng)`; hết hoạt ảnh thì `sqlp.a_()` (0x123c048) đổi trạng thái (8 → 2, 4 → 0); chạm đất 7 → 0 thì đặt trong vật lý (0x8ddcc0, vòng 7, [đệm chém](#chém-đệm)).
  - Trạng thái (cũng là `state` của `c2s/1169`, `s2c/1262`): 0 đứng, 1 chạy (cả bay), 2 trên thang, 3 rời thang, 5 lên, 6 rơi, 7 chạm đất, 8 bám thang. `sqlp.k` là hướng: 1 lên, 2 xuống, 4 trái, 8 phải (cộng lại là chéo); bảng `sqlp.b` (dx) = `{0,0,0,0,−1,−1,−1,0,1,1,1}`, `sqlp.c` (dy) = `{0,−1,1,0,0,−1,1,0,0,−1,1}` (clinit 0x1298f58). Hitbox `sqlp.m` (`sqno` a, b, c, d) 25 × 48.
  - Phím là `sqcf.e[5]` (chính là 5 cờ của `c2s/1169`): `e[0]` lên, `e[1]` xuống, `e[2]` trái, `e[3]` phải. `sqcf.a(int)` (0x93d550, nhả phím) xoá `e[3]` với mã 96/154, `e[2]` với 97/152, `e[1]` với 98/156, `e[0]` với 99/150 (bảng 0x5c7ebe).
  - <a id="cờ-phím"></a>**Cờ phím `e[0..3]`** (vòng 6, 02/12, giả lập lại toàn bộ, `captures/evidence-fix789-r6/rea/`):
    - Nhấn `sqcf.a(int, sqlp)` 0x938f14, như nhau ở mọi trạng thái 0–8 (`keys_states.out`): 99 → `e[0]` = 1 (0x93b4bc), `e[1]` = 0
      (0x93c470), `sqmi.a()` (0x93cdbc, đệm `sqcf.l` = 6); 98 → `e[1]` = 1 (0x93b3f8), `e[0]` = 0 (0x93c3b0); 97 → `e[2]` = 1 (0x93b45c),
      `e[3]` = 0 (0x93c410); 96 → `e[3]` = 1 (0x93b398), `e[2]` = 0 (0x93c354). Lần nhấn sau thắng: lên và xuống (trái và phải) không bao giờ
      cùng bật. Nhả `sqcf.a(int)` 0x93d550 chỉ xoá cờ của chính nó (0x93e2ac, 0x93e254, 0x93e1fc, 0x93e1a4) và không đụng đệm.
    - Tick tự xoá cờ (`tick_stores.*.out`: mọi lần ghi `e[]` trong `sqcf.a(sqfk, sqt)` 0x8da148 qua 106 kịch bản của Claude, cộng
      `probe_*.txt`):
      - nhảy từ đứng: `e[0]` (0x8f5500) và đệm (`sqmi.clear` 0x8f7344);
      - chạy (1) khi `e[0]` (đọc 0x900e18, 0x90766c) hoặc đệm còn: nếu ô giữa thân là thang thì canh giữa ô, xoá `e[3]` (0x909e5c), `e[2]`
        (0x90a04c), đệm (0x90a798), về đứng, **giữ** `e[0]`; tick sau mới bám (`probe_p_run_grab_x.txt`, `probe_p_run_rel_grab.txt`,
        `probe_p_run_turn_grab.txt`: giữ, nhả hay đổi hướng đều vậy). Không phải thang thì xoá `e[0]` (0x90a7f4) và đệm (0x90ab18) rồi mới
        xét nhả hướng / quay / hụt chân / nhảy: giữ lên mà quay, nhả hướng hay hụt chân thì không nhảy, cả tick sau
        (`probe_p_turn_up_hold.txt`, `probe_p_release_up_hold.txt`, `probe_p_edge_up_hold.txt`);
      - bám thang lên từ đứng (0 → 8): `e[3]` (0x8f1f5c), `e[2]` (0x8f2a30), đệm (0x8f4a9c), **không** xoá `e[0]`, nên giữ lên (hay nút nhảy)
        leo tiếp, giữ lên-phải không bước ra khỏi thang; bám xuống không xoá gì (`r_lad_down_hold` t1);
      - `sqcf.b()` 0x93f534 (chém, bấm chém trên thang, ra khỏi thang) xoá cả 5 phím và hai đệm ([đệm chém](#chém-đệm));
      - ra khỏi thang (3 → 0, đỉnh hay chân; vòng 7, `captures/evidence-fix789-r7/rea/lad_exit_up.out`, `lad_exit_down.out`,
        `exit_lr.out`): trong cùng tick, theo thứ tự `sqlp.f(0)` (0x8ea87c), `sqcf.b()` (CallVoidMethod 0x8ed47c, lấy id "b" "()V" ở
        0x8ed444; xoá `e[]`, `sqmi.clear` 0x9403f0 / 0x9406e4), rồi `sqfr.d()` (0x8eecc8) **xoá cả bảng phím** ([phím ảo](#phím-ảo)),
        sau cùng mới xét đất dưới chân `sqss.c` (0x8f4c28) → `sqt.d` (0x8f5690, bit 0x10): không có đất thì `sqlp.f(6)` rơi, phím vẫn đã
        bị xoá (`exit_noground.out`, ép `sqt.d` trả false). Ở ô gọi `sqt.d` 0x8ed190 / `cbz` 0x8ed1b8 không chạy qua trong các tick ra khỏi
        thang (`order_exit_up.out`, `order_exit_down.out`). Giữ lên (cần hay nút nhảy) thì đứng yên ở đỉnh; nhả sau đó bị `sqla.f` bỏ
        (bảng = 0), còn nút 99 thứ hai bấm sau đó được nhận (`d_lad_top_u_then_j`: nhảy ở t36);
      - bước ngang khỏi thang (2 → 6, đang leo mà có trái/phải; vòng 7, `trace_side_*.out`): phải xoá `e[1]` (0x901acc) và `e[0]`
        (0x9025fc), trái xoá `e[1]` (0x8fedb0) và `e[0]` (0x8ffc18); `sqlp.k` (bit hướng) = 8 (phải) hoặc 4 (trái), `l` = 1; không xoá
        bảng, không xoá đệm. Vì `k` đã là hướng bước nên tick rơi đầu tiên bước x luôn (+13 ở cấp 33: 2427 → 2440, `lad_exit_r.out`).
        Có phím ngang **đúng tick lẽ ra rời thang** thì vẫn bước ngang (vòng 8, `captures/evidence-fix789-r8/rea/exit_tick_side_*.out`): trong
        cùng tick `sqlp.f(3)` (gọi 0x8f5978 ở đỉnh, 0x8f5324 ở chân) rồi `sqlp.d(6, 8)` (0x9049a4; trái `d(6, 4)` 0x902784) và `sqlp.f(6)`,
        y giữ như đã tính (đỉnh: sau khi trừ bước leo, 270; chân: gióng theo hàng, 576), cùng các lần xoá `e[1]`, `e[0]` ở trên. Phím ngang
        tới khi đã ở 3 thì không bước (3 không xét phím ngang);
      - nhích lên trong lúc rời đỉnh (3): tick ở 3 đọc `sqlp.k` (0x8dc6e0) và chỉ khi `k` = 1 (đang leo lên) mới đọc `sqcf.g` (= phần dư / 3,
        0x8dea00) và trừ vào `m.b` (270 → 260 → 250 rồi gióng 240, `leave_y_lr.out`). Ép `k` = 8 thì không nhích (`leave_y_lr_k8.out`), nhưng
        leo thật thì bám và mỗi tick leo đều đặt `k` = 1 (lên) hay 2 (xuống) (`leave_y_k*.out`), nên remake (`LadderDir == DirUp`) đúng;
        bộ blind vòng 7 thấy "đứng yên" vì xuất phát ở 2 với `k` = 8;
      - giữ ngang được ghi nhớ riêng (`sqcf.k`, lớp `sqfw`, hai ô trái/phải và cờ ô nào mới hơn): nhấn thật đi qua `sqcf.a(mã, mã, sqlp)`
        0x9407cc, ghi ô bằng `sqfw.a(Z, I)` rồi mới gọi 0x938f14 (`jni/sqcf_a10.short`); nhả `sqcf.c(I)` 0x9415bc gọi 0x93d550, xoá ô
        (`sqfw.a(Z)I`) rồi với phím ngang gọi `sqcf.e()` 0x9431b0 (`scan_e.out`: lấy id ở 0x941da4). `sqcf.e()` chọn ô còn giữ (ô mới hơn nếu
        cả hai), chỉ khi `sqfr.d[mã]` > 1 (không thì xoá ô), rồi đặt cờ đó, xoá cờ ngược (0x943c50…0x944144) (`reassert_cases.out`: nhả phải
        khi trái còn giữ thì chạy trái; nhả 99 không gọi `e()`, `keyup_ladder_12.out`). Chém (a14) cũng gọi `e()` ngay sau `sqcf.b()`
        (lấy id ở 0x942a14), nên giữ hướng mà chém thì chém xong chạy tiếp ([đệm chém](#chém-đệm)). Rời thang xoá bảng nên `e()` sau đó không đặt lại
        (`exit_then_attack.out`). Các bộ giả lập trước vòng 8 gọi thẳng 0x938f14 / 0x93d550 nên bỏ qua ô này.
    - Unity: `PlatformBody` giữ 4 cờ (`PlatformBody.Keys.cs`: `KeyDown`, `KeyUp`, `ClearKeys`, chỉ số `PhysicsSpec.Keys`), tick `Step()`
      chỉ đọc cờ: hướng = phải ? 1 : trái ? −1 : 0, dọc = lên ? −1 : xuống ? 1 : 0. `ConsumeUp` (nhảy và ba nhánh sớm của chạy),
      `StopAtLadder` (chạy + lên ở ô thang), `TryGrabUp` (xoá trái/phải và đệm). `Step(dir, vertical, jump)`, `Update(…)`,
      `MapView.Move(…)` chỉ là lối tắt cho test và công cụ Dev: `Hold` đổi đầu vào đang giữ thành nhấn/nhả theo thứ tự lên, xuống, trái,
      phải. Vòng 7: `LeaveLadderTick` gọi `ClearKeys()` rồi `KeyTableCleared` (WorldScreen nối vào `KeyFeed.Clear`) trước khi xét đất;
      `StepOff` (bước ngang khỏi thang) xoá lên/xuống và đặt `_dirBits` theo hướng bước. Vòng 8: ba nhánh rời thang đi qua `Leave(dir)`
      (đặt `LeaveLadder` rồi bước ngang nếu có phím ngang); `_sideHeld` / `_sideLast` là ô `sqfw`, `ReassertSide()` là `sqcf.e()` (gọi khi
      nhả phím ngang và khi bắt đầu chém), `ClearKeyTable()` xoá ô cùng lúc với bảng.
  - **Tốc độ chạy** `sqlp.i` = `d(b(M)) × sqlp.N` = `d(min(max(0, M)/10 + 7, 9))` (10, 12 hoặc 13 đơn vị client mỗi tick), **lực nhảy** `sqlp.a` = `e(M)` = `min(max(0, M)/10 + 14, 16)`; `sqlp.c(sqcc)` 0x1233408, `sqlp.b(I)` 0x1234104 (`Math.max(0, M)` ở 0x1234284, `Math.min(…, 9)` ở 0x1234398), `sqlp.e(I)` 0x12344a0 (`max` 0x1234620, `min(…, 16)` 0x1234734). **`M` là cấp nhân vật**, không phải chỉ số riêng: bộ đọc bản ghi người chơi `sqpv.aa70` ghi `i32 cấp` (byte 33 của `s2c/1167`) vào `sqcc.M` ở 0x18eb734. `sqlp.a(sqcc)` (của mình, 0x121f800) và `sqlp.b(sqcc)` (người khác, 0x1228778) đều gọi `sqlp.c(sqcc)` (0x1228168, 0x1231250). Vậy cấp 0–9 chạy 10, nhảy 14; cấp 10–19 chạy 12, nhảy 15; cấp ≥ 20 chạy 13, nhảy 16. (Bản rà soát 30/11 gọi `M` là "chỉ số Di chuyển": sai tên, đúng công thức.) `sqlp.N` = 1 và `sqlp.O` = 0 khi `sqdk.a()` false (clinit 0x129ab4c, 0x129b0c4; khi true đọc cấu hình, có lẽ chế độ thử). `d(n) = floor(3n/2)` (`sqjp.a`), `sqjp.b()` = `d(32)` = 48 là cỡ ô client.
  - **Nhảy** (trạng thái 0 hoặc 1 bấm lên, không ở thang): chỉ nhảy khi ô ở hàng `(m.b + sqlp.ai + d(20))/48` (đỉnh hitbox − 3, `ai` = −33) có bit 0x08 (`sqt.a`, 0x7376ac; không khí 15, 11, 72 và nền 27 đều có). `sqlp.f(5)`: `l = a + O`, `q = 0` (0x12553b8, 0x12558bc), rồi `e[0]` bị xoá nên giữ lên không nhảy lại. Trạng thái 5 (0x8dc6ec): `q += l; m.b −= d(q) − d(q cũ); l −= 1`; `l = 0` thì `f(6)`; ô ở đầu không có bit 0x08 cũng `f(6)`. Cao 136 server = **204 client**, lên 16 tick.
    <a id="đụng-trần"></a>Đụng trần (vòng 6): hết đà (`l = 0`) thì tick đó không bước x (`c_run_jump3` t21, `rea/trace_apex_run_jump3.txt`:
    không có lời gọi bước trên không); đụng trần thì **vẫn** bước: thử ô đầu `sqt.a(B)Z` ở x cũ rồi mới gọi `sqcf.a(sqlp, sqno, sqss, sqt)`
    0x933078 (`r_bump_tap_r` t5: 5 → 6, x 2389 → 2402; `rea/ceiling_order.out`, `rea/trace_bump_tap_r.txt`). Unity: `PlatformBody.JumpTick`.
  - **Rơi**: `sqlp.f(6)` đặt `l = 1` khi trạng thái trước khác 6 (0x1253bdc). Trạng thái 6 (0x8dc864): `m.b += d(l); l += 2; nếu l > a thì l = a` (0x8de020, 0x8e1b7c, 0x8e6098). Vậy **trọng lực rơi +2/tick, tốc độ rơi tối đa = lực nhảy `sqlp.a`** (16 → 24 client mỗi tick): mỗi tick rơi 1, 4, 7 … 22, 24. Cả cú nhảy 16 + 13 tick ≈ 1,16 s (video 1,18 s). (Trước đây `GravityDown = 2`, `MaxFall = 16` chỉ suy từ video; nay đọc thẳng.)
  - **Chạm đất** lúc rơi (0x8e852c…0x8ff574): hàng chân `rF = (m.b + m.d)/48`, hàng trước `rP = (m.b + m.d − d(a))/48`. Ô dốc lên (`sqt.f`) ở cột mép phải `(m.a + m.c)/48` thì chân lên mặt dốc `(rF+1)·48 − (m.a + m.c) mod 48`; không thì ô dốc xuống (`sqt.e`) ở cột mép trái thì `rF·48 + m.a mod 48`; không thì ô đất (`sqt.d`) ở cột `(m.a + d(5))/48` hoặc `(m.a + m.c − d(5))/48` **và `rP ≠ rF`** thì đứng ở mép trên ô (`sqlp.a_(m.a, rF·48 − m.d)`, `f(7)`). Vì rơi tối đa d(a) mỗi tick nên điều kiện `rP ≠ rF` chính là "chân vừa qua mép trên ô": nhảy từ dưới xuyên nền được (323 lần trong dữ liệu người chơi).
  - **Đứng và chạy trên đất** (đuôi trạng thái 0/1 của `sqcf.a`, 0x8fa38c…0x9063c4; nhánh chạy phải 0x90c2b4…0x918d08): đứng được khi ô ở hàng chân `(m.b + m.d)/48`, cột `(m.a + d(5))/48` hoặc `(m.a + m.c − d(5))/48`, là đất (`sqt.d`), dốc lên hoặc dốc xuống; không thì `f(6)` (trừ khi bay). Chạy sang dốc: xét ô dốc xuống ở `((chân + i)/48, (m.a + i)/48)` → `sqlp.a_` rồi hướng 10, ô dốc lên ở `((chân − i)/48, (m.a + m.c + i)/48)` → hướng 9; không có nhánh leo bậc thẳng. `sqss.c(hàng, cột)` (0x194e098) trả 0 ngoài lưới; cuối tick `sqt.b(sqno)` kẹp hitbox trong bản đồ. Vậy rơi quá hàng cuối thì chân bị kẹp ở đáy (`D`) và không bao giờ chạm đất: nhân vật nằm ở đáy trong trạng thái rơi, không nhảy được. [Đo code]
  - **Lưới của client sau gói Map** (đọc code 30/11): gói `s2c/11` mang ba mảng `u8`, mỗi mảng có `i32` độ dài đứng trước (M1: 3588 = 23 × 156); `game-server/data/maps/M1.bin` trùng từng byte với gói bắt được ở `captures/ct1-2026-11-01/merge.jsonl` (lớp 1 ở byte 52, lớp 2 ở byte 3644). Client đọc vào `sqjh.h/i/j` theo thứ tự. `sqir.J` (0xee3c40): lớp 1 → lưới vẽ `sqss.c` (hàm dựng Java), lớp 2 → `sqss.a(sqir.a(i, rows, cols))` (0xef4718) → lưới va chạm `sqss.d`, đúng mã thô, không bảng tra; `sqss.c(hàng, cột)` đọc `d[hàng][cột]`. Lớp 3 → `sqir.M = sqir.a(j, rows, cols)` (0xee58c0), rồi mọi ô bằng 2 được thêm vào `sqir.p` (điểm sinh quái, `sqmh(cột, hàng)`) và **gán về 0** (0xee6688…0xee6e30): sau khi vào bản đồ, lưới đường đi của quái không còn số 2. [Đo code]
  - **Lưới sống trên máy** (Frida 30/11, game 1.1.2 ở M1, gắn vào tiến trình đang chạy, chỉ quét bộ nhớ đọc rồi tách, không cài hook): 23 mảng `byte[156]` liền nhau (đầu đối tượng ART, độ dài 0x9c) trùng từng byte với lớp 2 của `M1.bin`, gồm (21, 39) = 26 và (22, 39) = 15: lưới va chạm là mã thô của gói. Lớp 3: các hàng 14 và 20 tìm thấy ở dạng đã đổi 2 → 0, dạng thô (còn số 2) không có trong bộ nhớ, khớp code `sqir.J` ở trên. Không cần sửa dữ liệu bản đồ. [Đo]
  - **Tường khi đi ngang** (sửa 30/11, đọc lại từng lệnh): `sqt.h(t)` (0x7381f0) = **không** có bit 0x02 **và** `sqt.l(t)` (bit 0x40) false; `sqt.g(t)` (0x737e9c) = không có bit 0x01 và không có bit 0x40 (bản trước ghi ngược bit 0x40). Chạy và điều khiển trên không gọi `sqcf.a` (đi trái, `sqt.h`, 0x92aad4) / `sqcf.b` (đi phải, `sqt.g`, 0x92bd08) ở ô (giữa thân, cột phía trước cách `i`); lúc chạy cờ đẩy = 1 nên hitbox dồn sát mép tường; sau khi chạy ngang còn xét ô (chân − 1, mép) bằng `sqt.h` (0x928248, 0x928a10). Vậy: không khí 15, 11 (có cả 0x01 và 0x02), không khí hang 72 (0x48) và đất 80 (0x50) (có 0x40), nền 27, thang 47/51/35, dốc 89/90/65/66 đều không chặn; **ô mép trái 26 (0x1a) chặn khi đi phải, ô mép phải 25 (0x19) chặn khi đi trái**; 20, 22, 0 chặn. **Trên không** (`sqcf.a(sqlp, sqno, sqss, sqt)` 0x933078) cờ đẩy là 0 (`w7 = 0` ở 0x934758, 0x935eec): chỉ chặn, không dồn hitbox; rồi dò thêm ô ở **hàng chân** `(m.b + m.d)/48`, cùng cột phía trước, bằng `sqt.h` khi đi trái, `sqt.g` khi đi phải (0x9347bc, 0x935f50): là tường cũng chặn (Unity: `PlatformBody.BlockedAhead`, test `In_the_air_a_wall_at_feet_height_blocks_without_pushing`). Ở M1 cột 39 nhân vật dừng sát vách (`m.a = 39·48 − m.c`), phải nhảy lên bậc; mô phỏng mọi lưới không còn chỗ nào rơi xuống đáy (`MapFloorTests`). Bậc chéo 26 ở M1 cột 94–95 là các bục phải nhảy. [Đo code]
  - Trước đây Unity có `Bottom()`: rơi tới đáy thì coi như đứng, nên nhân vật chạy, nhảy dọc đáy bản đồ dưới mọi nền ("đi xuyên phía dưới"). Nay theo code: kẹp ở đáy, vẫn rơi.
  - **Loại ô (lớp 2) là trường bit**, các hàm tĩnh của `com.mh.sqt`: `c` = bit 0x20 thang (0x7377fc), `d` = bit 0x10 mặt đứng được (0x73794c), `f` = `& 0x41 == 0x41` dốc lên bên phải (0x737d44), `e` = `& 0x42 == 0x42` dốc xuống bên phải (0x737bec), `a` = bit 0x08 đầu đi qua được (0x7376ac), `l` = bit 0x40. Ví dụ: 27, 31, 80, 25, 26, 20 đứng được; 47, 35, 63 thang; 51 (0x33) vừa đứng được vừa thang (ô đỉnh thang trên nền). Chân đứng ở mép trên ô đất của lớp 2; lớp 1 vẽ trang trí của nền ở hàng trên.
  - **Thang** (đọc code 30/11):
    - Bám: đứng/chạy bấm lên, ô giữa thân `((m.b + m.d/2)/48, (m.a + m.c/2)/48)` là thang → `m.a = cột·48 + (48 − m.c)/2`, `sqlp.d(8, 1)` (`sqlp.c_` 0x8eced8, `sqlp.d` 0x8ee2c8). Bấm xuống, ô dưới chân `((m.b + m.d + d(8))/48, cột giữa)` là thang → `sqlp.a_(cột·48 + (48 − m.c)/2, hàng·48)` (thân vào ô thang), `sqlp.d(8, 2)` (0x8efd64, 0x8f1008). Bám lên xoá `sqcf.e[3]`, `e[2]` và `sqcf.l.clear()`, giữ `e[0]`; bám xuống không xoá gì; đang chạy mà
      lên ở ô thang thì về đứng trước, tick sau mới bám (vòng 6, [cờ phím](#cờ-phím)).
    - Trạng thái 8 kéo dài hết hoạt ảnh bám rồi `sqlp.a_()` gọi `f(2)` (0x123e384). `sqlp.f(8)` gọi `sqci.b_(1)` (hàng `g[1]` dài 6, xem Tư thế), và `sqlp.a_()` chạy **trước** vật lý trong mỗi tick (`sqir.e_` 0xf19ea8: `sqlp.a_()` ở 0xf2676c, `sqcf.a` ở 0xf293ec); nhánh 8 xét `sqci.c_()` (bước cuối, 0xc350f4) trước rồi luôn tăng bước (`sqfa.a_()` 0xc31af4: `o = (o + 1) mod độ dài`). Vậy **bám thang kéo dài 6 tick**; tick thứ 7 đổi sang 2 rồi vật lý leo luôn trong tick đó. (Trước 30/11 ghi 3 tick theo `g[0]`: sai hàng.) [Đo code]
    - Trạng thái 2 (0x8dc3ec) mỗi tick: giữ lên → `sqlp.o = true`, nếu `k == 2` thì `k = 1` và `sqlp.g.j()`; `sqlp.e(0, i·c[1])` (**leo lên bằng tốc độ chạy `sqlp.i`**); nếu ô `((m.b + d(10))/48, cột giữa)` không còn là thang thì `sqcf.f = chân − (hàng đó + 1)·48`, `sqcf.g = f/3`, `f(3)`. Giữ xuống → `o = true`, `k = 2` (`g.k()`), `sqlp.e(0, i·c[2])`; ô ở hàng chân không phải thang, hoặc là thang có bit đứng được, thì `sqlp.d_((hàng chân − 1)·48)` (chân lên mép trên ô) và `f(3)`. Không bấm → `o = false` (hoạt ảnh dừng). Sau đó giữ trái → `sqlp.c_(m.a − 16)`, `sqlp.d(6, 4)`; giữ phải → `m.a + 16`, `sqlp.d(6, 8)`: bước ra khỏi thang và rơi.
    - Trạng thái 3 (0x8dc574): nếu `k == 1` thì `m.b += sqcf.g · c[k]` (lên `g` mỗi tick); hết hoạt ảnh (`sqlp.d.c_()`, bước 2 của `g[0]`; `sqlp.f(3)` gọi `b_(0)` nên bước về 0, `sqlp.a_()` tăng bước trước vật lý, nên **trạng thái 3 đi đúng 2 tick**) thì `sqcf.f = sqcf.g = 0`, `m.b = (m.b/48)·48`, `f(0)`, gửi `sqnh.F()`, rồi ô dưới chân không có bit 0x10 thì `f(6)`.
    - Leo lên mà thân trên vẫn ở thang, nhưng ô hàng chân `(m.b + m.d)/48` có bit đứng được (ô 51, nền mà thang xuyên qua) và ô hàng đỉnh `m.b/48` là thang (0x8f6c14): `sqcf.f = chân − (hàng chân + 1)·48` (âm), `sqcf.g = f/3`, `f(3)`. Trạng thái 3 lùi xuống `|g|` mỗi tick trong 2 tick rồi `m.b = m.b/48·48`; vì `2|g| < |f|` nên chân luôn còn trong ô 51 và `m.b/48·48` kéo lên mặt ô: nhân vật dừng ở nền giữa thang. [Đo code]
    - Đỉnh bản đồ: hàng tính bằng phép chia nguyên của Java (cắt về 0), nên `(m.b + d(10))/48` vẫn là hàng 0 khi `m.b` âm tới −62; cuối mỗi tick `sqt.b(sqno)` (0x73a048) kẹp hitbox trong bản đồ (`m.b < 0` thì 0, `m.b + m.d > D` thì `D − m.d`, tương tự ngang). Thang chạm hàng 0 thì nhân vật dừng ở mép trên bản đồ, vẫn trên thang. [Đo code]
    - Tư thế: hình thang là `sqlp.g` (lớp `com.mh.sqcq`, dựng bằng `sqbr.i` 0x866dfc với **động tác 5**, 4 bước). Bảng tick `sqcq.g` (clinit 0x9a96bc): `g[0] = {0, 0, 0}` lúc rời thang (3, `sqlp.f(3)` gọi `b_(0)`), `g[1] = {1, 2, 3, 1, 2, 3}` lúc **bám (8) và leo (2)** (`sqlp.f(8)`, `f(2)` gọi `sqci.b_(1)`, mid[48]). `sqfa.b_(x)` (0xc307d0): cùng chế độ thì `o = o mod độ dài`, khác thì `o = 0`, `l = x`; hai giá trị giữ qua các trạng thái (bước ra khỏi thang sang ngang không đổi). Trạng thái 2 chỉ tăng bước khi `sqlp.o` (tick trước có bấm), **cả lúc leo xuống bảng vẫn chạy xuôi** (`sqlp.a_` chỉ gọi `sqfa.a_()`, o + 1); đổi chiều thì một lần `sqcq.j()` (0x9a710c: o + 1, quá cuối thì 0; xuống → lên) hoặc `sqcq.k()` (0x9a7d08: o − 1, âm thì bước cuối; lên → xuống), chỉ khi `k` đổi (0x8dfcd4, 0x8e3528). `sqlp.f(8)` đặt `sqlp.d = sqlp.g` (0x124ddc8). Các hình khác của `sqlp`: `e` = `sqbr.a` (đứng, động tác 0), `U` = `sqbr.b` (chạy, động tác 1, 6 bước), `f` = `sqbr.c` (động tác 2, 4 bước), `V` = `sqbr.g` (nhảy), `h` = `sqbr.h` (rơi, chạm đất là bước 2). [Đo code]
  - **Bay bằng cánh**: `sqlp.t` chép từ `sqcc.ak` mỗi lần `sqlp.f` (0x124b738), và cả trong `sqlp.a(sqcc)` (0x121fd98) / `sqlp.b(sqcc)` (0x1228d10); `sqcc.b()` (0x8ccd50) đặt `ak = false` (0x8cd0dc → 0x8cd1bc) rồi `ak = true` (0x8cdd88 → 0x8cde70) khi một món trong `sqcc.J` (đồ đang mặc) có `sqr.d == 4` (`cmp w8, 4` 0x8cdd28); người khác: bộ đọc `sqpv.aa70` đặt `ak = (ao ≠ 0)` (`ao` = `trangBị[4]`, 0x18f13bc…0x18f1464, ghi ở 0x18f16a4), tức loại 4 trong `data/items.json`: Cánh Tiên, Cánh Quỷ (cấp 1–3). Khi `t`: đứng bấm lên → `sqlp.d(1, 1)`; bấm xuống → `d(1, 2)` trừ khi ô dưới chân là đất không phải thang; trạng thái 1 đi `sqlp.e(b[k]·i, c[k]·i)` (0x926bc8), tức 8 hướng bằng tốc độ chạy; phần cuối của trạng thái 0/1 chỉ `f(6)` khi `!t` (0x905c38, 0x906f7c), nên không rơi. Va chạm khi bay (sqcf.a 0x8fcb48…0x8ff090): có thành phần xuống mà ô `(chân + d(8), cột giữa)` là đất không phải thang thì `f(0)`; có thành phần trái thì `sqcf.a(m, p, map, sqt, true)` (0x92aad4): ô `((m.b + m.d/2)/48, (m.a − i)/48)` là tường trái thì `m.a = (cột + 1)·48` và bỏ tick; phải thì `sqcf.b` (0x92bd08): ô `(giữa thân, (m.a + m.c + i)/48)` là tường phải thì `m.a = cột·48 − m.c` và bỏ tick. Tường trái `sqt.h(t)` = không có 0x02 và không có 0x40 (0x7381f0), tường phải `sqt.g(t)` = không có 0x01 và không có 0x40 (0x737e9c), xem dòng Tường khi đi ngang. Sau `sqlp.e`, nếu k đúng 4 hoặc 8 thì xét thêm ô `(chân − 1, (m.a − 1)/48)` hoặc `(chân − 1, (m.a + m.c)/48)` bằng `sqt.h` và dồn ra mép ô (0x926c0c…0x928fb0; chạy cả khi đi bộ). Không có kiểm tra trần: bay lên chỉ dừng ở mép trên bản đồ do `sqt.b(sqno)` kẹp. Hình cánh chưa đọc. [Đo code]
  - <a id="cánh-đi-sát-đất"></a>**Cánh: chỉ giữ ngang thì đi như đi bộ** (05/12, giả lập + vết lệnh, `captures/evidence-wing-ground-0512/`):
    ở trạng thái 1, `sqcf.a` 0x8da148 đọc `t` (0x8eacd0) rồi chỉ vào nhánh bay khi cờ lên `e[0]` hoặc xuống `e[1]` đang bật (biến cục bộ
    `[sp,#0x1c]`, `[sp,#0x10]`, 0x8f24b8…0x8f4fe8). Chỉ giữ trái/phải thì chạy **đúng nhánh đi bộ**: chặn tường (`sqcf.a` 0x92aad4 /
    `sqcf.b` 0x92bd08), xét ô ở hàng chân (đất `sqt.d`, dốc `sqt.e`/`sqt.f`) và đi theo dốc như người không cánh (vết `tr_s1_fly.txt` và
    `tr_s1_walk.txt` chỉ khác ở các lần đọc `t`; không đọc đệm nhảy `sqcf.l`). Khác duy nhất: hàng chân không có đất thì ở 0x9175b0 đọc `t`,
    có cánh thì nhảy tới 0x925404 (bước `sqlp.e(b[k]·i, c[k]·i)` như khi bay, giữ độ cao) thay vì `f(6)`. Đo bằng giả lập (`native.txt`):
    đứng trên đất M1 rồi giữ trái/phải qua dốc (s1, s2, s3), có cánh và không cánh cho cùng dãy toạ độ; bay lơ lửng cao 13 rồi giữ ngang
    (h1–h3) giữ độ cao tới khi ô dốc vào hàng chân rồi leo dốc.
    Hàng chân có đất thì native **không kéo chân về mặt đất** (vết `tr_raise13_t8.txt`, `tr_h39_t13.txt`, `tr_h13_t10.txt` của lần kiểm
    05/12): sau chặn tường (`sqt.h` 0x7381f0) nó chỉ xét ô dốc phía trước, đi trái: (hàng chân, cột (phải − 13)/48) là `sqt.f`, rồi
    ((chân − 13)/48, (trái − 13)/48) là `sqt.e`; đi phải: ((chân + 13)/48, (trái + 13)/48) là `sqt.e`, rồi ((chân − 13)/48, (phải + 13)/48)
    là `sqt.f`. Trúng thì đặt vào góc ô (`sqlp.a_(II)`, ví dụ 0x9240b0) và đi chéo k = 5; trượt thì cũng tới 0x925404, giữ độ cao. Vì vậy
    bay lơ lửng mà chân lọt vào hàng có đất (khối đi xuyên được, nền, dốc) thì vẫn bay ngang ở độ cao cũ.
    Unity: `PlatformBody.WalkOnGround` (`PlatformBody.Fly.cs`): hướng thuần ngang và `FeetOnGround` (ô ở hàng chân, cột mép trái + 7 hoặc mép
    phải − 7, là đất hoặc dốc, như `sqt.d/e/f`), và chân **đang ở đúng mặt đất** (`Ground()` cách `Y` ≤ `PhysicsSpec.SurfaceEps`) hoặc
    `SlopeAhead` (bốn ô trên, bước = `RunSpeed`; 13 lúc đo là tốc độ `i` ở cấp 33, cấp khác chưa đo) thì đi như `RunTick` (`Ground`, `StepX` có dồn tường) nhưng không nhảy; không thì bước bay
    như cũ. Khi trúng dốc lúc đang lơ lửng, remake hít xuống mặt dốc bằng `Ground()` chứ không đặt vào góc ô như native: đó là lệch dốc chung
    của người đi bộ (dưới). Trước 05/12 bay ngang không xét đất: đeo cánh đi trên đất gặp dốc hay bậc thì đi thẳng xuyên vào đất (mô phỏng
    mọi bản đồ: 511/2508 lượt lún ≥ 12 đơn vị, nay 0). Kiểm 25 ca native/remake (M1, M3, M7, M8, M24; có cánh và không cánh): đất phẳng,
    mép vực, tường, quay đầu, lơ lửng cao 13/26/39 trên đất phẳng, khối và dốc đều khớp từng tick; chỉ còn lệch dốc chung. Test:
    `Winged_hero_on_the_ground_walks_slopes_like_a_plain_one`, ca `w_hover_l`, `w_hover_in_floor_r`, `w_hover_over_slope_l` (khớp từng
    tick). Remake riêng (cả người đi bộ): M7 dốc 0x41 hàng 21/22 cột 26–27 kẹt ở 1271,1020.5, native đi tiếp tới 1332,960; chưa sửa.
    Còn lệch: chi tiết từng tick trên dốc là lệch dốc chung của người đi bộ (`slope_down`, `slope_up`, xem dưới); ca `fly_ur_r` nay đã đọc: nhả
    lên khi đang k = 9 thì nhánh phải xét `k == 8`, `10`, `9` (0x90c16c, 0x90d46c, 0x90ea84), và với k = 9: nếu hàng chân (`(m.b + m.d)/48`)
    bằng hàng chân − i, cột mép phải đổi qua cột mới, hai ô (hàng chân, cột mới) và (hàng chân − 1, cột mới) đều không là `sqt.f` thì đặt
    `m.a = cột mới·48 − m.c`, `m.b = hàng chân·48 − m.d` (0x91c37c…0x920d78) rồi `k = 8`. Đây là nhánh hết dốc lên của người đi bộ (dốc trong
    game gốc là đi hướng 9/10), nên sửa cùng lệch dốc, chưa làm.
  - <a id="cánh-trượt-mép"></a>**Cánh: bay chéo vào cạnh khối nền thì trượt dọc mép** (người dùng chọn 06/12, **khác game gốc**): game gốc
    chặn tường khi bay chỉ ở hàng giữa thân **trước** bước (`sqcf.a` 0x92aad4 / `sqcf.b` 0x92bd08, ở trên), gặp tường thì dồn ra mép ô và
    bỏ cả tick; bước chéo đổi hàng nên thân lấn vào cạnh khối nền, tick sau hàng giữa thân nằm trong ô tường và bị kéo giật ngược tới 34
    đơn vị rồi đứng khựng ở mép (video người dùng 06/12 "đến góc nó bị giật"; mô phỏng mọi ô M1/M7/M8, 8 hướng, 30 tick: 1287, 4705, 4848
    lượt lùi). Remake (`PlatformBody.DiagonalFlyX`, `PlatformBody.Fly.cs`): bước chéo xét hàng giữa thân lúc này, hàng giữa thân sau bước
    (tường trái/phải theo hướng) và hàng chân sau bước (`sqt.h` cho cả hai hướng, như đẩy ra sau bước ngang); có tường thì phần ngang dừng
    ở mép, phần dọc vẫn đi. Mọi lần dồn ra mép khi bay (chéo, chặn trước bước ngang, đẩy sau bước ngang) không bao giờ lùi ngược hướng
    giữ: thân đã lấn sẵn thì giữ nguyên X. Bay thẳng một hướng không đổi so với game gốc (mô phỏng trên 8 bản đồ: 0 lượt lùi khi giữ một
    hướng; giữ xen kẽ ngang ↔ chéo: M1 1182 → 54, M8 3550 → 152, phần còn lại là lúc đáp sát tường theo luật đi bộ). Test
    `Winged_hero_flying_into_a_ledge_corner_never_jerks_back`, `Winged_hero_switching_straight_and_diagonal_at_a_one_way_edge_keeps_going`.
    Server không đổi (`movement::check_winged` cho qua). Bộ tìm đường chạy cùng `PlatformBody` nên tự theo.
  - <a id="cánh-xuyên-trụ"></a>**Cánh: bay ngang xuyên trụ đá đặc** (người dùng 20/12: "map ln không bay xuyên qua được", **khác game
    gốc**): game gốc chặn cánh ở mọi ô tường, nên ở Luyện Ngục 1–4 (trụ cột 13–14 cao gần hết bản đồ) phải bay vòng lên đỉnh mới sang
    được bên kia. Remake (`PlatformBody.Pillar.cs`, `ThroughPillar`): dãy ô đặc (chặn cả hai bên, không đất, không thang) có ô trống ở
    cả hai đầu thì thân đeo cánh đi qua, mỗi tick một bước chạy như thường, kể cả khi đi sát đất.
    - Đã vào trụ thì đi ngang tới khi ra hẳn dù nhả cần (theo hướng mặt), nên không dừng trong đá; giữ ngược lại thì quay ra. Giữ chéo
      thì đi kèm phần dọc, trừ khi xuống ngang nền hai bên trụ (khỏi ra khỏi trụ trong lòng đất).
    - Vẫn chặn như cũ: người không cánh, lúc nhảy và rơi; mép bục một chiều ([trượt mép](#cánh-trượt-mép)), kể cả khi mép đó nằm ngay
      trên đỉnh trụ; khối đặc chạm mép bản đồ; đất chặn hai bên (`14`, sườn bục M7, M12).
    - Chỉ có tác dụng ở M18–M23 và vài ô trụ dưới mép bục ở M8, M9. Thử phím ngẫu nhiên 4000 lượt mỗi bản đồ, trước và sau sửa: 22 bản
      đồ kia trùng từng toạ độ; nhả cần 40 tick mà còn trong đá: M18 39 → 1 (đang [xuyên nền](#cánh-xuyên-nền) thẳng xuống cả trụ
      dưới bục, chờ thêm thì ra), M22 26 → 0, M23 59 → 0.
    - Bộ tìm đường và tự động chạy cùng `PlatformBody` nên cũng bay xuyên. Server không đổi (`movement::check_winged` cho qua). Test
      `Winged_hero_flies_sideways_through_solid_pillars`, `Pillars_stop_walkers_and_only_open_ones_let_wings_through`.
  - <a id="cánh-xuyên-nền"></a>**Cánh: giữ xuống để xuyên nền** (project đặt 05/12, sửa 06/12, **khác game gốc**): game gốc bay xuống
    dừng ở nền đầu tiên (ô `(chân + d(8), cột giữa)` là đất không phải thang thì `f(0)`, ở trên) và đứng trên đất bấm xuống thì đứng
    yên, nên không xuống dưới một bục được bằng cánh. Remake có hai lối xuyên khi giữ **chỉ** xuống (không kèm trái/phải); từ 09/12 đang
    bay chéo xuống chạm nền cũng xuyên ([cánh chéo xuyên nền](#cánh-chéo-xuyên-nền)):
    - **Đang bay xuống** (trạng thái chạy, k = 2) mà chạm nền: xuyên ngay tick đó (`PlatformBody.Fly`, nhánh `dy > 0 && GroundBelow`),
      không có tick đứng, không chậm lại (mỗi tick vẫn xuống đúng một bước chạy), rồi bay tiếp; giữ mãi thì qua mọi nền và chỉ đáp ở
      khối nền đáy của cột. Sửa 06/12 theo người dùng: "đeo cánh bay đi xuống chạm 1 mảng nó giật 1 cái đứng rồi mới xuống tiếp; sửa
      thành khi nào chạm tận cuối map mới dừng còn không vẫn đi". Trước đó (05/12) chạm nền là đáp như game gốc rồi phải giữ thêm 8 tick.
    - **Đứng trên nền** (kể cả vừa nhả cần đúng lúc chạm nền) mà giữ chỉ xuống đủ `PhysicsSpec.FlyPassHoldTicks` (8 tick, 0,32 s): xuyên.
      Giữ lại 8 tick ở đây để chạm xuống ngắn không rơi khỏi bục ngoài ý muốn; người giữ liên tục từ trên không thì không gặp nhánh này.

    Xuyên khối nền ở cột giữa (`PlatformBody.PassUntil`: các hàng đất liền nhau, không tính thang); đã bắt đầu thì đi hết khối dù nhả
    cần (khỏi lơ lửng giữa đất). Khối nền chạm đáy bản đồ (dưới nó cột giữa không còn nền) thì không xuyên: đáp như game gốc. Ô đặc chặn
    cả hai bên (không đất, không thang, không bit cho qua; ô `00`) nằm liền dưới đất cũng thuộc khối (`PlatformBody.BlockTile`, 09/12):
    trước đó xuyên mép bục có trụ đặc bên dưới (M8 hàng 24–26 cột 39: `1a` / `00` / `1b`) là "ra khỏi khối" ngay trong ô `00`, bay tiếp
    xuống đáp trong tường, bước ngang kế bị dồn ra mép 29,5 đơn vị; giờ cột đó tính cả trụ, dưới trụ không còn nền thì là khối đáy (đáp
    trên bục), còn nền thì xuyên hết cả trụ. Quét 30 bản đồ, giữ xuống 90 tick từ 145 811 điểm: kết thúc với chân trong ô đặc 1713 →
    1086 (số còn lại là điểm xuất phát nằm sẵn trong tường). Test `Winged_hero_does_not_stop_inside_a_solid_tile_under_a_ledge`. Nhả cần
    giữa trời vẫn đứng giữa trời như game gốc; muốn đáp xuống một bục giữa thì nhả đúng lúc nền ngay dưới chân (`PlatformBody.GroundJustBelow`), bước ĐÁP của
    bộ tìm đường làm vậy ([quest-pathfind](../quest-pathfind.md#bay-khi-đeo-cánh)). Thang không đổi:
    ô thang không tính là nền. Server không phải đổi (`movement::check_winged` cho qua mọi gói trạng thái 0, 1 khi đeo cánh; tốc độ và biên
    kiểm ở chỗ khác, xuyên vẫn đi một bước chạy mỗi tick). Test `Winged_hero_flying_down_passes_every_platform_until_the_bottom_one`,
    `Winged_hero_holding_down_on_a_platform_flies_through_it`; ca native `c_fly_down_land` vẫn chỉ so tới tick giữ thứ 7 sau khi đáp. Ba ca
    native bay xuống chạm lại nền M7 2600/576 (`c_fly_down_land`, `r_fly_j_then_d`, `p_jd_then_u`): game gốc đáp, remake sẽ xuyên vì dưới
    576 cột đó còn nền, nên test chạy ba ca này với nền dưới khối 576 ở cột giữa bị bỏ (`Case.BottomFloor`); thân native không xuống dưới
    khối đó nên bản đo không đổi và vẫn so đủ từng tick.
  - <a id="cánh-chéo-xuyên-nền"></a>**Cánh: đang bay chéo xuống chạm nền thì xuyên như bay thẳng xuống** (người dùng 09/12: "bay thẳng
    xuống thì qua địa hình còn bay chéo thì bị mắc", chọn "Xuyên nền như bay thẳng"; **khác game gốc**): game gốc bay chéo xuống (k = 6,
    10) chạm nền thì đáp (`f(0)`; bản đo `c_fly_ul_dl`, `r_fly_j_d_r`), và còn giữ chéo xuống thì đổi đứng ↔ bay mỗi tick tại chỗ. Bản
    phát hành tới v0.1.116 giữ đúng như vậy: quét 30 bản đồ (145 811 điểm xuất phát, giữ chéo xuống 90 tick, cấp 104) có 124 510 /
    125 020 lượt (trái / phải, 85%) kết thúc nhấp nháy tại chỗ trên nền đầu tiên. Remake (`PlatformBody.Fly`, nhánh `dy > 0 &&
    GroundBelow`, và `PlatformBody.PassStep`): chạm nền mà cột giữa còn nền bên dưới (`PassUntil`) thì xuyên ngay tick đó, **vẫn đi
    chéo** (mỗi tick một bước chạy cả ngang lẫn dọc, phần ngang chặn tường như [trượt mép](#cánh-trượt-mép)), tới khối nền đáy mới đáp;
    đáp rồi còn giữ chéo xuống thì đi ngang trên nền ([dưới đây](#cánh-chéo-xuống-trên-nền)). Trong lúc xuyên:
    - còn giữ chéo xuống thì đi kèm phần ngang; cột mới có khối dày hơn thì xuyên hết khối đó; cột mới là khối đáy (dưới không còn nền)
      thì bỏ phần ngang, xuống thẳng trong cột cũ, khỏi chui ngang vào đất mà không ra được;
    - nhả cần hay đổi hướng giữa chừng thì xuống thẳng tới hết khối rồi mới theo cần (như bay thẳng: khỏi lơ lửng giữa đất).

    Hệ quả đã báo người dùng: không còn hạ xuống một bục giữa bằng cách lượn chéo; muốn đứng trên bục đó thì nhả cần đúng lúc nền ngay
    dưới chân, hoặc bay ngang sát mặt bục. Đứng / đi trên nền mà giữ chéo xuống vẫn là đi ngang (không xuyên), nhưng bước hụt khỏi mép
    bục là bay chéo xuống và xuyên các nền bên dưới. Quét lại 30 bản đồ: nhấp nháy tại chỗ 124 510 / 125 020 → 0; lùi ngược hướng giữ
    124 / 97 (bản 07/12: 128 / 129, đều là dồn ra mép theo luật đi bộ); kết thúc với chân trong ô đặc 636 / 996 → 440 / 770. Bộ tìm
    đường dựng cạnh bằng chính `PlatformBody` nên tự theo; bước ĐÁP (giữ chỉ xuống, nhả khi `GroundJustBelow`) không đổi. Server không
    đổi (`movement::check_winged`). Test `Winged_hero_flying_diagonally_down_passes_every_platform_like_straight_down`; hai ca native
    `c_fly_ul_dl`, `r_fly_j_d_r` chạy với khối 576 ở cột đáp là nền đáy (`Case.BottomFloor` + `Case.LandLeft`), bản đo giữ nguyên.
  - <a id="cánh-chéo-xuống-trên-nền"></a>**Cánh: trên nền giữ chéo xuống thì đi như giữ ngang** (người dùng 07/12, video `error-fly`
    ở M1 chân dốc cột 21–22, **khác game gốc**): game gốc đứng trên nền giữ chéo xuống (k = 6, 10) thì nhánh đứng bắt đầu bay ngang
    (`sqlp.d(1, …)`, chưa đi), tick sau có phần xuống mà ô `(chân + d(8), cột giữa)` là đất nên `f(0)` đáp lại, rồi lại bắt đầu bay:
    trạng thái đổi 0 ↔ 1 mỗi tick tại chỗ, hình đổi dáng đứng dang cánh ↔ dáng bay ngang ("quay quay"), không leo dốc (ca native
    `fly_stand_dr` M7: `0 1 0 1 0 1` cùng toạ độ). Đứng trên dốc thì nhánh đứng chọn bay xuống (ô dốc không có bit đất) và cắm vào dốc.
    Remake (`PlatformBody.Fly`): tick trước không có phần xuống (`_dirBits`) mà đang ở trên nền (`GroundBelow` hoặc `FeetOnGround`, tính
    cả dốc) thì bỏ phần xuống, đi như giữ ngang ([cánh đi sát đất](#cánh-đi-sát-đất): leo dốc, chặn tường, hết đất thì bay chéo xuống
    tiếp); thân đang lún dưới mặt đất ở cột giữa (≤ `Snap`, đáp lún như game gốc) thì đặt lên mặt trước. Nhánh đứng: chéo xuống mà
    `FeetOnGround` thì bắt đầu ngang, không bay xuống. Đang bay chéo xuống (tick trước có phần xuống) chạm **khối nền đáy** vẫn đáp như
    game gốc (một tick đứng), tick sau bắt đầu ngang rồi đi tiếp; chạm nền còn nền bên dưới thì xuyên (09/12,
    [cánh chéo xuyên nền](#cánh-chéo-xuyên-nền)). Bước ĐÁP của bộ tìm đường không đổi. Quét 28 bản đồ (mọi chỗ đứng, giữ
    chéo xuống trái/phải 30 tick, cấp 104; 20 034 lượt mỗi loại): đứng trên nền giật S/R tại chỗ 20 030 → 0; bay chéo xuống từ cao 40
    đáp rồi giật 19 401 → 0; tick lún dưới mặt đất 624 → 586; còn 71 lượt đứng yên khi giữ ngang thì đi được, đều là bay chéo xuống hết
    đất tới đáy/biên bản đồ (33) hoặc xuyên vào dốc mặt hở rồi chặn ở tường sau dốc (luật bay sẵn có, như game gốc). Test
    `Winged_hero_on_the_floor_holding_diagonal_down_walks_like_holding_sideways`,
    `Winged_hero_flying_diagonally_down_lands_on_the_bottom_floor_then_walks_on`; ca native `fly_stand_dr` giữ bản đo, so với
    `Case.Remake`; `Winged_hero_flying_into_a_ledge_corner_never_jerks_back` cho qua bước đặt lên mặt đất / dồn ra mép theo luật đi
    bộ (≤ một bước chạy). Server không đổi (`movement::check_winged`).
  - **Cờ lên `sqcf.e[0]` và nhảy chéo**: bấm lên (hoặc nút nhảy) đặt cờ, nhả xoá cờ (`sqcf.a(int)` 0x93d550), nhấn xuống cũng xoá
    (0x93c3b0), nhảy xoá cờ (lời gọi ở 0x8f54fc, về 0x8f5500; từ chạy 0x90a7f4); bám thang **không** xoá (sửa vòng 6: ghi chép trước ghi
    “nhảy hoặc bám thang”, sai; [cờ phím](#cờ-phím)); trên không phím trái/phải vẫn đẩy `m.a` (`sqcf.a(sqlp, sqno, sqss, sqt)` 0x933078: `m.a += b[4|8]·i`), nên lên + trái/phải là nhảy chéo. Lỗi của Unity (30/11): cờ nhảy chỉ sống trong khung hình được bấm; ở 60 khung/s hơn nửa số khung không có tick 40 ms nên lần bấm bị mất, nhảy và nhảy chéo lúc được lúc không. Nay cờ giữ tới tick sau như `sqcf.e[0]`. Sửa vòng 4 (02/12): nhả lên thì bỏ chốt **trước** tick, vì nhả `sqcf.a(int)` chạy trước tick `sqcf.a(sqfk, sqt)` và xoá `e[0]` ở 0x93e2ac; lần bấm ngắn hơn một tick vẫn nhảy nhờ đệm `sqcf.l` (nhấn gọi `sqmi.a()` ở 0x93cdbc, b = 6), nhưng không bay ([cờ lên khi bay](#cờ-lên-khi-bay)). Chế độ 4 nút của HUD chỉ giữ một hướng một lúc (`HudControls`, chưa sửa vì không thuộc phần này), nên chưa giữ được lên + phải cùng lúc ở chế độ đó; game thì mỗi nút là một phím riêng. [Đo code; phần HUD là quan sát code Unity]
  - <a id="nhịp-đổi-trạng-thái"></a>**Nhịp đổi trạng thái** (giả lập 02/12, `captures/evidence-fix789c/r10/`): chạy `sqcf.a(sqfk, sqt)` 0x8da148
    từng tick trên lưới thật M7, M1 với nhân vật dựng như `r10_run.setup` (hàm dựng jadx, tốc độ từ `sqlp.c(sqcc)` 0x1233408 ở cấp 33), phím đi
    qua đúng đường của game: nhấn `sqcf.a(int, sqlp)` 0x938f14, nhả `sqcf.a(int)` 0x93d550 (`nat2.py` → `nat2.json`, 43 kịch bản). Luật đọc ra:
    - Tick **bắt đầu** một trạng thái chỉ đổi trạng thái, không đi: đứng → chạy (giữ hướng), đứng → nhảy, chạm đất → chạy/đứng, đứng → bay.
      Nhấn phím chỉ bật cờ `e[]`, không đổi trạng thái (`keydown.py`).
    - `sqlp.k` giữ hướng đi trái/phải (4/8). Khi đi trên đất hay trên không mà hướng bấm khác `k`, tick đó chỉ đổi `k` (quay mặt), không bước;
      tick sau mới bước. Nhả phím không xoá `k`, nên bấm lại cùng hướng trên không là bước ngay (`air_repress`).
    - Chạy (1): nhả hướng → đứng (không xét đất); đổi hướng → quay; hết đất dưới chân → rơi (không bước x); rồi mới xét nhảy; rồi bước và
      bám mặt đất. Ba nhánh đầu xoá đệm nhảy `sqcf.l` (`buf.py`: `l` 6 → 0). Vì thế bấm lên đúng tick nhả hướng thì đứng lại, không nhảy
      (`run_up_release`), và bấm lên đúng tick hụt chân thì rơi (`buffer_fallstart`).
    - Đứng (0): nhảy trước, rồi hướng → chạy, rồi hết đất → rơi. Đứng giữa trời mà giữ hướng thì sang chạy trước, tick sau mới rơi.
    - Nhảy (5) và rơi (6): đi y trước; tick đổi Nhảy → Rơi vì hết đà và tick chạm đất **không** bước x (đổi vì đụng trần thì vẫn bước,
      [đụng trần](#đụng-trần)). Lúc rơi, nếu cột dò đất (`m.a + d(5)`,
      `m.a + m.c − d(5)`) gặp ô đứng được mà hàng chân trùng hàng trước (`rP == rF`, đã lọt vào hàng) thì không chạm đất **và cũng không bước x**
      tick đó (`trace13.out`: tick 13 của `plat_off` không có lời gọi bước x `sqcf.a(sqlp, sqno, sqss, sqt)`).
    - Chạm đất (7) kéo một tick; tick sau giữ hướng thì sang chạy (không bước), không thì đứng. Không nhảy từ trạng thái 7.
    - Bay chỉ bắt đầu từ đứng hoặc chạy, không từ 7. Đứng bấm lên → `k` = 1; bấm xuống (khi dưới chân không phải đất) → `k` = 2; bấm ngang →
      `k` = 4/8; chỉ bấm xuống trên đất thì đứng yên. Đang bay mà đổi sang hướng ngang thuần chưa có trong `k` thì tick đó chỉ quay.
    - Nhảy xoá `e[0]`, nên giữ lên sau cú nhảy không còn là “đang bấm lên”: có cánh mà giữ lên từ lúc nhảy thì chạm đất xong vẫn đứng; phải nhả
      rồi bấm lại mới bay (`land_fly_hold`, `land_fly_repress`).
    - <a id="giữ-lên-lúc-chạm-đất"></a>**Giữ lên lúc chạm đất** (sửa vòng 4, `captures/evidence-fix789-r5/rea/trace_e.py`): đứng (0) và chạy (1)
      nhảy khi `e[0]` **hoặc** đệm còn. Tick đứng đọc `e[0]` ở 0x8dcf98; chỉ khi `e[0]` = 0 mới hỏi đệm `sqmi.b()` (lời gọi về 0x9430f0);
      nhảy thì xoá `e[0]` (0x8f5500) và đệm (`sqmi.clear()` 0x8f7344). Nhấn lên lúc đang nhảy/rơi đặt `e[0]` = 1 (0x93b4bc) và đệm 6; giữ tới
      khi chạm đất thì đệm đã hết mà `e[0]` còn, nên game nhảy ngay tick đứng/chạy đầu sau chạm đất: 7 → 0 → 5 (`d_jump_repress_hold`:
      tick 23 → 7, 24 → 0, 25 → 5 với đệm 0, `trace_repress_hold.txt`), 7 → 1 → 5 khi giữ hướng (`e_fall_up_hold_run`, `e_jump_repress_run`).
      Nhả trước khi chạm đất thì không nhảy (`d_fall_up_rel_land`). Giữ lên từ lúc nhảy thì cú nhảy đã xoá `e[0]`, không nhảy lại
      (`c_up_hold_long`). Unity: `PlatformBody.StartFromGround` nhảy khi `JumpBuffer > 0` hoặc cờ lên còn (vòng 6: chính cờ `e[0]` của
      `PlatformBody.KeyDown` / `KeyUp`, [cờ phím](#cờ-phím)).
    - <a id="cờ-lên-khi-bay"></a>**Cờ lên khi bay** (sửa vòng 4, viết lại vòng 6): bay đọc chính `e[0]`, `e[1]` (0x8dcf98 lúc bắt đầu,
      0x8eae4c lúc đang bay), mà nhả đã xoá cờ trước tick (0x93e2ac), nên tick nhả lên là dừng ngay: chạm lên 1 tick bay đúng 1 tick bắt
      đầu rồi đứng (`d_fly_tap_u`), lên → phải không có bước chéo (`d_fly_u_then_r`), lên → xuống không có tick đứng thừa
      (`c_fly_down_land`), chạm lên 1 tick lúc chạm đất (7) không cất cánh (`c_fly_land_tap`). Giữ lên mà cú nhảy đã xoá `e[0]` thì không
      bay (`d_nofly_u_hold_flip`). Nút nhảy là cùng phím 99 (`sqao` → `sqla.c(−1)` → `sqla.e` 0x10c985c → `sqla.a(IZ)I` 0x10c5d20 = 99).
      Vì nhấn 98 xoá `e[0]` (0x93c3b0) và nhấn 99 xoá `e[1]` (0x93c470), lên và xuống không bao giờ cùng bật:
      - giữ nút nhảy rồi kéo cần xuống: bay **xuống**; nhả cần thì `e[]` = 0, đứng giữa trời dù nút nhảy còn giữ (`r_fly_j_then_d`,
        `r_fly_jd_hover`);
      - giữ cần xuống rồi bấm nút nhảy: bay **lên** (`r_fly_d_then_j`);
      - hai nút 99 (cần lên + nút nhảy): nhả nút nào cũng xoá `e[0]` (`r_two99_fly`, `r_two99_land`); nút thứ hai bấm khi 99 đang xuống
        bị `sqla.e` bỏ ([phím ảo](#phím-ảo)), nên giữ nút nhảy, kéo xuống rồi đẩy cần lên thì vẫn bay xuống (`p_jd_then_u`).
      Unity (vòng 6): bỏ chốt `_upLatch` và cách tách `vertical` / nút nhảy; `Fly` lấy `k` từ 4 cờ ([cờ phím](#cờ-phím)). `k` = lên|xuống
      không còn xảy ra, nên chỗ đứng yên khi lên + xuống và lỗi `k` = 11 (lên + xuống + phải làm `FlyDirX` tràn mảng, có ở 8e8c5793 và
      vòng 5) đều mất.
    - Unity: `PlatformBody.Walk.cs` (`StandTick`, `RunTick`, `LandTick`, `JumpTick`, `FallTick`, `Turn`, `Landing` trả `Held` cho ca lọt hàng),
      `PlatformBody.Fly.cs` (bắt đầu bay, quay), `PlatformBody.cs` (`Physics` chỉ bay từ đứng/chạy; giữ lên sau cú nhảy không bay vì cú nhảy xoá cờ
      lên, `ConsumeUp`; trước vòng 6 là `_upSpent`). So từng tick, không dời: 40/43 kịch bản trùng (`cmp_nat2.out`). Sửa vòng 4 (lái remake đúng đường app lúc đó, `PressJump` +
      `StepLatched`, `captures/evidence-fix789-r5/phys/`; vòng 6 thay bằng [cờ phím](#cờ-phím), số đếm ở
      [verify vòng 6](../checklist/verify-07-08-09.md#sửa-sau-xác-minh-vòng-5)): 41/44, 56/61 (bộ của Claude vòng 4), 27/33 (bộ của Opus vòng 4); trước sửa 34, 41, 24. Còn lệch: đi trên dốc (`slope_down`, `slope_up`: game
      bước 27 rồi 13… với `k` = 10 khi xuống dốc, remake bước đều 13) và bay chéo → ngang (`fly_ur_r`: game đi tiếp theo hướng chéo cũ một tick
      rồi nhảy lên mặt nền). Hai chỗ này chưa sửa (`fly_ur_r` đã đọc 05/12: nhánh hết dốc của người đi bộ, [cánh đi sát đất](#cánh-đi-sát-đất)). Vòng 6 (mô hình 4 cờ, `captures/evidence-fix789-r6/cmp/`): fix789c 41/44, Claude vòng 4 56/61, chốt lên 33/33 (trước 25),
      đụng trần 2/2 (trước 0), dò vòng 6 9/9 (trước 2), Opus vòng 4 27/33, Opus W1/W2 24/27 (trước 22).
- <a id="bỏ-chọn-tay-phím-hướng"></a>**Bộ đếm tick và phím bỏ chọn tay (xác minh lần 2, 01/12)**: `sqla.f` là bộ đếm tick **chung** của game, không phải bước của nhân vật: `sqla.l()` cộng 1 rồi đặt về 0 khi giá trị mới ≥ 10001 (0x10ec19c `add w8, w8, 1`, 0x10ec394 `cmp 0x2711; b.ge` → `str wzr` 0x10ec6c0), nên 10000 và 0 cùng qua cổng `% 4`, liền nhau. Phím xoá `sqlp.K` là 96 (phải), 97 (trái), 98 (xuống), 99 (lên) và 149, 150, 151, 152, 154, 156 (bàn phím số; 153, 155, 157 không xoá), **chỉ khi `sqcf.h` sai** (`cbz` trên `h` trước mỗi lệnh xoá, 0x93a884–0x93ad70; `h` bật khi đi tới đồ rơi `sqcf.a(sqhj)` 0x945c2c và ở `sqcf.d()` 0x945794, tắt trong tick `sqcf.a1`). Unity: `MapAttack.AdvanceFrame` (gọi đầu mỗi tick logic trong `MapView.WorldTick`, về 0 ở `AttackSpec.TickWrap` = 10001), `MapAttack.DropsManual(mã, đangTựĐi)` với `AttackSpec.Key.DropManual`; joystick chỉ sinh 96–99 (`MapAttack.KeyCode`), remake chưa có bàn phím số. `MapView.WalkingTo` là `sqcf.h` (`PlatformBody.WalkingTo`): bật khi nút chém đi tới NPC đã chọn ([nút chém khi chọn NPC](#nút-chém-khi-chọn-npc)); đi nhặt đồ rơi chưa có.
- **Chạm nhanh trên joystick** (xác minh lần 2): nhả tay khi núm chưa ra khỏi vùng chết 10,5 (`sqct.w` bật khi lệch núm > 10,5, `touchDragged` 0x37b07ec) và giữ ≤ 250 ms (`sqct.a(ZJ)Z` 0x37b894c: 250 có, 251 không) thì `sqcu.touchUp` gọi `sqla.a(getX, getY)` (0x37b59e0 → 0x10c8280): điểm chạm được unproject rồi chuyển cho lớp hộp thoại `sqaf.c(x, y)` (`sqla.c()`). Unity: `VirtualJoystick.Tapped` (`Stick.Dragged`, `Stick.IsTap`, `HudControlsSpec.Stick.TapMs`) → `UiKit.ClickBeneath` chuyển cú chạm xuống thứ nằm dưới vùng joystick (nền bản đồ `MapView.TapCatcher` → `MapView.Tap`, đổi điểm màn sang toạ độ stage (y xuống) và phát `MapView.Tapped` → `WorldScreen.OnMapTapped` → `MapView.TapAt` theo thứ tự `sqis.g`); không có EventSystem thì `HudControls.MapTap` → `WorldHud.MapTap` → `MapView.Tap` như trước. Nền bản đồ cũng nhận chạm/click ở ngoài vùng joystick ([player-menu-ui](../player-menu-ui.md#chạm-bản-đồ)). **Còn mở:** `sqaf.c(x, y)` làm gì với điểm đó và unproject theo camera nào.
  - <a id="joystick"></a>**Joystick** (`com.g.t.sqct`, đọc code 30/11): joystick **số**, 8 cung. `sqct.a(float)` (0x37b67c0, cỡ 175 từ hàm dựng): `s = 0,3·cỡ` bán kính núm đi tối đa, `t = 0,5·cỡ`, vùng chết `u = 0,2·s`; `sqct.a(float, float)` (0x37b8ff8) kẹp độ lệch núm `(y, z)` trong `s`. Mỗi khung `sqct.f13` (0x37b981c): `C = sqct.a(y, z, u, C)` (0x37bc94c): `sqct.b(dx, dy, chết)` (0x37bbb8c) trả −1 khi `dx² + dy² ≤ chết²`, không thì `toDegrees(atan2(dy, dx))` (+360 nếu âm); có cung cũ và `sqct.a(góc, cũ, 8)` (0x37bc32c, cung cũ nới 8° mỗi bên) thì giữ cung cũ, không thì `sqct.d(góc)` (0x37bc060). Cung (clinit 0x37c3ccc): bắt đầu `i = {330, 30, 70, 110, 150, 210, 250, 290}`, rộng `j = {60, 40, 40, 40, 60, 40, 40, 40}`, phím `k = {8, 9, 1, 5, 4, 6, 2, 10}` (1 lên, 2 xuống, 4 trái, 8 phải); phím đổi thì gọi phím ảo `D = {−1, −2, −3, −4}` qua `com.mh.sqla.c(int)` (nhấn) / `d(int)` (nhả) (sửa vòng 6: ghi chép trước ghi ngược, xem [phím ảo](#phím-ảo)). Ngang rộng 60°, chéo và dọc 40°: đẩy chéo lên (30°–70°, 110°–150°) là lên + trái/phải, tức nhảy chéo. Unity: `StickSectors`, `WorldScreen` (bỏ hai ngưỡng đặt tạm 0,2 và 0,6; vùng chết 0,2 đổi sang thang của `GameInput.Move` vì joystick ảo đã bỏ vùng chết 0,15 riêng). [Đo code]
  - <a id="phím-ảo"></a>**Phím ảo từ joystick và nút** (vòng 6, giả lập `captures/evidence-fix789-r6/rea/`):
    - Joystick `sqct` giữ `B[4]`. Mỗi lần kéo (`sqcu.touchDragged` 0x37b07ec → `sqct.h` → `sqct.f()` 0x37b981c) chỉ gửi các bit **đổi**,
      theo thứ tự bit 1 lên, 2 xuống, 4 trái, 8 phải: bật → `sqla.c(D[i])` (nhấn), tắt → `sqla.d(D[i])` (nhả). Ví dụ lên → lên-phải → phải:
      `c(−1)`, `c(−4)`, `d(−1)`; lên-phải → xuống-trái trong một khung: `d(−1) c(−2) c(−3) d(−4)` (`stick.py`). Nhấc tay
      (`sqcu.touchUp` 0x37b21bc) nhả các bit đang bật theo cùng thứ tự (`stick_up.py`: `d(−1) d(−4)`). Joystick không bao giờ gửi lại phím
      đang giữ.
    - Nút nhảy `sqao` (0x369a4d0 / 0x369a7b4) gửi `sqla.c(−1)` / `sqla.d(−1)`; nút lên `sqah` cũng −1, xuống `sqal` −2, trái `sqaj` −3,
      phải `sqak` −4 (`rea/` của vòng 5). `sqla.c` 0x10c7afc / `sqla.d` 0x10c7ec0 gọi thẳng `sqla.b().e(k)` / `f(k)` (`sqla_cd.py`).
    - `sqla.e` 0x10c985c đổi mã (`sqla.a(IZ)I` 0x10c5d20: −1 → 99, −2 → 98, −3 → 97, −4 → 96), đọc `sqfr.d[mã]` (0x10cb9d0) và **chỉ khi
      bằng 0** (`cbnz` 0x10cb9d4) mới đặt 3 và chuyển cho màn (`sqaf.f_` → cửa sổ `sqlf` → … → `sqir.a(I)` 0xf70714, gọi `sqcf.a(mã, mã, sqlp)` 0x9407cc ở 0xf745c8 → `sqcf.a(int, sqlp)` 0x938f14; xem dưới); `sqla.f` 0x10cbf98 chỉ chuyển nhả khi
      `sqfr.d[mã]` ≥ 2, rồi đặt 1 (`keytable.py`, `keytable2.py`: như nhau với mọi `sqfr.D`, `sqag.g`, `k_()`; `sqla_e_cmp.py`). Vậy hai nút
      cùng mã 99 (cần lên và nút nhảy): nút thứ hai bấm khi 99 đang xuống bị bỏ (không đệm, không xoá `e[1]`); nhả nút nào trước cũng tới
      `sqcf` và xoá `e[0]`; nhả nút còn lại sau đó bị bỏ.
    - Đường thật (sửa vòng 7, `captures/evidence-fix789-r7/rea/chain7.out`): `sqla.z` là `sqaf` (jadx `sqla`), trên bản đồ là `com.f.sqa`
      (extends `sqaf`); `sqaf.f_` 0x756800 / `g_` 0x758110 chuyển cho cửa sổ `sqaf.b`, trên bản đồ là `sqlf` (extends `sqai`, `sqir(int,
      sqiq, sqlf)`). `sqir` extends `sqim`, không phải `sqaf`, nên tên "`sqir.f_`" ghi trước đây sai.
    - Nơi ghi bảng `sqfr.d`: nhấn `sqla.e` đặt 3 (0x10cbb0c) rồi `sqaf.f_` cộng 1 thành 4 (0x757d10 cửa sổ; 0x75799c hộp thoại,
      `chain7_dialog.out`); nhả `sqla.f` đặt 1 (0x10cce60) rồi **`sqaf.g_` đặt 0** (0x759234 cửa sổ; 0x758ebc hộp thoại) ngay trong cùng sự
      kiện. Chuỗi P R P P R R cho `d[99]` = 4, 0, 4, 4 (bỏ), 0, 0 (bỏ): nhả là lên hẳn, bấm lại ngay được nhận. `sqag.d(true)` (0x786d3c)
      quét từ `[299]` xuống, gặp ô khác 0 đầu tiên thì gọi `b(mã)` rồi đặt ô đó 0 (`sqag_d7.out`: `[102]` 2 → 0); `sqag.d(false)` không
      ghi. `sqfr.d()` 0xc8b954 xoá cả bảng; gọi từ tick vật lý khi ra khỏi thang (0x8eecc8, [cờ phím](#cờ-phím)), `sqla.h` 0x10c5324,
      `sqaf.a_` 0x76f9ac, `sqaf.a(sqai…)` 0x776ec4, `sqai.h`, `sqaf.dispose`… (mở/đóng hộp thoại, đổi màn; đường hộp thoại chưa làm).
    - Unity: `KeyFeed` (`Core/Map/KeyFeed.cs`): `Stick(bit)` gửi bit đổi theo thứ tự trên, `Jump(giữ)` cho nút nhảy, mỗi mã một trạng
      thái xuống như `sqfr.d` (nhả là lên hẳn, `sqaf.g_`). `Stick` luôn đi hết 4 bit như `sqct.f()` (vòng 7: trước đây dừng ở lần nhấn bị
      cổng chặn, bit đổi còn lại không gửi nên `_down` kẹt); trả true nếu có lần nhấn bị chặn. `KeyFeed.Clear()` là `sqfr.d()`: đưa mọi mã
      về lên mà không gửi gì. `WorldScreen.LatchInput` mỗi khung: cần (vùng chết, cung)
      → `KeyFeed.Stick`, rồi nút nhảy → `KeyFeed.Jump` (bấm-nhả trong một khung vẫn gửi nhấn rồi nhả). Nhấn đi qua `MapView.KeyPressed`
      (bỏ chọn tay: 99 của nút nhảy cũng bỏ, như 0x93a7ac…0x93a884), `MapView.GateKey` (cổng, chỉ 96/97), rồi `MapView.KeyDown` →
      `PlatformBody.KeyDown`; nhả → `PlatformBody.KeyUp`; `TickPhase.Step` → `MapView.StepHero` → `PlatformBody.Step()`. Trong một khung,
      game xử lý cần và nút theo thứ tự sự kiện chạm; Unity cho cần đi trước.
  - **Tư thế** (so từng khung video với tấm của nhân vật): đứng động tác 0, chạy động tác 1, lúc bật động tác 3 bước 1 (≈2 tick) rồi bước 0, đỉnh và rơi động tác 4 bước 0 (≈2 tick) rồi bước 1, chạm đất động tác 4 bước 2 một khung. Video không thấy đổi hướng trên không, nhưng code (`sqlp.k`, mục cờ phím ở trên) cho bấm hướng khác trên không là quay mặt ngay tick đó, tick sau mới bước; theo code (Unity `PlatformBody.AirStep`, sửa 05/12). [Đo video, code thắng] Bảng trong code: hình nhảy `com.mh.sqhq.g = {{0, 0, 0}, {1}}` (clinit 0xe22e4c), hình rơi `com.mh.sqem.g = {{0, 0}, {1, 1}, {2, 2}}` (clinit 0xbc5ddc; `sqem.b_` sang hàng 1 khi hết hàng 0, `sqlp.f(7)` đặt hàng 2). Chạm đất (7) giữ đúng 1 tick rồi `f(0)` ở 0x8ddcc0 trong vật lý (`PlatformBody.LandTicks = 1`; vòng 7 sửa câu "vì `sqlp.a_()` chạy trước vật lý"). [Đo code]
  - <a id="camera"></a>**Camera** (`com.mh.sqt.a(sqno)` mỗi tick, 0x72e6bc): khung `sqt.d` = `sqno(x, y, sqfr.e, h)` (0x720534) với `h = sqfr.f − (sqag.g ? sqfh.a : 0)` (0x71f1d8; `sqfh.a` = 17, = 21 khi `sqfr.k`, mà `sqfr.k` luôn true). `sqag.g` chỉ được gán false trong clinit của `com.mh.sqag` (0x7951fc): quét mọi `SetStaticBooleanField` (338 hàm) của 8 lớp có nhắc tên `com.mh.sqag`, không chỗ nào gán nữa, nên **khung camera cao đúng bằng stage (500)**, không trừ thanh đáy. Mép trái = `m.a − (rộng >> 1)`, mép trên = `m.b − (cao >> 1)` (`sqt.n = sqmh(c >> 1, d >> 1)`, 0x720d20); không trễ, không vùng chết. Ngang: quá phải thì `C − rộng`, rồi âm thì 0. Dọc: `sqjf.a(y, D, h, B, h >> 1)` (0xfdb470): `y > D − h + B` thì `D − h + B`, không thì `y < −h/2` thì `−h/2`; `B = sqjf.a(sqo.g, …)` = 110 khi `com.tlgdx.twelvelord.sqo.g` false (0xfdaee0). `sqo.g` là đối số đầu của `sqo.a(Z, II)`, được `sqo.e5` (0x25b5af4) truyền thẳng kết quả `OrientationPolicy.b()`; `b()` (0x25df3c4) và `c()` (0x25df5e4) trả cờ tĩnh `OrientationPolicy.e`, `OrientationPolicy.d()` (0x25dfb6c) gọi `OrientationControl.allowPortrait(c())`, mà `AndroidLauncher` dịch thành `setRequestedOrientation(z ? 7 : 6)` (7 = dọc, 6 = ngang); `OrientationFile` ghi "portrait"/"landscape" vào `orientation.txt`. Vậy `e` true là chơi dọc; **chơi ngang `sqo.g` = false, B = 110**. [Đo code; Frida 30/11 đọc `OrientationPolicy.e = false`, `sqo.g = false` trên máy chơi ngang] `C`, `D` là `sqfk.C/D` của `sqt` (`sqfk.b(x, y, w, h)` 0xc60d58, `sqfk.j/k` 0xc62498/0xc62ac8, `sqfk.m/n` trả C/D): lúc vào bản đồ `sqir.J` (0xee3c40) dựng `com.mh.sqss(ảnh, lưới, 48, 48)` (0xee9eec; hàm dựng Java gán `D = số hàng × 48`, `C = số cột × 48`) rồi gọi `sqt.j(sqss.m())` (0xeebe70) và `sqt.k(sqss.n())` (0xeec454). Vậy **D = cao bản đồ** và camera xuống quá đáy tối đa 110. Ảnh M1 `s0s` (31/10, bản game cũ) dừng ở đáy map nên khác bản 1.1.2. [Đo code] (Trước đây giả định cao khung 484 = 500 − 16.) **Chơi dọc** (checklist 01 #31, giả lập `sqjf.a2(Z, n)` 0xfdaee0 và `sqag.a(F)` 0x36a1db8): `B = 140 + max(0, n)`, `n = round(H·60/889) − 60` với H = cao khung camera (H ≤ 889 → 140; 1000 → 147; 1778 → 200). Unity: `MapCamera.BelowMap(HudPrefs.Orientation == 1, cao khung)`.
  - **Ngoài bản đồ**: màn được xoá bằng `glClearColor(0, 0, 0, 1)` (`sqla.k()` 0x10d9bb0, `sqla.show()` 0x10d51f8). Bộ vẽ `sqt.b(sql, int, int)` (0x726218) chỉ tô một dải trời trên cùng `fillRect(0, 0, rộng stage, sqt.l)` màu `sqks.a(sqt.m, sqt.s)`, với `sqt.l = cao stage − 590` khi stage cao hơn 600 (không thì 0) và `sqt.m` = điểm ảnh trên-trái của nền xa (`sqt.a()` 0x722558…0x723364); rồi `sqt.s ≠ −1` thì `sql.b(sqt.s)` (màu batch) và vẽ ảnh nền (neo đáy-trái, lặp ngang `sqt.k` bản), rồi các lớp ô. Không tô gì riêng dưới đáy bản đồ: dưới đáy là ảnh nền (đã nhuộm), chỗ không có hình thì đen. [Đo code]
  - **Dưới đáy bản đồ ban ngày** (ảnh 1.1.2 trên máy, Hang Bạch Hổ, 07:4x giờ máy, 30/11): dưới nền là ảnh nền chưa nhuộm (đáy sáng của 10045), đúng như Unity; ban đêm là bản nhuộm 0x4D619E. Camera dừng đúng chỗ code tính (đo nền ở y 645 px = 298,6 đơn vị, tỉ lệ 2,16 px/đơn vị từ chu kỳ ô 103,7 px, nên mép trên camera ≈ 230). Theo code camera xuống quá đáy tới 110, phần đó là nền gần neo đáy màn (ở M1 là nước xanh): khi nhân vật ở nền thấp nhất (M1 hàng 22) hoặc rơi xuống đáy, dải xanh này hiện, cả trong game. [Đo ảnh phần ban ngày; phần M1 là Đo code, chưa chụp được]
  - <a id="ngày-đêm"></a>**Ngày đêm**: `sqt.s` là màu nhuộm ảnh nền, gán bằng `sqt.a(int)` (0x71da64) lúc vào bản đồ (`sqir.J` 0xee4d94) và khi đổi pha (`sqir.P` 0xf8a8a8): `s = sqir.e(sqir.ah)` = `sqks.a() ? sqks.a(ah) : −1` (0xf8b584), `ah = sqst.a()` (0x195076c) = `sqst.b(sqst.a(sqlr.h(), sqst.b()))`. `sqst.b()` (0x1950d6c) lấy `System.currentTimeMillis()` (giữ 30 s); `sqst.a(giờ)` (0x19501a8): 6–18 giờ → 1 ngày, 19–21 → 2 chạng vạng, còn lại → 3 đêm; `sqst.b(pha)` (0x19505e4): 2 → −25, 3 → −40, khác → 0; `sqks.a(v)` (0x10978ec): `v ≥ 0` → −1 (không nhuộm), −25 → 0xFFD4B4, −40 → 0x4D619E, âm khác → xám `255·(v + 100)/100`. Kiểm bằng ảnh 1.1.2 `captures/ui1-2026-11-29/04-closed.png` (Hang Bạch Hổ, chụp 22:58 → đêm): dưới nền là màu (46, 56, 112) = đáy ảnh nền 10045 (153, 149, 181) × 0x4D619E. Đó là "dải tối dưới đáy"; ban ngày dải này sáng như ảnh gốc. Đọc thêm 30/11 [Đo code]:
    - **Giờ là giờ Việt Nam cố định**: `sqst.a(long)` (0x19510dc) lấy giờ bằng `com.mh.sqtp.c(ms)` (0x1975ffc) = `sqtp.g(ms)/3 600 000`, `sqtp.g(ms)` (0x1976aac) = `ms + 25 200 000 − sqtp.f(ms)·86 400 000`, `sqtp.f(ms)` (0x1976920) = `(ms + 25 200 000)/86 400 000` (25 200 000 ms = 7 giờ). Không dùng múi giờ của máy.
    - **`sqlr.h()` là cài đặt của người chơi, không phải theo bản đồ**: `sqlr.h()` (0x12a244c) đọc chuỗi `"time_of_day"` (`sqlr.i(String)`), đổi bằng `sqlr.d(String)` (0x12a33e4) = vị trí trong `sqlr.E = {"auto", "day", "dusk", "night"}` (clinit 0x12b0cf4), không có thì 0. `sqst.a(đặt, giờ)` (0x1950314): đặt 1–3 thì dùng luôn, không thì theo giờ. Đây là ô "Thời gian [Tự động | Sáng | Hoàng hôn | Đêm]" của Cài đặt (HUD đã lưu `time_of_day`).
    - **Cờ `sqks.a()`** (0x1097584) = `com.mh.sqk.b(sqk.b())`: `sqk.b()` (0x6f7340) trả `sqk.i` (bậc tài nguyên, chuỗi `"asset_tier"`, clinit gán 0, `sqk.d(int)` 0x6f7568 gán), `sqk.b(int t)` (0x6f507c) = `t ≤ 4` và bit `t` của 0x16, tức bậc 1, 2, 4 thì nhuộm, bậc 0 (bản offline) thì không. Ảnh 1.1.2 lúc 22:58 có nhuộm đêm nên máy thử có bậc khác 0; Frida 30/11 10:49 (đọc trường tĩnh rồi tách, game vẫn ở map) đọc `sqk.i = 2`, `sqlr.F = 0` (tự động), `sqst.k = 10` khớp giờ máy (máy để Asia/Saigon nên lần đọc này không phân biệt được múi, phần UTC+7 dựa vào code). [Đo]
    - Unity: `DayNight.Hour(ms)`, `Period(đặt, giờ)`, `Enabled(bậc)`, `BackdropTint(ms, đặt, bật)`; `MapView` dùng giờ UTC+7 và `HudPrefs.TimeOfDay`.
    - Chưa làm: màu nhuộm lớp ô (`sqss.b(sqks.c(…))`) và nhân vật (`squ.a(sqks.b(…))`).
  - Gửi `c2s/1169` (`i32 x; i32 y; i32 state; u8 phím[5]`, `com.mh.sqnh.a` 0x164f624, gọi ở cuối `sqcf.a` với `sqlp.j` và `sqcf.e`) khi di chuyển, khoảng 100–145 ms một gói, không gửi khi đứng yên; hai gói state 0 khi dừng. [Đo gói]
  - Unity: `PlatformBody` (games/Assets/Games/Core/Map/PlatformBody.cs: nhảy, rơi, chạm đất, thang, bay và va tường khi bay sau cờ `Flying`), `DayNight` (pha và màu nhuộm), `MapView.Move` (tư thế, thang động tác 5), `MapView.Follow` (camera), `MapView.SetBackdropTint` (nhuộm nền theo giờ máy), `WorldScreen` (giữ lên/xuống để leo). Chưa làm: gửi `c2s/1169`, hình cánh, nhuộm lớp ô và nhân vật. `MapView.ShowHero` gọi `PlatformBody.Apply(nhân vật)`: tốc độ, lực nhảy theo cấp (`SetLevel`) và `Flying = wing ≠ 0` (bản ghi của remake giữ hình cánh đang mặc thay cho danh sách đồ; có cánh ⇔ có món loại 4). Nút nhảy cũng là phím lên (`sqla.c(−1)`, đổi thành 99 ở `sqla.a(IZ)I` 0x10c5d20; remake: `KeyFeed.Jump`, xem [phím ảo](#phím-ảo)). Cờ bay cho thú: `MapView.HeroFlies`; người khác: `PlatformBody.Flies(bản ghi)` (= `ao ≠ 0`). Người khác không chạy vật lý (vị trí nội suy từ `s2c/1262`), nên tốc độ theo cấp của họ không dùng tới.
  - Cách đọc: chú thích từng lệnh `blr` theo bảng hàm `JNIEnv` (field, method lấy từ `GetFieldID/GetMethodID` lưu vào `cfields/cmethods`, chuỗi trong kho `string_pool` 0x3a23300, tên lớp từ `cstrings` mà `register_methods` tạo), rồi dựng lại gán ô nhớ ngăn xếp, gọi hàm và điều kiện theo từng khối (bản sao công cụ tạm: `scratchpad/unity-physics/tools/`, gitignore). Lời gọi `Call*Method` đi qua stub PLT của `JNIEnv_::Call…` (ví dụ `CallStaticIntMethod` 0x39e42f0), mảng qua `native_jvm::utils::baload/bastore`.

- **Đi tới một con quái** = di chuyển đến khi hitbox nhân vật (trong bộ nhớ là field `Y`, `com.mh.sqlu`, 25×81 đơn vị client) chồng lên `sqiz.g` của quái. Không cần bấm gì. [Đo]

## Vào bản đồ và cú rơi

Đọc trong 1.1.2, kiểm bằng giả lập (checklist [07](../checklist/07-spawn-move-mapchange.md) #1–#5, #18–#21, bước 1–3). [Đo code + giả lập]

- **Chỗ xuất hiện.** x, y của `s2c/11` là **góc trên-trái hitbox** (25 × 48), đổi sang client bằng `sqjp.c(n)` = ⌈1,5·n⌉
  (`sqpv.h` 0x189598c / 0x189620c → `sqin.f.as/at`; `sqlp.a(sqcc)` 0x121f800 kết thúc bằng `a_(as, at)`). Chân giữa =
  (⌈1,5x⌉ + 12,5, ⌈1,5y⌉ + 48). Ví dụ M24 (447, 5) → hitbox (671, 8); M1 (932, 544) → chân 864 = đỉnh hàng 18.
- **Không có vòng đặt sẵn.** `sqir.J` 0xee3c40 không chạy vật lý; vật lý chỉ chạy mỗi tick trong `sqir.e_` (`sqcf.a` 0xf293ec). Người
  chơi thấy cú rơi, camera đặt vào nhân vật ngay khi dựng (`sqt.a(m)` 0xef4d1c) rồi bám theo mỗi tick (0xf48b70).
- **Trạng thái đầu** là `sqir.c` (tĩnh): clinit 0 (đứng); `sqir.w()` lúc vào trận lưu trạng thái hiện tại, riêng 5 (nhảy) thành 6 (rơi)
  (0xf5cea0 / 0xf5cfb8); `J` đổi 4 (chém) thành 0. Tick 1 ở trạng thái 0 mà không có đất thì gọi `f(6)` (`l = 1`) và **chưa nhích**; từ
  tick 2 rơi `+d(l)`, `l += 2`, trần = lực nhảy. Đỉnh hitbox theo tick (M7 (100, 5)): 8, 8, 9, 13, 20, 30, 43, 59, 78, 100, …
- **Tick chạm đất** (lực nhảy 16, giả lập trên lưới thật): M7 (100, 5) 13; M24 (447, 5) 25; M1 (2024, 5) 11; M1 (593, 5) 31; M11
  (2982, 5) 11; M12 (2784, 5) 17; M14 (64, 5) 15. Nhân vật cấp thấp có lực nhảy nhỏ hơn nên rơi lâu hơn.
- **Hướng mặt** là `sqir.d` (tĩnh): clinit 8 (quay phải); `w()` lưu hướng lúc vào trận, `J` dùng lại cho mọi bản đồ mới, kể cả qua cổng.
- Mỗi bản đồ mới (đăng nhập, qua cổng, sau trận) đi lại đúng đường này. Sau trận game chờ `s2c/11` và đặt nhân vật theo x, y của gói.
- Camera: mép trên = `m.b − (cao >> 1)` (xem [Toạ độ và di chuyển](#toạ-độ-và-di-chuyển)), nên y = 5 cho mép trên −242. Checklist 07 #5 ghi
  −218 (= 8 + 24 − 250, tức tâm hitbox); con số đó trái với `sqt.n = (c >> 1, d >> 1)` của camera nên Unity giữ công thức cũ.

Unity (bước 4, 01/12): `Core/Map/MapSpawn.cs` (`Client` = ⌈1,5n⌉, `Feet`, `Packet` là nghịch đảo dùng khi mock giữ chỗ sau trận,
`BeforeBattle`/`StartState`/`FacingRight` là `sqir.c`/`sqir.d`); `PlatformBody.Spawn` dựng ở trạng thái cho trước, không dò đất;
`MapView` không còn vòng đặt sẵn (`MapViewSpec.SettleSteps` đã bỏ). Hằng ở `Core/Map/SpawnSpec.cs`. Constructor cũ
`new PlatformBody(lưới, x, y)` (dò đất ±20, không có thì rơi ngay) vẫn giữ cho các test cũ, không dùng cho bản đồ nữa.

### Đăng nhập: y = 5

Câu hỏi 03/12: "game gốc có cho nhân vật lên cao rồi rơi xuống lúc đăng nhập để không bị kẹt không?" [Đo code + gói]

- **Client không làm.** Bản 1.2.0 (vc10, điện thoại đang chạy) giống 1.1.2 ở mọi chỗ trên:
  - `sqis.J` 0xf36300 (= `sqir.J` 1.1.2) có cùng tập lời gọi JNI với `sqir.J` 0xee3c40 (`scripts/jni/jtrace.py` chạy trên cả
    hai bản, chỉ khác tên rối): dựng nhân vật `sqlr.c()` (`sqlp.d()` cũ), `sqlr.a(sqcd)` 0x1275f2c đặt chỗ theo gói (`sqlp.a(sqcc)`
    0x121f800 cũ), đọc `sqis.c` (đổi 4 thành 0) và `sqis.d`, `sqlr.d(II)` 0x12a1488, rồi camera `sqt.a(sqnq)`. Không có lời gọi
    vật lý (`sqcg.a`), không dò sàn, không nâng y.
  - Hàm vật lý mỗi tick `sqcg.a` 0x923f94 (330 124 byte) trùng từng lệnh với `sqcf.a` 0x8da148 của 1.1.2 khi che địa chỉ, ô GOT
    và số kho chuỗi (1 dòng khác: trang `adrp`/`add` của một bảng). 49 hàm native của `sqlr` cùng cỡ với `sqlp`.
  - Kho chuỗi 1.2.0 bắt đầu ở 0x3c5eab0 (1.1.2: 0x3a1b300); muốn chạy `jni/trace.sh` trên 1.2.0 thì sửa `BASE` trong
    `strref.py`, `pool()` trong `jtrace.py` và chạy lại `strref.py index` với `SO=` bản 1.2.0 (trong bản sao, đừng ghi đè
    `strref.json` của 1.1.2).
- **Server gốc làm.** Mọi lần đăng nhập thật (`c2s/4` → `c2s/11` khu `ff`, số `-1`) bắt được từ 21/11 có `s2c/11` **y = 5**, x là
  chỗ lưu: `bh2-2026-11-21` M24 (447, 5); `v111-2026-11-22` M12 (2784, 5), và M12 (2593, 5) ngay sau phiên trước thoát ở
  (2593, 192) (`game-1.1.1-b` → `game-1.1.1-c`); `ml1-2026-11-23` M1 (593, 5) hai lần; `lg1-2026-11-25` M7 (100, 5) hai lần. Các
  lần đăng nhập trước đó giữ y: 01/11 (`ct1` M1 (900, 544) ba lần, `g1` (370, 576), `n1`/`o1` (740, 512), `ch1` M4 (64, 384),
  `q26` M8 (4704, 224)), 20/11 `vg1` M1 (90, 640). Sau trận, đổi khu: giữ chỗ (`bh2` (923, 320) sau `s2c/20`). Qua cổng, qua bản
  đồ thế giới: chỗ cố định của cổng ((100, 32), (144, 192)…). Liệt kê bằng một bản quét `s2c/11` (`flag u8; mapId; tên; khu u8;
  x i32; y i32`) qua `captures/**/*.jsonl`.
- Vậy nhân vật **đứng ở mép trên** rồi rơi xuống mặt đứng đầu tiên của cột (bảng tick ở trên), dù chỗ lưu ở đâu, kể cả dưới nền.
  Nhân vật có cánh thì lơ lửng ở mép trên (xem [cánh](#cánh-lúc-vào-bản-đồ)).
- **Còn mở:** gói đầu tiên của nhân vật vừa tạo sau 21/11 (chưa bắt; cần Frida/bắt gói lúc tạo nhân vật trên điện thoại); game gốc
  ở đáy bản đồ dưới nền làm gì (remake: `PlatformBody` ở trạng thái rơi, kẹp ở đáy, không nhảy được).
- Remake: server `session::enter` gửi chân 37 (`movement::ENTER_FEET_Y`, = góc trên-trái y 5 qua `MapSpawn.FromServerFeet`),
  nhân vật chưa rời chỗ xuất hiện thì giữ chỗ đó ([movement](../../../game-server/docs/rules/movement.md#đáy-bản-đồ-vào-bản-đồ)).
  Ảnh kẹt 03/12 (M1, nhân vật cấp 2 lún trong đất, chân ở đáy 1104, thấp hơn mặt nền hàng 21 (1008) 96 đơn vị client): client
  trước 636911c7 đọc chân (90, 672) của gói Map là góc trên-trái nên chân ở 1056 = đỉnh hàng 22 (không có đất), rơi xuống đáy và ở
  trạng thái rơi mãi, không nhảy được; client gửi y 736, server lưu 735 và gửi lại chỗ đó ở mỗi lần đăng nhập, nên riêng bản client
  đã sửa vẫn lún. Test: `SpawnFix07Tests.Old_client_read_server_feet_as_the_top_left_and_sank_under_the_floor`,
  `A_spot_saved_at_the_bottom_still_sinks_with_the_client_fix_alone`, `Login_from_the_top_lands_on_the_first_surface_with_both_clients`.

### Âm thanh rơi và chạm đất

- `sqlp.s` 0x12452e4: ở trạng thái 6 (`cmp w8, 6` 0x12475fc) bộ đếm `X` tăng **1** mỗi lần (`add w8, w8, 1` 0x1247a70); phát
  `move_fall` khi `X == 13` (`cmp w8, 0xd` 0x124847c). Trong lượt thường `sqir.e_` chỉ gọi `sqcf.a` một lần và `sqcf.a` gọi `a_()` đúng
  một lần (0x8da568), nên `X` +1 mỗi tick; `f(n)` đổi trạng thái đặt lại `X` = 0.
- `sqlp.f(7)` (chạm đất) phát `move_land_heavy` khi `X ≥ 13` (`cmp w20, 0xd` 0xc7d0cc, `b.ge` 0xc7d0e0), không thì `move_land`; không xét
  tốc độ. Giả lập (`captures/evidence-fix789/07-6-*.out`, `sndone.py`, `landx2.py`): M7 (100, 5) chỉ có `move_land` ở tick 13 (`X` = 12);
  M24 (447, 5) `move_fall` tick 14, `move_land_heavy` tick 25 (`X` = 24); `X` 11 → 12 → 13 ở tick chạm thì cả `move_fall` lẫn heavy.
- Unity: `PlatformBody.Sound` (tăng `SpawnSpec.Sound.FallCountPerTick` = 1 mỗi tick ở trạng thái rơi, trước bước vật lý; phát khi qua 13;
  chạm đất chọn heavy khi `FallCount ≥ SpawnSpec.Sound.FallAt`), `MapSounds.Play` phát clip trong `Resources/MapExtraArt.asset`. Còn mở:
  game chọn biến thể `_01`/`_02`/`_03` thế nào (Unity luôn lấy `_01`).

### Cánh lúc vào bản đồ

- Cờ bay `sqlp.t` chép từ `sqcc.ak` ngay khi dựng (`sqlp.a(sqcc)` 0x121fd98); `sqcc.b()` 0x8ccd50 bật `ak` khi **bất kỳ** món đang mặc
  có `sqr.d == 4` (`cmp w8, 4` 0x8cdd28). Có cánh thì tick đầu không gọi `f(6)` (0x905c38): nhân vật lơ lửng ở y của gói (giả lập 40 tick).
- Nhún khi bay: biên độ 1 đơn vị (`ao = {−1, 1}`, `sqlp.a_` 0x123c048), nhưng **chu kỳ còn mở**: `sqir.e_` có ba lời gọi `a_()` và
  `sqcf.a` gọi thêm một lần (0x8da568), chưa biết nhánh nào chạy trong cùng một tick. Xác minh sau: một lần mỗi tick, chu kỳ 22 tick ([verify](../checklist/verify-07-08-09.md#còn-mở)); Unity làm nhún từ 07/12 ([nhún khi có cánh](../character-sprites.md#nhún-khi-có-cánh)).
- Unity: `CharacterRecord.flies` (`WornLook.Flies`: món loại 4 ở bất kỳ ô nào), `PlatformBody.Flies` = `flies` hoặc có hình cánh
  (hình cánh của mình cũng chỉ có khi mặc món loại 4). `MapView.ShowHero` gọi `Body.Apply` ngay sau khi dựng, trước tick vật lý đầu.
  Mock: nhân vật mock (`mock-*`) mặc Cánh Quỷ; khoá `wing=0` trong kịch bản `fix07:mock:` cởi mọi món loại 4 (`Games.Dev.MockWing`).
- Online: bay gửi Move trạng thái 0/1 ở chỗ không có đất; server nhận khi đang mặc cánh
  ([movement.md#bay-bằng-cánh](../../../game-server/docs/rules/movement.md#bay-bằng-cánh)).
- Cờ cánh không đổi Nhảy (5) và Rơi (6): giả lập `sqlp.a_()` + `sqcf.a` với `t = 1` và `t = 0` từ trạng thái 5 hoặc 6 cho cùng dãy trạng
  thái và đỉnh hitbox (M7, M1, M24; `captures/evidence-fix789b/b3/wingfall-native.out`). Unity (sửa vòng 2): `PlatformBody.Physics` không
  chuyển Nhảy/Rơi sang bay (`wingfall-remake.out`). Sửa vòng 3 (02/12): chỉ sang `Fly` từ đứng (0) hoặc chạy (1), không từ chạm đất (7):
  game đi 7 → 0 → bắt đầu bay (không đi) → lên (`sqcf.a` 0x8da148; xem [nhịp đổi trạng thái](#nhịp-đổi-trạng-thái)).

### Qua cổng

- `sqir.e_` mỗi tick, khi `sqir.N == null`, duyệt các chỗ đặt và lấy chỗ đầu tiên có hộp bản ghi `(jn.d, jn.e, jn.f, jn.g)` cắt hitbox
  nhân vật (`sqno.b(IIII)` 0xf2be6c → `SetObjectField N` 0xf2d1d4); hết cắt thì bỏ `N` (0xf46998). `sqir.a(int)` 0xf70714 đọc `N`
  rồi gọi `sqnh.b(sqin.o, N.m())` (0xf76d98), hàm này dựng gói số 13 (`mov w4, 0xd` 0x162a3cc); server trả `s2c/11` của bản đồ mới.
- Hướng cổng `sqii.d` (đọc bằng `sqii.a()`, mặc định 1). Sửa 02/12 (vòng 3): ghi chép trước nói `sqii.b(I)` không ai gọi là **sai**.
  Người gọi là hàm dựng Java `sqfu(sqp, sqjn, int)`: `b(jn.d / sqjp.b() < sqlf.k.e / 2 ? 0 : 1)`, rồi `A = d ≠ 0 ? i − C : 0` (biển ở mép
  trái hay mép phải bản đồ). `sqlf.k.e` là số cột: `sqir.J` dựng lưới `sqir.a(sqjh.j, sqjh.d, sqjh.e)` và `sqir.a([BII)` 0xf161e8 tạo
  `new byte[d][e]` (giả lập `captures/evidence-fix789c/a3/grid_dims.out`), nên phép so là cột của `jn.d` (mép trái hộp bản ghi, cùng hộp
  mà phép giao `sqno.b(IIII)` dùng) với nửa số cột.
- Loại bản ghi (`sqir.J`, `captures/evidence-verify789-r3/claude/a3/cfg2.py`): `jn.a == 0` → `sqfu` (biển chỉ đường); `jn.a == 1` →
  `sqii(sqij R, jn)` (cổng xoáy 9206, `d` = 1); loại khác → `sqkv` (NPC).
- Phím vào (`sqir.a(I)Z` 0xf70714, gửi 0xf76d98; giả lập `captures/evidence-fix789c/a3/keysweep.py`, `ks*.out`): cần `N` (hero đang cắt
  hộp bản ghi), `N.e.a == 0`, và
  - `d = 1`: phím 96 (phải), `m.a + 25 ≥ N.A + N.C/2 − 10` (C = 48: từ −11; C = 60: từ −5);
  - `d = 0`: phím 97 (trái), `m.a ≤ N.A + N.C/2` (C = 48: tới 24; C = 60: tới 30);
  - phím ngược hướng, 98, 99 và cổng loại 1 không gửi.
  `N.A`, `N.C` là hộp biển của `sqfu` (mép bản đồ, rộng bằng ảnh biển), nên phải đi tới tận biển ở mép bản đồ.
- Bộ đọc bản ghi: `sqpv.h` (0x189c17c…0x189cdd0) đọc `a` = `readByte` (loại), rồi `d`, `e`, `f`, `g` = bốn `sqm.c()` (`readInt`) liền
  nhau, rồi một byte cờ (chuỗi tên trường giải bằng bảng chuỗi lúc chạy 0x3a23300 + 0x154 / 0x176c / 0xe9e / 0x1488). Số lúc chạy (Frida,
  10/11 bản ghi M1, cả 3 cổng thường): `d = ceil(3x/2) − f/2`, `e = ceil(3y/2) − g/2`, `f = g = 48` cho bản ghi 32 × 32. Chỗ đổi đơn vị
  vẫn chưa tìm thấy. MT1 (03/12, game 1.2.0, Frida + `s2c/11` cùng phiên): **mọi** bản ghi, kể cả “Bản đồ” (w = 64 → f = 96, d = −48),
  theo `d = ceil(1,5·x) − f/2`, `e = ceil(1,5·y) − g/2`, `f = 1,5·w`, `g = 1,5·h` ([map-travel](../map-travel.md#hộp-cổng-và-hộp-npc-bd1-frida-mt1)).
- Phép giao `sqno.b(IIII)` 0x16a0eac là giao **ngặt** (giả lập `nob.py`: hộp chạm mép không tính).
- Đơn vị hộp bản ghi (A2): đơn vị client (1,5 × server), đo MT1. Đi bộ chạm biển khi đang giữ hướng thì client tự gửi `c2s/13` (MT1: "M1", 1010).
- Còn mở: game vẽ gì khi đứng ở cổng.
- Unity (sửa sau xác minh 07/08/09): `MapPlace.w`, `h` (đơn vị server, mặc định 32 vì gói Map của remake chưa mang hai số này);
  `PortalPlacement.Record(place)` = `(d, e, f, g)` như trên (với chân `x, y` của remake: `d = ceil(1,5·(x − w/2)) − f/2`,
  `e = ceil(1,5·(y − h)) − g/2`, `f = ceil(1,5·w)`, `g = ceil(1,5·h)`), `PortalPlacement.Touches` giao ngặt như `sqno.b`.
  `MapView.GateNear` là cổng đầu tiên có hộp bản ghi cắt hitbox, xét mỗi tick; đã **gỡ** kích hoạt bằng chạm biển (`GateTapped`, nút
  `Hit`). Sửa vòng 3 (02/12): `GateView.Dir` = `PortalPlacement.Dir(place, cột)` (`Record(place).left / 48 < cột / 2` → 0, không thì 1);
  `WorldScreen.LatchInput` gửi mỗi phím hướng mới cho `MapView.GateKey(mã)` → `PortalPlacement.EntersByKey(loại, Dir, mã, m.a, biển.Left,
  biển.Width)` theo đúng hai điều kiện trên → `EnterGate()`. `FindGate` chạy sau vật lý (`HeroStepped`), như phép giao 0xf2be6c sau
  `sqcf.a` 0xf293ec trong `sqir.e_`. Hộp bản ghi vẫn là hộp hiện tại của remake (`PortalPlacement.Record`); đơn vị hộp (A2) và cỡ biển
  (`ảnh / 2`) chưa đo trên điện thoại. Nhánh vào cổng vẫn đi
  `IMapEventSource.EnterGate` (bản offline `Games.Dev.MockMapEvents` trả bản đồ offline ở (200, 5)) → `WorldScreen.Enter`.
  Chế độ Online đi đường dưới đây ([Chờ qua cổng](#chờ-qua-cổng)).
- Unity 04/12 (giao thức 4): gói Map mang `u8` hình mỗi cổng (`MapPlace.Portal` 0 / `MapPlace.Vortex` 1). `GateView` (biển) và
  `VortexView` (vòng xoáy) cùng là `MapEntityLayer.GateSpot` với `Record = PortalPlacement.Record(place)`; `FindGate` duyệt
  `GateSpots` theo thứ tự gói, như `sqir.N` nhận cả `sqfu` lẫn `sqii`. Vòng xoáy không vào bằng phím (`EntersByKey` loại 1), chỉ bằng
  nút Vào của HUD.

### Chờ qua cổng

REA tĩnh 03/12 (giả lập + trace, bằng chứng `captures/evidence-gate-wait/`: `emu/gate_q2.*`, `emu/gate_z.*`, `emu/jk_act.*`, `jni/`).

| Lúc | Game gốc | Địa chỉ |
|---|---|---|
| Bấm vào cổng | chỉ khi `sqir.q` = 0 (giả lập: `q` = 1 thì không gửi, `aa` không chặn). Theo thứ tự: `sqir.b = null`; `sqir.a(false)` → `sqlp.d(false)` = `sqfk.d(Z)` ghi `F` = 0; gửi gói cổng; trả lệnh nút HUD (`sqag.a(sqd)`, `sqag.a(null, null)`); `sqir.M()`: `aa` = 1 và mở hộp chờ `sqjk(sqjp)` với `sqjp.a(10)` (10 s) và Runnable `sqiz`; cuối cùng `q` = 1 | `sqir.a(I)Z` 0xf70714 (`q` 0xf72fe4, gửi 0xf76d98, `q` = 1 0xf789e4); `sqir.M` 0xf7ce2c (`aa` 0xf7d050, 10 ở 0xf7d5b4) |
| Cờ `F` của nhân vật | **không làm hình đứng yên.** `sqlp` kế thừa `sqfk`, không kế thừa `sqfa`, và không ghi đè `d(Z)`. Trong trace mọi hàm native của `sqir`, `sqlp`, `sqlf`, `sqcf`, `sqci`, chỉ `sqlp.d()` đọc `F` của chính nó (qua `sqfk.y()`, đặt `s` = 50), và `sqlp.d()` chỉ được gọi trong `sqir.J` lúc dựng cảnh. `sqfa.a_` 0xc31af4 và `sqci.a_` 0x951314 đọc `F` của chính hình (`sqfa`/`sqci`), không phải của `sqlp`. Ghi chép trước (checklist 07 #16) nói hình đứng yên là **sai** | `sqfk.d` 0xc5fe24, `sqfk.y` 0xc5fafc, `sqlp.d` 0x124a6ec; `jni/F_readers.txt` |
| Trong lúc chờ | cảnh cũ vẫn chạy và vẽ; vật lý `sqir.e_` không đọc `aa`, đường phím không đọc `aa`. `aa` chỉ được đọc ở `sqir.e()` (trả `aa`), `sqir.g()` (lệnh "Vào" `d(0, 101)` chỉ khi `aa` = 0), `sqir.A()`. Hộp là Dialog modal (chặn chạm vào HUD bên dưới) | `sqir.e` 0xf08354, `sqir.g` 0xf089a8, `sqir.A` 0xf7dc7c |
| Rời hộp cổng | `sqir.e_` bỏ `N` rồi ghi `q` = 0 | 0xf46998, `wzr` 0xf46a38, ghi 0xf46be0 |
| Có bản đồ (`s2c/11`) | `sqlf.a(sqjh, [[B)` đổi cảnh (`sqiq.d(1)`, cảnh mới một lần, không mờ; tick sau màn đen, HUD ẩn tới khi dựng xong: [map-swap](../map-swap.md)) rồi `C.w()` → đăng `com.f.sqm` → `sqm.run` → `com.f.sqa.x()` → `sqjk.a()` (ẩn hộp chờ). Cảnh mới là `sqir` mới (`aa` = `q` = 0) | `sqlf.a` 0x114e308 (`w` 0x114efb0); `sqm.run` 0x2495e1c; `sqa.x` 0x24c5e98 (0x24c6084) |
| Bị từ chối (`s2c/1256`) | server gốc từ chối cổng bằng `s2c/1256` (bảng trên). `com.f.sqv.run`: `sqlf.q()` → `C().A()`: `aa` thì `z()`; rồi `com.f.sqa.a(sqa, chữ)` → `i(String)`: `sqjk.a()` (ẩn hộp) và toast | `sqv.run` 0x249d144 (`q` 0x249d60c); `sqlf.q` 0x11327bc (`A` 0x1132b74); `sqa.i` 0x251c760 (captures/evidence-npcmenu-0212) |
| Hết 10 s | `sqjk.act` cộng delta vào `h` (giây) và gọi `g()` khi `h ≥ i` (giả lập: dt 0,25 → khung 40, h = 10,0; dt 0,04 → khung 251): ẩn hộp rồi chạy `sqiz.run` → `sqir.z()` | `sqjk.act` 0x2db0874, `sqjk.g` 0x2db2d34, `sqiz.run` 0xec9c10 |
| Bấm nút "Vào" (lệnh 101) | `sqag.b()` → `sqir.d(−1, 101)`, nhánh 101 của bảng nhảy (0xf5f708). Giả lập 04/12 (`emu/cmd101.py`, `cmd101.out`): **không xét `q`, không đổi `q`, không xét `aa`**. Theo thứ tự: `sqir.M()` (`aa` = 1, hộp chờ 10 s); `sqir.a(false)`; `sqcf.b()` (xoá cờ phím); `sqlp.f(0)` (đứng); gửi gói cổng `sqnh.b(sqin.o, mã)`; trả lệnh nút HUD (`sqag.a(sqd)`, `sqag.a(null, null)`). `sqir.a(Z)` chạy riêng chỉ gọi `sqlp.d(Z)` (`cmd101_aZ.out`), nên xoá cờ phím và đứng là của nhánh 101. Nên sau khi bị từ chối hay hết giờ mà vẫn đứng ở cổng (`q` = 1) thì phím không gửi nữa, nhưng bấm Vào vẫn gửi. `aa` = 1 thì nút đã ẩn (`sqir.g()`) và hộp modal chặn chạm | `sqir.d` 0xf5f5a8 (`sub w8, w21, 0x65` 0xf5f6e4, bảng 0x5c80e0) |
| `sqir.z()` | `aa` = 0; `com.mh.b.sqa.i()` (bộ Tự động: `i && s` thì `j()`); `q` = (`N` ≠ null), còn đứng ở cổng thì phải bước ra rồi vào lại; `sqcf.b()` (xoá cờ phím); `sqlp.f(0)` (đứng); `sqir.a(true)` (`F` = 1); `N` còn và `!s` thì trả lệnh nút HUD của cổng (`sqag.a(y)`, `sqag.a(this, y)`) | `sqir.z` 0xf7abd0 (`aa` 0xf7adf8, `q` 0xf7b34c, `b()` 0xf7b82c, `f(0)` 0xf7bb2c, `a(Z)` 0xf7bcac) |

Remake (Online): `WorldScreen.EnterServerGate` → `GateWait.Enter`: `RemoteWorld.FlushMove` rồi `UsePortal` (gói riêng của remake), hộp
`UiTimedWait` (`sqjk(sqjp)`, `TimedWaitSpec.Seconds` = 10), `Sent` = `q`, `Waiting` = `aa`. `WorldScreen.TrackGate` (mỗi tick sau vật
lý): `GateNear` = null thì `Left()` (`q` = 0). `ShowServerMap` → `Arrived()` (tắt hộp, không `z()`); Notice → `Noticed()` (`aa` thì
`z()`, rồi tắt hộp); hết giờ → `z()`. `z()` của remake: `PlatformBody.DropKeyFlags` (`sqcf.b`) và `PlatformBody.Stand` (`sqlp.f(0)`).
Không làm hình đứng yên (dòng `F`).
**Hộp chờ khác thay hộp cổng** (REA 03/12): `sqjk.a(Stage, sqjp)` (0x2db51d8) đăng `com.g.e.sqjn`; `sqjn.run` thấy `sqjk.a` còn cha thì
`hide(Action)` (0x2dab084) rồi dựng và `show` hộp mới (0x2dab6e0). `sqjk.hide3/hide4` chỉ dọn `sqjk.m`; Runnable `l` chỉ chạy trong `g()`
(0x2db381c, hết giờ). Nên hộp cũ tắt **không** gọi `sqiz.run`/`z()`: `q`, `aa` giữ tới `s2c/11` hay `s2c/1256`, hai đường này gọi
`sqjk.a()` → `sqjo.run` ẩn hộp **đang hiện** `e()` = `sqjk.m` (0x2dac340), kể cả hộp thay thế. Remake: `UiTimedWait.Show` ẩn hộp cũ không
gọi timeout (đúng như game); `GateWait.Box` chỉ trả hộp khi nó còn là `UiTimedWait.Current`; `Arrived`/`Noticed` ẩn hộp đang hiện nếu cổng
đã mở hộp. Test `GateWaitTests.A_second_timed_wait_replaces_the_gate_box_without_its_timeout_like_sqjn`,
`New_map_after_a_replaced_box_clears_the_gate`. Nút "Vào" (từ 04/12): `WorldScreen.PressGate` gọi `PlatformBody.DropKeyFlags`, `Stand` rồi `GateWait.Press` (gửi dù `Sent`, giữ nguyên `Sent`); test `GateWaitTests.Vao_button_*`. Chưa có: `com.mh.b.sqa.i()` (remake chưa có bộ
Tự động đi đường của game). Offline giữ `IMapEventSource.EnterGate`.

## Đổi khu vực trong cùng map

Mở "Khu vực" (góc trên phải) ra danh sách khu kèm "Dân số N/20". Hộp này lấy số dân bằng `c2s/1172` → `s2c/1172` ([08-server-map-zone](08-server-map-zone.md#zone-list)); trong `.so` có log `[ZONE]: id|color|num|max`. (Ghi chép B2 từng ghi là mở hộp không sinh gói; U1 và L1 sau đó bắt được `c2s/1172`.)

| Bước | Gói | Payload mẫu (khu 20) |
|---|---|---|
| Chọn khu | **c2s/1173** | `14` (`u8 khu`) |
| Server nhận | **s2c/13** | `00000002 4d31 00000014` (`string mapId; i32 khu`) |
| Xin map | c2s/11 | `00000002 4d31 14 00000000` (`string mapId; u8 khu; i32 số thứ tự map`, M1 là 0); lúc login là `ff, -1` ([c2s/11](#c2s-11)) |
| Map | s2c/11 | 11379 byte, byte `area` = 20 |
| Xin quái | c2s/43 | `00000002 4d31` |
| Quái | s2c/43 | 33 id của khu 20 |

Toàn bộ chuỗi mất ~3,6 s. Hình trên màn (hộp "Vui lòng chờ..." không giờ, rồi màn đen lúc dựng cảnh): [map-swap](../map-swap.md). Hàm dựng gói (tìm qua hằng số): `sqlq.b119` → 1173, `sqlq.a63` → 11, `sqlq.e66` → 43. [Đo gói; hàm là Suy luận tĩnh]

### Bot TS đổi khu (Z1)

`npm run zone` đăng nhập, gửi `c2s/1172` rồi in số người của từng khu; `--zone=N` đi tiếp đúng chuỗi trên rồi in quái và người của khu mới (src/cli/zone-run.ts). Lần chạy với manina ở M2 (31/10, khoảng 12:30):

| Bước | Gói | Kết quả |
|---|---|---|
| Danh sách khu | `s2c/1172` | M2 cũng có **100 khu**, mỗi khu tối đa 20. 26–29 người: khu 0 có 15–16, khu 5 có 4, khu 1 có 3, 91–93 khu trống |
| Chọn khu 4 | `c2s/1173` `04` | |
| Server nhận | `s2c/13` sau 26 ms | `000000024d32 00000001 00 04`: dạng dài như khi qua cổng (mapId, thứ tự map 1, `00`), byte cuối là **khu mới** thay cho `ff` |
| Xin map | `c2s/11` `000000024d32 04 00000000` | `s2c/11` với `area` = 4, cùng x/y (2784, 864) |
| Xin quái | `c2s/43` | `s2c/43` sau 83 ms tính từ `c2s/1173`: 31 con, đủ 6 loại của M2 (Kẻ Quấy Phá 20, Cua Càng 15, Cóc Xanh 13, Sói Xám 11, Sơn Tặc 9, Heo Mọi 7) |
| Người trong khu | `s2c/1263` | Không có (khu trống không gửi gói này) |

- Dạng `s2c/13` của B2 (`string mapId; i32 khu`, 10 byte) không gặp lại. Bộ giải mã đọc cả hai dạng: trong dạng dài, byte cuối khác `ff` là khu. [Đo]
- Lần đầu script dừng ngay sau `s2c/13` (chưa đọc được dạng dài), không gửi `c2s/11`. Đăng nhập lại thì vẫn ở khu 0. [Đo]
- Sau khi đổi khu trọn chuỗi rồi thoát, đăng nhập lại cũng về **khu 0**: server không nhớ khu giữa hai lần đăng nhập, chỉ nhớ map. [Đo]
- App Rust làm lại cùng chuỗi (`cllt zone --zone=4`), rồi đi M2 → M1 → M2 qua cổng (`cllt goto`): qua cổng Làng Thanh Khê thì server xếp manina vào **khu 1** của M1, đăng nhập lại vẫn khu 1; về M2 thì khu 0. Có lẽ server xếp vào khu đầu tiên còn chỗ (khu 0 của M1 hay đông). [Đo; lý do là Suy luận]

<a id="c2s-11"></a>

## c2s/11: khu và số thứ tự map (game 1.1.1)

`string mapId; u8 khu; i32 số`. Đo bằng Frida trên game 1.1.1 ngày 22/11 (`captures/v111-2026-11-22`) và so với `bh2-2026-11-21`, `mp1-2026-11-22`: [Đo]

- **`i32`** là số thứ tự của map, đúng số mà `s2c/29` và `s2c/13` dạng dài mang theo (M1 0, M11 10, M12 11, M15 14, M24 23, M25 24), khi client **đã tải map đó trước đây trong phiên**; lần đầu tải một map trong phiên là `-1`. Bản đồ thế giới `"M99"` luôn `00 ffffffff`.
- **`u8`** là `ff` sau cổng và lúc đăng nhập; khu mới sau đổi khu; khu đang đứng khi tải lại map sau trận và khi đầu hàng.

| Lúc | Game gửi |
|---|---|
| Đăng nhập (lần đầu tải M1) | `"M1" ff ffffffff` |
| Đổi khu ở M11 (sang khu 1) | `"M11" 01 0000000a` |
| Qua cổng về lại M15 (đã tải trước đó) | `"M15" ff 0000000e` |
| Sau trận ở M12 khu 0 | `"M12" 00 0000000b` |
| Bản đồ thế giới | `"M99" 00 ffffffff` |

B2 thấy `(khu, 0)` sau đổi khu vì M1 có số 0. Bot TS và app gửi đúng quy tắc này từ 22/11: mỗi phiên nhớ map đã tải và số của nó (`MapLoads` ở `src/protocol/world.ts` và `app/core/src/world.rs`), từ `s2c/29`, `s2c/13`, `s2c/11`.

## Code khi va chạm quái

Hook trực tiếp hàm dựng gói (`Interceptor` + `Backtracer.FUZZY`) cho chuỗi gọi sau. B2 có 5 lần va chạm (`mob2921`, `mob1165`, `mob1160`, `mob1161`, `mob42124`): `a17` có ở cả 5, `a18` bắt được ở 4. [Đo]

```text
com.mh.sqhz.a18(Object mob, boolean)          kiểm tra va chạm của quái
  └ com.mh.sqhz.a17(Object mob, boolean, int)   bắt đầu đánh quái
      └ com.mh.sqlq.a67(String mobId, boolean)   dựng gói, mobId lấy từ mob.h.a
          └ c2s/15 (mobId, 0) → hàng đợi gửi → sqlq.ab8 → sqfa.a6 → writer
```

| Hàm/class | Địa chỉ trong `libgdx-flashds.so` (arm64) | Ghi chú |
|---|---|---|
| `com.mh.sqhz.a18` | `0xd19670` | `(Object, boolean)` |
| `com.mh.sqhz.a17` | `0xd12b5c` | `(Object, boolean, int)` |
| `com.mh.sqlq.a67` | `0x134173c` | `(String, boolean)` → c2s/15 |
| `com.mh.sqhz` | — | Màn bản đồ: string `fightingMonster`, `[Map] Loi update monster` |

- Stack chỉ bắt được tới `a18`. Hàm gọi `a18` (vòng update mỗi frame) chưa xác định vì unwind FUZZY không đi qua được frame ART. [Chưa rõ]
- Writer luôn có stack `sqlq.ab8 → sqfa.a6` cho mọi gói, vì gói được xếp hàng rồi gửi từ một luồng riêng. Muốn biết nơi tạo gói thì phải hook hàm dựng gói, không phải writer.
- Sau khi về bản đồ (thua hoặc đầu hàng), nếu nhân vật đứng đúng đường quái đi thì va chạm lại sau ~2,3 s kể từ s2c/43. Trong B2 việc này lặp liền 3 lần với Gà Điên.

<a id="tấn-công"></a>

## Tấn công: nút chém trên bản đồ (game 1.1.2)

Đọc code `libgdx-flashds.so` của 1.1.2 (`scripts/jni/trace.sh`, `native.py`) và đo bằng Frida trên điện thoại ngày 30/11 (`captures/atk1-2026-11-30/`, không đưa lên git: `gate1.out`, `press1.out`, `press2.out`, `sample2.out`, `sample3.out`, `selwatch2.out`, `box-left-after.out`). Tài khoản thử bị cấm EXP nên **không thử vào trận**: mọi lần bấm đều ở chỗ không có quái chạm hộp đánh. Hook gói xác nhận không có thách đấu nào (`sqir.a(sqkf, boolean)` không chạy).

**Đường gọi** [Đo code]

```text
nút btn-analog-4 (com.g.t.sqam)
  touchDown 0x36992e8 → com.mh.sqla.c(−5)            bấm phím FIRE kiểu J2ME (−1 lên, −3 trái, −4 phải, −5 FIRE)
  touchUp   0x36995cc → com.mh.sqla.d(−5)            nhả phím
sqla.c(k) 0x10c7afc → sqla.b().e(k) 0x10c985c       chuyển cho màn đang mở
  → com.mh.sqcf.a(int, sqlp) 0x938f14               phím của nhân vật: switch (mã − 95), bảng 0x5c7e42
       95/153 FIRE, 96/154 phải, 97/152 trái, 98/156 xuống, 99/150 lên, 149, 151
  → sqlp.f(4)                                       trạng thái 4 = chém (hình sqlp.f, động tác 2)
vòng cập nhật bản đồ com.mh.sqir.e_() 0xf19ea8      mỗi tick
  → duyệt sqjl.g (mảng quái): kf.y() và sqlp.n.a(kf.j) (sqno.a(sqno) ở 0xf30620) → mảng boolean
  → com.mh.sqpm.a(boolean[], int, boolean) 0x177b9e8 (gọi ở 0xf31a38) chọn một chỉ số, −1 khi không có
  → sqir.a(sqkf, boolean) 0xf5b6d0: com.mh.sqnj.a("atk_hit") (âm thanh), rồi sqir.a(kf, z, 0, false) 0xf54f0c
       sqnh.a(String, boolean)      0x162b2b0  mov w4, 0xf   → c2s/15   (quái thường)
       sqnh.b(String, boolean)      0x1659328  mov w4, 0x49a → c2s/1178 (boss)
       sqnh.a(String, int, boolean) 0x1659e98  mov w4, 0x49d → c2s/1181
```

Nút nhảy (`com.g.t.sqao`) gọi `sqla.c(−1)` (phím lên). Lớp `sqhz`, `sqlq` của bản 1.0.3 ở trên là `sqir`, `sqnh` ở 1.1.2. Nhân vật của mình là **`com.mh.sqjl.c`** (tĩnh; `sqjl.d()` trả nó). `sqir.e` cũng trỏ tới nó, nhưng sau khi đổi khu, màn cũ vẫn còn trong bộ nhớ nên phải đọc `sqjl.c`. `sqlp.G`, `H`, `I`, `J` (tĩnh) là **mục tiêu đang chọn**: người chơi khác, NPC, quái, đồ rơi. [Đo code + Frida `probe2.js`]

<a id="phím-enter"></a>
**Phím bàn phím, Enter là nút chém** (đọc code 05/12, `captures/evidence-notice-0512/callers/com_mh_sqla_272__keyDown37_0x10f32e8.short`) [Đo code]

`com.mh.sqla.keyDown(mã)` 0x10f32e8 rẽ theo mã libGDX (bảng 0x5c8344, mã 55–142) cho các phím gỡ lỗi; mã khác (có 66 ENTER) đi nhánh mặc định
0x10f9c00: ghi log "keydown: N", đổi mã bằng `com.tlgdx.twelvelord.sqaa.a(int, boolean, boolean)` 0x2611b70 (bảng 0x5c9678, mã 7–111), rồi
`sqla.b().e(k)` cho màn đang mở, như phím ảo của nút. Bảng đổi: 19 ↑ → −1, 20 ↓ → −2, 21 ← → −3, 22 → → −4, **66 ENTER → −5** (cùng mã nút
chém `sqam`), 111 ESC → −6, 62 SPACE → 32, 67 DEL → 8; chữ số 7–16 và vài phím khác rẽ theo cờ thứ hai (chưa đọc). Vậy trên bản đồ Enter làm đúng
việc của nút chém, kể cả [chọn NPC](#nút-chém-khi-chọn-npc). Hộp thoại scene2d (Thông báo `sqh`, Đầu hàng `sqap`) tự bắt ENTER/NUMPAD_ENTER
trong `keyDown` của chúng. Chưa đọc: NUMPAD_ENTER (160, ngoài bảng) đi đâu.

Remake (chủ game chọn 05/12): Enter và Enter bàn phím số chém như nút chém (`GameInputSpec.AttackEnter`, `GameInput.EnterPressed`,
`WorldScreen.LatchInput`); J vẫn chém. Không chém khi đang chọn ô chữ (chat: Enter gửi tin) hay có hộp thoại (`UiKit.ModalOpen`: Enter bấm nút
hộp), và khi bản đồ bận (cửa sổ, lời NPC, chuyển cảnh) như nút chém. Enter cũng dừng Tự động và tìm đường như J và nút chém
(`PlayerTouched`, `QuestPathDriver.PlayerActed`; gốc dừng với phím bất kỳ).

<a id="nút-chém-khi-chọn-npc"></a>
**Nút chém khi đang chọn một mục tiêu** (giả lập `jni/emu` 04/12, kịch bản ở `captures/evidence-npc-attack-0412/`) [Đo code]

`sqla.c(−5)` tới màn bản đồ thành phím **95**. `sqir.a(I)` 0xf70714 với phím 95: gọi `com.mh.b.sqa.a(sqcf)` (dừng tìm đường), rồi chỉ khi
`sqir.r` = 0 (chốt nhấn, `sqir.e_(I)` 0xf78c24 đặt lại 0 lúc nhả 95) mới gọi **`sqir.G()` 0xfb637c**. `G()` trả true thì `r` = 1, `ac` = 0 và
**không chém**; false thì đi tiếp `sqcf.a(95, 95, sqlp)` (chém như cũ). Phím −5 thô không qua `G()`. Cổng đang gần (`sqir.N`, loại 0 hay 1)
không chen vào: phím 95 vẫn đi `G()`. `G()` xét theo thứ tự `sqlp.H` (NPC), `G` (người chơi), `I` (quái), `J` (đồ rơi):

| Mục tiêu | Game gốc | Remake |
|---|---|---|
| NPC (`H`), trong tầm | `|m.a − jn.d| < 60` và `|m.b − jn.e| < 40` (`m` = hitbox nhân vật, `jn.d, e` = góc trên-trái bản ghi NPC; giả lập: dx ±59 nói, ±60 đi; dy ±39 nói, ±40 đi) → `sqir.R()`: `sqcf.b()` (xoá cờ phím, hai đệm), `sqir.an` = `sqin.q` = mã NPC, `sqnh.b(sqin.o, mã)` = **`c2s/13 (map, mã NPC)`** (cùng gói chạm NPC), rồi hộp chờ. Không chém | `MapView.TargetAct`: `Body.DropKeys()` rồi `MapEntityLayer.Talk` (Online gửi TalkNpc, Offline mở lời có sẵn) |
| NPC, ngoài tầm | `sqcf.d()` 0x945794 (`h` = 1 "đang tự đi", `i` = null) rồi `sqcf.a(mã, sqlp)` 0x938f14 với **96** (phải) khi `m.a < jn.d`, **97** (trái) khi `m.a ≥ jn.d`. Không chém, không nói. Vì `h` = 1 nên phím này (và phím hướng của người chơi lúc đang đi) không bỏ chọn tay | `Body.WalkToward(MapAttack.WalkKey)` (`WalkingTo` = `sqcf.h`), chỉ bật cờ phím, không ghi bảng phím bên (`sqfw`) |
| Đang tự đi | Trong tick vật lý `sqcf.a1` 0x8da148, nhánh trạng thái **1 (chạy)**, `h` và `i` = null: `sqlp.H` = null **hoặc** `|m.a − jn.d| < 60` (chỉ xét x; giả lập: dx ±59 dừng, ±60 đi tiếp) thì `h` = 0, `sqcf.b()`, `sqlp.f(0)` (đứng), trước khi bước. **Tới nơi không tự nói chuyện**: bấm chém (hay chạm NPC) lần nữa mới gửi `c2s/13` (khi `|dy|` cũng < 40) | `PlatformBody.WalkStopped` đầu `Physics` khi `State == Run`; đích = `MapView.WalkDone` (bản ghi của `TargetNpc`; đi tới hòm xem [chạm bản đồ](../player-menu-ui.md#chạm-bản-đồ)) |
| Người chơi (`G`) | Trong tầm (`|dx| < 60`, cùng cách đo) → mở menu người chơi (`com.g.sqa.l()` → `com.g.h.sqg`, chưa giải). Ngoài tầm → `sqcf.a(96/97)` **không** qua `sqcf.d()` nên phím bỏ chọn tay (`sqlp.K` = 0) | **Chưa làm**: remake chưa có menu người chơi, vẫn chém |
| Quái (`I`) | `sqlp.b(I)` rồi trả false → chém | Chém (như cũ) |
| Đồ rơi (`J`) | `sqir.a(sqhj)Z` trước; false thì chém. Hàm này chưa giải (bộ giả lập không tìm ra địa chỉ native vì trùng chữ ký) | Chém (như cũ) |
| Không có | `G()` trả false → chém | Chém |

Chạm thân một NPC **đã chọn** (`sqir.g(II)` 0xfcd998, [08 #23](../checklist/08-end-drops-npc-pet.md#rea-tĩnh-0312)) cũng đi `sqir.G()`, nên
cùng luật tầm / tự đi: remake `MapEntityLayer.TapBody` → `ActSelected` → `MapView.TargetAct`. Tìm đường nhiệm vụ tới nơi gọi thẳng
`sqir.R()` (không qua `G()`), giữ nguyên.

Ảnh nút chém không đổi theo mục tiêu: `btn-analog-4` (`sqag.L`) chỉ được đụng trong `sqag.a(FFZ)` 0x36a468c (đặt chỗ); `draw` 0x36aa72c
không đổi kiểu nút. Nút lệnh "Chọn" của HUD (`sqag.a`, remake `HudActionButton`) là việc khác: lệnh riêng "Nói Chuyện" 107 / "Vào" 101 /
"Nhặt" 110 của `sqir` (hàm dựng) khi nào gắn vào nút thì chưa giải ([battle-ui](../battle-ui.md#nút-lệnh-của-hud-comgtsqag)).

**Chém** [Đo Frida]
- `sqlp.j` 0 → 4 → 0, hình `sqlp.d = sqlp.f` (động tác 2), bảng `sqci.b` = {0,0,1,1,2,2,3,3,3}: 9 tick ≈ 0,36 s, rồi về đứng. Chi tiết hình và nhịp ở [character-sprites](../character-sprites.md#chém).
- Không cần mục tiêu: bấm khi không có quái vẫn chém (video `atk-noMob.mp4`, `gate1.out`).
- Đứng yên: `sqcf.a` không có nhánh cho trạng thái 4 (bảng 0x5c7e30). Đang chạy thì `j` đổi thẳng 1 → 4 và hitbox `m` dừng lại ngay, dù joystick vẫn giữ (`sample3.out`: m.a 2593 → 2632 lúc chạy, giữ 2632 suốt lần chém).
- **Lần chém bắt đầu ngay trong khung có `touchDown`** (`j` = 4 sau 9–14 ms): phím xử lý lúc có sự kiện, ngoài tick. `press1.out`: lần bấm thứ hai cách 10 ms chỉ cho một lần chém. `press2.out`: lần bấm thứ hai ở tick 3 (`o` = 3) cũng chỉ cho một lần chém. Hai lần bấm cách 596 ms thì chém hai lần. Cả ba khớp với đệm chém dưới đây.
- <a id="chém-đệm"></a>**Đệm chém** (giả lập `sqcf.a(int, sqlp)` 0x938f14 bằng `jni/emu`, 30/11): phím FIRE (95) ở trạng thái 0 hoặc 1 gọi `sqcf.a(sqlp)` (0x9424b0) = `sqlp.f(4)` (0x9426dc), `sqcf.b()`, `sqcf.e()`. Ở trạng thái 4 (đang chém), 5 (lên), 6 (rơi), **7 (chạm đất)** thì **không chém** mà gọi `sqcf.m.a()`; ở 2, 3, 8 (thang) chỉ gọi `sqcf.b()`. `sqcf.m` là `com.mh.sqmi` (hằng 6): `a()` (0x1349578) đặt 6, `c()` (0x1349f10) trừ 1 tới 0, `b()` (0x1349b78) = còn > 0, `clear()` về 0. Đầu mỗi tick vật lý `sqcf.a(sqfk, sqt)` (0x8da148): `l.c()`, `m.c()` (0x8dac20), rồi `m.b()` (0x8daf14) và `sqlp.j` là 0 hoặc 1 (0x8db164, `cmp w8, 1` 0x8db2fc) thì `sqcf.a(sqlp)` (0x8db468). Hết chém (4 → 0) do `sqlp.a_()` chạy trước vật lý nên tick đó đã là 0 khi xét đệm. Hết chạm đất thì khác (sửa vòng 7, `captures/evidence-fix789-r7/rea/batk_*.out`): 7 → 0 (hay 7 → 1 khi giữ hướng) đặt trong vật lý ở 0x8ddcc0, **sau** `m.b()`, nên tick đó không chém; chém ở tick sau (chạm đất t23, đứng t24, chém t25 khi đệm còn; bấm sớm hơn một tick thì đệm hết ở t25, không chém). Vậy bấm khi đang ở trên không, lúc chạm đất hay trong 5 tick cuối của lần chém thì chém ở tick đầu tiên **bắt đầu** ở đứng/chạy, miễn là đệm còn. Unity: `PlatformBody.BufferedAttack` chỉ chém khi tick bắt đầu ở `Stand`/`Run`. Bắt đầu chém (thẳng hay đệm) thì `sqcf.a(sqlp)` gọi `sqlp.f(4)`, `sqcf.b()`, rồi `sqcf.e()` (lấy id ở 0x942a14) đặt lại phím ngang còn giữ ([cờ phím](#cờ-phím)): giữ phải mà chém thì `e[3]` vẫn 1, chém xong (4 → 0 → 1 trong cùng tick) chạy tiếp (vòng 8, `captures/evidence-fix789-r8/rea/reassert_cases.out`, `atk_reassert_*_outer.out`); remake `BeginAttack` gọi `ReassertSide()`. `sqcf.a(sqlp)` (a14) là hàm private, chỉ hai nơi lấy id của nó trong `sqcf`: tick 0x8db490 (đệm, trạng thái 0/1) và nhấn 0x93b580 (phím 95 ở 0/1) (`scan_a14.out`); id cùng tên ở `sqir.J` 0xef3a38 là `sqjl.a(sqlp)` gọi trên trường `J` kiểu `sqjl` (`jni/sqir_J6.short`), không phải `sqcf`. Trên thang (8, 2, 3) phím 95 chỉ chạy `sqcf.b()`, a14 không chạy; đệm đặt trên thang chỉ đếm ngược (`lad_key95_*.out`). Vậy remake để `StartAttack` trên thang chỉ `ClearKeys` là đúng. `sqcf.b()` (0x93f534) xoá cả 5 phím `sqcf.e[]` và hai đệm `l`, `m`: sau khi chém (và khi bấm chém trên thang), hướng đang giữ bị nhả, phải bấm lại (joystick chỉ gửi phím khi đổi cung). Trên không: không chém (giữ trạng thái), khớp Frida không thấy chém trên không. Bay (`sqlp.t`) ở trạng thái 0/1 nên chém được.
- **Hộp đánh** `sqlp.n` 39 × 48 (hàm dựng Java: `sqno(A, B, d(26), 48)`) đặt lúc chém, ngay trước mặt. Quay phải `n.a = m.a + 25` (m = (462, 528) → n = (487, 528)); quay trái `n.a = m.a − 39` (m = (298, 349) → n = (259, 349)). Đi lại thì `n` không đổi, chỉ đổi khi chém.
- **Thứ tự trong tick** (`sqir.e_` 0xf19ea8, theo địa chỉ lời gọi): quái đi (`sqkg.a` 0xf24110, `kf.a_()` 0xf2459c) → `sqlp.a_()` (0xf2676c) → vật lý `sqcf.a(sqfk, sqt)` (0xf293ec, gồm đệm chém) → thử hộp đánh `sqlp.n.a(kf.j)` (0xf30620) → camera `sqt.a(sqno)` (0xf48b70); vẽ sau các tick. Phím chém xử lý ngoài tick, nên lần bấm ở trạng thái 0/1 được thử trúng ở tick kế tiếp, còn lần chém từ đệm được thử ngay trong tick nó bắt đầu.
- **Lúc gửi c2s/15**: `sqpm.a` chạy **mỗi tick suốt 9 tick của lần chém** (8 lần gọi cách ~37–40 ms sau `sqlp.f(4)`, rồi `sqlp.f(0)`; `gate1.out` ba lần chém đều vậy), luôn trả −1 khi không có quái. Vậy quái chạm hộp ngay lúc bấm thì bị thách đấu ở tick đầu (≤ 40 ms sau khi bấm), và quái đi vào hộp giữa chừng cũng bị thách đấu ở tick nó chạm. Chém trượt thì không có gói nào. [Đo code + Frida]
- **Chọn con nào** (`sqpm.a(boolean[] trúng, int i, boolean z)` 0x177b9e8, giả lập 03/12 `captures/evidence-challenge-range/emu/sqpm.py`)
  [Đo code]: `i ≥ 0` và `trúng[i]` thì trả `i`; không thì `z` thì −1; không thì chỉ số đầu tiên trúng, không có thì −1. Ví dụ
  ({1, 0, 0}, 1, false) → 0, ({1, 0, 0}, 1, true) → −1, ({1, 1, 0}, 1, …) → 1. `i`, `z` lấy từ đâu (mục tiêu đang chọn `sqlp.I`, cờ chọn tay
  `sqlp.K`?) chưa đọc: [BD16](../measure-todo.md#bản-đồ-và-di-chuyển). Remake (14/12): `i` = con đang chọn
  (`MapView.Target`, chọn tay hay tự chọn), `z` = false: con đang chọn chạm hộp thì trúng nó, không thì con đầu mảng.
- <a id="một-lần-thách-đấu-mỗi-nhát-chém"></a>**Một lần thách đấu mỗi nhát chém.** Trúng thì `sqir.a27` (0xf54f0c) đặt `O = true`, gửi
  `c2s/15`, dựng hộp đối đầu `sqdm` ([battle-transition](../battle-transition.md#dòng-thời-gian-quái-thường-bấm-nút-chém)); hộp hiện sau 10
  tick và giữ tới `s2c/22`, dài hơn phần còn lại của nhát chém (≤ 8 tick). Server gốc không từ chối thách đấu vì khoảng cách (mục
  [Cách liệt kê toàn bộ bot của map](#1-qua-gói-tin)), nên client gốc không có đường "bị từ chối giữa nhát chém". Remake có đường đó
  (server kiểm khoảng cách, [battle](../../../game-server/docs/rules/battle.md#thách-đấu)): `RemoteBattleSession` nhận Notice, hộp VS đóng,
  `MapView.EndFight` thả quái. Trước 03/12 `CheckAttackHit` thử lại hộp ở tick kế của **cùng** nhát chém, nên trên PC (trễ mạng
  ~40–80 ms) một nhát gửi `c2s/15` tới 3 lần và hiện 3 toast "Hãy lại gần … để thách đấu" chồng nhau. Nay một nhát chém chỉ thách đấu
  một lần (`MapView._swingHit`, đặt lại khi nhát mới bắt đầu); thách lại phải chém lại. `sqir.e_` có thử hộp khi `O` đang bật hay
  không (quái thứ hai chạm hộp trong cùng nhát) chưa đọc: [BD15](../measure-todo.md#bản-đồ-và-di-chuyển). Test:
  `ChallengeRangeTests.A_refused_challenge_does_not_rearm_the_same_swing`.

- **Hitbox quái** `kf.j` (Frida `selwatch2.out`, Heo Mọi có hộp A, B, C, D = (A, 419, 82, 61)): (A + 3, 450, 64, 30) khi đi sang phải, (A + 15, 450, 64, 30) khi đi sang trái. Vậy rộng C − 18, cao 30, đáy trùng đáy hộp. [Đo Frida] **Code** (checklist 01 #44): `sqkf.b(IIII)` 0x105d080 đặt `G = (C − rộng) >> 1` = 9 (sqir.a18 đặt rộng C − 18) và `H = D − 30`; `kf.a_()` ghi `j = (A + G, B + H)` **trước** khi `kf.d(±tốc độ, 0)` dời A, nên hộp thử ở tick đó là A cũ + 9. So với A mới: +9 − s khi đi phải, +9 + s khi đi trái; Frida +3/+15 là quái tốc độ 6. Unity: `MobWalker.Tick` ghi `HitLeft` rồi mới bước, `MapAttack.MobBox`.
- **Trong một tick** Unity theo đúng thứ tự trên (checklist 01 #46): `PlatformBody.Step` lưu vị trí cũ, gọi `BeforeStep` (`MapEntityLayer.Tick`: mỗi quái ghi `PrevA/PrevB` như `sqir.K`, tăng bước hình, ghi hộp, đi), rồi `sqlp.a_()` (hình thang, chém), vật lý, rồi `AfterStep` (thử hộp đánh). Quái vẽ ở `cũ + sqsp.a(cũ, mới, α, 96)` (#79, `sqjl.a(sqfk,FIJ)` 0x10077c0); bước hình `MobWalker.Frame` về 0 lúc sinh và mỗi lần quay đầu (`kf.c(0, h)` → `b(0)`, #76, #77).
- <a id="đệm-nhảy"></a>**Đệm nhảy** (checklist 01 #25, giả lập `sqcf.a(int, sqlp)` 0x938f14): bấm lên đặt `sqcf.l` = 6 (`sqmi.a()`); đầu mỗi tick vật lý `l.c()` trừ 1; đứng/chạy nhảy khi `!sqlp.t && l.b()` (`sqcf.b(sqlp)` 0x942ac0), nhảy xong `l` = 0. Nhả phím không xoá `l`, giữ phím không đặt lại. `sqcf.b()` (chém, bấm chém trên thang) xoá cả `l`. Giả lập qua đường phím thật (02/12, `captures/evidence-fix789c/r10/buf.py`, `buf2.out`): ba nhánh sớm của trạng thái chạy (nhả hướng → đứng, quay, hụt chân → rơi) cũng xoá `l`; trạng thái 7 không nhảy, nên bấm 2 tick trước tick chạm đất thì nhảy ở tick thứ hai sau chạm đất, bấm 3 tick trước thì không (`buffer_land27`, `buffer_land`). Unity: `PlatformBody.JumpBuffer` (đặt ở `KeyDown(99)`; `PressJump` = `KeyDown(99)`), `RunTick` xoá đệm và cờ lên ở ba nhánh đó (`ConsumeUp`, vòng 6).
- **So hộp** `sqno.a(o)` = `this.b(o.a, o.b, o.c, o.d)` (0x16a0528 → 0x16a0eac): rộng hay cao < 1 thì không giao; không thì giao khi `x + w > a`, `y + h > b`, `a + c > x`, `b + d > y`. Mép chạm nhau không tính. [Đo code]

**Chọn mục tiêu** [Đo code + Frida `selwatch2.out`]
- <a id="tự-chọn-mục-tiêu"></a>**Tự chọn** là `com.mh.sqlp.o()` (0x127dea0), gán `sqlp.I` ở 0x1288414 và 0x128d32c. Nó duyệt `sqjl.g`, lấy quái có `kf.y()`, với khoảng cách `max(|A − x|, |B − y|)` nhỏ nhất (A, B = `d_()`, `l()` của `sqfk`, tức góc trên-trái hộp quái; `Math.abs` ở 0x12874f8, 0x1287808, `Math.max` ở 0x1287974), trong khung `x ± 80`, `y ± 30` quanh hitbox của mình (`m.a ∓ 0x50` ở 0x12821d4/0x12821d8, `m.b ± 0x1e` ở 0x1282094/0x12821e8; m.a đọc ở 0x12818c0, m.b ở 0x1281d54).
  Bộ đếm `sqla.f` (xác minh lần 3, 02/12): `sqla.l()` 0x10ebd84 tăng f mỗi bước logic trong vòng của `sqla.render` (gọi ở 0x10e5748) trên mọi
  màn, trước `z.j_()`, về 0 khi ≥ 10001, không bao giờ đặt lại. Số bước mỗi khung là `sqes.a` (0,04 s, dt kẹp 0,25, tối đa 2). Unity (lần 4,
  [checklist 01](../checklist/01-map.md#sửa-sau-xác-minh-lần-4)): `GameTicker.Main` giữ một `FrameTicks` như `sqes`; mỗi bước gọi
  `MapAttack.AdvanceFrame()` rồi pha `TickPhase.Step`, nơi nhân vật bước (`MapView.StepHero`), nên bộ đếm và bước nhân vật cùng nhịp
  trên mọi màn; `MapView.WorldTick` không tăng nó.
- Frida: đứng yên ở m = (2690, 432), một con Heo Mọi (B = 419) đi qua lại 6 đơn vị mỗi tick. Cả 4 lượt đều cho cùng một kết quả: được chọn khi A − m.a xuống 54 (chưa ở 60), bị bỏ khi A − m.a lên 102 (còn giữ ở 96). Chọn và bỏ có độ trễ khác nhau; `sqir.G()` (0xfb637c) không được gọi lần nào trong lúc đó. **Giả lập `sqlp.o()` (checklist 01 #93, `lpo.py`, `lpo_keep.py`)**: chọn khi `|A − m.a| ≤ 80` và `|B − m.b| ≤ 30` (tính cả mép), mục tiêu đang chọn giữ theo cùng khung đó, ra khỏi khung thì xoá `sqlp.I` rồi tìm lại; không có ngưỡng bỏ riêng. Unity theo giả lập (`MapAttack.AutoSelect`, `InSelectBox`). Số Frida 54/102 ở trên chưa giải thích được bằng khung ±80 (có thể `o()` không chạy mỗi tick); chưa đọc ai gọi `sqlp.o()` và bao lâu một lần.
- **Nhịp và bỏ chọn tay** (verify 01-93, giả lập `v0105/c01/t93.py`, `sqcf.a` 0x938f14): `sqlp.o()` chỉ chạy khi bộ đếm tick logic `sqla.f % 4 == 0` (0x127e0e4, `b.ne` → thoát). Cờ chọn tay `sqlp.K` (đặt khi bấm đổi mục tiêu) bị xoá khi bấm phím hướng (96–99, 149–156; 0x93a7ac–0x93a884) hoặc khi mục tiêu ra khỏi khung màn `[|cam| + 10, |cam| + view − 10]` (0x127e318–0x1281484); xoá xong thì tự chọn chạy như thường. Remake: `MapView.SelectTick` gọi đầu `WorldTick` (`Body.BeforeStep`, trước quái và vật lý nhân vật, như `hero.g()` 0xf20ba0 → `sqlp.o()` đứng trước `hero.a_()` 0xf28cc4 và `sqcf.a` 0xf293ec trong `sqir.e_`) theo bộ đếm chung `MapAttack.Frame` (`MapAttack.SelectTick`, `AttackSpec.SelectEvery` = 4; xem đoạn ngay dưới); `MapView.KeyPressed(mã)` khi `WorldScreen.LatchInput` thấy phím hướng mới (bit mới trong `StickSectors.Keys`, đổi sang mã phím bằng `MapAttack.KeyCode`); kiểm khung bằng `MapAttack.OnScreen` (dùng chung với đổi mục tiêu) trên đúng điểm mà đổi mục tiêu dùng cho từng loại. Tự chọn của remake chỉ xét quái nên khi bỏ chọn tay, NPC / người chơi / đồ rơi đang chọn cũng bị bỏ.
- Khi được chọn: dấu `iconfocus` trên nhãn quái (`sqkf.a_(g, x, y)` 0x104e4a0 so `sqlp.I.equals(this)` rồi vẽ `sqh.q` bằng `com.mh.q.sqj.b(sql, sqc, x, y, neo)`), và thẻ góc trên-trái. Chữ của thẻ là `sqlp.L`, dựng trong `sqlp.j()` (0x1279d7c): quái thì `kh.b + " lv" + kh.d` (tên + " lv" + cấp, ví dụ "Gà Điên lv1"); NPC thì tên (`sqjn.b`); người chơi thì `cc.b + " lv" + cc.M + ": " + máu/máu tối đa`.
- Thẻ góc trên-trái (Frida `combo1.out`, chọn Heo Mọi): chữ "Heo Mọi lv7" vẽ bằng `com.a.sqd` a11 (0x6ca8fc), phông chelthmsd14, màu ffd700, tại (22, 132) đơn vị stage, neo 8. [Đo Frida]
- **Đổi mục tiêu** (`com.g.t.sqan` 0x3699c58 → `sqjl.d().i()` = `sqlp.i()` 0x126dcb8). Mỗi lần bấm, nó xoá `sqlp.y` rồi thêm theo thứ tự: người chơi khác (`sqjl.d`, toạ độ A, B, bỏ chính mình), NPC (`sqjl.f`, chỉ `sqjn.a == 2`, toạ độ `sqjn.d`, `sqjn.e`), quái (`sqjl.g`, `kf.y()`, toạ độ A, B), đồ rơi (`sqjl.i`, `sqhj` qua `sqhj.a(sqhj)`). Chỉ món nằm trong khung `[|sqt.a| + 10, |sqt.a| + sqfr.e − 10] × [|sqt.b| + 10, |sqt.b| + sqfr.f − 10]` (so ≤ hai đầu) mới được thêm. `sqt.a, sqt.b` là toạ độ camera mang dấu âm, `sqfr.e, f` là cỡ stage: Frida `combo1.out` đọc `sqt = (−2117, −182)`, `sqfr = (1068, 500)` khi m = (2651, 432), tức camera giữa nhân vật. Toạ độ NPC `sqjn.d, e` = góc trên-trái hộp 64 × 48 của `s2c/11` nhân 1,5, làm tròn lên. Đọc được 7 NPC M1, ví dụ Hương Lão Trần Bá (480, 840), Vệ Binh Lê Dũng (1727, 984); cổng có `sqjn.a = 0`. Món đang chọn (so bằng `equals`) quyết định chỉ số; lấy món kế tiếp, quá cuối thì về 0 (cmp ở 0x1276830), rồi `sqlp.a(Object)` (0x1276f90) chọn nó. Danh sách rỗng thì bỏ chọn hết (`sqlp.p/q/r`, `K = false`).
- <a id="đổi-mục-tiêu-người-chơi"></a>**Người chơi trong danh sách đổi mục tiêu** (trace `sqlp.i()` 30/11): toạ độ là `sqfk.A`, `B` của `sqlp` người đó (0x126f130…0x126f694, bốn phép so `b.gt` nên tính cả mép). `sqlp.a_(x, y)` (0x125c7f8; giả lập) đặt `m.a = x`, `m.b = y`, `A = m.a`, `B = m.b + m.d − D`, với `D = sqci.n()` của hình đứng (`sqlp.b(sqcc)` 0x122f2b8) và `ai = m.d − D` = −33 (`PhysicsSpec.HeadAi`). Vậy điểm của người chơi = (mép trái hitbox, chân − 81). Thẻ khi chọn người chơi (`sqlp.j()` 0x1279d7c): `tên + " lv" + cấp + ": " + sqte.a(máu, ".") + "/" + sqte.a(máuMax, ".")` (0x127d050, 0x127d964); `sqte.a(long, String)` (0x1961998, giả lập) nhóm 3 chữ số bằng dấu chấm: 999 → "999", 1000 → "1.000", 1234567 → "1.234.567"; mọi số < 1000, kể cả số âm, trả `String.valueOf` (−1000 → "-1000"). `máu`, `máuMax` là `sqcc.t`, `sqcc.s` (byte 37, 41 của `s2c/1167`). Đồ rơi (`sqjl.i`) đứng cuối danh sách; remake chưa có đồ rơi trên bản đồ.

**Vào trận** (game 1.1.1, [05-battle](05-battle.md#c2s-15)) [Đo 1.1.1 + code 1.1.2]
- Quái chạm hộp đánh → `c2s/15` (`string mobId; u8 1`), boss → `c2s/1178`. Server trả `s2c/22` sau ~2,5 s (màn VS), rồi `c2s/18` → bàn cờ.
- Trong lúc đánh, quái đứng yên: `sqkg.a` bỏ bước đi khi `kf.b()` (= `sqkf.m`) khác 0, và `sqir.e_()` đặt `kf.b(1)` ở 0xf24870 ([map-entities](../map-entities.md#quái-sqkf-sqkg)).

**Còn mở** (đã thử, chưa đọc ra)
- `sqpm.a(boolean[], int, boolean)` chọn con nào khi nhiều quái cùng chạm hộp: đã giả lập (mục [Chọn con nào](#tấn-công-nút-chém-trên-bản-đồ-game-112) ở trên), còn nguồn của hai đối số ([BD16](../measure-todo.md#bản-đồ-và-di-chuyển)); Unity lấy con đang chọn, không chạm thì con đầu mảng.
- Gốc x của khung tự chọn: code cho `m.a ± 80`, nhưng Frida đo mép phải ở `m.a + 54…60`. Mép trái và hàm bỏ chọn (bỏ ở `m.a + 96…102`) chưa đọc được. `sqlp.o()` là mã phẳng hoá dài 80 KB, giá trị đi qua ô nhớ trên stack, chưa lần ra phép so cuối. Unity dùng số đo cho mép phải, lấy đối xứng cho mép trái.
- Chỗ và nhịp nhấp nhô của dấu `iconfocus` trên nhãn quái, và dấu ▼ đứng trước chữ của thẻ góc trên-trái. Đã thử: hook mọi lệnh vẽ ảnh `com.mh.q.sqj` (a12, a13, b20, b21: `focus2.out`). Không có lệnh nào đi theo nhãn quái đang di chuyển, nên dấu được vẽ bằng hàm khác. Lọc theo địa chỉ gọi không dùng được: lệnh gọi giữa các hàm native đi qua cầu JNI của ART (địa chỉ trả về nằm trong libart). Unity vẽ dấu đứng yên, giữa ngang nhãn (theo ảnh `s11.png`).
- Chém trên không, lúc chạm đất và trên thang: đã đọc bằng giả lập (xem [Đệm chém](#chém-đệm)); chưa thử trên máy.
- Thứ tự quái đi / nhân vật trong một tick: game cho quái đi trước nhân vật trong cùng tick; Unity cho quái đi bằng bộ đếm riêng (`MapEntities.Update`, pha `Mobs` sau pha `Hero`). Lệch nhiều nhất 1 tick vị trí quái lúc thử hộp đánh. Cần: chạy bước quái trong `PlatformBody` trước vật lý.
- Thẻ / dấu khi chọn người chơi khác (game có vẽ gì trên đầu người đó không): chưa đọc `sqlp.a_(sql, II)` của người khác so `sqlp.G`.
- Người khác có làm mượt bằng `sqlp.ad` không: `sqlp.a(long)` có chạy cho người khác mỗi tick không chưa đọc (vị trí của họ đi qua `sqmu`, nội suy theo thời gian). Unity chưa làm mượt người khác.
- Đồ rơi trong danh sách đổi mục tiêu: remake chưa có đồ rơi trên bản đồ.
- Cách game bỏ mục tiêu đã chọn bằng nút đổi mục tiêu: chưa đo. Unity giữ nó tới lần bấm sau.

**Unity** (`games/`)
- `GameAction.Attack` (nút kiếm, phím J) → `WorldScreen` → `MapView.Attack()` → `PlatformBody.StartAttack()`: đứng/chạy thì chém ngay (trạng thái 4, đứng yên 9 tick); trên không, chạm đất, đang chém thì đặt `AttackBuffer` = 6 (`PhysicsSpec.Buffer.AttackTicks`), trên thang thì xoá đệm. `PlatformBody.Step`: phần hình (`LadderAnim`, `AttackAnim` như `sqlp.a_`) rồi đệm (`BufferedAttack`) rồi vật lý. Chém hay bấm trên thang gọi `PlatformBody.ClearKeys` (như `sqcf.b()`: 4 cờ và hai đệm về 0); `KeyFeed` vẫn nhớ bit đang giữ và cần chỉ gửi bit đổi, nên hướng đang giữ không còn tác dụng tới khi đổi cung (vòng 6, thay `KeysCleared` / `WorldScreen.ClearHeldKeys`). Hộp đánh đặt lúc chém bắt đầu; `MapView.HeroStepped` (sau mỗi tick) gọi `MapAttack.Target`, nên lần bấm được thử ở tick kế tiếp. Trúng thì `MapView.FightStarted`: quái dừng (tốc độ 0), toast "Vào trận" 2 s rồi quái đi tiếp. Chỗ nối server: `WorldScreen.OnFight` (gửi `c2s/15` rồi chờ `s2c/22`).
- Tự chọn `MapAttack.AutoSelect` (quái gần nhất theo `max(|dx|, |dy|)`). Nút đổi mục tiêu `MapAttack.NextTarget`: người chơi khác (thứ tự vào khu, `PlayerRoster` bọc nguồn người chơi, điểm `MapAttack.PlayerSwitchPoint`, thẻ `MapPlayer.PlayerLabel`), rồi NPC, rồi quái, khung camera thu vào 10, toạ độ NPC `MapAttack.NpcSwitchPoint`; chọn NPC thì hiện ảnh chọn trên đầu NPC. Thẻ góc trên-trái `WorldHud.ShowTarget` (chữ `MapView.TargetLabel`).
- Mock: `mock.sh OUT attack:0,attack:2,attack:4,attack:6,attack:8,attack-target`; đi lại `move:<khung 1/60 s>:<phím r l u d j>[:<bản đồ>]` (danh sách `UiMock.MoveScreens`, ví dụ `move:24:rj` chạy + nhảy, `move:30:u:M1+x=240+y=672+gender=1+wing=130000` bay lên). Kiểm thử: `Tests/EditMode/AttackTests.cs`, `Tests/EditMode/MapReviewFixTests.cs`.

## Đầu hàng

Nút "Đầu hàng" → "Bạn muốn thoát khỏi trận đấu" → OK. Client gửi **c2s/11** (map, khu đang đứng, số thứ tự map: [c2s/11](#c2s-11)) rồi **c2s/40** (`string battleUuid`) trong cùng một lúc, nhận s2c/11, **s2c/1256** "Rời trận, mất N kinh nghiệm" (A1 31/10: cấp 15 mất 25, cấp 16 mất 27), s2c/10, s2c/1214, sau đó gửi c2s/43 khoảng 0,6 s sau s2c/1214 (game 1.1.1). Không có opcode đầu hàng riêng. [Đo 4 lần ở B2, lại ở game 1.1.1] Bot TS và app làm theo từ 22/11 ([05-battle](05-battle.md#sau-trận)).

c2s/40 được dựng trong `sqlq.s77`, gọi từ luồng `com.mh.sqln.run1`, do nút OK của `com.g.c.sqaj.a5` kích hoạt.

## Thông báo boss (s2c/45)

Không phải quái thường, ghi lại để tham khảo. s2c/45 là `string text`. Lúc 16:54:57 server đẩy 15 gói cùng lúc, mỗi gói `"BOSS <tên> đang ở <map>: khu 0, 1, …, 9"`: [Đo]

Thủ Lĩnh Sơn Tặc (Làng Thanh Khê), Hào Trưởng phía Bắc và Hào Trưởng phía Nam (Trại Vân Sơn), Tướng Xích Vũ (Hồng Giang), Tướng Thiết Hổ (Cửu Phong), Tướng Hùng Liệt (Lạc Cốc), Tướng Thiết Kích (Bạch Nham), Tướng Trấn Vũ (Phong Nguyên), Tướng Vũ Kình (Tiên Cốc), Tướng Nham Hổ (Tam Khê), Đàm Xuyên (Huyền Hồ), Thạch Khôi (Nguyệt Đàm), Lôi Tướng (Tân Trạch), Nguyễn Bá Dực (Lam Lĩnh), Vệ Xích (Cổ Phong).

## Thu lại

Giống [05-battle](05-battle.md#thu-lại), thêm hai hook:

1. `Interceptor.attach` vào các export `com_mh_sqlq_*__ngen_native_{a67,b119,a63,e66,s77}E`, lấy `Thread.backtrace(ctx, Backtracer.FUZZY)` và `DebugSymbol.fromAddress`. Tham số String đọc bằng `GetStringUTFChars` (JNI 169).
2. Tại `sqhz.a17`, đọc field bằng reflection qua JNI thô:
   - `Class.getDeclaredFields`, `Field.getName/getType/getModifiers`, rồi `GetFieldID/Get*Field`;
   - `PushLocalFrame/PopLocalFrame` để không tràn local ref;
   - `NewGlobalRef` cho object cần giữ qua nhiều frame.
