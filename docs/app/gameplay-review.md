# Rà soát lối chơi bản làm lại (games/) so với binary 1.1.2

Ngày 30/11. Rà soát độc lập toàn bộ phần lối chơi của bản Unity (`games/`, cây làm việc hiện tại, gồm cả các sửa của đợt audit
trận và VS chưa commit) so với binary game 1.1.2 (`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx). Không sửa mã.

Cách làm:
- OpenAI Codex CLI 0.147.0, model **`gpt-6.1-terra`** (chạy được, không phải đổi model), chế độ `read-only`. Mỗi vùng một lượt (lượt 1
  mức suy nghĩ `high`, lượt 2 `xhigh`), thêm một lượt riêng cho cú chém. Codex chỉ đọc tĩnh: jadx, `native.py`, `r2`, `jtrace.py`,
  `strref.py`.
- Mỗi phát hiện của Codex được kiểm lại bằng `r2` / `native.py` / `jtrace.py` / `strref.py` / jadx và đọc mã remake. Công cụ REA
  MCP mở được tệp `.so` nhưng `procedure_pseudo_code` và `procedure_assembly` hết hạn chờ trên binary này (lỗi `provider_timeout`),
  nên phần kiểm dùng các script của repo.
- Cú chém: so từng khung video `captures/atk1-2026-11-30/atk-noMob.mp4` với ảnh mock (`attack:<tick>`, `battle-attack:<tick>`,
  `battle-sword:N`) trong bản sao `scratchpad/unity-attack/games`.

Ký hiệu kết luận: **ĐÚNG** = lệch có thật, đã kiểm; **SAI** = Codex nhầm; **CHƯA RÕ** = còn thiếu bằng chứng (ghi rõ thiếu gì).
Mức: **cao** = người chơi thấy rõ sai hành vi/luật; **vừa** = thấy được nhưng nhỏ (vài điểm ảnh, vài tick); **thấp** = thẩm mỹ,
tài liệu hoặc chỉ ở đường dev.

## Lượt 2 (30/11 khuya): chém, cánh, cấp vũ khí, khung đồ

Bảy lượt Codex `gpt-6.1-terra` (`xhigh`, read-only): B1 chém với nhiều kiếm, B2 cánh và hào quang, B3 hiệu ứng cấp vũ khí, B4 khung ô
đồ, B5 Bản thân, B6 bảng vật phẩm, B7 cánh/quầng ở chỗ khác. Mọi dòng dưới đây Claude kiểm lại bằng `r2`, `jtrace.py`, jadx và đọc
mã. Ảnh mock lấy từ `scratchpad/unity-attack/games` lúc 22:13–22:30; so ảnh máy bằng tương quan (`align.py`) với
`captures/item1-2026-11-30/` (Bản thân, bảng kiếm) và video `atk1`.

Cây làm việc thay đổi trong lúc rà (agent khác sửa đi lại và chân dung HUD). Phiên bản đã đọc: `ItemInfoWindow.cs` 21:54 (đã có
`ScrollBody`), `SelfWindow.cs` 16:28, `HudInfo.cs` 14:07 trong mock và 22:27 khi Codex đọc, `PlatformBody*.cs` có `FrameTicks` và
`AttackBuffer` lúc 22:43. Các mục đã được sửa trong lúc rà ghi "đã sửa trong cây".

### L2.1 Hoạt ảnh

**Chém với nhiều kiếm (B1).** Dữ liệu động tác 2 của các tấm vũ khí 89900, 83100, 80200, 81800, 89000, 400300 (Codex đọc byte `.meta`
và so với `TextAsset` trong Unity: giống từng byte) và mock `attack:0/2/4/6` của 89900, 83100, 400100, 81100, 89200, 400300 đều theo
đúng đường `sqci.a` (khung `sqbn.c` 0x95c92c, dx `d` 0x95e17c, dy `e` 0x95e750). Lượt 1 đã chứng minh đường này khớp từng điểm ảnh
với video. Nhân vật nam (`gender=0`) dùng cùng khung vũ khí.

Chiều quay trái thì không mock được: `WorldPoses.Attack` đặt lại hướng theo thân. Kiểm bằng công thức thay vào đó: neo trái
(89, 142) cho mép khung = m.a − 32, neo phải (97, 142) cho m.a − 23. Cả hai đúng `d(−17 + am)` của binary.

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| vừa | Đồ sự kiện vẽ pixel (`.meta` phiên bản 1) không hiện: Mặt Nạ Xương (món 72, tấm 91300) và 7 tấm khác (72500, 75100, 77500, 92500, 95200, 97500, 99900) rơi về tóc hoặc áo mặc định ở mọi động tác, kể cả chém | `CharacterRig.Get` chỉ nhận `meta.Version == 3` (`CharacterRig.cs:267`); `CharacterSheets.asset` không có 8 mã này | `sqbm.a(byte[])` (0x814390) rẽ theo phiên bản (`cmp w8, 3` ở 0x815198); ảnh ×3 theo `character-sprites.md` mục phiên bản 1 | **ĐÚNG** (Claude tự thấy) |
| vừa | Khung dài làm chém nhảy cóc | `PlatformBody.Update` | `sqes.a` 2 tick (0xbdc404–0xbdc418) | **ĐÚNG**, **đã sửa trong cây** (`FrameTicks`) |
| thấp | Tài liệu: số khung hiệu ứng là `sqbn.c`, không phải `e`; "khung chém 3, 4, 9 của 83199" sai, động tác 2 của 83199 dùng khung 2, 3, 4, 5 (byte 0xcf, 0xd5, 0xdb, 0xe1) | `character-sprites.md:314`, `:402` | `sqbm.a` đọc `c` (0x81aa44), `d` (0x81aff0), `e` (0x81b390) | **ĐÚNG** (phần `c`/`e` đã sửa trong tài liệu; câu "3, 4, 9" vẫn còn) |

**Cánh và hào quang trên bản đồ (B2).** Mock `world`/`run`/`attack:2,6`/`jump:4` với cánh 130000 và 130100: đứng động tác 0, chạy 1,
chém 2, nhảy/rơi/thang không có cánh. Khớp với `sqlp.f` (0x124b1e0) và với `sqlp.a` (gắn cánh vào `e`, `U`, `f` ở 0x1221fe0,
0x1222c34, 0x122387c). Cũng khớp: lật cánh `168 − dx − w` (`sqdu.a` 0xafe7b4); thứ tự cánh → 5 lớp → quầng; hào quang không lật và có
mặt ở cả 6 `sqci`; bảng `.fx` (cánh 0/1: `[0,1]` giữ 8 tick, 2: `[0,1,1,0]` giữ 2, đều lặp; quầng 15 bước giữ 2). Các tệp `.fx`
trong Unity giống từng byte bản gốc.

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| **cao** | **Cánh trong trận biến mất** khi bị đánh, ngã, nhảy về, niệm chú; khi vung dùng động tác 1 (cánh xếp) | `FighterView.cs:163–166` đưa số động tác trận cho `Pose`; `RigDecor.Motion` dùng bảng bản đồ `WingSpec.ActionByMotion = {0,1,2}`, số khác thì ẩn (`DecorSpec.cs:9`) | `sqll.c6` gắn cánh vào cả 6 `sqci` (0x11b41b0…0x11b7794) và `sqnm` (0x11b8620); `sqeb.b` chỉ gọi `sqew.b_` với 0 (`str wzr` 0xb4a628, gọi 0xb4a708) hoặc 2 (`mov w8, 2` 0xb4c198, gọi 0xb4c280, sau khi đọc cờ `c` 0xb4c100) | **ĐÚNG**. Trạng thái nào lấy 0, trạng thái nào lấy 2: **CHƯA RÕ** (hai lượt Codex đọc khác nhau). Chắc chắn là không bao giờ ẩn và không bao giờ dùng động tác 1 |
| vừa | Trong trận, cánh chạy lại từ khung đầu mỗi lần thân đổi khung | `CharacterRig.Pose` tạo bảng một bước mới, `Play` gọi `RigDecor.Motion` → `Clock.Restart()` (`RigDecor.cs:83`) | chọn động tác cánh chỉ khi đổi trạng thái (`sqeb.b`); cánh tick riêng qua `sqci.b_` (0x950798) | **ĐÚNG** |
| vừa | Hộp VS (đánh quái trên bản đồ) vẽ cánh, game không vẽ | `VsDialogView.cs:69` dựng `CharacterRig` mới với `player.wing` | `sqir.a27` đưa bản sao `sqci.g()` (0xf57260) vào `sqdm`; `sqci.g` (0x966434) chỉ chép `v` (quầng), `N` (bản ghi), `M`, `O`, **không chép `w` (cánh)** (jtrace) | **ĐÚNG**; quầng và hiệu ứng vũ khí vẫn có trong hộp VS |
| thấp | Tài liệu ghi mọi động tác cánh giữ 8 tick, vòng 0,64 s | `character-sprites.md:448` | động tác 2 giữ 2 tick (`sqfa.f` đọc `sqdv.f` 0xc18788) | **ĐÚNG** (lỗi tài liệu; mã đúng) |
| — | Không có đường dự phòng khi thiếu `.fx` cánh/quầng | `RigDecor.cs:69` | `sqew.java:35` ảnh 4 khung `{0,1},{2,3},{3,3,3,3}` | **CHƯA RÕ**: cả 5 tệp `.fx` đều có, nên không thấy được |
| — | Hào quang trên mock chỉ thấy một đốm sáng ở chân | mock `aura=1…4` | toạ độ `x + 19 / + 4`, `y + 27` (`character-sprites.md#hào-quang`) | **CHƯA RÕ**: không có ảnh máy có hào quang để so |

**Hiệu ứng cấp vũ khí (B3).** Khớp: bảng bậc +0…+16 (`q.sqe` 0x1d4c7c8); màu `46B0FF`, `C864FF`, `FFB028`, `FF562E` (0x235e2c4…0x235e414);
nhịp chỉ ở bậc 3–4, 48 tick; mã hệ 1/2/4; sao +16 `(tick % 900000) × 0,04` (0x235af6c); mặc định "hiện hiệu ứng người khác" là bật
(`sqlr.l` so với `"off"`, 0x12afc94). Mock +0/+4/+5/+9/+13/+15/+16 với từng hệ đều có hiệu ứng ở cả lúc đứng và lúc chém.
Bản thân và hộp VS dùng chung bản ghi nên có hiệu ứng như game (`sqci.g` chép `N`).

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| vừa | Bật/tắt "Hiệu ứng vũ khí người khác" không áp cho người đang đứng trên bản đồ | `MapPlayers.cs:37` chỉ đọc `HudPrefs.OtherWeaponFx` lúc tạo `PlayerView` | đọc lại mỗi lần vẽ: `sqci.a` gọi `sqi.a(sqcc)` (0x95fccc) → `sqlr.l()` (0x2360f4c) | **ĐÚNG** |
| thấp | Vòng hệ đổi khung theo giờ thực, game đổi theo tick | `WeaponFxView.cs:107` `floor(giây × 12)` | `af.sqh.a(long)`: `tick × 480 / 1000 % 12` (`mov w8, 0x1e0` 0x235aeac) | **ĐÚNG**; cùng 12 khung/s, lệch pha trong vòng |
| thấp | Bảng nhịp làm tròn 3 số lẻ | `WeaponFxSpec.Pulse` | ví dụ 0x3f5e9e1b ≈ 0,8696 (0x1d50178) | **ĐÚNG**, không thấy được |

**Khung ô đồ theo cấp cường hoá (B4).** Khớp: bảng bậc và số sao chổi (`sqe` 0x1d4c808, 0x1d4cfdc), pha `% 48` (`sqd.e9` 0x1d41548),
thứ tự quầng → khung → sao chổi → tia (`sqd.a15`), chữ +N và số lượng tách nhánh, ô 48. So ảnh máy: ô trang bị +6 ở Bản thân (lệch
đúng −93 px của tai thỏ, NCC 0,92–0,97) khớp.

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| **cao** | Tab Bán của Chợ trời không hiện đồ trong túi: chỉ có ô thẻ trống | `MarketWindow.MarketSell` (`MarketWindow.cs:115–129`) vẽ `RowCard` cho mỗi ô, không đọc `s.BagItems` | lưới `com.g.t.sqck` (`sqdi.java:98`); `sqck.a11` vẽ `slot_empty` 48 (0x3786f04) rồi món (`sqf.a11`) | **ĐÚNG** |
| vừa | Thư có hơn 6 quà thì quà thứ 7 trở đi không hiện | `MailWindow.cs:83`, `MailContentSpec.MaxGifts = 6` | `sqdc.draw` lặp tới `size` (`cmp; b.ge` 0x37e6f0c), +50 mỗi ô (0x37e7c58) | **ĐÚNG** |
| vừa | Ô quà trong thư thiếu nền `slot_empty` | `MailWindow.cs:83` gọi thẳng `ItemSlot` (gốc là ảnh icon, `HudWindows.Widgets.cs:226`) | `sqdc.draw` vẽ `aM` 48 × 48 (`mov w7, 0x30` 0x37e7a20) trước món | **ĐÚNG** |
| thấp | Số lượng ở danh sách Chợ trời: remake hiện khi > 1, không xét món chồng được; định dạng dấu chấm | `HudWindows.Widgets.cs:208–210` | `sqq.a4`: `sqr.b()` (chồng được) rồi `cmp 1; b.lt` (0x1ee8134), định dạng `squ.a(long)` | **ĐÚNG** |
| thấp | Ô danh sách Chợ trời 47 thay vì 48 | `HudMarketSpec.cs:64` | `com.g.a.sqi.a3` `mov w8, 0x30` (0x2712648) | **ĐÚNG** |
| thấp | Túi trong trận bỏ cấp, khoá, độ bền của món | `BagDialog.cs:67` dựng `ItemStack` chỉ có mã + số lượng | `sqco.draw` → `sqf.a11` đọc cường hoá, khoá, độ bền | **ĐÚNG**; túi trận thường chỉ có bình nên ít khi thấy |

### L2.2 Giao diện

**Bản thân (B5).** Khung, ô trang bị và viền +6 khớp ảnh máy. Chân dung nhân vật có cánh và quầng như game: `sqca.a` gắn quầng
(0x29fd6f8) và cánh (0x29fde00). Mock `self=1` với cánh có vẽ cánh.

| Mức | Khác gì | Remake | Binary / ảnh máy | Kết luận |
|---|---|---|---|---|
| **cao** | Mặc cánh (hay hào quang) ở Bản thân nhưng nhân vật không có cánh: không chỗ nào suy cánh/quầng của mình từ đồ đang mặc. Mock Bản thân có Cánh Quỷ ở ô trang bị mà chân dung và nhân vật bản đồ không có cánh; vì "Cánh → bay" mới sửa dựa vào `wing ≠ 0`, nên cũng không bay | `CharacterRecord.wing`/`aura` chỉ gán trong mock (`UiMock.World.cs:83–84`); `MockWorld.Dress` chép mũ, áo, vũ khí, cấp, hệ nhưng bỏ ô cánh (`MockWorld.cs:151–160`); game-server không có trường này | nhân vật mình: `sqew.a(sqcc)` (0xbf40d0) → `sqcc.b()` (0x8ccd50) lấy món loại 4 đang mặc (`cmp 4` 0x8cdd28) làm cánh | **ĐÚNG** (Claude tự thấy) |
| **cao** | Nút + của 4 điểm tiềm năng không bấm được | `SelfWindow.cs:184–185` chỉ vẽ ảnh, không `Click` | `sqax.java:47` gắn listener; `sqay.clicked` gọi `sqaz.a(int)` (0x36d6fa0); `sqcf.a` mở hộp cộng điểm (0x29d8c5c) | **ĐÚNG** |
| vừa | Thuộc tính chính của hệ không tô đỏ | `SelfWindow.cs:180` luôn `Color.black` | `sqax.draw`: so chỉ số với `c[sqcc.h]`, `c = {0, 2, 1, 0}`, đúng thì `Color.RED` (0x36defd4, 0x36dfa68) | **ĐÚNG** |
| vừa | Chân dung nhân vật lệch 6 px trái, 2 px lên so với ảnh máy (≈ 2,8 và 1 đơn vị) | `HudSelfSpec.CharacterFoot = (146, 253)` (không có nguồn trong tài liệu) | ảnh máy `01-self.png`; ô trang bị cùng ảnh khớp đúng −93 px, chỉ chân dung lệch (NCC 0,95 ở đầu, 0,88 ở thân) | **ĐÚNG** theo đo ảnh. Giá trị binary chưa đọc (`sqca` dựng `sqci` ở 0x29fd09c) |
| — | Chân dung HUD góc trên trái | mock (bản `HudInfo.cs` 14:07) cắt sai: chỉ thấy nửa mặt, phóng to hơn ảnh máy | `com.mh.o.sqr.a` chụp `sqci` vào texture (0x1ce8c04) chỉ với **4 lớp** (`mov w7, 4` 0x95a888): không vũ khí, không hiệu ứng vũ khí (cần ≥ 5 lớp, `cmp w21, 5` 0x95b578), không cánh, không quầng | **CHƯA RÕ** cho bản hiện tại: agent khác đang sửa (`HudInfo.cs` 22:27 đã có `CaptureLayers`), chưa render lại |

**Bảng vật phẩm của cánh và kiếm (B6).** So bảng kiếm đang mặc với ảnh máy `02-worn-weapon.png`: các dòng, màu "Hiếm" xanh lá, "Độ
bền: 34/60", ba dòng chỉ số xanh, "Cần 1 búa để sửa chữa" đỏ, hai nút "Cởi ra" / "Sửa chữa" đều khớp. Danh sách nút khớp: túi
"Trang bị", ("Sửa chữa"), "Vứt bỏ"; đang mặc "Cởi ra", ("Sửa chữa"). Cánh không có dòng phẩm chất (`sqm.b3` loại 4 bị loại,
0x1edb198).

| Mức | Khác gì | Remake | Binary / ảnh máy | Kết luận |
|---|---|---|---|---|
| **cao** | **Ô hình món ở đầu bảng bị che**: chỉ thấy khung xanh, không thấy icon, khoá, "+6" | `ScrollBody` mới thêm (`ItemInfoWindow.cs:174–198`) chuyển con sang `Content` bằng vòng từ cuối về đầu, `SetParent` nối vào cuối nên **đảo thứ tự vẽ**: khung `IconFrame` giờ vẽ đè lên icon | ảnh máy: icon kiếm, khoá, "+6" trong ô; mock `mock-item-phone`: ô trống | **ĐÚNG** (lỗi mới trong cây, bản 21:54). Chuyển con theo thứ tự xuôi hoặc `SetSiblingIndex` |
| vừa | Cánh không hiện biểu tượng hệ (món không có hệ riêng thì phải lấy hệ của mẫu) | `ItemInfoWindow.cs:45` chỉ khi `it.Element > 0` | `sqf.a6`: `w ≥ 1` thì `w`, không thì `p.h` của mẫu (`cmp w8, 1; b.lt` 0x1e8d204) | **ĐÚNG**; giải được mục mở `inventory.md:185` |
| vừa | Hộp hỏi đảo nút và thêm tiêu đề | `UiKit.Confirm` (`UiKit.Dialogs.cs:94`): Hủy trái, OK phải, có tiêu đề | `sqam.java:55–80`: tiêu đề ẩn, "OK" trái, "Hủy" phải | **ĐÚNG**; giải được mục mở `inventory.md:188` |
| vừa | Bấm Hủy ở hộp hỏi thì bảng vật phẩm vẫn mở | `ItemInfoWindow.cs:97`, bảng chỉ đóng trong `Done` | `sqe.a2` gọi `sqcl.O().a()` (đóng bảng) ở 0x3229230 trước khi xử lý nút | **ĐÚNG** |
| vừa | Sửa chữa không có hộp chờ "Đang sửa chữa..." | `ItemInfoWindow.cs:136` gọi nguồn ngay | `sqh.run1`: `com.f.sqa.a("Đang sửa chữa...", 15.0)` (0x32235b4, `0x41700000` ở 0x32234c8) | **ĐÚNG** |
| thấp | Biểu tượng hệ cạnh tên nhỏ và mảnh hơn ảnh máy; nút "Cởi ra" hẹp hơn vài px | `InfoSpec.ElementSize`, độ rộng nút | ảnh máy `02-worn-weapon.png` | **ĐÚNG** theo đo ảnh; giá trị binary chưa đọc |
| thấp | Độ bền âm (−1) thì mất dòng độ bền | `ItemInfoWindow.cs:75` cần `Durability >= 0` | `sqe.a4` chỉ bỏ khi `l < 1` (0x26e12a0) | **ĐÚNG**; chỉ gặp với dữ liệu mock |
| thấp | Màn dọc: bảng không co | `HudItemInfoSpec.cs:26` cố định 400/360 | `sqcl.java:61`: `min(360, W × 0,82)` khi `sqo.d()` | **ĐÚNG** (chỉ màn dọc) |
| thấp | Tài liệu ngụ ý cánh có dòng phẩm chất | `inventory.md:133` ("như nón") | `sqm.b3` loại 4 không có (0x1edb198) | **ĐÚNG** (lỗi tài liệu) |

**Chỗ khác (B7).**

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| **cao** | Người chơi khác: chưa có bộ đọc bản ghi `s2c/1167`, nên cánh, quầng, cấp/hệ vũ khí của họ chỉ có trong mock | `MapPlayer`/`MapPlayers` vẽ được khi có dữ liệu; không có bộ đọc gói hay `IPlayerFeed` thật, chỉ `MockWorldSource` | `sqpv.aa70`: `ao` (0x18f0a3c), `ap` (0x18f0eb4); `sqpv.a69` đọc `aq`, `ar` (0x18e9058, 0x18e9374) khi `sqn.e()` | **ĐÚNG** (thiếu nối server) |
| cao | Hộp VS và nhân vật trận của đối thủ người chơi không có hình | `BattleStage.cs:53` (`look = null`), `VsDialogView.cs:41` luôn vẽ quái | `sqdm.java:99` dựng cả hai bằng `sqbr.b(sqcc)` (gắn quầng 0x879608, cánh 0x879ad8); `sqll.c6` 0x11b3d04 | **ĐÚNG** (trùng lượt 1, PvP chưa làm) |
| vừa | Bật/tắt hiệu ứng người khác không áp ngay (xem L2.1) | `MapPlayers.cs:37` | 0x95fccc, 0x2360f4c | **ĐÚNG** |
| thấp | Tài liệu ghi `aq`, `ar` là byte 87, 88 của `s2c/1167` như số cố định | `character-sprites.md:295` | hai chuỗi tên có độ dài đọc trước (0x18e9e68, 0x18ea774); hai byte nằm **ngay sau ô trang bị 5** | **ĐÚNG** (lỗi tài liệu) |

### L2.3 Thấy rõ nhất (đã kiểm), theo thứ tự

1. Bảng vật phẩm: ô hình món bị che (lỗi mới do `ScrollBody` đảo thứ tự vẽ).
2. Mặc cánh hay hào quang ở Bản thân nhưng nhân vật không có cánh, không bay: không suy từ đồ đang mặc.
3. Trong trận cánh biến mất ở nhiều tư thế, dùng sai động tác và chạy lại liên tục.
4. Tab Bán của Chợ trời không hiện đồ trong túi.
5. Nút + điểm tiềm năng không bấm được.
6. Đồ sự kiện `.meta` phiên bản 1 (Mặt Nạ Xương…) không hiện.
7. Hộp hỏi đảo nút OK/Hủy; Hủy không đóng bảng; thiếu hộp chờ sửa chữa; cánh thiếu biểu tượng hệ.
8. Hộp VS khi đánh quái vẽ thêm cánh (game không vẽ).
9. Thư: quá 6 quà bị mất, ô quà thiếu nền.
10. Chân dung Bản thân lệch 6 px; thuộc tính chính không tô đỏ; công tắc hiệu ứng người khác không áp ngay.

Còn mở của lượt 2: chỗ đặt chân dung Bản thân trong binary (`sqca`, 0x29fd09c); trạng thái trận nào dùng động tác cánh 0, trạng thái
nào dùng 2 (0xb4a708, 0xb4c280); hình hào quang so với máy; chân dung HUD sau khi agent khác sửa xong; mock quay trái của cú chém.

**Ghi chú sau bước 3 (01/12)**: đã đối chiếu với checklist Claude, xem
[06-gear-visuals.md#đối-chiếu-codex-bước-3](checklist/06-gear-visuals.md#đối-chiếu-codex-bước-3). Sửa các kết luận trên:
- Đồ sự kiện `.meta` v1: **SAI**. `cmp w8, 3` 0x815198 là nhánh từ chối; giả lập `sqbm.a(byte[])` trả `null` với 91399, 99999 (v1),
  `com.mh.sqbm.a = 3`. Remake chỉ nhận v3 là đúng; bỏ mục 6 của L2.3.
- Cánh trong trận "không bao giờ dùng động tác 1": **SAI**. Có lời gọi `b_(1)` thứ ba (`mov w8, 1` 0xb4e034, gọi 0xb4e11c). Giả lập
  `sqeb.b`: vung → 2; lao, về, 9 → 1; còn lại → 0. Mục "còn mở" về trạng thái cánh đã chốt.
- Túi trong trận bỏ cấp/khoá/độ bền: hạ xuống **CHƯA RÕ** (chưa biết `sqcc.K` trong `s2c/22` có các trường đó).
- Chân dung Bản thân lệch 6 px: vẫn **CHƯA RÕ** theo binary; công thức chỗ đặt đã đọc ra (`Q = T.x + z + 123 − 27`, `R = T.y + h + 125`),
  còn thiếu `T` và nền cửa sổ.
- Số lượng ở Chợ trời: đúng, thêm chi tiết: hiện cả khi bằng 1 (nếu chồng được), định dạng `squ.a` là số trần dưới 10000, rồi K/Tr/Tỷ.
- Dòng bộ đồ (mục 6): hàm `sqe.b` là `com.g.a.sqe.b3` 0x26d9024; 0x26f1f70 nằm trong `sqe.a7`, không phải lệnh vẽ `a4`.

## Đã sửa: phần bản đồ (30/11, kiểm lại từng mục bằng binary trước khi sửa)

| Mục | Kiểm lại | Sửa trong remake |
|---|---|---|
| Tốc độ / lực nhảy | Đúng công thức, nhưng `sqcc.M` là **cấp nhân vật** (`sqpv.aa70` ghi byte 33 của `s2c/1167` vào `M` ở 0x18eb734), có `Math.max(0, M)` (0x1234284) | `PlatformBody.SetLevel`, `PlatformBody.Apply(nhân vật)` trong `MapView.ShowHero` ([06](events/06-map-mobs.md#đi-lại)) |
| Cánh → bay | `sqcc.b()` đặt `ak` false rồi true khi có món loại 4 (0x8cd0dc, 0x8cdd28, 0x8cde70); người khác `ak = (trangBị[4] ≠ 0)` (0x18f16a4); `sqlp.a/b(sqcc)` và `sqlp.f` chép sang `t` | `Flying = wing ≠ 0`; nút nhảy là phím lên khi bay; cờ cho thú `MapView.HeroFlies` |
| Giới hạn tick | `e += min(dt, 0.25)`, tối đa 2 tick, `fmodf` (0xbdc010, 0xbdc410, 0xbdcb08); `sqla.render` gọi tick game `n` lần (0x10e5748) | `FrameTicks` trong `PlatformBody.Update` (thú đi theo `AfterStep`; quái đã giới hạn 2) |
| Thử trúng | Phím xử lý ngoài tick; trong tick: quái → `sqlp.a_()` → vật lý → thử hộp (0xf30620) → camera | Thử ở `MapView.HeroStepped` sau mỗi tick, bỏ lần thử lúc bấm và lần thử mỗi khung |
| Chém lúc chạm đất | **Không chém**: giả lập `sqcf.a(int, sqlp)` cho trạng thái 4/5/6/7 gọi `sqcf.m.a()` (đệm 6 tick, `sqmi`), 2/3/8 gọi `sqcf.b()`; đệm dùng ở đầu tick vật lý khi trạng thái 0/1 (0x8daf14, 0x8db468) | `PlatformBody.AttackBuffer`, `AttackAnim` trước vật lý; chém xoá 4 cờ phím và hai đệm (`PlatformBody.ClearKeys`); `KeyFeed` chỉ gửi bit cần đổi nên hướng đang giữ không tác dụng tới khi đổi cung ([06](events/06-map-mobs.md#chém-đệm)) |
| Đổi mục tiêu | Thứ tự người chơi → NPC → quái → đồ rơi; điểm người chơi (A, chân − 81) (`sqlp.a_(II)` 0x125c7f8); thẻ `tên lv cấp: máu/máuMax`, số nhóm bằng `.` (`sqte.a` 0x1961998) | `PlayerRoster`, `MapAttack.PlayerSwitchPoint`, `MapAttack.PlayerLabel`; remake chưa có đồ rơi |
| IQ quái | `kh.e` là `i32` sau byte hệ của `s2c/43` (`sqki.a` 0x106adb4) | `iq` trong `MapEntities.json` (56/74 loại), `BattleTarget.Iq` |
| Cắt tên | `com.f.sqa.a` giả lập: giữ khi vừa, không thì `n` ký tự có tổng < 100, 3 ký tự cuối thành `.` | `GameText.Shorten` + `TextMeasure.Shorten` trong `VsDialogView` ([battle-transition](battle-transition.md#cắt-tên)) |
| Tài liệu hiệu ứng vũ khí | Số khung `sqbn.c` (0x95c92c), `e` là dy | `character-sprites.md` |
| Làm mượt (thêm) | `sqlp.ad` + camera `sqt.r` cùng `sqsq`, giới hạn 96 | `MapView.DrawnFeet`, camera trong `MapView.Follow` ([06](events/06-map-mobs.md#làm-mượt-khi-vẽ)) |

## 0. Cú chém (ưu tiên)

### 0.1 Chém trên bản đồ: khớp tới từng điểm ảnh

So khung video (13 khung/s, mỗi khung ≈ 80 ms ≈ 2 tick) với mock cùng bộ đồ của nhân vật thử (mũ 97400, áo 77400, vũ khí 83100 +6
hệ sét, mặt 1, nữ):

| Bước | Video | Mock | Kết quả đo |
|---:|---|---|---|
| đứng | f018 | `world` | lệch (−340, +229) px giữa hai ảnh (do camera); dùng làm mốc |
| 0 (giơ kiếm ra sau) | f020, t = 1,285 s | `attack:0` | cùng lệch (−340, +229) ở đầu, chân và kiếm, NCC 0,67–0,82 |
| 1 (vung, vệt lớn) | f021, t = 1,367 s | `attack:2` | cùng lệch, NCC tới 0,96 ở vùng kiếm + vệt |
| 2 (theo đà) | f022, t = 1,431 s | `attack:4` | cùng lệch |
| 3 (thu kiếm) | f023, t = 1,516 s | `attack:6` | cùng lệch |
| đứng lại | f024, t = 1,598 s | `world` | khớp nhịp thở |

Vậy khung từng lớp, toạ độ từng lớp, neo đứng ↔ chém, lật hướng và khung smear của hiệu ứng vũ khí đều khớp (sai số ≤ 1 px trên
ảnh 1080 dòng). Khoảng cách các khung video hợp với bảng 2-2-2-3 tick; video không đủ dày để đo từng tick.

Đã kiểm khớp với binary:
- Bảng tick `sqci.b[0]` = `{0,0,1,1,2,2,3,3,3}` (clinit `sqci` ghi ở 0x96bc30–0x96bfb0, gán `b` ở 0x96c5a8) = `MotionSpec.AttackSteps`.
- Hết chém: `sqlp.a_` trạng thái 4 gọi `d.c_()` (0x123de6c) rồi `f(0)` (0x123e4c0); `sqfa.c_` so chỉ số với độ dài − 1
  (0xc357b4–0xc357d0) = `PlatformBody.AttackTick` (9 tick rồi về đứng).
- Khung lớp động tác 2 (đọc `.meta`, `SpriteMeta` đọc đúng động tác thứ 2 theo thứ tự tệp; cả 114 tấm có số thứ tự động tác tuần tự):
  thân 99000 khung 8/9/10/11 ở (34,10), (10,26), (8,28), (32,14); mặt 60100 khung 2/3/3/0 (bước 1–2 chỉ còn mảnh 16×24, mặt quay
  đi, đúng như video); mũ 97400 khung 4/5/6/7; áo 77400 khung 8/9/10/11; vũ khí 83100 khung 2/3/4/5 ở (70,40), (−92,−54),
  (−98,54), (−14,108).
- Lớp vẽ `sqci.a` (0x95b030) đọc `sqbn.c[bước]` làm số khung (0x95c92c), `d` (0x95e17c) và `e` (0x95e750, 0x95f0e0) làm dx, dy;
  hiệu ứng vũ khí gọi ở 0x95f724 sau lớp vũ khí (0x95f338). `CharacterRig.PlaceFx` truyền đúng số khung vũ khí (`Frames[motion][k]`).
- Chỉ chém được khi đứng hoặc chạy: nhánh FIRE trong `sqcf.a(int, sqlp)` tới `sqcf.a(sqlp)` chỉ với trạng thái 0 (0x939e50) hay 1
  (0x93ae20), hàm này gọi `sqlp.f(4)` (0x9426d8–0x9426dc). Remake từ chối khi nhảy, rơi, leo thang: khớp.

Khác biệt còn lại của cú chém trên bản đồ (đều nhỏ, không thấy trên video):

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| vừa | Bấm chém trong tick chạm đất (trạng thái 7, `Land`) vẫn chém | `PlatformBody.Attack.cs:11` (`Grounded` gồm `Land`, `PlatformBody.cs:46`) | nhánh FIRE chỉ nhận 0, 1 (0x939e50, 0x93ae20); nhánh còn lại có `cmp state, 4` ở 0x93c1bc | **CHƯA RÕ**: thấy `cmp 1`/`cmp 4`, chưa lần hết nhánh của trạng thái 7 (luồng bị làm phẳng) |
| thấp | Thử trúng quái ngay khi bấm, trước tick | `MapView.Attack.cs:47` gọi `CheckAttackHit()` trong `Attack()` | thử trong tick bản đồ `sqir.e_` (`sqno.a` 0xf30620, chọn 0xf31a38) | **ĐÚNG**: sớm tối đa 1 tick (40 ms) |
| vừa | Sau một khung hình bị khựng, cú chém có thể chạy hết nhiều tick một lúc | `PlatformBody.Update` (`PlatformBody.cs:53`) vòng `while` không giới hạn | `sqes.a(float)` dừng sau 2 tick (0xbdc40c–0xbdc418), `fmodf` phần dư (0xbdcb08) | **ĐÚNG** |
| thấp | Hình nhân vật (đứng, chạy, nhảy, cánh) chạy theo giờ thực, không theo tick | `CharacterRig.Play/Animate` (`CharacterRig.cs:178`, `:207`) dùng `GameClock.UnscaledTimeAsDouble` | `sqfa.a_` tăng bộ đếm trong vòng tick (0xc32c58), vòng tick giới hạn 2 | **ĐÚNG**; riêng tư thế chém lấy bước từ thân (`Hold`), nên không bị |
| thấp | Tài liệu ghi sai trường số khung của hiệu ứng vũ khí | `character-sprites.md:314` ghi `sqbn.e[]` | `e` là dy (0x95f0e0); số khung là `c` (0x95c92c) | **ĐÚNG** (lỗi tài liệu; mã remake đúng, video khớp) |
| — | Cánh khi chém: động tác 2 của `.fx` cánh, bảng `{0,1,1,0}` giữ 2 tick = 8 tick, ngắn hơn cú chém 9 tick | `RigDecor.Motion` (động tác 2, chạy lại từ đầu) | `sqew.b_(2)` từ `sqlp.f` (0x125731c) | **CHƯA RÕ**: nhân vật trong video không có cánh; cờ lặp `sqdv.e` của động tác 2 chưa đọc |

### 0.2 Chém trong trận

Luồng remake (`FighterMotion`) khớp binary `sqeb`: lao bằng động tác 2 (bảng `b`) trong 2 tick (`e = max(5, |Δx|/2)`), tới nơi sang
động tác 1 (6 bước × 3 tick, chính là động tác "chạy" của `.meta`, kiếm giữ yên), va chạm ở tick `độ dài − 6` (`sqeb.a_14`
0xb5ced4), về bằng động tác 9 với nảy `H = {−10, −10, 10, 10, 0…}` (`sqeb.java:65`). Mặt quay: bên 0 cờ lật 2, bên 1 cờ 0
(`sqeb.java:81`) = rig bên trái quay phải. Mock `battle-attack:0…45` cho đúng chuỗi này. Không có video trận để so điểm ảnh (chỉ có một
ảnh tĩnh `captures/battle-video-2026-11-30/s0.png`).

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| **cao** | **Vết chém trước khi lao (cờ `flags[2] = 3`) không vẽ**: nhân vật đứng im 13 tick (520 ms) rồi mới lao, không có hình gì | `FighterMotion.cs:131–135` phát mã 3 và hoãn 13 tick; `FighterView.OnEffect` (`FighterView.cs:107–111`) chỉ xử lý lửa giận và khiên | `sqeb.a1` gọi `i()` ở 0xb42bc4 rồi nạp 13 (0xb42c1c); `sqa.i16` (0x6d82f8) gọi `sqee.c(x, y)` ở 0x6d8f24 với x = tâm ± 5 (0x6d8c54–0x6d8c5c), y = đáy + 11 (0x6d8f1c); `sqee` hộp 95 × 62, ảnh `sqgp.w` (`sqee.java:20`); vẽ trong `sqeb.a_13` ở 0xb5332c, sau chữ `p`, trước khiên `o` | **ĐÚNG**. Cần: `OnEffect(F.Flags.Slash)` dựng vết `sqee` (ảnh 1003003…1003005 theo `battle-fighters.md:443`) ở (tâm hộp ± 5, đáy + 11), chạy bảng của nó, vẽ giữa lớp chữ và lớp khiên |
| vừa | Thanh "Nhân vật" trong Cài đặt trận không đổi cỡ nhân vật | `FighterView.cs:40`, `:55` nhân `BattleViewSpec.Open.FighterScale = 1`; `HudPrefs.CharacterScale` không được đọc trong trận | `sqll.b9` đọc `sqlr.f(Z)` (0x11be570), giới hạn bằng `o.sqo.a(IIIIIIZZ)F` (0x11c0310) và `min` (0x11c046c), rồi `o.sqo.a(IF)F` (0x11c065c, chia 100 ở 0x1cdc224–0x1cdc234), ghi `O[bên]` (0x11c0b6c) | **ĐÚNG** (đã ghi ở `battle-fighters.md:60` là chưa sửa). Mặc định 100 % thì khớp |
| — | Quầng vũ khí khi vung trong trận | `FighterView` gọi `CharacterRig.Show(look)` nên có hiệu ứng nếu bản ghi có cấp/hệ vũ khí | `sqll.c6` dựng `sqci` bằng `sqbr` như bản đồ; `af.sqi.a(sqcc)` chọn cấp | **CHƯA RÕ**: chưa đọc `sqcc` truyền vào `sqci` trong trận có phải bản ghi đủ cấp vũ khí không |

### 0.3 Kết luận về cú chém

Phần hình của cú chém trên bản đồ đúng tới từng điểm ảnh ở cả 4 bước. Nếu thấy cú chém "chưa ổn" khi chơi thì nhiều khả năng do:
1. **Trong trận:** khoảng đứng im 13 tick không có vết chém (thiếu `sqee`, mục 0.2). Đây là chỗ người chơi thấy rõ nhất.
2. **Trên bản đồ, khi máy giật:** vòng tick của thân không giới hạn 2 tick mỗi khung (game giới hạn), nên cú chém có thể nhảy cóc
   bước.
3. Chém được ở tick chạm đất (chưa chắc game có cho không).

## 1. Đi lại trên bản đồ và cú chém

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| cao | Không áp chỉ số Di chuyển: luôn chạy 13, nhảy 16 (mức tối đa) | `PlatformBody.cs:8–9`; `SetMoveStat` không có lời gọi nào ngoài test | `sqlp.c(sqcc)` đọc `sqcc.M` (0x1233640), `sqlp.b(I)` = `min(M/10 + 7, 9)` (0x1234370–0x1234398), `sqlp.e(I)` = `min(M/10 + 14, 16)` (0x123470c–0x1234734) | **ĐÚNG**. Nhân vật M < 20 chạy, leo, nhảy quá nhanh/cao |
| cao | Mặc cánh không bay được | `PlatformBody.Flying` chỉ gán trong test; `MapView.ShowHero` không gán | `sqcc.b()` đặt `ak` khi món loại 4 (0x8cdd28, 0x8cde70); `sqlp.f` chép sang `sqlp.t` (0x124b738) | **ĐÚNG** |
| cao | Nút Đổi mục tiêu bỏ qua người chơi khác và đồ rơi | `MapView.Attack.cs:70–80` chỉ NPC và quái | `sqlp.i()` duyệt người chơi (0x126e8e4), NPC, quái, đồ rơi (0x1274298) | **ĐÚNG** |
| cao | Chạm quái không gửi thách đấu tới server; mã quái tự đặt `"mob" + chỉ số`, nguồn trận duy nhất là `OfflineBattleSource` (chỉ Editor/mock) | `WorldScreen.Attack.cs:33`, `Dev/OfflineBattleSource.cs:14` | `sqir.a(sqkf, …)` lấy mã quái (0xf5a464), `sqnh.a` → `c2s/15` (0x162b5e0), boss `c2s/1178` (0x1659658) | **ĐÚNG** (thiếu nối server, không phải lệch hình) |
| vừa | Quái đi chậm 0,75 lần | `MapEntityViewSpec.Ticks.MobSpeedScale = 0.75` (`Runtime/UI/Specs/MapEntityViewSpec.cs:15`), áp ở `MapEntities.cs:272` | `sqkg.a` nhân hướng với tốc độ (0xf13228 gán `sqkf.i`; 0x1066fd8 `mul`), tốc độ d(2…4) = 3, 4, 6 | **ĐÚNG nhưng cố ý**: người dùng yêu cầu 30/11 (`code-sources.md:2181`). Đặt 1 để về đúng game |
| vừa | Vòng tick thân không giới hạn (xem 0.1) | `PlatformBody.cs:53` | `sqes.a` 2 tick (0xbdc40c–0xbdc418) | **ĐÚNG** |
| thấp | Hình theo giờ thực (xem 0.1) | `CharacterRig.cs:178`, `:207` | `sqfa.a_` 0xc32c58 | **ĐÚNG** |
| thấp | Thử trúng ngay khi bấm (xem 0.1) | `MapView.Attack.cs:47` | `sqir.e_` 0xf30620 | **ĐÚNG** |
| vừa | Chém được ở tick chạm đất (xem 0.1) | `PlatformBody.Attack.cs:11` | 0x939e50, 0x93ae20, 0x93c1bc | **CHƯA RÕ** |
| thấp | Tài liệu nhảy ghi ngược bước đầu | `events/06-map-mobs.md:423` ("bước 1 rồi bước 0") | `sqhq` clinit: `{0,0,0}` rồi `{1}` (0xe23084–0xe2318c); `MotionSpec.JumpUp` đúng | **ĐÚNG** (lỗi tài liệu) |

Giải được: `com.mh.sqpm.a(boolean[], int, boolean)` (0x177b9e8): chỉ số đang giữ còn đúng thì trả lại nó (0x177bc38); không thì đối số
3 đúng → −1 (0x177bc24), sai → quét từ 0 lấy phần tử `true` đầu tiên (0x177bc78–0x177bde0). Nguồn hai đối số khi gọi ở 0xf31a38 chưa
lần.

Khớp (đã kiểm): tick 0,04 s (`sqes.java:11`); tốc độ chạy `+7`, trần 9 (0x123438c, 0x1234394); bảng nhảy `{0,0,0}/{1}`.

## 2. Trúng quái → hộp VS → vào trận → về bản đồ

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| vừa | IQ của quái luôn "Siêu gà" | `WorldScreen.Attack.cs:33` không gán `Iq`; dữ liệu quái (`MapEntityArt.Mob`) không có trường này | `sqdm` lấy `sqkh.e` (`sqdm.java:224–226`): < 3 Siêu gà, < 7 Bờm, < 10 Ma lanh, 11 Tốc chiến, còn lại Tuyệt đỉnh | **ĐÚNG** (đã ghi ở `battle-transition.md:215`) |
| vừa | Tên dài không bị cắt | `VsDialogView.cs:116–121` (`Overflow`) | `com.f.sqa.a(tên, font, 100)` (`sqdm.java:215`, `:228`): hàm 0x24f47c0 đo bề rộng, thay đuôi bằng dấu chấm (`mov w24, 0x2e` 0x24f50f4, `strh` 0x24f5184) | **ĐÚNG**; giải được mục "Cắt tên theo bề rộng 100" |
| vừa | Về bản đồ dựng lại bản đồ cục bộ thay vì nạp lại từ server | `WorldScreen.Attack.cs:62` (`Enter(MapPacket.Write(map))`), quái dựng lại từ dữ liệu cục bộ | `sqmb.v` (0x1313794) → `sqne.a(String, sqgg)` (0x1314524) → `sqnh.a(String, int)` (0x158a1d0): xin lại bản đồ | **ĐÚNG**; chỗ đứng và trạng thái quái sau khi về thì **CHƯA RÕ** |
| thấp | Hết giờ hộp VS khi không có nguồn trận: 200 tick (8 s) | `BattleTransition.cs:85`, `BattleViewSpec.DevTimeoutTicks = 200` | `sqdm.K = 2000` (`sqdm.java:180`), giảm trong `sqdm.h` (0xa62ed8), thử âm 0xa63a60 | **ĐÚNG**, chỉ ở đường dev (`_source == null`) |
| — | Dòng 3 bên mình (`sqcc.V`) không vẽ | `VsDialogView.cs:42` truyền `null` | `sqdm.b` đọc `V` (0xa6e884) và vẽ (0xa6ea08) | **CHƯA RÕ**: `V` mặc định null, chưa thấy gói nào ghi; có thể không bao giờ hiện |

Khớp (đã kiểm): khung 300 × 100 lệch 40, ô giữa 20 × 20 ở 104 (`sqdm.java:202`); đếm trượt 20 / bước 8 / giữ 20 / hết giờ 2000;
chờ 10 tick trước hộp (`sqir.a27` 0xf55ff0); âm `atk_vs`, tia 3 cột (`sqeo.java:42`); phông 16/18 đen.

## 3. Bố cục màn trận và hoạt ảnh bàn cờ

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| vừa | Thiếu chuyển sang trạng thái 15 sau 15 s ở lượt mình (khi `sqmb.g == 0`) | `BattleFlow.cs:214–217` không có nhánh này | `sqcz()` đặt 15000 (`sqcz.java:42`); `sqma.c13` gọi `sqcz.e()` (0x12d1428), `mov w8, 0xf` (0x12d1a68) | **ĐÚNG** (thiếu nhánh); ý nghĩa `sqmb.g` và tác động khi đánh quái **CHƯA RÕ** |
| vừa | Màn dọc dùng hình học màn ngang | `BattleGeometry.cs:13`, `BattleStage.cs:79`; ProjectSettings cho xoay dọc (`allowedAutorotateToPortrait: 1`) | `sqmx.v16` rẽ theo hướng (0x13e66b4); nhánh dọc `o.sqb.g(II)` = `H − 8u − 110` (0x1c9fb94), cỡ ô `o.sqb.e22` trừ 520 / 84 (0x1c9f654, 0x1c9f664) | **ĐÚNG** (chỉ khi xoay dọc) |
| thấp | Độ nảy khi viên rơi chạm đáy mất phần lẻ | `PieceMotion.cs:125` chia nguyên `_velocity / 4` | `sqcm.b2`: `scvtf` (0x99a5bc), `× 0,25` (0x99a5c0–0x99a5c8), trần 14 (0x99a5d0) | **ĐÚNG**: v = 14 cho 3,5 thay vì 3 |
| thấp | Mép dải tối của biển lượt mượt thay vì bậc 2 đơn vị | `TurnBannerView.cs:44–50` (gradient 32 điểm, lọc tuyến tính) | `o.sqe.a6`: vòng tăng 2 (0x1cb6fe0–0x1cb6ff4) | **ĐÚNG**; giải được mục mở ở `battle-screen.md:910` |
| thấp | Mức tối đa thanh "Bảng ghép" cố định 120 % | `BattleUiSpec.Settings.Max = {120, …}` | `sqmx.f()` (0x13e5550) = `o.sqo.b(d(), e())` = `max(100, 5·⌊⌊100·e/d + 0,0001⌋/5⌋)` theo cỡ màn (`battle-screen.md:220`) | **ĐÚNG** (Claude tự thấy): đúng cho máy 2400×1080, sai ở tỉ lệ màn khác |

## 4. Nhân vật trong trận, hạt viên, số, tia trúng đòn, biển kết thúc

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| cao | Vết chém trước khi lao không vẽ (xem 0.2) | `FighterView.cs:107–111` | `sqeb.a1` 0xb42bc4, `sqa.i16` 0x6d82f8 | **ĐÚNG** |
| cao | Đấu với người chơi: đối thủ vô hình | `BattleStage.cs:53` truyền `look = null` cho đối thủ | `sqll.c6` dựng `sqci` từ `sqcc` đối thủ (0x11b3d04), `sqeb` (0x11ba460) | **ĐÚNG** (PvP chưa làm) |
| cao | Trận nhiều người chỉ còn một mỗi bên | `BattleModels.cs:44`, `BattleStage.cs:13` | `sqjr` mảng theo hai đội (`sqjr.java:82`); `sqll.a_27` duyệt `H`, `I` (0x11d875c, 0x11d9308) | **ĐÚNG** (chưa làm) |
| vừa | Thanh "Nhân vật" không đổi cỡ (xem 0.2) | `FighterView.cs:40`, `:55` | `sqll.b9` 0x11c065c | **ĐÚNG** |
| vừa | Không có hồi sinh ("Hồi sinh" + âm `atk_revive`) | `UnitChange` không có trường, `BattleController.ApplyUnits` không xử lý; không có chuỗi nào trong `games/` | `sqnc.a3` đọc `sqlo.f` (0x14acb54), gửi "Hồi sinh" (0x14ad358), âm `atk_revive` (0x14ad53c); hai chuỗi có trong bảng chuỗi của `sqnc` (`strref.py`) | **ĐÚNG** |
| vừa | Nhiều đoạn kiếm trong một lần ăn chỉ cho một lần lao | `BattleController.ClearWave` (`BattleController.cs:103–112`) | `sqnc.a10` lấy từng `sqcu` (0x14dfd40) gọi `sqmx.a(sqcu, bên)` (0x14e02b8); nhánh kiếm `a(IIIZ)` mỗi đoạn (0x1440a44, `battle-fighters.md:298`) | **ĐÚNG** |
| vừa | Mob: hộp va chạm giữ cỡ động tác đứng | `FighterView.cs:41–43` đọc hộp động tác 0 một lần | `sqfa.b_` gọi `f(int)` (0xc31640); `sqfa.f` lấy `sqdv` của động tác (0xc17b74) rồi `j(I)`/`k(I)` đặt rộng/cao (0xc18240, 0xc185a8) | **ĐÚNG**; lệch chỉ khi hộp các động tác khác nhau |
| thấp | Tia trúng đòn rơi thẳng tới cùng một đáy | `HitSpark.cs:42–49` | `sqlc.b_3`: ngẫu nhiên 20 ngang (`mov w8, 0x14` 0x1106f84), đáy `+40 + rand(100)` (0x11073e8–0x1107624) | **ĐÚNG** |
| thấp | Đòn chồng nhau sinh thêm tia (15 mỗi lần, không dùng lại) | `FighterView.Struck` (`FighterView.cs:84–92`) | `sqll.a34` bỏ qua tia còn sống (`cbnz` 0x11fa8e4), chỉ khởi tạo tia đã tắt | **ĐÚNG** |
| thấp | Quái có < 5 động tác vẫn đổi động tác khi chết | `FighterMotion.Die` → `F.Down`; `FighterView.cs:158` lấy động tác cuối | `sqed.d9`: `cmp w8, 5` (0xb725e8), chỉ `b(4)` khi đủ 5 | **ĐÚNG** |
| — | Số sát thương bỏ qua hai cờ hiện | `BattleController.cs:171` (`dealt >= 1`) | `sqnc.a3` đọc `sqmb.q` (0x14ae548) và `sqcc.U` (0x14ae9e0) rồi rẽ | **CHƯA RÕ**: cờ có thật, chưa biết nghĩa (`sqcc.U` là "nhân vật của mình" ở chỗ khác) |

Giải được (Codex, chưa kiểm riêng): `BattleFighterSpec.Open.RageLastAction = 1` (`sqec.b_2` 0xb62adc–0xb630a0); `sqll.e` giảm 1 mỗi
lần (0x11e8724). Khớp: bảng mở đầu biển kết thúc `{0,0,0,2,1,2}`, neo 3, y = H/2 − 15 (0x13fa32c); chia 30/40 của hạt viên
(`sqet.java:10`); nảy về và lật (`sqeb.java:65`); tầm quái 10, đếm tối thiểu 11 (`sqed.java:50`); số nổi 30 tick (0xbe89f0).

## 5. Kỹ năng (27 mã) và biểu tượng tăng/giảm

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| cao | 1001: bàn đổi thành Kiếm lửa trong dữ liệu nhưng viên trên màn không đổi (game đổi lần lượt, trễ 15 rồi +4 mỗi viên) | `BattleFlow.cs:257–258` đổi `_board`; `BoardView.Show` chỉ gọi ở `BattleController.Begin` (`BattleController.cs:60`) | `sqmx.a74`: trễ đầu 15 (0x146f2d4), `sqbl.a(hàng, cột, sqkt, trễ)` (0x146fbb0), +4 (0x14706ec–0x14706f8) | **ĐÚNG** |
| vừa | Hiệu ứng phụ không áp: phản ứng/thời gian thanh máu của kiếm (34, 24), 4001 thanh hồi, 4003 giật lùi 10 tick | `SkillCaster.cs:47–48` chỉ dùng `Struck` (bỏ `Count`, `Ticks`); `Bars`, `Recoil` không ai đọc | `sqef.b_` truyền 34, 24, `true` (0xb8ffa0–0xb8ffac); `sqll.g` (0x11f36a0) điều khiển thời gian thanh; 4003 gọi 10 tick (0x14867c8) | **ĐÚNG** (phần hình của `sqll.c(side, 10)` còn mở) |
| vừa | 1004: ba hàng nổ thấp hơn 20 | `BattleSkillSpec.LionRowFirst = 10` → `y + 10 − 25k` (`SkillEffect.cs:188–193`) | `sqnt.b_`: `sub w8, w8, 0xa` (0x16b63e4) → `B − 10`, `B − 35`, `B − 60` | **ĐÚNG**: nên là −10 |
| vừa | 1005/4005: khi lật, chùm nổ dời trái 50 | `SkillEffect.cs:112` `_p = X2 − 50`, rồi `Bursts(_p, …)` (`:170`) | `sqnu.b_` dùng trường `g` = x đích (0x16bda0c, 0x16be470), nổ ở `g ∓ 10` (0x16bda64, 0x16be4c8) | **ĐÚNG** |
| thấp | 1004/1005/4005: hai vụ nổ cùng hàng dùng chung y, độ lệch luôn dương, lặp lại theo x | `SkillEffect.Bursts` (`:188–195`), RNG gieo theo mã + x | mỗi vụ nổ gọi `a()I` riêng, `% 5` và `% 10` trên số có dấu (0x16bdbb0, 0x16bdd50, 0x16be614, 0x16be7b4) | **ĐÚNG** |
| vừa | 2004: đầu lâu (giảm) không bao giờ hiện | `SkillScriptSpec.Open.ShockSkullWithoutState = false` | có nhánh điều kiện 0x148c248 → thêm biểu tượng 0x148c638 | **ĐÚNG** (đã nằm trong "Còn mở" của `battle-skills.md`; điều kiện chưa rõ) |
| vừa | 2004: đuôi tia sét vẽ như tấm, không dựng mảnh | `SkillFxSpec.Open.ShockBoltAsSheet = true` | `sqoa.a5` bước 2 dựng mảnh bằng `a7` (0x16e52cc), `a8` (0x16ea970) | **ĐÚNG** (đã nằm trong "Còn mở") |

Giải được: `SkillFxSpec.Open.ChainSparksFirst = true` là đúng: `sqny.a_4` vẽ hết tia lửa (vòng 0x16d4710–0x16d4750) rồi mới vẽ các
đoạn sét (0x16d4920). Khớp: biểu tượng `sqop` tấm 9216, động tác 3 khi giảm, chờ 8 (`sqop.java:41–55`); 1004 sáu vụ nổ
(`sqnt.java:32`); 1008 trừ cả bề rộng (0x16ca21c).

## 6. Túi, cài đặt và chat trong trận; túi/bảng vật phẩm trên bản đồ

| Mức | Khác gì | Remake | Binary | Kết luận |
|---|---|---|---|---|
| cao | Túi trong trận không cuộn: nhiều món thì hàng dưới bị cắt | `BagDialog.cs:30–31` (`RectMask2D`, không `ScrollRect`) | `com.g.e.sqm.a` (0x284f5bc) dựng ScrollPane (0x2853d10), `setScrollingDisabled(true, false)` (0x2853ea8–0x2853eb4) | **ĐÚNG** (`battle-ui.md:35` cũng ghi cuộn dọc) |
| vừa | Thiếu ô "Rung máy khi chí mạng" | `BattleSettingsPanel.Build` không có | `sqeu.java:58`: thêm CheckBox khi `sqo.d()`; `sqo.d` (0x25b4904) = `Gdx.app.getType() == Android || == iOS` | **ĐÚNG**; giải được mục mở `battle-ui.md:156`: trên điện thoại ô này **luôn** hiện |
| vừa | Thanh "Chữ thông báo" không lưu, không có tác dụng, mở lại về 100 | `BattleSettingsPanel.cs:16`, `:75` (`_notice` cục bộ) | `sqah.java:59` đọc `sqlr.g(z)`; khoá `match_text_land`/`match_text_port` (`sqlr.java:9–13`) | **ĐÚNG** |
| thấp | Ô nhập chat không được focus khi mở | `ChatDialog.cs:38` | `sqbq.a1` gọi `Stage.setKeyboardFocus(ô nhập)` ở 0x29bf858 (và `setScrollFocus` 0x29bfb40) | **ĐÚNG** |
| vừa | Bảng vật phẩm thiếu dòng bộ đồ | `ItemInfoWindow.cs:74–85` đi thẳng từ chỉ số sang mô tả | `com.g.a.sqe.a4` (0x26d997c): `sqe.b(món)` (0x26f1f70) trả danh sách, vẽ từng dòng (0x26f2bcc, 0x26f2d38) trước mô tả (0x26f30d4); `inventory.md:120` bước 8 | **ĐÚNG** |

| vừa | Thanh trượt trong Cài đặt trận không kéo hay chạm vào rãnh được, chỉ có nút − / + | `BattleSettingsPanel.cs:106–107` chỉ gắn `Click` cho hai nút | `com.g.t.sqeu.java:80` gắn `sqev`; `sqev.touchDown` gọi `sqeu.a(sqeu, float)` ở 0x38acfbc, `touchDragged` ở 0x38adc80 | **ĐÚNG** |
| vừa | Bảng chi tiết vật phẩm (Bản thân) không cuộn | `ItemInfoWindow.cs:37`, các dòng thêm ở `:61–86` vào khung cố định | `com.g.e.sqcl.java:85–91`: `ScrollPane`, chỉ cuộn dọc, cao `k − 110` (= 270); `sqcl.a` đặt nội dung vào ở 0x2a36140 | **ĐÚNG**: món nhiều dòng bị tràn |
| vừa | Gửi chat trong trận không hiện bóng chữ trên nhân vật mình | `BattleScreen.cs:124` chỉ gọi `_source.Say` | `sqmx.a(String)` (0x13cacbc): `sqnh.k(String)` (0x13cb604) rồi `S.a(String, int)` (bóng chữ `sqch`, 0x13cb71c) | **ĐÚNG** |
| thấp | Bề rộng hộp chat không co theo màn hẹp | `ChatDialog.cs:20` luôn 600 | `sqau.a(float)` (0x2900e04): `min(600, W − 60)` (−60 = 0xC2700000 ở 0x2900f7c, 600 ở 0x2900f98), rồi `max(100, …)` (0x2901098) | **ĐÚNG**; stage 1068 rộng thì vẫn 600, chỉ lệch khi stage < 660 |
| thấp | Phí đập trứng với loại tiền âm | `ItemSlotRules.OpenCheck` (`ItemSlotRules.cs:79`) chỉ coi `currency > 1` là miễn | `com.mh.i.sqa.a`: `cmp w23, 2; b.hs` (0x1c42e34–0x1c42e38), so không dấu nên số âm cũng miễn | **ĐÚNG** (chỉ khi server gửi dữ liệu lạ) |

Lượt 2 của Codex cho vùng này dừng giữa chừng vì model hết chỗ (`Selected model is at capacity`); lượt chạy lại cho năm dòng cuối.

Giải được: bề rộng hộp chat = `max(100, min(600, W − 60))` (phần bề rộng của mục mở `battle-ui.md:157`); thanh trượt nhận cả chạm
và kéo.

## Còn mở / chưa kiểm được

- **Chém:** (tick chạm đất: đã giải, đệm 6 tick, xem bảng Đã sửa); cờ lặp `sqdv.e` của động tác 2 cánh
  (8 tick so với 9 tick chém); quầng vũ khí trong trận có đủ cấp/hệ không (`sqcc` truyền vào `sqci` của `sqll.c6`); nhịp từng tick
  của cú chém so với video (video 13 khung/s không đủ); không có video chém trong trận để so điểm ảnh, chỉ so với mã.
- **Bản đồ:** nguồn hai đối số của `sqpm.a` ở 0xf31a38; chỗ đứng, bất tử/hồi chiêu và trạng thái quái sau khi về từ trận (gói trả
  về của `sqnh.a(String, int)`).
- **VS:** thứ tự cập nhật `sqdm.h` trong tick hiện hộp; vị trí vẽ tia `sqeo` (0xbca16c); có hiệu ứng chuyển cảnh hay không
  (0xeabd64, 0xeb0e38); `sqcc.V` là gì.
- **Trận:** nghĩa `sqmb.g` (mốc 15 s), `sqmb.q` và `sqcc.U` (cờ hiện số); công thức giới hạn cỡ nhân vật `o.sqo.a(IIIIIIZZ)F`; nhánh
  động tác 2 của lửa giận (0xb63318).
- **Kỹ năng:** điều kiện đầu lâu 2004 (`sqjr.a(t, 0).i()`); hình học tia sét 2004; hình của `sqll.c(side, 10)` (4003).
- **Túi/vật phẩm:** bộ lọc món của túi trong trận; lề trong của túi; nền và vị trí dọc của hộp chat.
- Trình giả lập unicorn (`jni/emu/emu.py`) báo lệnh không hợp lệ khi Codex chạy trong sandbox; không dùng kết quả giả lập cũ làm bằng
  chứng.

Kết quả thô của Codex nằm ngoài repo (scratchpad của phiên).
