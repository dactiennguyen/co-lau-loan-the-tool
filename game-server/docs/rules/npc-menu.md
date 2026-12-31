# Hộp thoại NPC có menu

Luật thuần ở `crates/core/src/npc_menu.rs`; gói ở `crates/server/src/handlers/world.rs` (TalkNpc, NpcChoose). Dữ liệu ở
`data/world.toml` (`[[npc]]`: `text`, `[[npc.menu]]`), sửa thẳng ở đó. Cách gom nút: [Thợ Rèn](#thợ-rèn); tắt nút:
[Tắt một nút](#tắt-một-nút); hình trong app: [Hộp thoại của app](#hộp-thoại-của-app).

Mẫu là game gốc ([14-npc](../../../docs/app/events/14-npc.md#hộp-thoại)):

- Nói chuyện với NPC (`c2s/13`) mà NPC không có việc nhiệm vụ thì server trả `s2c/57`: tên, lời và các dòng `{u8 mãDòng;
  string nhãn}`.
- Chọn một dòng là `c2s/57 (mãDòng, mapId, npcId)`; mã dòng là byte của dòng trong `s2c/57`, không phải thứ tự nút. Dòng
  có menu con thì server trả `s2c/57` mới. Client vẽ lại các nút trong cùng hộp thoại.
- Server nhớ menu đang mở, gói không nói tầng nào.

Giao thức là của project: NpcSay (s2c 11) mang các nút, NpcChoose (c2s 23) là `u32 mã NPC, u8 mã dòng`, NpcClose (s2c 26)
rỗng, phiên bản giao thức 2. Lời và nút lấy theo game gốc: bản ghi `captures/n1-2026-11-01` (J1, chỉ có trên máy).

## Khai menu

```toml
[[npc]]
id = 161
name = "Pháp sư"
map = 1
x = 712
y = 512
text = "Cậu muốn ta giúp việc gì."   # lời của menu gốc; bỏ trống là "Xin chào"
[[npc.menu]]
label = "Luyện đá"                   # chữ trên nút; "\n" xuống dòng ("Nón Nam\n[Xu]")
[[npc.menu]]
label = "Chế tạo"
[[npc.menu.menu]]                    # menu con của nút vừa khai
label = "Chế tạo trang bị"
text = "Cậu muốn chế tạo món gì?"    # lời riêng của menu con; bỏ trống là giữ lời của menu cha
[[npc.menu.menu.menu]]
label = "Nón"
```

- Mã dòng là thứ tự nút trong menu: 0, 1, 2… như game gốc. Nút đang [tắt](#tắt-một-nút) không gửi, các nút còn lại giữ mã.
- Mã 255 không phải nút: là [mũi tên quay lại](#quay-lại).
- App nhận cửa sổ cần mở và icon theo **chữ trên nút** (`ServerTextSpec` của client): đổi chữ một nút thì phải đổi cả ở đó.
  `test/npc-menu-labels.test.ts` báo nút chưa có icon.
- Giới hạn: tối đa 20 nút một menu và 4 tầng. Chữ trên nút không trống, tối đa 100 ký tự; lời tối đa 500 ký tự.
- NPC không khai `menu` có một nút **OK**, như 15 NPC chỉ chào "Xin chào" của game gốc.
- Sửa lúc chạy ở mục cấu hình `npcs` của trang quản trị ([admin.md](admin.md#dữ-liệu-thế-giới)).

## Luật

1. **TalkNpc**: NPC phải ở cùng bản đồ và trong 3 ô ([movement.md](movement.md#không-có-báo-cáo-từ-xa)).
   - Khớp một bước nhiệm vụ: server gửi lời của nhiệm vụ, với một nút OK.
   - Không khớp bước nào: server gửi lời `text` và các nút của menu gốc.

   Nói chuyện lại luôn bỏ menu cũ, như `c2s/13` của game gốc đặt về menu gốc.
2. **Menu đang mở** là gói NpcSay cuối cùng server gửi cho kết nối đó. Mỗi kết nối nhớ một menu, không nhớ riêng từng
   NPC. Menu không còn khi đăng nhập lại.
3. **NpcChoose** chỉ được làm khi đúng NPC của menu đang mở và đúng một mã dòng của menu đó. Sai thì server không làm gì,
   chỉ trả NpcClose và giữ menu, vì có thể là gói cũ hay menu vừa bị admin sửa.

   Mỗi NpcChoose đọc được có một gói tắt hộp chờ: NpcSay, Notice hay NpcClose (các gói khác có thể đi kèm: CharacterInfo,
   DailyQuest, GiftCodeOpen). Client chờ trả lời với hộp "Vui lòng chờ..." không hẹn giờ ([Client](#client)), nên thiếu
   trả lời là kẹt hộp chờ.

   Game gốc thì khác: `c2s/57` cho NPC khác vẫn được hiểu theo tầng của menu cuối. Bản này không làm theo, để không bấm
   nhầm việc của NPC khác.
4. Trước khi làm, server kiểm lại cùng bản đồ và khoảng cách như TalkNpc. Đi xa thì báo "Hãy lại gần … để nói chuyện" và
   đóng menu.
5. Kết quả của một nút:

   | Nút | Server làm |
   |---|---|
   | Có menu con | Gửi NpcSay với lời của menu con (không khai thì lời cha) và các nút mới; nhớ menu con |
   | Mã 255 | [Quay lại](#quay-lại) menu cha |
   | OK | Đóng menu, gửi NpcClose |
   | Việc server tự làm (Mã quà tặng, Đổi Kim, Nhiệm vụ hàng ngày, Điểm năng động) | Menu con server dựng theo người chơi, hay mở cửa sổ, xem [dưới](#dòng-server-tự-làm) |
   | Việc của NPC (cửa hàng, cửa sổ Pháp sư, Chợ trời…) | App tự mở cửa sổ, không gửi NpcChoose. App cũ chưa biết nút đó mà gửi: Notice "‹nhãn›: chức năng này chưa mở.", đóng menu |

6. Không dùng trong trận ("Đang trong trận"). NpcChoose của menu khai trong dữ liệu không đổi gì của nhân vật, nên không
   ghi database; dòng server tự làm đi qua transaction của nhân vật (`act`).

<a id="quay-lại"></a>

## Quay lại

Project đặt (29/12), game gốc không có. NpcChoose với mã dòng **255** (`npc_menu::BACK`) lùi một tầng, vẫn qua luật 3 và 4:

- Đang ở menu con khai trong dữ liệu: server gửi NpcSay của menu cha.
- Đang ở menu server dựng (Đổi Kim, Điểm năng động…) hay hộp chỉ có nút OK: gửi menu gốc của NPC.
- Đang ở menu gốc: NpcClose.

Menu do app tự dựng (bậc chế tạo) và chế độ Offline thì app tự vẽ lại menu trước, không gửi gì. App cũ không gửi mã 255.

<a id="tắt-một-nút"></a>

## Tắt một nút

Khoá cấu hình `npc_menu`, trang quản trị **Thế giới › Menu NPC**; mặc định trong `world.toml`:

```toml
[npc_menu]
off = [{ npc = 161, label = "Bảo thạch" }]   # tối đa 200 nút
```

- Nhận nút theo chữ (xuống dòng hay dấu cách đều được), nên đổi chỗ nút không làm lệch. Dòng không khớp nút nào thì không ẩn gì,
  không làm hỏng bản đã lưu; trang quản trị báo và cho dọn. Riêng việc của Pháp sư và Đổi Kim: dòng còn đó thì việc vẫn bị từ chối.
- Có hiệu lực ngay với cả app cũ, không phải ra bản mới. Người đang mở hộp thoại thấy từ lần nói chuyện sau; bấm nút vừa bị tắt
  thì nhận Notice "‹nút›: chức năng này chưa mở.".
- Tắt nút có menu con là tắt mọi nút con. Nhóm không còn nút con nào thì tự ẩn. NPC không còn nút nào thì có nút OK.
- **Từ chối thật**: các việc của Thợ Rèn (nâng cấp, luyện đá, chế tạo, bảo thạch, linh thú, tẩy…) và Đổi Kim. App đang mở sẵn cửa sổ
  hay gửi gói thẳng thì nhận Notice "‹nút›: chức năng này chưa mở.".
- **Chỉ ẩn nút**: cửa hàng, Chợ trời, Kho đồ và các nút khác. Muốn dừng hẳn thì sửa ở trang của tính năng đó.

<a id="dòng-server-tự-làm"></a>

## Dòng server tự làm

Dòng lá (không có menu con trong dữ liệu) mà server nhận ra thì không báo "chưa mở" nữa, mà mở menu con dựng theo người chơi
trong cùng hộp thoại (`npc_menu::action`, `npc_menu::choose`; `crates/server/src/handlers/elder.rs`), hay bảo client mở cửa
sổ (Mã quà tặng). Menu đang mở nhớ thêm loại menu con đó (`Open::dynamic`), nên các luật trên (đúng NPC, đúng mã dòng, còn
đứng gần, một gói tắt hộp chờ) vẫn giữ. Menu con không cần gói riêng: hộp thoại vẽ NpcSay như mọi menu con.

| Dòng | Nhận ra khi | Menu con | Chọn |
|---|---|---|---|
| Đổi Kim | chữ "Đổi Kim", NPC là `npc` của `[kim_exchange]` | "Con muốn đổi gì." với một nút của `[kim_exchange]` ("50 Kim nhận 50.000 Xu"), như `shops::exchange_menu` | đổi ngay, không hỏi lại (game gốc J3, G1): Notice "Bạn vừa nhận được 50.000 Xu" rồi CharacterInfo; thiếu Kim, ví đầy: Notice. Admin đổi tỉ giá sau khi menu mở: "Cửa hàng vừa cập nhật, hãy mở lại", không đổi. Menu đóng sau khi chọn, như game gốc |
| Điểm năng động | chữ `label`, NPC là `npc` của `[activity]` | lời điểm tuần (có Đổi vật phẩm thì thêm điểm còn để đổi), với một nút mỗi dòng `[[activity.items]]`, Cách tính điểm, Đóng ([activity.md](activity.md)) | Đổi vật phẩm: Notice (rồi BagSlots khi đổi được, [activity.md](activity.md#đổi-vật-phẩm)); Cách tính điểm: NpcSay chữ cách tính với nút OK; Đóng: NpcClose |
| Mã quà tặng | chữ "Mã quà tặng", NPC nào cũng được (GiftCode gửi ở đâu cũng được, không cần NPC) | không có: server gửi GiftCodeOpen (S2C 124, rỗng) rồi NpcClose, đóng menu. Client đóng hộp thoại, mở cửa sổ Phúc lợi ở tab Giftcode; nhập mã là GiftCode như cũ ([giftcode.md](giftcode.md)) | — |
| Kho đồ | chữ "Kho đồ", NPC nào cũng được: NPC có dòng này là nơi giữ kho | không có: server gửi Stash (S2C 280) với cờ mở rồi NpcClose, đóng menu. Client mở cửa sổ Kho đồ ([stash.md](stash.md)) | — |
| Nhiệm vụ hàng ngày | chữ "Nhiệm vụ hàng ngày", NPC là `npc` của `[daily]` | "Hôm nay con đã nhận N/3 nhiệm vụ hàng ngày." với các nút của `daily::menu`: Nhận nhiệm vụ; hay Hủy nhiệm vụ hiện tại; đủ tiến độ thì Hoàn thành nhiệm vụ, Hủy nhiệm vụ hiện tại ([daily.md](daily.md)) | làm ngay (`daily::act`), không hỏi lại, menu đóng (game gốc G1, NP1). Nhận: Notice "Nhận nhiệm vụ hàng ngày thành công." rồi DailyQuest; Hủy: Notice "Hủy nhiệm vụ thành công" rồi DailyQuest không giữ; Hoàn thành: DailyQuest vừa trả, CharacterInfo, rồi NpcClose (game gốc không có lời báo); không làm được (đã đủ 3/3…): Notice |

| Vào Đấu Trường / Rời Đấu Trường | chữ `enter_label` của `enter_npc` / `leave_label` của `leave_npc` trong `[arena]` | không có: NpcClose rồi sang bản đồ như qua cổng (Map, Players…) ([arena.md](arena.md#map-và-npc)) | — |
| Luật / Thưởng | chữ "Luật" / "Thưởng", NPC là `judge_npc` | NpcSay chữ dài của `rules_text` / `reward_text` với một nút OK; OK đóng hộp | — |
| Đóng | chữ "Đóng", NPC nào cũng được | không có: NpcClose (game gốc tự đóng hộp ở client) | — |

Game gốc chỉ gửi `s2c/1224` cho Mã quà tặng; NpcClose theo sau là của bản làm lại, để client chưa biết GiftCodeOpen không
kẹt hộp chờ. Tương tự, Hoàn thành nhiệm vụ của game gốc không có `s2c/1256`, nên server thêm NpcClose khi việc không có
Notice nào. Gói DailyMenu 60 / DailyAction 61 vẫn còn cho client nào muốn cửa sổ riêng; client Unity đi qua NpcChoose.
Menu khai sẵn trong dữ liệu thì giữ như khai (bộ mẫu `tests/sample-world.toml` khai menu con tĩnh cho Đổi Kim và không có
`[kim_exchange]`). Gói KimMenu 114 / KimExchange 115 vẫn còn cho client nào muốn cửa sổ riêng.

## Client

Theo game gốc, đọc ở bản 1.1.2 vc9 (`captures/evidence-npcmenu-0212/README.md`, chỉ có trên máy) [Đo code]:

| Lúc | Game gốc | Remake |
|---|---|---|
| Bấm một nút | `com.mh.sqlf.g`: ẩn hộp thoại (`sqg.hide`: ẩn, xoá nút, gỡ khỏi màn) **trước khi gửi**, gửi `c2s/57`, rồi hiện hộp `com.g.e.sqjk` "Vui lòng chờ..." có vòng quay, modal, không hẹn giờ | `NpcDialog.Pick`: đóng hộp thoại, gửi NpcChoose, gửi được thì `UiWait` "Vui lòng chờ..." |
| Server trả menu con | `s2c/57` tắt hộp chờ, rồi dựng lại toàn bộ nút trong **cùng** hộp thoại (`com.g.sqa.j()` là một đối tượng dùng chung) và hiện lại. Không có hiệu ứng | NpcSay tắt hộp chờ, vẽ lại nút trong cùng `NpcDialog` |
| Server báo | `s2c/1256` tắt hộp chờ, hiện dải thông báo; hộp thoại không mở lại | Notice tắt hộp chờ, hiện thông báo |
| Server không trả gì | Kẹt hộp chờ (đã gặp với "Đóng" của Điểm năng động, hơn 2 phút) | Không có: server luôn trả NpcClose, tắt hộp chờ |
| Mất kết nối | `com.f.sqa.a()` tắt hộp chờ | `GameApp.OnNetworkClosed` tắt hộp chờ, về màn Đăng nhập |
| Chạm ngoài hộp thoại, hay nền hàng nút | Chỉ đóng (`sqg.a()`; `sqlf.z()` rỗng): không gửi gói, không hộp chờ | Như vậy |
| Server bảo mở cửa sổ | `s2c/1224` (Mã quà tặng): mở Phúc lợi → Mã quà tặng | GiftCodeOpen: tắt hộp chờ, đóng hộp thoại, mở Phúc lợi ở tab Giftcode (`WorldScreen.OpenGiftTab`) |
| Offline | — | Không có server: bấm nút chỉ đóng, trừ các nút client tự làm (cửa hàng giả, Pháp sư, Hương Lão: `MockElder` dựng Đổi Kim, Nhiệm vụ hàng ngày, Điểm năng động trong cùng hộp thoại, Mã quà tặng mở tab Giftcode) |

<a id="hộp-thoại-của-app"></a>

### Hộp thoại của app

Project đặt (chủ game duyệt 29/12), thay hàng nút 114 × 114 vuốt ngang của game gốc. Code: `Core/Map/NpcDialogSpec.cs` (số đo, gộp dòng, chia
hàng), `Runtime/UI/Screens/World/NpcDialog.cs` (vẽ), `ServerTextSpec.NpcMenu` (chữ → icon, tên gọn).

- Bảng 638 đơn vị ở đáy màn, cùng bộ khung với các cửa sổ của game (`HudFrameSpec`): bảng tên ở giữa, dải lời, chân dung, nút **X**. Menu con
  có thêm **mũi tên quay lại** và bảng tên ghi tên nhóm ("Bảo thạch").
- Mỗi nút là một ô đồ như trong Hành trang, tên ở dưới. Màn ngang tối đa 6 ô một hàng; màn dọc 3 ô một hàng. Nhiều hơn một hàng thì chia đều (4 ô là 2 + 2), quá
  khung thì vuốt dọc; không vuốt ngang.
- Menu không nút nào có icon (bậc chế tạo, các mức Đổi Kim, OK) là nút chữ thấp.
- Tên ô bỏ đuôi "[Xu]" và phần nhóm đã nói ("Khảm bảo thạch" → "Khảm"). Dòng "Đóng" không vẽ vì đã có X; `world.toml` vẫn giữ nó cho app
  cũ.
- App không gửi gì khi bấm X hay chạm ngoài bảng.
- Icon ưu tiên **hình gốc của game**: icon món (`items/iN`) vẽ nguyên vì đã có thẻ; icon menu, Sứ quân đặt lên thẻ trống `ui/npc_card`.
  Mỗi menu một màu thẻ.
- Việc chưa có hình riêng (Đổi hệ, Tách đá, Khảm, Gỡ, Chế tạo và Dung hợp bảo thạch, Phóng sinh, Đổi Kim) ghép từ hình gốc, trước → mũi tên vàng →
  sau: món chỉ đặt cạnh nhau bị chê "không mang ý nghĩa".
- Nhóm Trang bị, Linh thú & cánh, Chế tạo trang bị, sáu loại đồ chế tạo và năm quầy của Thợ May là **hình vẽ mới**, vì đồ gốc mỗi món một kiểu và áo không đầu
  khó đọc ở cỡ nhỏ. Cả nhóm vẽ trên một tấm, chung chất liệu: Thợ Rèn thép viền vàng nạm ngọc đỏ, Thợ May vải lam (nam) và hồng (nữ).
- Hình vẽ mới đều qua một bước đồ lại bằng tay (`npc_tay.py`: nét mực, mảng phẳng, không bóng), rồi lấy lại màu của hình đã chọn (`keep_colour`).
  Riêng Linh thú & cánh (huy hiệu dấu chân thú có cánh, `jobs/npc_thu.json`) vẽ theo lối đó ngay từ đầu.
- Tất cả ra từ `design/icon-art/npc_menu.py` (mô tả vẽ: `jobs/npc_*.json`).

Còn mở:

- Game gốc tắt hộp chờ khi nhận `s2c/96` (cửa sổ Nâng cấp) bằng hàm nào: chưa tìm ra.
- `s2c/0` cũng tắt hộp chờ: mới đọc tay một lối, chưa chạy giả lập.
- Nút "OK" của 15 NPC chỉ chào "Xin chào": server gốc có trả gói nào không thì chưa đo. Mã 9999 (bấm thì chỉ ẩn, không
  gửi) đến từ đâu cũng chưa rõ.
- Mã quà tặng: game gốc mở tab bằng hàm nào khi nhận `s2c/1224`, và có tắt hộp chờ bằng chính gói đó không, chưa REA; bản
  này tắt bằng GiftCodeOpen và cả NpcClose theo sau.
- Nhiệm vụ hàng ngày: game gốc hiện gì khi nhận `s2c/1195` loại 2 (vừa trả) chưa REA (G1, NP1 chỉ có gói). Client Unity
  báo "Hoàn thành ‹tên›: ‹phần thưởng›" như QuestDone; tab Phụ hiện tên nhiệm vụ và dòng mục tiêu ("Sử dụng 0/3 vật phẩm
  trong trận đấu", như game gốc G1), cách chia tên và dòng mục tiêu trong khung nhiệm vụ của game gốc chưa đo.

## Dữ liệu hiện có (M1)

Đo ở J1 (`docs/app/events/14-npc.md`, `15-shops.md`, `16-upgrade.md`).

| NPC | Lời | Menu |
|---|---|---|
| 102 Hương Lão Trần Bá | "Chào mừng con đến với Thanh Khê\nNếu cần gì hãy tới tìm ta." | Nhiệm vụ hàng ngày, Điểm năng động, Đổi Kim, Mã quà tặng (game gốc: Mã quà tặng, Đổi Kim trước) |
| 103 Bà Tư Hạnh | "Nếu con cần mua trang phục hãy tới tìm ta." | Năm nút một tầng: Nón Nam [Xu], Nón Nữ [Xu], Giáp Nam [Xu], Giáp Nữ [Xu], Trang sức [Xu]. Game gốc xếp hai tầng (Nón, Giáp, Trang sức) và có thêm mỗi loại một nút trả bằng tiền khoá |
| 106 Lái Buôn | "Ở chỗ ta có rất nhiều món đồ tốt." | Vũ khí [Xu], Dược phẩm, Cửa hàng [Kim]. Game gốc: Vũ khí có menu con chọn tiền |
| 161 Pháp sư | "Cậu muốn ta giúp việc gì." | [Thợ Rèn](#thợ-rèn) |
| 104 Ngọc Nga | "Xin chào." | Chợ trời, Bán vật phẩm, Đang bán (J1); Kho đồ ([stash.md](stash.md), project đặt 17/12) |
| 900 Cây Thông Noel | `snow_event.npc.text` | chữ lấy từ `snow_event.labels`; chỉ có mặt khi sự kiện mở, không nằm trong `[[npc]]` và gói Map ([snow.md](snow.md#npc)) |
| NPC khác | "Xin chào" | OK |

<a id="thợ-rèn"></a>

### Thợ Rèn (Pháp sư)

Project đặt (chủ game duyệt 29/12): việc hay dùng ở ngay menu gốc, việc cùng loại gom một nhóm.

| Nút gốc | Bên trong |
|---|---|
| Nâng cấp [Thường], Nâng cấp [Cẩn thận] | mở cửa sổ ngay. App từ 1.0.12 gộp hai dòng thành một ô **Nâng cấp**, đổi Thường / Cẩn thận trong cửa sổ; chỉ còn một dòng thì không có nút đổi. App cũ vẫn thấy hai nút |
| Luyện đá | mở cửa sổ ngay |
| Chế tạo | Chế tạo trang bị ("Cậu muốn chế tạo món gì?" → Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền → bậc), Chế tạo cánh, Chế Băng Kiếm, Ghép Nhẫn Luyện Ngục, Ghép bùa ([craft.md](craft.md)) |
| Trang bị | Nâng sao, Chuyển hoá trang bị, Đổi hệ trang bị, Tách đá ([smith.md](smith.md)) |
| Bảo thạch | Đục lỗ, Khảm, Gỡ, Chế Tạo Bảo Thạch, Dung hợp ([smith.md](smith.md#bảo-thạch)) |
| Linh thú & cánh | Khai Linh, Tẩy Linh, Phóng sinh, Tẩy cánh, cải trang ([smith.md](smith.md#linh-thú)) |

Game gốc (CR1 03/12): Nâng cấp → [Thường], [Cẩn thận], Chuyển hoá trang bị; Luyện đá → hai dòng theo loại tiền; Tách đá; Chế tạo →
cánh, trang bị, Băng Kiếm, Đổi hệ, Ghép Nhẫn Luyện Ngục, Linh thú.

Cả bốn dòng của Hương Lão do server làm ([Dòng server tự làm](#dòng-server-tự-làm)). Các menu có lời thay đổi theo
người chơi còn chưa khai, nên các nút đó hiện là việc chưa mở:

- Công thức Chế tạo trang bị (client tự dựng từ CraftList, [craft.md](craft.md)).

Bước sau là nối các nút việc với các gói server đã có: OpenShop, Smith, CraftList, MarketOpen. Việc đó cần client có các cửa sổ tương ứng, và gói mở cửa sổ phải tắt hộp chờ (hay server gửi thêm NpcClose).
