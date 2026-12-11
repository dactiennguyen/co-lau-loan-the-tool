# Checklist 06: hình trang bị (vũ khí khi chém, cánh, hào quang, cường hoá, ô vật phẩm, bảng vật phẩm)

Ngày 30/11. So bản Unity (`games/`, cây làm việc hiện tại) với game 1.1.2 (`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx).
Không sửa mã. Không dùng điện thoại, không Frida.

Cách đọc lần này:
- **giả lập**: chạy thẳng hàm native của game trong bộ giả lập JNI (`.claude/skills/mock-ui/scripts/jni/emu/`), đối tượng Java giả,
  ghi mọi lệnh JNI. Thêm một lớp nhỏ để giả lập ghi được `native_jvm::utils::bastore` (mảng byte/boolean trong clinit). Kịch bản
  tạm ở scratchpad của phiên (`emu/sqlpf.py`, `sqebb.py`, `ci_a.py`, `fx.py`, `meta3.py`, `sqh.py`, `star.py`, `emux.py`).
- **trace**: `jni/trace.sh` (chuỗi lệnh JNI của một hàm, tên trường, tên hàm, chuỗi).
- **r2**: đọc hợp ngữ ở địa chỉ ghi trong bảng.
- **jadx**: mã Java còn lại.

Phạm vi: không làm lại đi lại/nhịp chém trên bản đồ (01-map) và hoạt ảnh trận (04-fighters-skills). Những dòng chạm vào hai phần đó chỉ
ghi phần hình trang bị.

Cột "Khớp?": ✅ khớp, có địa chỉ native và bằng chứng; ❌ lệch, đã kiểm; ❓ chưa đủ bằng chứng.

## 1. Chém với các loại vũ khí trên bản đồ

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 1 | Tấm vũ khí lấy từ đâu | `Core/Art/CharacterLook.cs:34`: `Weapon >= 1 ? Weapon : 89900`; `Weapon` = `CharacterRecord.weapon` | `sqbr.c(sqcc)` đọc `sqcc.an` (`trangBị[2]`), trống thì `.meta` 89999 (kiếm gỗ 89900) | đọc `an` 0x87edfc, 0x87f108; `mov w8, 0x5f8f` (+0x10000 = 89999) 0x87f278 | trace + r2 | ✅ |
| 2 | Áo mặc định theo giới (khung chém chung với áo) | `CharacterLook.cs:41`: 79900 nữ / 79800 nam | 79899, `cmp w8, 1` rồi +100 khi nữ | 0x87d75c…0x87d768 | r2 | ✅ |
| 3 | Khung vũ khí khi chém, theo loại vũ khí | `CharacterRig` chạy động tác 2 của tấm vũ khí, không phân loại vũ khí | Không có nhánh theo loại vũ khí. Lệnh vẽ lớp `sqci.a11` chỉ đọc `G, H, I, M, N, O, c, d, e, g, h, i, j, k, x, y` (khung, dx, dy, tấm, bản ghi), không đọc loại món. Cả 35 tấm vũ khí (80000…89900, 400000…401100) là `.meta` v3 với số bước 2, 6, **4**, 2, 3, 4, 3, 1, 1, 1: động tác 2 có 4 bước | `sqci.a11` 0x95b030 | trace + giả lập (bộ đọc `sqbm.a(byte[])` 0x814390) | ✅ |
| 4 | Nam và nữ khi chém | cùng bảng, cùng tấm vũ khí; chỉ áo mặc định đổi | không có nhánh giới tính trong lệnh vẽ lớp (danh sách trường ở dòng 3) | 0x95b030 | trace | ✅ |
| 5 | Thứ tự bước và thời gian giữ khi chém | `Core/Art/MotionSpec.cs:9` `{0,0,1,1,2,2,3,3,3}` | `sqci.b` = `{0,0,1,1,2,2,3,3,3}` × 2 hàng | clinit `sqci` 0x96add8 | giả lập | ✅ |
| 6 | Lệch trái/phải của khung (neo) | `MapViewSpec.Anchor` (89,142) trái / (97,142) phải, lật cả gốc rig | tài liệu ghi `am` −4 / +2 (`sqlp.a_` 0x123950c), lần này không đọc lại | 0x123950c | — | ✅ (03/12) |
| 7 | Hiệu ứng vũ khí bám khung vũ khí đang vẽ, lật theo hướng | `Runtime/UI/Common/CharacterRig.cs:251-267` `PlaceFx(frame, dx, dy, w, h, t, FacingRight)` | `sqci.a11` đọc `O` (mã `.meta` vũ khí), `N` (bản ghi), `c/d/e` (khung, dx, dy) rồi gọi `af.sqg`; cùng gốc, cùng lật | 0x95b030 | trace | ✅ |

## 2. Cánh và hào quang

### Trên bản đồ

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 8 | Cánh của mình lấy từ đồ đang mặc | `CharacterRig.cs:136` `Wing = c.wing`; không chỗ nào đặt `c.wing` từ đồ mặc (`Dev/MockWorld.cs:151-160` `Dress` chỉ đặt mũ, áo, vũ khí; `wing` chỉ có ở `Editor/UiMock.World.cs:83`, `Dev/MockPlayers.cs:38`). Mặc Cánh Tiên vào ô cánh không hiện cánh | `sqew.a(sqcc)` gọi `sqcc.b()`: duyệt `sqcc.J`, món đầu tiên có loại `sqr.d == 4` thì đặt `sqcc.ak = true`, rồi `new sqew(sqr.f)` (`graphic` 130000 / 130100) | `sqew.a8` 0xbf40d0 (gọi `b()` 0xbf428c, `<init>(I)` 0xbf4970); `sqcc.b3` 0x8ccd50, `cmp w8, 4` 0x8cdd28, `SetBooleanField ak` 0x8cde70 | trace + r2 | ❌ |
| 9 | Cánh người khác | `MapPlayers.cs:31` `look.wing` | `sqew.f(sqcc.ao)` (`trangBị[4]`), 0 thì không có | trận: `sqll.c6` 0x11b3768; bản đồ: `sqlp.b` 0x1228778 (tài liệu) | trace | ✅ |
| 10 | Hào quang: ô nào, kiểu nào | `Core/Art/DecorSpec.cs:18-25`: `trangBị[5]`, kiểu 1→{1}, 2→{2}, 3→{3}, 4→{3,2}, `.fx` 9109 + phần | `sql.a(ap)` gắn cho cả 6 `sqci` của nhân vật bản đồ; hàm dựng Java: 1 → `e=f(1)`, 2 → `f=f(2)`, 3 → `g=f(3)`, 4 → `g=f(3)`, `f=f(2)` | `sql.a(I)` 0x1220e60, `a(Lsql;)` 0x1221b80…0x1225064; `sql.java:50-67` | trace + jadx | ✅ |
| 11 | `.fx` cánh 130099 | `FxSheet`/`FxCounter` đọc giữ ô = byte cao của `Extra` | bộ đọc của game: động tác 0 giữ 8, bảng `[0,1]`, lặp; 1 giữ 8 `[0,1]`; 2 giữ **2** `[0,1,1,0]`; khung chung 168 × 162 | `sqdu.a(byte[])` 0xaff9f4 | giả lập | ✅ |
| 12 | `.fx` hào quang 9110 | `FxSheet` | 15 bước, bảng 0…14, giữ 2, lặp, 136 × 150 | 0xaff9f4 | giả lập | ✅ |
| 13 | Động tác cánh theo trạng thái (đứng, chạy, nhảy, rơi, thang, chém) | `DecorSpec.cs:9` `ActionByMotion = {0,1,2}` theo động tác `.meta`; nhảy (3), rơi (4), thang (5) ẩn | `sqlp.f(n)` luôn `sqew.b_(0)`, rồi `b_(1)` khi n = 1 (chạy), `b_(2)` khi n = 4 (chém); n = 0, 2, 3, 5…9 chỉ `b_(0)`. `sqlp.a(sqcc)` chỉ gắn `sqew` vào `e` (đứng), `U` (chạy), `f` (chém); `V`, `h`, `g` (nhảy, rơi, thang) không có cánh | `sqlp.f19` 0x124b1e0; gắn cánh 0x1221fe0, 0x1222c34, 0x122387c | giả lập + trace | ✅ |
| 14 | Cánh có chạy lại từ đầu khi đổi trạng thái | `Runtime/UI/Common/RigDecor.cs:82-83`: mỗi lần `Play` đổi động tác thân là `Clock.Set` + `Restart()`, kể cả khi động tác cánh không đổi (đứng → nhảy → đứng) | `sqfa.b_(m)` chỉ đặt `o = 0` khi `m` khác động tác đang chạy; cùng động tác thì giữ `o`. Đứng → nhảy → đứng: cánh giữ bước cũ (lúc nhảy `V` không có cánh nên `sqew` không được tick) | `sqfa.b_28` 0xc307d0 (giả lập: l=0,m=0 giữ o=1; l=0,m=1 đặt o=0) | giả lập | ❌ |
| 15 | Bay khi đeo cánh | `Core/Map/PlatformBody.Fly.cs:11` `Flies = c.wing != 0` | `sqlp.f` chép `sqcc.ak` vào `sqlp.t`; `sqcf.a1` đọc `sqlp.t` ở 10 chỗ (luật bay) | `SET t` trong `sqlp.f` (giả lập), `sqcf.a1` 0x8da148 (0x8dd94c, 0x8ea6fc, …) | giả lập + trace | ✅ điều kiện (03/12; luật bay thuộc 01-map) |
| 16 | Lật và thứ tự vẽ cánh, thân, hào quang | `RigDecor.cs:47` cánh `SetSiblingIndex(0)` (sau thân), lật theo gốc rig; `RigDecor.cs:63,93-103` hào quang cuối, lật hai lần nên không lật, x = `floor(3·(phải ? 3 : 13)/2)`, y = 162/2/3 = 27 | `sqci.a_`: `w.e(h)` → `w.a_(x, y)` → `this.b(x, y)` (5 lớp, có hiệu ứng vũ khí) → `v.a_(x + sqjp.a(h == 2 ? 3 : 13), y + 27)`; không gọi `e()` cho hào quang | `sqci.a_6` 0x951314 | giả lập | ✅ |
| 17 | `sqjp.a(n)` = `floor(3n/2)` chỉ khi `sqjp.a()` đúng | `Core/Art/DecorLayout.cs:8` luôn `floor(3n/2)` | điều kiện `sqjp.a()` (`sqfe.n`, `sqk.b(sqk.b())`) chưa đọc lại | 0x101feb4 (tài liệu) | — | ✅ (03/12; bậc 0, 3 xem BD10) |
| 73 | Ô mặc cánh, cùng lúc với thú | game-server `EquipSlot::Wing` (ô 7), thú ô 6; client `ItemSpec.EquipSlots[4] = 6`, `RemoteWorldSource.FallbackKind[7] = 6` | ô = `loại` của món: `sqp.a(sqcc, int)` trả `J[loại]`; ô Cánh của Bản thân giữ loại 4, ô Thú loại 5 | 0x30a067c (so 0x30a0bd8, `GetObjectArrayElement` 0x30a0dcc); clinit `sqp` 0x30a4538 | trace | ✅ |
| 74 | Hào quang của mình và người khác | server `items::aura` (món thứ 4 đạt +8/+12/+14/+16), CharacterInfo `u8 hào quang` → `RemoteWorldSource.Apply` `c.aura`; người khác qua khối đồ | client chỉ đọc `ap` từ gói, không tự tính: `sqpv.a12` ghi `ap` (của mình), `sqcc.b()` chỉ đặt `ak`; luật trong Cẩm nang | 0x187e12c, 0x18f0eb4, 0x8ccd50; `cam-nang.json` | trace + Cẩm nang | ✅ (❓ món nào tính) |
| 75 | Ẩn Nón: gói và nơi lưu | `SelfWindow` → `IWorldDataSource.HideHat` → `c2s/25 HideHat u8` (project), server lưu `characters.hide_hat`, trả CharacterInfo, PlayerLook cho cả khu | `sqr.touchUp` → `sqnh.b(Z)`: `new sqm(7)`, `b(0)`, `b(ẩn)` = `c2s/7`; ô lấy `sqin.f.ae` (`setChecked`), `ae` đọc từ gói | 0x30856a8, 0x16460a4 (`<init>(7)` 0x16463bc), 0x308d9b0, `sqpv.a12` 0x187a0f8 | trace | ✅ (❓ gói trả lời) |

### Trong trận

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 18 | Hình nào trong trận có cánh | `Runtime/UI/Screens/Battle/FighterView.cs:57-59` một `CharacterRig`; `RigDecor` chỉ hiện cánh ở động tác `.meta` 0, 1, 2, nên trúng đòn (7), thua (8), niệm chú (6), về (9) **mất cánh** | `sqll.c6` gắn `sqew.f(ao)` và `sql.a(ap)` cho cả 6 `sqci` (`sqbr.a/b/c/e/d/f`) và `sqnm` (niệm chú) | 0x11b3768, 0x11b41b0, 0x11b4bec, 0x11b5624, 0x11b632c, 0x11b6d60, 0x11b7794, 0x11b8620 | trace | ❌ |
| 19 | Động tác cánh theo trạng thái trận | theo động tác `.meta`: vung (động tác 1) → cánh 1, lao (2) → cánh 2, về (9), trúng (7), thua (8), niệm (6) → ẩn | `sqeb.b(n)` luôn `b_(0)` rồi: n = 1 (vung) → **`b_(2)`**; n = 2 (lao), 5 (về), 9 → **`b_(1)`**; n = 0, 3 (trúng), 4 (thua), 6 (niệm), 7 (né), 8 → động tác 0 | `sqeb.b7` 0xb499a4 | giả lập | ❌ |
| 20 | Cánh có chạy lại khi khung thân đổi | `FighterView.cs:166` `_rig.Pose(motion, step)` mỗi khung; `CharacterRig.cs:183-199` `Pose` tạo bảng mới cho mỗi bước nên `Play` → `RigDecor.Motion` → `Restart()` **mỗi lần đổi bước thân** | game chỉ gọi `sqew.b_(m)` trong `sqeb.b(n)` (đổi trạng thái); mỗi tick chỉ `G.a_()` → `sqci.b_()` → `sqew.b_()` tick tiếp | 0xb499a4; `sqci.b_5` 0x950798 | giả lập + trace | ❌ |

### Hộp VS, chân dung HUD, Bản thân

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 21 | Hộp VS đánh quái: có vẽ cánh không | `Runtime/UI/Screens/Battle/VsDialogView.cs:81` `rig.Show(player)`: có cánh (nếu `wing`), có hào quang, có hiệu ứng vũ khí | hộp dùng bản sao `sqlp.e.g()`; `sqci.g()` chép `x` (lớp), `v` (hào quang), `M` (màu), `N` (bản ghi, nên có hiệu ứng vũ khí), `O`, `m`; **không đọc `w`** nên bản sao không có cánh | `sqci.g15` 0x966434 (`v` 0x968018…0x9683bc, `N` 0x968be0) | trace | ❌ |
| 22 | Hộp VS người với người | cùng `Hero(...)` | chưa đọc chỗ dựng bản sao cho PvP | — | — | ✅ luật (03/12; remake chưa có PvP) |
| 23 | Chân dung HUD: lớp nào | `Runtime/UI/Screens/World/Hud/HudInfo.cs:87-94`: 4 lớp, bỏ cánh, bỏ hào quang, tắt hiệu ứng vũ khí | `sqci.a(sql, x, y)` gọi lệnh vẽ lớp với số lớp **4**, không lật; hiệu ứng vũ khí chỉ khi số lớp ≥ 5; đường này không đọc `w`, `v` | `sqci.a8` 0x959d60, lời gọi 0x95a88c (`x6=0`, `x7=4`); `cmp w21, 5` 0x95b578 | trace + r2 | ✅ |
| 24 | Chân dung Bản thân: lớp nào | `Runtime/UI/Screens/World/Hud/Windows/SelfWindow.cs:32-36` `rig.Show(c)`: 5 lớp, hiệu ứng vũ khí, hào quang, cánh (nếu `wing`); **không có bóng** | `sqca.a5` dựng `sqci` (`sqbr.a(sqcc, false)`), gắn `sql.a(ap)` và `sqew.a(sqcc)`; `com.g.e.sqci.run` vẽ **bóng `com.mh.sqcg.a(sql, sqci, x, y)`** rồi `sqci.a_` (cánh → 5 lớp → hào quang) | `sqca.a5` 0x29fd09c, 0x29fd9b4, 0x29fdf08; `com.g.e.sqci.run` 0x29dc514 (bóng), 0x29dcecc (`a_`) | trace | ✅ 11/12 (`CharacterRig.AddFootShadow`, chỗ đặt: [hud-windows.md](../hud-windows.md#bóng-dưới-chân-trong-hồ-sơ)) |
| 25 | Hướng nhân vật ở Bản thân | `SelfWindow.cs:35` `FacingRight = true` | `sqbr.a(sqcc, false)`: nghĩa cờ Z chưa đọc | 0x29fd09c | — | ✅ (03/12) |
| 76 | Hình thân khi đeo cánh (đứng / bay) | `Core/Art/WingPose.cs` + `CharacterRig` theo `CharacterLook.Winged`: đứng → động tác 3 bước {1}; chạy/bay → giữ bước {0}; VS `WingSpec.CopySteps` | `sqbr.a18` có `ak`: `G` 3, bảng `sqhq.g` `{{0,0,0},{1}}` hàng 1; `b19` hàng 1 = `{0}`; `c20…f23` hàng 1 = hàng 0 | 0x842b10, 0x846948, clinit `sqhq` 0xe22e4c | giả lập `fighters.py` từng bộ dựng, `ak` 0/1 | ✅ (09/12; sửa ghi sai 07/12 "chân chạy") |

## 3. Cường hoá vũ khí +0…+16 (bản đồ và trận)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 26 | Bậc ô theo cấp (`q.sqe.d`) | `Core/Art/WeaponFxSpec.cs:6`, `SlotFxSpec.cs:11` | 0, 1,1,1,1, 2,2,2,2, 3,3,3,3, 4,4, 5,5 | clinit `q.sqe` 0x1d4c700 | giả lập | ✅ |
| 27 | Bậc hiệu ứng vũ khí = max(0, d[cấp] − 1) | `Core/Art/WeaponFx.cs:11` | `af.sqh.a(I)`: `subs w20, w20, 1; b.lt` → 0 | 0x235a4a0, 0x235a638 | r2 | ✅ |
| 28 | Màu quầng theo bậc | `WeaponFxSpec.cs:11` 0, 46B0FF, C864FF, FFB028, FF562E | `af.sqh.b` = 0, 4632831, 13133055, 16756776, 16733742 (cùng 5 màu); `af.sqh.d9` trả đúng các số đó | clinit `af.sqh` 0x235dd80; 0x235b538 | giả lập | ✅ |
| 29 | Độ đục quầng theo bậc | `WeaponFxSpec.cs:12` 0; 0,7; 0,8; 0,9; 1 | `af.sqh.c` = 0; 0,7; 0,8; 0,9; 1 | 0x235dd80 | giả lập | ✅ |
| 30 | Bậc có nhịp (quầng thở) | `WeaponFxSpec.cs:15`, `SlotFxSpec.cs:34` F,F,F,F,T,T | `q.sqe.l` = F,F,F,F,T,T | 0x1d4c700 | giả lập | ✅ |
| 31 | Bảng nhịp 48 bước của quầng **vũ khí** | `WeaponFxSpec.cs:16-22` làm tròn 3 số: 0,87; 0,889; …; 0,83 | `q.sqe.m` = 0,85; 0,8696; 0,8888; 0,9074; …; 0,8304 (bảng ô vật phẩm `SlotFxSpec.GlowPulse` đã đúng) | 0x1d4c700 | giả lập | ❌ |
| 32 | Khung vòng hệ | `CharacterRig.cs:230,255` `(int)(t · 12) mod 12` | `af.sqh.a(long t)` = `(t · 480 / 1000) mod 12`: t = 3 → 1, 24 → 11, 25 → 0 | 0x235ae68 | giả lập | ✅ |
| 33 | Đồng hồ của vòng, nhịp, sao: tick game hay giờ thật | `GameClock.UnscaledTimeAsDouble` (giây thật); sao `WeaponFx.StarTime` | `sqfr.c` (tick 40 ms theo Frida cũ: +163 trong 6,48 s, +2 mỗi khung khi chậm); chưa tìm ra chỗ tăng `sqfr.c` | — | — | ❌ → đã sửa (03/12) |
| 34 | Sao +16: cỡ, pha, giờ | `WeaponStarSpec` (`SizeFloor` 0,35, `SizeGain` 0,65, `TickSeconds` 0,04) | `af.sqh.a8(46, 1, 0)` = 16,1, `(46, 1, 1)` = 46; `a6(T=0,1; 0; 2,4; 0,5)` = 0,2, `T=1` → −1; `b5(25)` = 1,0 s | 0x235b488, 0x235afe4, 0x235af28 | giả lập | ✅ |
| 35 | Mã hệ trong mã hiệu ứng | `WeaponFx.cs:13` 1→0, 2→1, 4→2, khác −1 | `af.sqh.b2`: 0→−1, 1→0, 2→1, 3→−1, 4→2, 5→−1 | 0x235a750 | giả lập | ✅ |
| 36 | Mặc định "hiệu ứng vũ khí người khác" | `Runtime/UI/Screens/World/Hud/HudPrefs.cs:48-52` mặc định `"1"` = bật | `sqlr.l()` = `h(i("weapon_fx_others"))`; `h(s)` = `!"off".equals(s)` nên chưa lưu = **bật** | `sqlr.l39` 0x12a886c; `h55` 0x12afadc (`equals` 0x12afc94, `mov w20, 1` 0x12afdbc) | trace + r2 | ✅ |
| 37 | Cài đặt áp dụng cho ai | chỉ `MapPlayers.cs:37` (người khác); nhân vật mình luôn bật | `af.sqi.a(sqcc)`: mình (`sqcc.U` hay tên trùng `sqin.f`) lấy cấp/hệ từ đồ đang cầm, không hỏi cài đặt; người khác gọi `sqlr.l()`, sai thì trả 0 | `af.sqi.a1` 0x235f1b0; `l()` 0x2360f4c, nhánh 0x2360f70 | trace + r2 | ✅ |
| 38 | Bật/tắt khi người khác đã đứng trên bản đồ | `MapPlayers.cs:37` đọc `HudPrefs.OtherWeaponFx` một lần khi dựng `PlayerView`; `HudPrefs.Changed` không ai nghe (`HudPrefs.cs:78-79`), nên người đang có mặt giữ trạng thái cũ tới khi rời và vào lại | mỗi lần vẽ, `sqci.a11` gọi `af.sqi.a(N)` và hàm này gọi `sqlr.l()`: đổi cài đặt có tác dụng ngay khung sau với mọi người đang hiện | 0x95fccc (tài liệu), 0x2360f4c | trace | ❌ |
| 39 | Hiệu ứng vũ khí đối thủ người trong trận | `FighterView.cs:59` `Show(look, options)` luôn bật | `sqll` dựng `sqci` từ `sqcc` của người đánh, cùng `af.sqi.a` (người khác thì theo cài đặt); remake chưa có PvP | 0x11b2afc | trace | ✅ luật (03/12; remake chưa có PvP) |

## 4. Viền ô vật phẩm theo cấp cường hoá

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 40 | Bậc viền, số sao chổi theo cấp | `SlotFxSpec.cs:11-12` | `q.sqe.d`; `q.sqe.e` = 0, 1,2,3,4, 1,2,3,4, 1,2,3,4, 3,4, 3,4 | 0x1d4c700 | giả lập | ✅ |
| 41 | Ảnh quầng, khung theo bậc | `HudItemInfoSpec.Fx.Glow/Frame` + bậc | `q.sqe.f` = `slotfx_glow_t1…t5`, `q.sqe.g` = `slotfx_frame_t1…t5` | 0x1d4c700 | giả lập | ✅ |
| 42 | Màu sao chổi, màu tia | `SlotFxSpec.cs:14-32` | `q.sqe.j`, `q.sqe.k` đúng từng số (vd. bậc 2 sao chổi 0,8078; 0,949; 1; 0,9) | 0x1d4c700 | giả lập | ✅ |
| 43 | Nhịp quầng, độ đục tia, đường tia x/y (48 bước) | `SlotFxSpec.cs:36-69` | `q.sqe.m`, `n`, `o`, `p` đúng từng số | 0x1d4c700 | giả lập | ✅ |
| 44 | Pha theo uid, không có uid thì theo đối tượng | `Core/Art/SlotFx.cs:46-47` | ô gọi `sqd.a(String, Object)` (uid, món) rồi `sqd.a(Batch, F, F, I, I)` | 0x1e95364, 0x1e95474 | trace | ✅ |
| 45 | Thứ tự trong ô: icon → viền → tim vỡ/ổ khoá → "+N" → số lượng | `Runtime/UI/Screens/World/Hud/HudChrome.cs` cùng thứ tự | `sqf.a11`: icon 0x1e94cf0 → viền 0x1e95474 → tim vỡ `aL` / khoá `sqh.h` (0x1e9615c…0x1e9724c) → `GOLD` 0x1e97d60 → `WHITE` 0x1e9902c | `sqf.a` 0x1e94760 | trace | ✅ |
| 46 | Túi Bản thân | `SelfWindow.cs:139-160`: `slot_empty` dưới mọi ô mở, `slot_locked` ô ≥ n, hàng = n / cột + 1 (`ItemSlotRules.cs:21`) | `sqck.a11`: `aN` (`slot_locked`) khi chỉ số ≥ size, không thì `aM` (`slot_empty`) rồi `sqf.a`; hàng = `n / cột` + 1 | 0x3786a40, 0x3787034; `sdiv` 0x378106c, `add w9, w9, 1` 0x3781074 | trace + r2 | ✅ |
| 47 | Ô đang mặc ở Bản thân | `SelfWindow.cs:124-135`: trống → ảnh chờ; có đồ → `slot_empty` rồi `ItemSlot` | `sqp.draw`: `aM` rồi `sqf.a` | 0x3098670, 0x3098828 | trace | ✅ |
| 48 | Túi trong trận | `Runtime/UI/Screens/Battle/BagDialog.cs:69-70`: `slot_empty` rồi `ItemSlot(new ItemStack { ItemId, Quantity })`: không cấp cường hoá, không khoá, không uid | ô vẽ bằng cùng `sqf.a` (viền, khoá, "+N" theo bản ghi); món lấy từ `sqcc.K` trong `s2c/22` | `sqco.draw` 0x37a3274 (tài liệu) | — | ❌ (03/12, chưa sửa: cần giao thức) |
| 49 | Ô hàng Chợ trời (Mua, Đang bán) | `HudChrome.cs` `ItemCell`: `slot_empty`, icon, viền, "+N", số lượng trắng | `sqq.a4`: `setColor` theo `sqq.b(sqq)` trước icon, icon, viền, khoá khi `sqq.g`, "+N" `GOLD`, rồi một chuỗi `sqq.c(sqq)` có `RED`/`WHITE` | `sqq.a4` 0x1ee2f54 (0x1ee31a4, 0x1ee4e78, 0x1ee52b8, 0x1ee583c, 0x1ee7124) | trace | ❌ (sửa sau bước 3) |
| 50 | Quà trong thư: nền ô | `Runtime/UI/Screens/World/Hud/Windows/MailWindow.cs:86` `ItemSlot` thẳng, **không có `slot_empty`** dưới | `sqdc.draw`: mỗi quà `slot_empty` (`aM`, 48) rồi `sqf.a` | `sqdc.draw5` 0x37e41ac, 0x37e7a30, 0x37e7ba4 | trace | ❌ |
| 51 | Quà trong thư: số quà tối đa | `HudMailSpec.cs:49` `MaxGifts = 6` (`MailWindow.cs:82`) | vòng lặp tới hết `Array.size`, không có giới hạn; bước 50 (`add w28, w28, 0x32`) | 0x37e6ebc, 0x37e7c08 | trace + r2 | ❌ |
| 52 | Quà thư đã nhận vẽ mờ | `HudMailSpec.cs:51` `ClaimedAlpha = 0.4` | `0x3ee66666` = **0,45** khi `sqdc.d(sqcw)` đúng, không thì 1 | 0x37e64f0…0x37e64fc, 0x37e671c | r2 | ❌ |
| 53 | Thư không có quà | `MailWindow.cs:35` "(Không có vật phẩm)" | chuỗi `"(Không có vật phẩm)"` vẽ khi mảng rỗng | 0x37e5fe0 | trace | ✅ |

## 5. Giao diện vật phẩm

### Bảng chi tiết vật phẩm (`com.g.a.sqe.a4`)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 54 | Thứ tự trong vùng cuộn | `ItemInfoWindow.cs:42-87`: khung ô → ô vật phẩm → biểu tượng hệ → tên → vạch → Phẩm chất → Yêu cầu cấp → Độ bền → chỉ số → mô tả → giới tính → sửa | `slot_empty` 0x26d9c28 → `sqf.a` 0x26d9ecc → biểu tượng hệ 0x26daaa8 → tên 0x26dc838 → vạch 0x26ddc4c → phẩm chất 0x26de998 → cấp 0x26e0bd0 → độ bền 0x26e27f8 → chỉ số 0x26e3d4c → bộ đồ 0x26e580c → mô tả 0x26e6c34 → giới tính 0x26e862c → sửa 0x26ea924 | `sqe.a4` 0x26d997c | trace | ❌ (sửa sau bước 3) |
| 55 | Màu tên theo phẩm chất, " +N" | `ItemInfoWindow.cs:52-54` | `sqm.b(sqr, E)` rồi `setColor`; tên + `" +"` + `q` | 0x26daf90, 0x26db0b0, 0x26dc168 | trace | ✅ |
| 56 | Biểu tượng hệ: khi nào, hệ nào | `ItemInfoWindow.cs:45-50`: chỉ `it.Element > 0`, lấy hệ của **món** | vẽ khi `sqf.a() >= 1` (`cmp w25, 1; b.lt`); `sqf.a()` = `sqf.w` nếu ≥ 1, **không thì `sqr.h` (hệ của mẫu món)** | 0x26da220; `sqf.a6` 0x1e8cef4 (`cmp w8, 1` 0x1e8d204, `sqr.h` 0x1e8d680) | trace + r2 | ❌ |
| 57 | Ô hình của biểu tượng hệ | `ItemSlotRules.ElementCell` = hệ >> `ItemSpec.ElementCellShift` (1): 1→ô 0, 2→ô 1, 4→ô 2 | `sqds.a(Batch, hệ, x, y)`: `cmp w23, 0; cinc w23, w23, lt` (−1 → 0), rồi `asr w5, w23, 1` (0xaf31d4) chọn 1 trong 4 ô | `sqds.a23` 0xaf2f04, 0xaf30f4 | r2 | ✅ (03/12) |
| 58 | Màu dòng: cấp, độ bền, chỉ số, mô tả, giới tính, sửa | `HudChrome.cs,36`: đỏ/đen, đỏ khi < 30 %, `Color.blue`, đen, đỏ, đỏ | cấp `RED`/`BLACK`; độ bền `RED`/`BLACK` theo r·100/l; chỉ số `BLUE` (mọi dòng, một lệnh `setColor` trước vòng); mô tả `BLACK`; giới tính `RED`; "Cần N búa để sửa chữa" / "Không thể sửa chữa" | 0x26df744/0x26dfba8, 0x26e1bb4/0x26e2018, 0x26e3d4c, 0x26e6c34, 0x26e862c, 0x26ea924 | trace | ✅ |
| 59 | Dòng giới tính | `ItemInfoWindow.cs:85`: chỉ "Đồ giành cho NAM/NỮ" khi khác giới | 3 chuỗi `sqf.n` (thêm "Giành cho cả NAM & NỮ"); điều kiện vẽ chưa đọc | 0x26e862c | — | ✅ (03/12) |
| 60 | Dòng bộ đồ | không vẽ (dữ liệu giả không có bộ đồ) | `sqe.b(món)`: dòng có `sqb.t`, chưa có `sqb.a` | 0x26e580c, 0x26e5a04 | trace | ❌ → đã sửa (03/12) |

### Hộp xác nhận, chữ chờ sửa

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 61 | Hộp xác nhận Vứt bỏ / Sửa chữa: thứ tự nút | `Runtime/UI/Kit/UiKit.Dialogs.cs:94-96`: **Hủy trái, OK phải** | `com.g.e.sqam`: OK (`f5280s`, 100 × 36, `padRight 10`) **trái**, Hủy (`f5283v`, `padLeft 10`) **phải** | `sqam.java:68-81`; dùng ở `com.g.l.sqe.a2` 0x322e1dc (`sqa.h()` → `sqam`) | jadx + trace | ❌ |
| 62 | Tiêu đề hộp xác nhận | `ItemInfoWindow.cs:97-98` truyền tên nút ("Vứt bỏ", "Sửa chữa") làm tiêu đề | `getTitleLabel().setVisible(false)`: không có tiêu đề; lời màu đen, giữa, xuống dòng, rộng 600 | `sqam.java:61-67` | jadx | ❌ |
| 63 | Hủy làm gì | đóng hộp xác nhận, gọi `onNo` (null) | `sqam.a(sqar)`: `hide()`, rồi chạy runnable OK hay Hủy; Vứt bỏ dùng bản 3 tham số nên Hủy = chỉ đóng hộp; bảng chi tiết vẫn mở | `sqam.a5` 0x28e737c; `a(Stage, String, Runnable)` 0x322e1dc | trace | ❌ (sửa sau bước 3) |
| 64 | Lời hỏi vứt bỏ | `ItemActionSpec.cs:11` "Bạn có chắc là muốn vứt bỏ " + tên + " này không?" | "Bạn có chắc là muốn vứt bỏ " + tên + chuỗi pool thứ hai, qua `sqf.a(String, I)` | 0x322c110, 0x322db8c | trace | ✅ (03/12) |
| 65 | Chữ chờ khi sửa | `ItemActionSpec.cs:14` có hằng "Đang sửa chữa..." nhưng **không dùng**; `ItemInfoWindow.cs:136-138` sửa xong là toast | OK của hộp sửa (`com.g.l.sqh.run`) gọi `com.f.sqa.q().a("Đang sửa chữa...", 15,0f)` rồi gửi gói (`sqnh.c(II)`) | `sqh.run` 0x322329c, `mov w9, 0x41700000` 0x32234c8, lời gọi 0x32235b4 | trace + r2 | ❌ |

### Bản thân, Chợ trời, `.meta`

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| 66 | Bản thân: chỗ đặt nhân vật | `HudSelfSpec.cs:41-42` chân (146, 253), tỉ lệ 0,5 | `com.g.e.sqci.run` vẽ ở `(sqca.g, sqca.i)`; số chưa đọc | 0x29dc514 | — | ❓ |
| 67 | Bản thân: nút + của 4 điểm tiềm năng | `SelfWindow.cs:184-185` chỉ vẽ ảnh, không gắn bấm | `sqax` gắn `sqay` (`sqax.java:48`); `sqay.clicked` → `sqaz.a(chỉSố)`; `com.g.e.sqcf.a(I)` mở Dialog cộng điểm `com.g.e.sqa.a(Stage, chỉSố)` | `sqay.clicked` 0x36d611c (0x36d6fa0); `sqcf.a1` 0x29d85f0 (0x29d8c5c) | trace + jadx | ❌ |
| 68 | Chợ trời, tab Bán: món nào | `MarketWindow.cs:115-130`: **không vẽ món nào**, chỉ ô trống | `sqck.a(sqcc.K, −1)`: cả mảng túi như Bản thân (không lọc) | `sqdi.f14` 0x2ac84c4, lời gọi 0x2aca0c0 | trace | ❌ |
| 69 | Chợ trời, tab Bán: ô trống, số ô | `MarketWindow.cs:127-128` thẻ trắng `RowCard`; `HudMarketSpec.cs:54` tối thiểu 48 ô | `sqck`: ô mở `slot_empty`, ô ≥ n `slot_locked`, hàng = n / cột + 1 (như dòng 46) | 0x3787034, 0x3786a40, 0x378106c | trace | ❌ |
| 70 | Chợ trời, tab Bán: cỡ ô, cột | `HudMarketSpec.cs:52-53` ô 48, bước 50, (826 − 28 + 2) / 50 = 16 cột | `sqck` ô 48 (`g`), cách 2 (`i`), lề 14; ScrollPane `inventory` cuộn dọc | `sqdi.e6` 0x2ac1230 (`"inventory"`); `sqck.java` | trace + jadx | ✅ |
| 71 | Chợ trời, Rao bán: luật số lượng | không có hộp Rao bán | `com.g.e.sqee` "Rao bán": "Số lượng" với "−", ô nhập (mặc định "1"), "+", "Tối đa"; "Giá bán (Xu)" ô "Nhập giá" | `sqee.java:67-101` | jadx | ❌ |
| 72 | Phiên bản `.meta` đọc được | `CharacterRig.cs:278` chỉ nhận v3; tấm khác → đồ mặc định của ô (`CharacterRig.cs:148`) | `sqbm.a(byte[])` đọc byte đầu; khác 3 (thử 0, 1, 2, 4 và tệp v1 thật 91399) thì `close()` rồi trả null; không có nhánh v1. `sqbr.a(sqbr, int)` thay bằng đồ mặc định | `sqbm.a2` 0x814390 | giả lập | ✅ |

## Đếm

76 dòng (72 dòng gốc, thêm #73–#76), theo cột "Khớp?" sau đợt [REA tĩnh 03/12](#rea-tĩnh-0312):

- ✅: 1, 2, 3, 4, 5, 6, 7, 9, 10, 11, 12, 13, 15, 16, 17, 22, 23, 25, 26, 27, 28, 29, 30, 32, 34, 35, 36, 37, 39, 40, 41, 42, 43,
  44, 45, 46, 47, 53, 55, 57, 58, 59, 64, 70, 72, 73, 74, 75, 76 → **49**
- ❌: 8, 14, 18, 19, 20, 21, 24, 31, 33, 38, 48, 49, 50, 51, 52, 54, 56, 60, 61, 62, 63, 65, 67, 68, 69, 71 → **26** (đã sửa trừ
  **#48**: túi trong trận thiếu cường hoá, khoá, uid, độ bền vì `BattleItem` chỉ có mã + số lượng; cần sửa giao thức `s2c/22` và
  `BagDialog`, thuộc nhóm mạng/trận)
- ❓: 66 → **1**

Tổng 49 + 26 + 1 = 76. Lần đếm đầu (72 dòng): ✅ 38, ❌ 20, ❓ 14.

## Danh sách ❌ và cách sửa

1. **#8 Cánh của mình không lấy từ đồ mặc.** `Dev/MockWorld.cs:151-160` (`Dress`) và mọi chỗ dựng `CharacterRecord` từ đồ mặc: đặt
   `c.wing` = `graphic` của món đầu tiên trong đồ đang mặc có loại 4 (ô `ItemCatalog.EquipKind(4)` = `Equipped[6]`), 0 khi không có.
   Theo `sqcc.b()` 0x8ccd50 (`cmp w8, 4` 0x8cdd28) → `sqew.a(sqcc)` 0xbf40d0. `PlatformBody.Flies` (bay) đi theo cùng giá trị này
   (`sqcc.ak`, 0x8cde70).
2. **#14 Cánh chạy lại khi động tác cánh không đổi.** `RigDecor.cs:82-83`: chỉ `Restart()` khi `WingSpec.Action(motion)` khác động tác
   cánh đang chạy; khi cánh bị ẩn (nhảy, rơi, thang) giữ nguyên bước cũ và không tick. Theo `sqfa.b_` 0xc307d0 (giữ `o` khi cùng động
   tác) và `sqci.b_` 0x950798 (chỉ `sqci` có cánh mới tick cánh).
3. **#18 Trận: cánh phải có ở mọi hình.** `DecorSpec.cs:9` + `RigDecor.Motion`: trong trận không ẩn cánh ở động tác `.meta` 6, 7, 8, 9.
   Theo `sqll.c6` 0x11b2afc (gắn `sqew` cho 6 `sqci` và `sqnm`).
4. **#19 Trận: động tác cánh theo trạng thái, không theo động tác thân.** Thêm bảng riêng cho trận theo `BattleFighterSpec` trạng thái:
   Idle 0 → 0, Swing 1 → **2**, Lunge 2 → **1**, Hurt 3 → 0, Down 4 → 0, Back 5 → **1**, Cast 6 → 0, Dodge 7 → 0, Hurt2 8 → 0. Theo
   `sqeb.b7` 0xb499a4.
5. **#20 Trận: cánh chạy lại mỗi khung thân.** `FighterView.cs:166` / `CharacterRig.cs:183-199`: đổi bước thân bằng `Hold` (như
   `MapView.Attack`), chỉ gọi `RigDecor.Motion` khi trạng thái trận đổi. Theo 0xb499a4 (`b_` chỉ trong `sqeb.b(n)`).
6. **#21 Hộp VS không vẽ cánh.** `VsDialogView.cs:81`: đặt `look.Wing = WingSpec.None` trước `Show` (giữ hào quang và hiệu ứng vũ
   khí). Theo `sqci.g15` 0x966434 (không chép `w`).
7. **#24 Bản thân thiếu bóng.** `SelfWindow.cs:32-36`: vẽ bóng `sqcg` (ảnh 99099, như `FighterView` dùng `F.Shadow`) dưới nhân vật
   trước rig. Theo `com.g.e.sqci.run` 0x29dc514 → `com.mh.sqcg.a(sql, sqci, x, y)`; chỗ đặt bóng: `sqcg.a` 0x9477d4.
8. **#31 Bảng nhịp quầng vũ khí làm tròn.** `WeaponFxSpec.cs:16-22`: thay bằng đúng `q.sqe.m` (= `SlotFxSpec.GlowPulse`: 0,85;
   0,8696; 0,8888; 0,9074; 0,925; 0,9413; 0,9561; 0,969; 0,9799; 0,9886; 0,9949; 0,9987; 1; …; 0,8304), clinit 0x1d4c700.
9. **#38 Đổi cài đặt không áp dụng cho người đang có mặt.** `MapPlayers.cs:37` + `SettingsWindow.cs:43`: khi đổi
   `HudPrefs.OtherWeaponFx` (gọi `HudPrefs.Notify()`), mọi `PlayerView` gọi lại `_rig.SetWeaponFx(look.FxCode(HudPrefs.OtherWeaponFx))`.
   Theo `af.sqi.a1` 0x235f1b0 gọi `sqlr.l()` (0x2360f4c) mỗi lần vẽ.
10. **#50 Quà thư thiếu nền ô.** `MailWindow.cs:86`: vẽ `slot_empty` 48 trước `ItemSlot`. Theo `sqdc.draw5` 0x37e7a30.
11. **#51 Giới hạn 6 quà.** `HudMailSpec.cs:49` / `MailWindow.cs:82`: bỏ `MaxGifts`, vẽ hết, hàng quà cuộn ngang. Theo 0x37e6ebc
    (vòng tới `size`), bước 50 ở 0x37e7c08.
12. **#52 Độ mờ quà đã nhận.** `HudMailSpec.cs:51` `ClaimedAlpha` 0.4 → **0.45** (`0x3ee66666`, 0x37e64f0).
13. **#56 Biểu tượng hệ không lấy hệ của mẫu khi món không có hệ.** `ItemInfoWindow.cs:45`: hệ = `it.Element >= 1 ? it.Element :
    hệ của mẫu món` (`sqr.h`). Theo `sqf.a6` 0x1e8cef4 (`cmp w8, 1` 0x1e8d204, `sqr.h` 0x1e8d680); vẽ khi ≥ 1 (0x26da220).
14. **#61 Thứ tự nút hộp xác nhận.** `UiKit.Dialogs.cs:96`: `new DialogButton(yes…)` trước, `new DialogButton(no…)` sau (OK trái, Hủy
    phải), mỗi nút 100 × 36 cách nhau 20. Theo `sqam.java:79-80`.
15. **#62 Tiêu đề hộp xác nhận.** `ItemInfoWindow.cs:97-98`: không hiện tiêu đề (`sqam.java:61` `setVisible(false)`).
16. **#65 Không có chữ chờ khi sửa.** `ItemInfoWindow.cs:136-138`: bấm OK thì hiện chờ "Đang sửa chữa..." (thời hạn 15 s) như
    `com.f.sqa.a(String, float)`, đóng khi có kết quả. Theo `com.g.l.sqh.run` 0x322329c (0x32234c8, 0x32235b4).
17. **#67 Nút + điểm tiềm năng không bấm được.** `SelfWindow.cs:184-185`: gắn `Hu.Click` mở hộp cộng điểm cho chỉ số i. Theo
    `sqay.clicked` 0x36d611c → `sqcf.a` 0x29d85f0 → Dialog 0x29d8c5c.
18. **#68 Tab Bán không có món.** `MarketWindow.cs:115-130`: vẽ món của túi (`s.BagItems`) bằng `ItemSlot` như Bản thân. Theo
    `sqdi.f14` 0x2aca0c0 (`sqck.a(sqcc.K, −1)`).
19. **#69 Tab Bán: nền ô, số ô.** `MarketWindow.cs:127` `RowCard` → `ListSpec.SlotEmpty`; `HudMarketSpec.cs:54` bỏ `MinSlots`, số ô
    = `ItemSlotRules.Rows(BagOpen, 16) × 16`, ô ≥ `BagOpen` là `slot_locked`. Theo `sqck.a11` 0x3786a40 / 0x3787034, 0x378106c.
20. **#71 Thiếu hộp Rao bán.** Chọn món ở tab Bán mở hộp "Rao bán" theo `com.g.e.sqee` (`sqee.java:67-101`): Số lượng "−" / ô "1" /
    "+" / "Tối đa", "Giá bán (Xu)".

## Danh sách ❓ và cách chốt

Đợt [REA tĩnh 03/12](#rea-tĩnh-0312) đã chốt mọi mục dưới, trừ **#66**.

- **#6 Neo trái/phải**: đọc lại `sqlp.a_` 0x123950c (`am`, `ai`, `ah`) bằng giả lập; thuộc 01-map.
- **#15 Bay**: `sqlp.t` dùng thế nào trong `sqcf.a1` (10 chỗ đọc) và lúc bay `sqlp.f` nhận trạng thái nào (để biết động tác cánh khi bay);
  giả lập `sqcf.a1` với `t = true`. Thuộc 01-map phần luật.
- **#17 `sqjp.a()`**: đọc 0x101feb4 và `sqk.b(sqk.b())` để biết khi nào lệch hào quang không nhân 3/2.
- **#22 Hộp VS PvP**: tìm chỗ tạo `sqdm` khi đánh người (`new sqdm(...)` ngoài `sqir.a27`), xem bản sao có qua `sqci.g()` không.
- **#25 Hướng nhân vật Bản thân**: đọc cờ Z của `sqbr.a(sqcc, Z)` (`e(0)`/`e(2)`).
- **#33 Đồng hồ hiệu ứng**: tìm hàm ghi `sqfr.c` (SetStaticLongField) trong vòng chính (`com.f.sqa`, `sqaf.j_` 0x75b420) để biết tick
  cố định có bù khung hay theo khung.
- **#39 Cài đặt cho đối thủ PvP trong trận**: chỉ cần khi remake có PvP; mã hiệu ứng lúc đó lấy `sqcc.aq/ar` và `sqlr.l()`.
- **#48 Túi trong trận**: giải bản ghi món trong `s2c/22` (`sqcc.K`) xem có `q` (cường hoá), `t` (khoá), `o` (uid) không; nếu có,
  `BattleItem` cần thêm các trường đó.
- **#49 Ô Chợ trời**: nghĩa `sqq.b(sqq)` (màu trước icon), `sqq.g` (khoá), chuỗi `sqq.c(sqq)` với `RED` (số lượng hay chữ khác): giả
  lập `sqq.a4` 0x1ee2f54 với đối tượng giả.
- **#57 Ô của biểu tượng hệ**: giả lập `sqds.a23` 0xaf2f04 + `com.mh.q.sqc.b` với hệ 1, 2, 3, 4 để có ô 0…3.
- **#59 Dòng giới tính**: đọc điều kiện quanh 0x26e862c (khi nào in "Giành cho cả NAM & NỮ").
- **#60 Dòng bộ đồ**: cần dữ liệu bộ đồ thật (server) rồi mới vẽ theo `sqe.b` 0x26e580c.
- **#64 Đuôi câu vứt bỏ**: chuỗi `cs[22]` của `com.g.l.sqe` và việc `sqf.a(String, I)` (0x322db8c) đổi chuỗi thế nào.
- **#66 Chỗ nhân vật ở Bản thân**: đọc `sqca.g`, `sqca.i` lúc layout (`sqca.layout`), hoặc một lần treewalk.

## Cần quay video/điện thoại

- Nhân vật đeo cánh trên bản đồ: đứng → nhảy → đứng (cánh có giữ bước cũ không, #14), chạy, chém; và lúc bay (#15).
- Trận có nhân vật đeo cánh: cánh khi vung, lao, trúng đòn, thua, niệm chú, về (#18, #19, #20).
- Hộp VS khi đeo cánh, đánh quái và đánh người (#21, #22).
- Cửa sổ Bản thân khi đeo cánh và hào quang: bóng dưới chân, hướng (#24, #25, #66).
- Bật/tắt "Hiệu ứng vũ khí người khác" khi có người cầm vũ khí +5 trở lên đứng gần (#38).
- Thư có trên 6 quà, thư đã nhận (#51, #52); bấm Sửa chữa (chữ chờ, #65); bấm Vứt bỏ (thứ tự nút, #61, #62).
- Tab Bán của Chợ trời, hộp Rao bán (#68, #71).
- Đồ +13…+16 (nhịp quầng, sao) để so điểm ảnh; máy hiện chỉ có đồ +6.

## Đối chiếu Codex (bước 3)

Ngày 01/12. Đối chiếu bảng trên với Codex lượt 2 ([gameplay-review.md](../gameplay-review.md#lượt-2-3011-khuya-chém-cánh-cấp-vũ-khí-khung-đồ),
bản thô `scratchpad/codex-review/b1.md`…`b7.md`). Không sửa mã game. Kịch bản mới ở scratchpad của phiên: `emu/sqeb0.py` (nhánh n = 0 của
`sqeb.b`), `emu/meta3.py` (chạy lại trên 8 tấm v1), `emu/sqcadraw.py` (chỗ đặt nhân vật Bản thân), `emu/sqpa2.py`, `emu/sqkb.py`,
`emu/sqaxa2.py`, `emu/sqqa4.py` + `sqqa4full.py` (ô Chợ trời), `emu/squa.py` (định dạng số lượng); trace mới ở `g6b/` (`sqax_draw`,
`gasqi_a3`, `sqcl_a7`). Không cần hỏi lại Codex: các điểm vướng đều chốt được bằng giả lập.

### Bảng phân xử

| Mục | Claude | Codex | Phân xử |
|---|---|---|---|
| #72 `.meta` v1 (Mặt Nạ Xương 91300 và 7 tấm khác) | ✅: chỉ nhận v3, v1 → null → đồ mặc định | ❌: `sqbm.a` rẽ theo phiên bản (`cmp w8, 3` 0x815198) nên v1 phải hiện | **Claude đúng.** `cmp w8, 3; b.ne 0x8151fc` là nhánh **từ chối**: giả lập `sqbm.a(byte[])` 0x814390 với tệp thật 91399, 99999 (v1) trả `null` sau đúng 1 lần `readUnsignedByte` rồi `close()`; 83199 (v3) trả `sqbm` đủ trường. Cả 8 tệp `72599, 75199, 77599, 91399, 92599, 95299, 97599, 99999` có byte đầu `01`. jadx: `com.mh.sqbm` có hằng `a = 3` và chỉ một hàm đọc `a(byte[])`. Phần "×3" trong `character-sprites.md#meta-phiên-bản-1` là ghép thử, không phải đường của game. Remake (chỉ v3, `CharacterRig.cs:278`) đúng |
| #19 Động tác cánh theo trạng thái trận | ❌: vung → 2; lao, về, 9 → 1; còn lại → 0 | ❌, nhưng "chỉ có 0 (0xb4a708) hoặc 2 (0xb4c280), không bao giờ 1", ánh xạ chưa rõ | **Claude đúng.** Codex bỏ sót lời gọi thứ ba: `mov w8, 1` 0xb4e034 → `str w8, [sp, 0x20]` 0xb4e03c → `bl 0x39e4130` 0xb4e11c với cùng mã hàm `[cfields+0x198]+0x88` như 0xb4a708 / 0xb4c280 (= `sqew.b_(I)`). Giả lập `sqeb.b` 0xb499a4 cho n = 0…9, `c` = 0/1, `r` = 0/1: luôn `b_(0)` trước; n = 1 → `b_(2)`; n = 2, 5, 9 → `b_(1)`; n = 0, 3, 4, 6, 7, 8 → chỉ `b_(0)` (n = 0 chạy hết sau khi cho `sqci.a` giả: không gọi `b_` lần nữa). Không trạng thái nào ẩn cánh |
| #54 Thứ tự vẽ trong bảng vật phẩm | ✅ (đọc `ItemInfoWindow.cs:42-87`, bỏ qua `ScrollBody`) | ❌ **cao**: `ScrollBody` đảo thứ tự, khung che icon | **Codex đúng.** `ItemInfoWindow.cs:186-190` duyệt con từ cuối về đầu và `SetParent(content, false)` nối vào **cuối** `Content`, nên `IconFrame` (con đầu, `ui/x1/slot_empty`) thành con cuối, vẽ sau cùng. `slot_empty.png` 192 × 192 đục 93,8 % điểm ảnh (giữa ô alpha 255), nên che kín icon, khoá, "+6", viền cường hoá. Ảnh mock `scratchpad/r2/mock2/mock-item-phone.png` (22:13, sau bản `ItemInfoWindow.cs` 21:54 hiện tại) chỉ thấy ô xanh trống. Game: `slot_empty` 0x26d9c28 → `sqf.a` 0x26d9ecc |
| #24 / #66 Chân dung Bản thân | #24 ❌ thiếu bóng `sqcg.a`; #66 ❓ | lệch 6 px trái, 2 px lên so với ảnh máy (đo ảnh, không có số binary) | **#24 giữ ❌** (trace `com.g.e.sqci.run`: `com.mh.sqcg.a(sql, sqci, x, y)` 0x29dc514 trước `sqci.a_` 0x29dcecc). **#66 giữ ❓**, nhưng đã có công thức: `run` vẽ ở `(sqca.Q, sqca.R)` (accessor `i(sqca)` 0x2a2be08 đọc `Q`, `g(sqca)` 0x2a2b874 đọc `R`); giả lập `sqca.draw` 0x2a0da18 cho `Q = (int)(T.x + z + n/2) − 27`, `R = (int)(T.y + h) + 125` (ghi 0x2a10b94, 0x2a11068), `T` = vị trí bảng `y` trong cửa sổ (`sqat.a(Window, Actor, Vector2)`), `n` = `sqp.a()` = `sqk.M.getWidth() + 44` (0x3087b0c; `sqk.M` = `ui/hud_bar_trough.png`, bản x1 rộng 202 → `n = 246`, khớp `LeftPanel` 246), `z` = `getLeftWidth()` và `h` = `getTopHeight()` của nền cửa sổ (`sqca.h` 0x29f87a0, 0x29f8494). Chưa có `T` (sau layout) và nền `com.g.sqe.M` nên chưa ra số; con số 6 px của Codex là đo ảnh, chưa phải giá trị binary |
| Thuộc tính chính tô đỏ | không có dòng | ❌ vừa | **Codex đúng.** Giả lập clinit `com.g.t.sqax` 0x36ea4a8: `c = {0, 2, 1, 0}`. `sqax.draw` 0x36dc9f0 đọc `sqcc.h` (0x36dee24), `sqax.a(h)` 0x36d83e4 (= `c[h]`, đọc `baload`), so với chỉ số dòng (`cmp w8, w9` 0x36defdc): bằng thì `setColor(RED)` 0x36dfbec, không thì `BLACK` 0x36e00a0, rồi vẽ **tên** `a[i]` 0x36e0660; số luôn `BLACK` (0x36e0b04). Remake `SelfWindow.cs:180` luôn đen. Mới |
| #48 Túi trong trận | ❓ (không biết `s2c/22` có cấp/khoá/uid không) | ❌ thấp: bỏ cấp, khoá, độ bền | **Giữ ❓.** Đường vẽ khác thật (`BagDialog.cs:69-70` dựng `ItemStack` chỉ có mã + số lượng; `BattleItem` chỉ có `Slot, ItemId, Quantity`), nhưng chỉ thấy được nếu bản ghi `sqcc.K` trong `s2c/22` có các trường đó. Chưa tìm được chỗ `SetObjectField K` của khối nhân vật trận (`battle-ui.md:162`) |
| #49 Ô hàng Chợ trời | ❓ | ❌ thấp: số lượng theo "chồng được", định dạng; ô 47 thay vì 48 | **Codex đúng, đổi #49 thành ❌.** Giả lập `com.mh.s.sqq.a(Batch, I, I)` 0x1ee2f54: số lượng chỉ vẽ khi `sqr.b()` đúng **và** `f ≥ 1` (cả `f = 1`), chữ `squ.a(long)` ở (x + 45, y + 3); giả lập `squ.a` 0x1ef1f6c: `< 10000` in số trần (`"1000"`, không dấu chấm), `10000` → `"10K"`, `12345` → `"12.3K"`, `99999` → `"99.9K"` (cắt, không làm tròn), `1000000` → `"1Tr"`, `1234567` → `"1.2Tr"`, `1500000000` → `"1.5Tỷ"`. Ô hàng ở `com.g.a.sqi.a3` vẽ `slot_empty` (`aM`) với `mov w8, 0x30` = **48** (0x2712648). Thêm: khoá vẽ khi `sqq.g == false` (0x1ee4fd4), còn nghĩa `g` trong gói Chợ trời thì chưa biết (remake luôn truyền `false` ở `MarketWindow.cs:152`, ❓). Nhánh `sqv.b` (mờ 0,45 + chữ `RED`) / `sqv.c` là luật "Hết / hết lượt mua tuần" của cửa hàng, không thuộc Chợ trời |
| #31 Bảng nhịp quầng vũ khí làm tròn | ❌ | ❌ thấp ("không thấy được") | Hai bên cùng ý. Giữ ❌ |
| #52 Quà thư đã nhận mờ 0,45 | ❌ | không nhắc | **Claude đúng**: r2 `mov w8, 0x6666; movk w8, 0x3ee6, lsl 16` = 0,45 (0x37e64f0–0x37e64f8), nhánh kia `fmov s9, 1.0` (0x37e671c); remake `HudMailSpec.cs:51` = 0.4f. Codex không phản đối |
| #71 Hộp "Rao bán" | ❌ | không nhắc (chỉ nói tab Bán trống) | **Claude đúng**: `games/` không có chuỗi "Rao bán", "Giá bán", "Tối đa" nào trong `.cs`. Codex không phản đối |
| #63 Bấm Hủy ở hộp hỏi | ✅: chỉ đóng hộp hỏi, bảng vật phẩm vẫn mở | ❌ vừa: bảng đóng trước khi hỏi | **Codex đúng, đổi #63 thành ❌.** `com.g.l.sqe.a2` (bộ xử lý mọi nút của bảng) gọi `com.g.sqa.O()` (= `com.g.e.sqcl`, bảng chi tiết) rồi `.a()` ở 0x3229230, **trước** mọi nhánh nút; trace `sqcl.a` 0x2a388a8: `hide(null)` 0x2a38d88. Vậy bấm Vứt bỏ / Sửa chữa thì bảng đóng ngay, Hủy chỉ còn đóng hộp hỏi. Remake (`ItemInfoWindow.cs:122-146`) để bảng mở |
| #60 Dòng bộ đồ | ❓ (dữ liệu giả không có bộ đồ) | ❌ vừa (mục 6 của gameplay-review, không phải lượt 2) | **Đổi thành ❌**: `ItemInfoWindow.cs:74-85` không có đường vẽ nào cho dòng bộ đồ, game gọi `sqe.b(món)` 0x26e580c rồi vẽ từng dòng trước mô tả. Màu và chữ từng dòng chưa đọc (`sqe.b` = `com.g.a.sqe.b3` 0x26d9024; Codex ghi 0x26f1f70, chỗ đó nằm trong `sqe.a7` 0x26ee78c, không phải lệnh vẽ `a4`) |
| Độ bền âm thì mất dòng | không có dòng (#58 chỉ xét màu) | ❌ thấp | **Codex đúng.** `sqe.a4` chỉ bỏ dòng khi `sqr.l < 1` (`cmp w8, 1; b.lt` 0x26e12a0), rồi vẽ "Độ bền: r/l" không xét `r`; remake `ItemInfoWindow.cs:75` thêm `it.Durability >= 0`. Mới, chỉ gặp khi dữ liệu có −1 |
| Bảng vật phẩm khi màn dọc | không có dòng | ❌ thấp | **Codex đúng**: `sqcl.java:61` rộng `min(360, (int)(sqo.f() × 0,82))` khi `sqo.d()` (điện thoại), không thì 360; màn ngang luôn 360. Remake `HudItemInfoSpec.cs:26-27` cố định. Chỉ ảnh hưởng màn dọc. Mới |
| Biểu tượng hệ nhỏ, nút "Cởi ra" hẹp | không có dòng | ❌ thấp (đo ảnh) | **❓**: chỉ có số đo ảnh, chưa đọc cỡ `sqds.a` (0xaf2f04) và độ rộng nút `sqe` |
| #23 Chân dung HUD | ✅ (4 lớp, không cánh/quầng/hiệu ứng) | ❓ (cắt ảnh sai ở bản đang sửa) | Không mâu thuẫn: số lớp ✅ (0x95a88c `x7 = 4`, `cmp w21, 5` 0x95b578); phần cắt ảnh thuộc `HudInfo.cs` do agent khác sửa (02-transition-hud) |
| #32 / #33 Vòng hệ theo giờ thực | #32 ✅ công thức, #33 ❓ đồng hồ | ❌ thấp: giờ thực thay vì tick | Cùng nhịp 12 khung/s (`tick × 480 / 1000 % 12`, tick 40 ms); chỉ khác nếu tick game không bám giờ thực, đó là #33. Giữ #32 ✅, #33 ❓ |
| #14 Cánh chạy lại khi động tác cánh không đổi | ❌ (giả lập `sqfa.b_` 0xc307d0) | không nhắc | Giữ ❌; remake `RigDecor.cs:81-83` gọi `Clock.Set` + `Restart()` mỗi lần `Motion` |
| #8, #18, #20, #21, #38, #50, #51, #56, #61, #62, #65, #67, #68, #69 | ❌ | ❌ (cùng địa chỉ hoặc địa chỉ cạnh nhau) | Hai bên cùng ý, giữ ❌ |
| Bản ghi người khác `s2c/1167` chưa có bộ đọc; đối thủ PvP không có hình (Codex B7) | #9 ✅ (vẽ đúng khi có dữ liệu), #22, #39 ❓ | ❌ cao | Đúng là thiếu, nhưng là thiếu nối mạng / PvP, không phải lệch hình trang bị: chuyển sang vùng mạng và PvP, không đưa vào danh sách dưới |
| Không có đường dự phòng `.fx`; hào quang một đốm trên mock | — | ❓ | Giữ ❓ (cả 5 tệp `.fx` đều có; chưa có ảnh máy có hào quang) |

### Mục ❌ mới nhận từ Codex

1. #54: `ScrollBody` đảo thứ tự vẽ, ô hình món bị khung che (cao).
2. #63: bấm nút của bảng thì bảng phải đóng trước khi hỏi.
3. Thuộc tính chính của hệ tô đỏ ở Bản thân.
4. #49: số lượng ô Chợ trời theo "chồng được" và `f ≥ 1`, định dạng K/Tr/Tỷ; ô 48.
5. #60: thiếu dòng bộ đồ (từ mục 6 của gameplay-review).
6. Độ bền −1 vẫn phải có dòng.
7. Bảng vật phẩm co lại khi màn dọc.

### Danh sách ❌ cuối, để sửa

Thứ tự theo mức thấy rõ. Đường dẫn tính từ `games/Assets/Games/`.

1. **#54 Ô hình món bị che.** `Runtime/UI/Screens/World/Hud/Windows/ItemInfoWindow.cs:186-190`: chuyển con sang `Content` theo thứ tự
   xuôi (hoặc `SetSiblingIndex` giữ chỗ cũ) để `IconFrame` vẽ trước `Icon` → game `slot_empty` 0x26d9c28 rồi `sqf.a` 0x26d9ecc.
2. **#8 Cánh (và bay) của mình lấy từ đồ mặc.** `Dev/MockWorld.cs:151-160` (`Dress`) và mọi chỗ dựng `CharacterRecord` từ đồ mặc: `c.wing`
   = `graphic` của món đầu tiên loại 4 đang mặc, không có thì 0 → `sqcc.b()` 0x8ccd50 (`cmp w8, 4` 0x8cdd28, `ak` 0x8cde70),
   `sqew.a(sqcc)` 0xbf40d0.
3. **#18 Trận: cánh có ở mọi hình.** `Core/Art/DecorSpec.cs:9` + `Runtime/UI/Common/RigDecor.cs:77-85`: trong trận không ẩn cánh ở
   động tác `.meta` 6, 7, 8, 9 → `sqll.c6` 0x11b2afc (gắn `sqew` cho 6 `sqci` và `sqnm` 0x11b8620).
4. **#19 Trận: động tác cánh theo trạng thái.** Bảng riêng cho trận theo trạng thái `sqeb`: 0 → 0, 1 (vung) → **2**, 2 (lao) → **1**,
   3 → 0, 4 → 0, 5 (về) → **1**, 6 → 0, 7 → 0, 8 → 0, 9 → **1** → `sqeb.b` 0xb499a4 (`b_(2)` 0xb4c280, `b_(1)` 0xb4e11c).
5. **#20 Trận: cánh chạy lại mỗi khung thân.** `Runtime/UI/Screens/Battle/FighterView.cs:163-166` + `Runtime/UI/Common/CharacterRig.cs:183-199`:
   chỉ gọi `RigDecor.Motion` khi trạng thái trận đổi, đổi bước thân bằng `Hold` → `sqeb.b` 0xb499a4, tick riêng `sqci.b_` 0x950798.
6. **#14 Bản đồ: cánh chạy lại khi động tác cánh không đổi.** `Runtime/UI/Common/RigDecor.cs:81-83`: chỉ `Restart()` khi động tác cánh
   khác động tác đang chạy; lúc ẩn (nhảy, rơi, thang) giữ bước, không tick → `sqfa.b_` 0xc307d0.
7. **#68 Tab Bán không có món.** `Runtime/UI/Screens/World/Hud/Windows/MarketWindow.cs:115-130`: vẽ `s.BagItems` bằng `ItemSlot` →
   `sqdi.f14` 0x2aca0c0 (`sqck.a(sqcc.K, −1)`).
8. **#69 Tab Bán: nền ô, số ô.** `MarketWindow.cs:122,127` (`RowCard`, `MinSlots`) + `Runtime/UI/Specs/HudMarketSpec.cs:54`: ô mở
   `slot_empty`, ô ≥ `BagOpen` `slot_locked`, số hàng = `BagOpen / 16 + 1` → `sqck.a11` 0x3786a40 / 0x3787034, 0x378106c.
9. **#71 Thiếu hộp "Rao bán".** Chọn món ở tab Bán mở hộp theo `com.g.e.sqee` (`sqee.java:67-101`): "Số lượng" "−" / ô "1" / "+" /
   "Tối đa", "Giá bán (Xu)" ô "Nhập giá".
10. **#67 Nút + điểm tiềm năng.** `Runtime/UI/Screens/World/Hud/Windows/SelfWindow.cs:184-185`: gắn `Hu.Click` mở hộp cộng điểm chỉ số i
    → `sqay.clicked` 0x36d611c → `sqcf.a` 0x29d85f0 → Dialog 0x29d8c5c.
11. **Thuộc tính chính tô đỏ.** `SelfWindow.cs:180-181`: tên dòng i màu `GdxRed` khi `i == {0, 2, 1, 0}[sqcc.h]`, không thì đen; số
    luôn đen → clinit `sqax` 0x36ea4a8 (`c`), `sqax.draw` 0x36defdc / 0x36dfbec. `sqcc.h` là chỉ số hệ của nhân vật; đối chiếu với
    chỉ số `element` remake dùng cho biểu tượng hệ (`SelfWindow.cs:22`) trước khi dùng.
12. **#63 Bảng vật phẩm đóng khi bấm nút.** `ItemInfoWindow.cs:122-124` (`Act`): `Destroy(popup)` trước khi chạy nút (cả khi mở hộp
    hỏi) → `com.g.l.sqe.a2` 0x3229230 → `sqcl.a` `hide(null)` 0x2a38d88.
13. **#61 Thứ tự nút hộp hỏi.** `Runtime/UI/Kit/UiKit.Dialogs.cs:96`: OK trái, Hủy phải, nút 100 × 36 → `sqam.java:68-81`.
14. **#62 Hộp hỏi không có tiêu đề.** `ItemInfoWindow.cs:97-98` → `sqam.java:61` `getTitleLabel().setVisible(false)`.
15. **#65 Chữ chờ sửa chữa.** `ItemInfoWindow.cs:136-138`: OK của hộp sửa hiện chờ "Đang sửa chữa..." 15 s rồi mới gửi → `com.g.l.sqh.run`
    0x322329c (`0x41700000` 0x32234c8, lời gọi 0x32235b4).
16. **#56 Biểu tượng hệ lấy hệ của mẫu.** `ItemInfoWindow.cs:45`: hệ = `it.Element >= 1 ? it.Element : hệ của mẫu (sqr.h)`, vẽ khi ≥ 1
    → `sqf.a6` 0x1e8cef4 (`cmp w8, 1` 0x1e8d204, `sqr.h` 0x1e8d680), 0x26da220.
17. **#21 Hộp VS không vẽ cánh.** `Runtime/UI/Screens/Battle/VsDialogView.cs:78-81`: bỏ cánh (giữ hào quang, hiệu ứng vũ khí) →
    `sqci.g` 0x966434 không chép `w`.
18. **#24 Bản thân thiếu bóng.** `SelfWindow.cs:30-36`: vẽ bóng `sqcg` dưới nhân vật trước rig → `com.g.e.sqci.run` 0x29dc514
    (`com.mh.sqcg.a`, đặt bóng 0x9477d4).
19. **#50 Quà thư thiếu nền ô.** `Runtime/UI/Screens/World/Hud/Windows/MailWindow.cs:86`: `slot_empty` 48 trước `ItemSlot` → `sqdc.draw`
    0x37e7a30 (`mov w7, 0x30` 0x37e7a20).
20. **#51 Giới hạn 6 quà.** `MailWindow.cs:83` + `Runtime/UI/Specs/HudMailSpec.cs:49`: bỏ `MaxGifts`, vẽ tới hết, bước 50 → 0x37e6ebc,
    0x37e7c08.
21. **#52 Độ mờ quà đã nhận.** `HudMailSpec.cs:51`: 0.4 → **0.45** → `0x3ee66666` 0x37e64f0.
22. **#38 Đổi "hiệu ứng vũ khí người khác" áp ngay.** `Runtime/UI/Screens/World/MapPlayers.cs:37`: mọi `PlayerView` đang có mặt đọc lại
    `HudPrefs.OtherWeaponFx` khi cài đặt đổi → `af.sqi.a1` 0x235f1b0 gọi `sqlr.l()` 0x2360f4c mỗi lần vẽ.
23. **#49 Ô hàng Chợ trời.** `Runtime/UI/Screens/World/Hud/HudChrome.cs`: số lượng khi món chồng được (`sqr.b()`) và
    `quantity >= 1`, chữ theo `squ.a(long)` (< 10000 số trần; K / Tr / Tỷ, một số lẻ cắt, bỏ ".0") ở (x + 45, y + 3) → `sqq.a`
    0x1ee2f54, `squ.a` 0x1ef1f6c. `HudMarketSpec.cs:64` `CellSize` 47 → **48** → `com.g.a.sqi.a3` 0x2712648.
24. **#60 Dòng bộ đồ.** `ItemInfoWindow.cs:77-78` (giữa vòng chỉ số và mô tả): thêm các dòng `sqe.b(món)` → 0x26e580c; cần đọc `sqe.b` (`b3` 0x26d9024)
    (chữ, màu) trước khi làm.
25. **#31 Bảng nhịp quầng vũ khí.** `Core/Art/WeaponFxSpec.cs:16-22`: thay bằng đúng `q.sqe.m` (= `SlotFxSpec.GlowPulse`) → clinit
    `q.sqe` 0x1d4c700.
26. **Độ bền −1.** `ItemInfoWindow.cs:75`: bỏ `it.Durability >= 0`, chỉ xét `d.durability >= 1` → `sqe.a4` 0x26e12a0.
27. **Bảng vật phẩm màn dọc.** `Runtime/UI/Specs/HudItemInfoSpec.cs:26-27`: rộng `min(360, (int)(W × 0,82))` trên điện thoại →
    `sqcl.java:61`.

### Đếm sau bước 3

72 dòng gốc: ✅ 36 (bớt #54, #63), ❌ 24 (thêm #49, #54, #60, #63), ❓ 12 (bớt #49, #60). Thêm 3 mục ❌ không có dòng gốc (thuộc tính
chính tô đỏ, độ bền −1, màn dọc). Danh sách trên có 27 mục.

❓ còn lại cần làm tiếp: #66 (cần `T` sau layout và nền `com.g.sqe.M`: `getLeftWidth`, `getTopHeight`), #48 (chỗ ghi `sqcc.K` trong
`s2c/22`), khoá ở ô Chợ trời (nghĩa `sqq.g`, 0x1ee4fd4), cỡ biểu tượng hệ / nút "Cởi ra" (`sqds.a` 0xaf2f04), cùng các ❓ cũ #6, #15,
#17, #22, #25, #33, #39, #57, #59, #64.

## Sửa (bước 4, cánh)

Ngày 01/12, cùng worktree với checklist 04, chưa commit.

| Mục | Sửa |
|---|---|
| #18 | Trong trận `RigDecor.Battle` không bao giờ ẩn cánh (mọi hình, kể cả niệm chú) |
| #19 | `WingSpec.ActionByBattleState` = `{0, 2, 1, 0, 0, 1, 0, 0, 0, 1}` theo trạng thái `sqeb`, không theo động tác thân |
| #20 | `FighterMotion.StateSet` → `CharacterRig.BattleState`; `RigDecor.Motion` bỏ qua trong trận; cánh tick bằng `FighterView.Step` |
| #14 | `RigDecor.Motion` chỉ chạy khi động tác thân đổi; `Select` = `b_(0)` rồi `b_(m)` (giữ bước khi 0 → 0); lúc ẩn không tick |

Tài liệu: `character-sprites.md#cánh-trong-trận`. Test: `DecorTests` (3 test mới).

## Review Codex (bước 5)

Ngày 01/12. Bản sửa bước 4 của worktree này không ghi mục "Sửa" vào checklist; bảng dưới lấy theo diff. Codex (`gpt-6.1-terra`, `xhigh`,
sandbox `workspace-write` chỉ ghi được thư mục tạm) đọc lại theo hai lô: A (bảng vật phẩm, hộp hỏi, thư, ô Chợ trời) và B (tab Bán, "Rao
bán", cộng điểm, Bản thân, cánh, hiệu ứng vũ khí). Đề và kết quả: `scratchpad/review5/prompt-06a.md`, `prompt-06b.md`, `out-06a.md`,
`out-06b.md`. Mục #14, #18, #19, #20 (cánh) làm ở worktree 04: xem [04-fighters-skills.md](04-fighters-skills.md#review-codex-bước-5).
Tôi kiểm lại từng phát hiện bằng JNI trace, r2 và giả lập (`review5/emu/sqau.py`).

### Phát hiện của Codex

| Phát hiện | Phân xử | Việc làm |
|---|---|---|
| #65: hộp "Đang sửa chữa..." đóng ngay, không xét kết quả `bool`; 15 s không phải chờ trước khi gửi | Đúng một nửa. `com.g.l.sqh.run`: `if (com.f.sqa.q().a("Đang sửa chữa...", 15f)) sqnh.b().c(a, b)` (`cbz` 0x32236f0, gửi 0x3223c2c): **gửi ngay**. 15 là thời hạn của hộp `com.g.e.sqav`: `act` (0x2906c90) hỏi `sqax.a(int, float)` rồi `hide` khi TIMEOUT (enum `sqay` = CLOSE, TIMEOUT, WAIT, IDLE; `sqax.a(ZIFIF)` 0x2915d20 so thời gian với thời hạn). Remake `CloseAfter = 15` đúng nghĩa thời hạn, đóng khi có trả lời; dòng "15 s rồi mới gửi" ở mục 15 và `hud-windows.md` là sai | Sửa `hud-windows.md`. Code giữ. Hình hộp `sqav` (khác hộp chờ chung của remake) và cổng `bool` (khi nào `sqav.a` trả `false`): ❓ |
| #56: hệ 7 (cánh) phải vào ô 3, remake cho ô 2 | **Đúng.** `sqds.a` (0xaf2f04) lấy ô `hệ >> 1` (`asr w5, w23, 1` 0xaf31d4) trong ảnh 4 ô (`mov w6, 4`). Sáu món cánh 393–398 đều có hệ mẫu 7 nên lỗi thấy được | Sửa: `ItemSlotRules.ElementCell`, `ItemSpec.ElementCellShift`; test `Element_icon_cell_is_half_the_element_code`; `hud-windows.md#biểu-tượng-hệ-trong-bảng-vật-phẩm` |
| #61: hộp hỏi tính cỡ lúc hiện (nút `+ 24`, lời theo stage) | Đúng là có công thức: nút `max(100, rộng chữ + 24)`; lời `sqau.a(W)` = `min(600, W − 60)` (giả lập 0x2900e04). Ở stage 1068 với "OK"/"Hủy" vẫn ra 100 và 600 như remake | Không sửa; ghi `hud-windows.md` |
| `UiKit.Confirm` đổi OK sang trái cho mọi chỗ gọi, chưa có bằng chứng từng chỗ | **Đã chứng minh đúng cho cả ba chỗ.** Đăng xuất: `sqbl.a2` lấy `sqam` (0x2954660), lời cs[15] "Bạn có muốn đăng xuất không?" (0x29546ac). Xoá bạn: `sqbe.b12` gọi `sqam.a(Stage, lời, "Xóa", "Hủy", …)` (0x2949a7c). Thoát trận: hộp kiểu cũ `com.f.sqa.a57` (0x24e8aa8), nút [0] "Có" qua `sqag.a(sqd, Z)` = ô lệnh 0 (0x790128), nút [1] "Không" qua `sqag.b(sqd, Z)` = ô 2 (0x790d90). `UiScreen.Confirm` không có ai gọi | Giữ. Ngoài phạm vi: hộp đăng xuất của game là `sqam` không tiêu đề, nút "OK"; remake có tiêu đề "Đăng xuất", nút "Đồng ý": ❓ |
| #60 dòng bộ đồ chưa có | Đúng: bản sửa không làm (cần đọc `sqe.b3` 0x26d9024 trước) | Vẫn ❌ mở |
| #51 khung cuộn ngang của quà thư chưa chứng minh kích thước | Có `ScrollPane` ngang trong game (`sqcy.java:53-73`); bề rộng khung cắt và nội dung chưa đọc | ❓ |
| #49 định dạng, chỗ vẽ số lượng | Định dạng đã giả lập `squ.a` ở bước 3, Codex không phản bác. Chỗ vẽ: remake dùng góc dưới-phải lề 3 như ô túi; game `(x + 45, y + 3)` chưa đối chiếu neo | ❓ chỗ vẽ |
| Bảng vật phẩm màn dọc: `sqo.f()` cùng đơn vị với stage? | `sqo.d()` = Android/iOS (0x25b4d94, 0x25b5278), khớp `Application.isMobilePlatform`; đơn vị `sqo.f()` chưa rõ | ❓ đơn vị |
| Cộng nhiều: số sai không báo gì | **Đúng.** `com.g.e.sqe.run` (0x281f360): rỗng → toast "Số lượng không chính xác!" (0x281fab0); `parseInt`, `n < 1` hoặc `n > sqcc.Q` → cùng toast (0x28202b0); ném lỗi → "Thông tin không chính xác!" (0x2820954) | Sửa: `AttributeRules.ManyError`, `AttributeSpec.BadAmount/BadInput`, `ChatDialog.Open(…, sendEmpty)`; test `Add_many_rejects_empty_out_of_range_and_non_numbers_like_sqe_run` |
| Hộp "Rao bán" không modal | **Đúng.** `sqba.java:54` `setModal(true)` | Sửa: gắn `UiModal` |
| Bay theo đồ loại 4 (`sqcc.ak`), không theo `graphic` | Đúng về mã (0x8cde70), nhưng không món loại 4 nào có `graphic ≤ 0` (393–398: 130000/130100) nên không thấy được; chặn `graphic > 0` không có nguồn | ❓, không sửa |
| Số đo hộp "Rao bán" đoán | `BottomRow 12` có trong `sqba.java`; lề 20/44/20 là quy ước đo ảnh của mọi cửa sổ `sqba` trong remake ([Khung chung](../hud-windows.md#khung-chung-nhóm-a)); `LineScale = 50/48` là **đoán**; ánh xạ `btn-yellow-bd-16`/`btn-gray-bd-16` sang ảnh remake chưa chứng minh | ❓, ghi rõ ở `hud-windows.md#rao-bán-comgesqee` |
| #24 bóng Bản thân: chỗ và bề rộng mượn luật trong trận | Đúng là đoán. Codex đọc được một phần: `sqci.run` gọi bóng với `Q + d_() + n() − 2`, `R + 5 + l()` (0x29db960, 0x29dc29c–0x29dc2a8, 0x29dc42c–0x29dc434), `sqcg.a` cộng nửa `m()` (0x9482f8), `v()` (0x948554), neo 17 (0x948638); chưa ra số | **Bỏ** bóng (về như trước bản sửa), #24 về ❓; cách chốt: giả lập `sqci.run` + `sqcg.a` với cửa sổ Bản thân đã dựng |
| Cộng điểm: chỗ dòng đầu (x, y = 14 trong khung) | `sqf.draw` vẽ ở `getX`/`getY` của widget, không có `+14` riêng; 14 là lề chữ của bảng vật phẩm (cùng nền `inventory-detail`) | ❓ lề |

Codex xác nhận OK (khớp địa chỉ): #54, #63, #61 (thứ tự, cỡ cơ bản), #62, #50, #51 (số món, bước 50), #52, độ bền −1, #69 (16 cột,
`open / 16 + 1`), #71 (số trong hàm dựng, màu `ff7f00`/`666666`, ẩn hàng số lượng, kẹp), #67 (mở hộp; màu `sqb.p` = `0b1b59`, đỏ/đen,
`Color.BLUE`), thuộc tính chính (`c[h >> 1]`, 0x36d84ac), #21, #38, #31 (48/48 số khớp từng bit).

### Trạng thái 27 mục sau bước 5

| Mục | Trạng thái |
|---|---|
| 1 #54, 7 #68, 8 #69, 11 thuộc tính chính, 12 #63, 13 #61, 14 #62, 17 #21, 19 #50, 21 #52, 22 #38, 25 #31, 26 độ bền −1 | ✅ |
| 2 #8 | ✅ (chỉ nối ở `Dev/MockWorld.Dress`; chặn `graphic > 0` ❓) |
| 3–6 #18, #19, #20, #14 | xem checklist 04 |
| 9 #71 | ✅ cấu trúc, modal; ❓ chiều cao nhãn (50/48), ảnh nút |
| 10 #67 | ✅ mở hộp, màu, kiểm tra số (sửa bước 5); ❓ lề dòng |
| 15 #65 | ✅ thứ tự gửi, thời hạn 15 s; ❓ hình hộp `sqav` |
| 16 #56 | ✅ (sửa ô hệ ở bước 5) |
| 18 #24 | ✅ 11/12: chỗ đặt đọc từ binary (`com.g.e.sqci.run`, `sqcg.a1`), không đoán |
| 20 #51 | ✅ số món, bước; ❓ khung cuộn |
| 23 #49 | ✅ điều kiện, định dạng, ô 48; ❓ chỗ vẽ số |
| 24 #60 | ❌ chưa làm |
| 27 màn dọc | ✅ điều kiện; ❓ đơn vị `sqo.f()` |

Khi gộp với worktree 04: `UiMock.Battle.cs` hai bên cùng thêm hằng `BattleWing`; đổi tên bên này thành `VsWing`. Tệp checklist này
(chưa theo dõi trong git) ở worktree 04 có thêm mục "Sửa (bước 4, cánh)": khi gộp nối cả hai mục vào cuối.

Test EditMode (bản sao `scratchpad/unity-fix06/games`): **307/307** đạt (305 + 2 test mới). Gộp thử hai diff lên bản sạch của `ff2471d`
(`scratchpad/unity-merge`): áp sạch, **325/325** đạt.

## Xác minh hai bên (Claude + Codex REA)

Ngày 01/12, cùng cách làm với [04-fighters-skills.md](04-fighters-skills.md#xác-minh-hai-bên-claude--codex-rea): hai bên đọc mã native độc
lập, Codex chỉ nhận tên mục, dòng remake, địa chỉ hàm. Sửa trong worktree `.claude/worktrees/verify0406`, chưa commit; test EditMode
**328/328**. Mục #24 (bóng Bản thân, đã bỏ ở bước 5) và #60 (dòng bộ đồ, chưa làm) không có bản sửa nên không xét.

| Mục | Claude (giá trị, địa chỉ) | Codex (giá trị, địa chỉ) | Kết quả |
|---|---|---|---|
| V20 #18 cánh mọi hình trận | `sqeb.b7` không trạng thái nào ẩn cánh; `sqll.c6` gắn `sqew` cho 7 bản (0x11b41b0…0x11b8620) | cùng, vẽ cánh 0x953750/0x954184 | **PASS** |
| V21 #19 động tác cánh theo trạng thái | `b_(0)` rồi: n = 1 → `b_(2)`, n = 2, 5, 9 → `b_(1)`, còn lại chỉ `b_(0)` (giả lập `sqeb.b7` n = 0…9, c/r = 0/1) | thấy 3 lời gọi 0/2/1 (0xb4a708, 0xb4c280, 0xb4e11c), chưa nối hết n → lời gọi (hỏi 2 lần) | **chỉ một bên** |
| V22 #20 cánh không chạy lại mỗi khung | `b_` của cánh chỉ trong `sqeb.b(n)`; tick `sqci.b_` 0x950e74 mỗi tick trận | chuỗi tick ✅; chưa rà hết nơi gọi `b_` khác (hỏi 2 lần) | **chỉ một bên** |
| V23 #14 cánh bản đồ | `sqlp.f19`: luôn `an.b_(0)` (0x124c434), trạng thái 1 → `b_(1)` (0x125293c), 4 → `b_(2)` (0x125731c) (giả lập); `sqfa.b_` cùng động tác giữ `o` (giả lập) | cùng (lượt 2) | **PASS** (chọn 0 rồi m, giữ bước). Ghi chú: `sqci.b_` tick cánh không điều kiện; remake không tick khi ẩn (luật ẩn có từ trước, chưa có nguồn) |
| V24 #8 cánh từ đồ mặc | `sqcc.b()` món đầu loại 4 (0x8cdd28) → `sqew.a8` đọc `f` (0xbf47fc) → dựng thẳng, không chặn | sau sửa: cùng | **Đã sửa → PASS** (HEAD chặn `graphic > 0`) |
| V25 #21 hộp VS không cánh | `sqci.g15` không đọc/chép `w` (trace) | cùng, 0x967cb4/0x969398 | **PASS** |
| V26 #54 khung trước icon | `aM` (slot_empty) 0x26d9c28 rồi `sqf.a` 0x26d9ecc; `ScrollBody` giữ thứ tự | cùng | **PASS** |
| V27 #56 hệ của mẫu | `sqf.a6`: `w ≥ 1 ? w : mẫu.h` (giả lập: (0,7)→7, (2,4)→2, (−1,1)→1); vẽ khi ≥ 1 (0x26da220) | cùng | **PASS** |
| V28 ô biểu tượng hệ (bước 5) | `asr w5, w23, 1` 0xaf31d4, 4 ô | cùng | **PASS** |
| V29 #63 bảng đóng trước nút | `sqe.a2` gọi `sqcl.a` 0x3229230; `sqcl.a7`: có listener thì `i.b()` **rồi** `hide(null)` (giả lập cả hai nhánh) | lượt 1 ❌ (nhánh listener không ẩn); lượt 2 ✅ (nhánh nhập lại 0x2a39288/0x2a39380) | **PASS** |
| V30 #61 thứ tự nút | `sqam.java:68-80`: "OK" trước, "Hủy" sau, 100 × 36, pad 10/10 | cùng | **PASS** |
| V31 #62 không tiêu đề | `sqam.java:56,62` | cùng | **PASS** |
| V32 #65 chờ sửa | "Đang sửa chữa...", 15f (0x32234c8), gửi ngay khi cổng true; cổng `sqax.a(F)Z` false khi đã có hộp chờ (`d` = true, giả lập 0x290ce80) | sau sửa: cùng (0x290d370, 0x290d680) | **Đã sửa → PASS** (HEAD gửi không xét cổng; thêm `UiLoading.Active`) |
| V33 độ bền −1 | `cmp w8, 1` 0x26e12a0 trên độ bền mẫu | cùng | **PASS** |
| V34 bảng màn dọc | `min(360, (int)(sqo.f() × 0,82))` khi `sqo.d()` (jadx `sqcl.java:61`); đơn vị `sqo.f()` chưa giải | cùng công thức; `sqo.i()` chưa giải; ghi remake dùng stage cao 500 | **❓ cả hai** (chỉ ảnh hưởng màn dọc) |
| V35 #31 bảng nhịp | 48 số từ clinit `q.sqe` (giả lập), khớp từng bit với 4 chữ số | cùng (0x1d5011c–0x1d51430) | **PASS** |
| V36 #67 nút + | `sqay.clicked` → `a(I)` 0x36d6fa0 → `sqcf.a1` → `sqa.a(Stage, I)` 0x29d8c5c | cùng | **PASS** |
| V37 Cộng nhiều (bước 5) | rỗng, chữ không phải số (lỗi `parseInt` bị bắt, n = 0), n < 1, n > Q → "Số lượng không chính xác!" (giả lập có ngoại lệ) | sau sửa: cùng; "Thông tin…" chỉ ở nhánh 0x28205e0 | **Đã sửa → PASS** (HEAD báo "Thông tin…" cho chữ) |
| V38 thuộc tính chính đỏ | clinit `sqax`: `c = {0, 2, 1, 0}` (giả lập), chỉ số `h >> 1` (`lsr` 0x36d84ac) | cùng | **PASS** |
| V39 #68 tab Bán | `sqdi.f14`: `sqcc.f.K` → `sqck.a(K, −1)` 0x2aca0c0 | cùng, `sqhe.java:248` | **PASS** |
| V40 #69 lưới Bán | cột `sqfe.a4(rộng, 48, 2)` = ⌊(rộng + 2) / 50⌋ (giả lập: 798 → 16), hàng `size / c + 1` (0x378106c), `aM` slot_empty, `aN` slot_locked (`com.d.sqk.b2`) | ❌: game tính cột theo bề rộng lúc chạy, remake cố định 16 | **Lệch, Claude phân xử: khớp.** Remake dùng đúng công thức với bề rộng lưới cố định 798 (`(826 − 28 + 2) / 50`) |
| V41 #71 hộp Rao bán | jadx `sqee.java:66-119` (cỡ, nhãn, nút); màu `sqb.s` = ff7f00, `sqb.a` = (0,4; 0,4; 0,4) (giả lập clinit `sqb`) | cùng | **PASS** |
| V42 Rao bán modal (bước 5) | `sqee extends sqba`, `sqba.java:54 setModal(true)` | cùng | **PASS** |
| V43 #49 ô Chợ trời | `squ.a` (giả lập 12 số: 9999, 10K, 12.3K, 99.9K, 999.9K, 1Tr, 1.2Tr, 1Tỷ, 1.5Tỷ), ô 48 (0x2712648) | cùng | **PASS** |
| V44 #50 nền ô quà | `aM` 48 × 48 (0x37e7a20–0x37e7a30) trước món 0x37e7ba4 | cùng | **PASS** |
| V45 #51 hết quà, bước 50 | vòng tới `size` 0x37e6ebc, `+0x32` 0x37e7c08 | cùng | **PASS** |
| V46 #52 quà đã nhận | `setColor(0,45, 0,45, 0,45, s8)` 0x37e6918, `s8` = alpha của `draw` | sau sửa: cùng | **Đã sửa → PASS** (HEAD làm mờ alpha 0,45) |
| V47 #38 hiệu ứng vũ khí áp ngay | `sqci.a11` gọi `af.sqi.a` (0x95fccc) mỗi lần vẽ, đọc `sqlr.l()` 0x2360f4c | cùng | **PASS** |

## REA tĩnh 03/12

Chỉ đọc tĩnh và giả lập (unicorn `jni/emu`), không điện thoại. Test EditMode ở cuối đợt.

| Mục | Kết quả | Bằng chứng |
|---|---|---|
| #6 neo khung | ✅ | Giả lập `sqlp.a_` (0x123950c) ra neo theo đơn vị x0,5: trái `(12,5 + 32) × 2 = 89`, phải `168 − (12,5 + 23) × 2 = 97`, cao `71 × 2 = 142`; khớp `MapViewSpec.Anchor` |
| #15 bay khi đeo cánh | ✅ điều kiện | `sqlp.t` chỉ chép từ `sqcc.ak` (món loại 4 đầu tiên, `sqcc.b()` 0x8cdd28), khớp `Flies = c.wing != 0`; luật bay trong `sqcf.a1` thuộc 01-map |
| #17 `sqjp.a(n)` | ✅ | `sqjp.a(n)` 0x101feb4 = `floor(3n/2)` khi `sqjp.a()` 0x101f734 = `sqfe.n && sqk.b(sqk.i)`; `sqk.b` 0x6f507c đúng với bậc 1, 2, 4, sai với 0, 3 (`sqk.b()` 0x6f7340 đọc `sqk.i`). Remake cố định nhánh 1,5×; máy bậc 0/3 là [BD10](../measure-todo.md) |
| #22 hộp VS người | ✅ luật | VS người dùng `sqdm(sqcc, sqcc, …)` (jadx `sqdm.java:99`) → `sqbr.b(sqcc)` 0x8792f4 gắn hào quang `sql.a(ap)` và cánh `sqew.a(sqcc)`, hướng `e(2)`/`e(0)` theo bên. Remake chưa có VS người, không có gì để sửa |
| #25 hướng Bản thân | ✅ | `sqca.a5` gọi `sqci.e(2)` (`mov w8, 2` 0x29fe1cc, gọi 0x29fe2ac); `h == 2` là quay phải như #16, khớp `FacingRight = true` |
| #33 đồng hồ hiệu ứng | ❌ → đã sửa | `sqla.l` 0x10ebd84 cộng `sqfr.c += 1` (0x10ebfa8, lớp cs[6] = `com.mh.sqfr`) mỗi bước logic 0,04 s (tối đa 2 bước/khung, dt ≤ 0,25). Remake chạy theo giây thật: đổi sang `GameTicker.LogicTick` (`WeaponFx.LoopFrame/PulseStep/StarTimeAt`, `CharacterRig`, `WeaponFxView`), test `WeaponFxClockTests` |
| #39 hiệu ứng đối thủ người | ✅ luật | Như #38: `af.sqi.a` theo cài đặt cho người khác; remake chưa có PvP |
| #48 túi trong trận | ❌, chưa sửa | `s2c/22` `sqpv.k22` ("[processPrepareData]" 0x18af1b8) → `sqpv.e(sqm)` 0x186012c đọc món bằng `sqpv.a(sqm)` 0x18bfe04 (cả bản ghi món: cường hoá, khoá, uid, độ bền; gọi 0x186bea4) rồi thêm vào `K` (0x186c28c). `BattleItem` chỉ có mã + số lượng: cần sửa giao thức và `BagDialog`, ngoài phạm vi nhóm này |
| #57 ô biểu tượng hệ | ✅ | `asr w5, w23, 1` 0xaf31d4 (V28): hệ 1 → ô 0, 2 → 1, 4 → 2; hệ < 1 không vẽ (V27) |
| #59 dòng giới tính | ✅ | Bỏ dòng khi `j == 2` (cả hai giới; `cmp` 0x26e8b40, `b.eq` 0x26e8b48) và khi `j == sqcc.g` (cùng giới; 0x26e920c, 0x26e9210): chỉ vẽ khi khác giới, khớp remake |
| #60 dòng bộ đồ | ❌ → đã sửa | Đọc trọn `com.g.a.sqe.b3` 0x26d9024 và `com.mh.s.sqc`, xem [inventory](../inventory.md#dòng-bộ-đồ-comgasqeb). Remake: `Core/Items/ItemSets.cs`, `ItemSpec.Set`, `ItemInfoWindow`, test `ItemSetTests`, mock `mock-item-set` |
| #64 lời hỏi vứt bỏ | ✅ | Giả lập `com.g.l.sqe.a2` 0x3228b84 (lệnh 111118): `"Bạn có chắc là muốn vứt bỏ " + sqr.b + " này không?"`, không có "+N", khớp `ItemActionSpec`. Sửa chữa (`a4` 0x322f348): `"… sửa chữa X này không? Cần N búa."` |
| #66 chỗ nhân vật Bản thân | ❓ | Vẫn cần `T` (vị trí bảng sau layout scene2d) cho `Q = (int)(T.x + z + n/2) − 27`, `R = (int)(T.y + h) + 125`; giả lập layout scene2d chưa làm được tĩnh |

