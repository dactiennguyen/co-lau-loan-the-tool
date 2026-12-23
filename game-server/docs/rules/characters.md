# Nhân vật: tạo, cấp, hệ, tiềm năng, kỹ năng

Thay cho các mục của `README.md`: đoạn **Nhân vật** và **EXP lên cấp** của mục Luật, bảng **Chỉ số** theo hệ và đoạn
**Điểm** của mục Vật phẩm, trang bị, chỉ số, phần học kỹ năng của mục **Kỹ năng**. Code: `crates/core/src/characters/`,
`stats/`, `inventory/` (`add_points`, `learn_skill`, `reset_points`, `reset_skills`), `data/character.rs`. Định dạng `[character]`, `[[element]]`,
`level_exp`, `[[skill]]`: [world-data.md](world-data.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Suy luận]**, **[Đoán]**; "project đặt" là luật riêng của server này.

## Tạo nhân vật

Cùng nội dung với `CharacterOptionSet` và `AccountRules.CheckCharacterName` bên Unity (màn tạo nhân vật của game, bản
1.1.1). Đổi luật thì đổi cả hai bên. Như trong game, server giữ bảng lựa chọn và gửi cho client (gói CharacterOptions).

- Sáu hàng: Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ. Số lựa chọn mỗi hàng giống
  `CharacterOptionSet.Default()` bên Unity (lấy từ màn tạo nhân vật của game): 2 giới tính, 5 khuôn mặt, 3 kiểu tóc
  (nam, nữ khác hình nhưng cùng số lượng), 5 màu da, 15 màu tóc, 3 hệ. Client gửi chỉ số trong bảng của nó; server chỉ
  kiểm chỉ số nằm trong khoảng.
- Hàng Hệ: 1 Hỏa, 2 Lôi, 4 Thủy theo thứ tự, như byte hệ của nhân vật trong game. Hàng Giới Tính: 0 nam, 1 nữ.
- Tên 5–15 ký tự, bỏ khoảng trắng hai đầu. Chỉ gồm chữ không dấu hoa, thường (`A–Z`, `a–z`) và số `0–9`: không
  tiếng Việt có dấu, không dấu cách, không ký hiệu [project đặt 05/12 theo yêu cầu người dùng; game chỉ báo độ dài].
  Ô nhập tên ở màn tạo nhân vật chặn ký tự khác ngay khi gõ, tối đa 15 ký tự. Nhân vật đã tạo trước luật này giữ tên cũ.
- Mỗi tài khoản một nhân vật; tên không trùng trên cả server (không phân biệt hoa thường).
- Nhân vật mới: cấp 1, đầy HP (theo hệ), 0 EXP, 0 Xu, ở chỗ xuất hiện `start` trong `data/world.toml`, túi
  `start_items`.
- Câu báo là enum `characters::CharactersError`, tiêu đề sáu hàng là `characters::OptionRow`, câu ở
  `crates/i18n/locales/characters/vi.toml`. Tên các lựa chọn (Nam, Kiểu 1, màu…) còn nằm trong `characters::options()`.

## ID nhân vật

Game gốc hiện "ID: 100005131" ở Bản thân và "ID nhân vật" ở Cài đặt; bấm biểu tượng bên cạnh thì sao chép. Ở đây
ID = **100000000 + mã nhân vật** trong cơ sở dữ liệu [project đặt 12/12 theo yêu cầu người dùng, cùng dạng số của game
gốc]. Code: `characters::code`, `characters::id_from_code`.

- Server gửi gói SelfId (s2c 34, `u64 ID`) ngay sau CharacterInfo khi vào game. Gói thêm, không tăng giao thức: client
  cũ bỏ qua; client mới gặp server cũ thì không có ID và ẩn chữ số (không hiện "ID: 0").
- Admin: danh sách và trang người chơi có `gameId`; gõ đúng một ID vào ô tìm người chơi thì ra đúng nhân vật đó.

## Cấp và EXP

- **EXP lên cấp** (`level_exp` trong `data/world.toml`). Game gốc: 249 cặp lấy từ gói kết thúc trận cộng cấp 1, 2 từ hồ
  sơ nhân vật [Đo]; cấp 1 cần 50, cấp 2 cần 100, cấp 3 cần 150, cấp 21 cần 2.041; cấp tối đa 251. Bảng đang dùng là của
  chủ game (admin production 13/12, chép về world.toml): EXP mỗi cấp = game gốc × hệ số, ×1 tới cấp 20, tăng đều tới ×2
  ở cấp 100, ×2 từ cấp 100 (cấp 21 cần 2.065, cấp 100 cần 259.684); cấp tối đa 300, cấp 251–299 cần 4.000.000 +
  42.000 mỗi cấp sau (cấp 299 cần 6.016.000), thanh cấp 300 giữ chặn trên cũ của cấp 251.
  Không khai bảng thì `100 × cấp²` mỗi cấp, tối đa cấp 150 [project đặt]. Trang quản trị sửa được lúc chạy (khoá
  `level_exp`, màn **Bảng EXP lên cấp**: EXP cần mỗi cấp, số dòng là cấp tối đa; không hạ cấp tối đa dưới cấp nhân vật cao
  nhất; [admin.md](admin.md#bảng-exp-chợ-trời)). Bảng đổi thì người online nhận lại CharacterInfo, ai có EXP vượt mốc mới
  lên cấp ngay; người offline lên cấp lúc vào game.
- EXP lưu trong cấp hiện tại (gói CharacterInfo gửi EXP trong cấp và EXP cần để qua cấp).
- EXP dư chuyển sang cấp sau, có thể lên nhiều cấp một lúc. Ở cấp cao nhất thì EXP dừng ở mức cần để lên cấp.
- Mỗi cấp được 4 điểm tiềm năng, 1 điểm kỹ năng, Thể Lực tự +1. Lên cấp chỉ nâng HP tối đa, HP đang có giữ nguyên: sau trận (Q3, cấp 7 → 8, `s2c/10` báo 60/160) và sau thưởng nhiệm vụ (nhân vật Lôi mới, cấp 1 → 2, 40/44, 02/12) [Đo]. Thưởng tiền của nhiệm vụ chính là Xu (game gốc trả bằng loại tiền khoá riêng, bản này đã bỏ) [Đo 02/12: 630].
- Game gốc chỉ cho điểm khi lên cấp: điểm còn = 4 × (cấp − 1) − đã cộng; 1.373/1.392 lần tự cộng sau khi lên cấp là
  đúng 4; 620 lần trả nhiệm vụ đều chỉ có EXP, tiền, đồ [Đo].
- Thua trận thì mất EXP nhưng không xuống cấp: [battle.md](battle.md#thua).

## Điểm tiềm năng

- Bốn tiềm năng: **Cường Lực, Thân Pháp, Nội Lực, Thể Lực** (thứ tự trong gói tin và database).
- Gợi ý của game: cộng vào chỉ số chính của hệ (Hỏa Cường Lực, Lôi Thân Pháp, Thủy Nội Lực); Nội Lực còn giúp âm dương
  nạp nhanh hơn, Thể Lực thêm HP và lượng máu tim hồi.
- Mỗi tiềm năng đã cộng tối đa 32.767 (cột database là SMALLINT).

## Chỉ số

Công thức đo trên game gốc (F2; khớp lại trên 78 lần chụp chỉ số của 6 nhân vật trong `app/cllt.db`;
[12-skills-items](../../../docs/app/events/12-skills-items.md#chỉ-số-theo-tiềm-năng)) [Đo]. Tiềm năng = khởi đầu của
hệ + điểm đã cộng (+ Thể Lực tự cộng mỗi cấp) + phần đồ cộng:

| Chỉ số | Hỏa | Thủy | Lôi |
|---|---|---|---|
| Tiềm năng ở cấp 1 | 20, 10, 10, 10 | 10, 20, 10, 10 | 10, 10, 20, 10 |
| Tấn công | Cường Lực | ⌊1,3 × Nội Lực⌋ | ⌊0,8 × Thân Pháp + 0,15625 × Cường Lực⌋ |
| HP tối đa | 6 × Thể Lực | 5 × Thể Lực | 4 × Thể Lực |
| P.Thủ | ⌊Thân Pháp / 2⌋ | như Hỏa | như Hỏa |
| Chính xác | 3 × Thân Pháp | 2 × Thân Pháp | 3 × Thân Pháp |
| Né tránh | 2 × Thân Pháp | 3 × Thân Pháp | ⌊1,5 × Thân Pháp⌋ |
| Chí mạng (%) | ⌊min(5 + Thân Pháp / 8, 30)⌋ | như Hỏa | như Hỏa |
| Tim, âm dương, đào (mỗi viên) | 0,35/3 × Thể Lực HP; 1,86/3 × √Nội Lực nội lực; (12,4 + Cường Lực / 10,3)/3 nộ | như Hỏa | như Hỏa |

- **Chí mạng từ Thân Pháp chặn ở 30%** (`crit_base_max`), rồi mới cộng chí mạng của đồ: nhân vật Lôi cấp 121 có Thân Pháp
  615 và 13% chí mạng từ đồ thì game hiện 43 (= 30 + 13), không phải 94 [Đo MN1, 30/11; 1 mẫu]. 67 mẫu Thân Pháp tới
  127 trong log app khớp công thức không chặn. Cùng nhân vật đó khớp hết Tấn công, P.Thủ, Chính xác, Né tránh, HP.
- Thưởng đúng hệ của món và bộ cùng hệ: [items.md](items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ).
- Mỗi chỉ số cộng thêm phần đồ cộng thẳng ([items.md](items.md#chỉ-số-từ-đồ)). Phần riêng của hệ ở `[[element]]`,
  phần chung ở `[character]`; cả hai sửa lúc chạy trên trang quản trị (khoá `elements`, `character`,
  [admin.md](admin.md#hệ-số-theo-hệ)). Tiềm năng tính lại mỗi lần đọc = `start` của hệ + điểm đã cộng (+ Thể Lực mỗi cấp), nên
  đổi `start` là đổi cả nhân vật đã tạo.
- Tim, âm dương, đào: game đo theo một hàng 3 viên (hồi ≈ 0,35 × Thể Lực; ≈ 1,86 × √Nội Lực; ≈ 12,4 + Cường Lực /
  10,3), server chia 3 cho mỗi viên [Suy luận].
- Tiềm năng khởi đầu suy từ chỉ số ở cấp 2–3 [Suy luận]. Lôi đã đo ở cấp 1: Cường Lực 10, Thân Pháp 10, Nội Lực 20, Thể
  Lực 10, Tấn công 9, HP 40, Chính xác 30, Né 15, Chí mạng 6% [Đo 02/12, nhân vật mới tạo]. Hỏa, Thủy còn suy luận.
- Độ khớp trên 78 lần chụp: Chính xác, Né tránh, HP, Chí mạng khớp hết; Tấn công lệch 3/78 (lúc đồ đổi giữa chừng);
  P.Thủ lệch 1/78. Tấn công Lôi khớp 36/36 (công thức F2 cũ `0,8125 × Thân Pháp + 3,5` sai ở Thân Pháp nhỏ: nhân vật
  Lôi cấp 3 có Tấn công 9, công thức cũ ra 12). Chí mạng Hỏa là `/8` (F2 ghi `/9`, sai ở Thân Pháp 16). Test
  `matches_the_measured_characters` và `lightning_matches_the_measured_character_and_gear_adds_up` dùng các mẫu này.
- Game gốc không có luật khắc hệ nào đo được, nên server cũng không có; quái hệ Thủy chỉ có Tấn công cao hơn quái cùng
  cấp.
- Thanh nội lực trong trận là 100 (= 4 thành); vào trận là 0 và mất khi hết trận ([battle.md](battle.md#trận-do-server-tính)).
- Chỉ số lớn nhất `i32::MAX` (HP lưu vào cột INTEGER).

## Kỹ năng: học

Đủ **27 kỹ năng của game gốc**: 3 cây Hỏa, Lôi, Thủy, mỗi cây 9 kỹ năng, mỗi kỹ năng 20 cấp. Dữ liệu là gói `s2c/30`
bắt từ game (`data/skills.json` ở gốc repo,
[12-skills-items](../../../docs/app/events/12-skills-items.md#bảng-kỹ-năng-s2c30)) [Đo]. Câu mô tả từng cấp đúng chữ
của game gốc.

**Học như game gốc** (`inventory::learn_skill`):

- chỉ học kỹ năng đúng hệ (hệ 0 thì hệ nào cũng học được), và phải học kỹ năng đứng trước trong cây (`requires`);
- mỗi cấp cần một cấp nhân vật (`level`; kỹ năng gốc: 2, 7, 12… tới 97) và tốn số điểm kỹ năng của cấp đó (`points`;
  kỹ năng gốc 1 điểm ở cấp 1–10, 2 điểm ở cấp 11–20; nhánh sau 2–5 điểm);
- tối đa 20 cấp.

Database: migration `0006_original_skills.sql` xoá 6 kỹ năng mẫu cũ (mã 1–6) và trả lại điểm kỹ năng đã dùng cho chúng.
Dùng kỹ năng trong trận: [battle.md](battle.md#kỹ-năng).

## Tẩy điểm

Hai món của Cửa hàng [Kim] (30 Kim mỗi viên, [shops.md](shops.md#giá-open-beta)), dùng bằng UseItem, **chỉ ngoài
trận** [project đặt]. Code: `inventory::reset_points`, `inventory::reset_skills`.

- **Tẩy Tủy Đan** (47): "Điều chỉnh lại toàn bộ điểm cường lực, nội lực, thân pháp, thể lực" [Mô tả game]; Cẩm nang:
  lấy lại toàn bộ điểm đã cộng để cộng lại. Server: bốn số điểm đã cộng về 0, cộng hết vào điểm tiềm năng chưa cộng. Vì
  điểm chỉ đến từ lên cấp (4 mỗi cấp, [10-quests](../../../docs/app/events/10-quests.md#chuỗi-nhiệm-vụ-dựng-lại)) [Đo],
  sau khi tẩy nhân vật có lại `4 × (cấp − 1)` điểm. **Thể Lực tự cộng mỗi cấp và tiềm năng khởi đầu của hệ giữ nguyên**
  [project đặt: game gốc chưa đo có trả cả phần này không]. HP tối đa giảm thì HP bị giới hạn lại.
- **Tẩy Kinh Đan** (645): "Đặt lại toàn bộ kỹ năng về cấp 0 và hoàn trả toàn bộ điểm kỹ năng đã cộng" [Mô tả game].
  Server: xoá mọi kỹ năng đã học (học lại từ cấp 1, phải học kỹ năng đứng trước như thường), trả đủ số điểm đã tốn cho
  từng cấp theo bảng `points` của kỹ năng (Hỏa Cầu Thuật cấp 12: 10 × 1 + 2 × 2 = 14). Kỹ năng không còn trong
  `world.toml` thì giữ nguyên vì không biết đã tốn bao nhiêu [project đặt].
- Không có gì để trả (chưa cộng điểm nào, chưa học kỹ năng nào) thì từ chối, không mất món [project đặt].
- Câu báo [project đặt, game gốc chưa đo]: "Đã dùng Tẩy Tủy Đan: nhận lại 106 điểm tiềm năng", "Đã dùng Tẩy Kinh Đan:
  nhận lại 14 điểm kỹ năng", "Chưa cộng điểm tiềm năng nào", "Chưa học kỹ năng nào". Sau đó server gửi CharacterInfo
  (và Skills với Tẩy Kinh Đan), BagSlots.
