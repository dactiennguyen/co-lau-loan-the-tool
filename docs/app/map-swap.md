# Đổi cảnh bản đồ và đổi khu (game 1.1.2)

Câu hỏi: khi qua cổng, chọn Bản đồ thế giới hay đổi khu, game gốc có hoạt ảnh chuyển cảnh không (che màn, mờ dần, chữ, ảnh), bắt đầu
và kết thúc lúc nào. Đọc ngày 05/12 chỉ từ binary 1.1.2 (`captures/apk-1.1.2-vc9`): jadx, `scripts/jni/trace.sh`, `strref.py` và bộ
giả lập JNI (`scripts/jni/emu/`, cách dựng đối tượng như `captures/evidence-gate-wait/emu/gate_z.py`). Không có máy, không Frida.
Script giả lập: `scratchpad/.../emu/iq_e.py` (không đưa lên git; chạy `sqiq.e(int)`, `sqiq.m_()`, `sqiq.e_()`, `sqiq.a(sql,II)`).

Nhãn: **[giả lập]** chạy hàm native bằng unicorn; **[trace]** đọc lời gọi JNI theo thứ tự trong mã; **[bin-Java]** jadx.

## Kết luận

- **Không có hoạt ảnh chuyển cảnh.** Không mờ dần, không alpha, không phóng, không quét, không chữ "Đang tải", không ảnh. Cảnh cũ mất,
  màn **đen** (màu xoá màn), HUD ẩn; cảnh mới hiện ngay, đủ sáng, khi đã dựng xong.
- Màn đen kéo dài đúng **thời gian dựng cảnh mới** trên luồng nền. Code không có số thời gian nào cho nó (**OPEN**: thời gian thật trên
  máy).
- Trước đó, lúc chờ server: hộp **"Vui lòng chờ..."** hiện và tắt **ngay** (không mờ). Qua cổng: hộp có giờ 10 s
  ([Chờ qua cổng](events/06-map-mobs.md#chờ-qua-cổng)). Đổi khu: hộp không giờ.
- Bản đồ thế giới, cổng, đổi khu, về từ trận: cùng một đường đổi cảnh (`sqiq.d(1)` → `sqiq.e(1)`).

## Dòng thời gian

| Lúc | Game gốc | Nguồn |
|---|---|---|
| Chọn khu trong hộp Khu vực | `sqks.a()`: `hide(null)` hộp Khu vực (ẩn ngay, không Action); `com.f.sqa.q().z()` → `sqjk.a(Stage)` đăng `sqjl`; gửi `c2s/1173` (`sqnh.b().b(u8 khu)`) | `sqks.a` 0x2e7bbfc (`hide` 0x2e7c030, đối số null 0x2e7bf50; `z` 0x2e7c290; gửi 0x2e7c8a0); `sqa.z` 0x24c71e0 (0x24c76dc); `sqjk.a(Stage)` 0x2db47a4 (`com.d.sqar.b` 0x2db4be8) [trace] |
| Hộp chờ đổi khu | `sqjl.run`: hộp chung `sqjk` (dựng mặc định: `i = j = −1`, **không giờ**, không Runnable), chữ `"Vui lòng chờ..."`, `show(stage)` | `sqjl.run` 0x2da86b4 (chữ 0x2da8b50, `show` 0x2da9094) [trace]; hàm dựng `sqjk()` [bin-Java] |
| Hộp hiện | `sqjk.show(Stage)` ghi đè `Dialog.show`: `h = 0`, `k = j`, rồi `Dialog.show(stage, **null**)`: không có `fadeIn(0.4)` mặc định của libGDX; đặt giữa `Math.round((W − w)·0,5)` | `sqjk.show` 0x2dae314 (`show(Stage, Action)` 0x2daeb44, Action = `str xzr, [sp, 0x18]` 0x2daea60) [trace] |
| Qua cổng / Vào thành | hộp có giờ `sqjk(sqjp.a(10))` | [06-map-mobs](events/06-map-mobs.md#chờ-qua-cổng) |
| `s2c/11` tới | luồng nạp `sqne` → `sqlf.a(sqjh, [[B)`: `sqiq.d(1)` chỉ ghi `t = 1`; `C.w()` → … → `sqjk.a()` → `hide(null)`: hộp chờ tắt **ngay** | `sqlf.a` 0x114e308; `sqiq.d(I)` 0xeb0b28 (`SetIntField t` 0xeb0d44); `sqjo.run` `hide(null)` 0x2dac340 [trace] |
| Tick sau (40 ms) | `sqiq.e_`: `t ≠ −1` thì gọi `e(t)` **thay cho** `p.e_()` (cảnh cũ không chạy tick này) | `sqiq.e_` 0xeabd64 [giả lập] |
| Cùng tick: bỏ cảnh | `sqiq.e(1)`: `t = −1`; `a(sqfx null)`; `q = p.i()`; **`p.s()`** = `sqir.s()` → `sqlf.p.setVisible(false)` (ẩn HUD chơi); `u = 1`; **`p = null`**; log `"[processChangeView]"`; `sqio.a().a(this)` (xếp `m_` cho luồng nền) | `sqiq.e(I)` 0xeb0e38 (`p = null` 0xeb2218) [giả lập]; `sqir.s` 0xee3638 (`setVisible(false)` 0xee3b38) [trace] |
| Các khung sau | `sqiq.a(sql, II)` với `p = null` chỉ gọi `sqiq.d(true)`, không vẽ cảnh. Khung hình bắt đầu bằng `glClearColor(0, 0, 0, 1)` + `glClear` nên màn **đen**. Khung nhân vật, thẻ mục tiêu (vẽ trong `sqir.a(sql, II)`) cũng mất; dòng FPS `sqdo` là con thẳng của stage nên còn | `sqiq.a` 0xead988 [giả lập]; `sqla.k` 0x10d93fc (`glClearColor` 0x10d9bb0, đỏ = `str wzr, [sp, 0x30]` 0x10d9a88, xanh lá, xanh dương 0 (`movi`), alpha `fmov d3, 1.0`) [trace] |
| Luồng nền | `sqio`: một luồng `"MainScreen-N"` (daemon) lấy việc từ hàng đợi, chạy `sqiq.m_()` | `sqio.b` 0xea1218, `sqio.a(sqgm)` 0xea41d4 (`addLast`, `notifyAll`), vòng 0xea67d8 (`m_` 0xea86f8) [trace] |
| Dựng cảnh mới | `sqiq.m_()`: `sqbr.clear()`; `new sqir(1, sqiq, sqlf)` (hàm dựng chạy `J()` dựng cả bản đồ); **`p` = cảnh mới**; `o = −9999`; `a(sqfx p)`; **`p.r()`** = `sqir.r()` → `sqlf.p.setVisible(true)`; rồi `Thread.sleep(100)` (sau khi `p` đã gán, nên không kéo dài màn đen); `sqlf.x()`; `sqlf.a(−1, false)` (đăng `sqli` → `sqbv.a(IZ)`, nhắc đồ hư) | `sqiq.m_` 0xeb512c (`p` 0xeb6c98, `r` 0xeb8754, `sleep` 0xeb8c24) [giả lập]; `sqir.r` 0xee3030 (`setVisible(true)` 0xee3530); `sqlf.a(IZ)` 0x11394a8, `sqli.run` 0x111e01c [trace] |
| Khung kế tiếp | `sqiq.a` thấy `p` → vẽ cảnh mới, đủ sáng; nhân vật đứng ở chỗ của `s2c/11` rồi rơi ([checklist 07](checklist/07-spawn-move-mapchange.md)) | [giả lập] |
| Bị từ chối | `s2c/1256` → `com.f.sqa.i(String)` → `sqjk.a()` (ẩn hộp đang hiện) + toast; không đổi cảnh | [06-map-mobs](events/06-map-mobs.md#chờ-qua-cổng) |

## Những thứ có trong binary nhưng không dùng cho đổi cảnh

- `sqaf.j` (`com.mh.sqaq`, hai lớp `sqcx`, `sqcy`): hiệu ứng **mở/đóng hộp thoại** `sqfg`, không phải đổi cảnh. `com.f.sqa.n()` gán
  `sqaf.e = new sqcx()`, `sqaf.d = new sqcy()` (0x24b859c); `sqaf.a(sqfg, Z)` dùng `d` khi `sqfg.m()` (0x769a70), `sqaf.a_(Z)` dùng
  `e` (0x7703e0); `sqaf.j_` bước `j` và bỏ khi `j.a()` (0x75dce8). Không lời gọi nào trong `sqiq`, `sqir`, `sqlf`.
- `sqaf.k` (`com.mh.sqtq`, lớp con `sqdq`: ô 70 × 70 giữa màn, 8 viên `crystal_blue` trên vòng bán kính 25 từ −90° bước 45° [bin-Java]):
  màn tải của **đổi màn cấp trên** `sqaf.a(int, Z, Z, Object[])` (0x776ec4: `k.reset()`, `o = true`, `k.d(I)` khi `n`). `sqdq` chỉ được dựng
  trong `MyGame2D` (bảng chuỗi lớp). Bản đồ ↔ bản đồ, bản đồ ↔ trận đổi trong `sqiq` nên không đi đường này.
- Quét hằng màu/alpha (`strref.py colors`) của `sqir`, `sqiq`, `sqlf`, `sqjl`, `sqt`, `sqss`, `sqaf`, `sqla`, `sqne`, `sqfs`, `sqim`: chỉ có
  màu chữ của `sqir.a` (GOLD, WHITE) và 0,02/0,05 của `sqla.keyDown`; không có alpha mờ dần.

## Còn mở

| Việc | Đã thử | Cách tiếp |
|---|---|---|
| Màn đen kéo dài bao lâu trên máy | Không có hằng: là thời gian `new sqir(...)` trên luồng `MainScreen-N` | Frida: giờ của `sqiq.e(I)` và `SetObjectField p` trong `sqiq.m_` |
| `sqiq.d(true)` vẽ gì khi `p = null` | Giả lập `sqiq.a` chỉ thấy lời gọi; chưa chạy `sqfs.d(Z)` | giả lập `sqfs.d(Z)` (có thể là hàng phím mềm `sqfh`, cao 21 khi `sqfr.k`) |
| Vào thành trên Bản đồ thế giới mở hộp chờ nào | `sqby.a()` 0x319da30 → `com.g.h.sqaq.f(dòng)`; chưa đọc `f` | trace lớp cài `com.g.h.sqaq` |

## Remake

- `Core/Map/MapSwap.cs` (`MapSwap`, `MapSwapStep`): `Request()` khi có bản đồ (`sqiq.d(1)`); `Tick(khung)` ở tick sau trả `Blank`;
  `Frame(khung)` ở khung hình sau khung màn đen trả `Show`. Đổi khu: `ZoneSent()`, `ZoneArrived()` (chỉ trả lời cho lần mình gửi thì đổi
  cảnh), `Noticed()`.
- `Runtime/UI/Screens/World/WorldScreen.Swap.cs` (`WorldSwap`): lớp đen `SwapBlank` (`WorldScreenSpec.SwapBlank`, giữa bản đồ và HUD),
  `Tick` ở `TickPhase.Step` trước bước nhân vật, `Frame` trong `WorldScreen.Update`; hộp `UiWait` "Vui lòng chờ..." khi đổi khu, tắt khi có
  gói Zone hay Notice.
- `WorldScreen.ShowServerMap` (có bản đồ đang hiện) và cổng Offline (`TravelTo`) đi qua `WorldSwap`; lần đầu vào bản đồ và
  `Enter` (về từ trận, công cụ Dev/UiMock) vẫn dựng ngay.
- `WorldHud.SetSceneVisible(false)`: ẩn nhóm chơi (`SetPlayVisible`), khung nhân vật, khung người đang chọn, thẻ mục tiêu; dòng FPS còn.
- Server remake đổi khu chỉ gửi gói Zone (không gửi lại Map, `game-server/crates/server/src/handlers/zones.rs`), nên bản đồ cũ được giữ
  dưới lớp đen thay vì dựng lại; trông giống game gốc (đen rồi bản đồ với quái, người của khu mới).
- Màn đen của remake dài một khung hình cộng thời gian dựng `MapView` (dựng trong một khung), không thêm số chờ nào vì game gốc không có.
- Test: `Tests/EditMode/Map/MapSwapTests.cs`, `Tests/EditMode/WorldHudSceneTests.cs`.
