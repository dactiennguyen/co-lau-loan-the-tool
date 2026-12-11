# Tự đánh trong trận: hai mức Thường, Thông minh

> **Đây là thuật toán riêng của bản làm lại, không phải của game gốc.** Game gốc chọn nước bằng `com.mh.a.sqi`
> (mục G4 của [05-skill-select-logic.md](checklist/05-skill-select-logic.md#g-tự-chơi-trong-trận-commhsqmaq-0x12d4684)); phần đó
> **vẫn chưa gỡ** (G4 còn mở). Người dùng đã quyết (03/12): tự đánh không cần giống bản gốc nữa. Thuật toán dưới đây chuyển từ bot
> Rust (`app/core/src/battle.rs`, bản v3: `move_value`, `answer_value`, `mob_move_odds`, `best_move`, `best_next`, `Strategy::win`;
> `app/core/src/battle_actions.rs`: `best_action`, `skill_score`, `skill_effect`, `destroy_patterns`) và cách
> `app/core/src/runner_v3.rs` học giá trị từng viên, chọn hành động (`choose_action`).
>
> Nút Bắt đầu / Dừng, thanh "Đang tự động - còn …" trên HUD, tạm dừng và giờ tự động của game gốc: xem
> [auto-fight-original.md](auto-fight-original.md).

Trước đây `BattleFlow.PlayAuto` đổi viên bằng `MobAi` với trọng số 0, tức là chọn bừa một nước hợp lệ (thua 7/7 trận với Heo Mọi).

## Hai mức

**Người dùng chốt 04/12: hai mức Thường và Thông minh, chọn hành động như bot Rust (`best_action`), Thường khôn hơn bản Thường cũ một
chút.** Lịch sử: 03/12 có ba mức Thường / Khá / Giỏi, rồi còn Thường / Siêu cấp (Thường một nước, kỹ năng đã chọn đủ nội lực là
dùng). Từ 04/12 cửa sổ không còn chỗ chọn kỹ năng, nên cả hai mức tự cân mọi kỹ năng đã học và bình (mục
[Chọn hành động](#chọn-hành-động)).

Người chơi chọn ở cửa sổ Tự động, mục "Mức tự đánh". Mặc định **Thông minh**.

| Mức | Chọn nước đổi viên | Kỹ năng, bình |
|---|---|---|
| Thường | Trừ nước đáp của quái, lấy **trung bình theo cách quái thật chọn** (`MobAi.Options` với trọng số `mob_ai`), cộng nửa số lần quái dùng kỹ năng khi đủ nội lực. Nước được đi tiếp đáng thêm 1 kiếm cố định. | `best_action`, mỗi kỹ năng thử 8 mẫu phá. |
| Thông minh | Như `Strategy::win` của bot Rust: như Thường, và nước được đi tiếp đáng thêm nước tốt nhất sau nó. | `best_action`, mỗi kỹ năng thử 16 mẫu phá (như Rust). |

Thường cũ chỉ nhìn một nước (không xét quái đáp) và đủ nội lực là dùng kỹ năng. Thường mới tránh được nước để quái hạ mình hay được đi
tiếp; nó gần với mức Khá của bản ba mức (khác là quái chọn như quái thật, không phải nước tốt nhất cho quái).

Mã mức trong `AutoPlaySpec.Levels`: Thường = 0, Thông minh = 1. `Levels.Clamp` đổi mọi giá trị khác 0 thành Thông minh, nên Siêu cấp (1)
và Giỏi (2) cũ đều thành Thông minh. Mức không lưu qua lần mở game (xem dưới), nên không có giá trị cũ nào cần chuyển.

## Chọn hành động

`AutoAi.Decide` (= `choose_action` của runner_v3) gọi `AutoActions.Best` (= `best_action`): mọi hành động chấm trên cùng thang HP, xếp
điểm cao trước (bằng điểm thì nước đổi viên, rồi kỹ năng, rồi bình). Rồi `AutoActions.Choose` lấy việc của lượt theo
[luật của người chơi](#luật-của-người-chơi); bình mana không được phép thì đó là hành động điểm cao nhất.

- **Nước đổi viên**: nước tốt nhất của `AutoAi.BestMove` (mục dưới).
- **Kỹ năng**: mọi kỹ năng đã học (`Fighter.Skills`: `Id`, `Level`; có tích ở cửa sổ thì chỉ các chưởng tích,
  [chưởng tự đánh dùng](#chưởng-tự-đánh-dùng)) đủ nội lực, trừ kỹ năng tăng chỉ số còn hiệu lực và kỹ năng máy
  chủ đã từ chối trong trận. Hiệu ứng đọc từ mô tả trong `Resources/SkillTree.txt` (`AutoActions.Parse` = `skill_effect`: gây K sát
  thương, phá vùng / ô ngẫu nhiên / hàng / cột, hồi %, hút máu, giảm phòng thủ, tăng chỉ số, triệt nội lực, Kiếm lửa, đi tiếp). Cả 27 kỹ
  năng, mọi cấp đều đọc được (test). Giá trị (`skill_score`) là trung bình trên các mẫu phá ngẫu nhiên có hạt giống theo bàn
  (`destroy_patterns`, mulberry32): sát thương `W × (3 + kiếm bị phá) (× 2 khi đầy sức mạnh) + K`, K mất một lần trong bảy; hạ được quái
  thì đáng `Kill` theo khả năng hạ; cộng máu, nội lực, sức mạnh của viên bị phá; trừ giá nội lực (`Spend` = 0,5 giá trị nội lực, trừ khi
  thanh quá đầy, quái sắp hạ được mình hay còn bình nội lực) và nước đáp của quái trên bàn còn lại. Kỹ năng tăng chỉ số tính theo số
  kiếm thêm hay bớt trong số lượt; triệt nội lực tính theo giá trị nội lực của quái.
- **Bình**: chỉ những bình được phép (`AutoAi.Potions`):
  - bình máu: ô "Dùng bình máu khi máu dưới" bật, máu dưới ngưỡng %, chưa uống bình máu trong trận (cờ `PotionTaken` như game gốc);
  - bình nội lực: ô "Dùng bình mana khi mana dưới" bật, nội lực dưới ngưỡng %, chưa uống đủ 2 bình trong trận (`mp_potion_max` mặc định
    của app).

  Được phép rồi thì `best_action` vẫn cân: điểm = phần hồi (máu, nội lực quy ra sát thương kỹ năng) − giá bình (bình máu bằng HP tối đa,
  bình nội lực 0,17 × HP tối đa, nhiều nhất phần hồi + `Kill` / 5) − nước đáp của quái. Vì chết đáng `Kill`, bình máu được uống khi mọi
  nước khác để quái hạ được mình mà uống thì sống. Hồi bao nhiêu theo luật của server (`world.toml`): Hoàn Linh Dược ⌊25% HP tối đa⌋,
  bình máu mẫu +50, bình nội lực +25.

**Bình máu lúc nguy hiểm** (phần thêm của bản làm lại, thử Online 04/12): nước đáp chỉ thấy các ô đã biết, viên mới rơi xuống thì không,
nên có trận còn 15/234 HP vẫn không uống rồi chết. Khi máu dưới ngưỡng % và không chịu nổi đòn mạnh nhất quái có thể đánh ở lượt sau
(`mob_threat`: bốn kiếm, gấp đôi khi đầy sức mạnh, hay kỹ năng khi quái đủ nội lực), bình máu được điểm `0,5 × Kill`: trên mọi việc trừ
nước hay kỹ năng hạ được quái.

### Luật của người chơi

Từ 06/12 (người dùng: "auto bơm mana chưa được", muốn thấy chưởng mạnh). Trước đó bình nội lực gần như không bao giờ được uống: giá
0,17 × HP tối đa lớn hơn 25 nội lực (bằng một phát chưởng gốc) thì giá thành phần hồi + `Kill` / 5, điểm khoảng −2·10⁸. Chưởng thì
chưởng gốc luôn lợi nhất trên mỗi nội lực (mô phỏng 06/12: một nước đổi viên trung bình chỉ 1,5 kiếm), nên tự đánh ít khi dùng chưởng đắt.
`AutoActions.Choose(all, danger)` lấy việc theo thứ tự:

1. Việc đầu danh sách có điểm từ `AutoAiSpec.Actions.Urgent` (= `Kill` / 10) trở lên: nước hạ được quái, kỹ năng có từ 10% khả năng hạ
   quái, bình máu lúc nguy hiểm (`0,5 × Kill`); hay việc đầu là bình máu (máu dưới ngưỡng, điểm thấp hơn) — như `battle_actions::choose`
   của app.
2. **Bình mana** khi được phép (ô bật, nội lực dưới ngưỡng %, chưa uống đủ 2 bình, không còn lượt thêm), dù điểm thấp.
3. Còn lại: việc điểm cao nhất. Kỹ năng nào được chấm là việc của [chưởng tự đánh dùng](#chưởng-tự-đánh-dùng).

Máu không chịu nổi đòn mạnh nhất quái có thể đánh lượt sau (`MobThreat`) thì bỏ luật 2, lấy việc điểm cao nhất: bình mana không cứu
được trận, hồi máu (bình, kỹ năng) thì có.

### Chưởng tự đánh dùng

Từ 11/12 (chủ game: "cho chọn nhiều và làm như thuật toán cũ, trước là auto skill mà giờ auto theo các list chọn"). Mục "Chưởng tự
đánh dùng" của cửa sổ Tự động cho tích nhiều chưởng (`AutoPlayConfig.Skills`, theo thứ tự đã học). `AutoAi.Usable` lọc danh sách kỹ
năng đã học (trừ kỹ năng máy chủ đã từ chối trong trận) trước khi chấm:

- Không tích chưởng nào: mọi chưởng đã học, tự cân như trước 06/12.
- Có tích: chỉ các chưởng đã tích được chấm (`best_action` tự cân giữa chúng như thường); chưởng không tích không bao giờ dùng. Giá trị
  âm dương (`SkillWorth`) cũng chỉ tính theo các chưởng này.
- Chưởng tích mà giá đắt hơn cả thanh nội lực (không bao giờ dùng được) thì bỏ khỏi danh sách; không chưởng tích nào còn học và vừa
  thanh nội lực (cài đặt cũ sau khi tẩy điểm kỹ năng, chưởng quá đắt): như không tích.
- Chưởng tích bị máy chủ từ chối hết trong trận: không dùng chưởng nào nữa (không thay bằng chưởng không tích).
- Mở cửa sổ Tự động thì chưởng đã tích mà không còn học được bỏ tích (dòng ghi chú đếm đúng, học lại không tự tích).
- Cài đặt lưu theo bản đồ (`AutoSettings.Write`): `quái;−1;bình;%;mức;thứ tự;thua tối đa;chưởng,chưởng`. Ô thứ hai là "chưởng ưu tiên"
  của bản trước, nay luôn −1 và không đọc thành chưởng tích ("ưu tiên X, vẫn dùng chưởng khác" khác hẳn "chỉ dùng X"): cài đặt cũ
  thành không tích. Bản cũ đọc chuỗi mới thì không ưu tiên chưởng nào và bỏ qua ô cuối, không mất cả bộ cài đặt.

Không còn ưu tiên một chưởng hay để dành nội lực cho nó: chưởng tích đủ nội lực được dùng khi điểm của nó cao nhất. Test:
`AutoAiTests.Choose_puts_kills_and_heal_potions_first_then_mana_potions_then_the_best_score`,
`Decide_drinks_an_allowed_mana_potion_and_casts_only_the_picked_skills`, `Usable_keeps_the_picked_skills_or_every_learnt_one`.

### Chưởng ưu tiên (06/12–11/12, đã bỏ)

Trước 11/12 cửa sổ chỉ cho chọn một **chưởng ưu tiên** (`AutoPlayConfig.Skill`): đủ nội lực thì dùng nó trước mọi việc trừ luật 1
(`AutoAi.Preferred`; chưởng hồi máu chỉ khi đã mất đủ máu), chưa đủ thì với chưởng gây sát thương để dành nội lực từ nửa giá
(`AutoAi.SavesFor`, `SaveFrom` = 0,5), các chưởng khác vẫn được tự cân. Các mô phỏng dưới là của luật đó.

**Mô phỏng 06/12** (trận Offline sửa theo luật nội lực của server: mỗi viên âm dương ăn hay bị phá đều tính; Thủy, 9 kỹ năng cấp 4,
quái 600 máu, 200 trận mỗi dòng, mức Thông minh). Số lượt của mình tới khi hạ quái:

| Nội lực mỗi 3 viên | Tự cân, không bình mana | Bình mana dưới 30% | Chưởng ưu tiên tốt nhất |
|---|---:|---:|---:|
| 6,2 | 44,6 (thắng 95,5%) | **38,6** (97%) | 44,8 (4006) |
| 12,4 | 33,1 | **29,0** | 33,4 (4000) |
| 20 | 24,2 | **21,6** | 23,4 (4006) |

Hai bình mana mỗi trận bớt khoảng 12% số lượt; ngưỡng 30% hay 100% như nhau (trận bắt đầu ở 0 nội lực nên uống ngay hai lượt đầu).
Không chưởng ưu tiên nào nhanh hơn rõ để tự cân; chọn chưởng hồi máu (4001) hay 4002 thì chậm gần gấp đôi
(lúc còn để dành nội lực cho mọi chưởng ưu tiên). Từ 07/12 hai loại này không để dành nữa; mô phỏng lại 07/12 (200 trận, nội lực
20): chọn 4001 còn 28,9 lượt, thắng 99,5% (trước 65,6, 97%); chọn 4002 còn 24,5 lượt, thắng 100% (trước 57,3, 85%), gần bằng tự cân
24,2. Đổi lại Độc Thủy Ám Thuật (75 nội lực) gần như không bao giờ được dùng: Băng Tiễn Thuật tiêu nội lực trước khi đủ 75; Hàn Lưu
Thánh Thủy được dùng khoảng 0,7 lần mỗi trận. Thường và Thông minh gần
bằng nhau.

**Mô phỏng 07/12 lần hai** (cùng trận, 200 trận mỗi dòng) cho hai luật mới: để dành từ nửa giá và chưởng hồi máu chỉ khi đã mất đủ máu.
Số lượt (số lần dùng chưởng ưu tiên mỗi trận):

| Chưởng ưu tiên | Nội lực 20: trước | Nội lực 20: sau | Nội lực 12,4: trước | Nội lực 12,4: sau |
|---|---:|---:|---:|---:|
| 4005 Băng Long Chưởng (100) | 40,6 (1,8) | **29,1** (0,5) | 45,4 | **33,9** |
| 4008 Mưa Sao Băng (100) | 34,1 (1,7) | **27,1** (0,5) | 41,5 | **33,6** |
| 4004 Nghịch Thủy Hàn Kiếm (75) | 31,1 (1,9) | **29,2** (1,3) | 38,6 | **34,7** |
| 4007 Bách Băng Chỉ Kiếm (75) | 27,1 | 27,3 | 36,6 | **34,0** |
| 4001 Hàn Lưu Thánh Thủy (hồi máu) | 28,9 (0,7) | **25,7** (0,3) | 34,0 | 33,6 |
| Tự cân | 24,2 | 24,2 | 33,1 | 33,1 |

Chưởng 25–50 nội lực không đổi; nội lực 6,2 mọi dòng khoảng 44,6. Đổi lại chưởng đắt được dùng ít hơn. Đã thử và bỏ: để dành từ
80% giá (gần như không bao giờ dùng chưởng ưu tiên), ưu tiên mềm (chỉ dùng chưởng ưu tiên khi điểm kém việc tốt nhất không quá 1–2
kiếm: 46–47 lượt, vì vẫn để dành mà không dùng), để dành cho Độc Thủy Ám Thuật khi quái gần đủ nội lực ra chiêu (thêm khoảng 2 lượt),
chưởng hồi máu chỉ khi điểm dương (24,3 lượt nhưng gần như không bao giờ dùng).

Chọn chưởng đắt thì hạ quái chậm hơn để tự đánh tự cân (mô phỏng 06/12, Thủy lv20: luôn dùng chưởng mạnh nhất khoảng 16–17 lượt, tự cân
8–11 lượt); cửa sổ không chọn sẵn chưởng nào.
Tool desktop làm cùng luật ([07-auto-battle](events/07-auto-battle.md#luật-của-người-chơi)).

Máy chủ vừa từ chối thì lượt đó chỉ đổi viên; kỹ năng vừa bị từ chối không thử lại trong trận. Còn lượt thêm (`BattleFlow.TurnsLeft`)
thì chưa uống bình: quái chưa tới lượt đánh nên để bình tới lượt cuối (bình tốn một lượt, game-server/docs/rules/battle.md#thêm-lượt). Số bình còn trong túi do màn trận trừ khi kết quả bình về (`BattleController.SpendItem`).

## Chấm một nước

`AutoAi.MoveValue` (= `move_value`), đơn vị là HP:

- Sát thương: số kiếm × sát thương mỗi kiếm (× 2 khi đầy sức mạnh). Hạ được đối thủ thì nước đáng `AutoAiSpec.Kill`.
- Tim: máu hồi, tối đa phần máu còn thiếu.
- Âm dương: nội lực thêm (tối đa tới đầy thanh) quy ra sát thương kỹ năng: × sát thương / giá của kỹ năng đánh lợi nhất trên mỗi nội
  lực (`skill_worth`). Chưa học kỹ năng đánh nào thì âm dương không đáng gì.
- Đào: sức mạnh thêm (tối đa tới đầy thanh); đầy thanh đáng 3 kiếm.
- Được đi tiếp: 1 kiếm. Ở Thông minh, nước của mình thay bằng nước tốt nhất sau nó; nước đáp của quái được thêm lượt vẫn tính 1 kiếm
  (như `Strategy::win` giữ `extra_turn`).

Bàn chỉ tính trên các ô đã biết: ô mới rơi xuống là ô trống (`Rules.Settle(b, null)`).

## Thứ tự ưu tiên ăn quân

Danh sách "Thứ tự ưu tiên ăn quân" (`AutoPlayConfig.PieceOrder`; từ 04/12 cửa sổ Tự động không hiện mục này, thứ tự đã lưu hay mặc định vẫn dùng) chỉ dùng để **phân hai nước bằng điểm**: nước ăn
loại quân xếp trước thắng. Hai ô "Ưu tiên ăn hàng 4, 5" và "HP thấp thì ưu tiên ăn tim" vẫn chưa nối vào thuật toán (giá trị đi tiếp
và giá trị tim đã có sẵn trong cách chấm).

## Học giá trị quân

Mỗi trận một `AutoAi` (giữ trong `BattleFlow`). Mỗi kết quả (của mình lẫn của quái), trước khi áp vào nhân vật, `AutoAi.Observe` so
chỉ số trước với số trong gói, như `learn_from` của runner_v3:

- Sát thương mỗi kiếm: sát thương của bên đi / số kiếm (bỏ đòn lúc đầy sức mạnh vì gấp đôi).
- Máu mỗi tim (bỏ khi máu chạm đỉnh), nội lực mỗi âm dương (bỏ khi chạm đỉnh), sức mạnh mỗi đào (bỏ khi đầy).
- Sát thương kỹ năng của quái: trung bình các lần đã thấy (của mình thì lấy từ mô tả kỹ năng, mục trên).
- Kỹ năng tăng chỉ số mình vừa dùng: nhớ số lượt còn (⌈lượt / 2⌉ lượt của mình), chưa hết thì không dùng lại.

**Nhớ qua các trận** (Memory của runner_v3): `AutoAi.Meet(nhân vật, quái)` (BattleController gọi khi vào trận) nạp những gì các trận
trước trong phiên đã thấy và học thêm vào đó: giá trị của mình theo nhân vật (`me:<tên>.<loại>`), sát thương mỗi kiếm của mình theo loại
quái (`me:<tên>><quái>.0`), giá trị của quái theo tên (`<quái>.<loại>`). Không có thì mỗi trận lại đoán kiếm quái = 8: thử Online, quái
thật đánh 12 một kiếm, trận sau vào với 31 HP thì tưởng an toàn, uống bình mana thay vì bình máu rồi chết. Test và mô phỏng không gọi
`Meet` nên không nhớ (kết quả không đổi theo thứ tự test).

**Kỹ năng của quái (Online)**: gói BattleStart không gửi kỹ năng của quái, nên `BattleWireMapper.ToStart` điền theo luật mặc định của server
(game-server/docs/rules/battle.md#quái-dùng-kỹ-năng): mọi kỹ năng cùng hệ, cấp 1 (`RemoteBattleSpec.MobSkillLevel`). Trước đó tự đánh
Online tưởng quái chỉ đánh kiếm (nước đáp không có đòn kỹ năng 40–90 HP), thua cả bốn trận thử.

Giá trị ban đầu (`AutoAiSpec.Prior`, theo công thức bản Offline): kiếm của mình 10, kiếm của quái 8, tim 2, âm dương 2,5, đào 5; kỹ
năng = 5 kiếm. Giá trị ban đầu được tính như 6 viên đã thấy; riêng kiếm của mình chỉ như 1 viên, vì đó là đoán: đòn đầu tiên gần như
thay hẳn. HP, nội lực, sức mạnh và giá trị tối đa lấy thật từ `Fighter` (máy chủ gửi); giá kỹ năng từ `BattleSkillSpec.Cost`.

## Khác với bot Rust

- Giá trị đi tiếp tính theo kiếm (1 kiếm) thay cho 10 HP cố định, để không lệch khi chỉ số lớn.
- `Kill` = 1e9 thay cho 1e4 (HP ở bản làm lại có thể vượt 1e4); biên giá bình `POTION_MARGIN` đổi theo (`Kill` / 5).
- Thanh nội lực, sức mạnh lấy `ManaMax`, `PowerMax` của nhân vật thay cho 100.
- Sau nước của mình, nội lực và sức mạnh cũng được cập nhật (đòn lúc đầy sức mạnh tiêu hết sức mạnh) trước khi chấm nước sau.
- Luật bàn dùng `Rules` của C#: đi tiếp khi có hàng ≥ 4; hàng đầu của quái không tính ô nổ của Kiếm lửa (`MobAi.Options`).
- Không có phần trận tính giờ (`timed`, Bạch Hổ), thưởng viên EXP / vàng (`bonus`), hệ số đồ `skill_mult` / `hit_mult` (= 1).
- Bình: không có "giữ lại N bình trong túi" (`hp_potion_keep`); bình máu một lần mỗi trận, bình nội lực hai lần; lọc thêm theo ngưỡng %
  của cửa sổ (Rust không có ngưỡng).
- Bàn 8×8 của bản làm lại, nên mẫu phá không trùng từng số với Rust (7×7).
- Triệt tiêu nội lực: trừ X% nội lực **tối đa** (không dưới 0) như game gốc đo được và server làm; Rust tính X% nội lực đang có.
- Không uống bình khi còn lượt thêm (luật của server bản làm lại).

## Cửa sổ Tự động

Mục "Mức tự đánh" nằm ngay dưới danh sách quái: tiêu đề nâu có gạch như các mục 1.2.0, hai ô tích Thường, Thông minh (ảnh
`unclassified/checkbox-0/1`, chọn một; x = 0 và 140, `HudAutoSpec.Level.ChoiceX`), kèm lời chú xám 3 dòng. Gắn `HudState.Auto.Level`.
Đây là phần thêm của bản làm lại, không có trong `com.g.b.sqa`. Lịch sử: có từ 03/12, bỏ khỏi cửa sổ trong 727beecd (bố cục đúng 1.2.0),
đưa lại 04/12 theo người dùng cùng các thay đổi ở [Cửa sổ Tự động theo ý người dùng](auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng).
Mock: `hud-auto-level` (cuộn tới mục này, thấy cả mục Bình máu, mana).

Mục **"Chưởng tự đánh dùng"** (06/12 "Chưởng ưu tiên" chọn một; tích nhiều từ 11/12) nằm dưới Mức tự đánh, dựng như dải kỹ năng của 1.2.0 (`HudAutoSpec.Skill`): tiêu đề, gợi ý hai dòng,
dải icon các kỹ năng đã học (icon 42 bước 52, ô ở `skill` + hệ như tab Kỹ năng, ô tích 24 giữa dưới icon cách 4; 9 icon vừa rộng 460),
dòng "Đã chọn: …, cần N thành nội lực." (một chưởng), "Đã chọn N chưởng: tự đánh chỉ dùng các chưởng này." (nhiều) hay "Chưa chọn: tự
đánh tự cân mọi chưởng đã học.". Tích nhiều được, chạm lại thì bỏ (`AutoState.PickSkill`, danh sách giữ thứ tự đã học); ghi thẳng vào
`AutoPlayConfig.Skills` (lưu cùng cài đặt của bản đồ khi Bắt đầu, `AutoSettings`: ô kỹ năng là các mã cách dấu phẩy, −1 khi không tích;
chuỗi cũ một mã đọc như danh sách một phần tử). Chưa học kỹ năng nào thì chữ "Chưa học kỹ năng nào." và bỏ tích hết. Cột dọc mở hết có kỹ năng cao 980 (`HudAutoSpec.Portrait.ContentH`), hơn stage dọc 1068: cửa sổ cao
hết stage, mở hết còn cuộn 36.

Lựa chọn lưu ở `AutoPlay.Settings.Level`, giống các ô tự động khác (bình máu, thứ tự ăn quân): **chỉ trong phiên chơi**, chưa lưu
qua lần mở game sau. Ô bình mana thì lưu prefs (`auto_mp_potion`, `auto_mp_pct`) và đưa vào `AutoPlay.Settings.MpPotion`,
`MpPotionPct` khi tích, khi Bắt đầu và lúc vào trận (`BattleController`, cùng lúc đặt `AutoAi.Tree`). `BattleFlow` đọc cùng
`AutoPlay.Settings` ở cả Offline lẫn Online.

## Mô phỏng

Test `AutoAiTests.Simulated_win_rates_rise_with_the_level` đánh trận Offline không giao diện (`Tests/EditMode/AutoAiSim.cs`, gọi đúng
`AutoAi.Decide` như `BattleFlow`), cùng bộ hạt giống cho cả hai mức; quái chọn nước theo `mob_ai`, dùng kỹ năng nửa số lần khi đủ nội lực.
Nhân vật 130 HP của bản Offline, hệ Hỏa, đã học Hỏa Cầu cấp 4, Hỏa Kiếm cấp 2, Liệt Hỏa Chi Kiếm cấp 1, Thiên Hỏa Kích cấp 1
(`OfflineBattleSpec.Learned`); túi 4 Hoàn Linh Dược, 2 Kim Đan Dược; bình máu và bình mana bật, ngưỡng 30%. "Ngẫu nhiên" là tự chơi
cũ.

| Quái | Trận | Ngẫu nhiên (cũ) | Thường | Thông minh |
|---|---|---|---|---|
| 350 HP | 120 | 16,7% | 100% | 99,2% |
| 1000 HP | 200 | 0% | 87,5% | 90,0% |

(Unity Editor 2022.3, 04/12 sau khi port `best_action` và thêm bình máu lúc nguy hiểm; ngay sau khi port, trước luật đó: 84,5% / 86,5%. Trước đó, 03/12: Thường một nước 99,2% / 67,5%, Siêu cấp 100% / 86,0%; nên
Thường mới thắng quái dai hơn hẳn Thường cũ, Thông minh ngang Siêu cấp cũ. Test đòi Thường hơn tự chơi cũ ít nhất 30 điểm và Thông minh
≥ Thường trừ nhiễu hai trận: ở quái 350 HP hai mức cùng gần 100%.)

Thời gian tính một lượt (Unity Editor, Mac): trung bình khoảng 1 ms, lâu nhất khoảng 6–12 ms (lượt có nhiều kỹ năng đủ nội lực). `PlayAuto`
chạy một lần mỗi lượt của mình (khi `AutoDelay` về 0), không chạy mỗi tick.

## Mã nguồn

- `games/Assets/Games/Core/Ai/AutoAi.cs`: cách chấm, tìm nước, học giá trị, bình được phép, `Decide`; cài đặt `IBattleAdvisor`
  (`Core/Battle/Rules/IBattleAdvisor.cs`) mà `BattleFlow` nhận qua constructor.
- `games/Assets/Games/Core/Ai/AutoActions.cs`: `best_action`, `skill_score`, `skill_effect`, `destroy_patterns`, mulberry32.
- `games/Assets/Games/Core/Ai/AutoAiSpec.cs`: hằng số (`Actions`: của `battle_actions.rs`), giá trị ban đầu, trọng số `mob_ai`.
- `games/Assets/Games/Core/Battle/Rules/BattleFlow.cs` (`PlayAuto`, `Observe` trước `ApplyUnits`), `AutoPlay.cs` (`Level`, `PieceOrder`, `MpPotion`, `MpPotionPct`),
  `AutoPlaySpec.cs` (mức `Levels`, thứ tự quân mặc định).
- `games/Assets/Games/Core/Battle/Net/BattleWireMapper.cs` (`MobSkills`: kỹ năng của quái Online), `Runtime/UI/Screens/Battle/BattleController.cs`
  (tạo `AutoAi` cho trận, `AutoAi.Tree`, ô bình mana, `Meet`).
- Test: `games/Assets/Games/Tests/EditMode/AutoAiTests.cs`, `AutoAiSim.cs`; Online: `NetAutoTests.cs` (cần `GAME_SERVER_URI` và cổng
  quản trị, như CI job "Net": `dotnet test games/dotnet/NetTests`).

## Còn mở

- Chưa chạy trên máy thật. Online đã thử với server bản làm lại chạy cục bộ (04/12, `NetAutoTests`): nhân vật cấp 30 học kỹ năng, 5
  Hoàn Linh Dược, 5 Kim Đan Dược, đánh Kẻ Quấy Phá (cấp 20, 526 HP) hai trận liền mỗi mức: không lần nào server từ chối, bàn client đúng
  CRC server mọi lượt, dùng Hỏa Cầu, bình mana, bình máu lúc nguy hiểm; thắng 5 / 7 trận (nhân vật không mặc đồ).
- Quái khai `skills` riêng trong world.toml (khác hệ) thì client đoán sai kỹ năng của nó.
- Lựa chọn mức chưa lưu qua lần mở game sau (như các ô tự động khác).
- "Ưu tiên ăn hàng 4, 5" và "HP thấp thì ưu tiên ăn tim" vẫn chưa có tác dụng.
- G4 (thuật toán `sqi` của game gốc) vẫn chưa gỡ.
