# Mã giới thiệu

Người mới nhập mã của người đã mời họ. Từ đó, mỗi lần người mới [ủng hộ](donate.md), người mời nhận thêm Kim theo %, và chính người mới cũng nhận thêm. Game gốc không có tính năng này: mọi luật và số ở đây là **project đặt**. Mặc định **tắt**.

Luật thuần ở `crates/core/src/referral/`; đọc, ghi, gửi thư ở `crates/server/src/referral.rs`; gói ở `packets/referral.rs`, `handlers/referral.rs`; lưu trữ ở `crates/storage/src/referral.rs` (migration 0084); web ở `crates/public/src/referral.rs`; quản trị ở `crates/admin/src/referral.rs`. Câu ở `crates/i18n/locales/referral/vi.toml`. Client: `games/Assets/Games/Core/Referral/`, tab ở [hud-windows.md](../../../docs/app/hud-windows.md#tab-giới-thiệu).

## Mã và nhập mã

Mỗi nhân vật có một mã riêng gồm **6 chữ cái in hoa ngẫu nhiên**, ví dụ `KTRMQB`: tạo lần đầu người chơi mở tab Giới thiệu hay trang Tài khoản khi tính năng đang bật, không trùng ai, không đổi. Mã chỉ dùng 18 chữ `BCFGHJKLMNPQRSTVXZ` (34 triệu mã): không có nguyên âm, D và W, vì bộ gõ tiếng Việt đổi chúng thành chữ có dấu (`AS` thành `Á`, `DD` thành `Đ`), và mã không ghép ra tiếng nào. Lúc nhập, chữ thường và dấu cách xen giữa đều được. Nhập ở Phúc lợi › Giới thiệu hay ở trang Tài khoản trên web. Mỗi nhân vật nhập một lần, không đổi; chỉ quản trị viên gỡ được.

Từ chối theo thứ tự:

| Khi | Vì sao |
|---|---|
| Đang tắt | |
| Đã nhập rồi | |
| Tài khoản tạo quá `entry_days` ngày | người chơi cũ không đi nhập mã của nhau |
| Không phải 6 chữ cái, hay không ai có mã đó | |
| Mã của chính mình | |
| Hai tài khoản từng vào game trên cùng một máy (`block_same_device`) | chặn tự mời nick phụ. So mã máy của [nhật ký đăng nhập](device.md), nên không bắt được nick phụ chơi ở máy khác |
| Người kia đã nhập mã của mình | hai người không giới thiệu lẫn nhau; kiểm cùng lúc với ghi, khoá cả hai nhân vật, nên hai người nhập cùng lúc cũng chỉ một người được |

## Thưởng

- Tính trên **Kim gốc** của lần ủng hộ (`donate::base_kim`: số tiền × tỉ lệ), không gồm bậc thưởng và khuyến mại. Phần lẻ dưới 1 Kim của mỗi bên được ghi lại và cộng vào lần ủng hộ sau của cùng cặp, nên mười lần 10.000 đồng được bằng một lần 100.000 đồng. Ví dụ 100.000 đồng, 1 Kim mỗi 1.000 đồng, 10% và 5%: người mời 10 Kim, người ủng hộ thêm 5 Kim.
- Chỉ tính lần ủng hộ **sau khi** nhập mã, theo giờ giao dịch tới; có `days` thì chỉ trong chừng đó ngày sau khi nhập. Đổi tỉ lệ có hiệu lực từ giao dịch sau.
- `cap`: người mời nhận tối đa chừng này Kim từ **mỗi** người nhập mã; phần của người ủng hộ không bị chặn.
- Cách trao theo `via_mail`. Bật (mặc định): thư Hệ Thống "Quà mã giới thiệu", mỗi người một thư. Tắt: cộng thẳng vào ví, ghi lịch sử đồ nguồn `referral`, người đang online thấy thông báo (người không online thì không có báo gì, chỉ thấy số Kim trong tab Giới thiệu); ví đầy thì vẫn gửi thư.
- Kim thưởng này không tính vào mốc tích luỹ của donate (mốc tính theo tiền).

**Không trả hai lần.** `referral::pay` chạy trong `donate::pay`, trước khi giao dịch thành `credited`. Lần đầu nó ghi số Kim của hai người vào `referral_grants` (khoá là mã giao dịch), rồi trao: thư có khoá `referral:<tx_id>`; cộng thẳng thì cộng ví và đánh dấu `inviter_credited`, `invitee_credited` trong một transaction. Dừng giữa chừng hay bấm Gửi lại: đọc lại đúng số đã ghi, bên nào đã cộng hay đã có thư thì bỏ qua, kể cả khi `via_mail` vừa đổi. Giao dịch được quản trị viên gán tay cũng đi đường này. Tắt tính năng khi một giao dịch đang gửi dở: số đã ghi vẫn được trả.

## Cấu hình

Khoá `referral` của [trang quản trị](#trang-quản-trị), cả `[referral]` của `data/world.toml`:

```toml
[referral]
enabled = false          # tắt: không nhập được mã, không ai nhận thưởng; quan hệ đã có vẫn giữ
percent = 5              # % Kim gốc cho người mời, 0–100
invitee_percent = 5      # % Kim gốc thêm cho người ủng hộ, 0–100
days = 0                 # thưởng trong chừng này ngày sau khi nhập mã; 0 là mãi mãi, tối đa 3650
cap = 0                  # Kim tối đa từ mỗi người nhập mã; 0 là không giới hạn
entry_days = 7           # tài khoản tạo chưa quá chừng này ngày mới nhập được; 0 là ai cũng nhập được
block_same_device = true
via_mail = true          # true: gửi thư; false: cộng thẳng vào ví
```

Bật thì ít nhất một trong hai tỉ lệ phải lớn hơn 0.

## Gói

Không tăng giao thức: client cũ không nhận hai gói s2c nên không có tab.

| | Gói | Thân |
|---|---|---|
| c2s 300 | Referral | `u8 việc`: 0 hỏi lại, 1 nhập mã `str mã`. Luôn trả ReferralInfo; nhập mã thì Notice (được hay lý do từ chối) đi trước. Dùng được trong trận. Client chỉ gửi sau khi nhận ReferralState bật |
| s2c 300 | ReferralState | `u8 bật`: gửi lúc vào game khi đang bật, và cho mọi người online khi quản trị viên lưu khoá `referral` |
| s2c 301 | ReferralInfo | `u8 bật` (0: hết gói), `u16 % người mời, u16 % người nhập mã, u32 số ngày được thưởng, u32 số ngày mình còn được thưởng` (đã nhập mã; 0: đã hết, hay thưởng mãi mãi), `str mã của mình, str tên người mời mình` (rỗng: chưa nhập), `str lý do không nhập được` (rỗng: nhập được), `u32 số người đã nhập mã của mình, u64 Kim đã nhận, u8 n, n × {str tên, u16 cấp, u64 Kim nhận từ người đó}`; n ≤ 50, mới nhập trước |

## Trên web

Thẻ Mã giới thiệu ở trang Tài khoản (`web/src/components/ReferralCard.tsx`), sau khi đã có nhân vật; máy chủ tắt thì không hiện. Có mã của mình và nút Sao chép, số người đã giới thiệu, ô nhập mã hay tên người mời. Như trang Donate, web **không nói Kim và không nói tỉ lệ**; API cũng không trả hai số đó.

`GET /api/v1/referral` và `POST /api/v1/referral {code}` (cookie phiên) cùng trả:

```json
{ "enabled": true, "code": "KTRMQB", "inviter": null, "canEnter": true, "refused": null, "invited": 9 }
```

`refused` là lý do không nhập được, `null` khi nhập được hay đã nhập rồi. Đang tắt thì `enabled: false`, các ô khác trống. Mã bị từ chối: 400, `details.field = "code"`.

## Trang quản trị

Màn **Donate › Mã giới thiệu** (`/donate/referral`): công tắc, hai tỉ lệ, gửi thư hay cộng thẳng, các giới hạn ở trên, ô thử "ủng hộ bao nhiêu thì mỗi bên nhận bao nhiêu", số liệu, danh sách ai nhập mã của ai.

| Method, đường dẫn | Quyền | |
|---|---|---|
| `GET /referrals?limit&offset&search` | Xem kinh tế | mới nhập trước; tìm theo mã giới thiệu đã nhập, hay đầu tên, ID của một trong hai người; mỗi dòng có mã đã nhập, số lần ủng hộ được tính, tổng tiền, Kim đã trả mỗi bên |
| `GET /referrals/stats` | Xem kinh tế | số người đã nhập mã, tổng tiền, tổng Kim đã trả, 20 người mời nhiều nhất |
| `DELETE /referrals/{id}` | Sửa kinh tế | gỡ mã mà nhân vật `id` đã nhập (nhập lại được nếu còn trong hạn); Kim đã trả không thu lại. Nhật ký `referral.remove` |

## Lưu trữ

- `referral_codes`: `character_id` (khoá chính), `code` (không trùng). Xoá nhân vật thì xoá theo.
- `referrals`: `invitee_id` (khoá chính), `inviter_id`, `created_at`. Xoá nhân vật thì xoá theo.
- `referral_grants`: `tx_id` (khoá chính), hai nhân vật, số tiền, Kim và phần lẻ mỗi bên, đã cộng thẳng chưa, giờ, thứ tự ghi `seq`. Không khoá ngoại nên giữ lại khi xoá nhân vật; xoá trắng máy chủ thì phải tự xoá bảng này, vì mã nhân vật dùng lại sẽ mang tổng cũ.

## Test

`crates/core/src/referral/tests.rs` (luật, làm tròn, giới hạn), `tests/referral_http.rs` (nhập mã trên web, thưởng qua webhook bằng thư và cộng thẳng, gửi lại không trả hai lần, ví đầy, màn quản trị; chạy cả PostgreSQL khi có `TEST_DATABASE_URL`), mẫu gói trong `tests/vectors/protocol.txt`.
