# Bảo thạch, đục lỗ, đập sao: kế hoạch (25/12/2026)

Trạng thái: **luật đã chốt hết (25/12), đang viết kế hoạch chi tiết, chưa làm code server**. Nguồn: poster của bản cũ
(thương hiệu Anh Hùng Loạn Thế) chủ game gửi 25/12, và hai lượt trả lời của chủ game cùng ngày. Tiền trong game ghi là
**Kim**. Mọi con số và công tắc (cấp tối đa, chỉ số, phí, số búa, Đá Tăng Sao, nguồn, khoá theo nguồn, tỉ lệ rơi, cho khảm
trùng loại) nằm trong **cấu hình ở trang quản trị**, không phải sửa code. Chỗ ghi **[đề xuất]** là số mặc định bản này tự
đặt; chủ game sửa ở admin lúc nào cũng được. Kế hoạch làm (số mặc định, gói tin, migration, admin) ở
[bao-thach-impl.md](bao-thach-impl.md).

## 1. Tóm tắt

Thêm 5 việc cho trang bị, làm **một đợt** (chủ game chốt, không chia hai đợt):

| Việc | Nói gọn |
|---|---|
| Đục lỗ | mở tối đa 6 lỗ trên món, lỗ 1–5 dùng Búa Đục Lỗ, lỗ 6 dùng Búa Đục Lỗ Đặc Biệt, luôn thành công |
| Khảm / Tháo | gắn bảo thạch vào lỗ trống, tốn Xu theo cấp đá; tháo ra tốn Kim theo cấp đá |
| Chế Tạo Bảo Thạch | Huyết Thạch + Kim Thạch ra 1 bảo thạch cấp 1–6 ngẫu nhiên trong 10 loại, luôn thành công |
| Dung hợp | 2–4 viên cùng loại, cùng cấp ra 1 viên cấp trên |
| Nâng sao | tối đa 10 sao, mỗi sao +1% toàn bộ chỉ số của món, dùng Đá Tăng Sao, luôn thành công |

Áp dụng cho 6 ô trang bị (nón, áo, giày, vũ khí, nhẫn, dây chuyền) và **cánh**, mọi cấp đồ. Không áp dụng cho thú cưng,
cải trang. Mọi thao tác làm ở **Pháp sư**.

## 2. Poster gốc nói gì

- **Đục lỗ:** tối đa 6 lỗ. Lỗ 1–5 dùng Búa Đục Lỗ, lỗ 6 dùng Búa Đục Lỗ Siêu Cấp (100%).
- **Khảm bảo thạch:** tối đa 6 viên, không trùng loại, món nào cũng khảm được mọi loại đá; "nâng cấp tại chỗ, trả đá cấp thấp"; tháo đá tốn 1 Kim mỗi lần.
  10 loại: Cường Lực, Thân Pháp, Nội Lực, Thể Lực, Tấn Công, Phòng Thủ, Sinh lực, Chí Mạng, Né Tránh, Chính Xác.
- **Dung hợp:** 4 viên 100%, 3 viên 75%, 2 viên 50%; thất bại tiêu hao nguyên liệu.
- **Đập sao:** tối đa 10 sao, mỗi sao +1%, đủ 10 sao thêm 10%; dùng Đá Tăng Sao, sao càng cao càng tốn nhiều.
- **Lò luyện đá:** cấp 1 = 1 Huyết Thạch + 1 Kim Thạch, cấp 2 = 4 + 4, cấp 3 = 16 + 16.
- **Chuyển hoá:** giữ nguyên lỗ, đá, sao.
- **Nguồn nguyên liệu:** mua ở Shop, săn quái ở bản đồ Luyện Ngục; đồ quái rơi có thể khoá hoặc không khoá.

Chỗ chủ game đổi so với poster: tháo đá tốn Kim theo cấp (không phải 1 Kim mỗi lần); khảm tốn Xu; không có "nâng cấp tại
chỗ"; dung hợp thất bại còn lại 1 viên; 10 sao chỉ tổng 10%, sao 10 không thưởng thêm; lỗ 1–5 cũng 100%; **cho khảm trùng
loại** (công tắc admin); chế tạo thẳng tới cấp 6; Lò luyện đá đổi tên.

## 3. Luật đã chốt (25/12)

### 3.1 Bảo thạch

| Mục | Luật |
|---|---|
| Loại | 10 loại như poster. Mã chỉ số đã có hết trong code: `Stat::Power/Agility/Inner/Vitality/Attack/Defense/Hp/Crit/Evasion/Accuracy` |
| Cấp | **6 cấp**, admin nâng cấp tối đa lên sau được |
| Chỉ số | **cộng thẳng**, cấp càng cao cộng càng nhiều; bảng loại × cấp sửa ở admin. Cùng một số cho mọi bậc đồ [đề xuất, vì chủ game nói "cộng thẳng"] |
| Khoá | đá đã khảm một lần thì tháo ra **luôn khoá** (A1), dù trước đó là đá không khoá |
| Giao dịch | chỉ đá **không khoá** (chưa khảm lần nào) mới bán Chợ trời, giao dịch, gửi thư được |

### 3.2 Chế Tạo Bảo Thạch (tên cũ trên poster: Lò luyện đá)

| Mục | Luật |
|---|---|
| Tên | **Chế Tạo Bảo Thạch** (tránh nhầm với "Luyện đá" đá nâng cấp đã có ở Pháp sư) |
| Cấp | chế thẳng **cấp 1 đến cấp 6** ở lò (B1) |
| Nguyên liệu | Huyết Thạch (vật phẩm 10) + Kim Thạch (vật phẩm 9), mỗi loại: cấp 1 = 1, cấp 2 = 4, cấp 3 = 16, cấp 4 = 64, cấp 5 = 256, cấp 6 = 1024 (cấp 4–6 [đề xuất] theo cấp số nhân 4; bảng sửa ở admin) |
| Kết quả | 1 viên ngẫu nhiên trong 10 loại, **tỉ lệ đều nhau** (10% mỗi loại), **luôn thành công** |
| Phí | tốn Xu, cấp càng cao càng nhiều (số [đề xuất], admin sửa) |
| Khoá | mọi nguyên liệu không khoá thì ra đá không khoá; có một nguyên liệu khoá thì ra đá khoá |

### 3.3 Đục lỗ

| Mục | Luật |
|---|---|
| Số lỗ | tối đa 6 |
| Lỗ 1–5 | **100%**, mỗi lỗ cần một số Búa Đục Lỗ nhất định (số [đề xuất], admin sửa) |
| Lỗ 6 | cần **Búa Đục Lỗ Đặc Biệt**, 100% (số búa [đề xuất]) |
| Phí | tốn Xu, lỗ càng cao càng nhiều |
| Nguồn búa | Búa Đục Lỗ: đánh quái, Mốc nạp, Shop Kim. Búa Đặc Biệt: **chỉ Shop Kim** (A4); nguồn nào bật là công tắc admin, nên sau này mở thêm Mốc nạp hay quái được |
| Khoá | đục lỗ xong món bị khoá (giống cường hoá) |

### 3.4 Khảm và tháo

| Mục | Luật |
|---|---|
| Khảm | vào lỗ trống; món đã khảm đầy lỗ thì hiện thông báo "không thể khảm thêm" |
| Trùng loại | **cho khảm trùng loại** (B2), một món khảm được nhiều viên cùng loại. Công tắc admin "cho khảm trùng loại", mặc định bật; tắt thì báo "món đã có đá loại này" |
| Gộp đá | chỉ gộp (dung hợp) khi đá nằm trong hành trang; **không** nâng cấp đá ngay trên món |
| Thay đá | phải tháo viên cũ ra trước rồi mới khảm viên khác |
| Phí khảm | **Xu**, đá cấp càng cao càng tốn (B2; số [đề xuất], admin sửa) |
| Phí tháo | **Kim = cấp đá** mỗi viên: cấp 1 = 1 Kim, cấp 2 = 2 Kim … cấp 6 = 6 Kim. Ví dụ: tháo 6 viên cấp 6 = 36 Kim |
| Đá tháo ra | giữ nguyên loại, cấp, về hành trang, **luôn khoá** (A1). Hành trang đầy thì không cho tháo [đề xuất] |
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
| Hiệu quả | **mỗi sao +1%**, 10 sao tổng +10%, sao 10 **không** thưởng thêm (A2) |
| Tính trên | chỉ số gốc của món + phần +N + bảo thạch + các dòng của món (dòng cánh, dòng đồ). **Không** tính Kích hệ (thưởng theo bộ) (A2) |
| Phí | mỗi sao tốn một số **Đá Tăng Sao** và Xu nhất định, sao càng cao càng nhiều (admin sửa) |
| Tỉ lệ | **100%**, nên không rớt sao, không cần bùa giữ sao |
| Vật phẩm | tên **Đá Tăng Sao** (B10). Nguồn: đánh quái, sự kiện, **Shop Kim** (B3) |
| Khoá | nâng sao xong món bị khoá |

### 3.7 Áp dụng cho đồ nào

- 6 ô trang bị + cánh.
- **Mọi cấp đồ**, kể cả đồ cấp 1, đều đục lỗ và nâng sao được (A3).

### 3.8 Chuyển hoá

| Mục | Luật |
|---|---|
| Cách làm | giống chuyển hoá cường hoá đang có: +N, lỗ, đá, sao **đi hết** sang món đích, món nguồn mất hết |
| Món nguồn +0 | **không chuyển được** dù có lỗ, đá hay sao; app hiện hộp "Không thể chuyển" (A5a) |
| Giới hạn bùa | trần +N của bùa chuyển hoá chỉ xét phần +N; lỗ, đá, sao chuyển **không giới hạn** (A5b) |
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
| Búa Đục Lỗ Đặc Biệt | chỉ Shop Kim (A4) |
| Đá Tăng Sao | quái rơi, sự kiện, Shop Kim |

Huyết Thạch và Kim Thạch đã có (vật phẩm 10 và 9, chồng tối đa 999).

Icon (B9): **10 icon đá**, cấp hiện bằng số hoặc màu viền trên ô, admin nâng cấp tối đa không cần vẽ thêm. Vẽ thêm icon Búa
Đục Lỗ, Búa Đặc Biệt, Đá Tăng Sao (đã vẽ ở nhánh giao diện: i461–i474, kiểm lại trước khi dùng).

### 3.12 Nguồn và khoá theo nguồn

| Mục | Luật |
|---|---|
| Khoá | mỗi nguồn ra được cả khoá và không khoá (B4). Admin chọn khoá hay không khoá cho **từng nguồn**; mặc định (chốt 25/12): Shop Kim **khoá** như mọi dòng Shop Kim, Mốc nạp khoá, quái rơi khoá |
| Quái rơi | admin đặt tỉ lệ rơi búa, Đá Tăng Sao, bảo thạch theo quái hoặc bản đồ; **mặc định tắt** (B5) |

### 3.13 Thao tác khác trên món có đá

| Mục | Luật |
|---|---|
| Bán NPC, vứt, dùng làm nguyên liệu | **cho làm, đá mất theo món**, app hiện cảnh báo trước (B7) |
| Tách đá, Tẩy cánh, Đổi hệ | **giữ nguyên** lỗ, đá, sao (B8) |

## 4. Câu trả lời của chủ game (25/12, lượt 2)

| # | Câu hỏi | Chốt |
|---|---|---|
| A1 | đá tháo ra có khoá không | luôn khoá |
| A2 | 10 sao | mỗi sao 1%, tổng 10%, không thêm 10% ở sao 10; tính gốc + +N + đá + dòng món, không tính Kích hệ |
| A3 | giới hạn cấp đồ | không giới hạn, đồ cấp 1 cũng được |
| A4 | Búa Đặc Biệt | chỉ bán Shop Kim (chủ game viết "shop nạp"; nguồn là công tắc admin) |
| A5 | chuyển hoá | nguồn +0 có lỗ/đá/sao: không chuyển, báo "Không thể chuyển"; lỗ, đá, sao chuyển không giới hạn theo trần bùa |
| B1 | chế tạo | thẳng cấp 1–6 ở lò, 10 loại tỉ lệ đều |
| B2 | khảm | tốn Xu theo cấp đá; không chặn khảm trùng loại (công tắc admin) |
| B3 | Đá Tăng Sao bán ở đâu | Shop Kim |
| B4 | khoá | cả khoá và không khoá; admin chọn theo nguồn |
| B5 | quái rơi | admin đặt tỉ lệ, mặc định tắt |
| B6 | làm ở đâu | mọi thao tác ở Pháp sư |
| B7 | bán / vứt / nguyên liệu khi có đá | cho làm, đá mất, có cảnh báo |
| B8 | Tách đá, Tẩy cánh, Đổi hệ | giữ nguyên lỗ, đá, sao |
| B9 | icon | 10 icon đá, cấp bằng số / màu viền; vẽ thêm Búa Đục Lỗ, Búa Đặc Biệt, Đá Tăng Sao |
| B10 | tên vật phẩm sao | Đá Tăng Sao |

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
| Chuyển hoá | `plan_transmute`: nguồn phải +N > 0, đích +0, cùng loại, đích cùng cấp hoặc cao hơn, bùa có trần +N (`ItemDef.transmute`); chỉ chuyển `plus`. Cánh chuyển được, thú cưng bị từ chối (`SMITH_REFUSES`) | chuyển thêm lỗ, đá, sao; chặn món đích đã có lỗ hoặc sao; món nguồn phải +N > 0 (A5a), lỗ/đá/sao không xét trần bùa (A5b) |
| Luyện đá đang có | Pháp sư ghép đá nâng cấp theo luật 4^(T−1), cùng tỉ lệ 100/75/50%, thất bại trả 1 viên cấp cao nhất | Dung hợp bảo thạch dùng lại được luật tỉ lệ; khác ở chỗ chỉ cùng loại, cùng cấp |
| Admin | — | bảng chỉ số đá, công thức chế tạo, phí đục lỗ, số búa, phí tháo, Đá Tăng Sao + Xu mỗi sao, tỉ lệ rơi |

## 6. Việc tiếp theo

1. ~~Chủ game trả lời mục 4.~~ Xong 25/12.
2. Kế hoạch chi tiết: [bao-thach-impl.md](bao-thach-impl.md), chờ chủ game duyệt (mục 9 của file đó).
3. Icon: 10 đá, Búa Đục Lỗ, Búa Đặc Biệt, Đá Tăng Sao đã vẽ (i461–i472, i474); kiểm lại khi đưa vào `data/items.json`.
4. Làm server + admin + app trong một đợt, kiểm đủ test rồi mới hỏi commit.
