# Thanh vàng

Thanh thứ ba (màu vàng) của bảng Bản thân. Luật thuần ở `crates/core/src/gold_bar/` (`[gold_bar]`, cộng điểm, đổi thưởng),
cộng điểm trong `battle::rewards::apply_result_scaled`, đổi thưởng ở `crates/server/src/handlers/gold_bar.rs`
(`GoldBarStore::gold_bar_exchange`), lịch sử cho trang quản trị ở `crates/admin/src/gold_bar.rs`. Lời cho người chơi:
`crates/i18n/locales/gold-bar/vi.toml`.

**Khác game gốc, chủ game đặt** (project đặt): game gốc trả 2 Xu cho mỗi thỏi vàng ăn được
([battle.md](battle.md#phần-thưởng)). Ở đây thỏi vàng không trả Xu nữa mà làm đầy thanh vàng; thanh đầy thì đổi thưởng.

## Luật

| Luật | Server |
|---|---|
| Cộng điểm | Thắng một trận với quái: `điểm = số thỏi vàng người chơi ăn được trong trận × points_per_gold` (mặc định **2**), cộng vào thanh của nhân vật (`characters.gold_bar`) |
| Thỏi vàng tính | như trước khi có thanh: viên vàng bên người chơi ăn, kể cả viên bị kỹ năng phá hay rơi theo chuỗi ([battle.md](battle.md#kỹ-năng)); viên quái ăn không tính |
| Trận có điểm | đúng các trận trước đây trả Xu của thỏi vàng: thắng, còn cho thưởng (không cao hơn quái quá `reward_max_gap` cấp), không phải boss thế giới hay boss bản đồ người khác hạ. Ải Tiễu phỉ, quái thủ thành tính như quái thường |
| Không có điểm | thua, bỏ chạy, trận với người (Khiêu chiến, Đấu Trường xếp hạng: trận `Battle::pvp` không đếm thỏi vàng) |
| Luyện Ngục | điểm nhân `xu_percent`% của tầng, làm tròn gần nhất (1 thỏi = 2 điểm ở 40% là 1 điểm, tròn xuống thì mất trắng), đúng chỗ trước đây nhân Xu của thỏi vàng ([luyen-nguc.md](luyen-nguc.md#xu)) |
| Xu của trận | chỉ còn Xu gốc của quái (`mob.xu`, cũng nhân `xu_percent` ở Luyện Ngục) |
| Của ai | từng nhân vật |
| Mức đầy | `cap` (mặc định **10.000**) |
| Sự kiện, x2 EXP | không đổi điểm thanh vàng |

<a id="đổi-thưởng"></a>

## Đổi thưởng

Ngay sau mỗi trận thắng quái (kể cả trận không cộng điểm nào, để thanh còn đầy từ trước vẫn được đổi), **tự động**,
không cần người chơi bấm gì:

```text
trong khi thanh ≥ cap:
    thanh −= cap                       (phần dư ở lại trong thanh)
    tài khoản chưa nhận "lần đầu" trong kỳ này → trả first, ghi nhận đã nhận lần đầu
    đã nhận rồi                                → trả next
```

- **Lần đầu là của tài khoản**: mọi nhân vật của một tài khoản chung nhau. (Hiện mỗi tài khoản một nhân vật,
  `characters_one_per_account`; dấu "đã nhận lần đầu" vẫn lưu theo tên tài khoản.)
- **Kỳ** (`period`): `week` là từ 00:00 thứ Hai giờ Việt Nam (như [Điểm năng động](activity.md)), `month` là từ 00:00 ngày 1
  giờ Việt Nam. Sang kỳ mới chỉ tính lại "đã nhận lần đầu"; **điểm trong thanh giữ nguyên**, không có việc chạy lúc 0 giờ.
- Mỗi thưởng là một cặp loại tiền (Xu, Xu khóa hay Kim) và số: `first` mặc định **10 Kim**, `next` mặc định
  **10.000 Xu**.
- Điểm một trận đủ nhiều lần `cap` thì đổi nhiều lần liền nhau (lần đầu rồi các lần sau), tối đa `EXCHANGES_MAX` = 100 lần
  mỗi trận; phần còn lại đổi ở trận thắng sau (chỉ gặp khi `cap` vừa bị hạ thấp).
- **Cách trao** (`via_mail`, chủ game chọn 19/12, mặc định **bật**): bật thì ví không đổi, thưởng sau một trận nằm trong thư Hệ
  Thống "Thưởng Thanh vàng" không hết hạn, **mỗi loại tiền một thư** (19/12: nhận thư là nhận hết hay không nhận gì, để chung thì ví Xu
  đầy làm kẹt cả Kim), người chơi tự nhận ở
  [Hòm thư](mail.md); ai đầy thanh cũng được gửi. Tắt thì cộng thẳng vào ví như trước. Bản sửa `gold_bar` đã lưu trước khi có
  ô này được hiểu là bật.
- Chỉ khi cộng thẳng: thưởng không còn chỗ trong ví (loại tiền đó đã ở mức tối đa): dừng, điểm giữ nguyên (thanh có thể vượt `cap`), báo
  `gold-bar.wallet_full`; trận thắng sau thử lại.
- Server lưu **ngày** tài khoản nhận thưởng lần đầu gần nhất. "Đã nhận trong kỳ này" = ngày đó ≥ ngày đầu của kỳ chứa hôm
  nay, nên đổi `week` ↔ `month` giữa kỳ vẫn đúng. Ngày lấy theo đồng hồ của server (`Shared::clock`) lúc đổi, giờ Việt Nam.
- Sửa `cap`, thưởng, kỳ ở trang quản trị: có tác dụng từ lần cộng điểm sau. Hạ `cap` xuống dưới số điểm đang có thì nhân
  vật đó đổi ở trận thắng kế tiếp.

Lời cho người chơi (gói Notice, sau BattleEnd, như các lời khác của kết quả trận):

| Khoá | Câu |
|---|---|
| `gold-bar.exchanged` | Thanh vàng đã đầy, bạn nhận được 10 Kim. |
| `gold-bar.exchanged_many` | Thanh vàng đầy 4 lần, bạn nhận được 40.000 Xu. |
| `gold-bar.mailed` | Thanh vàng đã đầy, 10 Kim đã gửi vào Hòm thư. |
| `gold-bar.mailed_many` | Thanh vàng đầy 4 lần, 40.000 Xu đã gửi vào Hòm thư. |
| `gold-bar.wallet_full` | Thanh vàng đã đầy nhưng Xu đã tới mức tối đa nên chưa đổi được. |

Một trận ra cả lần đầu lẫn lần sau thì có hai lời: lời của lần đầu, rồi một lời gộp các lần sau. Gửi qua thư thì sau
CharacterInfo có thêm MailNew và MailUnread (chấm đỏ Hòm thư). Người chơi không có cửa
sổ lịch sử trong game.

## Lưu và khoá

- Cộng điểm đi trong transaction của kết quả trận (`act`, `Store::update_player`) cùng EXP, Xu.
- Thanh đủ `cap` thì server chạy tiếp `GoldBarStore::gold_bar_exchange`, **một transaction riêng**: khoá dòng nhân vật
  (`FOR UPDATE`), rồi khoá dòng `gold_bar_accounts` của tài khoản (`FOR UPDATE`; thêm dòng nếu chưa có), chạy
  `gold_bar::settle`, ghi nhân vật, ngày nhận lần đầu và một dòng `gold_bar_log` cho mỗi lần đổi. Hai nhân vật của một
  tài khoản đổi cùng lúc chạy lần lượt ở khoá thứ hai nên chỉ một bên nhận thưởng lần đầu. Thứ tự khoá:
  [storage.md](storage.md#thứ-tự-khoá).
- `via_mail` bật: thư đi qua `Player::outbox`, cùng transaction đó, nên không có lúc trừ điểm mà thiếu thư hay ngược lại. Khoá
  thư `gold_bar:<ms>:<số thứ tự>` mỗi thư một khoá.
- Transaction đổi thưởng lỗi (database) thì không mất gì: điểm đã cộng vẫn ở trong thanh (≥ `cap`), trận thắng sau đổi
  tiếp; lỗi chỉ ghi log, kết nối không bị đóng.
- Tiền thưởng vào [lịch sử đồ](admin.md#lịch-sử-trận-và-đồ) với nguồn **`gold_bar`** (không lẫn với `battle`), nên Dòng tiền của
  trang Kinh tế thấy riêng khoản này. Gửi qua thư thì tiền vào ví lúc người chơi nhận, nguồn **`mail`** như mọi thư; từng
  lần đổi vẫn xem được ở Lịch sử dưới đây.

<a id="lịch-sử"></a>

## Lịch sử

Chỉ trang quản trị đọc. Mỗi lần đổi một dòng `gold_bar_log` (migration 0060), giữ mãi: lúc đổi (ms Unix), tài khoản, nhân
vật, ngày đầu của kỳ, mức thưởng (1 lần đầu, 2 các lần sau), loại tiền (0 Xu, 1 Xu khóa, 2 Kim), số, `cap` đã dùng, điểm
của thanh trước và sau lần đổi. API: `GET /gold-bar/history` ([admin.md](admin.md#thanh-vàng)).

<a id="cấu-hình"></a>

## Cấu hình

```toml
[gold_bar]              # không khai thì đúng các số này
points_per_gold = 2     # điểm mỗi thỏi vàng; 0–1.000 (0: thỏi vàng không cho điểm)
cap = 10000             # mức đầy; 100–1.000.000.000
period = "week"         # "week" hay "month"
first = { currency = 2, amount = 10 }       # currency: 0 Xu, 1 Xu khóa, 2 Kim; amount 1–1.000.000.000
next = { currency = 0, amount = 10000 }
via_mail = true         # true: gửi vào Hòm thư; false: cộng thẳng vào ví
```

Sửa lúc chạy: khoá `gold_bar` của trang quản trị (nhóm quyền Phần thưởng; trang **Thanh vàng**). Kiểm lúc khởi động và lúc
lưu (`gold_bar::problems`): các khoảng trên, loại tiền 0–2. `[battle] xu_per_gold` đã bỏ: file hay bản sửa `battle` đã lưu
còn dòng này vẫn đọc được, giá trị bị bỏ qua.

<a id="gói-tin"></a>

## Gói tin (giao thức 15)

| Gói | Thêm |
|---|---|
| CharacterInfo (s2c 8) | cuối gói: `u64 điểm thanh vàng, u64 mức đầy` (lúc vào game và mỗi lần gửi lại, kể cả sau trận) |
| BattleEnd (s2c 20) | sau danh sách đồ rơi: `u64 điểm thanh vàng` vừa cộng (0 khi thua, bỏ chạy, trận với người). `u64 Xu` chỉ còn Xu gốc của quái |

Sau trận thắng server gửi BattleEnd, các Notice (kể cả lời đổi thưởng) rồi CharacterInfo đã có thanh sau khi đổi. Client
vẽ thanh = điểm / mức đầy. **Server (giao thức 15) và bản Game phải lên cùng lúc**: client cũ không vào được server mới và
ngược lại.

## Test

- `crates/core/src/gold_bar/tests.rs`: mặc định, ngày đầu kỳ, chưa đầy, lần đầu rồi lần sau, dồn nhiều lần một lúc, tuần
  mới, tháng mới, đổi tuần ↔ tháng, hai nhân vật một tài khoản chung lần đầu, ví đầy, `EXCHANGES_MAX`, loại tiền do quản
  trị chọn, số sai, đọc TOML/JSON.
- `crates/core/src/battle/rewards/tests.rs`, `battle/tests.rs`, `luyen_nguc/tests.rs`: thỏi vàng thành điểm chứ không thành
  Xu, chỉ khi thắng, quái ăn và trận với người không đếm, `xu_percent` của tầng.
- `tests/gold_bar_tcp.rs` (bộ nhớ, và PostgreSQL khi có `TEST_DATABASE_URL`): điểm sau trận thắng, cộng dồn, vào lại game,
  thua không cộng, đổi lần đầu / lần sau / 4 lần một lúc / tuần mới, lịch sử, nguồn `gold_bar` của lịch sử đồ.
- `tests/arena_tcp.rs`: trận với người kết thúc với 0 điểm, thanh của cả hai bên không đổi.
- `via_mail`: `crates/core` (ví không đổi, mỗi loại tiền một thư, ví đầy vẫn đổi), `tests/gold_bar_tcp.rs` (bộ nhớ và PostgreSQL:
  MailNew ngay sau trận, hai thư cùng một ms, Nhận hết vào ví).
- `crates/core/src/tuning/tests.rs`: khoá `gold_bar` thay luật và kiểm số; bản vá `battle` cũ còn `xu_per_gold` vẫn áp được.
- `crates/admin/src/tests/gold_bar.rs`: khoá `gold_bar` (đọc, sai luật, áp dụng, về mặc định), quyền, lịch sử và các lọc.
- `crates/server/src/packets/snapshots.rs`, `tests/vectors/protocol.txt`, `tests/vectors/battle-replay.txt`: byte của
  CharacterInfo, BattleEnd.
