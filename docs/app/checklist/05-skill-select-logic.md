# Checklist 05: chọn kỹ năng, học kỹ năng, dùng kỹ năng trong trận (hành vi)

Ngày 30/11. So **hành vi** chọn và dùng kỹ năng của bản làm lại (`games/`, cây làm việc hiện tại) với binary 1.1.2
(`captures/apk-1.1.2-vc9/lib/libgdx-flashds.so` + jadx). Chỉ đọc và ghi, **không sửa mã**. Không dùng điện thoại, không Frida.

Phần khác đã có checklist riêng, ở đây không lặp lại:
- chỗ đặt, cỡ, ảnh của nút Kỹ năng và hộp Kỹ năng: [03-battle-board.md](03-battle-board.md);
- hiệu ứng, động tác của 27 kỹ năng, biểu tượng tăng/giảm: [04-fighters-skills.md](04-fighters-skills.md) (mục H, I, J).

Cách kiểm (cột "Cách kiểm"):
- **giả lập**: chạy thẳng hàm arm64 của game trong unicorn (`.claude/skills/mock-ui/scripts/jni/emu/emu.py`). Script ở
  `scratchpad/sk/`: `sqom2.py` (luật nâng cấp), `sqcb.py` (bật/tắt kỹ năng tự dùng), `pot.py` (ngưỡng bình máu), `js.py` (cổng
  `sqjs.a`), `ol.py` (`sqol.a` = chia 25), `d39d.py` (đầu `sqnc.d39`).
- **trace**: chuỗi lời gọi JNI của một hàm (`jni/trace.sh`) và bản có chú thích (`jni/emu/flow.py`). Kết quả ở `scratchpad/sk/*.trace`,
  `*.flow`, `scratchpad/sk/pv/` (bộ đọc gói `sqpv`), `scratchpad/sk/ab/` (`com.mh.a`, tự động), `scratchpad/sk/ik/` (tab Kỹ năng).
- **r2**: đọc disassembly tại địa chỉ ghi kèm. **jadx**: mã Java còn nguyên.
- **capture**: gói đã bắt. Chạy hôm nay `scratchpad/sk/scan.py` trên 921 trận lưu trong `app/cllt.db` (gói đủ byte của app, tháng 10–11)
  và dùng các mẫu trong [events/05-battle.md](../events/05-battle.md), [events/12-skills-items.md](../events/12-skills-items.md),
  [data/skills.json](../../../data/skills.json) (`s2c/30` của cả ba hệ).

Viết tắt đường dẫn remake (gốc `games/Assets/Games/`):
`SD` = `Runtime/UI/Screens/Battle/SkillDialog.cs`, `BB` = `Runtime/UI/Screens/Battle/ButtonBar.cs`,
`BSc` = `Runtime/UI/Screens/Battle/BattleScreen.cs`, `BC` = `Runtime/UI/Screens/Battle/BattleController.cs`,
`SC` = `Runtime/UI/Screens/Battle/SkillCaster.cs`, `BF` = `Core/Battle/Rules/BattleFlow.cs`, `BSS` = `Core/Skills/BattleSkillSpec.cs`,
`OB` = `Dev/OfflineBattle.cs`, `OBS` = `Dev/OfflineBattleSpec.cs`, `OBSrc` = `Dev/OfflineBattleSource.cs`, `IBS` = `Runtime/App/IBattleSource.cs`,
`MA` = `Core/Ai/MobAi.cs`, `M3` = `Core/Match3/Match3Spec.cs`, `SW` = `Runtime/UI/Screens/World/Hud/Windows/SelfWindow.cs`,
`AW` = `Runtime/UI/Screens/World/Hud/Windows/AutoWindow.cs`, `HSA` = `Runtime/UI/Screens/World/Hud/State/HudState.Auto.cs`,
`BI` = `Runtime/UI/Screens/Battle/BuffIcons.cs`.

Lớp của game (1.1.2) dùng trong bài:

| Lớp | Là gì | Trường đã gỡ hôm nay |
|---|---|---|
| `com.mh.sqoo` | định nghĩa một kỹ năng (bảng tĩnh `sqoo.j[]`, từ `s2c/30`) | `a` mã, `b` tên, `c` = `sqnq[]` từng cấp, `d` mã kỹ năng học trước |
| `com.mh.sqnq` | một cấp của kỹ năng | `a` cấp, `b` cấp nhân vật cần, `c` điểm kỹ năng, `d` nội lực, `e` mô tả (giả lập `sqom`, trace `sqv.d7`) |
| `com.mh.sqon` | kỹ năng một nhân vật đang có | `a` mã, `f` cấp, `e` nội lực tốn (đọc ở `sqpv.a12` 0x187bca8 / 0x187c1a8) |
| `com.mh.sqcc` | một nhân vật / một bên trận | `L` = `sqon[]`; trong `s2c/22` đọc theo thứ tự `t` máu, `s` máu tối đa, `v` nội lực, `u` nội lực tối đa, `x` sức mạnh, `w` sức mạnh tối đa (`sqpv.e11` 0x1863594–0x1864d6c) |
| `com.g.e.sqv` + `com.g.t.sqex` | hộp Kỹ năng trong trận + lưới | |
| `com.g.e.sqik` + `com.g.a.sqm` + `com.mh.sqom` | tab Kỹ năng (Bản thân) + chữ chi tiết + luật nâng cấp | |
| `com.mh.a.sqc` / `com.g.b.sqa` / `com.mh.sqma.q()` | cấu hình Tự động / cửa sổ Tự động / nước đi tự chơi trong trận | `sqc.f` mã kỹ năng tự dùng, `g` bật bình máu, `h` phần trăm |
| `com.mh.sqnh` | hàm dựng gói | `g(II)` = `c2s/20`, `h(II)` = `c2s/44`, `e(II)` = `c2s/1191` |

**Bùa thử nghiệm cố ý** (không tính là lệch): `OBS:16–20` `TestBuff.On = true`, nên `OB:56` cho nội lực đầy lúc vào trận,
`OB:58` mở cả 27 kỹ năng, `OB:209–210` nhân 10 nội lực mỗi viên âm dương và nhân 5 sức mạnh mỗi trái đào. Các dòng dưới so phần
còn lại (khi tắt bùa).

## A. Ngoài trận: tab Kỹ năng (Bản thân → Kỹ năng)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| A1 | Cây kỹ năng của nhân vật | `SW:204–231` vẽ 9 ô màu trơn, không mã kỹ năng, không icon, không dữ liệu cây | cây của **hệ nhân vật**: `sqoo.j[]` từ `s2c/30` trả `c2s/30 (hệ)`; mã `1000 × hệ + i`, i = 0…8; học trước: 1, 3, 6 cần 0; 2 cần 1; 4 cần 3; 5 cần 4; 7 cần 6; 8 cần 7 | `sqik.a5` 0x2cedf74–0x2cee104 đọc `sqcc.f` (nhân vật) và `sqoo.j`; `s2c/30` | trace + capture (`data/skills.json`) | ❌ |
| A2 | Chữ "Điểm kỹ năng: N" | `SW:208` `"Điểm kỹ năng: " + s.SkillPoints` | chuỗi `"Điểm kỹ năng: "` của `com.g.e.sqik`; số từ đuôi `s2c/9`, sau đó `s2c/1191` | `sqik` register 0x2cf8570 | jadx + capture (E1, K1) | ✅ |
| A3 | Chạm một ô | `SW:229` ô `raycastTarget = false`, chỉ có lời nhắc `SW:210` "Chọn kỹ năng để xem chi tiết." | chọn ô `sqik.a3(int)` rồi vẽ chi tiết bằng `com.g.a.sqm` (chuỗi "Cấp tối đa: ", "Chưa học", "Cấp kế tiếp: ", "Điều kiện để học", "+ Phải học: ") | `sqik.a3` 0x2ceaf4c, `sqm` register 0x2765600 | trace + strref | ❌ |
| A4 | Nội dung chi tiết | không có | tên; "Cấp tối đa: 20"; "Cấp hiện tại" + mô tả + "- Tiêu hao nội lực: d/25 thành nội lực"; "Cấp kế tiếp" (hoặc "Chưa học") + mô tả cấp sau; "Điều kiện để học", "+ Nhân vật đạt cấp: b", "+ Phải học: tên", "+ Tiêu hao: c điểm kỹ năng" | `com.g.a.sqm.a2` 0x275138c | strref + ảnh E1 ([12#bảng-chi-tiết](../events/12-skills-items.md#bảng-chi-tiết-kỹ-năng)) | ❌ |
| A5 | Nút "Nâng cấp" | không có nút, không gửi gói | đủ điều kiện thì `sqnh.b().e(mã, 1)` = **`c2s/1191 (i32 mã; i32 1)`**, không hộp hỏi lại; server trả `s2c/10` kiểu 32 (cấp mọi kỹ năng) và `s2c/1191` (điểm tiềm năng, điểm kỹ năng) | gọi `e(II)` 0x2cf0c48, số 1 đặt ở 0x2cf0b64 (`mov w8, 1`); opcode 1191 trong `sqnh.e` 0x161fae8 | trace + r2 + capture (K1 `00000fa0 00000001`) | ❌ |
| A6 | Kiểm tra trước khi gửi | không có | `sqom.a(sqoo[], sqon[], ô, cấp NV, điểm)` trả mã: 0 được, 1 ô sai, 3 đã tối đa, 2 chưa học kỹ năng trước, 4 thiếu cấp nhân vật (`c[f].b`), 5 thiếu điểm (`c[f].c`). Thứ tự kiểm: ~~1 → 3 → 2 → 4 → 5~~ **1 → 2 (chỉ khi chưa học, `f = 0`) → 3 → 4 → 5**; mã học trước không có trong cây cũng trả 1 (sửa giá trị sau bước 3) | `sqom.a2` 0x1719f30 | giả lập (`sqom2.py`, 16 ca; bước 3: `settle0105/sqom.py`, 19 ca) | ❌ |
| A7 | Câu báo khi không được | không có | 3 "Kỹ năng đã đạt cấp tối đa!"; 2 "Cần phải học kỹ năng " + tên + " trước!"; 4 "Yêu cầu nhân vật đạt cấp " + b; 5 "Cần " + c + " điểm kỹ năng!" (hiện bằng toast tĩnh `a(String)`) | `sqik.a5` 0x2cef5e4, 0x2cefd28–0x2cf1b50 | trace | ❌ |
| A8 | Bảng điều kiện từng cấp | không có trong `games/` (`BSS` chỉ có mã, tên, nội lực) | theo đuôi mã 0…8 (sửa giá trị sau bước 3): cấp NV cần ở cấp 1 = 2, 10, 32, 10, 32, 60, 10, 32, 60, +5 mỗi cấp; điểm = 1, 2, 3, 2, 3, 4, 2, 3, 4 ở cấp 1–10, +1 từ cấp 11 tới 20; nội lực 25, 50, 75, 50, 75, 100, 50, 75, 100, không đổi theo cấp; 20 cấp; giống nhau ở cả ba hệ | `sqnq.b`, `sqnq.c` | capture (`data/skills.json`, 27 × 20 cấp) | ❌ |
| A9 | Kỹ năng ngoài hệ | không áp dụng | server trả cây của hệ được xin (`c2s/30 (2)` cho cây Lôi cả khi nhân vật Hỏa), app chỉ xin hệ nhân vật | | capture (NhanVatA, K1) | ✅ → ❓ (sửa sau bước 3: phần client chưa chứng minh) |

## B. Ngoài trận: cửa sổ Tự động, "Kỹ năng tự dùng khi đủ nội lực"

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| B1 | Mặc định | `HSA:19–21` kỹ năng −1, bình máu bật, 30 % | `com.mh.a.sqc`: `f = -1`, `g = true`, `h = 30` (hằng `a = 1`, `b = 100`, `c = 30`) | jadx `com/mh/a/sqc.java` | jadx | ✅ |
| B2 | Dải kỹ năng lấy từ đâu | `HSA:16` cứng `{2000, 2001, 2002, 2003, 2004, 2006, 2007}` (dữ liệu giả theo ảnh p18) | mọi `sqon` của nhân vật (`sqcc.f.L`) có `f ≥ 1`, theo thứ tự danh sách | `sqa.g4` 0x27a1314–0x27a1730 | trace | ❌ |
| B3 | Lưu lựa chọn | `AW:50` lưu **chỉ số** trong dải, chạm lại thì bỏ | lưu **mã kỹ năng**: `sqc.b(mã)` = `f == mã ? -1 : mã`; ô tích sáng khi `sqc.f == sqon.a` | `com.g.b.sqe.clicked` 0x2795fdc → `sqc.b4` 0x19d27b8; `g4` 0x27a331c | giả lập (`sqcb.py`) + trace | ❌ |
| B4 | Chưa học kỹ năng nào | `AW:57` hiện chữ nhưng giữ `AutoSkill` cũ | `sqc.f = -1` rồi chữ "Chưa học kỹ năng nào." | `g4` 0x27a4f3c, 0x27a50b4 | trace | ❌ |
| B5 | Dòng chú thích | `AW:98–99` "Đã chọn: kỹ năng " + (chỉ số + 1) | "Đã chọn: " + tên + ", cần " + `sqol.a(e)` + " thành nội lực." ; không chọn: "Không dùng kỹ năng (chạm vào một kỹ năng để chọn)." | `sqa.h5` 0x27a57c8 (chuỗi 0x27a7dc0, 0x27a82dc, 0x27a8bb8, 0x27a93c8) | trace (thứ tự ghép đọc theo chuỗi) | ❌ |
| B6 | Ngưỡng bình máu | `AW:59–63` chỉ lưu, không dùng ở đâu | dùng khi `g && max > 0 && hp × 100 < max × h` (29/100 → dùng, 30/100 → không) | `com.mh.a.sqa.a14` 0x19b17c0 | giả lập (`pot.py`, 8 ca) | ❌ |

## C. Trong trận: nút và hộp Kỹ năng (hành vi)

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| C1 | Bấm nút khi tối | `BSc:107–116` toast `"Chưa tới lượt của bạn."` | cùng chuỗi, `sqad.a1` | 0x3681a2c, chuỗi ở register `sqad` 0x36942b0 | strref + r2 | ✅ |
| C2 | Khi nào nút sáng | `BC:133` sáng khi `side == 0` (lượt mình), cả lúc bàn còn rơi | `sqdk.b(mã, q)`: chỉ sáng khi `sqad.q == 2`; ai đặt `q` chưa gỡ | `sqdk.b` 0x38166d8, `sqad.a16` 0x3692f1c | r2 ([battle-skills](../battle-skills.md#nút-và-hộp-kỹ-năng)); 03/12: trace mọi hàm của `sqad` (`captures/evidence-static-rea/sr-hud/jni/sqad_*`), chỉ `sqad.a2` ghi `q` (SetIntField 0x3682de4), giá trị `sqdk.a(sqdm)` 0x36834bc với `sqlf.w` (`sqmb`): `sqmb.t()` = `sqdk.a(z1, z2, g)`, `z2` = `sqma.e()` = `j == 0 && f == 8 && !A` (lượt mình, trạng thái 8, chưa hết trận). Bàn còn rơi (trạng thái ≠ 8) thì nút tắt. Remake `BattleController.ButtonMode` sáng khi `Flow.AcceptsInput` = `State == Input && Side == 0 && !Ended`: cùng điều kiện | ✅ (03/12; trước: ❓) |
| C3 | Trận cấm kỹ năng | không có (`BattleStart` không có kiểu trận) | `sqmb.g == 9` thì không mở hộp, hiện "Kiểu quyết đấu: Không chơi Tuyệt Chiêu" | `sqmx.a81` 0x1497584 (`cmp w8, 9`) | r2 | ❌ |
| C4 | Danh sách và thứ tự | `SD:17` mọi `id > 0` của `Fighter.Skills`, giữ thứ tự | 9 mã của `s2c/22` bỏ `-1` (`cmn w8, 1`), theo thứ tự gói; lưới chỉ đếm `sqon.f ≥ 1` | `sqpv.e11` 0x1867258; `sqex.a6` 0x38c1074 | trace + r2 + capture (88 `s2c/22`) | ✅ |
| C5 | Ô chọn sẵn | `SD:95` `Select(0)` | `show` đặt `sqv.c = 0` | `sqv.show10` 0x2891250 | trace | ✅ |
| C6 | Nội lực hiện dưới lưới | `SD:75` `"Tiêu hao nội lực: " + Cost/25 + " thành nội lực"`, `BSS:9` `{25, 50, 75, 50, 75, 100, 50, 75, 100}` theo `mã % 1000` | `sqoo.c[f − 1].d` qua `sqol.b`; `sqol.a(v) = v / 25` (25→1, 30→1, 100→4); `d` của cả 27 × 20 cấp đúng bằng bảng của remake | `sqv.d7` 0x288e858 (`sub w8, w8, 1`), `sqol.a1` 0x1718a00 | trace + giả lập + capture | ✅ |
| C7 | Dòng mô tả | không có (`SD:63–64` chỉ tên và nội lực) | dòng thứ ba = mô tả cấp hiện tại `sqnq.e`, vẽ regular16 đen | `sqv.d7` 0x288f8d0 → `sqex.draw13` 0x38ce7fc | trace | ❌ |
| C8 | Ô xám | `SD:82` `Mana < Cost(id)` | `sqcc.v < sqon.e`; `v` = nội lực hiện tại (thứ ba trong khối `s2c/22` sau máu), `e` = nội lực tốn trong gói (`s2c/9`: `000003e8 00000001 00000019` → e = 25) | `sqex.draw13` 0x38caf9c / 0x38cb134; `sqpv.e11` 0x1863f74; `sqpv.a12` 0x187c1a8 | trace + capture | ✅ |
| C9 | Chạm ô khác | `SD:89` chỉ chọn, đổi chữ | chỉ chọn (`sqv.c`, chữ `d7`) | `sqv.a5` 0x288a9f4 | trace | ✅ |
| C10 | Chạm lại ô đang chọn | `SD:90–91` thiếu nội lực: thôi; đủ: gọi `use(id)`, **chỉ đóng hộp khi `use` trả true** | thiếu: thôi, không báo; đủ: ~~đóng hộp trước rồi `listener.d`~~ **`listener.d(mã, 999999)` trước, rồi `f()` = `a(−240181, false)` + `hide`** (sửa giá trị sau bước 3, giả lập) | `sqv.e8` 0x28901d0 (`b.ge`), 0x28904f8, 0x289097c; `f9` 0x2890d44 / 0x2890f34 | trace + r2 | ❌ |
| C11 | Xác nhận, chọn mục tiêu, hồi chiêu | không có | không có (không chuỗi hỏi lại, server chọn ô mục tiêu) | `sqv.e8` | trace + capture | ✅ |
| C12 | Trừ nội lực phía client khi gửi | `BF:134–143` không đổi nội lực, chờ kết quả | sau khi gửi chỉ `sqnc.o += 1`, `q = 5`, `r = true`; nội lực đổi theo gói trả | `sqnc.d39` 0x151f4c8, 0x151f714, 0x151fb10 | trace | ✅ |
| C13 | Cổng phía bộ điều khiển | `BF:83, 136` chỉ nhận khi `State == Input`, lượt mình, chưa hết trận | `sqjs.a(sqnc.f, sqnc.x)`: chặn khi `x` bật hoặc trạng thái 9 / 16, mọi trạng thái khác cho qua (cổng thật là nút sáng `q == 2`) | `sqjs.a1` 0x1036dc8, gọi đầu `d39` | giả lập (`js.py`, 52 ca); 03/12: hộp chỉ mở được khi nút sáng (C2: `q == 2` ⇔ trạng thái 8, lượt mình, chưa hết trận), nên cổng `sqjs` không bao giờ gặp trạng thái khác 8 từ nút; remake chặn ở `TryCast` bằng `AcceptsInput`, cùng tập trường hợp | ✅ tương đương (03/12; trước: ❓) |
| C14 | Hộp khi trận kết thúc | hộp `_dialog` (`BSc:140`) không đóng khi hết trận hay đổi lượt | trạng thái 9 (hết trận) ẩn `sqv` và `sqm`; trạng thái 15 ẩn khi `sqmb.g == 1` | `sqnc` máy trạng thái 0x14c7c24 ([battle-screen](../battle-screen.md#máy-trạng-thái-sqnc)) | r2 | ❌ |

## D. Gói gửi và gói trả

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| D1 | `c2s/20` | `IBS:17` `UseSkill(int skill)`, chỉ nguồn offline (`OBSrc:64–70`), chưa có lớp mạng | `sqnh.b().g(mã, sqnc.o)`; `g` ghi opcode 0x14, `string uuid` (`sqnh.e`), rồi **đối số 2 (seq) trước**, đối số 1 (mã) sau → `string uuid; i32 seq; i32 mãKỹNăng`. Vào từ `listener.d(mã, 999999)` (nhánh `cmp w22, 0xf423f`) | `sqnc.d39` 0x1512c18, gọi 0x151f1f0; `sqnh.g87` 0x16320dc, 0x16324ec, 0x163267c | trace + r2 + capture (1390/1390 `c2s/20` khớp seq và mã của `s2c/20`, không byte thừa) | ❓ |
| D2 | `s2c/20`: `j` → ô bị phá, `k` → mục tiêu | `SC:45` `Plan(r.Skill, r.Side, s, r.Targets, r.Cells)`; `MoveResult.Targets` = k, `Cells` = j | `sqpv.L52`: mảng j → `sqsz.u, q`, k → `sqsz.s, r` → `a74(sqon, j, k, bên)` | 0x18cd2e4–0x18cd80c, 0x1532854 | trace ([battle-skills](../battle-skills.md#hai-danh-sách-ô-của-s2c20-vào-a74)) | ✅ |
| D3 | Bộ đọc `s2c/20` | chưa có (như mục H6 của [04](04-fighters-skills.md)) | `sqpv.L52` | 0x18cc07c | trace | ❓ |
| D4 | Nội lực, sức mạnh sau kỹ năng | `BC:162–164` gán `Hp/Mana/Power` từ đơn vị, bỏ qua `-1` | đơn vị của `s2c/20`: `stat1` = nội lực, `stat2` = sức mạnh, `-1` = không đổi | | capture (05-battle `s2c/19`, `s2c/20`; Q4 `0000000a 0000000f`) | ✅ |
| D5 | Dùng kỹ năng có hết lượt không | `BF:282` tôn trọng `ExtraTurn`, nhưng `OB:171` luôn `Finish(r, side, false)` và không đặt `r.ExtraTurn` | hết lượt, trừ khi `flags[1] ≥ 1` (chuỗi rơi ≥ 4 do ô bị phá): của mình, `flags[1] = 0` → lượt quái 944/962; `flags[1] ≥ 1` → lại lượt mình 58/58; quái `flags[1] ≥ 1` → quái đi tiếp 10/10 | | capture (`scan.py`, 921 trận) | ❌ |
| D6 | Kỹ năng của quái | `BF:215, 286` kết quả có `Skill > 0` ở lượt quái đi qua `BeginCast` | `s2c/20` trả `c2s/14` khi quái dùng kỹ năng | | capture (B1, Q2, Q4) | ✅ |

## E. Logic dùng kỹ năng trong máy chủ giả (`OfflineBattle`)

Luật phía server không đọc được từ client. Dòng nào chỉ có capture làm bằng thì ghi rõ; còn lại ❓ kèm bằng chứng cần có.

| # | Phần tử | Remake (file:line, value) | Binary / server (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| E1 | Nội lực đầu trận và tối đa | `OBS:7` 100; `OB:56` 0 (khi tắt bùa) | `s2c/22`: `v = 0`, `u = 100` | `sqpv.e11` 0x1863f74, 0x186441c | trace + capture (07, offset 42) | ✅ |
| E2 | Nội lực mỗi viên âm dương | `OBS:9` 2 | +6 cho 3 viên | | capture (05-battle, NhanVatB, Gà Điên) | ❌ (sửa sau bước 3; trước: ✅) |
| E3 | Trừ nội lực khi dùng | `OB:166` trừ đúng `Cost(id)` | Hỏa Cầu Thuật giảm tối đa 25, Hàn Lưu Thánh Thủy đúng 50 | | capture (71 lần 30–31/10, A1) | ✅ |
| E4 | Âm dương bị kỹ năng phá | `OB:158` bỏ qua kết quả `Settle`, không cộng nội lực | nội lực giảm ít hơn 25 khi ô bị phá có viên âm dương | | capture (05-battle `c2s/20`) | ❌ |
| E5 | Kiếm, tim, đào bị kỹ năng phá có tính không | không tính | chưa rõ | | cần: `s2c/20` có ô kiếm/tim bị phá kèm đơn vị đủ | ❌ (sửa sau bước 3; trước: ❓) |
| E6 | Sát thương kỹ năng | `BSS:56` cố định 62 (mình), 29 (quái) | Q9 cấp 1: 62; quái: 29, 34–39; mô tả cấp 1 ghi 11 → công thức chưa rõ | | capture (Q9, B1, Q4) | ❌ (sửa sau bước 3; trước: ❓) |
| E7 | Sức mạnh đầy và kỹ năng | `OB:167–168` không xét sức mạnh | Q9: 122 khi thanh sức mạnh đầy, 62 khi chưa (×2); có đặt lại sức mạnh về 0 không: chưa rõ | | capture (Q9) | ❌ |
| E8 | Ô bị phá theo kỹ năng | `OB:125–156` chỉ ba luật: 1001 biến 5–7 ô; mọi kỹ năng hệ 2 phá 1–3 ô ngẫu nhiên; còn lại 2 khối 2×2 | 1000, 4000: khối 2×2; 4008: 2–4 khối 2×2; 2000: ngẫu nhiên; 1006, 4006: 3×3; 2006: một hàng; 4007: 4×4; 1001: biến thành Kiếm lửa; 1002, 2001, 2003, 4001, 4003, 4005: **không phá ô** (`j = 0`) | | capture (1595 trận, 05-battle) | ❌ |
| E9 | Mục tiêu của 1000 | `OB:147–155` 2 mục tiêu = góc trên-trái, 8 ô | Q4: `k = 2`, 8 ô = hai khối 2×2 tính từ mục tiêu sang phải và xuống | | capture (Q4) | ❌ (sửa sau bước 3; trước: ✅) |
| E10 | 1001 Hỏa Kiếm Thuật | `OB:125–135` biến 5–7 ô thành Kiếm lửa, `BF:232, 257–258` không phá, hàng thành thì rơi ngay | 7–10 ô ở cấp cao (symap cấp 86), mô tả cấp 1 "5 đến 7"; không phá, hàng thành rơi ngay | | capture (5 lần, 02/11) | ❌ (sửa sau bước 3; trước: ✅) |
| E11 | Server kiểm gì khi nhận `c2s/20` | `OB:88` đã có kỹ năng, đủ nội lực, đúng lượt | chưa rõ | | cần: gửi `c2s/20` khi thiếu nội lực hoặc ngoài lượt và ghi gói trả | ❓ |
| E12 | Bùa theo lượt (1002 +tấn công 5 lượt, 2001 / 2002 6 lượt, 2004 giảm phòng thủ, 4001 hồi %, 4002 trừ năng lượng) | không tính chỉ số; biểu tượng giữ tới hết trận (`BI:28` `Remove` không ai gọi) | thời hạn theo mô tả `s2c/30`; ai gỡ biểu tượng (`sqmx.a70`) chưa tìm ra | | cần: gói khi bùa hết hạn; tìm lời gọi `sqmx.a70` | ❌ (sửa sau bước 3; trước: ❓) |
| E13 | Chờ trước khi áp kết quả kỹ năng | `BSS:65` `Open.CastWait = 20` tick | `E = sqjv.a(max(a74, m) + 10)`, `a74` theo mã, `m` = 16 chỉ với 1008 ([battle-skills](../battle-skills.md#chờ-sau-kỹ-năng-sqnca46)) | `sqnc.a46` 0x1532b90, 0x1532f3c, 0x1533364; `a74` giả lập; cổng hai bên rảnh `sqnc.w69` 0x155f904 / 0x155fcc0 trước nhánh `s2c/20` 0x156db80 | r2 + trace `w69` | ✅ phần `a46` (**đã sửa** 02/12, `BattlePacing.CastWait`, checklist 13 R6); ❌ cổng hai bên rảnh, **đã sửa** 03/12 ([battle-skills](../battle-skills.md#chờ-hai-người-rảnh-trước-kỹ-năng), `BattleFlow.RunIdle` chờ `FightersSettled`) |

## F. Quái dùng kỹ năng

Client không quyết nước của quái: gửi `c2s/14`, server trả `s2c/19` hoặc `s2c/20` (capture). Remake để việc này ở nguồn giả (`OBSrc:84–90`
→ `OB:107–114`), đúng chỗ.

| # | Phần tử | Remake (file:line, value) | Binary / server (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| F1 | Danh sách kỹ năng của quái | `OB:63, 83–84` một mã gốc theo hệ | khối quái của `s2c/22` có cả 9 mã của cây (`1000…1008`, `2000…2008`, `4000…4008`) | | capture (88 `s2c/22`) | ❌ |
| F2 | Quái dùng kỹ năng nào | luôn mã gốc | chủ yếu mã gốc, nhưng có cả 1006 (1 lần), 4006 (7 lần) trong `cllt.db`; bản 1595 trận còn thấy 4008, 2001, 2003, 2006, 4001, 4003, 4005, 4007; cách server chọn chưa rõ | | capture (`scan.py`, 05-battle) | ❌ |
| F3 | Khi nào quái dùng | `MA:86–87` nội lực ≥ giá và ngẫu nhiên < 0,5 (`M3:21`) | chưa rõ; Kẻ Gây Rối tích tới 34 rồi mới dùng 1000 | | cần: đếm nội lực quái trước mỗi lượt trong `cllt.db` (cần đọc cả `s2c/19`) | ❓ |

## G. Tự chơi trong trận (`com.mh.sqma.q()` 0x12d4684)

Nút "Tự chơi" thay nút Kỹ năng khi đang tự đánh trên bản đồ ([03](03-battle-board.md)). Mỗi lần tới lượt, `sqma.q` làm theo thứ tự dưới.

> **03/12: tự đánh của bản làm lại không còn chép bản gốc.** Người dùng quyết dùng thuật toán riêng (hai mức Thường / Thông minh, từ 16/12 chỉ còn Thông minh), chuyển từ
> bot Rust (`app/core/src/battle.rs`, `battle_actions.rs` v3): xem [auto-fight-levels.md](../auto-fight-levels.md). Bảng dưới vẫn ghi đúng cách `sqma.q` của game
> gốc làm; G4 (`com.mh.a.sqi`) **vẫn chưa gỡ**, chỉ là không còn chặn việc làm tự đánh.

| # | Phần tử | Remake (file:line, value) | Binary (value) | Địa chỉ | Cách kiểm | Khớp? |
|---|---|---|---|---|---|---|
| G1 | Ưu tiên kỹ năng | `BF:333–338` `PlayAuto` chỉ đổi viên bằng `MobAi` | trước hết `s = sqa.a(me.L, sqc.f, me.v)`; có `s` thì `listener.d(s.a, …)` = dùng kỹ năng, không làm gì khác lượt đó | 0x12d5ad4, 0x12d626c | trace | ❌ |
| G2 | Điều kiện dùng | không có | tìm `sqon` có `a == sqc.f` và `f ≥ 1`; cần `e ≥ 1` và `nội lực ≥ e` | `sqa.a11` 0x19b0910; `sqa.a12` 0x19b0ef8, 0x19b1098 | trace + r2 | ❌ |
| G3 | Bình máu | không có | không dùng kỹ năng thì xét `sqa.a(sqc.g, máu, máu tối đa, sqc.h)` (luật B6), đúng thì lấy ô bình từ `sqmb.f.K` (`sqa.a(Array)`) rồi dùng như nút Túi đồ (`c2s/44`) | 0x12d6784, 0x12d6d48, 0x12d7108 | trace + giả lập | ❌ |
| G4 | Nước đổi viên | `BF:335–337` `MobAi` trọng số mặc định, bỏ qua `AutoPieceOrder`, `AutoRows45`, `AutoHeartWhenLow` | `com.mh.a.sqi.a(bàn, …, sqs thứ tự quân, Z, Z)` rồi `sqi.a(list, Random)`; một cờ lấy từ `sqa.b(me.L, sqc.f, me.v)`; chi tiết `sqi` chưa gỡ | 0x12d8ce0, 0x12d8fcc, 0x12d9274 | trace | ❌ |
| G5 | Nhịp tự chơi | `BF:96, 428–429` `Open.AutoDelay` cố định | `com.mh.a.sqa.a6` 0x19addb0: phiên mới khi `sqfr.c` ngắt quãng, `m` = 700 + `nextInt(701)` (0x19aec90), hạn `n = max(l+m, z+150+x)` (`sqa.a7` 0x19af690), `x` = `sqg.e` 2500, `z` = giờ nhận gói kết quả (`sqsz.I`) ([battle-skills](../battle-skills.md#nhịp-tự-chơi)) | 0x12d4e50, 0x19addb0, 0x19af690, 0x19afb0c | trace + giả lập (`captures/evidence-static-rea/sr-hud/s/asqa_seq*.py`) | ❌ **đã sửa** 03/12 (`AutoDriver.NextWait`, `BattleFlowSpec.Auto`); `sqg.e` máy chủ gửi đè: [measure-todo](../measure-todo.md) |

## Đếm

- ✅ 19 · ❌ 26 · ❓ 11 (tổng 56 dòng). Bảng ❓ dưới có thêm một mục ngoài bảng (cấp `sqon.f` trong trận).
- 03/12 (REA tĩnh, [mục dưới](#rea-tĩnh-0312)): C2, C13, `sqon.f` thành ✅; E13 thêm một ❌ đã sửa; G5 ❌ đã sửa. Không còn ❓ đọc tĩnh được trong file này.

## Danh sách ❌ và cách sửa

1. **A1, A3, A4, A8**: tab Kỹ năng chưa có dữ liệu. Thêm bảng 27 kỹ năng × 20 cấp từ `data/skills.json` vào `games/` (tên, học trước,
   mỗi cấp: mô tả, điểm, cấp nhân vật, nội lực); ô thứ `i` = mã `1000 × hệ + i`; chạm ô → chi tiết theo mẫu A4. `SW:204–231`.
2. **A5, A6, A7**: thêm nút "Nâng cấp" ở `SW` → kiểm theo `sqom` (1 → 2 khi chưa học → 3 → 4 → 5; sửa sau bước 3), báo đúng câu A7, đủ thì gửi `c2s/1191 (mã, 1)`;
   nhận `s2c/10` kiểu 32 + `s2c/1191` để cập nhật cấp và `HudState.SkillPoints`. Không hộp hỏi lại.
3. **B2**: `HSA:16` → lấy danh sách từ kỹ năng nhân vật đang có cấp ≥ 1 (thứ tự `sqcc.L`), bỏ danh sách cứng.
4. **B3**: `HSA:19`, `AW:50` → lưu **mã kỹ năng** (`AutoSkill = id`), chạm lại cùng mã thì −1; ô tích sáng khi `AutoSkill == id`.
5. **B4**: `AW:57` → khi không có kỹ năng nào thì đặt `s.AutoSkill = -1`.
6. **B5**: `AW:98–99` → `"Đã chọn: " + tên + ", cần " + nộiLực/25 + " thành nội lực."`; khi −1 giữ câu "Không dùng kỹ năng (chạm vào một kỹ năng để chọn)."
7. **B6, G1, G2, G3, G4**: `BF:333–338` `PlayAuto` → theo `sqma.q`: (a) có kỹ năng tự dùng đã học, giá ≥ 1 và `Mana ≥ giá` → `TryCast(id)`;
   (b) không thì nếu bật bình và `Hp × 100 < HpMax × pct` → `TryItem(ô bình)`; (c) không thì chọn nước theo thứ tự quân của cửa sổ Tự động.
8. **C3**: thêm kiểu trận vào `BattleStart`; `BSc:140` khi kiểu = 9 thì toast "Kiểu quyết đấu: Không chơi Tuyệt Chiêu" thay vì mở hộp.
9. **C7**: `SD:63–64` → thêm dòng thứ ba: mô tả cấp hiện tại (`levels[cấp − 1].description`), cỡ 16, màu đen.
10. **C10**: `SD:91` → đóng hộp trước (`Destroy(go)`), rồi mới gọi `use(id)`, không phụ thuộc kết quả.
11. **C14**: `BC.ShowEnd` / `BSc` → đóng `_dialog` (hộp Kỹ năng, Túi đồ) khi trận kết thúc.
12. **D5**: `OB:157–171` → giữ `Outcome o = Rules.Settle(...)`, đặt `r.ExtraTurn = o.ExtraTurn` và gọi `Finish(r, side, o.ExtraTurn)`.
13. **E4**: `OB:158–166` → cộng `o.Count(Piece.YinYang) × YinYangMana` vào nội lực người dùng (kẹp `ManaMax`).
14. **E7**: `OB:167` → nếu `actor.PowerFull` thì sát thương × `PowerMultiplier` (2). Có đặt lại sức mạnh không: còn mở.
15. **E8**: `OB:125–156` → bảng theo mã: 2×2 (1000, 4000), 2–4 khối 2×2 (4008), ngẫu nhiên (2000, 2008), 3×3 (1006, 4006), hàng ngang (2006),
    4×4 (1007, 4007), 3×4 (2007), hai hàng dọc (1008), biến Kiếm lửa (1001), không phá (1002, 1003, 1004, 1005, 2001–2005, 4001–4005).
    Phần chưa thấy trong capture (1003–1005, 1007, 1008, 2002, 2004, 2005, 2007, 2008, 4002, 4004) theo mô tả `s2c/30`.
16. **F1**: `OB:63` → `Skills` của quái = 9 mã của cây hệ nó.
17. **F2**: `OB:111` → cho quái chọn trong các kỹ năng đủ nội lực, không chỉ mã gốc (cách chọn của server còn mở, F3).

## Danh sách ❓

| # | Thiếu gì | Bằng chứng sẽ chốt |
|---|---|---|
| C2 | ~~ai đặt `sqad.q` = 2~~ ✅ 03/12: `sqad.a2` 0x3682de4, `q == 2` ⇔ `sqma.e()` | |
| C13 | ~~remake chặt hơn binary~~ ✅ 03/12: nút chỉ sáng ở trạng thái 8, hai bên tương đương | |
| D1 | chưa có lớp mạng | khi nối server: dựng `c2s/20` = `uuid; seq; mã` (seq = seq của gói `s2c/19`/`s2c/24` gần nhất, như `sqnc.o`) |
| D3 | chưa có bộ đọc `s2c/20` | dựng theo `sqpv.L52`, đối chiếu mẫu B1, Q4 |
| E5 | viên khác bị kỹ năng phá có tính cho người dùng không | `s2c/20` với ô kiếm/tim/đào bị phá, so đơn vị |
| E6 | công thức sát thương kỹ năng theo cấp | nhiều `s2c/20` của một kỹ năng ở các cấp khác nhau, kèm chỉ số nhân vật (`s2c/9`) |
| E11 | server kiểm gì với `c2s/20` | gửi thử khi thiếu nội lực / ngoài lượt bằng bot TS và ghi gói trả |
| E12 | thời hạn bùa, ai gỡ biểu tượng | gói lúc bùa hết hạn; tìm lời gọi `sqmx.a70` ngoài `sqmx` |
| E13 | ~~chờ bao nhiêu tick~~ ✅ 03/12: `a46` + cổng hai bên rảnh trong `w69` (đã sửa) | |
| F3 | khi nào quái dùng kỹ năng | đếm nội lực quái (đọc cả `s2c/19`) trước mỗi lần dùng trong `cllt.db` |
| G5 | ~~nhịp tự chơi~~ ❌ đã sửa 03/12; còn `sqg.e` máy chủ gửi đè | bắt gói / Frida đọc `sqf.f.e` ([measure-todo](../measure-todo.md)) |
| — | ~~cấp `sqon.f` lấy từ đâu~~ ✅ 03/12: `s2c/10` kiểu 32 (`sqpv.f13` 0x1882038) → `sqgb.a(sqon[])` → `com.f.sqa.a(sqon[])` đặt `sqin.f.L` | |

## Cần quay video/điện thoại

- Bản thân → Kỹ năng: chạm một kỹ năng đã học, một chưa học, bấm Nâng cấp khi thiếu điểm / thiếu cấp / chưa học kỹ năng trước / đã tối đa:
  chụp câu báo (A7) và chi tiết (A4).
- Trong trận: mở hộp Kỹ năng khi bàn còn đang rơi (C2, C13); để hết giờ khi hộp đang mở (hộp có tự đóng không, C14).
- Một trận dùng kỹ năng khi thanh sức mạnh đầy, xem thanh có về 0 không (E7).
- Bật Tự động có chọn kỹ năng: xem trong trận nhân vật dùng kỹ năng ngay khi đủ nội lực và uống bình khi dưới ngưỡng (G1, G3).
- Cửa sổ Tự động với nhân vật đã học vài kỹ năng: chụp dòng "Đã chọn: …" (B5).

## Đối chiếu Codex (bước 3)

Ngày 01/12. Codex (`gpt-6.1-terra`, xhigh, sandbox chỉ đọc) đọc lại vùng này **mù**: chỉ nhận danh sách #, phần tử, file:line của
remake, không thấy cột binary, địa chỉ, kết luận, không mở checklist này và `gameplay-review.md`. Bốn lô: tab Kỹ năng (A), Tự động
(B, G), hộp Kỹ năng + gói + lượt (C, D), máy chủ giả + quái (E, F). Đề và kết quả ở
`scratchpad/codex-blind/prompt05-*.md`, `05-b-auto.md`, `05-d-offline-mob.md`; script phân xử ở `scratchpad/s3/`.

**Lô A và lô C**: lượt đầu (01/12 sáng) cả hai hỏng giữa chừng vì `503 Usage storage is busy`. **Lượt chạy lại (01/12)**: hai lô chạy
đủ, đề mù viết lại (tên phần tử trung tính, không có giá trị/địa chỉ/kết luận của Claude, báo trước `docs/app` có thể sai, cho dùng
`app/cllt.db` chỉ đọc và `data/skills.json`). Codex chạy với `-s workspace-write -C` trỏ vào bản sao công cụ trong scratchpad
(`codex-ws/`, `TMPDIR` ghi được), không ghi vào repo. Đề và kết quả: scratchpad `codex-blind/prompt-05{a,c}.md`,
`codex-blind/result-05{a,c}.md`; kịch bản phân xử: scratchpad `settle0105/` (lớp `EmuX` thêm `bastore`/`baload`/`create_array_value`
và `Math.round`).

**Đếm lượt chạy lại (29 dòng A, C, D)**: cùng kết luận 16 dòng (A6 và A8 cùng ❌ nhưng Codex đúng giá trị hơn; C10 cùng ❌, Claude đúng
giá trị). Codex ❓ ở chỗ Claude đã có kết luận: 10 dòng (A9, C1, C3, C5, C11, C12, C14, D2, D4, D6), Codex không phản bác dòng nào; C1, C3
tôi trace lại và giữ; A9 tôi không chứng minh được phần client nên đổi thành ❓. Khác kết luận 3 dòng: A2, C4, D1, cả ba giữ kết luận của Claude (lý do ở cột Phân xử).

Lượt đầu, đếm trên 27 dòng Codex đã trả (B, G, E, F): **18 cùng kết luận, 9 khác** (B5, E2, E3, E5, E6, E9, E10, E11, E12). Trong 18 dòng cùng
kết luận có 3 dòng lệch giá trị binary (B6, E7, E8), đã sửa ở cột Phân xử. Ngoài ra kiểm lại C10 (lô C) thì thứ tự gọi của binary
ngược với bảng gốc.

| # | Claude | Codex | Phân xử |
|---|---|---|---|
| A1 | ❌ | ❌ (tab đọc `sqin.j` và `sqcc.L`; capture: 1000–1008, 2000–2008, 4000–4008, học trước 0→1→2, 0→3→4→5, 0→6→7→8) | ❌, khớp cả giá trị. |
| A2 | ✅ | ❌ (chữ khớp, nhưng số trong remake chỉ là số giả `MockWorld.cs:66`) | **Giữ ✅.** Trace `sqik.draw` 0x2cf5c00: `"Điểm kỹ năng: "` (cs[27], 0x2cf73d8) + `sqcc.R` của nhân vật (`GetIntField R` 0x2cf768c). Remake ghép đúng chữ với `HudState.SkillPoints`. Đúng là chưa có gì cập nhật `SkillPoints` ngoài `MockWorld`; việc đó thuộc A5 (nhận `s2c/1191`), đã nằm trong mục sửa 2. |
| A3 | ❌ | ❌ (`sqil.a` 0x2cea1e0 → `sqik.a(int)` 0x2ceaf4c) | ❌, khớp. |
| A4 | ❌ | ❌ (cùng danh sách chuỗi của `sqm.a` 0x275138c; thứ tự đủ ❓) | ❌, khớp. Thứ tự dòng theo strref + ảnh E1 của bước 1–2. |
| A5 | ❌ | ❌ (`c2s/1191 (mã, 1)`: `mov w8, 1` 0x2cf0b64, `mov w4, 0x4a7` 0x161fae8; hộp hỏi lại và gói trả ❓) | ❌, khớp cả giá trị. Gói trả theo capture K1, E1 của bước 1–2. |
| A6 | ❌ (thứ tự 1 → 3 → 2 → 4 → 5) | ❌ (thứ tự: sai ô → học trước (chỉ khi chưa học) → tối đa → cấp → điểm) | **❌, Codex đúng thứ tự.** Giả lập lại `sqom.a(sqoo[], sqon[], ô, cấp, điểm)` 0x1719f30 (`settle0105/sqom.py`, 19 ca, `sqon[]` song song với `sqoo[]`): chưa học + kỹ năng trước chưa học + 0 cấp → **2** (không phải 3); đã học 1/2 cấp + kỹ năng trước chưa học → 0 (học trước chỉ xét khi `f = 0`); đã học tối đa → 3; thiếu cấp → 4 (cả khi thiếu điểm); thiếu điểm → 5; ô ngoài mảng → 1; mã học trước không có trong cây → 1; học trước −1 → bỏ qua. Thứ tự đúng: 1 → 2 (khi `f = 0`) → 3 → 4 → 5. Dòng A6 gốc đã sửa. |
| A7 | ❌ | ❌ (cùng bốn câu; đuôi câu cấp và bảng mã → câu ❓) | ❌, khớp. |
| A8 | ❌ | ❌ (theo đuôi mã 0…8: cấp NV cấp 1 = 2, 10, 32, 10, 32, 60, 10, 32, 60, +5 mỗi cấp; điểm 1, 2, 3, 2, 3, 4, 2, 3, 4, **+1 từ cấp 11**; nội lực 25, 50, 75, 50, 75, 100, 50, 75, 100 mọi cấp) | **❌, Codex chính xác hơn.** Đếm lại `data/skills.json` (27 × 20 cấp): đúng như Codex ở cả ba hệ; điểm tăng 1 ở cấp 11 và giữ tới cấp 20. Bảng gốc của Claude ("2 / 10 / 32 / 60", "1 / 2 / 3 / 4") là theo độ sâu của nhánh, không theo đuôi mã. Dòng A8 gốc đã sửa. |
| A9 | ✅ | ❓ (tab đọc `sqcc.L` và bảng định nghĩa chung; chưa chứng minh client xin cây hệ nào) | **❓ (sửa sau bước 3), Codex đúng là chưa đủ bằng chứng.** Phần server (trả cây của hệ được xin, kể cả hệ khác hệ nhân vật) có capture (NhanVatA, K1). Phần client "chỉ xin hệ nhân vật" chỉ dựa trên một mẫu NhanVatB (Hỏa, gửi `01`), không tách được "hệ nhân vật" với "luôn 1". Nơi gọi hàm dựng `c2s/30` `sqnh.e(I)` 0x161d7ac chưa tìm ra: đã quét JNI trace 35 trong 113 lớp có chuỗi `com.mh.sqnh` (cả `sqpv`, `sqik`, `sqne`, `sqrn`, `sqro`, `sqrv`, `squa`, `com.f.sqa`, `MyGame2D`, `sqpp`, `sqnc`), mọi lời gọi `e(I)V` tìm được đều là của lớp khác (`sqci`, `sqaf`, widget). Cần: quét nốt 78 lớp còn lại (`settle0105/findnh.sh`) hoặc Frida móc `sqnh.e(I)` lúc đăng nhập một nick hệ Lôi/Thủy. |
| B1 | ✅ | ✅ | ✅ |
| B2 | ❌ | ❌ | ❌ |
| B3 | ❌ | ❌ | ❌ |
| B4 | ❌ | ❌ | ❌ |
| B5 | ❌ | ❓ (chỉ có danh sách chuỗi, chưa chứng minh thứ tự ghép) | ❌. Giả lập `sqa.h()` 0x27a57c8 (`s3/h5c.py`, `sqc.b()` = `f ≥ 0` giả lập ở 0x19d2420): chọn 1000 cấp 3 → `"Đã chọn: DefName1000, cần 6 thành nội lực."`; không chọn hoặc mã không có trong `sqcc.L` → `"Không dùng kỹ năng (chạm vào một kỹ năng để chọn)."`. Tên là `sqoo.b` của bảng `sqin.j` (thiếu bảng thì `sqon.b`); số là `sqol.a(sqoo.c[f−1].d)` (thiếu bảng thì `sqon.e`); số = 0 thì bỏ cả đoạn `", cần … thành nội lực"` (`"Đã chọn: tên."`). Thứ tự của Claude đúng. |
| B6 | ❌ | ❌ | ❌, thêm một điều kiện Codex tìm ra: `sqa.a(ZIII)` còn đọc static `com.mh.a.sqa.j`, `j = true` thì luôn trả false (giả lập `s3/pot3.py`: 29/100/30 → 1 khi `j = 0`, → 0 khi `j = 1`). `j` được đặt true bởi `sqa.g()` 0x19b1ad0 (`SetStaticBooleanField j = 1` ở 0x19b1c3c), mà `sqma.q` gọi ở 0x12d6e84 ngay trong nhánh bình máu; đặt lại false ở `sqa.a(Z)` 0x19ac9b4 và `sqa.a()` 0x19ad168. Nơi gọi hai hàm đặt lại: chưa tìm (❓, xem dưới). |
| C1 | ✅ | ❓ (không tìm ra chỗ báo) | **Giữ ✅.** Trace `sqad.a1(int)` 0x3681a2c: hỏi `sqdk.b(II)` (0x3682158), không được thì `sqr.a("Chưa tới lượt của bạn.")` (cs[7], 0x36828b0). |
| C2 | ❓ | ❓ | Khớp, vẫn mở. |
| C3 | ❌ | ❓ (Codex đọc nhầm sang `sqjs.a`) | **Giữ ❌.** Trace `sqmx.a81` 0x1496d00: đọc byte tĩnh `g` (0x1497558), `cmp w8, 9` (0x1497584) → toast cs[107] `"Kiểu quyết đấu: Không chơi Tuyệt Chiêu"` (0x1497a5c); không thì dựng và mở `sqv` (0x149816c). |
| C4 | ✅ | ❌ (khi tắt bùa, trận giả chỉ có kỹ năng gốc) | **Giữ ✅ cho hộp.** Cách hộp lọc và giữ thứ tự khớp (Codex cũng thấy lọc `f < 1` ở 0x38c1074, 0x38c49a8). Chỗ Codex nêu là dữ liệu của trận giả (`OB:58`), đã là ❌ N1. |
| C5 | ✅ | ❓ (thấy ghi `c = 0` ở 0x2889b04) | Codex không phản bác. Giữ ✅. |
| C6 | ✅ | ✅ (`sqol.a` chia 25 bằng `0x51eb851f`; nội lực theo cấp khớp `data/skills.json`) | Khớp. |
| C7 | ❌ | ❌ (mô tả cấp đọc ở 0x288f470, gọi ba chuỗi 0x288f8d0) | ❌, khớp. |
| C8 | ✅ | ✅ (`v` so `e`, 0x38caf9c / 0x38cb134) | Khớp. |
| C9 | ✅ | ✅ | Khớp. |
| C10 | ❌ (gọi `listener.d` trước, rồi đóng) | ❌ (đóng trước rồi gọi) | **Giữ giá trị của Claude.** Giả lập lại `sqv.e8` 0x288f99c (`settle0105`, móc `c()` trả `sqon{a 1000, e 25}`): v = 10 → chỉ `c()`; v = 25, 40 → `sqfx.d(1000, 999999)` (LR 0x2890980) **rồi** `sqv.f()` (LR 0x28904fc). Codex đọc theo thứ tự địa chỉ, nhưng mã bị làm phẳng nên khối 0x28904f8 chạy sau. |
| C11 | ✅ | ❓ (không có hỏi lại, không chọn mục tiêu trong nhánh này; hồi chiêu ở chỗ khác ❓) | Codex không phản bác. Giữ ✅. |
| C12 | ✅ | ❓ | Codex không phản bác. Giữ ✅. |
| C13 | ❓ | ❓ | Khớp, vẫn mở. |
| C14 | ❌ | ❓ | Codex không phản bác. Giữ ❌. |
| D1 | ❓ | ❌ (remake không gửi gói nào) | **Giữ ❓.** Giá trị hai bên trùng: opcode 20, `string uuid; i32 seq; i32 mã` (Codex: `sqnh.g(int,int)` 0x1631dc4, ghi đối số 2 trước đối số 1). `games/` chưa có lớp mạng nào (không có socket; `game-server/` dùng bộ opcode riêng), nên chưa có gì để so; như D3. |
| D2 | ✅ | ❓ | Codex không phản bác. Giữ ✅. |
| D3 | ❓ | ❓ | Khớp. |
| D4 | ✅ | ❓ | Codex không phản bác. Giữ ✅. |
| D5 | ❌ | ❌ (capture: `battle_data` 26 lại lượt mình sau kỹ năng 2000, 35 quái đi tiếp) | ❌, khớp. |
| D6 | ✅ | ❓ | Codex không phản bác. Giữ ✅. |
| E1 | ✅ | ✅ | ✅ |
| E2 | ✅ | ❌ | ❌. Phát lại 921 trận (`s3/e2.ts`), nước đổi có đúng 3 âm dương và nội lực chưa chạm trần: NhanVatB +8 (509 lần) / +6 (133), NhanVatC +14 (911) / +15 (101), NhanVatD +13…+19, quái +6…+18. Nội lực mỗi viên khác nhau theo nhân vật, không phải 2 cố định; bằng chứng "+6 cho 3 viên" của Claude chỉ là một mẫu. Công thức theo chỉ số: ❓. |
| E3 | ✅ | ❌ | ✅. Codex gộp E4 vào đây. Tách riêng: lần dùng không phá viên âm dương nào (`cleared[2] = 0`, phát lại, 0 lệch) thì nội lực giảm **đúng 25** ở cả 469/469 lần của 1000, 2000, 4000 (`s3/e4.ts`); 4001 giảm đúng 50 (64→14, không phá ô). Trừ đúng `Cost` là khớp. |
| E4 | ❌ | ❌ | ❌ (`s3/e4.ts`: có âm dương bị phá thì nội lực giảm ít hơn 25 hoặc tăng, ví dụ 1000 phá 2 viên: −10 ở 11 lần) |
| E5 | ❓ | ❌ | ❌. Phát lại mọi `s2c/20` (trừ 4001): có tim trong các viên bị phá (kể cả chuỗi rơi) thì máu người dùng tăng 856/1056 lần (200 lần còn lại chưa xét máu đầy hay không), không có tim thì máu **không** đổi 593/593; có đào thì sức mạnh tăng 1022/1072 (còn lại về 0 vì đang đầy). Remake bỏ cả kết quả `Settle`. |
| E6 | ❓ | ❌ | ❌ (giá trị cố định chắc chắn sai: 1000 của mình 37–208 khi chưa đầy sức mạnh, 106 lần; quái 1000 55–202), công thức vẫn ❓ |
| E7 | ❌ | ❌ | ❌, sửa giá trị: không phải "×2 cả đòn". Thanh sức mạnh đầy trước khi dùng: sát thương lớn hơn (tỉ số với lần chưa đầy trong cùng trận: trung vị 1,88, dao động 1,33–2,15 ở 1000; Codex: 455 với 202 cùng trận, cùng 1 kiếm), và sức mạnh **về 0** sau đòn (87/88 lần; lần còn lại là 4001 hồi máu, giữ 100). Công thức nhân: ❓ (gắn với E6). |
| E8 | ❌ | ❌ | ❌, sửa giá trị (đếm lại trên 921 trận, `s3/e8.py`, Codex cùng số): 1000, 4000 = một khối 2×2 **mỗi mục tiêu**, 1–2 mục tiêu (1000: 95 lần 1 mục tiêu, 73 lần 2); 1006, 4006 = 3×3 mỗi mục tiêu, 1–2 mục tiêu; 2006 = **một hàng ngang đủ 8 ô mỗi mục tiêu** (mục tiêu ở cột 0), 2 hàng 73 lần, 1 hàng 5 lần; 2000 = ngẫu nhiên, không mục tiêu, số ô theo người dùng (NhanVatC 3–7, NhanVatE 1–4, quái 1–3); 1001 = 6 ô biến (1 lần); 2003, 4001, 4003 = không phá ô. 4007, 4008, 2001, 4005 chỉ có trong bảng 1 595 trận của [05-battle](../events/05-battle.md) (02/11), `cllt.db` hiện không còn; cách phá của chúng chưa kiểm lại hình dạng (bảng đó chỉ kiểm "áp vào bàn khớp"). |
| E9 | ✅ | ❌ | ❌. Remake luôn 2 mục tiêu; capture 1000 có 1 mục tiêu 95/168 lần, 2 mục tiêu 73/168; mọi lần ô bị phá = hợp các khối 2×2 tính từ mục tiêu (168/168). |
| E10 | ✅ | ❌ | ❌. Biến ô và rơi ngay thì khớp, nhưng mô tả `s2c/30` của 1001 ghi "có 51% cơ hội đi tiếp 1 lượt" (cấp 1, tới 60% ở cấp 20, `data/skills.json`) và lần dùng duy nhất trong `cllt.db` có `flags[1] = 1` (lần đó có chuỗi rơi 11 viên, nên chưa tách được do 51 % hay do chuỗi ≥ 4); remake `OB:171` luôn `Finish(r, side, false)`. Phần ❌ dựa trên chữ của server trong `s2c/30` (cùng câu mà remake đã lấy "5 đến 7"); tỉ lệ thật: ❓ (1 mẫu). |
| E11 | ❓ | ❌/❓ | ❓ (Codex chỉ ra trận tính giờ nhận hai nước liền không cần `s2c/24`; đó là chuyện kiểu trận, không chứng minh server kiểm gì với `c2s/20`) |
| E12 | ❓ | ❌/❓ | ❌ một phần: 4001 của quái **hồi máu, không gây sát thương** (8/8 lần, đơn vị người dùng `dmg = −1`, máu tăng, không phá ô), remake gây 62/29 với mọi kỹ năng. Thời hạn bùa và ai gỡ biểu tượng vẫn ❓. |
| E13 | ❓ | ❓ | ❓ |
| F1 | ❌ | ❌ | ❌ |
| F2 | ❌ | ❌ | ❌ |
| F3 | ❓ | ❓ | ❓ (Codex: nội lực ≥ 25 thì 266 lần dùng / 145 lần đổi viên, < 25 thì 0 lần dùng; gộp nhiều quái, chưa đủ chốt luật) |
| G1 | ❌ | ❌ | ❌ |
| G2 | ❌ | ❌ | ❌ |
| G3 | ❌ | ❌ | ❌ (kèm cờ `sqa.j` của B6: tự uống bình xong thì không uống nữa tới khi `j` được đặt lại) |
| G4 | ❌ | ❌ | ❌ |
| G5 | ❓ | ❓ | ❓ (Codex: `sqa.a(JJIJ)Z` 0x19addb0 gọi `Random.nextInt(701)` ở 0x19aec90; công thức đủ còn mở) |

Các dòng gốc có kết luận đổi được ghi "(sửa sau bước 3)": E2, E5, E6, E9, E10, E12 (lượt đầu) và A9 (lượt chạy lại; A6, A8, C10 chỉ
sửa giá trị). Đếm sau lượt đầu: ✅ 16 · ❌ 32 · ❓ 8. **Đếm sau lượt chạy lại: ✅ 15 · ❌ 32 · ❓ 9** (56 dòng).

### ❌ mới do Codex tìm, đã kiểm

| # | Phần tử | Remake | Binary / capture | Bằng chứng |
|---|---|---|---|---|
| N1 | Kỹ năng của người chơi trong trận giả khi tắt bùa | `OB:58` chỉ `{ hệ × 1000 }` (kỹ năng gốc) | khối người chơi của `s2c/22` có các kỹ năng đã học (9 ô, `-1` = chưa học) | `s3/nf.py`: 898/921 trận có hơn một kỹ năng trong khối người chơi (Codex cùng số; ví dụ `battle_data.id` 234: 1000, 1001, 1003, 1006) |
| N2 | Cờ "đã tự uống bình" (bổ sung B6, G3) | không có | `sqa.a(ZIII)` 0x19b17c0 trả false khi static `com.mh.a.sqa.j` = true; `sqma.q` gọi `sqa.g()` (đặt `j = true`, 0x19b1c3c) ở 0x12d6e84 trong nhánh bình máu | giả lập `s3/pot3.py`; trace `sqa.*` (SetStaticBooleanField). Đặt lại `j = false` ở `sqa.a(Z)` 0x19ac548 và `sqa.a()` 0x19acdfc; ai gọi hai hàm này (đầu trận?) còn ❓ |

### Danh sách ❌ cuối cùng (sẵn để sửa)

Remake file:line → giá trị binary, kèm địa chỉ hoặc bằng chứng. Chữ đậm là chỗ khác danh sách sửa ở trên.

1. **A1, A3, A4, A8** `SW:204–231`, `BSS` → cây của hệ nhân vật (client xin hệ nào: ❓, xem A9), mã `1000 × hệ + i` (i = 0…8), học trước 1, 3, 6 ← 0; 2 ← 1; 4 ← 3;
   5 ← 4; 7 ← 6; 8 ← 7; 20 cấp mỗi kỹ năng (mô tả, điểm, cấp nhân vật, nội lực) từ `s2c/30` (`data/skills.json`); **theo đuôi mã 0…8:
   cấp nhân vật ở cấp 1 = 2, 10, 32, 10, 32, 60, 10, 32, 60, +5 mỗi cấp; điểm = 1, 2, 3, 2, 3, 4, 2, 3, 4 ở cấp 1–10, +1 từ cấp 11;
   nội lực 25, 50, 75, 50, 75, 100, 50, 75, 100 mọi cấp**; chạm ô → `sqik.a3` 0x2ceaf4c, chi tiết theo `com.g.a.sqm.a2` 0x275138c (mẫu A4).
2. **A5, A6, A7** `SW` (chưa có) → nút Nâng cấp: `sqom.a2` 0x1719f30 kiểm **1 (ô sai, hoặc mã học trước không có trong cây) → 2 (kỹ năng trước
   chưa học; chỉ xét khi kỹ năng này chưa học) → 3 (đã tối đa) → 4 (thiếu cấp) → 5 (thiếu điểm)**, câu báo A7 (`sqik.a5` 0x2cefd28–0x2cf1b50),
   đủ thì `c2s/1191 (i32 mã; i32 1)` (0x2cf0b64 `mov w8, 1`, 0x2cf0c48; opcode ở 0x161fae8), không hộp hỏi lại.
3. **B2** `HSA:16` → mọi `sqon` của `sqcc.L` có `f ≥ 1`, theo thứ tự mảng (`sqa.g4` 0x27a1314–0x27a1730).
4. **B3** `HSA:19`, `AW:50` → lưu mã kỹ năng; `sqc.b(mã)` = `f == mã ? -1 : mã` (0x19d27b8); ô tích khi `f == sqon.a`.
5. **B4** `AW:57` → `AutoSkill = -1` rồi "Chưa học kỹ năng nào." (`g4` 0x27a4f3c, 0x27a50b4).
6. **B5** `AW:98–99` → `"Đã chọn: " + tên + ", cần " + nộiLực/25 + " thành nội lực."`, **tên và nội lực lấy theo cấp đang có
   (`sqoo.c[f−1].d`), nội lực 0 thì chỉ `"Đã chọn: " + tên + "."`; mã đã chọn không còn trong danh sách thì như −1** (giả lập
   `sqa.h()` 0x27a57c8).
7. **B6, G1, G2, G3, G4** `BF:333–338` → theo `sqma.q` 0x12d4684: (a) kỹ năng tự dùng có `f ≥ 1`, `e ≥ 1`, nội lực ≥ `e` → dùng
   (0x12d5ad4, `listener.d` 0x12d626c); (b) không thì bình máu khi `g && max ≥ 1 && hp × 100 < max × h` **và chưa tự uống
   (`sqa.j == false`), uống xong đặt cờ** (0x12d6784, 0x12d6e84, 0x12d7108); (c) không thì nước đổi theo `sqi.a(…, sqs, Z, Z)` với thứ tự
   quân của cửa sổ Tự động (0x12d8fcc, 0x12d9274).
8. **C3** `BSc:140` + `BattleStart` → kiểu trận `sqmb.g == 9` thì không mở hộp, toast "Kiểu quyết đấu: Không chơi Tuyệt Chiêu"
   (`sqmx.a81` 0x1497584).
9. **C7** `SD:63–64` → dòng thứ ba = mô tả cấp hiện tại `sqnq.e`, regular16 đen (`sqv.d7` 0x288f8d0 → `sqex.draw13` 0x38ce7fc).
10. **C10** `SD:91` → **gọi `use(id)` trước rồi đóng hộp, đóng cả khi `use` trả false** (`listener.d(mã, 999999)` 0x289097c rồi `f()`
    0x28904f8; giả lập `sqv.e8` 0x288f99c).
11. **C14** `BSc:92–95` / `BC.ShowEnd` → đóng hộp Kỹ năng / Túi đồ khi trận kết thúc (trạng thái 9 của `sqnc`, 0x14c7c24).
12. **D5, E10** `OB:157–171` → giữ `Outcome` của `Settle`, `Finish(r, side, o.ExtraTurn)` (capture: 58/58 lại lượt mình khi `flags[1] ≥ 1`);
    **1001 thêm cơ hội đi tiếp theo mô tả `s2c/30` (51 % cấp 1 … 60 % cấp 20)**.
13. **E2** `OBS:9` → **nội lực mỗi viên âm dương theo nhân vật, không cố định 2** (3 viên: NhanVatB +8, NhanVatC +14, NhanVatD +13…+19;
    `s3/e2.ts`); công thức ❓, tối thiểu cho mỗi bên một hệ số riêng.
14. **E4, E5** `OB:158–166` → **cộng cả kết quả `Settle` của kỹ năng cho người dùng**: âm dương → nội lực, tim → máu, đào → sức mạnh,
    kiếm → sát thương (`s3/e4.ts`, `s3/e2.ts`: không phá âm dương thì đúng −25 ở 469/469; không có tim thì máu không đổi 593/593).
15. **E6, E7** `BSS:56`, `OB:165–168` → **bỏ sát thương cố định 62/29**; sức mạnh đầy thì đòn lớn hơn (trung vị ×1,88 so với lần chưa đầy
    cùng trận) **và đặt `Power = 0`** sau kỹ năng gây sát thương (87/88). Công thức đúng ❓; tạm theo
    [07-auto-battle#công-thức-sát-thương](../events/07-auto-battle.md#công-thức-sát-thương) (`W × (3 + S) × 2 nếu đầy + K`), chưa kiểm lại hôm nay.
16. **E8, E9** `OB:125–156`, `OB:147–155` → bảng theo mã: 1000, 4000 = một khối 2×2 mỗi mục tiêu, **1 hoặc 2 mục tiêu**; 1006, 4006 =
    3×3 mỗi mục tiêu, 1 hoặc 2; **2006 = một hàng đủ 8 ô mỗi mục tiêu, 1 hoặc 2 hàng**; 2000 = ngẫu nhiên, **số ô theo cấp (1–7 đã thấy,
    mô tả `s2c/30` từng cấp)**; 1001 = biến Kiếm lửa; 2003, 4001, 4003 không phá ô (capture 921 trận, `s3/e8.py`). Các mã khác theo
    bảng [05-battle](../events/05-battle.md) và mô tả `s2c/30`, chưa kiểm hình dạng.
17. **E12** `OB:165–166` → **4001 hồi máu (không sát thương, không phá ô)**, 8/8 lần; kỹ năng bùa khác chưa có capture.
18. **F1, F2** `OB:63`, `OB:111` → quái có 9 mã của cây hệ nó, dùng được cả mã khác mã gốc (đã thấy 1006, 4001, 4003, 4006); cách chọn ❓ (F3).
19. **N1** `OB:58` → khi tắt bùa, kỹ năng người chơi = các kỹ năng đã học (khối người chơi của `s2c/22`), không chỉ kỹ năng gốc.

Còn ❓ sau bước 3: A9, C2, C13, D1, D3, E11, E13, F3, G5, cùng nơi gọi `sqa.a(Z)` / `sqa.a()` (N2) và công thức E2, E6, E7.

## Sửa (bước 4)

Ngày 01/12, trong cây `integ-gameplay` (chưa commit). Gốc đường dẫn `games/Assets/Games/`. Test: `Tests/EditMode/SkillSelectTests.cs`
(17 test mới); cả bộ EditMode 359/359 đạt.

1. **A1, A3, A4, A8** (tab Kỹ năng): `Resources/SkillTree.txt` (tên, mô tả 27 × 20 cấp từ `data/skills.json`), `Core/Skills/SkillTree.cs`
   (bộ đọc), `Core/Skills/SkillTreeSpec.cs` (bảng theo đuôi mã: cấp NV 2, 10, 32, 10, 32, 60, 10, 32, 60 + 5 mỗi cấp; điểm 1, 2, 3, 2, 3, 4,
   2, 3, 4, +1 từ cấp 11; học trước −1, 0, 1, 0, 3, 4, 0, 6, 7; nội lực vẫn ở `BattleSkillSpec.CostByIndex`). `SelfWindow.SkillsPage`:
   icon màu/xám theo cấp, chạm ô → `SkillRules.Detail` (mẫu A4, thêm "Đã đạt cấp tối đa" khi tối đa). Cây = hệ nhân vật; client xin
   hệ nào vẫn ❓ (A9).
2. **A5, A6, A7** (nút Nâng cấp): `SkillRules.Check` 1 → 2 (khi chưa học) → 3 → 4 → 5 và `SkillRules.Message` (bốn câu A7, mã 1 không
   báo). Đủ thì `IWorldDataSource.UpgradeSkill(s, mã)` thay cho `c2s/1191 (mã, 1)`; mock `Dev/MockSkills.Upgrade` tăng cấp và trừ điểm,
   tab mở lại.
3. **B2**: `HudState.AutoSkills` = `SkillRules.AutoList(HudState.Skills)` (cấp ≥ 1, theo thứ tự). Bỏ danh sách cứng.
4. **B3**: `AutoSkill` lưu mã (`AutoPlay.Settings.Skill`), `SkillRules.Toggle` (cùng mã → −1), ô tích theo mã.
5. **B4**: không có kỹ năng nào thì `AutoSkill = −1` rồi "Chưa học kỹ năng nào." (`AutoWindow`).
6. **B5**: `SkillRules.Note`: "Đã chọn: tên, cần d/25 thành nội lực." / "Đã chọn: tên." khi số = 0 / câu "Không dùng…" khi −1 hoặc mã
   không có trong danh sách.
7. **B6, G1–G4**: `Core/Battle/Rules/AutoPlay.cs` + `BattleFlow.PlayAuto`: kỹ năng (cấp ≥ 1, giá ≥ 1, nội lực ≥ giá) → bình (`g && max ≥ 1 &&
   hp × 100 < max × h` và chưa tự uống; uống xong đặt `PotionTaken` = `sqa.j`) → đổi viên. Ô bình là món đầu có `BattleItem.Potion`.
   G4 phần `sqi` (thứ tự quân) chưa gỡ, vẫn `MobAi` mặc định.
8. **C3**: `BattleStart.Kind`; kiểu 9 → toast "Kiểu quyết đấu: Không chơi Tuyệt Chiêu" (`BattleScreen.OpenSkills`).
9. **C7**: `SkillDialog` dòng thứ ba = mô tả cấp hiện tại (`Fighter.Skills[i].Level`), regular16 đen.
10. **C10**: `SkillDialog.Press`: `use` trước, đóng sau, cả khi `use` trả false.
11. **C14** (cùng mục 102 của 03): `BattleController.Ended` → `BattleScreen.ClosePick` đóng hộp Kỹ năng / Túi đồ khi hết trận.
12. **Máy chủ giả** (`Dev/OfflineBattle.cs`, `Dev/OfflineBattleSpec.cs`, `Dev/OfflineSkillEffects.cs`; hằng `BattleSkillSpec.Offline` dời
    sang `OfflineBattleSpec`):
    - D5/E10: `Cast` giữ `Outcome` của `Settle`, `ExtraTurn = o.ExtraTurn` hoặc cơ hội đi tiếp đọc từ mô tả cấp (1001 "51 %…", 1002
      "Được đi tiếp"), `Finish(r, side, ExtraTurn)`.
    - E2: nội lực theo bên: 3 viên → người chơi +8 (NhanVatB), quái +6 (đầu thấp của +6…+18); n viên = n × giá trị / 3 (chỉ n = 3 có mẫu).
    - E4/E5: `Credit` cộng tim → máu, đào → sức mạnh, âm dương → nội lực cho người dùng (cả kỹ năng lẫn đổi viên).
    - E6/E7: bỏ 62/29; kỹ năng có chữ "sát thương" trong mô tả gây số ngẫu nhiên trong khoảng mẫu (mình 37–208, quái 55–202), sức
      mạnh đầy thì × 188/100 (trung vị 1,88) và `Power = 0` sau đòn. Công thức thật ❓.
    - E8/E9: bảng `OfflineBattleSpec.Destroy.Pattern` (khối 2×2/3×3/4×4/3×4 tính từ mục tiêu sang phải, xuống; 2006 hàng đủ 8 ô, mục
      tiêu cột 0; 1008 cột; 2000/2008 ngẫu nhiên; 1001 Kiếm lửa; còn lại không phá); số vùng/hàng/ô lấy từ mô tả cấp ("từ a đến b",
      "phá hủy n"), nên 1000 cấp 1 có 1–2 mục tiêu.
    - E12: 4001 hồi `HpMax × p %` (p từ mô tả), không sát thương (`dmg = −1`), không phá ô.
    - F1/F2: quái có 9 mã của cây hệ nó, chọn trong các mã đủ nội lực theo trọng số theo đuôi mã 343, 10, 0, 5, 0, 1, 8, 1, 1 (cột quái của
      bảng 1 595 trận, [05-battle](../events/05-battle.md#s2c-20)); cấp kỹ năng quái tạm 1. Khi nào quái dùng: vẫn `MobAi.WantsSkill` (F3 ❓).
    - N1: tắt bùa thì kỹ năng người chơi = 9 ô của cây, ô chưa học −1, cấp từ `MockSkills.Current`. Bùa thử nghiệm vẫn bật mặc định
      (27 kỹ năng, cấp ≥ 1).

Không sửa (thiếu bằng chứng): công thức sát thương kỹ năng (E6), công thức nội lực theo chỉ số (E2), thời hạn bùa 1002/2001/2002/2004 và
tác dụng chỉ số của chúng, 4002 (trừ năng lượng), hút máu 1005/2005/4005, mục tiêu của 1008 (hàng 0 là giả định của bảng, chưa có gói),
hướng "3x4" của 2007, cấp kỹ năng quái, luật "trạng thái 15 ẩn hộp khi `sqmb.g == 1`", luật chọn bình `sqa.a(Array)`, ai đặt lại
`sqa.j`, `sqi` của G4, vị trí/màu chữ của tab Kỹ năng (chi tiết ở [battle-skills](../battle-skills.md#tab-kỹ-năng-còn-mở)).

Giá trị cần xem lại: sát thương 1000 của quái trong checklist (55–202, `cllt.db` 921 trận) khác mẫu cũ Q4 Kẻ Gây Rối (34–39) và B1
(29, kỹ năng 2000) trong [05-battle](../events/05-battle.md#s2c-20); remake theo checklist.

Mock: `selfskill`, `selfskill-pick`, `selfskill-upgrade`, `selfskill-points`, `selfskill-need`, `autoskill`, `autoskill-none`,
`dialogskill` (`Editor/UiMock.SkillTab.cs`).


<a id="sửa-sau-xác-minh-hai-bên"></a>

## Sửa sau xác minh hai bên

Theo mục "Cần sửa" của `docs/app/checklist/verify-01-02-03-05.md` (cây chính, chưa commit). Test: `Tests/EditMode/VerifyFix0105Tests.cs`, `SkillSelectTests`.

- **G3**: `BattleFlow.Begin` đặt `AutoPlay.Settings.PotionTaken = false` (như `com.mh.a.sqa.a(Z)` 0x19ac9b4 / `sqa.a()`); trong một trận đã tự
  uống thì không uống nữa.
- **A5**: `IWorldDataSource.UpgradeSkill(s, mã, số)`; tab Kỹ năng truyền `SkillTreeSpec.Check.UpgradeCount` = 1, đủ hai số của
  `c2s/1191 [i32 mã][i32 1]`. [12-skills-items](../events/12-skills-items.md#c2s-1191)
- **B5**: chọn câu theo giá thô: `mana ≥ 1` thì có ", cần mana/25 thành nội lực." (giá 10 → "cần 0").
- **N1**: nhánh `learned == null` của `OfflineBattle` trả 9 ô (ô 0 = mã gốc cấp `Learned.Fallback` 1, còn lại −1).
- <a id="e2-e5-nội-lực-theo-chuỗi"></a>**E2, E4/E5**: `Rules.Settle` ghi từng chuỗi (`Outcome.Runs`, `InRuns`) và viên bị kỹ năng phá
  (`BySkill`). `OfflineBattle.Gains`: nội lực mỗi chuỗi âm dương 3 → X (mình 8, quái 6), 4 → round(5X/3), ≥ 5 → 3X; mỗi viên bị kỹ năng
  phá tính như một chuỗi 3 (âm dương X, tim 3 × hồi, đào 3 × sức mạnh); viên vỡ lan (không thuộc chuỗi) tính round(n·X/3) như trước.
  `OfflineBattleSpec.Mana.FourRunNum/LongRun/LongRunFactor`.
- <a id="e6-e7-sát-thương-kỹ-năng-n-76"></a>**E6, E7**: `SkillDamage.PlayerMax` 208 → 405 (1000, sức mạnh chưa đầy); `FullPowerPercent`
  188 → 167: tỉ lệ đòn sức mạnh đầy / chưa đầy n = 76 trong `app/cllt.db` (trung vị 1,63; Codex chỉ xác nhận không phải 188, không
  chứng minh được hằng); về 0 sau đòn giữ.
- **E8/E9**: khối không trùng mục tiêu (rút lại khi trùng, khối vẫn được chồng nhau).
- <a id="f2-quái-chọn-kỹ-năng"></a>**F2**: `MobSkills.Weights` = (1, 1, 0, 1, 0, 0, 1, 0, 0): chọn đều trong các ô 0, 1, 3, 6 đủ nội lực
  (mana 50–74: 6/7/4/6 lần); ô 2, 4, 5, 7, 8 chưa thấy quái dùng nên trọng số 0.
- Chờ Codex: A4.

<a id="sửa-sau-xác-minh-lần-2"></a>

## Sửa sau xác minh lần 2

Theo mục "Cần sửa" của `docs/app/checklist/verify2-01-02-03-05.md`. Test: `Tests/EditMode/VerifyFixV2Tests.cs`, `SkillSelectTests`,
`VerifyFix0105Tests`. Các mục E2/E4–E7 ở mục "Sửa sau xác minh hai bên" phía trên được thay bằng mục này.

- **A4 "+ Phải học"**: `SkillRules.Detail` chỉ thêm dòng khi chưa học: `if (now == null && pre >= 0)` (`sqm.a2` 0x275138c: khối cấp < 1
  `cmp [x29−0x60], 1; b.lt` 0x2752130, chỗ thêm duy nhất 0x275ba28; giả lập `settle/a4_emu.txt`: cấp 0 có, cấp 1/2/4 không). Codex hai lần
  cho ✅, giả lập phân xử.
- <a id="a5-phán-quyết-hộp-chờ"></a>**A5 hộp chờ: giữ `SkillWait`** (phân xử 01/12, giả lập `scratchpad/fixv2/t_z2.py`, `t_jk.py`,
  `t_jl2.py` và `scratchpad/a09/t_w.py`, `t_a5.py`). Lượt 2 (Claude C, Codex r3) ghi "không có hộp chờ"; khu 09 bước 3 ghi có. Hai bên nói
  về **cùng một hàm**: `sqik.a()` = `sqik.a5` trong bảng r2, 0x2cedd68. Đường đầy đủ:
  1. Nút Nâng cấp dùng chung → `sqca.w()` (0x2a26678): giả lập `I` = 0, 1 → `sqca.x()` (sắp xếp); `I` = 2 → `sqik.a()`.
  2. `sqik.a()` (0x2cedd68): `sqom.a(cây, đã học, ô, cấp nhân vật, điểm)`; trả 0 → `com.f.sqa.q().z()` rồi `sqnh.e(mã, 1)`; trả ≠ 0
     → không gọi cả hai (toast lỗi).
  3. `com.f.sqa.z()` (0x24c71e0): `sqla.b().d()` (Stage) → `com.g.e.sqjk.a(Stage)` (0x2db47a4).
  4. `sqjk.a(Stage)`: `new com.g.e.sqjl(stage)` → `com.d.sqar.b(Runnable)` (đưa sang luồng giao diện).
  5. `sqjl.run()` (0x2da86b4): lấy hộp `sqjk` (`sqjk.d()` / `e()`), `sqjk.a("Vui lòng chờ...")`, `sqjk.show(stage)` (0x2dae314).
  6. `sqnh.e(mã, 1)` (0x161f7d0) dựng `c2s/1191 [i32 mã][i32 1]`, `i(gói)`, `c(true)` = `notifyAll`.
  Vậy có hộp modal "Vui lòng chờ..." trước khi gửi. Lượt 2 đọc `z()` là tiếng bấm, Codex thấy chuỗi ở `sqjl` mà không nối `sqjl` với
  `z()`. Remake giữ `SkillWait.Open` trong `SelfWindow.Upgrade` (không sửa `SelfWindow.cs`).
- **G3 cờ bình**: giữ xoá ở `BattleFlow.Begin` (`sqpv.k22` → `sqa.a(Z)`); thêm `AutoPlay.Clear()` khi rời màn trận (`BattleScreen.OnHide`,
  như `sqmb.v21` 0x1313d64 → `sqa.a()`) và trong `MapAutoFarm.Reset()` (`com.mh.a.sqb.reset()` 0x19bd0a8 → `sqa.a()`); `SetAuto(false)`
  và `MapAutoFarm.Stop()` (`sqb.j`) không xoá. `BattleFlow.PlayAuto` đặt `PotionTaken` ngay khi `PotionSlot` ≥ 0, trước `TryItem`
  (`sqa.g()` 0x19b1ad0 trong `sqma.q14`).
- **E2 nội lực**: `OfflineBattleSpec.Mana.Player` = 7,7, `Mob` = 6,4 (số thực, khớp X ∈ [7,69; 7,75) của mình và 3/4/(3,3) = 6/11/13
  của quái); `OfflineBattle.Gains` cộng đơn vị chuỗi của cả nước rồi làm tròn **một lần**:
  `round(X·(n₃ + 5/3·n₄ + 3·n₅₊) + X·rời/3 + X·viênKỹNăng)` (`Units`, `RunUnits`). X = 7,7: 3 → 8, 4 → 13, (3, 3) → 15, 5 → 23,
  (3, 4) → 21, rời 1–4 → 3/5/8/10.
- **E4/E5 tim và đào**: cùng cách nhân, cơ số 3·`HeartHeal` và 3·`PeachPower` (đào chuỗi 4 = 25 với cơ số 15).
- **E6/E7 sát thương kỹ năng**: `OfflineBattle.SkillHit` = `W·(3 + số kiếm bị phá)·(sức mạnh đầy ? 2 : 1) + K`; W = `PlayerSword` /
  `MobSword` (sát thương một kiếm của mock), số kiếm bị phá = `Outcome.SkillCount(Sword)`, K = "gây N sát thương" trong mô tả kỹ năng ở
  cấp đó (`OfflineSkillEffects.FlatDamage`, `Text.FlatDamage`; từ `SkillTree.txt`, cùng số với `data/skills.json`: 1000 cấp 1 = 11,
  cấp 6 = 51). Bỏ rút đều 37–405 / 55–202 và `FullPowerPercent` 167. Sức mạnh về 0 sau kỹ năng gây sát thương (giữ).
- `OfflineBattleSpec.TestBuff.On` giữ bật.

## Sửa sau xác minh lần 3

Theo mục "Cần sửa" của `docs/app/checklist/verify3-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify3-0105/`).
Giả lập lại trước khi sửa: `captures/evidence-fixv3/s/` (kịch bản và `.out`), trace JNI `captures/evidence-fixv3/jo/`. Test:
`Tests/EditMode/VerifyFixV3Tests.cs`; EditMode 500/500 (trước 491), `captures/evidence-fixv3/editmode-r3.xml`.

- **E2, E4, E5 lượng mỗi chuỗi**: không có nguồn từ máy chủ cho các lượng này, nên **giữ hằng của mock** (`OfflineBattleSpec.Mana.Player`
  7,7, `Mob` 6,4, `HeartHeal` 2, `PeachPower` 5) và ghi là luật chỉ của mock. Lý do:
  - `s2c/22` (dựng trận) mỗi bên chỉ có cấp, HP / HP tối đa, nội lực 0/100, sức mạnh 0/100, hai chuỗi và 9 mã kỹ năng
    ([05-battle](../events/05-battle.md#s2c22)); không có trường lượng mỗi chuỗi.
  - `s2c/19` (kết quả nước) gửi giá trị **sau** nước của từng bên: `{tên; sát thương; b; hp; stat1; stat2}` (−1 = không đổi). 921 trận
    trong `app/cllt.db` khớp khi coi hp, stat1 (nội lực), stat2 (sức mạnh) là giá trị tuyệt đối. Client chỉ hiện số máy chủ gửi, không tính
    lượng cộng; remake đọc đúng các trường này qua `UnitChange.Hp/Mana/Power` của `IBattleSource`.
  - Vậy lượng mỗi chuỗi là luật của máy chủ (`game-server`), không phải của client. Số đo theo từng quái (cùng cách khớp "làm tròn một lần"):
    `captures/evidence-fixv3/s/permob.out`. Mỗi mã quái cho một khoảng nhất quán, ví dụ mob80–84: nội lực 6, tim 29; mob1115xx: 16 / 36;
    mob1326xx: ≈ 7,1–7,25 / 57; mob15x: ≈ 8 / 65. Người chơi không nhất quán trong một nhân vật (đổi theo cấp và trang bị). Remake mock gọi quái
    là `"mob" + chỉ số`, không mang mã quái thật, nên chưa tra được bảng này. Để dành cho luật máy chủ.
- `OfflineBattleSpec.TestBuff` giữ nguyên.

<a id="sửa-sau-xác-minh-lần-4"></a>

## Sửa sau xác minh lần 4

Theo mục "Cần sửa" của `docs/app/checklist/verify4-01-02-03-05.md` (cây chính, chưa commit; bằng chứng `captures/evidence-verify4-0105/`).

- **05-G3, đặt lại phiên khi đăng xuất.**
  - Xác nhận lại (`captures/evidence-fix789b/v4/`). Trace `com.f.sqa.v()` 0x24c0e8c (`fsqa_v.trace`) gọi `com.mh.a.sqb.reset()` ở 0x24c25c4,
    giữa chuỗi đặt lại của phiên.
  - `sb_reset.py` chạy lại (`sb_reset.out`): `sqb.reset` 0x19bd0a8 gọi `sqb.j()`, `sqa.a()` (`g = i = j = o = 0`) và `sqf.clear()`.
  - Remake: `Core/AutoFarm/AutoFarmController.cs:36` `Reset(nowMs)` = `Stop(nowMs)` (như `sqb.j`: nhả phím, dừng đi đường, bỏ quái đích) rồi
    `AutoPlay.Clear()` (cờ đã uống bình `j`). `Runtime/App/GameApp.cs:68` gọi nó trong `Logout()`, đường duy nhất về màn đăng nhập
    từ trong phiên (Splash và nút Quay lại của màn đăng ký đi trước khi có phiên).
  - Cờ tự đánh `g`, cờ dừng `i` và `o` không có bản toàn cục trong remake: `BattleFlow.Auto` và `AutoStopped` sống theo từng trận, trận
    đóng khi rời màn.
  - `sqf` (giờ Bùa Tự Động, `com.mh.a.sqf`) remake chưa có, nên không có gì để làm rỗng. Bật hay tắt tự đánh không xoá cờ bình.
  - Test: `Fix789bTests.Session_reset_stops_map_auto_and_clears_the_potion_flag`, `Logout_runs_the_session_reset`;
    `VerifyFixV2Tests.Potion_flag_clears_on_leave_and_on_auto_farm_reset` gọi `Reset(0)`.

<a id="rea-tĩnh-0312"></a>

## REA tĩnh 03/12

Không có điện thoại, không đăng nhập. Bằng chứng: `captures/evidence-static-rea/sr-hud/` (`jni/` trace JNI, `s/` kịch bản giả lập).

- **C2 ✅**: trace đủ 16 hàm của `sqad` (`sqad_methods.txt`); chỉ `sqad.a2` 0x3682a64 ghi `q` (SetIntField 0x3682de4). Giá trị là
  `sqdk.a(sqdm)` (0x36834bc) với `sqlf.w` (`sqmb`); `sqmb.t()` = `sqdk.a(z1, z2, g)` với `z2` = `sqma.e()` = `j == 0 && f == 8 && !A`.
  Nút sáng (`q == 2`) đúng khi lượt mình, trạng thái 8 (chờ nước), chưa hết trận; bàn còn rơi thì tắt. Remake: `BattleController.ButtonMode`
  theo `BattleFlow.AcceptsInput`, cùng điều kiện.
- **C13 ✅ tương đương**: hệ quả của C2; mọi lần bấm tới `sqjs.a1` đều ở trạng thái 8.
- **E13**: phần `a46` đã sửa 02/12. Thêm: `sqnc.w69` chỉ vào nhánh `s2c/20` (0x156db80) khi cả hai nhân vật đã rảnh (0x155f904,
  0x155fcc0). Remake trước đó áp kỹ năng ngay; nay `BattleFlow.RunIdle` chờ `IBattleStage.FightersSettled`
  ([battle-skills](../battle-skills.md#chờ-hai-người-rảnh-trước-kỹ-năng)). Test `BattleFlowTests.A_skill_result_waits_in_idle_until_both_fighters_rest`.
- **G5 ❌ đã sửa**: [battle-skills](../battle-skills.md#nhịp-tự-chơi). Remake trước dùng `Open.AutoDelay` cố định; nay `AutoDriver.NextWait`
  = `max(⌈(700 + rng(0..700))/40⌉, tick nhận gói + ⌈2650/40⌉ − bây giờ)`, hằng `BattleFlowSpec.Auto`, mốc `MoveResult.ArrivedTick`. Test
  `BattleFlowTests.Auto_waits_700_to_1400_ms_before_the_first_move`, `Auto_waits_2650_ms_after_the_last_result_arrived`. Chuyển sang
  measure-todo: giá trị `sqg.e` khi máy chủ gửi đè và độ lệch theo khung (cổng chạy theo giờ thật, remake theo tick 40 ms).
- **`sqon.f` ✅**: cấp kỹ năng của mình lấy từ `s2c/10` kiểu 32: `sqpv.f13` 0x1882038 dựng `sqon` (ghi `f` ở 0x18876f8) →
  `sqgb.a(sqon[])` → `com.f.sqa.a(sqon[])` đặt `sqin.f.L`. Trận đọc `sqin.f.L`, không đọc từ `s2c/22`. Remake đọc cấp từ gói Skills của thế
  giới (`RemoteBattleSource.Learned`), cùng nguồn.
