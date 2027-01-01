# Vượt Tháp (Thập Nhị Ải)

Chế độ leo tháp một người [project đặt 30/12, chủ game chọn]: mỗi ngày một lượt, mỗi tầng (trong code là ải, `gate`) một sứ quân, máu giữ từ ải này sang ải sau. Sứ
quân tụ tuyệt chiêu, người chơi chọn **Đỡ** hay **Phản**. Chữ người chơi thấy là "Vượt Tháp", "tầng". Bảng 12 tầng và lối chơi:
[thap-nhi-ai-plan.md](../../../docs/remake/thap-nhi-ai-plan.md). Mọi con số sửa ở trang quản trị ([admin.md](admin.md#thập-nhị-ải)).

Code: `crates/core/src/trials/` (`config` luật và kiểm, `day` mỗi ngày một lượt và quà, `run` lượt leo, `charge` tuyệt chiêu, `mod` mở
trận, `balance` đo cân bằng), `crates/server/src/handlers/trials.rs`, `packets/trials.rs`; client `games/Assets/Games/Core/Trials/`, `Core/Ai/TrialPlan.cs`,
`TrialsWindow`, `BattleTrialView` (số và viên phải ăn), `BattleBossView` (quầng sáng, băng chữ, câu nói của sứ quân).

## Lượt leo

| Việc | Luật (số là mặc định của `[trials]`) |
|---|---|
| Vào | dòng "Vượt Tháp" của Đội Trưởng Lê Dũng (NPC 111), từ cấp 51 (`min_level`). Không ải nào chặn theo cấp: yếu quá thì thua vì sứ quân mạnh ([Sức sứ quân](#sức-sứ-quân)). Xuất trận và vào ải (cả trả Kim đánh tiếp) phải đứng cạnh NPC đó (`npc_menu::reach`), gói gửi từ chỗ khác bị từ chối. Không vào ở Đấu Trường, Tiễu phỉ, chiến trường Tranh Bá, khu Công thành |
| Số lượt | một lượt mỗi ngày Việt Nam. Hết lượt rồi thì đợi 0:00, hoặc quản trị viên cho leo lại |
| Máu | riêng của lượt, bắt đầu đầy, lưu theo phần nghìn (đổi đồ giữa chừng không lợi máu). Máu, EXP, độ bền ngoài bản đồ không đổi |
| Sức sứ quân | cố định theo từng ải, ai leo cũng gặp như nhau |
| Hồi sinh của cánh | nhiều nhất một lần cả lượt |
| Qua một ải | đang mang thẻ thì [quay lên bậc](#quay-lên-bậc); sau ải 1, 3, 5, 7, 9, 11 (`card_every`) chọn 1 trong 3 thẻ (hoặc không lấy); sau các ải trong `camps` (3, 6, 9) chọn thêm Nghỉ quân (hồi 30% máu) hay Liều (ải kế thêm 25% máu và tấn công; thắng thì ải nào cũng ra thẻ, cả ba thẻ từ bậc II) |
| Nghỉ giữa hai ải | được, lượt giữ tới 0:00 |
| Trận kéo qua 0:00 | đánh xong và tính cho ngày cũ, rồi lượt đó hết |
| Quà | qua ải nào bốc ngay một món của ải đó, thấy liền trong cửa sổ và cộng dồn; nhận hết một lần, lúc dừng hay hết lượt ([Quà](#quà)) |
| Thua ở một ải (kể cả bỏ trận, rớt mạng quá số lần) | được hỏi **đánh tiếp**: trả Kim, vào lại đúng ải đó, sứ quân **giữ máu còn lại**, người chơi **đầy máu**. Mỗi ải tự đặt giá (`continue_kim`) và số lần (`continues`, mặc định 2). Không trả, hay hết số lần, thì hết lượt và **mất quà của ải vừa qua gần nhất** |
| Dừng | giữa hai ải bấm **Nhận hết quà**: dừng leo và quà các ải đã qua vào túi ngay (`trials::leave`); túi đầy thì từ chối, lượt còn nguyên |
| Hết lượt | qua hết ải, dừng, thua mà không đánh tiếp, sang ngày mới |

Ví dụ: qua ải 6 rồi dừng thì được quà ải 1–6; leo tiếp, thua ải 7 và không trả Kim thì được quà ải 1–5. Quà ải 1 không bao giờ mất.

Câu hỏi đánh tiếp giữ tới 0:00, thoát game vào lại vẫn còn. Đánh tiếp thì chiêu, viên đã ăn, nộ và bàn cờ bắt đầu lại, chỉ máu sứ quân là giữ. Lệnh
mang theo giá người chơi vừa đồng ý: quản trị viên vừa đổi giá thì server không trừ Kim, báo và gửi giá mới. Dưới 15 phút tới 0:00 thì câu hỏi nhắc thêm là qua 0:00 hết lượt. Kim trả ở đây **không** tính vào Mốc tiêu (như phí đổi tên).

**Rớt mạng giữa trận** (cả tắt app): vào ải thì `Run::fighting` bật và lưu ngay. Người chơi rời trận thì server ghi `Run::cut` (máu sứ quân lúc đó, cánh đã hồi sinh
chưa). Còn lần đánh lại (`replays`, 1 lần cho cả lượt) thì đánh lại ải đó với máu lúc vào ải; hết lần thì tính là thua ở ải đó, trả Kim đánh tiếp thì sứ quân vẫn giữ
máu còn lại. Chưa đánh lại mà bấm Dừng thì cũng là thua (`Run::broken_off`, cửa sổ hỏi trước). Không có giới hạn này thì ai sắp thua cũng tắt mạng để đánh lại. Trận
không được cất để đánh tiếp.

**Server tắt hay sập giữa trận:** `fighting` bật mà không có `cut` là lỗi của server: trận coi như chưa đánh, không mất lần đánh lại, không tính thua.

**Tắt chế độ** (`enabled = false`, mặc định của world.toml; bật ở trang quản trị) hay nâng `min_level` quá cấp người đang leo: không vào ải được. Lượt đang dở vẫn giữ tới
hết ngày; bấm Dừng lúc này thì nhận đủ quà mọi ải đã qua, kể cả khi vừa thua, vì người chơi không còn cách leo tiếp. Quà của lượt đã hết vẫn nhận được.

**Không chọn được tầng.** Lệnh vào tầng không mang số tầng: server luôn mở ải kế của lượt. Trên tháp chỉ có nút "?" ở mỗi tầng (quà, chiêu, mẹo đánh) và nút
"Hướng dẫn" (luật cả chế độ, số lấy từ TrialInfo), cả hai chỉ để đọc. Tầng đặt `continues` = 0 thì gói gửi giá đánh tiếp 0, bảng "?" ghi là không đánh tiếp được.

## Đỡ và Phản

Sứ quân tụ chiêu ngay lượt đầu, trong 4 lượt; ra chiêu hay bị Phản rồi thì nghỉ 2 lượt và tụ tiếp. Bốn số `charge_turns`, `rest_turns`, `guard_need`,
`counter_need` của `[trials]` là số chung; ải nào khai số cùng tên thì ải đó dùng số riêng (`TrialRules::pace`).

| | Đỡ | Phản |
|---|---|---|
| Cần | 7 viên loại của ải | 6 viên loại của ải |
| Thiếu | đòn yếu đi theo số viên (5/7 thì chịu hai phần bảy) | không được gì |
| Đủ | không mất máu | không mất máu; sứ quân mất lượt kế và chịu thêm 100% sát thương tới hết lượt đó của người chơi |

- Đếm mọi viên đúng loại mà người chơi làm vỡ: ghép, kiếm lửa, kỹ năng, chuỗi rơi.
- Lượt chỉ trừ khi chuyển sang quái, nên lượt thêm không tốn. Người chơi hết giờ cũng trừ một lượt.
- Đòn trừ % máu tối đa (`blow.percent`), không hụt, không cản, không theo Phòng thủ. Đánh thường theo công thức quái thường.
- Mỗi chiêu có thể kèm một luật riêng (`trick`, xem [dưới](#luật-riêng-của-chiêu)). `more`: sứ quân có thêm chiêu, dùng lần lượt. `fury`: máu dưới % này thì
  sứ quân nổi giận tới hết trận, mỗi lần tụ nhanh hơn 1 lượt. Vào trận mà máu đã dưới mức đó (đánh tiếp) thì nhanh ngay từ lần tụ đầu.
- `blow.swap`: khi còn `left` lượt thì đổi loại viên của cả hai thanh; số viên đã ăn giữ nguyên.
- Nước vừa Phản xong chưa được cộng sát thương.

## Luật riêng của chiêu

`blow.trick`, số đi kèm là `trick_value` (n). Tất cả tính ở server; client nhận số viên, vùng ô và % qua TrialCharge.
Loại viên của thanh trong gói là số thứ tự viên (0–6); số khác: 255 viên trong vùng pháo, 252 nửa bàn của vùng, 254 nửa còn lại, 253 ô gạch trong vùng.

| `trick` | Luật | Tầng |
|---|---|---|
| `opening` | Phản cần ít hơn n viên | 1 |
| `heal` | lúc tụ, lượt nào người chơi không ăn viên Phản thì sứ quân hồi n% máu tối đa | 2 |
| `volley` | lượt nào không ăn viên Đỡ mà thanh Đỡ chưa đầy thì mất n% máu tối đa; tên không giết người, để lại 1 máu | 3 |
| `ward` | lúc tụ chiêu giảm n% sát thương phải chịu | 4 |
| `rally` | mỗi lượt đã tụ, đánh thường mạnh thêm n% | 5 |
| `sap` | lúc tụ, mỗi lượt hút n% nội lực tối đa; Phản được thì lấy lại hết phần đã mất ở lần tụ đó, chiêu đánh ra thì mất luôn | 6 |
| `steal` | lúc tụ, mỗi lượt vuốt hổ chụp 2 × 2 ô ở một chỗ khác (7 chỗ giữa bàn, xoay vòng): phá viên ở đó thì lấy lại n% sức đánh (mỗi lượt một lần), để sót cả lượt thì mất thêm n%, đánh thường của sứ quân thêm bấy nhiêu; cộng dồn tới 60%, giữ tới hết trận, Phản không lấy lại được | 7 |
| `cannon` | vùng n cột (1–3), chỗ khác nhau mỗi lần tụ; thanh Đỡ đếm **mọi** viên vỡ trong vùng | 8, 12 |
| `tide` | ngập n hàng dưới cùng ngay lượt đầu, mỗi lượt thêm n hàng (tối đa 5); viên người chơi phá dưới nước không có tác dụng gì: không vào thanh nào, không gây sát thương, không hồi máu, nội lực (hàng 4 viên vẫn được thêm lượt); bàn hẹp dần nên hai thanh cần ít hơn số chung 2 viên | 9, 12 |
| `shift` | bàn chia đôi theo cột: **mọi** viên vỡ ở nửa này thêm cho Đỡ và bớt của Phản, ở nửa kia thì ngược lại (không xuống dưới 0), mỗi lượt hai nửa đổi chỗ; Đỡ cần n viên, Phản cần gấp rưỡi (thay cho số chung); lần tụ sau bắt đầu ở nửa kia | 10 |
| `wall` | giảm n% sát thương lúc tụ; 4 viên gạch nằm trên ô bàn, người chơi phá viên ở ô nào thì gạch ô đó vỡ, vỡ hết là Phản; gạch đã vỡ giữ cho lần tụ sau, Phản xong thì dựng bức thành kế (4 kiểu, xoay vòng, bức khó nhất ở cuối); thẻ Phá Trận làm mỗi bức thiếu sẵn số viên của thẻ, nhiều nhất nửa bức (2 viên) | 11 |
| `decree` | mỗi viên kiếm người chơi ăn lúc sứ quân tụ thì đòn mạnh thêm n% máu tối đa | 12 |
| `hurry`, `backfire`, `ebb`, `crush` | mỗi lần tụ nhanh hơn 1 lượt, nhanh nhất còn n; Phản thì sứ quân mất n% máu; hết mỗi lượt hai thanh tụt n viên; Đỡ thiếu là trúng trọn đòn | chưa tầng nào dùng |

## Thẻ Quân Lệnh

Mang tối đa 3 thẻ, mỗi thẻ ba bậc: bậc II bằng 150% số ở bậc I (`level2_percent`), bậc III 200% (`level3_percent`), làm tròn lên. Lấy lại thẻ đang có thì
thẻ đó lên một bậc; thẻ bậc III không ra nữa. Tay đầy mà lấy thẻ mới thì bỏ một thẻ.

**Khi nào ra thẻ** [chủ game chọn 31/12]: sau ải 1 rồi cứ `card_every` ải một lần (mặc định 2: ải 1, 3, 5, 7, 9, 11). Thắng ải đã chọn Liều thì luôn ra thẻ, từ bậc II.

| Mã | Thẻ | Bậc I |
|---|---|---|
| 1 | Hỏa Công | 20% kiếm mới là kiếm lửa (thường 10%); bàn chung nên sứ quân cũng ăn được |
| 2 | Liên Hoàn | nước ghép được thêm lượt gây thêm 20% sát thương (lượt thêm do kỹ năng "đi tiếp" thì không tính) |
| 3 | Dưỡng Quân | qua ải hồi 15% máu |
| 4 | Tử Chiến | máu dưới 40% thì gây thêm 40% sát thương |
| 5 | Khí Thịnh | vào trận có sẵn 30 nội lực |
| 6 | Phá Trận | thanh Phản cần ít hơn 1 viên (bậc II 2, bậc III 3: nhân theo bậc chứ không theo %), nhiều nhất bớt nửa thanh; với `wall` thì thành thiếu sẵn bấy nhiêu gạch |
| 7 | Liệt Hỏa | mỗi kiếm lửa người chơi làm nổ thêm 30 nộ; nước vừa tốn nộ đầy thì không cộng, như viên đào |
| 8 | Hỏa Trận | vào trận 3 viên kiếm trên bàn thành kiếm lửa (bậc II 5, bậc III 6); bàn ít kiếm hơn thì được bấy nhiêu |
| 9 | Huyết Thuẫn | 40% phần máu hồi dư (viên, kỹ năng hồi, kỹ năng hút máu) thành khiên; khiên từ thẻ này nhiều nhất 15% máu tối đa, bậc nào cũng vậy |
| 10 | Phản Kích | vào trận có khiên 10% máu tối đa (bậc nào cũng vậy); lần đầu khiên vỡ thì sứ quân mất 3% máu tối đa (bậc nào cũng không quá 50%), để lại ít nhất 1 máu; mỗi trận một lần |
| 11 | Tiết Khí | kỹ năng tốn ít hơn 12% nội lực |
| 12 | Thừa Thế | lúc sứ quân choáng, nước dùng kỹ năng gây thêm 30% sát thương, cả khi kỹ năng chỉ làm nổ kiếm |

% sát thương của các thẻ cộng với nhau, tối đa 100% (`damage_cap`), rồi mới nhân phần lúc choáng.

Khiên chịu sát thương trước máu (đánh thường và tuyệt chiêu), hết trận thì mất.

### Quay lên bậc

Qua một ải (trừ ải cuối) mà đang mang thẻ chưa tới bậc III thì server quay một lần: `spin_percent` (30%) trúng, trúng thì một thẻ ngẫu nhiên trong các thẻ đó lên một
bậc; trượt thì không mất gì. Quay **trước** khi đưa 3 thẻ mới. Kết quả lưu ngay vào lượt (`Run::spin`), nên thoát ra vào lại không quay lại được; cửa sổ chỉ
diễn lại kết quả. Đặt 0 thì không quay.

## Sức sứ quân

Cố định theo từng ải, không theo cấp người leo [chủ game chọn 31/12]: muốn ải khó hơn thì tăng `hp`, `attack` của ải đó. `level` là cấp của sứ quân, vào
công thức chênh cấp của đòn đánh thường như mọi quái. Liều nhân thêm vào máu và tấn công.

`level` và `plus` cũng là mốc để cân chỉ số (người chơi cấp đó, đồ cộng đó thì vừa sức): không chặn ai và không hiện cho người chơi
[chủ game chốt 31/12]: hộp vào trận ghi "Tầng N", trong trận không có huy hiệu cấp; `plus` không vào phép tính nào, chỉ là ghi chú trong admin. Số đo từng ải: [thap-nhi-ai-plan.md](../../../docs/remake/thap-nhi-ai-plan.md#3-sức-các-tầng).

## Quà

`[[trials.gifts]]`: mỗi bậc cấp (theo cấp lúc xuất trận), mỗi ải một danh sách ô ngẫu nhiên (`boss::PrizePick`, như quà boss thế giới: món, số lượng từ–đến,
trọng số, khoá). Qua ải thì bốc **một** ô theo trọng số và lưu ngay vào lượt (`Run::gifts`), nên thoát ra vào lại không đổi được món. Cửa sổ hiện món
có thể ra của từng ải, món hiếm đứng trước, không ghi tỉ lệ [chủ game chọn 01/01]. Ải chưa khai quà thì qua ải đó không có món nào (trang quản trị cảnh báo).

**Không gửi thư.** Thua hay lên tới đỉnh thì quà nằm trong cửa sổ, bấm "Nhận hết quà" là vào túi, cả hoặc không gì (túi đầy thì báo, chưa mất gì). Qua 0:00 mà chưa nhận
thì **mất**; lượt đang dở lúc 0:00 cũng vậy. Quà chỉ là vật phẩm, không Xu, Kim (`problems` chặn). Trận ải không cho EXP, Xu, đồ rơi, điểm năng động
hay tiến độ nhiệm vụ, và không vào lịch sử trận.

## Lưu

`character_welfare.trial` (JSONB, migration `0007_trials.sql`): `trials::Run` của lượt gần nhất, NULL khi chưa leo hay vừa được đặt lại. Đọc ghi cùng
transaction với nhân vật. Thêm trường vào `Run` thì đặt `#[serde(default)]`; JSON hỏng thì coi như chưa leo và ghi log cảnh báo kèm JSON cũ (để quản trị đền quà, Kim). Lượt bỏ dở (rớt mạng, qua 0:00 mà không
mở lại cửa sổ) được đưa về (`trials::sync`) cả lúc vào game, không chỉ lúc mở cửa sổ. Hết một lượt ghi một dòng `trial` vào
Nhật ký nhân vật ([admin.md](admin.md#nhật-ký-nhân-vật)), thống kê đọc từ đó.

## Gói

Trials (c2s 370), TrialInfo (s2c 370), TrialCharge (s2c 371): chi tiết từng byte ở `crates/protocol/src/opcodes.rs`, vector ở
`tests/vectors/protocol.txt`. TrialCharge luôn đi ngay **trước** gói trận nó kèm. Client chỉ gửi Trials sau khi đã nhận TrialInfo, nên giao thức không
tăng; app cũ bấm dòng của NPC thì hộp thoại chỉ đóng lại.

## Đánh hộ

Trong trận ải có nút Đánh hộ như trận quái thường (cùng luật cấp và giờ): máy đánh nốt trận đó, chọn Đỡ hay Phản theo máu và số viên còn thiếu (`TrialPlan`). Hết
trận thì máy dừng. **Không có tự leo** [chủ game chọn 31/12]: vào từng ải, chọn thẻ, Nghỉ quân hay Liều, trả Kim, nhận quà đều do người chơi bấm.

## Kiểm lúc khởi động và lúc lưu

`trials::problems`: 1–12 ải; NPC, kỹ năng diễn chiêu có thật; lúc bật thì menu của NPC (cả menu con) phải có dòng đúng chữ `label` (bản sửa
`npcs` thiếu dòng thì không ai vào được); `min_level` 1–cấp tối đa; `level` của ải 1–cấp tối đa, `plus` ≤ 20; lượt tụ, nghỉ 1–20; viên cần 1–60 (số chung và số riêng của ải); `open_percent`,
`risk_percent` ≤ 200; `replays` ≤ 10; `hand_max` 1–3 (để luôn đủ 3 thẻ đưa ra); `card_every` 1–12; `spin_percent` ≤ 100; `fire_board` ≤ 9; `breaker` ≤ 5; Hỏa Công và Tiết Khí ở bậc nào cũng ≤ 100%; `camps` nhỏ hơn số ải; Đỡ và Phản khác loại viên; giá đánh
tiếp 1–1.000.000 Kim, `continues` ≤ 100; hệ của sứ quân có thật; tên sứ quân và chiêu tối đa 100 ký tự; `swap.left` nhỏ hơn số lượt tụ lúc nhanh nhất (tính cả `hurry` và `fury`); các bậc quà tăng dần không chồng nhau, mỗi ải một dòng, ô ngẫu nhiên theo luật chung của quà boss và không có tiền.
