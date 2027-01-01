# Trận đấu: bàn cờ, sát thương, kỹ năng, phần thưởng

Thay cho các mục của `README.md`: **Trận đấu** (trừ phần boss nhiều người), phần trong trận của **Kỹ năng** (Trong
trận, Hiệu ứng nhiều lượt và có tỉ lệ). Boss nhiều người: [boss.md](boss.md). Code: `crates/core/src/match3/`, `crates/core/src/battle/`,
`crates/core/src/battle/rewards/`. Định dạng `[battle]`, `[[mob]]`, `[[skill]]` trong `world.toml`:
[world-data.md](world-data.md).

Nhãn: **[Đo]** số đo trên game gốc, **[Suy luận]** suy từ số đo, **[Đoán]** chưa đo, project tự đặt.

## Bàn cờ

Chép từ `games/Assets/Games/Core/Match3` (C#) cùng các ca test (`Match3Tests` bên C#), để client và server tính giống
nhau. Đổi luật thì đổi cả hai bên.

1. Bàn 8×8. Đổi chỗ hai ô kề nhau, hợp lệ khi tạo được ít nhất một đoạn ≥ 3.
2. Mọi đoạn ngang, dọc ≥ 3 cùng loại bị xoá trong cùng một đợt. Viên đặc biệt (kiếm lửa) bị xoá thì nổ thêm 3×3,
   nổ lan.
3. Trong mỗi cột, viên còn lại rơi xuống đáy.
4. Lấp ô trống từng cột trái → phải, trong cột từ ô trống dưới cùng lên.
5. Còn đoạn mới thì lặp lại 2–4.
6. <a id="thêm-lượt"></a>**Thêm lượt** (`match3::bonus_turns`, cộng qua mọi đợt): mỗi đợt cho bên vừa đi một lượt cho mỗi đoạn ≥ 4,
   cộng một lượt cho mỗi cặp hai đoạn đúng 3 viên chung một ô, trừ khi ô chung nằm giữa cả hai đoạn (chữ thập). Vậy chữ L, T 5 viên → 1,
   chữ thập 3 + 3 → 0, L/T 3 + 4 → 1, hai đoạn 4 cắt nhau → 2, chữ U ba đoạn 3 → 2, đoạn 3 rời → 0. Lượt thêm cộng dồn (`Battle::bonus`):
   bên đó đi tiếp tới khi hết; BattleTurn, BattleCast gửi số lượt thêm của nước đó (u8, như `flags[1]` của game gốc). Kỹ năng: lượt thêm
   của chuỗi rơi sau kỹ năng (đợt phá không tính) + 1 khi "đi tiếp" trúng. [Đo, khớp 1.280.283 / 1.280.576 nước bộ F3 và 203 trận ngày
   02/12: [07-auto-battle](../../../docs/app/events/07-auto-battle.md#thêm-lượt)] Hết giờ khi còn lượt thêm thì mất phần còn lại
   [Đoán, chưa có mẫu: [measure-todo](../../../docs/app/measure-todo.md#trận-đấu-và-bàn-cờ) TR18]. **Dùng bình tốn một lượt**
   (`Battle::spend_turn`): còn lượt thêm thì bớt một và vẫn lượt mình, hết thì chuyển lượt [Người dùng chốt 04/12; game gốc chưa đo
   lúc còn lượt thêm]. BattleItem không có byte bên đi tiếp: client đếm lượt thêm còn lại từ BattleTurn, BattleCast (`RemoteBattleSession`).

Hết nước thì server xếp lại bàn (tới khi không có đoạn sẵn và còn nước). Bàn mới không có viên đặc biệt.

**Mã viên**: viên thường 0..5, vàng 70. Viên đặc biệt 10..69 có loại = mã % 10 (10 là kiếm lửa), ăn chung với viên
thường cùng loại. Ô trống là −1 (255 trong gói tin).

**Viên mới**: ngẫu nhiên đều 7 loại; 1/10 số kiếm thành kiếm lửa [Đo] (như `RandomRefill` bên C#).

**Đồng bộ với client**: mỗi BattleTurn, BattleCast mang danh sách viên mới đã rơi (theo thứ tự lấp) và CRC32 (IEEE)
của bàn, mỗi ô một byte theo hàng. Client chạy lại lượt bằng `ListRefill` rồi so CRC (`BoardHash.Crc32` bên C#).

## Trận do server tính

Server giữ bàn và bộ sinh số, kiểm từng nước đi, sinh viên mới, chạy AI quái, tính sát thương. Client chỉ gửi nước đi.

- **Lượt**: người chơi đi trước, mỗi lượt `turn_secs` giây (30). Hết giờ thì mất lượt (BattleSkip) và quái đi. Bạch Hổ và
  quái Luyện Ngục không theo lượt: [Trận tính giờ](#trận-tính-giờ).
- **Hết trận**: HP một bên về 0. Bỏ chạy: giữ HP lúc đó, không thưởng. Đầu hàng: như bỏ chạy, thêm mất EXP ([Đầu hàng](#đầu-hàng)).
- **HP mang qua trận** (vào trận với HP đang có, hết trận lưu lại). **Nội lực thì không**: vào trận là 0/100
  (100 = 4 thành), hết trận là mất, như game gốc [Đo T1,
  [07-auto-battle](../../../docs/app/events/07-auto-battle.md#nội-lực-hết-trận-là-mất-t1-2411)]. Nộ cũng bắt đầu từ 0.
- **Thoát hay mất kết nối giữa trận** tính là bỏ chạy: thả quái, lưu HP, vị trí.
- Đang trong trận thì không đi lại, nói chuyện, qua cổng, vào game lại hay thách đấu con khác ("Đang trong trận").
- Kết quả trận (HP, EXP, cấp, Xu, nhiệm vụ) lưu trong một transaction; đồ rơi chỉ ở bộ nhớ (trên đất) tới khi có
  người nhặt.

## Công thức sát thương

Số đo trên game gốc (F2, 1033 trận đã ghi;
[07-auto-battle](../../../docs/app/events/07-auto-battle.md#công-thức-sát-thương)) [Đo]. Hiệu quả các viên tính cho
bên vừa đi, kể cả viên bị nổ:

| Viên | Hiệu quả |
|---|---|
| kiếm, kiếm lửa | `n` kiếm gây `n × H / 3` (làm tròn, ít nhất 1), `H` là đòn 3 kiếm. Có thể **hụt** (cả đòn gây 0) hay **chí mạng** (× 1,5); nộ đầy thì gấp đôi rồi nộ về 0, hụt cũng về 0 ([Nộ đầy](#nộ-đầy)) |
| tim | hồi `heart` HP mỗi viên (người chơi: 0,35/3 × Thể Lực) |
| âm dương | thêm `yin` nội lực mỗi viên (người chơi: 1,86/3 × √Nội Lực), tới 100 |
| đào | thêm `peach` nộ mỗi viên (người chơi: (12,4 + Cường Lực / 10,3) / 3), tối đa 100; cộng sau phần sát thương của chính lượt đó, trừ nước vừa tốn nộ đầy ([Nộ đầy](#nộ-đầy)) |
| giọt nước, sao | chỉ người chơi: 2 EXP, 4 EXP mỗi viên, nhận khi thắng |
| vàng | chỉ người chơi: 2 điểm [thanh vàng](gold-bar.md) mỗi viên, nhận khi thắng (game gốc: 2 Xu mỗi viên [Đo]; khác game gốc, chủ game đặt) |

```text
Đòn 3 kiếm  H = Tấn công × (1 + 0,0175 × (cấp bên đánh − cấp bên bị đánh)) × 200 / (200 + P.Thủ bên bị đánh)
            (hệ số cấp không dưới 0,1 [Đoán: chặn để không âm])
Hụt         1 / (1 + e^(−(Né tránh bên bị đánh − Chính xác bên đánh) / 130))   (mặc định; đổi được: #công-thức-hụt)
Chí mạng    xác suất = Chí mạng %, sát thương × 1,5
Kỹ năng     H × (3 + S) / 3 + K (S kiếm bị phá hay rơi theo chuỗi; K = damage); nộ đầy thì phần kiếm gấp đôi;
            né và chí mạng theo cấu hình (mặc định không, như game gốc: #né-kỹ-năng, #chí-mạng-kỹ-năng)
```

- Ví dụ đo được: Tấn công 160 cấp 34 đánh quái cấp 31 có P.Thủ 24 thì đòn 3 kiếm là 150; quái Tấn công 109 đánh
  nhân vật cấp 29, P.Thủ 24: 100 (test `hit3_matches_the_measured_hits`) [Đo].
- Quái mặc định chí mạng 0%: quái game gốc không chí mạng lần nào trong 1644 đòn kiếm [Đo].
- Quái game gốc khớp với né tránh −400…−130 [Suy luận].
- Các hệ số nằm trong `[battle]`: `level_gap`, `defense_k`, `miss_scale`, `crit_multiplier`, `crit_cap`, `rage_full`,
  bốn ô công thức hụt ([dưới](#công-thức-hụt)) và bốn ô chí mạng kỹ năng ([dưới](#chí-mạng-kỹ-năng)).
- `crit_cap` (mặc định 100 = không trần) là trần % chí mạng của mọi đòn, người và quái: Chí mạng lớn hơn thì tính bằng
  trần. Xem trước Khiêu chiến (`battle::pvp::preview`, trang quản trị) theo cùng trần [project đặt 11/12].
- Game gốc không có luật khắc hệ nào đo được, nên server cũng không có; hệ của quái chỉ để hiện [Đo].

<a id="nộ-đầy"></a>
### Nộ đầy

Ra đòn lúc nộ đầy (100) thì nộ về 0, **trúng hay hụt**; đào ăn trong chính nước đó không cộng. Nước không có đòn (không ăn
kiếm, kỹ năng không gây sát thương) giữ nộ 100. Nộ chưa đầy thì hụt không mất gì, đào cộng như thường.

Đếm trên các trận đã ghi của game gốc (`captures/f3-2026-11-23/model/ex/moves.tsv`, nước đổi viên lúc nộ 100) [Đo 20/12]:

| Nước | Số lần | Nộ sau nước |
|---|---|---|
| có kiếm, gây 0, người chơi / quái | 2.275 / 237 | 0, không ngoại lệ (586 nước có ăn đào) |
| có kiếm, trúng, người chơi / quái | 15.611 / 991 | 0, không ngoại lệ (3.949 nước có ăn đào) |
| không có kiếm | 44.454 | 100, không ngoại lệ |

Kỹ năng gây sát thương cũng vậy (khoảng 7.000 lần, kể cả khi có ăn đào). Hai chỗ bản làm lại giữ nộ, do project đặt: đòn bị
[cản](#chỉ-số-của-thú-cưng) bởi thú cưng và kỹ năng [bị né](#né-kỹ-năng).
Trước 20/12 server giữ nộ khi hụt và cộng đào của nước vừa tốn nộ: khác game gốc, người chơi báo.

<a id="số-sát-thương-hiện"></a>

### Số sát thương hiện

Máu thật chặn ở 0: bên bị đánh mất `min(sát thương, máu còn)` (`Turn::damage`, `Cast::damage`, `Blow::damage`), và chỉ phần
này tính vào sát thương lên boss (`Battle::dealt`: boss thế giới, Bạch Hổ, boss bản đồ, Bình Huyết Linh), hút máu và bảng
thống kê mô phỏng. Còn **số nổi** trên client là sát thương **đầy đủ** của đòn, kể cả nhát kết liễu (máu còn 50, đòn 300 →
"-300"): ô sát thương của BattleTurn, BattleCast, BattleBlow gửi `hit` (trước khi chặn), máu sau đòn nằm trong khối chỉ số
của gói. Game gốc làm vậy: phiên Bạch Hổ 21/11 (`captures/bh2-2026-11-21/bh2.jsonl`), mimosa còn 211 máu thì boss đánh 239,
còn 157 thì 290, còn 68 thì 453, các gói `s2c/21` đều ghi máu về 0 [Đo]; chủ game cũng báo vậy với quái thường (18/12).
Trước 18/12 server gửi số đã chặn. Client cũ và mới đều chỉ dùng ô này để hiện số (và để Tự động đoán sát thương), nên không
cần đổi client.

### Chỉ số của thú cưng

Dòng % của thú cưng ([Linh thú](smith.md#linh-thú), [items.md](items.md#thú-cưng)) cộng vào nhân vật như dòng trang bị
(`stats::of`, `Fighter`). Mã chỉ số theo bảng `it0` của game gốc (client vẽ bằng mẫu chữ của `it0`). Cách tính trong trận
là **project đặt** (người dùng chọn 04/12; game gốc chưa đo):

| Chỉ số (mã it0) | Tác dụng |
|---|---|
| % sức tấn công (14), % sinh lực (15), % phòng thủ (18) | nhân Tấn công, Sinh lực tối đa, P.Thủ của nhân vật (% sức tấn công và % sinh lực cộng chung với % của bộ cùng hệ) |
| % chí mạng (8) | cộng vào Chí mạng như đồ |
| % đánh xuyên giáp (11) | bỏ qua bấy nhiêu % P.Thủ của đối thủ trong đòn 3 kiếm `H` |
| % cản đòn (12) | mỗi đòn đánh thường (kiếm) không hụt của đối thủ có bấy nhiêu % bị chặn hết (0 sát thương, không chí mạng, không tốn nộ); chỉ bốc số khi có cản đòn, trận không có thú giữ nguyên dãy số. Gói BattleTurn ghi byte hụt = 2 (client cũ đọc là hụt) |
| % hấp thu sát thương (10) | giảm bấy nhiêu % mọi sát thương phải nhận (kiếm và kỹ năng), làm tròn, ít nhất 1 |
| % sát thương đánh thường lên quái (21) | đòn kiếm của người chơi × (1 + %) |
| % sát thương kỹ năng lên quái (22) | phần `H × (3 + S) / 3` của kỹ năng × (1 + %) |
| % kinh nghiệm (17) | EXP thắng trận × (1 + %), trước x2 của Tăng Kinh Nghiệm và sự kiện |

Mọi trận của server là người chơi đánh quái, nên "lên quái" luôn có hiệu lực; "lên người" (mã 25, 26) chưa dùng.

Dòng của cánh ([items.md](items.md#cánh)) dùng đúng các tác dụng trên (sinh lực, sức tấn công, hấp thu, xuyên giáp, cản
đòn), cộng chung với thú cưng.

<a id="hồi-sinh"></a>

### Hồi sinh

Dòng % hồi sinh (mã it0 13, chỉ có trên cánh): khi HP của bên đó về 0 (đòn kiếm, kỹ năng, đòn theo giờ của trận tính giờ,
cả trận hai người chơi), server bốc số; trúng (`< %`) thì **sống lại với 30% HP tối đa** (`battle.revive_hp_percent`), trận
đánh tiếp; **tối đa 1 lần mỗi trận** (`Fighter::revived`) [Cẩm nang: "1 lần mỗi trận, sống lại 30% máu"]. Lần về 0 sau
thì thua như thường. Chỉ bốc số khi có % hồi sinh: trận không có cánh giữ nguyên dãy số. Gói của nước đó báo ai vừa sống
lại (giao thức 7: BattleTurn, BattleCast: đối thủ của bên đi; BattleBlow: người chơi, README.md bảng giao thức); client hiện
chữ "Hồi sinh" (`txt_revive`) trên đầu bên đó và phát âm `atk_revive`, như game gốc làm khi cờ hồi sinh của nhân vật trong gói
kết quả bật (`sqlo.f == 1` → `sqnc.a3`, docs/app/checklist/04-fighters-skills.md B17).

## Quái chọn nước

Mỗi nước hợp lệ có điểm

```text
x = Σ piece[k] × số viên loại k của đợt đầu + cascade × số viên các đợt sau
    + extra_turn (nếu được đi tiếp) + first_found (nếu là nước hợp lệ đầu tiên khi quét)
```

rồi quái bốc thăm với xác suất tỉ lệ e^x (như `MobAiWeights` bên C#). Thứ tự quét: hàng trên xuống, trong hàng trái
sang, thử ô dưới trước ô bên phải.

**Quái khôn theo cấp** (`Catalog::mob_ai`): quái khai `ai` (độ khôn riêng) theo số của nó; không khai thì quái thường theo
bậc đầu của `[[ai_tier]]` có `max_level` ≥ cấp quái (quá bậc cuối thì bậc cuối), boss (`boss = true`) theo `ai_boss`.
Trang quản trị sửa được cả ba (khoá `mob_ai` và ô `ai` của `mobs`, [admin.md](admin.md#độ-khôn-quái)). Trọng số bốn bậc từ
cấp 10 và boss fit trên 626.043 nước đổi viên của quái trong 78.625 trận của game gốc (`npm run mob-ai`,
[07-auto-battle](../../../docs/app/events/07-auto-battle.md#quái-khôn-theo-cấp-boss-khôn-nhất-2811)) [Đo]; bậc 1–9 do chủ
game thêm 09/12 cho người mới (tính cách bậc tới 29 nhân nhỏ lại cho độ khôn 20%; game gốc không có, quái game gốc nhỏ nhất
đo được là cấp 7):

| Bậc | Cấp quái | Kiếm | Tim | Thêm lượt | Độ khôn (`match3::smartness`) | Game gốc đo được |
|---|---|---:|---:|---:|---:|---:|
| 1 | 1–9 | 0,26 | 0,21 | 0,71 | 20% | (không có bậc riêng) |
| 2 | 10–29 | 0,54 | 0,43 | 1,47 | 40% | 33–45% |
| 3 | 30–46 | 0,58 | 0,45 | 1,86 | 48% | 50–53% |
| 4 | 47–83 | 0,83 | 0,64 | 2,39 | 60% | 62–66% |
| 5 | ≥ 84 | 1,30 | 0,99 | 3,70 | 75% | 79–81% |
| boss | mọi cấp | 1,56 | 1,12 | 4,20 | 78% | 80–86% |

<a id="độ-khôn"></a>**Độ khôn** (`match3::smartness`, `crates/core/src/match3/smart.rs`): đo như script trên đo quái game gốc.
Điểm mỗi nước = số viên kiếm, tim, âm dương, đào của đợt đầu, cộng 10 nếu được thêm lượt; độ khôn một bàn = (điểm kỳ vọng
của nước quái chọn − điểm trung bình các nước) / (điểm cao nhất − điểm trung bình); 0 là chọn bừa, 1 là luôn chọn nước điểm
cao nhất. Server tính kỳ vọng thẳng từ xác suất chọn của từng nước trên 300 bàn mới cố định (mầm cố định), nên cùng trọng
số luôn ra cùng số; ra thấp hơn số đo trên trận thật vài điểm (bàn trận thật có viên đặc biệt và đã qua nhiều lượt) nhưng
giữ đúng thứ tự. `match3::with_smartness(base, %)` tìm hệ số nhân cả bộ `base` (giữ tính cách) cho độ khôn gần nhất; tính
cách của quái gốc không nhắm đúng thước đo nên nhân mãi cũng chỉ tới một mức (bậc tới cấp 29 khoảng 80%), xin cao hơn thì
dùng bộ chấm đúng thước đo (kiếm, tim, âm dương, đào mỗi viên 1, thêm lượt 10). Trọng số làm tròn 3 số lẻ.

Mô phỏng 1000 trận mỗi ô, nhân vật cấp 1 chưa cộng điểm, chọn nước khôn và dùng kỹ năng 25 nội lực ngay khi đủ:

| Quái | Hỏa | Lôi | Thủy | Quái dùng kỹ năng mỗi trận |
|---|---:|---:|---:|---:|
| Lợn Rừng (cấp 1) | 99% | 68% | 91% | 0,2–0,8 |
| Sói Xám (cấp 3) | 83% | 13% | 45% | 0,5–1,0 |

Lôi yếu nhất ở cấp 1 vì Tấn công khởi đầu chỉ 9, như game gốc. Nếu quái không dùng kỹ năng thì Lôi thắng Lợn Rừng
95%, Sói Xám 42%.

**Hai quái mẫu** (tên do project đặt) theo thang quái thật cấp thấp trong các trận đã ghi: Gà Điên cấp 1 có 50 HP;
Heo Mọi cấp 7 có 146 HP; Kẻ Gây Rối cấp 7 có Tấn công 18, P.Thủ 10. Tim ~4,4, đào ~4,5, âm dương ~2,5 mỗi viên [Đo].

## Quái dùng kỹ năng

Đo trên 45.135 lượt quái đủ nội lực, bộ F3
([07-auto-battle](../../../docs/app/events/07-auto-battle.md#quái-dùng-kỹ-năng-2911)) [Đo]:

- Ở lượt của quái, nếu có kỹ năng đủ nội lực thì quái dùng kỹ năng với xác suất `mob_skill_chance` (50%). Tỉ lệ này
  như nhau ở mọi mức nội lực, mọi cấp quái, cả boss.
- Quái bốc đều một kỹ năng trong số đủ nội lực. Có 25–49 nội lực thì chỉ dùng được kỹ năng gốc; từ 50 thì có thêm kỹ
  năng 50 nội lực.
- Không dùng kỹ năng thì quái đổi viên.
- Kỹ năng của quái đánh như của người chơi. Cấp kỹ năng là `mob_skill_level` (1): quái game gốc từ cấp 7 tới cấp 105,
  cả boss, đều đánh `W × (3 + S) + 11`, tức kỹ năng gốc cấp 1.
- Kỹ năng của quái là `skills` nếu khai, không thì mọi kỹ năng cùng hệ với quái, kể cả các kỹ năng chỉ tăng chỉ số hay
  trừ nội lực (Kim Cang Hộ Thể, Độc Thủy Ám Thuật… như game gốc). Kỹ năng không có hiệu ứng nào server làm được thì bỏ.
- Server gửi BattleCast với bên 1.

## Kỹ năng

Ở lượt mình: tốn nội lực, tác động lên bàn, rồi bàn rơi như sau một nước đi (BattleCast). Đo trên game gốc (bộ F3,
[07-auto-battle](../../../docs/app/events/07-auto-battle.md#kỹ-năng-phá-quân-2911)) [Đo]:

- **Mọi viên bị phá hay rơi theo chuỗi tính như viên ăn được.** Âm dương cho nội lực, tim hồi máu, đào thêm nộ, giọt
  nước, sao cho EXP, vàng cho điểm thanh vàng. Kiếm lửa bị phá cũng nổ 3×3 [Đo Q5].
- **Kỹ năng có K đánh `W × (3 + số kiếm ăn được) + K`.** Số kiếm gồm cả kiếm bị phá và kiếm rơi theo chuỗi. Nộ đầy
  thì phần kiếm gấp đôi (K thì không). Game gốc không hụt, không chí mạng (bản làm lại: theo cấu hình,
  [Né kỹ năng](#né-kỹ-năng), [Chí mạng kỹ năng](#chí-mạng-kỹ-năng), mặc định cũng không).
- **Kỹ năng không có K** (Hỏa Kiếm Thuật) không tự đánh. Kiếm rơi theo chuỗi sau nó đánh như nước đi thường: có thể
  hụt hay chí mạng.
- **Cách chọn ô:**
  - phá vùng: số vùng bốc đều trong khoảng; mỗi vùng tính từ góc trên trái và nằm trọn trong bàn; các góc khác nhau,
    bốc đều, nên vùng có thể chồng nhau;
  - phá quân ngẫu nhiên: số quân bốc đều trong khoảng, các ô khác nhau;
  - phá hàng ngang hay hàng dọc: các hàng khác nhau, bốc đều;
  - kiếm lửa: biến quân thường (không phải viên đặc biệt) thành kiếm lửa, không phá.
- **"Vùng 3x4" là 3 cột × 4 hàng.**
- Đợt phá của kỹ năng không tính là một đợt và không tự cho đi tiếp. **Được đi tiếp** khi chuỗi rơi sau đó có đoạn
  ≥ 4, hoặc trúng `keep_turn`% (Hỏa Kiếm Thuật 51–60%; game gốc cấp 10: 56% trên 405 lần).
- Hồi `heal` HP và `heal_percent`% HP tối đa (Hàn Lưu Thánh Thủy 11–30%).


### Chí mạng kỹ năng

[project đặt 11/12, chủ game chốt; game gốc không có: kỹ năng có K không chí mạng lần nào [Đo]]. Bốn ô của `[battle]`,
sửa được ở trang quản trị (Trận & nhân vật › Luật trận `/battle`, thẻ "Chí mạng"; khoá `battle`, áp từ lượt sau):

| Ô | Mặc định | Nghĩa |
|---|---|---|
| `skill_crit_rate` | 0 | % chỉ số Chí mạng của bên đánh áp cho kỹ năng có K (0–500). 0 = như game gốc, 100 = cùng tỉ lệ đòn kiếm, 200 = gấp đôi |
| `skill_crit_multiplier` | 1,5 | kỹ năng chí mạng nhân số này (1–100), riêng với `crit_multiplier` của đòn kiếm |
| `skill_crit_on_k` | true | nhân cả K; `false` = chỉ nhân phần kiếm `H × (3 + S) / 3` |
| `crit_cap` | 100 | trần % chí mạng của mọi đòn (0–100), cả kỹ năng |

- Tỉ lệ = min(Chí mạng × `skill_crit_rate` / 100, `crit_cap`). Chí mạng 40, rate 50: 20%; rate 200, trần 30: 30%. Với
  `crit_mode = "ratio"` Chí mạng nhân thêm phần còn lại sau Chí mạng bên bị đánh trước khi nhân rate
  ([Công thức chí mạng](#công-thức-chí-mạng)).
- Sát thương: nộ đầy gấp đôi phần kiếm trước, rồi chí mạng, rồi trừ hấp thụ (như đòn kiếm):
  `round((H × (3 + S) / 3 + K) × skill_crit_multiplier)` (hay `round(H × (3 + S) / 3 × skill_crit_multiplier) + K`).
- Mọi trận (quái, boss, Bạch Hổ, Đấu Trường, Khiêu chiến) cùng luật. Quái theo Chí mạng của nó: mặc định 0 nên không chí
  mạng; cho quái Chí mạng ở Chỉ số quái thì kỹ năng của nó cũng chí mạng.
- Kỹ năng không có K (Hỏa Kiếm Thuật) và kỹ năng chỉ hồi máu không theo luật này: kiếm rơi theo chuỗi của Hỏa Kiếm Thuật
  vẫn chí mạng như đòn kiếm.
- Chỉ bốc số khi tỉ lệ > 0, nên với mặc định dãy số của trận như trước khi có luật này.
- BattleCast có sẵn cờ chí mạng; client Unity tô số sát thương như đòn kiếm chí mạng, không cần bản client mới.
- Test: `skills_never_crit_by_default_like_the_original`, `skill_crits_follow_the_config`,
  `skill_crit_chance_scales_the_crit_stat_and_stops_at_the_cap`, `crit_cap_limits_sword_crits_and_the_pvp_preview`,
  `mobs_and_duels_use_the_same_skill_crit_rule`, `tuning::tests_world::battle_skill_crit_edits_and_checks`.

### Công thức chí mạng

[project đặt 11/12, chủ game chốt; game gốc chỉ nhìn bên đánh]. Hai ô của `[battle]`, sửa ở trang quản trị (Luật trận,
thẻ "Chí mạng"; áp từ lượt sau):

| Ô | Mặc định | Nghĩa |
|---|---|---|
| `crit_mode` | `"flat"` | `flat` = Chí mạng bên đánh, như game gốc. `ratio` = chia theo Chí mạng bên bị đánh |
| `crit_k` | 100 | `ratio`: bên bị đánh có bấy nhiêu Chí mạng thì Chí mạng bên đánh còn một nửa (> 0) |

- `ratio`: tỉ lệ = min(Chí mạng bên đánh × `crit_k` / (`crit_k` + Chí mạng bên bị đánh), `crit_cap`).
- Lý do: chủ game muốn hai bên cùng nhiều Chí mạng thì triệt tiêu bớt, chênh nhiều thì gần trần, nhưng không bao giờ về 0
  (kiểu trừ thẳng làm 100% đánh 120% thành 0%, đã bỏ).
- Ví dụ `crit_k` 100, `crit_cap` 95: 100% đánh 100% → 50%; 100% đánh 120% → 45%; 120% đánh 100% → 60%; 100% đánh 6% →
  94%; 30% đánh 30% → 23%; đánh quái Chí mạng 0 giữ nguyên; quái Chí mạng 0 (152/164 quái production 11/12) không chí mạng.
- Đòn kiếm, kỹ năng có K (nhân `skill_crit_rate`), quái, boss, PK và xem trước PvP của trang quản trị (`/sim/pvp`) cùng
  công thức (`battle::crit_rate`). Mặc định `flat` nên dãy số trận như cũ.
- Trang quản trị tính lại ở admin/src/lib/crit.ts và hiện bảng xem trước "Đòn kiếm chí mạng".
- Test: `ratio_crit_shrinks_with_the_defenders_crit_but_never_to_zero`,
  `tuning::tests_world::battle_crit_formula_edits_and_checks`.

### Công thức hụt

[project đặt 11/12, chủ game chốt; game gốc chỉ có công thức logistic]. Bốn ô của `[battle]`, sửa ở Trận & nhân vật ›
Luật trận (`/battle`, thẻ "Sát thương"; khoá `battle`, áp từ lượt sau):

| Ô | Mặc định | Nghĩa |
|---|---|---|
| `miss_mode` | `logistic` | `logistic` = game gốc; `ratio` = theo tỉ lệ |
| `miss_k` | 3 | `ratio`: Chính xác nặng gấp bấy nhiêu Né tránh (> 0) |
| `miss_min`, `miss_max` | 0, 100 | % hụt tối thiểu, tối đa của mọi đòn, cả hai công thức (0 ≤ min ≤ max ≤ 100) |

```text
logistic  hụt = 1 / (1 + e^(−(Né tránh − Chính xác) / miss_scale))
ratio     hụt = miss_max% × Né tránh / (Né tránh + miss_k × Chính xác)      (số âm tính 0; Né tránh 0 thì 0)
rồi       chặn trong miss_min% .. miss_max%
```

- Vì sao có `ratio`: logistic tính theo **hiệu** hai số nên bằng nhau đã hụt 50%, và một thang không hợp mọi cấp (thang
  130 thì cấp cao chỉ còn 0% hay ~100%, thang 1000 thì người Chính xác cao vẫn hụt ~20%). Trên production 11/12: Lôi
  (3,5 Chính xác mỗi Thân Pháp, công cũng từ Thân Pháp) Chính xác 3.000–5.000, Hỏa và Thủy dồn Sức mạnh / Nội lực chỉ
  30–1.200; thang 1000 cho Thủy đánh Lôi hụt 72–89%, Hỏa đánh quái ngang cấp hụt 60–66%.
- `ratio` chỉ theo **tỉ lệ** hai số: nhân cả hai lên thì hụt giữ nguyên, cấp nào cũng như nhau; không bao giờ quá
  `miss_max`.
- Ví dụ `ratio`, `miss_k` 3, 2–40% (số thật production 11/12):

| Chính xác bên đánh / Né tránh bên bị đánh | logistic thang 1000 | ratio |
|---|---|---|
| bằng nhau | 50% | 10% |
| Né tránh gấp đôi | 73% | 16% |
| 40 (Thủy dồn Nội lực) / 1.365 (Ngưu Ma Thống Lĩnh) | 79% | 37% |
| 536 / 1.803 (Thủy đánh Thủy, Khiêu chiến) | 78% | 21% |
| 1.202 / 2.143 (Thủy đánh Lôi) | 72% | 15% |
| 5.001 / 1.365 (Lôi đánh quái) | 2,6% | 3,3% |
| quái 3.796 / 3.033 (Thủy cộng Thân Pháp) | 32% | 8% |

- Mặc định (`logistic`, 0–100) đúng như game gốc, kể cả dãy số của trận: chặn 0..1 không đổi số nào.
- Mọi trận (quái, boss, Bạch Hổ, Đấu Trường, Khiêu chiến) và xem trước Khiêu chiến của trang quản trị
  (`battle::pvp::preview`) cùng công thức; kỹ năng có K bị né ở `skill_miss_rate`% số này ([dưới](#né-kỹ-năng)).
- Client không tính hụt (server gửi cờ hụt), không cần bản client mới.
- Code: `battle::miss_rate`; trang quản trị `admin/src/lib/miss.ts` cùng công thức. Test:
  `default_miss_is_the_original_logistic`, `ratio_miss_stays_between_the_floor_and_the_ceiling`,
  `miss_floor_and_ceiling_also_cap_the_logistic`, `tuning::tests_world::battle_miss_formula_edits_and_checks`,
  `admin/src/lib/miss.test.ts`.

### Né kỹ năng

[project đặt 11/12, chủ game chốt; game gốc không có: kỹ năng có K không hụt lần nào [Đo]]. Ô `skill_miss_rate` của
`[battle]`, sửa ở Trận & nhân vật › Luật trận (`/battle`, thẻ "Sát thương"; khoá `battle`, áp từ lượt sau):

| Ô | Mặc định | Nghĩa |
|---|---|---|
| `skill_miss_rate` | 0 | % tỉ lệ hụt của đòn kiếm áp cho kỹ năng có K (0–100). 0 = luôn trúng như game gốc, 100 = né như đòn kiếm |

- Tỉ lệ né = `skill_miss_rate` / 100 × tỉ lệ hụt của đòn kiếm ([Công thức hụt](#công-thức-hụt); mặc định
  1 / (1 + e^(−(Né tránh bên bị đánh − Chính xác bên đánh) / `miss_scale`))).
  Ví dụ `miss_scale` 130: Né tránh bằng Chính xác thì đòn kiếm hụt 50%, `skill_miss_rate` 50 thì kỹ năng bị né 25%;
  người chơi Chính xác 30 đánh quái mặc định (Né tránh −250) thì đòn kiếm hụt 10,4%, rate 100 thì kỹ năng cũng 10,4%.
- Bị né: cả kỹ năng gây 0 (phần kiếm và K), không chí mạng, nộ giữ nguyên, không hút máu, không hút nội lực, không làm
  yếu đối thủ. Nội lực vẫn tốn; viên bị phá, hồi máu, tăng chỉ số của chính mình vẫn có. Né bốc số trước nộ, chí mạng.
- Không bị cản đòn (thú cưng chỉ cản đòn kiếm, như trước).
- Mọi trận (quái, boss, Bạch Hổ, Đấu Trường, Khiêu chiến) cùng luật, hai chiều: quái né kỹ năng của người chơi theo Né
  tránh của quái, người chơi né kỹ năng của quái theo Né tránh của mình.
- Kỹ năng không có K (Hỏa Kiếm Thuật) không theo luật này: kiếm rơi theo chuỗi vẫn hụt như đòn kiếm.
- Chỉ bốc số khi tỉ lệ > 0, nên với mặc định dãy số của trận như trước khi có luật này.
- BattleCast có sẵn cờ hụt; client Unity hiện chữ hụt như đòn kiếm, không cần bản client mới.
- Test: `skills_never_miss_by_default_like_the_original`, `skill_miss_follows_the_config`,
  `tuning::tests_world::battle_skill_miss_edits_and_checks`.

## Hiệu ứng nhiều lượt

Cả 27 kỹ năng đều dùng được trong trận, người chơi lẫn quái. Đo trên game gốc (bộ F3,
[07-auto-battle](../../../docs/app/events/07-auto-battle.md#hiệu-ứng-nhiều-lượt-của-kỹ-năng-2911)) [Đo]:

- **Tăng chỉ số** (`buff`): Đại Lực Công 1002 tăng Tấn công, Kim Cang Hộ Thể 2001 tăng P.Thủ, Lôi Thần Nhập Thể 2002
  tăng Né tránh của người dùng `amount` trong `turns` nước. Đại Lực Công còn luôn được đi tiếp (`keep_turn = 100`).
  Chỉ số tăng được cộng thẳng vào chỉ số trong công thức đòn, hụt. Game gốc: Tấn công 564 đánh 3 kiếm 461, sau Đại Lực
  Công cấp 1 (+7) là 467 = 461 × 571 / 564.
- **Tăng theo %** (`buff.percent = true`, chỉ Tấn công và P.Thủ): `amount` là % chỉ số gốc của người dùng lúc dùng kỹ năng
  (chưa tính hiệu ứng nào), làm tròn xuống; mô tả viết "Tăng N% …". Kim Cang Hộ Thể trong `data/world.toml` dùng kiểu này từ
  30/12 [chủ game đặt]: 5% ở cấp 1, mỗi cấp +1%, cấp 11 nhảy 2%, 25% ở cấp 20 (game gốc cộng thẳng 10 → 167, yếu dần khi
  P.Thủ lên cao). Auto của app chấm 1% bằng 167/25 điểm (`AutoAiSpec.PercentBuffPoints`). App 1.0.11 trở về trước vẫn
  hiện mô tả cũ "Tăng 10 … 167 lực phòng thủ" trong bảng kỹ năng có sẵn (`Resources/SkillTree.txt`) tới bản app sau.
  Quái dùng kỹ năng (cấp `[battle] mob_skill_level`) mà `buff` có `mob_amount` thì cộng thẳng số đó, không theo %
  (`SkillUse::of_mob`): Kim Cang Hộ Thể của quái vẫn +10 ở cấp 1 như game gốc, quái P.Thủ cao không trâu thêm theo.
- **Giảm P.Thủ** (`weaken`, Chấn Lôi Ma Công 2004): sau phần sát thương, `chance`% làm đối phương giảm `amount` P.Thủ
  (không dưới 0) trong `turns` nước.
- **Đếm nước:** hiệu ứng có tác dụng ở `turns` nước ngay sau nước dùng kỹ năng, đếm **mọi nước của cả hai bên**, cả
  nước được đi tiếp. Mất lượt vì hết giờ hay dùng bình cũng tính là một nước. Game gốc: sau Kim Cang Hộ Thể (6 nước),
  đòn kiếm của người chơi ở nước thứ 1–6 nhẹ hơn (18/19 lần), từ nước thứ 7 thì như cũ (19/19).
- **Dùng lại** cùng kỹ năng khi hiệu ứng còn: làm mới (lượng và số nước của lần sau), không cộng dồn. Các kỹ năng
  khác nhau thì cộng.
- **Hút máu** (`drain`: Hỏa Long Chưởng 1005, Huyết Lôi Loạn Trảm 2005, Băng Long Chưởng 4005): `chance`% hồi cho
  người dùng `hp` HP, không quá sát thương vừa gây và HP đã mất. Đối phương không mất thêm HP.
- **Trừ nội lực** (`sap`, Độc Thủy Ám Thuật 4002): "Triệt tiêu X% năng lượng" là trừ X% **nội lực tối đa** của đối
  phương (X điểm, vì nội lực tối đa là 100), không dưới 0. Nộ không đổi. Game gốc: cấp 1 trừ đúng 23 nội lực
  (68 → 45, 18 → 0) ở cả 32 lần, không lần nào đổi nộ.
- Client biết hiệu ứng đang có qua khối chỉ số của mỗi bên trong BattleStart, BattleTurn, BattleItem, BattleCast (mã
  kỹ năng, chỉ số, lượng, số nước còn), và biết hút máu, trừ nội lực, giảm P.Thủ vừa xảy ra qua ba trường cuối của
  BattleCast.
- **Chưa khớp:** P.Thủ tăng trong game gốc làm đòn nhẹ đi ít hơn công thức của server: Kim Cang Hộ Thể cấp 1 (+10)
  làm đòn 3 kiếm của người chơi nhẹ 1,2–2,4% (4–8 HP trên 250–600). Cộng 10 vào P.Thủ trong `200 / (200 + P.Thủ)`
  thì ra khoảng 4%. Server vẫn cộng thẳng `amount`.

## Phần thưởng

### Thắng

EXP, Xu, điểm [thanh vàng](gold-bar.md), tiến độ bước nhiệm vụ diệt quái; đồ rơi xuống đất chỗ mình đứng, phải nhặt mới vào túi ([drops.md](drops.md)). EXP tính như game gốc, đo trên 66.807 trận thắng (bộ F3, 01–22/11) [Đo]; thỏi vàng thì khác game gốc (chủ game đặt): không trả Xu mà cộng điểm thanh vàng:

```text
d   = cấp mình − cấp quái
EXP = EXP gốc của quái × f(d) + 2 × giọt nước + 4 × sao      (phần sao, giọt không đổi theo cấp)
f(d)= 1 − 1% × d khi d > 0;  1 + 2,5% × min(−d, 8) khi d ≤ 0
Xu  = Xu gốc của quái                                         (quái game gốc không cho Xu gốc: 0)
Điểm thanh vàng = 2 × thỏi vàng                               (points_per_gold; game gốc: Xu = 2 × thỏi vàng [Đo])
d > 20: không được EXP, Xu, điểm thanh vàng nào              (2.847/2.847 trận ở d = 21 đều 0)
EXP gốc (quái không khai exp) = round(1,113 × cấp quái^1,522) (cấp 10: 37, cấp 46: 378, cấp 95: 1.141)
```

EXP gốc khớp trong ±5% với 38 loại quái cấp 7–95. Khi khớp phải trừ các trận có vật phẩm x2 EXP (nhân đôi cả EXP gốc
lẫn sao, giọt; Xu không đổi). Server làm x2 như vậy ([items.md](items.md#x2-exp)).

Quái Luyện Ngục 1–4 (M18–M21): EXP x2 trước các hệ số trên, thách đấu cần Nhẫn Luyện Ngục ([luyen-nguc.md](luyen-nguc.md)).

### Thua

Như game gốc, **hồi đầy HP** (243/259 trận ngay sau trận thua bắt đầu đầy HP) [Đo] và **mất EXP** theo cấp:
`round(0,615 × cấp^1,36)`, kèm Notice "Thua trận, mất N kinh nghiệm". Công thức khớp 245 dòng nhật ký của game
(cấp 15 mất 25, cấp 22 mất 41, cấp 40 mất 93, cấp 115 mất 391; lệch tối đa 1) và không phụ thuộc quái [Đo]. Không
xuống cấp: EXP trong cấp không âm. **Thua boss** (`boss = true`) thì không mất EXP, như game gốc
([10-quests](../../../docs/app/events/10-quests.md#boss)). `lose_hp_percent` (mặc định 100) đổi được mức HP sau khi
thua.

### Đầu hàng

Nút "Đầu hàng" → OK (gói Flee) **mất EXP như thua**: `round(0,615 × cấp^1,36)` (game gốc: cấp 15 mất 25, cấp 16 mất 27
[Đo, [07-auto-battle](../../../docs/app/events/07-auto-battle.md)]), nhưng **giữ HP lúc đó** (game gốc: "HP giữ nguyên") và
kèm Notice "Rời trận, mất N kinh nghiệm" (game gốc gửi câu này bằng `s2c/1256` [Đo A1,
[06-map-mobs](../../../docs/app/events/06-map-mobs.md#đầu-hàng)]). Không có bảng kết quả: client dỡ trận ngay như `sqnd.run`
([battle-screen](../../../docs/app/battle-screen.md#hộp-đầu-hàng)). Boss (`boss = true`) và boss thế giới: không mất EXP, không Notice, như thua.
Thoát hay mất kết nối giữa trận vẫn là bỏ chạy, không mất EXP (game gốc chưa đo).

### Boss thế giới

Boss có máu chung (`[[world_boss]]`): thua không mất EXP; thắng không có EXP, Xu, đồ rơi (quà chia theo sát thương
khi boss chết, gửi thư; [boss.md](boss.md)), như Bạch Hổ của game gốc. Bước "Gây N sát thương" và nhiệm vụ ngày "Tiêu diệt Boss" vẫn đếm.

### Hao độ bền

Sau mọi kết quả (thắng, thua, bỏ chạy, cả đầu hàng như B1) [Đo]: [items.md](items.md#độ-bền).

## Trận tính giờ

Game gốc có kiểu trận này ở Sơn Tặc (bản cũ, Q6–Q9) và Bạch Hổ (BH2): người chơi đi liên tục, quái không đổi viên mà
đánh theo đồng hồ qua `s2c/21`, khoảng 25–31 s một đòn [Đo, [05-battle](../../../docs/app/events/05-battle.md#trận-tính-giờ)].
Trận Luyện Ngục cũng vậy (người dùng 04/12; trận thua ngay của HB1 cũng đến bằng `s2c/21`).

Server làm cho **boss thế giới** (Bạch Hổ) và **quái đứng ở tầng Luyện Ngục** ([luyen-nguc.md](luyen-nguc.md)); boss bản đồ,
quái thường, tỷ thí vẫn theo lượt (người dùng 04/12):

- BattleStart kiểu 1; byte giây mỗi lượt là giây tới đòn đầu. Lượt luôn là của người chơi: nước, kỹ năng, bình không trao
  lượt, không có lượt thêm, không có BattleSkip.
- Mỗi `timed_blow_secs` giây (`[battle]`, mặc định bốc đều 25–31 s, người dùng 04/12) quái đánh **một đòn bằng một nước
  ăn 3 kiếm** của nó: cùng công thức kiếm (hụt, cản đòn, chí mạng, hấp thụ); quái không ăn viên nên không có nộ, không hồi
  máu, không dùng kỹ năng [project đặt; game gốc: Sơn Tặc cấp 9 đánh 46 ≈ 3 × 15]. Gói BattleBlow mang máu hai bên và giây
  tới đòn kế; đồng hồ không đặt lại khi người chơi đi nước.
- Hết HP vì đòn theo giờ là thua (BattleBlow lượt sau 255, rồi BattleEnd như thua thường). Mỗi đòn tính là một lượt quái
  cho hao độ bền ([items.md](items.md#độ-bền)).
- Client (`BattleFlow`): đồng hồ tới đòn quái đếm từ lúc vào trận (không chờ màn rải viên) và vẫn chạy khi đang diễn nước.
  Đòn tới lúc kết quả nước của mình chưa áp (cùng tick hay còn đang diễn) thì áp sau nước đó, vì kết quả nước mang HP từ
  trước đòn; HP cuối luôn là của đòn. Máu của đòn áp vào dữ liệu đúng thứ tự gói, còn cảnh quái lao lên chém (số sát thương,
  thanh máu) chờ tới lúc rảnh: đang ở lượt nhận nước, không chờ kết quả nước, hai người đã về chỗ. Thanh máu của mình chưa tính
  các đòn chưa chém (kể cả khi kết quả nước tới sau đã mang máu sau đòn), nên chỉ tụt lúc quái chém. Có đòn chờ diễn hay quái
  đang chém thì bàn không nhận nước mới, kể cả tự đánh, để nước của mình không chồng lên đòn quái (chủ game 29/12: ở Luyện Ngục
  lượt mình cứ trùng với quái); nút Kỹ năng, Túi vẫn bấm được (kỹ năng chờ hai người về chỗ mới đánh, bình chỉ rải lên thanh).
  Đòn hết trận cũng chờ nước của mình diễn xong; đòn thường còn chờ diễn lúc hết trận thì bỏ (máu đã áp, thanh máu hiện số
  cuối). Đồng hồ tới đòn kế (tự đánh, đồng hồ số) đếm lại lúc gói đòn tới; thanh thời gian về 0 lúc quái chém và đầy đúng lúc
  đòn kế tới. Bảng bên quái thay hàng nộ bằng thanh thời gian tới đòn kế, như Bạch Hổ của game gốc
  ([battle-screen](../../../docs/app/battle-screen.md#thanh-thời-gian-bạch-hổ)).

## Quái trên bản đồ

Mỗi `[[spawn]]` là một con đứng ở (x, y). Người dùng chốt 04/12:

- **Quái nhỏ** (`boss = false`): mỗi người đánh một bản riêng. Người khác đang đánh thì mình vẫn thách đấu được, trận và
  thưởng tính riêng; server không giữ chỗ nên Mobs luôn báo trạng thái 0. Đánh xong (thắng, thua hay bỏ chạy) quái vẫn
  đứng đó và đánh lại được ngay, như game gốc (người dùng thấy trên máy, 04/12).
- **Quái to** (`boss = true` không qua bể boss, ví dụ Thủ Lĩnh Sơn Tặc, các Tướng): dùng chung, một người đánh một lúc;
  người thứ hai bị báo "Quái đang bị người khác đánh". Vào trận, hết trận và hồi sinh đều gửi Mobs cho cả khu (trừ người
  đang đánh, họ nhận Mobs sau trận), nên mọi người thấy con quái đứng đánh (1), biến mất khi bị hạ (2) và hiện lại sau
  `respawn_secs` giây (0).
- **Boss bản đồ và boss thế giới**: máu chung, nhiều người đánh cùng lúc ([boss.md](boss.md)).

Trạng thái quái to giữ trong bộ nhớ server (`mobs`), tắt server thì mọi con hồi sinh.

## Người đánh người

Trận Khiêu chiến ở Đấu Trường ([arena.md](arena.md)) là trận `Battle::pvp`: bên `Player` là người mời, bên `Mob` là người được
mời, cả hai là người chơi vào trận với máu đầy.

- Đòn 3 kiếm theo `pvp::pvp_hit3` (`crates/core/src/battle/pvp.rs`, [Chưa đo đủ]), không theo `hit3`: công thức đánh quái không
  khớp hai trận đo ([arena.md](arena.md#sát-thương)). Hụt, chí mạng, nộ, kỹ năng, hiệu ứng như trận quái.
- Không cộng % sát thương lên quái (`vs_mob`), không tích EXP, điểm thanh vàng từ viên giọt nước, sao, vàng.
- Mỗi người nhận gói trận nhìn từ phía mình: `Battle::mirrored` đổi hai bên (cả lượt, hiệu ứng, bên vừa đi), bàn giữ nguyên.

## Thách đấu

Client gửi Challenge (mã spawn) khi nhát chém trên bản đồ chạm quái. Server mở trận khi nhân vật cùng bản đồ và **cách đường của quái**
tối đa `CHALLENGE_RANGE` = 3 ô (96 đơn vị server, `crates/core/src/data/check.rs`); xa hơn thì Notice "Hãy lại gần <tên> để thách đấu".

- **Đường của quái** (`MapLayout::mob_lane`, `crates/core/src/layout/`): `(x, y)` của `[[spawn]]` (hay chỗ của lần xuất hiện này với
  boss bản đồ) là chân quái ở ô sinh (cột `x / 32`, hàng `y / 32 − 1`); đường là dãy ô liền nhau trên hàng đó mà lớp 3 của lưới là 0
  hay 2, từ mép trái ô đầu tới mép phải ô cuối. Khoảng cách đo từ chân nhân vật tới chỗ gần nhất của đoạn ngang đó ở độ cao `y`
  (`near_span`). Bản đồ không có lưới, ô sinh ngoài lưới hay bị chặn thì đoạn chỉ là điểm `(x, y)` (như trước).
- **Vì sao không so với điểm sinh** [Đo + suy ra từ code client]: client game gốc tự cho quái đi qua lại trên đường đó, tốc độ 3/4/6 và
  hướng đầu bốc ngẫu nhiên cho từng con lúc dựng (`sqtf.a(2, 4)`, [mob-paths](../../../docs/app/mob-paths.md#luật)), không gửi vị trí
  quái lên server; client chỉ gửi `c2s/15` khi hộp chém 39 × 48 trước mặt chạm hộp quái tại chỗ quái **đang đứng trên màn**
  ([06-map-mobs](../../../docs/app/events/06-map-mobs.md#tấn-công-nút-chém-trên-bản-đồ-game-112)). Server gốc vì vậy không thể biết
  quái đang ở đâu, và đo được là nó **không kiểm khoảng cách** (bot gửi từ xa vẫn mở trận, 3/3 lần). Remake giữ việc kiểm (chặn bot gửi
  từ xa) nhưng chỉ chặt tới mức không bao giờ từ chối một lần chém hợp lệ: mọi chỗ quái có thể đứng đều nằm trên đường. Trước 03/12
  server so với điểm sinh nên quái đi xa điểm sinh hơn 96 (đường Gà Điên ô (15, 20) dài 448 đơn vị) thì người chơi đứng sát quái vẫn bị
  báo "Hãy lại gần" (lỗi PC 03/12).
- **96 lấy từ đâu**: số của project (cùng `TALK_RANGE`), không đo. Tầm chém của client gốc nhỏ hơn: hộp chém tới mép hitbox + 64 đơn vị
  client, hộp quái rộng `C − 18`, nên chân hai bên cách nhau tối đa ≈ 86 đơn vị client ≈ 57 đơn vị server theo ngang; dọc, đáy hộp quái
  nằm trong khoảng (đỉnh hitbox, chân + 30 đơn vị client). Phần dư che trễ mạng của vị trí Move (client gửi Move ngay trước Challenge,
  `RemoteWorld.FlushMove`).
- Test: `tests/challenge_tcp.rs` (M1 thật, Gà Điên spawn 2: đứng ở x 640 cách điểm sinh 160 vẫn đánh được; x 150 cách đầu đường 106 bị
  báo), `crates/core/src/layout/tests.rs` (`mob_lanes_match_the_m1_table`, `every_spawn_walks_a_lane_around_its_cell`).
