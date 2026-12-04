# Tự đánh trong trận: hai mức Thường, Siêu cấp

> **Đây là thuật toán riêng của bản làm lại, không phải của game gốc.** Game gốc chọn nước bằng `com.mh.a.sqi`
> (mục G4 của [05-skill-select-logic.md](checklist/05-skill-select-logic.md#g-tự-chơi-trong-trận-commhsqmaq-0x12d4684)); phần đó
> **vẫn chưa gỡ** (G4 còn mở). Người dùng đã quyết (03/12): tự đánh không cần giống bản gốc nữa. Thuật toán dưới đây chuyển từ bot
> Rust (`app/core/src/battle.rs`, bản v3: `move_value`, `answer_value`, `mob_move_odds`, `best_move`, `best_next`, `cast_skill`,
> `Strategy::win`) và cách `app/core/src/runner_v3.rs` học giá trị từng viên.
>
> Nút Bắt đầu / Dừng, thanh "Đang tự động - còn …" trên HUD, tạm dừng và giờ tự động của game gốc: xem
> [auto-fight-original.md](auto-fight-original.md).

Trước đây `BattleFlow.PlayAuto` đổi viên bằng `MobAi` với trọng số 0, tức là chọn bừa một nước hợp lệ (thua 7/7 trận với Heo Mọi).

## Hai mức

**Người dùng chốt 03/12: chỉ còn hai mức, Thường và Siêu cấp, "như bot Rust".** Bản đầu (cùng ngày) có ba mức Thường / Khá / Giỏi;
Khá (hai nước như `Strategy::kill`: trừ nước đáp tốt nhất cho quái) đã bỏ hẳn, cả code của nó (`AiStrategy.Odds`, nhánh nước đáp tốt
nhất trong `AnswerValue`). Siêu cấp chính là Giỏi cũ, Thường giữ nguyên.

Người chơi chọn ở cửa sổ Tự động, mục "Mức tự đánh". Mặc định **Siêu cấp**.

| Mức | Chọn nước đổi viên | Kỹ năng tự dùng |
|---|---|---|
| Thường | Một nước: nước có giá trị cao nhất ngay lượt này, không xét quái đáp (`AiStrategy` không trừ gì). | Đủ nội lực là dùng (luật cũ `AutoPlay.SkillToUse`). |
| Siêu cấp | Như `Strategy::win` của bot Rust: nước đáp của quái lấy **trung bình theo cách quái thật chọn** (`MobAi.Options` với trọng số `mob_ai`), cộng nửa số lần quái dùng kỹ năng khi đủ nội lực; nước được đi tiếp đáng thêm nước tốt nhất sau nó. | Theo `cast_skill`: dùng khi đòn ít nhất (3 kiếm) đã hạ được quái, khi nội lực ≥ 2 × giá, hoặc khi sát thương kỹ năng trừ nước đáp của quái hơn nước đổi viên tốt nhất. |

Luật bình máu (`AutoPlay.WantsPotion`, một lần mỗi trận) giữ nguyên ở cả hai mức. Thứ tự trong lượt: kỹ năng → bình → đổi viên
(Siêu cấp chỉ dùng kỹ năng khi `cast_skill` đồng ý). Máy chủ vừa từ chối thì lượt đó không thử lại kỹ năng hay bình (như cũ).

Mã mức trong `AutoAiSpec.Levels`: Thường = 0, Siêu cấp = 1. `Levels.Clamp` đổi mọi giá trị khác 0 thành Siêu cấp, nên mã Khá (1) và
Giỏi (2) của bản ba mức đều thành Siêu cấp, Thường giữ Thường. Mức không lưu qua lần mở game (xem dưới), nên không có giá trị cũ nào
cần chuyển; `Clamp` chỉ để phòng mã lạ.

## Chấm một nước

`AutoAi.MoveValue` (= `move_value`), đơn vị là HP:

- Sát thương: số kiếm × sát thương mỗi kiếm (× 2 khi đầy sức mạnh). Hạ được đối thủ thì nước đáng `AutoAiSpec.Kill`.
- Tim: máu hồi, tối đa phần máu còn thiếu.
- Âm dương: nội lực thêm (tối đa tới đầy thanh) quy ra sát thương kỹ năng: × sát thương kỹ năng / giá kỹ năng. Không chọn kỹ năng tự
  dùng thì âm dương không đáng gì.
- Đào: sức mạnh thêm (tối đa tới đầy thanh); đầy thanh đáng 3 kiếm.
- Được đi tiếp: 1 kiếm. Ở Siêu cấp, nước của mình thay bằng nước tốt nhất sau nó; nước đáp của quái được thêm lượt vẫn tính 1 kiếm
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
- Sát thương kỹ năng: trung bình các lần đã thấy.

Giá trị ban đầu (`AutoAiSpec.Prior`, theo công thức bản Offline): kiếm của mình 10, kiếm của quái 8, tim 2, âm dương 2,5, đào 5; kỹ
năng = 5 kiếm. Giá trị ban đầu được tính như 6 viên đã thấy; riêng kiếm của mình chỉ như 1 viên, vì đó là đoán: đòn đầu tiên gần như
thay hẳn. HP, nội lực, sức mạnh và giá trị tối đa lấy thật từ `Fighter` (máy chủ gửi); giá kỹ năng từ `BattleSkillSpec.Cost`.

## Khác với bot Rust

- Giá trị đi tiếp tính theo kiếm (1 kiếm) thay cho 10 HP cố định, để không lệch khi chỉ số lớn.
- `Kill` = 1e9 thay cho 1e4 (HP ở bản làm lại có thể vượt 1e4); kỹ năng hạ được quái = 0,85 × `Kill`.
- Thanh nội lực, sức mạnh lấy `ManaMax`, `PowerMax` của nhân vật thay cho 100.
- Sau nước của mình, nội lực và sức mạnh cũng được cập nhật (đòn lúc đầy sức mạnh tiêu hết sức mạnh) trước khi chấm nước sau.
- Luật bàn dùng `Rules` của C#: đi tiếp khi có hàng ≥ 4; hàng đầu của quái không tính ô nổ của Kiếm lửa (`MobAi.Options`).
- Không có bảng nhiều kỹ năng, buff, bình mana của `battle_actions.rs`: chỉ một kỹ năng tự dùng đã chọn.

## Cửa sổ Tự động

Mục "Mức tự đánh" nằm ngay dưới danh sách quái: tiêu đề nâu có gạch như các mục 1.2.0, hai ô tích Thường, Siêu cấp (ảnh
`unclassified/checkbox-0/1`, chọn một; x = 0 và 140, `HudAutoSpec.Level.ChoiceX`), kèm lời chú xám 3 dòng. Gắn `HudState.AutoLevel`.
Đây là phần thêm của bản làm lại, không có trong `com.g.b.sqa`. Lịch sử: có từ 03/12, bỏ khỏi cửa sổ trong 727beecd (bố cục đúng 1.2.0),
đưa lại 04/12 theo người dùng cùng các thay đổi ở [Cửa sổ Tự động theo ý người dùng](auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng).
Mock: `hud-auto-level` (cuộn tới mục này, thấy cả mục Bình máu, mana).

Lựa chọn lưu ở `AutoPlay.Settings.Level`, giống các ô tự động khác (kỹ năng, bình, thứ tự ăn quân): **chỉ trong phiên chơi**, chưa lưu
qua lần mở game sau. `BattleFlow` đọc cùng `AutoPlay.Settings` ở cả Offline lẫn Online.

## Mô phỏng

Test `AutoAiTests.Simulated_win_rates_rise_with_the_level` đánh trận Offline không giao diện (`Tests/EditMode/AutoAiSim.cs`, gọi đúng
`AutoAi.Decide` như `BattleFlow`), cùng bộ hạt giống cho cả hai mức; quái chọn nước theo `mob_ai`, dùng kỹ năng nửa số lần khi đủ nội lực.
Mình 130 HP, kiếm 10, kỹ năng 1000 cấp 1; "ngẫu nhiên" là tự chơi cũ.

| Quái | Trận | Ngẫu nhiên (cũ) | Thường | Siêu cấp |
|---|---|---|---|---|
| 350 HP | 120 | 20,8% | 99,2% | 100% |
| 1000 HP | 200 | 0% | 67,5% | 86,0% |

(Unity Editor 2022.3, chạy lại 03/12 sau khi bỏ Khá: số của Thường và Siêu cấp giống hệt Thường và Giỏi của bản ba mức. Bản ba mức có
Khá 100% / 84,0%. Test đòi Thường hơn tự chơi cũ ít nhất 30 điểm và Siêu cấp ≥ Thường.)

Thời gian tính một lượt (Unity Editor, Mac): trung bình 0,4 ms, lâu nhất khoảng 5–11 ms (tuỳ lần chạy) trong 640 trận mô phỏng có AutoAi. `PlayAuto` chạy một lần mỗi lượt của mình
(khi `AutoDelay` về 0), không chạy mỗi tick.

## Mã nguồn

- `games/Assets/Games/Core/Ai/AutoAi.cs`: cách chấm, tìm nước, kỹ năng, học giá trị, `Decide`.
- `games/Assets/Games/Core/Specs/AutoAiSpec.cs`: mức, hằng số, giá trị ban đầu, trọng số `mob_ai`.
- `games/Assets/Games/Core/Battle/BattleFlow.cs` (`PlayAuto`, `Observe` trước `ApplyUnits`), `AutoPlay.cs` (`Level`, `PieceOrder`).
- Test: `games/Assets/Games/Tests/EditMode/AutoAiTests.cs`, `AutoAiSim.cs`.

## Còn mở

- Chưa chạy trên máy thật, chưa so với trận Online thật.
- Lựa chọn mức chưa lưu qua lần mở game sau (như các ô tự động khác).
- "Ưu tiên ăn hàng 4, 5" và "HP thấp thì ưu tiên ăn tim" vẫn chưa có tác dụng.
- G4 (thuật toán `sqi` của game gốc) vẫn chưa gỡ.
