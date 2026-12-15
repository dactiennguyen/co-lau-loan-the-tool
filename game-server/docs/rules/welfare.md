# Phúc lợi

Điểm danh tháng, Quà thăng cấp, Quà online và chấm đỏ của nút Phúc lợi. Luật thuần ở `crates/core/src/welfare/`, gói ở `crates/server/src/handlers/welfare.rs` và `crates/server/src/packets/welfare/`, cấu hình ở bảng `[welfare]` của `data/world.toml`, bảng `character_welfare` (migration 0015).

Theo game gốc: phiên **PL1** (20/11, game 1.1.0, akaito cấp 54) trong [18-players-checkin](../../../docs/app/events/18-players-checkin.md#điểm-danh), bản bot ở [Phúc lợi bằng Node.js](../../../docs/integration/nodejs/welfare.md) và [Phúc lợi của app](../../../docs/integration/rust/features.md#phúc-lợi). Tab Giftcode ở [Mã quà tặng](giftcode.md). Các tab khác của Phúc lợi gốc (Tri ân, Mua chung, Nạp đầu) chưa làm.

Nhãn: **[Đo]** đo trên game gốc, **[Suy luận]** suy ra từ số đo, **[Đoán]** project tự chọn.

## Luật chung

- Quà vào **thẳng túi và ví**, không qua hòm thư [Đo]. Mọi món đã **khoá giao dịch** [Đo: quà ngày "Đều khoá"; mốc thăng cấp, online cũng vào túi], trừ món admin đặt Không khóa ([items.md](items.md#quà-cấu-hình-khoá-từng-món)); Xu khóa vào ví Xu khóa.
- Ngày theo **giờ Việt Nam** (UTC+7), sang ngày mới lúc **00:00**, cùng cách tính với [nhiệm vụ hằng ngày](daily.md) [Đo: giờ reset của `s2c/1239` là 21/11 00:00]. Đồng hồ là `Shared::clock` (ms Unix), test thay bằng đồng hồ giả.
- Trạng thái mỗi mốc: **0 chưa đủ, 1 nhận được, 2 đã nhận** [Đo].
- Nhận một mốc hay **Nhận tất cả** (mã mốc 0, như nút "Nhận quà" nhận mọi mốc đủ điều kiện một lần của game gốc): được thì "**Đã nhận N phần thưởng**" [Đo], không còn gì thì "**Không có phần thưởng nào để nhận**" [Đo]. Một mốc đã nhận: "Phần thưởng này đã nhận rồi", chưa đủ: "Chưa đủ điều kiện nhận phần thưởng này" [Đoán: chưa đo câu của game gốc].
- **Túi đầy** ("Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa", câu của game gốc ở hòm thư) hay **Xu khóa vượt trần** (`XU_MAX`): mốc đó bị từ chối, giữ trạng thái nhận được, lần sau nhận tiếp; các mốc khác vẫn nhận. Nhận tất cả mà có mốc bị từ chối: "Đã nhận 2 phần thưởng, còn 2 phần thưởng chưa nhận: Rương đã đầy…" [Đoán].
- Một mốc **không nhận được hai lần**: mọi thao tác chạy trong `Store::update_player` (transaction, khoá dòng nhân vật trước), nên hai gói tới cùng lúc nối đuôi nhau, gói sau thấy mốc đã nhận ([storage.md](storage.md)). Có test hai transaction song song trên bộ nhớ và PostgreSQL, và hai gói Nhận liền nhau qua TCP.
- Điểm danh và Nhận **không làm được trong trận** ("Đang trong trận"); mở bảng thì được.

## Điểm danh tháng (sự kiện 64 của game gốc)

- Mỗi ngày điểm danh **một lần** [Đo]. Lần hai: "**Hôm nay bạn đã điểm danh**" [Đo], không đổi gì.
- Mỗi lần nhận **ngẫu nhiên một** trong 10 quà ngày [Đo 1 lần: akaito được Đá cấp 6, chỉ số 6]: 0 Xu khóa ×1.500, 1 Xu khóa ×3.000, 2 Hoàn Linh Dược ×5, 3 Kim Đan Dược ×5, 4 Búa Sửa Chữa ×5, 5 Đá cấp 5 ×2, 6 Đá cấp 6 ×1, 7 Đá cấp 7 ×1, 8 Vé may mắn ×1, 9 Tăng Kinh Nghiệm ×1 [Đo]. Câu: "**Điểm danh ngày 20: nhận 1 Đá cấp 6**" [Đo]; quà Xu khóa ghi "nhận 1.500 Xu khóa" [Đoán].
- **Bốc đều** 10 món [Đoán: 2 byte sau mỗi quà ngày của `s2c/1236` là 0 ở PL1, có lẽ là trọng số]. Món của một ngày cố định theo mã nhân vật, ngày và seed của server (`welfare::day_pick`, như cách bốc nhiệm vụ ngày): túi đầy thì điểm danh bị từ chối, **chưa tính là đã điểm danh**, dọn túi rồi điểm danh lại vẫn ra đúng món đó, không bốc lại được [Đoán].
- Lưu **mặt nạ ngày** trong tháng: bit `ngày − 1` (ngày 20 là `0x00080000`) [Đo]. Sang tháng mới mặt nạ và các mốc tháng đã nhận về 0.
- **Mốc tháng** theo số ngày đã điểm danh trong tháng [Đo]: 299 = 7 ngày → 1 Vé may mắn; 300 = 14 ngày → 1 Đá cấp 7; 301 = 21 ngày → 1 Bùa bảo vệ sơ cấp; 302 = 28 ngày → 1 Tăng Kinh Nghiệm + 1 Vé may mắn. **Tự nhận lúc điểm danh** đủ ngày (`welfare::month_auto`, trong `check_in`): client 1.1.2 không có gói nhận mốc tháng, hộp mốc ghi "Tự nhận khi điểm danh đủ N ngày trong tháng" [Đo code: `com.g.g.sql.a(FF)Z` 0x2f51244, [18-players-checkin.md](../../../docs/app/events/18-players-checkin.md)]. Mốc vừa trao nằm trong `claimed` của kết quả điểm danh, kèm Notice "Điểm danh đủ 7 ngày: nhận 1 Vé may mắn" [Đoán: gói và câu của game gốc lúc đó chưa đo]. Mốc không trao được (túi đầy) giữ trạng thái nhận được: lần điểm danh sau trao tiếp, và WelfareClaim phần 1 vẫn nhận được.
- Vé may mắn (mã 39) dùng để lật hình ở cửa sổ Sự kiện ([Lật hình may mắn](lucky.md)).

## Quà thăng cấp (sự kiện 65)

Mỗi nhân vật nhận **một lần mỗi mốc**, không về 0 [Đo: kỳ `"-"`, tiến độ = cấp]:

| Mốc | Cấp | Quà |
|---|---|---|
| 303 | 10 | 25.000 Xu khóa |
| 304 | 21 | 1 Tăng Kinh Nghiệm |
| 305 | 30 | 10 Hoàn Linh Dược, 10 Kim Đan Dược |
| 306 | 40 | 1 Tăng Kinh Nghiệm |
| 307 | 51 | 1 Chuyển hoá trang bị trung cấp |
| 308 | 75 | 3 Đá cấp 9 |
| 309 | 101 | 1 Bùa bảo vệ trung cấp |

[Đo] PL1: akaito cấp 54 bấm một lần nhận 5 mốc 303–307: Xu khóa 408.262 → 433.262, thêm 10 Hoàn Linh Dược, 10 Kim Đan Dược, 2 Tăng Kinh Nghiệm, 1 Chuyển hoá trang bị trung cấp (test `level_gifts_once_per_character`).

## Quà online (sự kiện 21)

Theo **số phút online hôm nay** [Đo: "Hôm nay đã online 484 phút", kỳ là ngày]:

| Mốc | Phút | Quà |
|---|---|---|
| 47 | 30 | 5.000 Xu khóa |
| 48 | 60 | 1 Đá cấp 5 |
| 49 | 120 | 10.000 Xu khóa |
| 50 | 180 | 1 Đá cấp 6 |

[Đo] PL1: akaito nhận cả 4 một lần: Xu khóa +15.000, thêm 1 Đá cấp 5 và 1 Đá cấp 6.

- **Server đếm**, không tin client: phút online là thời gian thật từ lúc EnterGame tới lúc rời game (thoát, mất kết nối, bị đẩy ra), **cộng dồn** qua nhiều lần đăng nhập trong ngày, về 0 lúc 00:00 (phiên qua 00:00 chỉ tính phần sau 00:00 cho ngày mới). Game gốc có lẽ cũng tính lúc bot đứng trong game [Suy luận].
- Cách đếm: kết nối giữ lúc bắt đầu phần chưa cộng (`Watch::since`); phần đó cộng vào `online_secs` trong transaction của mỗi gói Phúc lợi và lúc rời game (`welfare::credit`, phần lẻ dưới một giây giữ lại). Không có việc chạy nền, không giữ `Mutex` qua `.await`. Server tắt đột ngột thì mất phần của phiên đang chạy [Đoán: chấp nhận].
- Mốc online đã nhận về 0 cùng phút online lúc sang ngày: mỗi ngày nhận lại được [Đo: kỳ là ngày].

## Chấm đỏ

Gói WelfareDots là một mặt nạ (như `s2c/1279` của game gốc):

| Bit | Nghĩa | Nhãn |
|---|---|---|
| 0 (1) | Quà online có mốc nhận được | [Đo] |
| 1 (2) | Quà thăng cấp có mốc nhận được | [Đoán] |
| 2 (4) | Mốc tháng nhận được | [Đoán] |
| 3 (8) | Hôm nay chưa điểm danh | [Đo] |

Game gốc gửi 9 lúc akaito vào game khi chưa điểm danh và chưa nhận quà online, dù lúc đó còn 5 mốc thăng cấp chưa nhận: có lẽ game gốc không bật chấm cho quà thăng cấp [Suy luận]. Project thêm bit 1, 2 để client biết còn quà; client chỉ cần "khác 0 là có chấm".

- Gửi **sau mọi gói vào game, chỉ khi khác 0** (như MailUnread).
- Gửi lại **mỗi khi mặt nạ đổi**: sau khi điểm danh hay nhận, khi lên tới cấp có quà (sau trận, trả nhiệm vụ: mọi `act` cho server thấy cấp mới), khi đủ phút của mốc online kế tiếp và lúc 00:00 (router tự thức dậy đúng lúc đó, không cần gói của client). Không đổi thì không gửi.

## Gói

Opcode 120–122 (README, bảng Giao thức):

- `c2s` 120 **WelfareOpen** rỗng → WelfareInfo.
- `c2s` 121 **WelfareCheckIn** rỗng → (Notice khi không được), CharacterInfo / BagSlots / Durability khi có quà, WelfareResult, WelfareInfo, rồi WelfareDots nếu đổi.
- `c2s` 122 **WelfareClaim** `u8 phần (1 mốc tháng, 2 thăng cấp, 3 online), u32 mã mốc (0 mọi mốc nhận được)` → Notice, CharacterInfo / BagSlots / Durability khi có quà, WelfareResult, WelfareInfo, WelfareDots nếu đổi. Phần lạ hay mã mốc không thuộc phần: chỉ Notice.
- Game gốc dùng `c2s/1232 (64, 0)` để điểm danh và `c2s/1233 (mãSựKiện)` để nhận mọi mốc của một phần; bảng định nghĩa (`s2c/1236`) và tiến độ (`s2c/1239`) tách theo khoá sự kiện. Bản làm lại gộp cả ba phần vào một gói WelfareInfo; tiền ở trường `u64` riêng như MailContent vì `u16` số lượng không đủ cho 25.000 Xu khóa.

## Cấu hình

Sửa lúc chạy: khoá cấu hình `welfare` của trang quản trị (cả `[welfare]`, màn **Phúc lợi**, [admin.md](admin.md#pháp-sư-chế-tạo-phúc-lợi-nhiệm-vụ-ngày-boss-thế-giới)). Tiến độ người chơi lưu theo mã mốc, nên đổi quà của một mốc không làm mất mốc đã nhận.

```toml
[welfare]
day = [{ xu_khoa = 1500 }, { items = [[0, 5]] }, …]   # quà ngày theo chỉ số; rỗng: không điểm danh được

[[welfare.month]]          # cũng [[welfare.level]], [[welfare.online]]
id = 299                   # mã mốc, khác 0, không trùng giữa các phần
need = 7                   # ngày đã điểm danh trong tháng / cấp / phút online hôm nay
gift = { items = [[39, 1]] }   # xu_khoa = …, items = [[mã, số lượng], …]
```

Không khai `[welfare]` thì Phúc lợi tắt: không có chấm đỏ, điểm danh trả "Điểm danh chưa mở", bảng rỗng (bộ mẫu `tests/sample-world.toml` như vậy). Lúc khởi động server kiểm: quà không rỗng, vật phẩm có trong `[[item]]`, số lượng khác 0, tối đa 20 món mỗi quà, Xu khóa không quá `XU_MAX`, mã mốc từ 1 và không trùng, `need` tăng dần và trong khoảng (tháng 1–31, cấp 1–cấp tối đa, phút 1–1.440), tối đa 255 quà ngày và 255 mốc mỗi phần.

## Chưa làm

- Quà tiêu (`SPEND_TOTAL`): **đã làm** theo đợt, trang riêng [spend.md](spend.md). Các tab Quà nạp (`RECHARGE_TOTAL`), Quà Nạp Đầu (`FIRST_CHARGE`): mốc và quà đã đo ([WT1](../../../docs/app/events/18-players-checkin.md#quà-nạp-quà-tiêu-quà-nạp-đầu-wt1)), chưa làm vì server chưa có nạp Ken; trò lật hình may mắn dùng Vé may mắn.
- Đo trên game gốc: câu khi túi đầy lúc điểm danh hay nhận mốc, câu khi nhận một mốc đã nhận hay chưa đủ, gói nhận mốc tháng, trọng số bốc quà ngày, chấm đỏ có bật cho quà thăng cấp hay mốc tháng không.
