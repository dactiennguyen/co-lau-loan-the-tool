# Bảo thạch, đục lỗ, đập sao: kế hoạch (25/12/2026)

Trạng thái: **đang chốt luật, chưa làm code**. Nguồn: poster của bản cũ (thương hiệu Anh Hùng Loạn Thế) chủ game gửi
25/12, và câu trả lời của chủ game cùng ngày. Tiền trong game ghi là **Kim**. Mọi con số (cấp tối đa, chỉ số, phí, số búa,
Bụi Sao, tỉ lệ rơi) sửa được ở trang quản trị, không phải sửa code. Chỗ ghi **[đề xuất]** là bản này tự đặt, chủ game sửa
được trước khi làm. Chỗ ghi **[chờ Ax/Bx]** đợi câu trả lời ở mục 4.

## 1. Tóm tắt

Thêm 5 việc cho trang bị, làm **một đợt** (chủ game chốt, không chia hai đợt):

| Việc | Nói gọn |
|---|---|
| Đục lỗ | mở tối đa 6 lỗ trên món, lỗ 1–5 dùng Búa Đục Lỗ, lỗ 6 dùng Búa Đục Lỗ Đặc Biệt, luôn thành công |
| Khảm / Tháo | gắn bảo thạch vào lỗ trống; tháo ra tốn Kim theo cấp đá |
| Chế Tạo Bảo Thạch | Huyết Thạch + Kim Thạch ra 1 bảo thạch ngẫu nhiên trong 10 loại, luôn thành công |
| Dung hợp | 2–4 viên cùng loại, cùng cấp ra 1 viên cấp trên |
| Nâng sao | tối đa 10 sao, mỗi sao tăng % toàn bộ chỉ số của món, luôn thành công |

Áp dụng cho 6 ô trang bị (nón, áo, giày, vũ khí, nhẫn, dây chuyền) và **cánh**. Không áp dụng cho thú cưng, cải trang.

## 2. Poster gốc nói gì

- **Đục lỗ:** tối đa 6 lỗ. Lỗ 1–5 dùng Búa Đục Lỗ, lỗ 6 dùng Búa Đục Lỗ Siêu Cấp (100%).
- **Khảm bảo thạch:** tối đa 6 viên, không trùng loại, món nào cũng khảm được mọi loại đá; "nâng cấp tại chỗ, trả đá cấp thấp"; tháo đá tốn 1 Kim mỗi lần.
  10 loại: Cường Lực, Thân Pháp, Nội Lực, Thể Lực, Tấn Công, Phòng Thủ, Sinh lực, Chí Mạng, Né Tránh, Chính Xác.
- **Dung hợp:** 4 viên 100%, 3 viên 75%, 2 viên 50%; thất bại tiêu hao nguyên liệu.
- **Đập sao:** tối đa 10 sao, mỗi sao +1%, đủ 10 sao thêm 10%; dùng Đá Tăng Sao, sao càng cao càng tốn nhiều.
- **Lò luyện đá:** cấp 1 = 1 Huyết Thạch + 1 Kim Thạch, cấp 2 = 4 + 4, cấp 3 = 16 + 16.
- **Chuyển hoá:** giữ nguyên lỗ, đá, sao.
- **Nguồn nguyên liệu:** mua ở Shop, săn quái ở bản đồ Luyện Ngục; đồ quái rơi có thể khoá hoặc không khoá.

Chỗ chủ game đổi so với poster: tháo đá tốn Kim theo cấp (không phải 1 Kim mỗi lần); không có "nâng cấp tại chỗ"; dung
hợp thất bại còn lại 1 viên; 10 sao chỉ tổng 10% (chờ A2); lỗ 1–5 cũng 100%; Lò luyện đá đổi tên.

## 3. Luật đã chốt (25/12)

### 3.1 Bảo thạch

| Mục | Luật |
|---|---|
| Loại | 10 loại như poster. Mã chỉ số đã có hết trong code: `Stat::Power/Agility/Inner/Vitality/Attack/Defense/Hp/Crit/Evasion/Accuracy` |
| Cấp | **6 cấp**, admin nâng cấp tối đa lên sau được |
| Chỉ số | **cộng thẳng**, cấp càng cao cộng càng nhiều; bảng loại × cấp sửa ở admin. Cùng một số cho mọi bậc đồ [đề xuất, vì chủ game nói "cộng thẳng"] |
| Khoá | đá không khoá khảm vào món khoá thì thành khoá, tháo ra vẫn khoá |
| Giao dịch | chỉ đá **không khoá** mới bán Chợ trời, giao dịch, gửi thư được |

### 3.2 Chế Tạo Bảo Thạch (tên cũ trên poster: Lò luyện đá)

| Mục | Luật |
|---|---|
| Tên | **Chế Tạo Bảo Thạch** (tránh nhầm với "Luyện đá" đá nâng cấp đã có ở Pháp sư) |
| Nguyên liệu | Huyết Thạch (vật phẩm 10) + Kim Thạch (vật phẩm 9), số lượng theo cấp: cấp 1 = 1 + 1, cấp 2 = 4 + 4, cấp 3 = 16 + 16. Cấp 4–6 [chờ B1] |
| Kết quả | 1 viên ngẫu nhiên trong 10 loại, **luôn thành công**. Tỉ lệ từng loại [chờ B1] |
| Phí | tốn Xu, cấp càng cao càng nhiều (số [đề xuất], admin sửa) |
| Khoá | mọi nguyên liệu không khoá thì ra đá không khoá; có một nguyên liệu khoá thì ra đá khoá |

### 3.3 Đục lỗ

| Mục | Luật |
|---|---|
| Số lỗ | tối đa 6 |
| Lỗ 1–5 | **100%**, mỗi lỗ cần một số Búa Đục Lỗ nhất định (số [đề xuất], admin sửa) |
| Lỗ 6 | cần **Búa Đục Lỗ Đặc Biệt**, 100% (số búa [đề xuất]) |
| Phí | tốn Xu, lỗ càng cao càng nhiều |
| Nguồn búa | đánh quái, Mốc nạp, Shop Kim. Búa Đặc Biệt có rơi từ quái không [chờ A4] |
| Khoá | đục lỗ xong món bị khoá (giống cường hoá) |

### 3.4 Khảm và tháo

| Mục | Luật |
|---|---|
| Khảm | vào lỗ trống; món đã khảm đầy lỗ thì hiện thông báo "không thể khảm thêm" |
| Trùng loại | không cho 2 viên cùng loại trên một món (theo poster) [chờ B2] |
| Gộp đá | chỉ gộp (dung hợp) khi đá nằm trong hành trang; **không** nâng cấp đá ngay trên món |
| Thay đá | phải tháo viên cũ ra trước rồi mới khảm viên khác |
| Phí khảm | [chờ B2] |
| Phí tháo | **Kim = cấp đá** mỗi viên: cấp 1 = 1 Kim, cấp 2 = 2 Kim … cấp 6 = 6 Kim. Ví dụ: tháo 6 viên cấp 6 = 36 Kim |
| Đá tháo ra | giữ nguyên loại, cấp, về hành trang; đá thành khoá (xem 3.1). Hành trang đầy thì không cho tháo [đề xuất] |
| Khoá món | khảm xong món bị khoá |

### 3.5 Dung hợp

| Mục | Luật |
|---|---|
| Nguyên liệu | 2, 3 hoặc 4 viên **cùng loại, cùng cấp** |
| Tỉ lệ | 4 viên 100%, 3 viên 75%, 2 viên 50% |
| Thất bại | mất nguyên liệu, **còn lại 1 viên cùng cấp** |
| Phí | **không tốn gì** |
| Khoá | có viên khoá lẫn không khoá thì ra viên khoá; chỉ khi mọi viên đều không khoá mới ra viên không khoá. Viên còn lại khi thất bại theo cùng luật [đề xuất] |
| Trần | đá cấp tối đa không dung hợp tiếp được |

### 3.6 Nâng sao

| Mục | Luật |
|---|---|
| Số sao | tối đa 10 |
| Hiệu quả | đủ 10 sao = tổng **+10%** toàn bộ chỉ số trên món đó, tính cả bảo thạch, cường hoá… [chờ A2: 1% mỗi sao, có thưởng thêm ở sao 10 không, "…" gồm những gì] |
| Phí | mỗi sao tốn một số **Bụi Sao** và Xu nhất định (admin sửa) |
| Tỉ lệ | **100%**, nên không rớt sao, không cần bùa giữ sao |
| Nguồn Bụi Sao | đánh quái, sự kiện, mua ở shop [chờ B3: Shop Kim hay cửa hàng Xu; B10: tên Bụi Sao hay Đá Tăng Sao] |
| Khoá | nâng sao xong món bị khoá |

### 3.7 Áp dụng cho đồ nào

- 6 ô trang bị + cánh.
- Chủ game viết "Trang bị sao cũng có thể đục lỗ và nâng sao"; bản này hiểu là "trang bị **nào** cũng được", không giới
  hạn cấp đồ [chờ A3].

### 3.8 Chuyển hoá

| Mục | Luật |
|---|---|
| Cách làm | giống chuyển hoá cường hoá đang có: lỗ, đá, sao đi sang món đích, món nguồn mất hết [chờ A5] |
| Món đích | đã đục lỗ hoặc đã nâng sao thì **không cho chuyển** |
| Vật phẩm | dùng **bùa chuyển hoá đang dùng cho cường hoá** |
| Luật cũ giữ nguyên | cùng loại món, món đích cùng cấp hoặc cao hơn, món đích +0, món đích bị khoá sau khi chuyển |

### 3.9 Chợ trời, giao dịch, thư

Giống cường hoá: sau khi đục lỗ, khảm hoặc nâng sao, món bị khoá, không giao dịch được. Chỉ bảo thạch không khoá giao dịch
được.

### 3.10 Đi theo đồ, người khác xem được

| Mục | Luật |
|---|---|
| Đi theo đồ | lỗ, đá đã khảm và sao nằm trên món đồ (như +N), không nằm trên ô trang bị. Tháo ra, cất kho, mặc lại vẫn còn; thay món mới thì món mới 0 lỗ, 0 sao. Chỉ chuyển hoá mới mang sang món khác (mục 3.8) |
| Người khác xem được | **bắt buộc** (chủ game chốt 25/12). Bấm "Xem thông tin" một người chơi, chạm món đang mặc thì thấy hàng sao, "Bảo thạch: n/lỗ" và từng viên đá (loại, cấp), như bảng chi tiết món của chính mình; ô đồ có ngôi sao + số sao ở góc. Chỉ số đá và % sao đã cộng sẵn vào phần đồ cộng của người đó |

### 3.11 Vật phẩm mới cần thêm

| Vật phẩm | Ghi chú |
|---|---|
| Bảo thạch × 10 loại | cấp lưu trong vật phẩm, không làm mỗi cấp một vật phẩm (mục 5) |
| Búa Đục Lỗ | quái rơi, Mốc nạp, Shop Kim |
| Búa Đục Lỗ Đặc Biệt | Shop Kim, có thể cả quái và Mốc nạp [chờ A4] |
| Bụi Sao | quái rơi, sự kiện, shop |

Huyết Thạch và Kim Thạch đã có (vật phẩm 10 và 9, chồng tối đa 999).

## 4. Cần hỏi lại chủ game

Bản để chủ game điền nằm ở `scratchpad/cau-hoi-bao-thach.txt` (không đưa lên git).

### A. Xác nhận cách hiểu

| # | Câu hỏi |
|---|---|
| A1 | Câu 4c + câu 9 cộng lại: món nào đã đục lỗ hay khảm đá đều khoá, nên **mọi** viên đá đã khảm một lần thì tháo ra cũng khoá, không bán, không giao dịch được nữa. Đúng ý không? |
| A2 | 10 sao tổng 10%, tức mỗi sao 1%, sao 10 **không** thêm 10% như poster? "Tính cả bảo thạch, cường hoá,…" gồm: chỉ số gốc + phần +N + bảo thạch + các dòng của món (dòng cánh, dòng đồ); Kích hệ (thưởng theo bộ) không tính. Đúng không? |
| A3 | "Trang bị sao cũng có thể…" là "trang bị nào cũng có thể": đồ cấp 1 cũng đục lỗ, nâng sao được, không giới hạn cấp? |
| A4 | Lỗ 6 "phải mua" Búa Đặc Biệt, nhưng câu 3c nói búa có ở quái và Mốc nạp. Búa Đặc Biệt chỉ bán Shop Kim, hay cũng rơi từ quái và có trong Mốc nạp? |
| A5 | Một lần chuyển hoá đưa hết +N, lỗ, đá, sao sang món đích, món nguồn mất hết. a) Món nguồn +0 nhưng có lỗ/đá/sao có chuyển được không (hiện nay món nguồn +0 không chuyển được)? b) Giới hạn +N của bùa chuyển hoá (ví dụ bùa chỉ tới +10) chỉ xét +N, còn lỗ/đá/sao chuyển không giới hạn? |

### B. Còn thiếu (để trống thì bản kế hoạch đề xuất số, admin sửa được)

| # | Câu hỏi |
|---|---|
| B1 | Chế tạo thẳng tới cấp mấy? Cấp 4–6 cũng chế ở lò (64, 256, 1024 viên mỗi loại) hay chỉ lên bằng Dung hợp? 10 loại ra tỉ lệ đều nhau? |
| B2 | Khảm có tốn gì không (miễn phí / Xu)? Khảm viên trùng loại với viên đã có thì báo "không khảm được"? |
| B3 | Bụi Sao "mua shop" là Shop Kim hay cửa hàng Xu? |
| B4 | Búa, Bụi Sao, bảo thạch lấy từ Shop Kim, Mốc nạp, quái rơi: khoá hay không khoá? Poster nói quái rơi có cả khoá và không khoá. |
| B5 | Quái nào rơi búa, Bụi Sao, Huyết/Kim Thạch? Poster nói quái bản đồ Luyện Ngục. Chỉ Luyện Ngục, hay cả map thường? Đề xuất: admin đặt tỉ lệ, mặc định tắt. |
| B6 | Làm ở đâu: tất cả trong Pháp sư (Đục lỗ, Khảm, Tháo, Chế tạo, Dung hợp, Nâng sao), hay Dung hợp bấm thẳng trong hành trang? |
| B7 | Bán NPC, vứt, hay dùng món đang có đá làm nguyên liệu: chặn bắt tháo đá trước, hay cho làm và đá mất theo (có cảnh báo)? |
| B8 | Tách đá, Tẩy cánh, Đổi hệ trên món có lỗ/đá/sao: giữ nguyên lỗ, đá, sao? |
| B9 | Icon: 10 icon, cấp hiện bằng số hoặc màu viền (admin nâng cấp 7 không cần vẽ thêm), hay vẽ riêng từng cấp (60 icon)? Thêm icon Búa Đục Lỗ, Búa Đặc Biệt, Bụi Sao. |
| B10 | Vật phẩm nâng sao tên Bụi Sao (chủ game trả lời) hay Đá Tăng Sao (poster)? |

## 5. Ảnh hưởng tới code hiện tại

Đã so với code ngày 25/12:

| Chỗ | Hiện nay | Cần làm |
|---|---|---|
| Bản ghi món đồ `BagItem` ([model/mod.rs](../../game-server/crates/core/src/model/mod.rs)) | slot, item_id, qty, durability, locked, plus, element, quality, roll (u64), term; không có mã riêng từng món | thêm số lỗ, 6 ô đá (loại + cấp), số sao. Không nhét được vào `roll`: thấp 32 bit là hạt chỉ số, cao 32 bit là phiên bản bảng (cánh, cải trang), thú cưng dùng cho Khai Linh; 6 đá × 10 loại × cấp cần hơn 25 bit còn trống |
| Cơ sở dữ liệu | cột món đồ có trong 8 bảng: bag_items, equipment, mail_items, market_listings, sent_mail_items, stash_items, item_log, action_log | migration thêm cột ở cả 8 bảng; khoảng 93 chỗ viết `BagItem {` phải thêm trường |
| Đá ở dạng vật phẩm | `same_stack` ([items/mod.rs](../../game-server/crates/core/src/items/mod.rs)) xếp chồng theo mã, khoá, `plus`, hệ, phẩm chất, hạn | **[đề xuất]** mỗi loại đá 1 mã vật phẩm, cấp đá lưu ở `plus`: chồng đúng theo cùng loại, cùng cấp, cùng khoá; admin nâng cấp tối đa không cần thêm vật phẩm |
| Chỉ số | gói gửi về app là các dòng đã tính sẵn `(mã, tổng)` (BagRow, `packets/character.rs`); `gear::lines` có khoảng 26 chỗ gọi | cộng đá và % sao ở server, app chỉ hiện số |
| Gói tin | app chưa có chỗ hiện lỗ, đá, sao | thêm trường vào bản ghi món đồ trong gói tin: **phải ra app mới**, server và app lên cùng lúc |
| Hỏi giá bảo thạch | gói hỏi giá của 5 việc bảo thạch chưa có (app đang để opcode −1, không gửi). App đếm lần hỏi đang chờ để bỏ trả lời của lựa chọn cũ (đổi cấp, đổi viên trước khi giá về); đóng rồi mở lại cửa sổ thì không đếm được | **[đề xuất]** gói hỏi giá mang số thứ tự lần hỏi, SmithQuote trả lại đúng số đó; app chỉ nhận trả lời của lần hỏi mới nhất |
| Xem thông tin người khác | gói PlayerInfo (S2C 230, `SocialMessages.PlayerInfo` ở app) gửi đồ đang mặc, độ bền, Kích hệ, danh vọng; không có lỗ, đá, sao | thêm đuôi `u8 n, n × {u8 ô, u8 số lỗ, u8 số sao, u8 m, m × {u8 lỗ, u8 loại, u8 cấp, u8 khoá}}` vào PlayerInfo, đồ đang mặc và hành trang, tăng số giao thức. App đọc đuôi vào món đồ; cửa sổ Xem thông tin dùng chung bảng chi tiết món nên tự hiện (mục 3.10) |
| Khoá khi cường hoá | Nâng cấp thành công đặt `locked = true` ([smith/mod.rs](../../game-server/crates/core/src/smith/mod.rs), hàm `upgrade`) | đục lỗ, khảm, nâng sao làm giống vậy |
| Chuyển hoá | `plan_transmute`: nguồn phải +N > 0, đích +0, cùng loại, đích cùng cấp hoặc cao hơn, bùa có trần +N (`ItemDef.transmute`); chỉ chuyển `plus`. Cánh chuyển được, thú cưng bị từ chối (`SMITH_REFUSES`) | chuyển thêm lỗ, đá, sao; chặn món đích đã có lỗ hoặc sao; điều kiện món nguồn [chờ A5] |
| Luyện đá đang có | Pháp sư ghép đá nâng cấp theo luật 4^(T−1), cùng tỉ lệ 100/75/50%, thất bại trả 1 viên cấp cao nhất | Dung hợp bảo thạch dùng lại được luật tỉ lệ; khác ở chỗ chỉ cùng loại, cùng cấp |
| Admin | — | bảng chỉ số đá, công thức chế tạo, phí đục lỗ, số búa, phí tháo, Bụi Sao + Xu mỗi sao, tỉ lệ rơi |

## 6. Việc tiếp theo

1. Chủ game trả lời mục 4.
2. Viết bản kế hoạch chi tiết (số đề xuất cho từng bảng, màn hình Pháp sư, gói tin, migration), chủ game duyệt.
3. Vẽ icon vật phẩm mới (skill icon-art) sau khi chốt B9.
4. Làm server + admin + app trong một đợt, kiểm đủ test rồi mới hỏi commit.
