# Tự đánh trong trận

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

## Một mức: Thông minh

**Chủ game 16/12: bỏ mức Thường, tự đánh luôn là Thông minh.** Cửa sổ Tự động không còn mục "Mức tự đánh"; mã không còn `AutoPlaySpec.Levels`,
`AutoPlayConfig.Level`. Người từng chọn Thường cũng thành Thông minh: ô mức trong chuỗi cài đặt lưu theo bản đồ (`AutoSettings.Write`) luôn
ghi 1, lúc đọc thì bỏ qua.

Thông minh như `Strategy::win` của bot Rust: trừ nước đáp của quái, lấy **trung bình theo cách quái thật chọn** (`MobAi.Options` với trọng số
`mob_ai`), cộng nửa số lần quái dùng kỹ năng khi đủ nội lực; nước được đi tiếp đáng thêm nước tốt nhất sau nó. Kỹ năng và bình theo
`best_action`, mỗi kỹ năng thử 16 mẫu phá (`AutoAiSpec.SkillSamples`, như Rust). Cài đặt bình, chưởng: [Cửa sổ Tự động](#cửa-sổ-tự-động).

Lịch sử: 03/12 có ba mức Thường / Khá / Giỏi, rồi còn Thường / Siêu cấp; 04/12 còn Thường / Thông minh, cả hai theo `best_action`. Thường
khác Thông minh ở chỗ nước được đi tiếp chỉ đáng thêm 1 kiếm cố định và chỉ thử 8 mẫu phá. Các bảng đo trước 16/12 ở trang này còn cột
Thường để so.

## Chọn hành động

`AutoAi.Decide` (= `choose_action` của runner_v3) gọi `AutoActions.Best` (= `best_action`): mọi hành động chấm trên cùng thang HP, xếp
điểm cao trước (bằng điểm thì nước đổi viên, rồi kỹ năng, rồi bình). Rồi `AutoActions.Choose` lấy việc của lượt theo
[luật của người chơi](#luật-của-người-chơi); bình mana không được phép thì đó là hành động điểm cao nhất.

- **Nước đổi viên**: nước tốt nhất của `AutoAi.BestMove` (mục dưới).
- **Kỹ năng**: mọi kỹ năng đã học (`Fighter.Skills`: `Id`, `Level`; có tích ở cửa sổ thì chỉ các chưởng tích,
  [chưởng tự đánh dùng](#chưởng-tự-đánh-dùng); trong các chưởng đánh chỉ chưởng đang
  [để dành](#để-dành-nội-lực-cho-chưởng-mạnh) và chưởng có thể hạ quái ngay) đủ nội lực, trừ kỹ năng tăng chỉ số còn hiệu lực và kỹ năng máy
  chủ đã từ chối trong trận. Hiệu ứng đọc từ mô tả trong `Resources/SkillTree.txt` (`AutoActions.Parse` = `skill_effect`: gây K sát
  thương, phá vùng / ô ngẫu nhiên / hàng / cột, hồi %, hút máu, giảm phòng thủ, tăng chỉ số, triệt nội lực, Kiếm lửa, đi tiếp). Cả 27 kỹ
  năng, mọi cấp đều đọc được (test). Giá trị (`skill_score`) là trung bình trên các mẫu phá ngẫu nhiên có hạt giống theo bàn
  (`destroy_patterns`, mulberry32): sát thương `W × (3 + kiếm bị phá) (× 2 khi đầy sức mạnh) + K`, K mất một lần trong bảy; hạ được quái
  thì đáng `Kill` theo khả năng hạ; cộng máu, nội lực, sức mạnh của viên bị phá; trừ giá nội lực (`Spend` = 0,8 giá trị nội lực, trừ khi
  thanh quá đầy, quái sắp hạ được mình hay còn bình nội lực) và nước đáp của quái trên bàn còn lại. Kỹ năng tăng chỉ số tính theo số
  kiếm thêm hay bớt trong số lượt; triệt nội lực tính theo giá trị nội lực của quái.
- **Bình**: chỉ những bình được phép (`AutoAi.Potions`):
  - bình máu: ô "Dùng bình máu khi máu dưới" bật, máu dưới ngưỡng %, chưa uống đủ số bình tối đa mỗi trận
    (`AutoPlayConfig.PotionMax`, mặc định 3; đếm ở `PotionsTaken`; game gốc chỉ một bình);
  - bình nội lực: ô "Dùng bình mana khi mana dưới" bật, nội lực dưới ngưỡng % hay [đang bơm](#trận-thường-cũng-bơm), chưa uống đủ số bình tối đa mỗi trận
    (`AutoPlayConfig.MpPotionMax`, mặc định 10), có ít nhất một chưởng dùng được.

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
`AutoActions.Choose(all, danger)` lấy việc theo thứ tự (hàng 4 và kiếm lửa: [mục dưới](#hàng-4-và-kiếm-lửa)):

1. Nước được thêm lượt (`EatRank.ExtraTurn`), trừ khi có việc gần như chắc hạ được quái. Không có thì việc đầu danh sách có điểm từ `AutoAiSpec.Actions.Urgent` (= `Kill` / 10) trở lên: nước hạ được quái, kỹ năng có từ 10% khả năng hạ
   quái, bình máu lúc nguy hiểm (`0,5 × Kill`); hay việc đầu là bình máu (máu dưới ngưỡng, điểm thấp hơn) — như `battle_actions::choose`
   của app. Rồi tới nước nổ kiếm lửa (`EatRank.FireSword`).
2. **Bình máu, bình mana** khi được phép (ô bật, thanh dưới ngưỡng %, chưa uống đủ số bình tối đa, không còn lượt thêm; bình mana còn phải [có ích](#đủ-mana-thì-tung-chưởng); hết kiếm mà [bơm đủ được chưởng](#trận-thường-cũng-bơm) thì bơm luôn), theo số bình
   mỗi trận người chơi đặt cho từng loại ở cửa sổ Tự động (mặc định tối thiểu 1, tối đa 3 bình máu, 10 bình mana; tới bản 0.1.147 bình mana cũng là 3, ai còn lưu số 3 đó được đưa
   lên 10 một lần lúc vào bản đồ, `HudPrefs.RaiseOldManaCount`):
   - trên bàn còn nước ăn được kiếm (cả kiếm lửa, cả kiếm rơi theo chuỗi) hay được thêm lượt (hàng 4 trở lên), trận tính giờ thì cả hàng 4 âm dương: chưa uống, làm việc điểm
     cao nhất (`EatFirst`). Bình tốn một lượt, uống lúc này là để quái ăn mất nước đó;
   - chưa đủ số bình **tối thiểu**: uống ngay, dù điểm thấp (bình máu trước bình mana);
   - từ tối thiểu tới **tối đa**: chỉ uống khi lợi hơn việc tốt nhất khác. Điểm của bình lúc này (`ScoredAction.Worth`) là 0,6 phần máu
     hồi (`HpPotionWorth`), hay 0,3 phần nội lực quy ra sát thương (`ManaPotionWorth`), trừ nước đáp của quái.
3. Còn lại: việc điểm cao nhất. Kỹ năng nào được chấm là việc của [chưởng tự đánh dùng](#chưởng-tự-đánh-dùng).

Máu không chịu nổi đòn mạnh nhất quái có thể đánh lượt sau (`MobThreat`) thì vẫn ăn nước được thêm lượt trước, còn lại bỏ kiếm lửa và luật 2, lấy việc điểm cao nhất: bình mana không cứu
được trận, hồi máu (bình, kỹ năng) thì có.

Từ 06/12 tới 16/12 luật 2 uống bình mana ngay khi được phép, tối đa 2 bình. Trận nào cũng bắt đầu ở 0 nội lực nên hai lượt đầu luôn là uống
bình, bỏ lại kiếm và hàng 4 cho quái (chủ game: "kiếm 4 hay 4 mana nó không ăn mà đi bơm mana").

**Mô phỏng 16/12** (trận Offline theo luật nội lực của server, quái đi theo độ khôn `[[ai_tier]]` của server; Hỏa, 9 kỹ năng cấp 4, quái
4000 máu đánh đau gấp ba, mình 2600 máu, kiếm 100 máu mỗi viên, mức Thông minh, ngưỡng 30%, 600 trận mỗi ô). Tỉ lệ thắng theo số bình mana (một bình máu mỗi trận):

| Quái | Luật cũ (2 bình) | 0–3 | **1–3** | 1–2 | 3–3 | 1–5 |
|---|---:|---:|---:|---:|---:|---:|
| Bậc 2 (cấp 11–50) | 84,0% | 94,2% | **94,0%** | 90,8% | 90,7% | 97,5% |
| Bậc 4 (cấp 101–150) | 61,2% | 80,2% | **80,7%** | 73,3% | 77,5% | 87,2% |
| Boss | 54,7% | 74,8% | **71,8%** | 67,0% | 70,8% | 81,2% |

Luật cũ có khoảng một lần mỗi trận uống bình khi trên bàn còn nước ăn kiếm, luật mới không lần nào. Mức Thường ở bậc 4: 56,2% → 81,0%.
Thêm số bình máu (bình mana 1–3):

| Quái | Một bình lúc nguy (cũ) | 0–3 | 1–1 | **1–3** | 3–3 | 1–5 |
|---|---:|---:|---:|---:|---:|---:|
| Bậc 4 | 80,7% | 85,2% | 80,5% | **87,3%** | 90,5% | 87,8% |
| Boss | 71,8% | 79,0% | 77,2% | **84,7%** | 86,5% | 86,3% |

Bảng trên đo khi bình máu sau tối thiểu chỉ uống lúc nguy. Trận thua khi đó còn khoảng 1,7 bình chưa uống, nên bình máu cũng theo
`Worth`; số đo chung ở [Trận tính giờ và lượt thêm](#trận-tính-giờ-và-lượt-thêm).

**Đánh kiểu "hai bình mana rồi chưởng"** (chủ game 16/12 hỏi cho hệ Lôi): đánh quái thường thì cài đặt sẵn có làm được (Luyện Ngục có [lựa chọn riêng](#luyện-ngục-farm-nhanh)). Chỉ tích Lôi Tiễn
Công (50 nội lực), ngưỡng mana 50%. Nhân vật Lôi chỉ có chưởng này cấp 10, 4 loại trận theo lượt, 400 trận mỗi loại, mức Thông minh:

| Ngưỡng, số bình mana | Thắng | Bình mana mỗi trận |
|---|---:|---:|
| 30%, 1–3 (mặc định) | 64,1% | 2,9 |
| 50%, 2–2 | 61,2% | 2,0 |
| 50%, 2–10 | 74,7% | 9,3 |
| 50%, 1–10 | 78,1% | 9,2 |
| 50%, 1–99 | 89,1% | 12,8 |
| 50%, 10–10, uống trước cả khi còn kiếm ăn được (thử, không dùng) | 55,9% | 10,0 |

Cho tự đánh biết đúng độ khôn của quái (thay cho `mob_ai` chung) chỉ lệch −1 đến +2 điểm nên không làm.

### Hàng 4 và kiếm lửa

Chủ game 16/12: "không ăn 4, có kiếm hỏa mà cứ ăn kiếm thường". Đo trên mô phỏng thì đúng vậy: lượt có nước được thêm lượt bị bỏ
23–33% (quá nửa là vì tung chưởng trước), lượt có kiếm lửa ăn được bị bỏ 29–43%. Điểm của hai nước thường sát nhau, và phép chấm chỉ
thấy các ô đã biết nên không thấy hết cái lợi của lượt thêm, của vụ nổ. Giờ `AutoAi.BestMove` xếp loại từng nước (`EatRank`), loại cao
thắng dù điểm thấp hơn, cùng loại thì theo điểm:

1. `Kill`: hạ được quái. Hạ ngay (`Kill`) luôn hơn nước kế mới hạ (`AutoAiSpec.KillNext`, 0,9 × `Kill`): trước 16/12, khi còn lượt thêm,
   máy tiêu hết lượt thêm rồi mới hạ, và viên mới rơi có thể làm mất nước hạ.
2. `ExtraTurn`: được thêm lượt (hàng 4 trở lên, chữ L/T). Đi trước cả chưởng, bình và bình máu lúc nguy: đi xong vẫn là lượt mình, còn
   để lại thì quái ăn mất. Chỉ việc có điểm từ `SureKill` (0,75 × `Kill`, gần như chắc hạ được quái) được đi trước. Trận tính giờ không
   có lượt thêm nên không có loại này; ở đó hàng 4 kiếm thuộc loại dưới.
3. `FireSword`: làm nổ kiếm lửa, kể cả nổ ở đợt rơi. Không được ưu tiên khi có nước kiếm thường ăn được nhiều kiếm hơn, khi máu đang
   nguy (`MobThreat`), hay khi nước đó để quái có từ 1% khả năng hạ mình lượt sau (`DeadlyReply`). Trận tính giờ: đổi xong có ngay
   hàng 4 kiếm (`AiPick.FourSwords`) cũng thuộc loại này, trừ lúc nguy, và hàng 4 được tính là nước kiếm thường khi so số kiếm.

4. `FourMana`: chỉ ở trận tính giờ, đổi xong có ngay hàng 4 âm dương (`AiPick.FourMana`), khi có chưởng để tung, thanh nội lực còn chỗ cho ít
   nhất ba viên và máu không nguy. Đi trước ba kiếm và trước bình mana. Đủ nội lực thì [tung chưởng](#đủ-mana-thì-tung-chưởng), không đi ăn.
5. `Sword`: ăn được từ 3 kiếm. Chỉ hơn các nước đổi chỗ khác (tim, âm dương, đào, viên vô ích), không đi trước chưởng; đi trước bình mana đang [bơm](#luyện-ngục-farm-nhanh) ở trận tính giờ; không áp dụng
   lúc nguy và khi nước đó để quái có nước hạ mình.

6. `Mana`: trận tính giờ, Thông minh đang bơm: ăn được từ 3 âm dương (`YinYangFirst.Any`). Farm nhanh đang bơm thì cả loại 4 cũng không có (`YinYangFirst.None`).

**Có kiếm thì ăn kiếm** (chủ game 16/12: "bàn toàn kiếm đi ăn tào lao"). Trước đó điểm của âm dương, đào, tim và nước để dành cho lượt sau có khi
cao hơn ba kiếm. Mỗi ô 5500 trận theo lượt hay 4900 trận tính giờ (tỉ lệ bỏ kiếm của Thông minh trước khi sửa đếm trên 3300 và 2940 trận):

| Mức, trận | Lượt có kiếm mà ăn thứ khác, trước | sau | Thắng trước | sau |
|---|---:|---:|---:|---:|
| Thông minh, theo lượt | 1,9% | 1 lượt | 80,7% | 81,1% |
| Thông minh, tính giờ | 10,7% | 0 | 81,9% | 81,8% |
| Thường, theo lượt | 1392 lượt | 0 | 81,1% | 80,8% |
| Thường, tính giờ | 2482 lượt | 0 | 68,5% | 68,6% |

Không tính nước thêm lượt, chưởng, bình và lúc nguy. Tỉ lệ thắng chênh trong sai số.

**Hàng 4 kiếm ở trận tính giờ** (chủ game 16/12: "có 4 nước kiếm ko ăn lại ăn 3"). Không có lượt thêm và quái không ăn mất viên, nên
máy hay ăn nước khác trước rồi để dành bốn kiếm cho nước sau. Phép so số kiếm của kiếm lửa lại bỏ sót hàng 4, nên có khi nổ kiếm lửa ăn ít
kiếm hơn. 14.700 trận tính giờ mỗi ô (49 loại trận; "bỏ 4 kiếm" là số lượt có hàng 4 kiếm mà làm việc khác, ăn ít kiếm hơn):

| Mức | Bỏ 4 kiếm trước | sau | Thắng trước | sau |
|---|---:|---:|---:|---:|
| Thông minh | 4889 | 666 | 82,0% | 81,8% |
| Thường | 1176 | 89 | 68,7% | 68,5% |

Không thắng nhiều hơn (chênh trong sai số); đổi để người chơi không thấy máy bỏ bốn kiếm.

**Hàng 4 âm dương ở trận tính giờ** (chủ game 16/12: "nước 4 mana ko tự ăn à", "ở Luyện Ngục chủ yếu mana, kiếm và chưởng"). Hàng 4 ở đó
không cho thêm lượt nên trước đây bốn âm dương bị bỏ lại cho ba kiếm, tim, đào hay bình mana. Đo mức Thông minh, 4900 trận (49 loại trận) mỗi dòng:

| Cách xếp | Lượt có 4 âm dương | Ăn | Thắng |
|---|---:|---:|---:|
| Trước | 12.684 | 26% | 81,8% |
| Dưới ba kiếm | 9.863 | 66% | 82,0% |
| **Trên ba kiếm, dưới kiếm lửa và bốn kiếm (đang dùng)** | 8.811 | 81% | 81,8% |
| Như trên, cả hàng 4 tim, đào | 9.222 | 79% | 80,6% |
| Dưới ba kiếm, cả hàng 4 tim, đào | 10.299 | 65% | 80,1% |
| Như hai cách đầu, thêm luật ba âm dương hơn tim, đào | 6.256–6.925 | 64–77% | 80,2–80,4% |

Phần không ăn là tung chưởng (967 lượt) và ăn kiếm (751). Tỉ lệ thắng không đổi; tim, đào, ba âm dương vẫn theo điểm vì ưu tiên chúng thì
thắng ít hơn.

**Mô phỏng 16/12** (cùng cách đo với [mục dưới](#trận-tính-giờ-và-lượt-thêm), 1500 trận mỗi ô, bộ số ngẫu nhiên mới; "trước" là bản đã có
mọi luật khác của trang này):

| Trận | Thông minh trước | sau | Thường trước | sau |
|---|---:|---:|---:|---:|
| Bậc 2, Hỏa | 94,7% | 96,2% | 94,7% | 95,9% |
| Bậc 4, Hỏa / Lôi / Thủy | 84,3 / 85,1 / 85,9% | 88,3 / 86,9 / 88,8% | 84,1 / 79,9 / 83,9% | 87,7 / 84,7 / 88,3% |
| Bậc cuối, Hỏa / Lôi | 80,9 / 81,3% | 82,7 / 84,6% | 75,4 / 74,4% | 83,2 / 84,3% |
| Boss, Hỏa / Thủy | 83,3 / 86,5% | 85,6 / 89,0% | 81,6 / 82,2% | 88,2 / 89,1% |
| Luyện Ngục khó, Hỏa / Lôi / Thủy | 23,0 / 74,6 / 93,1% | 21,3 / 73,8 / 93,5% | 6,4 / 58,9 / 84,6% | 7,1 / 57,9 / 84,5% |

Lượt bỏ hàng 4 còn khoảng 2% (hạ được quái ngay). Lượt bỏ kiếm lửa ở trận theo lượt còn 25–31%, quá nửa là vì ăn hàng 4 trước, còn lại là
hạ được quái, máu nguy hay nước kia cũng làm nổ kiếm lửa. Luyện Ngục không đổi đáng kể (chênh trong sai số).

Đã thử và bỏ: không học đòn hụt, tính nặng hơn lượt thêm của quái, cộng điểm cho mỗi ô bị phá (không hơn rõ).

### Đủ mana thì tung chưởng

Chủ game 16/12: "quái sắp chết rồi mà có 1 vạch mana rồi nó vẫn bơm mana tiếp", "không chưởng mà vẫn ăn mana tiếp". Một vạch là 25 nội lực,
đủ chưởng rẻ nhất nhưng vẫn dưới ngưỡng 30% nên còn được phép uống. Giá nội lực (`Spend` 0,8) thì làm nước chỉ ăn âm dương hơn điểm
chưởng: mô phỏng thấy 1,6–2,4 lượt mỗi trận như vậy. Giờ:

- **Không uống bình mana** (`AutoAi.WantsMana`) khi đã đủ nội lực cho chưởng đánh đang [để dành](#để-dành-nội-lực-cho-chưởng-mạnh), kể cả khi chưa đủ số bình tối thiểu
  và dù ngưỡng % đặt cao. Quái còn không quá 10 kiếm máu (`DyingMobSwords`) thì cũng không uống, trừ khi [đang bơm để tung chưởng](#trận-thường-cũng-bơm).
- **Không đi ăn thêm âm dương** khi đã đủ nội lực: nước tốt nhất chỉ ăn âm dương, không kiếm, không thêm lượt thì tung chưởng đánh có điểm
  cao nhất khi không tính giá nội lực (`AutoActions.Spent`).

Mô phỏng 16/12 (1200 trận mỗi ô, sáu trận khó): 85,1% → 85,3%, lượt uống bình khi đủ nội lực từ 0,03–0,06 mỗi trận về 0, lượt chỉ ăn âm dương còn
khoảng 0,01. Đặt ngưỡng bình mana 70%: 84,1% → 85,4%. Mức "sắp chết" 0–15 kiếm cho tỉ lệ thắng như nhau, lấy 10 để đỡ tốn bình.

### Trận thường cũng bơm

Chủ game 17/12: "cả ở đánh thường, bật số lượng mana rồi nó không chịu bơm mà ăn nước nào ấy". Tích ô bình mana, thiếu nội lực cho chưởng đánh đang
[để dành](#để-dành-nội-lực-cho-chưởng-mạnh), số bình còn được uống (tối đa mỗi trận, số trong túi) đủ lên tới giá chưởng và trên bàn hết nước ăn kiếm, hết nước được thêm
lượt: uống bình tới khi đủ rồi tung (`AutoAi.CanPump`). Lúc đó bỏ qua ngưỡng %, số bình tối thiểu, luật quái sắp chết, và còn lượt thêm cũng uống (bình tốn một lượt
như đổi viên). Bình máu và lúc máu nguy vẫn theo luật cũ. Không đủ bình thì về [luật của người chơi](#luật-của-người-chơi). Mục "Luyện Ngục" không đổi trận thường.

Trước đó mỗi trận có 1,6–5,8 lượt thiếu nội lực, hết kiếm mà đi ăn tim, đào. Lý do: nội lực trên ngưỡng 30% mà chưởng giá 50; quái còn dưới 10 kiếm máu (quái nhỏ thì là cả
trận); đã đủ số tối thiểu mà bình "không lợi hơn". Mô phỏng 17/12 (trận theo lượt, quái đi theo độ khôn `[[ai_tier]]`, ba hệ, 2700–3600 trận mỗi ô; dòng Lôi 400), trước → sau, tối đa 10 bình:

| Quái (máu tính bằng kiếm) | Thắng | Lượt của mình | Bình mana |
|---|---:|---:|---:|
| 7 kiếm, đánh nhẹ | 100 → 100% | 5,9 → 4,5 | 0,5 → 1,1 |
| 20 kiếm, boss đánh rất đau | 74,4 → 80,9% | 10,7 → 8,9 | 1,3 → 1,9 |
| 45 kiếm, bậc 4 đánh đau | 87,4 → 90,0% | 18,6 → 16,1 | 1,8 → 2,6 |
| 60 kiếm, boss | 79,1 → 82,1% | 22,0 → 19,8 | 2,0 → 2,9 |
| 80 kiếm, bậc 4 | 82,3 → 83,9% | 28,0 → 25,0 | 2,2 → 3,2 |
| 45 kiếm, Lôi chỉ tích Bách Lôi Uy Vũ (50 nội lực) | 88,5 → 95,2% | 20,6 → 14,5 | 1,4 → 3,2 |
| 45 kiếm đánh đau hơn, Lôi để trống ô chưởng (Xích Lôi Công, Kim Cang Hộ Thể, Bách Lôi Uy Vũ cấp 10), 3000 trận | 68,5 → 83,2% | 21,8 → 16,2 | 2,1 → 3,2 |

Giữ tối đa 3 bình thì chỉ nhanh hơn chút, tỉ lệ thắng gần như cũ.

**Chọn chưởng để dành có tính bình**: `ManaPlan` biết còn được uống bao nhiêu bình, mỗi bình tốn một lượt (`Plan.DrinkTurns`; trận tính giờ 0,5, `TimedDrinkTurns`). Không tính thì nó
tưởng phải đổi viên mới đủ nội lực nên chọn chưởng rẻ: dòng cuối của bảng chỉ lên 72,1%. Chỗ duy nhất đo thấy kém đi: Hỏa Cầu và Thiên Hỏa Kích cấp 10 gặp boss 20 kiếm đánh rất đau,
78,6 → 75,2%, bằng lúc chưa biết bơm. Luôn tính giá nội lực cho chưởng hồi máu thì ngang (±0,12 điểm, 45–70 loại trận): không đổi.

### Luyện Ngục: Farm nhanh

Mục **"Luyện Ngục"** của cửa sổ Tự động (chủ game 16/12), dưới mục Bình máu, mana, chọn một trong hai, dùng cho mọi trận tính giờ (Luyện Ngục,
Bạch Hổ). Prefs `auto_fast_farm`, `AutoPlayConfig.FastFarm`:

- **"Thông minh: tiết kiệm bình mana"** (mặc định): ăn kiếm, kiếm lửa và âm dương trên bàn trước, hết mới uống bình.
- **"Farm nhanh: bơm mana rồi tung chưởng"**: ăn kiếm, kiếm lửa trước, hết kiếm là uống bình, không đi ăn âm dương.

Thứ tự mỗi lượt (chủ game 17/12, `AutoActions.Choose` với `timed`, `pump`; loại nước đổi viên theo `EatRank`, `YinYangFirst`):

1. Việc hạ được quái, rồi bình máu khi máu dưới ngưỡng và [đòn kế có thể giết mình](#máu-ở-trận-tính-giờ).
2. Bốn kiếm, nổ kiếm lửa, kể cả khi đã đủ nội lực.
3. Đủ nội lực: tung chưởng đánh đang để dành (`ManaPlan` trong các chưởng tích, tính cả số bình còn được uống, mỗi bình nửa lượt). Tung xong còn đủ thì tung tiếp. Tích một
   chưởng thì chỉ bơm và tung đúng chưởng đó; tích nhiều thì chọn chưởng hạ quái nhanh nhất.
4. Thông minh: hàng 4 âm dương.
5. Ba kiếm.
6. Thông minh: ba âm dương.
7. Uống bình mana tới khi đủ giá chưởng, bỏ qua ngưỡng % và số tối thiểu (`AutoAi.CanPump`).

Không uống khi bỏ tích ô bình mana, hay khi số bình còn được uống (tối đa mỗi trận, số trong túi) không đủ lên tới giá chưởng. Lúc đó cả hai lựa chọn
ăn bốn âm dương trước ba kiếm như cũ, rồi theo điểm; đủ nội lực thì vẫn tung chưởng ngay. Thông minh lúc máu nguy mà không uống được bình máu thì theo điểm (có thể đi ăn tim).

- **Hỏa Kiếm Thuật**: chỉ tích nó, không tích chưởng đánh nào, thì tự đánh bơm để tung nó (`ManaPlan.Fire`), sau bốn kiếm và kiếm lửa có sẵn trên
  bàn vì đó là thứ nó vừa tạo ra. Có chưởng đánh thì không dùng Hỏa Kiếm Thuật. Chỉ tích chưởng hồi máu, tăng chỉ số thì không có gì để bơm: dòng dưới dải chưởng
  báo đỏ "Farm nhanh cần tích ít nhất một chưởng gây sát thương." (`AutoState.NoPumpPicked`).

Chọn Farm nhanh thì ô bình mana tự tích, số bình máu và bình mana tối đa lên ít nhất 10 (`AutoPlaySpec.PotionCount.FastMax`; đang cao hơn thì giữ, sau đó sửa thấp xuống
được): chưởng 50 nội lực tốn 2 bình, tối đa 3 bình chỉ tung được một lần. Bỏ tích ô bình mana thì mục này về Thông minh. Dưới mỗi lựa chọn có lời giải
thích; dưới nữa, cùng mục, là ô [Tự đổi nhẫn Luyện Ngục khi hỏng](auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục).

**Quái chỉ bằng vài kiếm vẫn bơm** (video chủ game 17/12: cấp 99, mỗi kiếm 417 máu, Hỏa Hồng Trư 2608 máu). Luật "quái còn không quá 10 kiếm máu thì không uống" đếm theo kiếm, mà con
quái đầy máu chỉ bằng 6,3 kiếm, nên cả trận không được uống bình nào: hết kiếm là đi ăn đào, tim, âm dương. Giờ đang bơm thì bỏ luật đó. Giây mỗi trận, nhịp thường, 1440 trận mỗi ô, kiếm
417 máu, đòn 8%, thắng đều 100% (số trong ngoặc: bình mana mỗi trận):

| Máu quái (kiếm) | Bản 11/12 | Thông minh 0.1.147, 3 bình | Farm nhanh 0.1.147, 10 bình | **Thông minh, 10 bình** | **Farm nhanh, 10 bình** |
|---:|---:|---:|---:|---:|---:|
| 4 | 9,6 (2,0) | 13,3 (0,4) | 11,8 (0,7) | 11,8 (0,5) | 9,7 (0,9) |
| 7 | 12,2 (2,0) | 19,3 (0,4) | 17,3 (0,8) | 15,3 (1,0) | 12,6 (1,4) |
| 10 | 15,1 (2,0) | 24,9 (0,5) | 22,2 (0,9) | 18,4 (1,2) | 15,3 (1,7) |
| 20 | 26,1 (2,0) | 28,8 (1,6) | 24,2 (2,3) | 26,8 (1,9) | 22,7 (2,5) |
| 40 | 46,1 (2,0) | 43,1 (1,9) | 34,1 (3,1) | 38,7 (2,5) | 33,5 (3,2) |

Bản 11/12 uống hai bình ngay đầu trận rồi tung, nên đánh quái nhỏ nhanh; quái lớn thì hết hai bình là chậm. Hạ ngưỡng 10 kiếm xuống 6, 4, 3, 2 đều chậm hơn bỏ hẳn.

**Mô phỏng 17/12, tính bằng giây** ([nhịp tự chơi](battle-skills.md#nhịp-tự-chơi-trận-tính-giờ) như mọi trận: đổi viên khoảng 3,9 s, chưởng 3,2 s, bình 1,9 s; quái đánh một đòn mỗi 25–31 s, mỗi đòn 8% máu mình):

| Cách | Giây mỗi trận |
|---|---:|
| Thông minh | 99–107 |
| Farm nhanh cũ (16/12: hết kiếm mới bơm), tối đa 3 / 10 bình | 83 / 68–69 |
| **Farm nhanh, tối đa 3 / 10 bình** | 83 / **63** |
| Farm nhanh chỉ tích Hỏa Kiếm Thuật, 10 bình: cũ → mới | 190 → 109 |

Cùng ngày, thêm việc [học sát thương kiếm từ chưởng đầu tiên](#học-giá-trị-quân) và tính số bình khi chọn chưởng để dành (10 bình, đòn 15%, 80 trận mỗi loại):

| Trận | Trước | Sau |
|---|---:|---:|
| Trung bình mọi loại | 64,1 s | 58,0 s |
| Quái trâu | 106,8 s | 96,3 s |
| Tích chưởng 25 và 50 nội lực cấp 10, Hỏa / Lôi / Thủy | 68,3 / 80,0 / 68,2 s | 56,0 / 50,3 / 56,0 s |
| Chưởng toàn cấp 1, quái trâu so với sức mình | 192,0 s | 194,6 s |

Các bảng trên đo với thứ tự trước đó (chưởng trước cả bốn kiếm, bơm trước ba kiếm; Thông minh chỉ bơm dưới ngưỡng %). Đo lại với thứ tự đang dùng, 72 loại trận, 30 trận
mỗi loại, "trước" là bản đã ăn bốn kiếm trước chưởng:

| Cách, số bình tối đa, đòn của quái | Giây, trước | sau | Thắng, trước | sau | Bình mana, trước | sau |
|---|---:|---:|---:|---:|---:|---:|
| Thông minh, 3 bình, đòn 15% | 103,2 | 91,8 | 99,9% | 100% | 1,4 | 2,0 |
| Thông minh, 10 bình, đòn 15% | 101,6 | 77,4 | 99,9% | 100% | 1,6 | 3,1 |
| Thông minh, 10 bình, đòn 40% | 96,7 | 81,3 | 84,6% | 90,9% | 1,3 | 2,6 |
| Farm nhanh, 3 bình, đòn 15% | 82,4 | 84,2 | 99,9% | 99,9% | 2,4 | 2,4 |
| Farm nhanh, 10 bình, đòn 15% | 61,3 | 66,9 | 100% | 100% | 3,6 | 3,5 |
| Farm nhanh, 10 bình, đòn 40% | 60,1 | 65,7 | 98,1% | 98,0% | 3,7 | 3,5 |

Farm nhanh chậm hơn bản nhanh nhất từng đo (57 s: chưởng trước bốn kiếm, bơm trước ba kiếm) vì đổi viên lâu hơn uống bình và chưởng; chủ game chọn ăn kiếm trước.

Đo lại thứ tự với nhịp ngắn chỉ có ở [bản 0.1.147](battle-skills.md#nhịp-tự-chơi-trận-tính-giờ) (2160 trận mỗi ô, 10 bình mana, đòn 15%; giây Farm nhanh / Thông minh): đang dùng 49,3 / 54,0; chưởng trước
bốn kiếm 47,0 / 51,0; bơm trước ba kiếm 46,8 / 47,2; cả hai 43,8 / 44,1. Thắng đều 100%.

Tỉ lệ thắng của Farm nhanh 10 bình không kém cách cũ: đòn 25% máu 99,1 → 99,4%; đòn 40% máu 97,0 → 97,1%, thêm quái trâu 91,4 → 92,4%. Bản 16/12 đo bằng số lượt nên thấy bơm trước khi
hết kiếm không lợi; tính bằng giây thì uống bình nhanh gấp đôi đổi viên, nên bơm trước ba kiếm nhanh hơn.

Đánh quái thường không có lựa chọn này và chọn nước y như trước khi có nó (so 146.176 lượt của 2400 trận theo lượt: không lệch nước nào): quái ăn mất kiếm trong lúc mình uống. Thử với nhân vật Lôi ở bảng [Luật của người chơi](#luật-của-người-chơi):
tối đa 3 bình thắng 64,1% còn 56,4%, 10 bình còn 54,8%.

### Máu ở trận tính giờ

Quái ở trận tính giờ không đi viên, chỉ đánh một đòn mỗi 25–31 s (luật server: game-server/docs/rules/battle.md#trận-tính-giờ). Giữa hai đòn mình đi 6–10 nước, nên máu chỉ đáng giữ khi
đòn kế có thể giết mình:

- `AutoAi.Observe` học đòn đó (`KBlow`, trung bình các đòn trúng, nhớ qua các trận theo tên quái). `MobThreat` lấy đòn trung bình × 1,6 (`TimedWorstBlow`: chí mạng ×
  1,5 và chút dao động). Trước đây đòn theo giờ không được đưa vào học, tự đánh luôn đoán quái chỉ đánh 8 máu mỗi kiếm.
- **An toàn** (`AutoAi.Safe`): máu còn hơn đòn nặng nhất đó. Chưa thấy đòn nào của loại quái này thì tính là an toàn khi còn hơn nửa máu (`TimedSafeShare`).
- Đang an toàn: tim đáng 0 và chưởng hồi máu không được dùng khi có chưởng đánh. Bình máu cũng chưa uống dù máu dưới ngưỡng %.
- Hết an toàn, có tích ô bình máu: uống khi máu dưới 70% (`TimedPotionPct`; người chơi đặt ngưỡng cao hơn thì theo người chơi), bình hồi nhiều nhất trước. Số bình còn được uống mà không đủ để chịu
  nổi một đòn trung bình thì không uống (`AutoAi.Saves`), khỏi phí lượt. Không uống được thì Thông minh theo điểm, hồi máu trước; Farm nhanh giữ đúng thứ tự thường ngày (kiếm, bơm mana, tung
  chưởng; `AiStrategy.Race`), vì hạ quái sớm cứu mình chắc hơn ba tim.
  Đo: lúc nguy mà bỏ kiếm, bơm và chưởng luôn thì thắng nhiều hơn một chút ở quái đánh đau (10.800 trận mỗi ô: đòn 40% máu, không dùng bình máu 93,4% so với 91,9%; đòn 60% máu, có
  bình 89,4% so với 87,0%; đòn 25% máu như nhau), nhưng người chơi thấy máy bỏ bốn kiếm.

Mô phỏng 17/12 theo đòn trung bình của quái (2160 trận mỗi ô, bình hồi 25% máu, ngưỡng bình máu 50%, tối đa 10 bình mana; giây mỗi trận, tỉ lệ thắng):

| Đòn | Farm nhanh, 3 bình máu | 10 bình máu | Thông minh, 3 bình máu | 10 bình máu |
|---|---:|---:|---:|---:|
| 15% | 68,1 s, 100% | 68,1 s, 100% | 76,3 s, 100% | 76,3 s, 100% |
| 25% | 67,5 s, 99,4% | 67,9 s, 100% | 76,1 s, 99,3% | 76,7 s, 100% |
| 40% | 68,3 s, 98,0% | 70,8 s, 99,4% | 77,9 s, 93,5% | 80,8 s, 99,2% |
| 60% | 64,8 s, 87,2% | 71,3 s, 98,0% | 71,8 s, 75,0% | 85,8 s, 89,5% |

Farm nhanh mà tối đa 3 bình mana thì 86,5 s ở đòn 15%. Nhịp ngắn của bản 0.1.147 nhanh hơn khoảng 20 s mỗi trận, chủ game bỏ.

Mô phỏng 17/12 bỏ bình máu lúc an toàn (720–960 trận mỗi ô, ngưỡng 50%): thời gian và tỉ lệ thắng như cũ trong sai số (lệch nhiều nhất 0,3 điểm), quái dai đòn 15% đỡ nửa số bình máu ở Thông minh (0,4 → 0,2).

### Để dành nội lực cho chưởng mạnh

Trước đây chưởng nào đủ nội lực thì được chấm, nên gần như lúc nào chưởng 25 nội lực cũng được tung trước và thanh không bao giờ lên tới
50, 75, 100. Giờ mỗi lượt `ManaPlan.Pick` chọn **một** chưởng đánh để dành:

- Với từng chưởng đánh được dùng (đã học, được tích, vừa thanh nội lực), thử "đổi viên tới khi đủ nội lực rồi tung", từ máu quái và nội lực
  lúc này, đếm số lượt tới khi quái chết. Lấy chưởng ít lượt nhất.
- Sát thương một lần tung = (3 + số kiếm bị phá) × kiếm + K × 6/7, cộng máu của tim bị phá và máu hút. Số viên bị phá ước theo số ô: mỗi ô cho
  0,17 viên mỗi loại (`PiecePerCell`, đo 300 bàn ngẫu nhiên mỗi chưởng, đúng từ 6 đến 40 ô), không thử trên bàn nên không tốn thời gian.
- Một nước đổi viên tính 1 kiếm, 1 âm dương; trận tính giờ 3,5 kiếm vì không sợ quái đáp (`SwapSwords`, `TimedSwapSwords`).
- Giá trị âm dương và luật bình mana ở mục trên tính theo chưởng này. Vì vậy có lúc đang 25 nội lực mà tự đánh vẫn ăn âm dương hay uống bình:
  nó đang để dành. Muốn tung chưởng rẻ ngay thì chỉ tích chưởng đó.
- Chưởng đánh khác vẫn được tung khi một lần tung có thể hạ quái (máu quái ≤ 4 kiếm + K). Kỹ năng hồi máu, tăng chỉ số, kiếm lửa, hút nội lực
  không đổi.

- **Chưởng phụ trợ không được ăn mất phần để dành**: kỹ năng tăng chỉ số và hút nội lực luôn bị trừ đủ giá nội lực theo chưởng đang để dành
  (`SkillScore`), kể cả trận tính giờ hay khi còn bình. Miễn giá thì chúng được tung mỗi khi vừa đủ, thanh không bao giờ lên tới giá của
  chưởng mạnh: Đại Lực Công + Hỏa Phụng Liêu Nguyên ở trận tính giờ thắng 0%, tính giá thì 86%. Vì vậy khi có chưởng đánh, tự đánh hầu như
  không dùng chưởng tăng chỉ số. Chỉ tích chưởng phụ trợ thì nó vẫn được dùng.

**Mô phỏng 16/12** (đúng các file `Core/Ai` của game; trận khó; ngưỡng bình máu 50%; 200–300 trận mỗi loại; trước → sau, gồm cả
[trận tính giờ](#trận-tính-giờ-và-lượt-thêm) nhìn hai nước):

| Trận | Thông minh | Thường |
|---|---:|---:|
| Theo lượt, trung bình 20 loại trận | 89,7 → 92,5% | 90,6 → 92,0% |
| Tính giờ, trung bình 16 loại trận | 75,9 → 94,6% | 63,3 → 85,1% |
| Tính giờ, bộ chưởng có kỹ năng phụ trợ (9 loại) | 50,7 → 92,7% | 25,4 → 73,5% |
| Luyện Ngục khó, Hỏa (ít máu) / Lôi | 24,0 / 70,0 → 45,0 / 95,5% | 8,0 / 56,0 → 11,0 / 85,7% |

Quét thêm 48 bộ chưởng ngẫu nhiên: trung bình hơn ở cả hai mức (63,8 → 67,9%, 57,5 → 60,0%). Trận theo lượt của nhân vật cấp thấp gần như
không đổi (hơn kém 1–2 điểm tùy hệ). Còn kém trước: mức Thường, trận tính giờ, chỉ có Hỏa Cầu cấp thấp và Dung Nham Địa Ngục cấp 20
(46 → 34%); mức Thông minh cùng bộ đó không kém. Đã thử và không đổi: tính đủ giá cho Hỏa Kiếm Thuật (không hơn), tính giá cho kỹ năng hồi máu
(kém đi), số kiếm mỗi nước của trận tính giờ 1–2,5 thay cho 3,5 (kém hơn ở cả hai mức).

### Ngưỡng bình máu

Mặc định uống bình máu khi máu dưới **50%** (`TreeAuto.DefaultHpPct`), trước 16/12 là 30%; bình mana vẫn 30%. Bấm Bắt đầu thì
ngưỡng lưu theo bản đồ, nên bản đồ đã từng bật tự động vẫn giữ số cũ (thường là 30%); muốn 50% thì sửa ô rồi bấm Bắt đầu. Trong các hằng số đã dò, đây là chỗ duy nhất còn đổi tỉ lệ thắng rõ ràng; các số khác đổi lên hay xuống đều không hơn
quá sai số.

Mô phỏng 16/12 (1000 trận mỗi ô, trận khó, tối đa 3 bình máu), 30% → 50%:

| Trận | Thông minh | Thường | Bình máu mỗi trận (Thông minh) |
|---|---:|---:|---:|
| Bậc 2, Hỏa | 95,0 → 98,2% | 95,5 → 97,9% | 0,4 → 0,7 |
| Bậc 4, Hỏa / Lôi / Thủy | 88,7 / 86,4 / 89,6 → 93,1 / 91,7 / 93,1% | 88,5 / 86,1 / 89,2 → 93,9 / 90,6 / 93,9% | 0,8–1,0 → 1,3–1,5 |
| Bậc cuối, Hỏa / Lôi | 88,1 / 81,5 → 90,9 / 86,4% | 86,9 / 82,1 → 90,3 / 87,5% | 1,1 / 1,4 → 1,7 / 2,0 |
| Boss, Hỏa / Thủy | 91,8 / 85,7 → 93,4 / 92,0% | 90,5 / 86,4 → 92,7 / 92,4% | 0,6 / 0,9 → 1,1 / 1,5 |
| Luyện Ngục khó, Hỏa / Lôi / Thủy | 21,6 / 75,1 / 94,2 → 21,6 / 75,8 / 94,3% | 7,9 / 57,9 / 84,3 → 7,9 / 58,2 / 84,4% | 2,4–3,0 → 2,8–3,0 |
| Quái dễ | 100 → 100% | 100 → 100% | 0 → 0 |

Đặt 60–70% thì thắng thêm 1–1,5 điểm nữa nhưng tốn thêm 0,2–0,35 bình mỗi trận, nên mặc định dừng ở 50%.

Bộ mô phỏng ở mục này đã sửa cho khớp máy chủ: Hỏa Kiếm Thuật gây sát thương theo số kiếm nổ, và có đủ hút máu, hút nội lực, giảm sát
thương, tăng sát thương. Bản trước tính Hỏa Kiếm Thuật gây 0 sát thương, nên số ở các mục khác không so thẳng với bảng này.

### Trận tính giờ và lượt thêm

`AiStrategy.For(trận tính giờ, lượt thêm còn lại)`, phần sau một nước chấm ở `AutoAi.Rest`:

- **Còn lượt thêm** (`BattleFlow.TurnsLeft` > 0): đi xong nước này vẫn tới lượt mình, nên không trừ nước đáp của quái mà cộng nước tốt
  nhất kế tiếp; mỗi lượt để dành sau đó đáng 2 kiếm (`BankedTurnSwords`).
- **Vừa kiếm được lượt thêm** (hàng 4 hay nổ kiếm lửa ở nước này, chưa có lượt để dành): cộng nước tốt nhất kế tiếp, rồi trừ nước đáp của
  quái sau nước đó (chấm trên bàn trước nước kế, vì chưa biết viên rơi xuống). Trước bỏ qua nước đáp này nên điểm hàng 4 cao hơn thật khi bàn sau đó hở cho quái. Chưởng làm nổ ra lượt thêm tính cùng
  cách (`AutoActions.FireValue`). Mô phỏng hơn 0,1–0,4 điểm, trong sai số.
- **Trận tính giờ** (`BattleStart.Kind` = 1: Luyện Ngục, Bạch Hổ): quái không đi viên, lượt luôn của mình. Không trừ nước đáp, hàng 4
  không được thêm gì, chưởng không tính giá nội lực. Máy nhìn **hai** nước kế (`AutoAi.BestNextTwo`): mỗi nước đáng thêm 0,7 nước
  tốt nhất sau nó (`TimedFollow`; `FOLLOW` của Rust là 0,5 và chỉ nhìn một nước). Nước thứ hai chỉ tìm sau 2 nước điểm cao nhất
  (`TimedSecondMoves`): nhìn 3 hay 4 nước thắng như nhau (81,2 / 81,6 / 81,3%) mà chậm hơn 30–60%.
  Bình máu, bình mana theo cùng luật tối thiểu, tối đa.

**Mô phỏng 16/12** (như trên, thêm đòn hụt 12% hai bên, chí mạng 15% của mình, máu quái tăng để trận khó hơn; mức Thông minh, 800 trận mỗi
ô, bộ số ngẫu nhiên khác bộ dùng để dò hằng số). "Trước" là luật ở mục trên, đã có tối thiểu 1, tối đa 3:

| Trận | Trước | Sau |
|---|---:|---:|
| Bậc 4, hệ Hỏa / Lôi / Thủy | 82,4 / 79,1 / 81,9% | 87,0 / 82,6 / 85,5% |
| Bậc cuối, Hỏa / Lôi | 74,0 / 71,1% | 78,2 / 80,6% |
| Boss, Hỏa / Thủy (không bình mana) | 81,8 / 79,5% | 84,8 / 84,1% |
| Luyện Ngục khó, Hỏa / Lôi / Thủy | 0,5 / 12,2 / 34,6% | 15,6 / 65,5 / 85,1% |
| Luyện Ngục dễ: số lượt để hạ quái | 75,2 | 66,6 |

Cùng bộ trận này, mức Thường từ 63,2% lên 74,0% trung bình. Ngưỡng bình máu ở các bảng này là 30%; mặc định nay
là 50%, xem [Ngưỡng bình máu](#ngưỡng-bình-máu). Đã thử và không dùng: đánh thử ngẫu nhiên nhiều lượt rồi chọn nước thắng nhiều nhất (kém 6–10 điểm vì nhiễu), lấy trung
bình trên nhiều kiểu viên rơi xuống (hơn không quá 1 điểm, tốn gấp 3–10 lần thời gian tính), nhìn thêm nước của mình sau nước đáp của quái
(không hơn).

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

Trong các chưởng được dùng, tự đánh tự chọn chưởng để dành nội lực ([mục trên](#để-dành-nội-lực-cho-chưởng-mạnh)); không có chưởng người chơi đặt
ưu tiên. Test:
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
- Được đi tiếp: 1 kiếm. Nước của mình thay bằng nước tốt nhất sau nó; nước đáp của quái được thêm lượt vẫn tính 1 kiếm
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
- Trận tính giờ chưa ăn kiếm lần nào mà đã tung chưởng (Farm nhanh gần như chỉ tung chưởng): đoán sát thương mỗi kiếm từ chưởng đầu tiên, bằng (sát thương − K × 6/7) / (3 + số kiếm ước
  được phá) (`ManaPlan.Swords`). Không có số này thì máy tưởng mỗi kiếm chỉ 10 máu và luôn chọn chưởng 25 nội lực dù đã tích cả chưởng mạnh. Mô phỏng 17/12 (Farm nhanh, 10
  bình): tích chưởng 25 + 50 nội lực cấp 10 nhanh hơn rõ (bảng ở [Farm nhanh](#luyện-ngục-farm-nhanh)); Thông minh không đổi (trong 0,5 s).
- Sát thương kỹ năng của quái: trung bình các lần đã thấy (của mình thì lấy từ mô tả kỹ năng, mục trên).
- Đòn theo giờ của quái ở [trận tính giờ](#máu-ở-trận-tính-giờ): trung bình các đòn trúng (`BattleFlow.OnBlow` gọi `Observe`).
- Kỹ năng tăng chỉ số mình vừa dùng: nhớ số nước còn hiệu lực, đếm như máy chủ: trận theo lượt mỗi lượt của mình trôi 2 nước (mình và quái), trận
  tính giờ chỉ 1 vì quái không đi. Chưa hết thì không dùng lại. Cách chấm (`SkillScore`) cũng theo đó: trận tính giờ được trọn số nước.

**Nhớ qua các trận** (Memory của runner_v3): `AutoAi.Meet(nhân vật, quái)` (BattleController gọi khi vào trận) nạp những gì các trận
trước trong phiên đã thấy và học thêm vào đó: giá trị của mình theo nhân vật (`me:<tên>.<loại>`), sát thương mỗi kiếm của mình theo loại
quái (`me:<tên>><quái>.0`), giá trị của quái theo tên (`<quái>.<loại>`). Không có thì mỗi trận lại đoán kiếm quái = 8: thử Online, quái
thật đánh 12 một kiếm, trận sau vào với 31 HP thì tưởng an toàn, uống bình mana thay vì bình máu rồi chết. Test và mô phỏng không gọi
`Meet` nên không nhớ (kết quả không đổi theo thứ tự test).

### Quên dần

Nhớ nhiều nhất 60 viên mỗi loại, 10 lần tung với sát thương kỹ năng (`AutoAiSpec.Remembered`, `AiMemory.Add`): quá mức thì giữ trung bình
mà giảm số viên về đó, nên điều cũ nhẹ dần. Trước đây nhớ hết cả phiên: đánh cả buổi rồi thay đồ thì phải đánh thêm cả buổi số liệu mới đúng,
hoặc phải mở lại game. Giờ đúng lại trong khoảng hai trận.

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
- Chọn chưởng để dành bằng `ManaPlan` ở mọi trận, theo máu quái còn lại; `plan_skill` của Rust chỉ dùng ở trận tính giờ. Không có thưởng viên EXP / vàng (`bonus`), hệ số đồ `skill_mult` / `hit_mult` (= 1).
- Bình: không có "giữ lại N bình trong túi" (`hp_potion_keep`); số bình mỗi trận theo người chơi đặt; lọc thêm theo ngưỡng %
  của cửa sổ (Rust không có ngưỡng).
- Bàn 8×8 của bản làm lại, nên mẫu phá không trùng từng số với Rust (7×7).
- Triệt tiêu nội lực: trừ X% nội lực **tối đa** (không dưới 0) như game gốc đo được và server làm; Rust tính X% nội lực đang có.
- Không uống bình khi còn lượt thêm (luật của server bản làm lại).

## Cửa sổ Tự động

Không có chỗ chọn mức (bỏ 16/12, [Một mức](#một-mức-thông-minh)). Mock: `hud-auto-skill` (cuộn tới mục Chưởng, thấy cả mục Bình máu, mana),
`hud-auto-mana` (đã tích bình mana, cuộn xuống đáy).

Mục **"Chưởng tự đánh dùng"** (06/12 "Chưởng ưu tiên" chọn một; tích nhiều từ 11/12) nằm ngay dưới danh sách quái, dựng như dải kỹ năng của 1.2.0 (`HudAutoSpec.Skill`): tiêu đề, gợi ý hai dòng,
dải icon các kỹ năng đã học (icon 42 bước 52, ô ở `skill` + hệ như tab Kỹ năng, ô tích 24 giữa dưới icon cách 4; 9 icon vừa rộng 460),
dòng "Đã chọn: …, cần N thành nội lực." (một chưởng), "Đã chọn N chưởng: tự đánh chỉ dùng các chưởng này." (nhiều) hay "Chưa chọn: tự
đánh tự cân mọi chưởng đã học.". Tích nhiều được, chạm lại thì bỏ (`AutoState.PickSkill`, danh sách giữ thứ tự đã học); ghi thẳng vào
`AutoPlayConfig.Skills` (lưu cùng cài đặt của bản đồ khi Bắt đầu, `AutoSettings`: ô kỹ năng là các mã cách dấu phẩy, −1 khi không tích;
chuỗi cũ một mã đọc như danh sách một phần tử). Mỗi lần tích hay bỏ còn lưu ngay cho riêng nhân vật ở bản đồ đó (`HudPrefs.SaveAutoSkills`, khoá `auto_skills_<ID nhân vật>_<bản đồ>`, "-1" là đã bỏ tích hết): Đánh hộ dùng được
mà không cần Bắt đầu, và hai nhân vật khác hệ trên một máy không dùng lẫn chưởng của nhau. Nhân vật chưa tích lần nào ở bản đồ thì theo cài đặt của bản đồ. Chưa học kỹ năng nào thì chữ "Chưa học kỹ năng nào." và bỏ tích hết. Màn dọc: cửa sổ cao gần
hết stage 1068 (`HudAutoSpec.Portrait.ContentH`), lúc chưa mở thêm ô nào thì gần như thấy cả cột (988).

Ô bình mana và số bình mỗi trận thì lưu prefs (`auto_mp_potion`, `auto_mp_pct`, `auto_hp_min`, `auto_hp_max`, `auto_mp_min`,
`auto_mp_max`, `auto_fast_farm`) và đưa vào `AutoPlay.Settings` (`MpPotion`, `MpPotionPct`, `PotionMin`, `PotionMax`, `MpPotionMin`, `MpPotionMax`, `FastFarm`;
`HudPrefs.ApplyPotions`) khi tích, khi gõ xong ô số bình, khi Bắt đầu và lúc vào trận (`BattleController`, cùng lúc đặt `AutoAi.Tree`). `BattleFlow` đọc cùng
`AutoPlay.Settings` ở cả Offline lẫn Online.

## Mô phỏng

Test `AutoAiTests.Simulated_win_rate_is_far_above_random_play` đánh trận Offline không giao diện (`Tests/EditMode/AutoAiSim.cs`, gọi đúng
`AutoAi.Decide` như `BattleFlow`), cùng bộ hạt giống cho tự đánh và tự chơi cũ; quái chọn nước theo `mob_ai`, dùng kỹ năng nửa số lần khi đủ nội lực.
Nhân vật 130 HP của bản Offline, hệ Hỏa, đã học Hỏa Cầu cấp 4, Hỏa Kiếm cấp 2, Liệt Hỏa Chi Kiếm cấp 1, Thiên Hỏa Kích cấp 1
(`OfflineBattleSpec.Learned`); túi 4 Hoàn Linh Dược, 2 Kim Đan Dược; bình máu và bình mana bật, ngưỡng 30%. "Ngẫu nhiên" là tự chơi
cũ.

| Quái | Trận | Ngẫu nhiên (cũ) | Thường | Thông minh |
|---|---|---|---|---|
| 350 HP | 120 | 16,7% | 100% | 99,2% |
| 1000 HP | 200 | 0% | 87,5% | 90,0% |

(Unity Editor 2022.3, 04/12 sau khi port `best_action` và thêm bình máu lúc nguy hiểm; ngay sau khi port, trước luật đó: 84,5% / 86,5%. Trước đó, 03/12: Thường một nước 99,2% / 67,5%, Siêu cấp 100% / 86,0%; nên
Thường mới thắng quái dai hơn hẳn Thường cũ, Thông minh ngang Siêu cấp cũ. Test đòi tự đánh hơn tự chơi cũ
ít nhất 30 điểm.)

Thời gian tính một lượt (Unity Editor, Mac): trung bình khoảng 1 ms, lâu nhất khoảng 6–12 ms (lượt có nhiều kỹ năng đủ nội lực). `PlayAuto`
chạy một lần mỗi lượt của mình (khi `AutoDelay` về 0), không chạy mỗi tick.

## Mã nguồn

- `games/Assets/Games/Core/Ai/AutoAi.cs`: cách chấm, tìm nước, học giá trị, bình được phép, `Decide`; cài đặt `IBattleAdvisor`
  (`Core/Battle/Rules/IBattleAdvisor.cs`) mà `BattleFlow` nhận qua constructor.
- `games/Assets/Games/Core/Ai/AutoActions.cs`: `best_action`, `skill_score`, `skill_effect`, `destroy_patterns`, mulberry32.
- `games/Assets/Games/Core/Ai/ManaPlan.cs`: chưởng để dành nội lực; `AiMemory.cs`: những gì nhớ qua các trận.
- `games/Assets/Games/Core/Ai/AutoAiSpec.cs`: hằng số (`Actions`: của `battle_actions.rs`), giá trị ban đầu, trọng số `mob_ai`.
- `games/Assets/Games/Core/Battle/Rules/BattleFlow.cs` (`PlayAuto`, `Observe` trước `ApplyUnits`), `AutoPlay.cs` (`PieceOrder`, `MpPotion`, `MpPotionPct`),
  `AutoPlaySpec.cs` (số bình, thứ tự quân mặc định).
- `games/Assets/Games/Core/Battle/Net/BattleWireMapper.cs` (`MobSkills`: kỹ năng của quái Online), `Runtime/UI/Screens/Battle/BattleController.cs`
  (tạo `AutoAi` cho trận, `AutoAi.Tree`, ô bình mana, `Meet`).
- Test: `games/Assets/Games/Tests/EditMode/AutoAiTests.cs`, `AutoAiSim.cs`; Online: `NetAutoTests.cs` (cần `GAME_SERVER_URI` và cổng
  quản trị, như CI job "Net": `dotnet test games/dotnet/NetTests`).

## Còn mở

- Chưa chạy trên máy thật. Online đã thử với server bản làm lại chạy cục bộ (04/12, `NetAutoTests`): nhân vật cấp 30 học kỹ năng, 5
  Hoàn Linh Dược, 5 Kim Đan Dược, đánh Kẻ Quấy Phá (cấp 20, 526 HP) hai trận liền mỗi mức: không lần nào server từ chối, bàn client đúng
  CRC server mọi lượt, dùng Hỏa Cầu, bình mana, bình máu lúc nguy hiểm; thắng 5 / 7 trận (nhân vật không mặc đồ).
- Quái khai `skills` riêng trong world.toml (khác hệ) thì client đoán sai kỹ năng của nó.
- "Ưu tiên ăn hàng 4, 5" và "HP thấp thì ưu tiên ăn tim" vẫn chưa có tác dụng.
- G4 (thuật toán `sqi` của game gốc) vẫn chưa gỡ.
