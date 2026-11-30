# Nguồn của các giá trị trong code games/ (lưu trữ comment)

Comment trong code games/ đã được xoá khi refactor. File này giữ nguyên văn mọi comment ở commit `dc2dc4f`, kèm khai báo
đứng ngay sau nó (hằng số, hàm, lớp), để vẫn tra được mỗi giá trị đọc từ đâu trong binary (REA / Frida).
Tên khai báo là tên lúc đó; sau refactor hằng số nằm trong các lớp `*Spec` / `Palette` (tìm theo tên hoặc giá trị).

## Core/Ai/MobAi.cs

- `[Serializable]` (dòng 13)
  > Trọng số chọn nước của quái. Mỗi nước hợp lệ có điểm
  > x = Σ Piece[k] × số viên loại k của đợt đầu + Cascade × số viên của các đợt sau
  >   + ExtraTurn (nếu được thêm lượt) + FirstFound (nếu là nước hợp lệ đầu tiên khi quét),
  > rồi quái bốc thăm với xác suất tỉ lệ e^x. Khi đủ nội lực, quái dùng kỹ năng với xác suất CastChance.
- `public double[] piece = new double[7];` (dòng 18)
  > Theo <see cref="Piece.Kinds"/>: kiếm, tim, âm dương, đào, giọt, sao, vàng.
- `public sealed class MobOption` (dòng 33)
  > Một nước quái có thể đi, với điểm và xác suất.
- `public static List<MobOption> Options(Board b, MobAiWeights w)` (dòng 46)
  > Các nước hợp lệ với xác suất quái chọn từng nước.
- `public static Move? Choose(Board b, MobAiWeights w, Random rng)` (dòng 82)
  > Bốc thăm một nước theo xác suất. Null khi không còn nước.
- `public static bool WantsSkill(int mana, int cost, MobAiWeights w, Random rng) =>` (dòng 96)
  > Có dùng kỹ năng lượt này không: đủ nội lực thì bốc thăm theo CastChance.

## Core/Art/CharacterLabelLayout.cs

- `[Serializable]` (dòng 13)
  > Sứ quân của nhân vật, hiện thành thẻ trên đầu (lớp com.mh.ad.sqaf, giữ ở sqcc.ag). Đọc bằng sqaf.a(sqm)
  > 0x223a864: i32 id; string tên; i8 cờ; i8 chức. Có ở cuối bản ghi người chơi (sqpv.a12 0x18816a0, ví dụ
  > 4, "SUQUANB" trong s2c/1167) và trong gói riêng s2c/1267 (hằng 1267 của sqaf). Có sứ quân khi id &gt; 0
  > (sqaf.a() 0x223a4cc). Cờ là ảnh sq_tag_&lt;cờ&gt; (8 ảnh 20 × 20, com.mh.q.sqh.bB); ô sứ quân trong
  > giao diện (com.g.p.sqcn) cũng vẽ cờ này rồi "Sứ quân " + tên + " (" + tên chức + ")". Ví dụ trên ảnh chụp:
  > sứ quân "SuQuanA", cờ lông vũ đỏ (sq_tag_0), cùng tên và cờ với cửa sổ Sứ quân (captures/ui2-2026-11-30/p13-suquan.png).
- `public int icon;` (dòng 19)
  > Chỉ số cờ 0…7: ảnh sq_tag_N trên đầu.
- `public int role;` (dòng 21)
  > Chức trong sứ quân, tên theo <see cref="RoleNames"/> (com.mh.ad.sqy.a(int)).
- `public static readonly string[] RoleNames = { "Quân sĩ", "Tinh binh", "Thống lĩnh", "Quân sư", "Chủ soái" };` (dòng 27)
  > Tên chức (com.mh.ad.sqy.f, String[5] dựng ở clinit 0x220d014, phần tử 4 ở 0x220d3e4 = chuỗi pool 0x24e55):
  > "Quân sĩ", "Tinh binh", "Thống lĩnh", "Quân sư", "Chủ soái". [Đo]
- `public static class CharacterLabelLayout` (dòng 39)
  > Toạ độ tên và thẻ sứ quân trên đầu nhân vật, đọc trong code (đơn vị stage, y hướng xuống; docs/app/character-sprites.md#tên-và-thẻ):
  > sqlp.b(sql, x, y) 0x1292fa4 vẽ nhân vật rồi tên, sqlp.c(sql, cx, y) 0x1296694 vẽ thẻ sứ quân, các hàm chia chỗ ở
  > com.mh.ad.sqag (hằng 20, 4, 0). x, y truyền vào là góc trên-trái khung nhân vật.
- `public const int IconSize = 20, IconGap = 4;` (dòng 42)
  > Cỡ cờ sứ quân và khoảng cách tới chữ (sqag: 20, 4).
- `public const int NameGap = 10;` (dòng 44)
  > Tên nằm trên đỉnh khung một khoảng 10 cộng một dòng chữ.
- `public static int CenterX(int frameLeft, int frameWidth = 84) => frameLeft + frameWidth / 2;` (dòng 47)
  > Tâm ngang của tên: mép trái khung + sqci.C/2 (C = 168/2 = 84), tức giữa khung.
- `public static int NameTop(int frameTop, int lineHeight) => frameTop - lineHeight - NameGap;` (dòng 50)
  > Đỉnh dòng tên: y − font.b() − 10.
- `public static int RowHeight(int lineHeight) => Math.Max(IconSize, lineHeight);` (dòng 53)
  > Cao hàng thẻ: sqag.a(int) = Math.max(20, cao dòng).
- `public static int RowTop(int nameTop, int lineHeight) => nameTop - RowHeight(lineHeight);` (dòng 56)
  > Đỉnh hàng thẻ: sqag.c(y, cao dòng) = y − cao hàng, với y là đỉnh dòng tên.
- `public static int IconLeft(int centerX, int textWidth) => centerX - (textWidth + IconSize + IconGap) / 2;` (dòng 59)
  > Mép trái biểu tượng: sqag.a(cx, rộng chữ) = cx − (rộng + 24)/2 (chia nguyên của Java).
- `public static int TextLeft(int centerX, int textWidth) => IconLeft(centerX, textWidth) + IconSize + IconGap;` (dòng 62)
  > Mép trái chữ: sqag.b = mép trái biểu tượng + 24.
- `public static int IconTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - IconSize) / 2;` (dòng 65)
  > Đỉnh biểu tượng: sqag.d(đỉnh hàng, cao dòng) = đỉnh + (cao hàng − 20)/2.
- `public static int TextTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - lineHeight) / 2;` (dòng 68)
  > Đỉnh chữ thẻ: sqag.e(đỉnh hàng, cao dòng) = đỉnh + (cao hàng − cao dòng)/2.
- `public static uint NameColor(bool self) => self ? 0xFF00FFFFu : 0xFFFFFFFFu;` (dòng 75)
  > Màu tên (sqlp.b): sqlp.u = false vẽ Color.CYAN; u = true giữ màu đang đặt của phông (trắng, vì mỗi lần
  > vẽ xong đều đặt lại Color.WHITE). Frida 30/11 đọc mọi sqlp trên Làng Thanh Khê: đúng một nhân vật u = false,
  > là nhân vật của mình (tên trùng HUD); mọi người khác u = true. [Đo code + Frida]
- `public const uint TagColor = 0xFFFFD660;` (dòng 78)
  > Màu chữ tên sứ quân: sqlp.af = Color(1, 214/255, 96/255, 1) (clinit 0x1299d28). [Đo]
- `public const int NameLineHeight = 17;` (dòng 85)
  > Cao dòng font.b() của phông tên sqey.p = "chelthmsd14": com.a.sqd.b() (0x6c84fc) trả
  > (int)(getLineHeight() × 1,2) với phông msdf com.a.sqa (hằng 1,2 ở 0x6c8e64). Frida 30/11: lớp com.a.sqa,
  > getLineHeight 14,583, b() = 17. Khớp lệnh vẽ: tên ở y = y(sqlp.b) − 27 = − 17 − 10. [Đo code + Frida]
- `public const uint ShadowColor = 0xBF000000;` (dòng 88)
  > Bóng chữ của "chelthmsd14": màu sqb.v = (0, 0, 0, 0,75), lệch mặc định Vector2(2, 2) của com.a.sqc. [Đo]

## Core/Art/CharacterLook.cs

- `public struct CharacterLook` (dòng 8)
  > Ngoại hình và đồ đang mặc của một nhân vật, đủ để ghép hình như game (docs/app/character-sprites.md#mặc-đồ):
  > giới tính và Ẩn Nón (byte 32 và 53 của s2c/1167), tấm mũ, áo, vũ khí (trangBị[0..2]), tấm tóc và mặt.
  > Số tấm nhỏ hơn 1 là ô trống.
- `public int gender;` (dòng 12)
  > 0 nam, 1 nữ
- `public bool hideHat;` (dòng 13)
  > Ẩn Nón: vẽ tóc dù đang đội mũ
- `public int weaponLevel, weaponElement;` (dòng 20)
  > Cấp cường hoá (+N) và mã hệ (1, 2, 4) của vũ khí, chọn hiệu ứng sáng (<see cref="WeaponFx.Code"/>). Người khác:
  > sqcc.aq, sqcc.ar (hai byte giữa bản ghi người chơi, sqpv.a(sqm, sqcc)); của mình: vật phẩm đang cầm.
- `public int FxCode(bool enabled = true) => WeaponFx.Code(weaponLevel, weaponElement, enabled);` (dòng 23)
  > Số hiệu ứng vũ khí (sqi.a(cấp, hệ, bật)); <paramref name="enabled"/> = false cho người khác khi tắt cài đặt.
- `public static int RecolorChannel(int slot) => slot < 2 ? 1 : slot == 2 ? 2 : 0;` (dòng 30)
  > Kênh đổi màu của lớp <paramref name="slot"/> (com.mh.ac.sqa.a(int) 0x2179834): ô 0, 1 (thân, mặt) màu da; ô 2
  > (tóc hoặc mũ) màu tóc; ô 3, 4 (áo, vũ khí) không đổi màu. Bảng màu lấy của chính nhân vật: sqci.f(kênh) 0x96a360
  > trả sqcc.Z (tóc) hoặc sqcc.ab (da).
- `public int[] Layers() => new[]` (dòng 36)
  > Năm lớp theo thứ tự vẽ, như com.mh.sqbr.a(sqcc, …) dựng mảng sqci.x: thân, mặt, mũ hoặc tóc, áo, vũ khí.
  > Mũ thay hẳn lớp tóc (tóc không vẽ bên dưới); ô áo trống vẽ áo mặc định theo giới, ô vũ khí trống vẽ kiếm gỗ.
- `public int DefaultFor(int slot) => slot switch` (dòng 46)
  > Tấm thay thế khi tấm của lớp <paramref name="slot"/> không có (game: sqbr.a(sqbr, int)).

## Core/Art/CharacterMotion.cs

- `public static class CharacterMotion` (dòng 8)
  > Nhịp động tác của nhân vật ghép như game (lớp com.mh.sqci, cha sqfa; đọc bằng Frida trên game 1.1.2 ngày 29/11,
  > docs/app/character-sprites.md#nhịp-động-tác). Game đếm tick sqfa.o từ 0 tới hết bảng rồi quay lại, mỗi tick 40 ms;
  > bước đang vẽ là bảng[tick]. Mỗi bước là chỉ số bước của động tác trong .meta của từng lớp (khung và toạ độ riêng).
- `public const float Tick = 0.04f;` (dòng 11)
  > Thời gian một tick (giây): bảng đứng 18 tick quay vòng trong 0,72 s (quay video: 0,40 s + 0,32 s).
- `public static readonly int[] Stand = { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1 };` (dòng 17)
  > Động tác 0, đứng thở: bảng tĩnh sqci.a[0], đúng bảng sqfa.m của nhân vật trên màn tạo nhân vật.
  > Bước 0 giữ 10 tick, bước 1 giữ 8 tick.
- `public static readonly int[] TableC = { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 };` (dòng 24)
  > Các bảng tĩnh còn lại của sqci (hàng đầu), chưa biết động tác nào dùng: c 6 bước × 3 tick (khớp số bước
  > của động tác 1, chạy), b 4 bước 2-2-2-3 tick (động tác 2 hoặc 5 có 4 bước). Thang dùng bảng riêng của sqcq
  > (<see cref="LadderClimb"/>), không dùng b.
- `public const int JumpMotion = 3, FallMotion = 4;` (dòng 37)
  > Tư thế nhảy và rơi (docs/app/character-sprites.md#nhảy-và-rơi). Bước vẽ là sqfa.m[l][o] (sqci.b 0x957e04:
  > hàng l, tick o); hết hàng thì sang hàng sau. Frida 30/11 (captures/frida/hero3.out), đọc khi bấm nhảy:
  > <list type="bullet">
  > <item>Lên: sqlp.j = 5, sqci G3, m = {{0, 0, 0}, {1}}: o = 0, 1, 2 ở hàng 0 rồi l = 1 giữ bước 1.</item>
  > <item>Rơi: sqlp.j = 6, sqci G4, m = {{0, 0}, {1, 1}, {2, 2}}: 2 tick bước 0 rồi hàng 1 (bước 1); chạm đất hàng 2
  > (bước 2; dump trước đó còn l = 2).</item>
  > </list>
  > Mỗi lần vào trạng thái bắt đầu lại từ l = 0, o = 0. [Đo Frida]
- `public const int LadderMotion = 5;` (dòng 49)
  > Leo thang: hình thang là sqlp.g (com.mh.sqcq), dựng bằng sqbr.i (0x866dfc) với động tác 5 (tham số 5 của
  > sqbr.a(sqcc, int, sqbr×4) ở 0x8670dc), 4 bước. Bảng tick sqcq.g (clinit 0x9a96bc): g[0] = {0, 0, 0}
  > lúc rời thang (trạng thái 3, sqlp.f(3) đặt chế độ 0), g[1] = {1, 2, 3, 1, 2, 3} lúc bám (8) và leo (2).
  > Sửa 30/11: bám thang (8) và leo (2) cùng gọi sqci.b_(1) nên dùng g[1]: bám kéo dài 6 tick, bước 1, 2, 3, 1, 2, 3;
  > chỉ rời thang (3, b_(0)) dùng g[0]. Trên thang chỉ tăng bước khi sqlp.o (đang bấm lên/xuống), cả lúc leo xuống
  > (sqlp.a_ chỉ có sqfa.a_(), o + 1); đổi chiều thì sqcq.j() (o + 1) hoặc sqcq.k() (o − 1) một lần. Bước đang hiện lấy
  > từ PlatformBody.LadderStep. [Đo code]
- `public static int[] Single(int step) => single[System.Math.Max(0, System.Math.Min(step, single.Length - 1))];` (dòng 55)
  > Bảng một bước (dùng lại cùng mảng cho mỗi bước), để giữ một bước cố định khi bước do trạng thái chọn.
- `public static int Step(int[] table, double seconds, bool loop = true)` (dòng 58)
  > Bước của bảng <paramref name="table"/> sau <paramref name="seconds"/> giây; <paramref name="loop"/> false thì giữ bước cuối.

## Core/Art/FxSheet.cs

- `public readonly struct FxFrame` (dòng 6)
  > Chữ nhật cắt trên tấm ảnh (điểm ảnh, gốc trên-trái).
- `public readonly struct FxPiece` (dòng 13)
  > Một mảnh của bước: vẽ khung <see cref="frame"/> ở (<see cref="dx"/>, <see cref="dy"/>) trong hộp động tác.
- `public sealed class FxAction` (dòng 23)
  > Một động tác của tấm .fx: hộp <see cref="width"/> × <see cref="height"/> (điểm ảnh tấm), cờ neo kiểu J2ME
  > <see cref="anchor"/>, các bước (mỗi bước một hay nhiều mảnh) và bảng nhịp → bước (−1 là nhịp không vẽ).
- `public const int HCenter = 1, VCenter = 2, Left = 4, Right = 8, Top = 16, Bottom = 32;` (dòng 26)
  > Cờ neo J2ME, như sqdx.a(sql, …) (0xb1053c) đọc: 1 giữa ngang, 8 phải, 2 giữa dọc, 32 đáy.
- `public int Length => ticks.Length;` (dòng 34)
  > Số nhịp của một vòng.
- `public int StepAt(long tick)` (dòng 37)
  > Bước ở nhịp <paramref name="tick"/> (đếm từ 0): lặp thì quay vòng, không lặp thì dừng ở nhịp cuối; −1 là không vẽ.
- `public (int x, int y) Origin(int x, int y, int divisor = 1)` (dòng 50)
  > Góc trên-trái của hộp khi neo ở (<paramref name="x"/>, <paramref name="y"/>), hộp đã chia <paramref name="divisor"/>
  > (sqdx.c): giữa ngang trừ nửa rộng, phải trừ cả rộng, giữa dọc trừ nửa cao, đáy trừ cả cao (0xb115a4…0xb1176c). [Đo code]
- `public sealed class FxSheet` (dòng 71)
  > File .fx của tấm quái, NPC và hiệu ứng (N + 9 đi với ảnh N.png; docs/app/events/06-map-mobs.md#ảnh-quái,
  > docs/app/map-entities.md). Big-endian, đọc hết tới byte cuối ở cả 86 tấm quái, 39 tấm NPC và các tấm hiệu ứng:
  > <code>
  > u8 2; i32 mã tấm; u16 rộng; u16 cao; u8 0; u16 số khung; số khung × (u16 x, y, w, h)
  > u8 số động tác; mỗi động tác: u8 id; u16 rộng hộp; u16 cao hộp; u8 neo; u8 lặp; u16 phụ; u8 số bước;
  >   số bước × (u8 số mảnh; số mảnh × (u16 khung; i16 dx; i16 dy)); u16 n; n × i16 bước của mỗi nhịp (−1 không vẽ)
  > </code>
  > Trong game là com.mh.sqdu (khung m/n) và sqdv (động tác), vẽ bằng com.mh.sqdx.
- `public const float TickSeconds = 0.04f;` (dòng 74)
  > Một nhịp = một tick 40 ms của bộ đếm sqfa.o, lớp chung của NPC, quái và nhân vật (Frida: sqfa.o của sqci tăng ~40 ms mỗi bước, docs/app/character-sprites.md#nhịp-động-tác; tick com.mh.sqes 0.04 ở 0xbdbbe0). [Đo code + Frida]
- `public FxAction Action(int id)` (dòng 81)
  > Động tác có mã <paramref name="id"/>, hoặc null.

## Core/Art/Recolor.GameRamps.cs

- `using System.Collections.Generic;` (dòng 4)
  > Sinh từ captures/cc1-2026-11-29/ramps2.json (.claude/skills/mock-ui/scripts/frida/ramps.js): dải màu do chính game
  > (bản 1.1.2) dựng cho mọi màu trong bộ lựa chọn, đọc bằng Frida qua com.mh.ac.sqh.a(sqb) và sqh.d(hàng)
  > (docs/app/character-sprites.md#dải-màu). Mỗi dải 256 màu RGB, ô i ứng với độ sáng i/255.
- `[Key(RecolorChannel.Hair, 0xD1F9FF)] = new uint[]` (dòng 13)
  > Tóc số 2: D1F9FF
- `[Key(RecolorChannel.Hair, 0x82817E)] = new uint[]` (dòng 33)
  > Tóc số 3: 82817E
- `[Key(RecolorChannel.Hair, 0xCA1C19)] = new uint[]` (dòng 53)
  > Tóc số 4: CA1C19
- `[Key(RecolorChannel.Hair, 0xD35616)] = new uint[]` (dòng 73)
  > Tóc số 5: D35616
- `[Key(RecolorChannel.Hair, 0xD8CE27)] = new uint[]` (dòng 93)
  > Tóc số 6: D8CE27
- `[Key(RecolorChannel.Hair, 0xEA2783)] = new uint[]` (dòng 113)
  > Tóc số 7: EA2783
- `[Key(RecolorChannel.Hair, 0x7D2909)] = new uint[]` (dòng 133)
  > Tóc số 8: 7D2909
- `[Key(RecolorChannel.Hair, 0x335AA3)] = new uint[]` (dòng 153)
  > Tóc số 9: 335AA3
- `[Key(RecolorChannel.Hair, 0x49D2FF)] = new uint[]` (dòng 173)
  > Tóc số 10: 49D2FF
- `[Key(RecolorChannel.Hair, 0x355C52)] = new uint[]` (dòng 193)
  > Tóc số 11: 355C52
- `[Key(RecolorChannel.Hair, 0x3BB4B2)] = new uint[]` (dòng 213)
  > Tóc số 12: 3BB4B2
- `[Key(RecolorChannel.Hair, 0x278821)] = new uint[]` (dòng 233)
  > Tóc số 13: 278821
- `[Key(RecolorChannel.Hair, 0x43D540)] = new uint[]` (dòng 253)
  > Tóc số 14: 43D540
- `[Key(RecolorChannel.Hair, 0xB934B7)] = new uint[]` (dòng 273)
  > Tóc số 15: B934B7
- `[Key(RecolorChannel.Skin, 0xFFE9D4)] = new uint[]` (dòng 293)
  > Da số 2: FFE9D4
- `[Key(RecolorChannel.Skin, 0xA27A4B)] = new uint[]` (dòng 313)
  > Da số 3: A27A4B
- `[Key(RecolorChannel.Skin, 0xE2E1E6)] = new uint[]` (dòng 333)
  > Da số 4: E2E1E6
- `[Key(RecolorChannel.Skin, 0xFF925C)] = new uint[]` (dòng 353)
  > Da số 5: FF925C

## Core/Art/Recolor.cs

- `public enum RecolorChannel` (dòng 6)
  > Kênh đổi màu, đánh số như game (trường a của com.mh.ac.sqb): 1 da, 2 tóc.
- `public static partial class Recolor` (dòng 26)
  > Đổi màu tóc và da như game: shader lấy độ sáng Rec.601 của điểm ảnh tra vào một dải 256 màu, chỉ ở vùng trắng
  > của mặt nạ mN.png (docs/app/character-sprites.md#đổi-màu).
  > Dải màu của game: mỗi kênh có 5 màu gốc xếp từ tối đến sáng (<see cref="HairSource"/>, <see cref="SkinSource"/>,
  > bảng tĩnh của com.mh.ac.sqk) và một mốc chính là màu thứ 4 (chỉ số 3). Màu đích nằm đúng ở độ sáng của mốc chính,
  > tối dần về đen bên dưới, sáng dần về trắng bên trên. Màu đích trùng mốc chính thì game không đổi màu.
  > Với các màu trong bộ lựa chọn, <see cref="Ramp"/> trả đúng dải do game dựng (đọc bằng Frida, Recolor.GameRamps.cs).
  > Màu khác dùng bản xấp xỉ: nội suy tuyến tính đen → màu đích (ở mốc chính) → trắng. Bản xấp xỉ cùng mốc với game
  > nhưng chưa có sắc nhẹ của màu gốc mà game giữ lại ở vùng tối.
- `public static readonly uint[] HairSource = { 0x262640, 0x3A3B59, 0x56566C, 0x77778D, 0xBDC3FF };` (dòng 31)
  > 5 màu gốc của tóc, tối đến sáng (com.mh.ac.sqk.a(2)).
- `public static readonly uint[] SkinSource = { 0x963903, 0xFB650E, 0xFC9255, 0xFED3BA, 0xF2F2F2 };` (dòng 34)
  > 5 màu gốc của da, tối đến sáng (com.mh.ac.sqk.a(1)).
- `public const int MainIndex = 3;` (dòng 37)
  > Chỉ số mốc chính trong bảng màu gốc (com.mh.ac.sqk.b(kênh) = 3 ở cả hai kênh).
- `public static uint MainColor(RecolorChannel channel) => Source(channel)[MainIndex];` (dòng 42)
  > Màu gốc chính của kênh: tóc 77778D, da FED3BA.
- `public static float Anchor(RecolorChannel channel) => Luma(MainColor(channel));` (dòng 45)
  > Độ sáng (0–1) nơi game đặt màu đích: độ sáng của màu gốc chính.
- `public static float Luma(uint rgb) =>` (dòng 48)
  > Độ sáng Rec. 601 (0–1) của một màu (A bị bỏ qua), như trong shader.
- `public static bool Changes(RecolorChannel channel, uint target) => (target & 0xFFFFFF) != MainColor(channel);` (dòng 52)
  > Có cần đổi màu không: game bỏ qua khi màu đích trùng màu gốc chính.
- `public static bool IsExact(RecolorChannel channel, uint target) => GameRamps.ContainsKey(Key(channel, target & 0xFFFFFF));` (dòng 55)
  > Có dải màu chính xác do game dựng cho màu này không.
- `public static uint[] Ramp(RecolorChannel channel, uint target)` (dòng 58)
  > Dải 256 màu ARGB (đục) cho màu đích <paramref name="target"/> trên kênh <paramref name="channel"/>.
- `public static uint[] Approximate(uint target, float anchor)` (dòng 71)
  > Đen → màu đích ở độ sáng <paramref name="anchor"/> → trắng, nội suy tuyến tính trên RGB.

## Core/Art/SpriteMeta.cs

- `public readonly struct SpriteStep` (dòng 7)
  > Một bước của động tác: vẽ khung <see cref="frame"/> ở (<see cref="x"/>, <see cref="y"/>) trên khung chung.
- `public sealed class SpriteAnim` (dòng 14)
  > Một động tác: các bước nối nhau; <see cref="count"/> là số khung trong ảnh riêng (chỉ phiên bản 1).
- `public readonly struct SpriteFrame` (dòng 21)
  > Chữ nhật cắt trên tấm ảnh, toạ độ ảnh: gốc trên-trái, y tăng xuống dưới.
- `public sealed class SpriteMeta` (dòng 34)
  > File (N + 99).meta đi kèm tấm nhân vật N.png (docs/app/character-sprites.md), big-endian.
  > Phiên bản 3: các khung cắt trên tấm và 10 động tác trên khung chung 168 × 162.
  > Phiên bản 1 (đồ sự kiện vẽ pixel): mỗi động tác là ảnh riêng N + thứTự, gồm count khung xếp ngang,
  > vẽ phóng ×3 (<see cref="Scale"/>).
- `public int Scale => version == 1 ? 3 : 1;` (dòng 43)
  > Hệ số phóng ảnh và toạ độ: 3 với phiên bản 1, 1 với phiên bản 3.
- `public SpriteStep Step(int anim, int step)` (dòng 83)
  > Bước <paramref name="step"/> của động tác <paramref name="anim"/> (vòng lại khi vượt số bước).

## Core/Art/WeaponFx.cs

- `public static class WeaponFx` (dòng 18)
  > Hiệu ứng sáng của vũ khí trên bản đồ, như gói com.mh.af của game 1.1.2 (docs/app/character-sprites.md#hiệu-ứng-vũ-khí).
  > Chọn hiệu ứng: sqi.a(sqcc) (0x235f1b0) lấy cấp cường hoá (+N) và hệ của vũ khí: của mình từ vật phẩm đang cầm
  > (sqf.q, sqf.a()), người khác từ hai byte sqcc.aq, sqcc.ar (sqpv.a(sqm, sqcc) 0x18e89d8,
  > đọc giữa bản ghi người chơi ở sqpv.aa70 0x18f1104, chỉ khi sqn.a(m).e(); chỗ đúng trong s2c/1167 chưa đo). Rồi sqi.a(cấp, hệ, bật) (0x23610b8) gói thành một số:
  > bit 0–1 = hệ + 1, bit 2–4 = bậc, bit 5 = cấp 16. Bậc = max(0, <see cref="Grade"/>[cấp] − 1) (af.sqh.a 0x235a4a0).
  > Người khác chỉ có hiệu ứng khi bật cài đặt sqlr.l().
- `public static readonly int[] Grade = { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 };` (dòng 21)
  > Bậc của ô vật phẩm theo cấp +0…+16: bảng com.mh.q.sqe.d (byte[17], clinit 0x1d4c700). [Đo]
- `public static readonly string[] Elements = { "fire", "lightning", "frost" };` (dòng 27)
  > Tên hệ trong file wfx_*.dat = mảng af.sqh.a (clinit 0x235dd80: chuỗi pool 0x272a6 "fire", rồi "lightning",
  > "frost"), theo chỉ số af.sqh.b: hệ 1 → 0, 2 → 1, 4 → 2. [Đo]
- `public static readonly uint[] TierColors = { 0, 0x46B0FF, 0xC864FF, 0xFFB028, 0xFF562E };` (dòng 30)
  > Màu quầng theo bậc 1…4 (af.sqh.b int[5], clinit 0x235dd80): xanh, tím, cam, đỏ. [Đo]
- `public static readonly float[] TierStrength = { 0, 0.7f, 0.8f, 0.9f, 1f };` (dòng 33)
  > Độ đậm theo bậc (af.sqh.c float[5]). [Đo]
- `public static readonly bool[] Pulses = { false, false, false, false, true, true };` (dòng 36)
  > Bậc ô vật phẩm có nhịp sáng (q.sqe.l boolean[6]): chỉ bậc 4 và 5. [Đo]
- `public static readonly float[] Pulse =` (dòng 39)
  > Nhịp sáng 48 bước (q.sqe.m float[48]): 0,85 → 1 → 0,7 → 0,85. [Đo]
- `public const int LoopFrames = 12;` (dòng 48)
  > Số khung của một vòng lửa/sét/băng (af.sqh.a(long) 0x235ae68: (t·480/1000) mod 12). [Đo]
- `public const float LoopFps = 12;` (dòng 53)
  > Khung mỗi giây của vòng hiệu ứng: game lấy (sqfr.c · 480 / 1000) mod 12 (0x235ae68). Frida 30/11: sqfr.c tăng 163 trong
  > 6,48 s, tức một tick 40 ms, nên 0,48 khung mỗi tick = 12 khung/giây. [Đo code + Frida]
- `public const float PulseFps = 25;` (dòng 55)
  > Bước nhịp sáng mỗi giây: bước = sqfr.c mod 48 (0x1d4033c), sqfr.c tăng mỗi tick 40 ms (Frida) → 25 bước/giây. [Đo]
- `public static int Tier(int level) => level < 1 || level >= Grade.Length ? 0 : Math.Max(0, Grade[level] - 1);` (dòng 58)
  > Bậc hiệu ứng 0…4 theo cấp cường hoá (af.sqh.a): +5…+8 là 1, +9…+12 là 2, +13, +14 là 3, +15, +16 là 4.
- `public static int ElementIndex(int element) => element switch { 1 => 0, 2 => 1, 4 => 2, _ => -1 };` (dòng 61)
  > Chỉ số hệ (0 fire, 1 lightning, 2 frost) theo mã hệ 1, 2, 4 (af.sqh.b); −1 khi không có hệ.
- `public static int Code(int level, int element, bool enabled = true)` (dòng 64)
  > Số hiệu ứng như sqi.a(cấp, hệ, bật): 0 khi không bật hoặc bậc 0.
- `public static int TierOf(int code) => code >> 2 & 7;` (dòng 72)
  > Bậc trong số hiệu ứng (sqi.a(int) 0x236152c: (v &gt;&gt; 2) &amp; 7).
- `public static int ElementOf(int code) => (code & 3) - 1;` (dòng 74)
  > Chỉ số hệ trong số hiệu ứng (sqi.c: (v &amp; 3) − 1), −1 là không có hệ.
- `public static bool Flash(int code) => (code >> 5 & 1) != 0;` (dòng 76)
  > Có sao lấp lánh của +16 không (sqi.b: bit 5).
- `public static float GlowAlpha(int tier, int step)` (dòng 83)
  > Độ đục của quầng (af.sqh.a(int, int) 0x235b894): sức[bậc] × 0,8 × q.sqd.a(bậc + 1, bước). Hàm đó (0x1d40808)
  > trả 1 khi q.sqe.l[bậc ô] sai, không thì q.sqe.m[bước] (chỉ đọc trường m, 0x1d40bbc). Bước =
  > q.sqd.a(t, i) (0x1d4033c) = (t + i) mod 48. [Đo]
- `public static float Edge(float reach, float nearStep) => 255f - reach * nearStep;` (dòng 95)
  > Ngưỡng của shader wfx.frag: setUniformf("u_edge", af.sqh.a(sqj, bậc)) (sqg 0x2341268), với
  > af.sqh.a(sqj, bậc) (0x235bd54) = 255 − sqj.f (nearStep) × sqj.g[bậc] (reach). [Đo]
- `public static float Keep(float near255, float edge) => Math.Max(0f, Math.Min(1f, (near255 - edge + 15f) / 30f));` (dòng 98)
  > Phần giữ lại của shader: clamp((n − edge + 15) / 30, 0, 1) (wfx.frag; cùng công thức af.sqh.a(F, F) 0x235c254).
- `public struct WfxFrame` (dòng 102)
  > Một khung trong trang hiệu ứng: chữ nhật trên trang và góc trên-trái so với khung vũ khí (điểm ảnh ×2).
- `public sealed class WfxSub` (dòng 110)
  > Một khung của tấm vũ khí trong wfx_*.dat (mục subs, cùng thứ tự với khung trong .meta).
- `public bool smear;` (dòng 114)
  > loop: vòng 12 khung vẽ theo khung 0 rồi biến đổi bằng <see cref="affine"/>; smear: một khung tĩnh riêng.
- `public float[] affine;` (dòng 116)
  > x' = a·x + b·y + c, y' = d·x + e·y + f, từ toạ độ khung 0 sang khung này; null với smear.
- `public sealed class WfxSheet` (dòng 120)
  > File wfx_&lt;meta&gt;.dat (JSON trong gói base, docs/app/artifact.md) của một tấm vũ khí.
- `public readonly float[] reach = new float[5];` (dòng 125)
  > Tầm với theo bậc 1…4 (ô 0 bỏ trống), đơn vị logic.
- `public readonly Dictionary<string, WfxElement> elements = new Dictionary<string, WfxElement>();` (dòng 128)
  > Theo hệ: loop[bậc] 12 khung, smear[khung vũ khí][bậc].
- `public bool TryFrame(string element, int tier, int sub, int loopFrame, out WfxFrame frame)` (dòng 138)
  > Khung hiệu ứng của hệ <paramref name="element"/>, bậc <paramref name="tier"/> cho khung vũ khí <paramref name="sub"/>.
- `static class Json` (dòng 228)
  > Đọc JSON tối giản (object, mảng, số, chuỗi, true/false/null) cho file dữ liệu của game; không phụ thuộc Unity.

## Core/Auth/AccountRules.cs

- `public sealed class RegisterForm` (dòng 8)
  > Các ô của form đăng ký, theo form đăng ký trong game (lớp com.g.e.sqfx của bản 1.1.1).
- `public static class AccountRules` (dòng 22)
  > Luật nhập tên tài khoản, mật khẩu, họ tên, ngày sinh, số điện thoại, tên nhân vật. Trả null khi hợp lệ, hoặc câu báo lỗi.
  > Độ dài và câu báo lỗi của form đăng ký lấy từ chuỗi trong thư viện của game (bản 1.1.1).
- `public const int BirthYears = 100;` (dòng 29)
  > Ô năm của ngày sinh liệt kê từ năm nay lùi về trước bấy nhiêu năm.
- `public const int CharacterMin = 5, CharacterMax = 15;` (dòng 31)
  > Tên nhân vật 5–15 ký tự, như game ("Tên nhân vật từ 5 đến 15 ký tự!").
- `static readonly Regex UsernamePattern = new Regex("^[a-z0-9_]+$");` (dòng 35)
  > Game chỉ kiểm độ dài; giới hạn ký tự là của bản này, để tên đăng nhập không có dấu cách hay dấu tiếng Việt.
- `public static string NormalizeFullName(string fullName) =>` (dòng 40)
  > Bỏ khoảng trắng hai đầu, gộp nhiều dấu cách liền nhau, đưa chữ có dấu về dạng dựng sẵn (NFC).
- `public static string CheckRegister(RegisterForm f, DateTime today)` (dòng 91)
  > Lỗi đầu tiên theo thứ tự các ô trên form.
- `foreach (char ch in n)` (dòng 104)
  > Giới hạn ký tự là của bản này; game chỉ báo độ dài.

## Core/Auth/AuthService.cs

- `[Serializable]` (dòng 12)
  > Lựa chọn ở màn tạo nhân vật: chỉ số trên mỗi hàng của <see cref="CharacterOptionSet"/>, như game gửi sáu số
  > (giới tính, khuôn mặt, kiểu tóc, màu da, màu tóc, hệ). Màu thật lấy từ bảng lựa chọn.
- `public int element;` (dòng 21)
  > Chỉ số trên hàng Hệ; mã hệ (1, 2, 4) lưu ở <see cref="CharacterRecord.element"/>.
- `public int element;` (dòng 33)
  > Mã hệ: 1 Hỏa, 2 Lôi, 4 Thủy (như byte hệ trong s2c/9).
- `public int hat, clothing, weapon;` (dòng 36)
  > Tấm đồ đang mặc (trangBị[0..2] của s2c/1167; 0 là ô trống) và Ẩn Nón.
- `public int weaponLevel, weaponElement;` (dòng 39)
  > Cấp cường hoá (+N) và mã hệ của vũ khí: chọn hiệu ứng sáng (docs/app/character-sprites.md#hiệu-ứng-vũ-khí).
- `public Games.Core.Art.ClanTag clan;` (dòng 41)
  > Sứ quân (cuối bản ghi s2c/1167, cập nhật bằng s2c/1267), hiện thành thẻ trên đầu; null hoặc id ≤ 0 là chưa vào.
- `public CharacterRecord Clone()` (dòng 47)
  > Bản sao sâu: dịch vụ trả bản sao để màn chơi (dữ liệu giả MockWorld, thử đồ) sửa thoải mái mà không ghi ngược vào tài
  > khoản đã lưu.
- `[Serializable]` (dòng 57)
  > Tài khoản lưu trên máy: mật khẩu chỉ giữ dạng băm PBKDF2-SHA256 có muối.
- `public string birthDate = "";` (dòng 63)
  > Năm-tháng-ngày, như game gửi (<see cref="AccountRules.DateFormat"/>).
- `public interface IAccountStore` (dòng 91)
  > Nơi giữ tài khoản. Bản chạy trên máy lưu file; bản thật gọi server.
- `public interface IAuthService` (dòng 98)
  > Đăng ký, đăng nhập, tạo nhân vật. Bản thật sẽ là một lớp gọi server cùng giao diện này.
- `public sealed class LocalAuthService : IAuthService` (dòng 114)
  > Đăng ký/đăng nhập không cần server, để chạy thử các màn hình trên máy.
- `public LocalAuthService(IAccountStore store, int delayMs = 0)` (dòng 121)
  > <param name="delayMs">Chờ giả như gọi mạng, để thấy trạng thái "đang xử lý" trên màn hình.</param>
- `public bool Relaxed { get; set; }` (dòng 132)
  > Chế độ thử giao diện: bỏ mọi luật kiểm tra. Đăng ký nhận ô trống (tên trống thì tự đặt), tên đã có thì vào luôn
  > tài khoản đó; đăng nhập luôn được (tài khoản chưa có thì tự tạo, không kiểm mật khẩu); tạo nhân vật nhận tên
  > và hệ bất kỳ. Chỉ dùng khi chạy thử, không bao giờ bật cho người chơi thật.
- `AccountRecord FindOrCreate(string username, RegisterForm form)` (dòng 160)
  > Chế độ thử: tài khoản theo tên (tên trống thì đặt "thu_" + giờ), chưa có thì tạo không cần luật nào.
- `public int load = 1;` (dòng 258)
  > 0 bảo trì, 1 vắng, 2 đông, 3 đầy.

## Core/Auth/CharacterOptions.cs

- `[Serializable]` (dòng 10)
  > Một lựa chọn trên một hàng của màn tạo nhân vật: tên hiện trên ô, bảng màu (hàng màu), tấm ảnh (hàng tóc, mặt)
  > và giới tính dùng được.
- `public const int AnyGender = -1, Male = 0, Female = 1;` (dòng 14)
  > Giới tính như trường gender của vật phẩm (data/items.json): 0 nam, 1 nữ; −1 là cả hai.
- `public uint swatch;` (dòng 19)
  > Màu đại diện khi bảng màu không nói được màu nào là chính (bảng màu gốc nhiều màu); 0 là không có.
- `public int sheet;` (dòng 21)
  > Số tấm ảnh nhân vật (tóc 50000…, mặt 60000…), 0 với hàng không có hình.
- `public uint MainColor => swatch != 0 ? swatch : palette.Length > 0 ? palette[0] : 0xFFFFFFFF;` (dòng 32)
  > Màu đại diện để tô hình xem trước: <see cref="swatch"/> nếu có, không thì màu đầu của bảng màu, hoặc trắng.
- `public bool Recolors => palette.Length == 1;` (dòng 38)
  > Có đổi màu hình gốc không. Như khối ngoại hình của server: bảng một màu là màu đích để đổi;
  > bảng nhiều màu (chính các màu gốc của hình) hoặc rỗng là giữ nguyên màu vẽ.
- `public sealed class CharacterOptionSet` (dòng 51)
  > Các hàng của màn tạo nhân vật (lớp com.g.r.sqbp ở bản 1.1.1, com.g.t.sqbp ở 1.1.2). Chỉ số hàng bên dưới theo
  > bảng chuỗi của game (Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ); màn hiện theo <see cref="DisplayOrder"/>.
  > Kiểu tóc và khuôn mặt chia theo giới tính: đổi giới thì danh sách tóc, mặt đổi theo
  > (docs/app/character-sprites.md#giới-tính). Trong game danh sách do server gửi (gói s2c/8); bộ mặc định dưới đây
  > chép đúng s2c/8 bắt ngày 29/11 (tài khoản chưa có nhân vật, 18 mục, docs/app/character-creation-options.md):
  > tên, tấm, thứ tự và bảng màu.
- `public static readonly int[] DisplayOrder = { Gender, Element, Face, Hair, HairColor, Skin };` (dòng 58)
  > Thứ tự các hàng trên màn của game, từ trên xuống (đo trong game 1.1.2 bằng Frida).
- `public static readonly int[] ElementIds = { 1, 2, 4 };` (dòng 61)
  > Mã hệ, như byte hệ của nhân vật trong s2c/9: 1 Hỏa, 2 Lôi, 4 Thủy.
- `public List<CharacterChoice> Choices(int row, int gender) => rows[row].FindAll(c => c.FitsGender(gender));` (dòng 72)
  > Các lựa chọn của hàng dùng được với giới tính <paramref name="gender"/>.
- `public CharacterChoice Get(int row, int index, int gender)` (dòng 77)
  > Lựa chọn thứ <paramref name="index"/> trong danh sách của giới tính đó (kẹp vào khoảng hợp lệ).
- `public int Count(int row) => Count(row, CharacterChoice.Male);` (dòng 84)
  > Hàng không chia theo giới (giới tính, màu, hệ).
- `public static int GenderOf(Appearance a) => a.gender == 1 ? CharacterChoice.Female : CharacterChoice.Male;` (dòng 89)
  > Giới tính của lựa chọn ở hàng Giới Tính: 0 nam, 1 nữ.
- `public static string ElementName(int elementId)` (dòng 92)
  > Tên hệ theo mã hệ (1, 2, 4), hoặc chuỗi rỗng.
- `public string Check(Appearance a)` (dòng 99)
  > Kiểm tra các chỉ số đã chọn nằm trong danh sách (tóc, mặt theo giới đã chọn). Trả null khi hợp lệ.
- `public static readonly uint[] HairKeep =` (dòng 109)
  > Bảng 9 màu gốc của tóc mà server gửi cho màu tóc "giữ nguyên" (khối ngoại hình).
- `public static readonly uint[] SkinKeep = { 0xFFF2F2F2, 0xFFFED3BA, 0xFF963903, 0xFFFB650E, 0xFFFC9255 };` (dòng 113)
  > Bảng 5 màu gốc của da mà server gửi cho màu da "giữ nguyên".
- `public static readonly int[] MaleHair = { 50100, 50400, 50500 }, FemaleHair = { 50000, 50200, 50300 };` (dòng 116)
  > Tấm tóc và mặt theo giới, theo thứ tự trong s2c/8 (237/237 người chơi cũng đúng nhóm giới này).
- `public static readonly string[] MaleHairNames = { "Ngố", "Nhím", "Thư Sinh" }, FemaleHairNames = { "Đuôi Gà", "Ngắn", "Búi" };` (dòng 120)
  > Tên tóc và mặt trong s2c/8, cùng thứ tự với các mảng tấm ở trên.
- `public static readonly string[] HairColorNames =` (dòng 125)
  > Tên 15 màu tóc trong s2c/8 (mã bảng màu 100, 200 … 1500 cộng số thứ tự kiểu tóc), cùng thứ tự với <see cref="HairColors"/>.
- `public static readonly string[] SkinColorNames = { "Vàng", "Trắng", "Đen", "Tái", "Đỏ" };` (dòng 132)
  > Tên 5 màu da trong s2c/8 (mục thân 99000, mã 116, 216 … 516 nam, 117 … 517 nữ), cùng thứ tự với <see cref="SkinColors"/>.
- `public static readonly uint[] HairColors =` (dòng 138)
  > Màu tóc theo số thứ tự của server, số 1 ở ô 0 (bảng màu gốc <see cref="HairKeep"/>, ô 0 ở đây chỉ để giữ chỗ).
  > Trùng từng màu với s2c/8 (29/11) và với khối ngoại hình của 237 người chơi.
- `public static readonly uint[] SkinColors = { 0, 0xFFFFE9D4, 0xFFA27A4B, 0xFFE2E1E6, 0xFFFF925C };` (dòng 145)
  > Màu da theo số thứ tự của server, số 1 ở ô 0 (bảng màu gốc <see cref="SkinKeep"/>).
- `for (int i = 0; i < SkinColors.Length; i++)` (dòng 163)
  > Màu tóc và màu da theo số thứ tự server dùng trong khối ngoại hình (số i ở ô i − 1). Số 1 là bảng màu gốc,
  > giữ nguyên màu vẽ (s2c/8: 9 màu gốc của tóc, 5 của da); các số khác là một màu đích để tô.

## Core/Controls/Stick.cs

- `public static class Stick` (dòng 6)
  > Tính hướng di chuyển từ joystick ảo hoặc phím, ra vector trong vòng tròn đơn vị.
- `public static (float x, float y) Value(float dx, float dy, float radius, float deadZone = DefaultDeadZone)` (dòng 14)
  > Núm lệch (<paramref name="dx"/>, <paramref name="dy"/>) so với tâm, joystick bán kính <paramref name="radius"/>.
  > Lệch dưới vùng chết thì đứng yên; vượt bán kính thì giữ độ dài 1; ở giữa thì tăng đều từ 0 tới 1.
- `public static (float x, float y) Keys(bool left, bool right, bool down, bool up)` (dòng 25)
  > Hướng từ phím (mũi tên/WASD): bấm chéo hai phím thì vẫn dài 1, bấm hai phím ngược nhau thì triệt tiêu.
- `public static (float x, float y) Clamp(float dx, float dy, float radius)` (dòng 38)
  > Giới hạn vị trí núm trong vòng bán kính <paramref name="radius"/> (để vẽ núm).
- `public sealed class ActionLatch` (dòng 50)
  > Gom nút bấm từ nhiều nguồn (nút ảo, tay cầm) và chốt theo khung hình: một lần nhấn được thấy ở đúng một khung,
  > dù sự kiện chạm tới trước hay sau script đọc nó trong cùng khung. Tối đa 32 nút (chỉ số 0–31).
- `void Sync(int now)` (dòng 71)
  > Sang khung mới: các lần nhấn chờ trở thành "vừa nhấn" của khung này.
- `public bool Pressed(int action, int now)` (dòng 80)
  > Vừa nhấn trong khung <paramref name="now"/>.

## Core/Items/ItemCatalog.cs

- `public sealed class ItemDef` (dòng 12)
  > Một món trong bảng vật phẩm của game (file it1, docs/app/events/13-drops-items.md#bảng-vật-phẩm; repo:
  > data/items.json). Bảng chỉ có phần chung của món; chỉ số, hệ, cường hoá, phẩm chất, độ bền nằm trong từng bản ghi vật
  > phẩm (<see cref="ItemStack"/>).
- `public bool IsEquipment => ItemCatalog.EquipKind(type) >= 0;` (dòng 18)
  > Mặc được (nón, áo, vũ khí, nhẫn, cánh, thú cưng/Huyết Châu, danh hiệu, giày, dây chuyền).
- `public sealed class ItemStack` (dòng 27)
  > Một bản ghi vật phẩm (túi đồ, ô trang bị, thư, chợ): như bản ghi trong s2c/9, s2c/1187
  > (docs/app/events/12-skills-items.md#bản-ghi-vật-phẩm): mã, số lượng, độ bền (-1: không có), hệ (1 Hỏa, 2 Lôi, 4 Thủy;
  > 0 không có), cường hoá (field0), khoá giao dịch (field1 = 0), phẩm chất (field4), các dòng chỉ số.
- `public List<KeyValuePair<int, int>> stats = new List<KeyValuePair<int, int>>();` (dòng 32)
  > Các dòng chỉ số (mã chỉ số it0, giá trị).
- `public sealed class ItemCatalog` (dòng 49)
  > Đọc Resources/ItemCatalog.txt (src/cli/export-item-art.ts): dòng S là mẫu chỉ số, dòng I là một món.
- `public static readonly string[] QualityNames = { "Thường", "Hiếm", "Quý", "Sử Thi" };` (dòng 52)
  > Tên phẩm chất theo field4 (chuỗi "Thường", "Hiếm", "Quý", "Sử Thi" trong .so; com.mh.s.sqm "Phẩm chất: ").
- `public static string TypeName(int type)` (dòng 55)
  > Tên loại (data/items.json types).
- `public static int EquipKind(int type)` (dòng 85)
  > Ô trang bị trong cửa sổ Bản thân theo loại món, tính bằng chỉ số ảnh chờ (equip_slot_placeholders: 0 nón, 1 áo, 2 tóc,
  > 3 huy hiệu, 4 vũ khí, 5 nhẫn, 6 cánh, 7 thú, 8 giày, 9 dây chuyền). -1: không mặc được.
  > Theo com.g.h.sqp (clinit 0x30a4538): ô thứ i (cột trái 0–4 rồi cột phải 5–9) giữ món loại a[i] =
  > {0, 1, 8, 6, 7, 2, 3, 9, 4, 5} và vẽ ảnh chờ h[i] = {0, 1, 8, 2, 3, 4, 5, 9, 6, 7}; nên loại t → ảnh chờ h[a⁻¹(t)]:
  > danh hiệu (7) nằm ô 4, ảnh chờ huy hiệu (3); loại 6 (không món nào trong bảng) là ô tóc. [Đo code]
- `public string StatText(int stat, int value)` (dòng 116)
  > Một dòng chỉ số theo mẫu it0, như com.mh.s.sqj.a() vẽ trong bảng chi tiết: "# phòng thủ" → "+ 7 phòng thủ",
  > "#% chí mạng" → "+ 3% chí mạng": com.mh.s.sqj.a() (0x1ed4f60) thay "#" bằng "+ " + số, số âm "- " + |số|. [Đo code]

## Core/Match3/Board.cs

- `public readonly struct Move : IEquatable<Move>` (dòng 6)
  > Một nước đổi chỗ hai ô kề nhau, toạ độ (hàng, cột), hàng 0 ở trên.
- `public bool Equals(Move o) =>` (dòng 21)
  > Cùng hai ô, không kể thứ tự.
- `public sealed class Board` (dòng 37)
  > Bàn N×N lưu theo hàng: index = hàng × N + cột.

## Core/Match3/Piece.cs

- `public static class Piece` (dòng 8)
  > Mã viên trên bàn. Viên thường 0..5, vàng 0x46. Viên đặc biệt 10..69 có loại = mã % 10
  > (10 là kiếm lửa), ăn chung với viên thường cùng loại và khi bị ăn thì nổ thêm 3×3.
  > Ô trống là -1, ô chưa biết là -2.
- `public static readonly short[] Kinds = { Sword, Heart, YinYang, Peach, Drop, Star, Gold };` (dòng 22)
  > Các loại viên thường, theo thứ tự dùng cho trọng số (vàng ở cuối).
- `public static int KindIndex(short v)` (dòng 31)
  > Vị trí của loại trong <see cref="Kinds"/>, -1 nếu không phải viên.

## Core/Match3/Refill.cs

- `public sealed class ListRefill : IRefill` (dòng 7)
  > Viên mới lấy lần lượt từ một danh sách (ví dụ danh sách server gửi). Hết thì trả ô trống.
- `public sealed class RandomRefill : IRefill` (dòng 23)
  > Viên mới ngẫu nhiên theo tỉ lệ từng loại (mặc định đều 7 loại), một phần kiếm thành kiếm lửa.
  > Tỉ lệ đo được ở game gốc: mỗi loại khoảng 14%, 1/10 số kiếm là kiếm lửa.
- `public RandomRefill(Random rng, double[] weights = null, double fireShareOfSwords = 0.1)` (dòng 31)
  > <param name="weights">Tỉ lệ theo <see cref="Piece.Kinds"/>; null là đều nhau.</param>
  > <param name="fireShareOfSwords">Phần kiếm thành kiếm lửa (0..1).</param>
- `public static class BoardHash` (dòng 55)
  > CRC32 (IEEE) của các ô, mỗi ô một byte, theo hàng. Dùng để kiểm hai bên giữ cùng bàn.

## Core/Match3/Rules.cs

- `public readonly struct Fall` (dòng 7)
  > Một ô rơi từ <see cref="From"/> xuống <see cref="To"/> trong một đợt.
- `public readonly struct Spawn` (dòng 14)
  > Viên mới rơi vào ô <see cref="Cell"/>.
- `public sealed class Wave` (dòng 22)
  > Một đợt: các ô bị xoá (cả ô bị nổ), các ô rơi, các viên mới. Dùng để vẽ hoạt hình.
- `public sealed class Outcome` (dòng 32)
  > Kết quả một nước: số viên mỗi loại đã ăn (theo <see cref="Piece.Kinds"/>), các đợt, thêm lượt.
- `public interface IRefill` (dòng 51)
  > Nguồn viên mới cho các ô trống.
- `short Next();` (dòng 54)
  > Viên tiếp theo, hoặc <see cref="Piece.Empty"/> khi hết.
- `public static class Rules` (dòng 66)
  > Luật bàn cờ match-3:
  > 1. đổi chỗ hai ô kề nhau, hợp lệ khi tạo được ít nhất một đoạn ≥ 3;
  > 2. mọi đoạn ngang/dọc ≥ 3 cùng loại bị xoá trong cùng một đợt; viên đặc biệt bị xoá thì nổ thêm 3×3, nổ lan;
  > 3. trong mỗi cột, viên còn lại rơi xuống đáy;
  > 4. lấp ô trống từng cột trái → phải, trong cột từ ô trống dưới cùng lên;
  > 5. còn đoạn mới thì lặp lại 2–4;
  > 6. có đoạn ≥ 4 ở bất kỳ đợt nào thì được thêm lượt.
- `public static bool[] FindRuns(Board b, out int longest)` (dòng 72)
  > Các ô thuộc một đoạn ≥ 3 và độ dài đoạn dài nhất. Ô trống/chưa biết không tạo đoạn.
- `public static List<int> Blast(Board b, bool[] hit)` (dòng 123)
  > Thêm vào <paramref name="hit"/> vùng 3×3 quanh mọi viên đặc biệt đang bị xoá, lan tới khi hết.
- `public static Outcome Settle(Board b, IRefill refill, IReadOnlyList<int> removed = null)` (dòng 156)
  > Chạy hết chuỗi trên <paramref name="b"/> (đã đổi chỗ): xoá, rơi, lấp, lặp lại.
  > <paramref name="removed"/> là các ô bị phá thẳng ở đợt đầu (kỹ năng), không cần đoạn.
  > <paramref name="refill"/> null thì ô trống để trống (dùng để mô phỏng trên phần đã biết).
- `public static void Gravity(Board b, List<Fall> falls = null)` (dòng 194)
  > Trong mỗi cột, viên còn lại rơi xuống đáy. Ô chưa biết (-2) cũng rơi như một viên.
- `public static void Fill(Board b, IRefill refill, List<Spawn> spawns = null)` (dòng 216)
  > Lấp ô trống: từng cột trái → phải, trong cột từ ô trống dưới cùng lên trên.
- `public static List<Move> LegalMoves(Board b)` (dòng 234)
  > Mọi nước hợp lệ. Thứ tự: hàng trên xuống, trong hàng trái sang, thử ô dưới trước ô bên phải.
- `public static Outcome Play(Board b, Move m, IRefill refill)` (dòng 268)
  > Đổi chỗ rồi chạy hết chuỗi. Ném lỗi nếu nước không hợp lệ.
- `public static Board NewBoard(IRefill refill, int size = Board.DefaultSize, int maxTries = 1000)` (dòng 276)
  > Bàn mới đầy, không có đoạn sẵn và còn ít nhất một nước.
- `public static void Reshuffle(Board b, Random rng, int maxTries = 1000)` (dòng 288)
  > Xếp lại các viên (khi hết nước) tới khi không có đoạn sẵn và còn nước.

## Core/Net/Packet.cs

- `public sealed class PacketReader` (dòng 11)
  > Đọc dữ liệu một gói của server bản làm lại (game-server/src/protocol.rs): số nguyên big-endian, chuỗi là
  > u16 số byte rồi UTF-8. Thiếu byte thì ném <see cref="FormatException"/>.
- `public byte[] Raw(int n) => Take(n);` (dòng 35)
  > <paramref name="n"/> byte nguyên trạng, cặp với Writer::raw của server.
- `public void End()` (dòng 38)
  > Ném lỗi nếu gói còn thừa byte (server coi gói thừa byte là sai, client cũng vậy).
- `public sealed class PacketWriter` (dòng 45)
  > Ghi dữ liệu một gói theo cùng quy ước với <see cref="PacketReader"/>.

## Core/World/DayNight.cs

- `public static class DayNight` (dòng 25)
  > Ngày đêm của bản đồ, đọc trong code game 1.1.2 (docs/app/events/06-map-mobs.md#ngày-đêm):
  > <list type="bullet">
  > <item>Giờ: com.mh.sqst.b() (0x1950d6c) gọi sqst.a(System.currentTimeMillis()) (0x19510dc, giữ 30 s), trong đó giờ =
  > com.mh.sqtp.c(ms) (0x1975ffc) = sqtp.g(ms)/3 600 000 với sqtp.g(ms) (0x1976aac) = ms + 25 200 000 − sqtp.f(ms)·86 400 000,
  > sqtp.f(ms) (0x1976920) = (ms + 25 200 000)/86 400 000: giờ Việt Nam UTC+7 cố định, không theo múi giờ của máy.</item>
  > <item>Pha: sqst.a() (0x195076c) = sqst.b(sqst.a(sqlr.h(), giờ)). sqst.a(int đặt, int giờ) (0x1950314): đặt 1–3 thì trả
  > đặt, không thì sqst.a(giờ) (0x19501a8): 6–18 giờ là 1 (ngày), 19–21 giờ là 2 (chạng vạng), còn lại 3 (đêm). sqlr.h()
  > (0x12a244c) là cài đặt "time_of_day" của người chơi: vị trí chuỗi trong sqlr.E = {"auto", "day", "dusk", "night"}
  > (clinit 0x12b0cf4), không có hoặc lạ thì 0 = tự động (sqlr.d(String) 0x12a33e4).</item>
  > <item>Độ sáng theo pha: sqst.b(int) (0x19505e4): pha 2 là −25, pha 3 là −40, còn lại 0.</item>
  > <item>Màu nhuộm nền: sqks.a(int) (0x10978ec): ≥ 0 là −1 (không nhuộm), −25 là 0xFFD4B4, −40 là 0x4D619E, số âm khác là
  > xám g = 255·(v + 100)/100. sqir.e(v) = sqks.a() ? sqks.a(v) : −1 (0xf8b584), gán vào sqt.s (sqt.a(int), 0x71da64) lúc
  > vào bản đồ (sqir.J 0xee4d94) và khi đổi pha (sqir.P 0xf8a8a8).</item>
  > <item>Cờ bật: sqks.a() (0x1097584) = com.mh.sqk.b(sqk.b()): sqk.b() (0x6f7340) là bậc tài nguyên sqk.i ("asset_tier",
  > clinit 0), sqk.b(int t) (0x6f507c) = t ≤ 4 và bit t của 0x16 bật, tức t là 1, 2 hoặc 4; bậc 0 thì không nhuộm.</item>
  > <item>sqt.b(sql, int, int) (0x726218): sqt.s ≠ −1 thì sql.b(s) (đặt màu batch) rồi vẽ ảnh nền: ảnh nền bị nhân với màu
  > này. Ảnh 10045 của Hang Bạch Hổ có đáy sáng (153, 149, 181); nhân 0x4D619E thành (46, 56, 112), đúng màu tối dưới nền
  > trong ảnh 1.1.2 captures/ui1-2026-11-29/04-closed.png.</item>
  > </list>
  > Chưa làm: màu nhuộm lớp ô (sqss.b(sqks.c(…))) và nhân vật (squ.a(sqks.b(…))).
- `public static int Period(int hour)` (dòng 30)
  > sqst.a(int): pha theo giờ trong ngày (0–23).
- `public static int Light(int period) => period == Dusk ? -25 : period == Night ? -40 : 0;` (dòng 38)
  > sqst.b(int): độ sáng của pha.
- `public static int Tint(int light)` (dòng 41)
  > sqks.a(int): màu nhuộm 0xRRGGBB, −1 là không nhuộm.
- `public const int Auto = 0;` (dòng 52)
  > Cài đặt "time_of_day" (sqlr.E): 0 tự động theo giờ, 1 luôn ngày, 2 luôn chạng vạng, 3 luôn đêm.
- `public static int Period(int timeOfDay, int hour) => timeOfDay >= Day && timeOfDay <= Night ? timeOfDay : Period(hour);` (dòng 55)
  > sqst.a(int, int): pha đặt tay 1–3 thì dùng, không thì theo giờ.
- `public static int Hour(long unixMillis)` (dòng 58)
  > sqtp.c(long): giờ (0–23) ở UTC+7 của thời điểm Unix <paramref name="unixMillis"/> (ms).
- `public static bool Enabled(int assetTier) => assetTier >= 0 && assetTier <= 4 && ((1 << assetTier) & 0x16) != 0;` (dòng 66)
  > sqk.b(int): bậc tài nguyên 1, 2, 4 thì có nhuộm ngày đêm (sqks.a()).
- `public static int BackdropTint(int hour) => Tint(Light(Period(hour)));` (dòng 69)
  > Màu nhuộm ảnh nền theo giờ (0–23), −1 là không nhuộm.
- `public static int BackdropTint(long unixMillis, int timeOfDay, bool enabled) =>` (dòng 75)
  > Màu nhuộm ảnh nền như sqir.e(sqst.a()) tại thời điểm Unix <paramref name="unixMillis"/>: giờ UTC+7, cài đặt
  > <paramref name="timeOfDay"/>, cờ bậc tài nguyên <paramref name="enabled"/>. −1 là không nhuộm.

## Core/World/MapAttack.cs

- `public static class MapAttack` (dòng 21)
  > Nút tấn công (chém) trên bản đồ như game 1.1.2 (docs/app/events/06-map-mobs.md#tấn-công, docs/app/character-sprites.md#chém).
  > Đường đi trong code: nút btn-analog-4 (com.g.t.sqam, touchDown 0x36992e8 / touchUp 0x36995cc) gọi tĩnh com.mh.sqla.c(−5) /
  > sqla.d(−5), tức bấm/nhả phím FIRE −5 kiểu J2ME (nút nhảy com.g.t.sqao gọi sqla.c(−1) = phím lên). sqla.c(k) chuyển sang
  > sqla.b().e(k) (0x10c7afc → 0x10c985c), rồi bộ xử lý phím của nhân vật com.mh.sqcf.a(int, sqlp) (0x938f14) switch theo mã phím
  > trừ 95 (bảng 0x5c7e42): 95/153 FIRE, 96/154 phải, 97/152 trái, 98/156 xuống, 99/150 lên. [Đo code]
  > Thách đấu quái là com.mh.sqir.a(sqkf, boolean) (0xf5b6d0) → sqir.a(sqkf, boolean, int, boolean) (0xf54f0c), hàm này lấy mã
  > quái (sqkh.a) rồi gửi com.mh.sqnh.a(String, boolean) (0x162b2b0, dựng gói số 15 = c2s/15), boss thì sqnh.b(String, boolean)
  > (c2s/1178). Chỉ vòng cập nhật bản đồ sqir.e_() (0xf19ea8) gọi sqir.a(sqkf, boolean) (0xf3374c), sau khi so hộp sqlp.n của
  > mình với hitbox sqkf.j của từng quái (sqno.a(sqno) ở 0xf30614). [Đo code]
- `public const int State = 4;` (dòng 27)
  > Trạng thái chém: sqlp.j = 4. sqlp.f(4) (case 4 ở 0x124c440), sqlp.a_() case 4 (0x123d4d4): hoạt ảnh xong
  > (sqci.c_()) thì sqlp.f(0). Máy trạng thái sqcf.a không có nhánh cho 4 (bảng 0x5c7e30 trỏ về default 0x8f6238): đứng yên,
  > không đi, không rơi. Frida 30/11 (captures/atk1-2026-11-30/sample2.out): bấm chém thì j 0 → 4 → 0, m (hitbox) không
  > đổi. [Đo code + Frida]
- `public const int Motion = 2;` (dòng 31)
  > Động tác 2 của tấm .meta (4 bước): trạng thái 4 vẽ hình sqlp.f (sqbr.c, động tác 2). Frida: sqlp.d == sqlp.f suốt
  > lúc j = 4; video: giơ kiếm, vung, theo đà, về đứng khớp bước 0, 1, 2 của động tác 2. [Đo]
- `public static readonly int[] Table = { 0, 0, 1, 1, 2, 2, 3, 3, 3 };` (dòng 35)
  > Bảng tick của sqlp.f = sqci.b[0] = {0, 0, 1, 1, 2, 2, 3, 3, 3}: 4 bước giữ 2-2-2-3 tick, không lặp. Frida:
  > sqfa.o chạy 0 → 8 (9 tick, ~0,30–0,36 s) rồi về đứng. [Đo]
- `public static int StepAt(int tick) => Table[Math.Max(0, Math.Min(tick, Table.Length - 1))];` (dòng 40)
  > Bước của động tác chém sau <paramref name="tick"/> tick (giữ bước cuối).
- `public const float BoxWidth = 39, BoxHeight = 48;` (dòng 48)
  > Hộp đánh sqlp.n: rộng d(26) = 39, cao 48 (hàm dựng Java của sqlp: sqno(A, B, sqjp.a(26), sqjp.b())), đặt lúc bấm chém
  > (sqlp.f(4) đọc n ở 0x1253dc4…0x125681c) ngay trước mặt: quay phải n.a = m.a + m.c, quay trái n.a = m.a − 39, n.b = m.b.
  > Frida 30/11: m = (462, 528, 25, 48) quay phải → n = (487, 528, 39, 48); m = (298, 349) quay trái → n = (259, 349); n giữ
  > nguyên khi đi lại, chỉ đổi khi chém. [Đo]
- `public static (float left, float top, float width, float height) Box(float x, float y, bool facingRight)` (dòng 51)
  > Hộp sqlp.n (trái, trên, rộng, cao) cho nhân vật có giữa hitbox ở <paramref name="x"/>, chân ở <paramref name="y"/>.
- `public static (float left, float top, float width, float height) Body(float x, float y) =>` (dòng 58)
  > Hitbox thân sqlp.m 25 × 48 (dùng khi chạm quái để chọn nó).
- `public static bool Overlaps((float left, float top, float width, float height) a, (float left, float top, float width, float height) b) =>` (dòng 66)
  > sqno.a(o) = this.b(o.a, o.b, o.c, o.d) (0x16a0528 → 0x16a0eac): rộng hay cao của một hộp &lt; 1 thì không giao (cmp …, 1;
  > b.lt ở 0x16a134c…0x16a137c); không thì giao khi x + w &gt; a, y + h &gt; b, a + c &gt; x, b + d &gt; y (b.le ở 0x16a173c…0x16a1804):
  > mép chạm nhau không tính. [Đo code]
- `public static (float left, float top, float width, float height) MobBox(MobWalker w) =>` (dòng 74)
  > Hitbox quái sqkf.j. Frida 30/11 (selwatch2.out, Heo Mọi hộp A, B, C, D = (A, 419, 82, 61)): j = (A + 3, 450, 64, 30) khi đi
  > sang phải, (A + 15, 450, 64, 30) khi đi sang trái: rộng C − 18, cao 30, đáy trùng đáy hộp (B + D). [Đo Frida]
- `public const float MobHitRight = 3, MobHitLeft = 15, MobHitHeight = 30;` (dòng 78)
  > Lề trái của hitbox quái trong hộp khi đi phải / trái, và cao hitbox (Frida 30/11, xem <see cref="MobBox"/>).
- `public static int Target((float left, float top, float width, float height) box, IReadOnlyList<MobWalker> mobs)` (dòng 87)
  > Quái bị thách đấu: trong mỗi tick của trạng thái 4, sqir.e_() duyệt mảng quái (sqjl.g), đánh dấu con có kf.y() và hitbox
  > kf.j giao hộp đánh sqlp.n (sqno.a(sqno) ở 0xf30620) vào một mảng boolean, rồi com.mh.sqpm.a(boolean[], int, boolean)
  > (0x177b9e8, gọi ở 0xf31a38) chọn một chỉ số; ≥ 0 thì sqir.a(sqkf, boolean) (0xf5b6d0: âm thanh "atk_hit" rồi gửi gói).
  > Frida 30/11 (captures/atk1-2026-11-30/gate1.out): sqpm.a được gọi mỗi tick (~40 ms) suốt 9 tick của một lần chém, trả −1
  > khi không có quái. Unity lấy con đầu tiên trong mảng. [Đo code + Frida; sqpm.a chọn con nào khi nhiều con cùng chạm: Còn mở]
- `public static int Target(float x, float y, bool facingRight, IReadOnlyList<MobWalker> mobs) => Target(Box(x, y, facingRight), mobs);` (dòng 95)
  > Hộp đánh trước mặt (<see cref="Box"/>) rồi chọn quái như trên.
- `public static int AutoSelect(float hitLeft, float hitTop, IReadOnlyList<MobWalker> mobs, int current)` (dòng 107)
  > Tự chọn quái khi đến gần (com.mh.sqlp.o() ở 0x127dea0, gán sqlp.I ở 0x1288414 / 0x128d32c): duyệt mảng quái, lấy con có
  > kf.y() đúng, khoảng cách max(|A − x|, |B − y|) nhỏ nhất (Math.abs ở 0x12874f8, 0x1287808, Math.max ở 0x1287974; A, B =
  > d_(), l() của sqfk), trong khung x ± 80, y ± 30 (0x12821d4/0x12821d8: m.a ∓ 0x50; 0x1282094/0x12821e8: m.b ± 0x1e).
  > Frida 30/11 (selwatch2.out, đứng yên ở m = (2690, 432), con Heo Mọi đi qua lại 6 đơn vị mỗi tick, B = 419): luôn được chọn
  > ở A − m.a = 54 (chưa ở 60), luôn bị bỏ ở A − m.a = 102 (còn giữ ở 96), lặp 4 lần như nhau. Mép phải của khung chọn đo
  > được (60) nhỏ hơn m.a + 80 đọc trong code: điểm gốc x thật của phép so còn mở, nên Unity dùng số đo cho mép phải và lấy
  > đối xứng cho mép trái. [Đo code: cách chọn, ±30 dọc; Đo Frida: mép phải 60, bỏ chọn sau 96; Còn mở: gốc x, mép trái,
  > hàm bỏ chọn]
- `public const float SelectRangeX = 60;` (dòng 128)
  > Mép ngang của khung tự chọn: A − m.a &lt; 60 (Frida 30/11: 54 chọn, 60 không). [Đo Frida]
- `public const float SelectRangeY = 30;` (dòng 130)
  > Khung dọc của tự chọn: |B − m.b| ≤ 30 (sqlp.o: m.b ± 0x1e). [Đo code]
- `public const float DeselectAfter = 96;` (dòng 132)
  > Bỏ chọn khi A − m.a vượt 96 (Frida 30/11: 96 còn giữ, 102 bị bỏ; nhảy 6 đơn vị nên mép thật trong (96; 102]). [Đo Frida]
- `public const float SwitchInset = 10;` (dòng 136)
  > Khung xét của nút đổi mục tiêu thu vào 10 mỗi phía (sqlp.i: L = |sqt.a| + 10, R = L + sqfr.e − 20, T = |sqt.b| + 10,
  > B = T + sqfr.f − 20; 0x126e2b8, 0x126e5f8, 0x126e71c, 0x126e734). [Đo code]
- `public static int NextTarget(IReadOnlyList<(float x, float y)> candidates, int selected, float cameraX, float cameraY, float viewWidth, float viewHeight)` (dòng 148)
  > Đổi mục tiêu (nút btn-analog-10: com.g.t.sqan.touchDown 0x3699c58 gọi com.mh.sqjl.d().i() = sqlp.i() ở 0x126dcb8). Mỗi lần
  > bấm, sqlp.i() xoá danh sách sqlp.y rồi thêm theo thứ tự: người chơi khác (sqjl.d, toạ độ A, B), NPC (sqjl.f, chỉ chỗ có
  > sqjn.a == 2, toạ độ sqjn.d, e), quái (sqjl.g, kf.y() đúng, toạ độ d_() = A, l() = B), đồ rơi (sqjl.i); thứ gì có toạ độ
  > nằm trong khung camera thu vào <see cref="SwitchInset"/> (so ≤ hai đầu) thì vào danh sách. Con đang chọn (sqlp.G/H/I/J,
  > so bằng equals) quyết định chỉ số; lấy món kế tiếp, quá cuối thì về 0 (cmp ở 0x1276830), rồi sqlp.a(Object) (0x1276f90)
  > chọn nó; danh sách rỗng thì bỏ chọn hết (sqlp.p/q/r). [Đo code: sqlp.i() qua scripts/jni/trace.sh]
  > <param name="candidates">Toạ độ ứng viên đã xếp đúng thứ tự trên (Unity: NPC rồi quái).</param>
  > <param name="selected">Chỉ số ứng viên đang chọn, −1 khi chưa chọn.</param>
- `public static (float x, float y) NpcSwitchPoint(MapPlace p) =>` (dòng 169)
  > sqjn.d, e của NPC: Frida 30/11 (combo1.out, M1 khu 0) đọc Hương Lão Trần Bá (480, 840), Bà Tư Hạnh (1026, 888), Ngọc Nga
  > (1349, 792), Lái Buôn (840, 600), Vệ Binh Lê Dũng (1727, 984), Thành Chủ Nguyễn Khang (2184, 600), Pháp sư (1044, 744); tức
  > góc trên-trái hộp 64 × 48 của s2c/11 (chỗ chân MapPlace trừ (32, 48)) nhân 1,5, làm tròn lên. Khớp cả 7 NPC. [Đo Frida]

## Core/World/MapData.cs

- `public sealed class MapData` (dòng 12)
  > Một bản đồ như server gửi trong gói Map (opcode 14, game-server/README.md): mã, tên, cỡ, chỗ đứng của nhân vật, NPC,
  > cổng, và lưới ô <see cref="layout"/> để vẽ. Client không giữ dữ liệu bản đồ nào, chỉ giữ ảnh tileset và ảnh nền.
  > Toạ độ theo đơn vị server: ô 32 đơn vị = 48 đơn vị client (stage 1068 × 500 của game gốc); x, y là chỗ chân.
- `public int width, height;` (dòng 21)
  > Cỡ bản đồ server dùng để kiểm đi lại (world.toml), đơn vị server.
- `public int x, y;` (dòng 23)
  > Chỗ chân nhân vật, đơn vị server.
- `public MapLayout layout;` (dòng 26)
  > Lưới ô; null khi server không gửi lưới cho bản đồ này.
- `public float Width => layout != null ? layout.cols * ClientTile : width * ClientPerServer;` (dòng 29)
  > Rộng, cao để vẽ (đơn vị client): theo lưới nếu có, không thì theo cỡ của server.
- `public sealed class MapPlace` (dòng 34)
  > NPC hoặc cổng trong gói Map: mã, tên, chỗ chân (đơn vị server).
- `public sealed class MapLayout` (dòng 49)
  > Lưới ô của một bản đồ (game-server/src/layout.rs): <see cref="rows"/> × <see cref="cols"/> ô 32 đơn vị server, lưu theo
  > hàng từ trên xuống. <see cref="tiles"/>: mã n ≥ 1 là ô n − 1 của ảnh tileset <see cref="tileset"/> đếm theo hàng, mỗi ô
  > 96 × 96 điểm ảnh (ảnh ×2, vẽ nửa cỡ). <see cref="types"/>: loại ô, mã nhiều nhất là không khí (15, 11 hay 72 tuỳ map).
  > <see cref="extra"/>: lớp 3, chưa rõ nghĩa. Số liệu đo trong docs/app/events/06-map-mobs.md#vẽ-bản-đồ.
- `public const int TilesetCell = 96;` (dòng 52)
  > Cỡ một ô trên ảnh tileset (điểm ảnh).
- `public int AirType()` (dòng 66)
  > Mã "không khí" của lớp loại ô: mã gặp nhiều nhất (M1 15, M4/M8/M11 11, M7/M12/M15 72).
- `public static (int col, int row) Cell(int code, int columns) => ((code - 1) % columns, (code - 1) / columns);` (dòng 77)
  > Ô thứ <paramref name="code"/> − 1 trên tileset rộng <paramref name="columns"/> ô: (cột, hàng) từ góc trên-trái.
- `public static MapLayout Read(PacketReader r)` (dòng 80)
  > Phần lưới trong gói Map: tileset, nền xa, nền gần, số hàng, số cột, rồi ba lớp.
- `public static MapLayout ReadFile(byte[] bytes)` (dòng 98)
  > File game-server/data/maps/&lt;mã&gt;.bin của server: "CLMP", u8 1, rồi như phần lưới của gói.
  > Client không dùng file này lúc chạy; chỉ công cụ mock và test đọc để dựng gói như server.
- `public static class MapPacket` (dòng 113)
  > Gói Map của server (opcode 14), đọc và ghi theo đúng thứ tự trong game-server/src/server/mod.rs (map_body).

## Core/World/MapEntities.cs

- `public static class MapEntityDraw` (dòng 13)
  > Lớp vẽ vật trên bản đồ (NPC, biển, cổng, quái) nằm thấp hơn lớp ô <see cref="Drop"/> đơn vị: Frida 30/11 (M1 khu 0,
  > .claude/skills/mock-ui/scripts/frida/camread.js + drawhook.js): camera sqt.d = (2156, −10, 1068, 500), lớp ô khớp ảnh
  > chụp cùng lúc ở đúng camera đó (lệch 0), còn sqkf.a_(g, x, y) nhận y = 17 = 10 + 7 ở mọi lần vẽ, và
  > sqdx.a nhận y = B + 3 + 17 (Heo Mọi B 131 → 151, Kẻ Gây Rối 302 → 322, Heo Mọi 419 → 439); dò ảnh Heo Mọi trên ảnh chụp ra
  > đỉnh hình 428,9 và 141,4 (B + 3 + 6,9 / 7,4). Chỗ cộng 7 trong code chưa tìm thấy (docs/app/map-entities.md#còn-mở). [Đo Frida]
- `public static class NpcPlacement` (dòng 23)
  > Chỗ vẽ NPC trên bản đồ, như com.mh.sqkv (lớp NPC, cha sqii) của game 1.1.2 (docs/app/map-entities.md#npc).
  > Đơn vị: client (ô 48, x sang phải, y xuống dưới). Đầu vào là chỗ chân của <see cref="MapPlace"/> (đơn vị server), tức toạ độ
  > của bản ghi s2c/11 cộng (16, 32). Hộp trả về là (A, B) của game, chưa cộng <see cref="MapEntityDraw.Drop"/>.
- `public const int Box = 48;` (dòng 26)
  > Cỡ ô của bản ghi chỗ (sqjn.f, g): d(32) = 48 đơn vị client (Frida: f = g = 48 ở cả 7 NPC M1).
- `public const int NameGap = 20;` (dòng 28)
  > Tên vàng (Color.GOLD) cách đỉnh hộp 20: sqey.p.a(g, tên, A + C/2, B − 20, 1) (0x10ab2c8). [Đo code]
- `public const int BubbleGap = 15, QuestBubbleGap = 10;` (dòng 30)
  > Ảnh chọn NPC (i-npc-action-normal) đáy ở B − 15, hay B − (cao ảnh quest + 10) khi có dấu hỏi (sqkv.h 0x10adb90). [Đo code]
- `public const int QuestGap = 10;` (dòng 32)
  > Dấu hỏi nhiệm vụ sqh.r ("quest" 25 × 25) đáy ở B − 10, giữa hộp (0x10aab0c). [Đo code]
- `public const int BottomLift = 16;` (dòng 34)
  > B = sqjn.e + 16 + sqjn.g − D (sqkv.a(sqjn) 0x10a63d4…0x10a6704). [Đo code + Frida]
- `public const int SheetDivisor = 2;` (dòng 39)
  > Số chia hộp của tấm (sqdx.c): Frida đọc 2 ở mọi NPC, quái, cổng; C, D của sqfa = rộng, cao hộp động tác ÷ 2
  > (Hương Lão 94 × 138 → 47 × 69, Thành Chủ 156 × 198 → 78 × 99, Bà Tư Hạnh 84 × 132 → 42 × 66…). [Đo Frida]
- `public static int Client(int server) => (int)Math.Floor(server * 3 / 2.0);` (dòng 42)
  > sqjp.a: đơn vị server → client, floor(3n/2) (tốc độ quái d(2…4) = 3, 4, 6 đọc bằng Frida).
- `public static int RecordClient(int server) => (int)Math.Ceiling(server * 3 / 2.0);` (dòng 49)
  > Đổi toạ độ bản ghi s2c/11 sang client như sqjn lúc chạy: làm tròn lên ceil(3n/2). Frida 30/11 so với s2c/11 đã bắt:
  > Vệ Binh x 1167 → jn.d 1727, Ngọc Nga x 915 → 1349 (floor sẽ ra 1726, 1348); 10/11 bản ghi M1 khớp
  > d = ceil(3x/2) − d(w)/2, e = ceil(3y/2) − d(h)/2. Bộ đọc s2c/11 trong code chưa tìm thấy. [Đo Frida + gói]
- `public static int RecordLeft(int feetX) => RecordClient(feetX - MapData.ServerTile / 2) - Box / 2;` (dòng 52)
  > sqjn.d của chỗ có chân ở <paramref name="feetX"/> (bản ghi 32 × 32).
- `public static int RecordTop(int feetY) => RecordClient(feetY - MapData.ServerTile) - Box / 2;` (dòng 54)
  > sqjn.e của chỗ có chân ở <paramref name="feetY"/>.
- `public static (int left, int top) Sprite(int feetX, int feetY, int boxWidth, int boxHeight)` (dòng 61)
  > Góc trên-trái hộp động tác (A, B) cho hộp tấm <paramref name="boxWidth"/> × <paramref name="boxHeight"/> điểm ảnh:
  > C = rộng / 2, D = cao / 2, A = jn.d + (jn.f − C)/2 (0x10a608c), B = jn.e + 16 + jn.g − D.
  > Hương Lão Trần Bá (bản ghi (336, 576)): Frida đọc A = 480, B = 835, C = 47, D = 69. [Đo code + Frida]
- `public static int CenterX(int left, int boxWidth) => left + boxWidth / SheetDivisor / 2;` (dòng 68)
  > Giữa tên và ảnh chọn: A + C/2 (sqkv.g()). [Đo code]
- `public static class PortalPlacement` (dòng 82)
  > Cổng trên bản đồ: new sqii(new sqij(), sqjn). com.mh.sqij là vòng xoáy sqdw.a(9206) (tấm 9206, 4 bước,
  > mỗi bước 2 nhịp; không có tấm thì magic_gate.png 4 khung). Hộp giữa ô: A = jn.d + (jn.f − W)/2,
  > B = jn.e + (jn.g − H)/2 (constructor jadx) với W × H = C × D của sqij (Frida: 41 × 41, hộp 82 × 82 ÷ 2); tên vàng
  > ở A + sqij.C/2, đỉnh B − sqii.c (= 64) (sqii.a_ 0xe7a9e8, 0xe7d51c…0xe7d840). [Đo code + Frida; chưa có
  > ảnh chụp cổng loại 1]
- `public static int NameX(int left, int boxWidth) => left + boxWidth / NpcPlacement.SheetDivisor / 2;` (dòng 94)
  > Giữa tên: A + sqij.C/2. [Đo code]
- `public static int SignTextTop(int signHeight) => (int)Math.Floor(signHeight * 11 * (1 / 32f) + 0.5f) - 11;` (dòng 101)
  > Đỉnh dòng tên trên biển, tính từ đỉnh biển: sqfu.a_ (0xce4360) vẽ sqey.p (trắng) ở
  > (A + C/2, sqfu.c(B, D)), căn giữa; sqfu.c(a, b) (0xce70a0) = a + Math.round(b·11·(1/32)) − 11 (hằng 11.0 và
  > 0x3d000000 = 1/32, Math.round(F)I). D = 48 → 6. [Đo code]
- `public static (int left, int top, bool pointsLeft) Sign(int feetX, int feetY, int width, int height, int cols)` (dòng 108)
  > Biển cổng new sqfu(ảnh, sqjn, rộng bản đồ) (jadx): jn.d / 48 nhỏ hơn nửa số cột thì sát mép trái (A = 0, mũi
  > tên chỉ trái), không thì sát mép phải (A = rộng bản đồ − C); B = (sqjn.g − D)/2 + sqjn.e. Frida M1: Cổ Phong (0, 480),
  > Lạc Cốc (7392, 480), Vân Sơn (7392, 960), C × D = 96 × 48. [Đo code + Frida]
- `public sealed class MobLanes` (dòng 122)
  > Lớp 3 của lưới (<see cref="MapLayout.extra"/>) là mảng quái sqir.M: sqir.a(byte[], int, int) (0xf161e8) chép
  > sqlf.k.j (lớp thứ ba của s2c/11) thành byte[][] (đọc ở sqir.J 0xee57ac). Giá trị: 1 đóng, 0 đường đi, 2 chỗ sinh:
  > 33 ô 2 của M1 đúng là 33 ô (cột, hàng) server gửi trong s2c/43 0.0.7 (Gà Điên (5, 10), (15, 20), (19, 20)…). [Đo code + gói]
- `public bool Open(int row, int col) { int c = Cell(row, col); return c == 0 || c == Spawn; }` (dòng 142)
  > Quái đi được ở ô này không: sqkg.a (0x1065edc, cbz ở 0x1068918) quay đầu khi ô của sqir.M khác 0, và
  > sqir.J() (0xee6680…0xee6e30) đã đổi mọi ô 2 thành 0 sau khi gom chúng vào danh sách chỗ sinh sqir.p
  > (cmp w8, 2 → sqmh(cột, hàng) → bastore(M[hàng], cột, 0)). Vậy đi được = ô 0 hoặc 2 của lớp 3. [Đo code]
- `public List<(int row, int col)> SpawnCells()` (dòng 145)
  > Các ô 2, theo hàng từ trên xuống, trái sang phải.
- `public sealed class MobWalker` (dòng 175)
  > Một quái đi lại trên bản đồ, như com.mh.sqkf + bộ não com.mh.sqkg.a(sqkf, byte[][], sqt) (0x1065edc). Đơn vị
  > client; (<see cref="A"/>, <see cref="B"/>) là góc trên-trái hộp hình (sqfk.A, B), <see cref="C"/> × <see cref="D"/> cỡ
  > hộp (nửa cỡ điểm ảnh của tấm).
  > <list type="bullet">
  > <item>Gọi mỗi tick 40 ms từ sqir.e_() (0xf19ea8, vòng quái ở 0xf24110, cùng hàm với vật lý nhân vật sqcf.a),
  > cho mọi quái trừ con đang đánh (sqir.S). Không có lúc nghỉ: trạng thái 0 (sqkf.m) thì đi mỗi tick; trạng thái
  > khác 0 chỉ có khi vào trận (sqkf.b(1)). [Đo code; video mob1: Gà Điên đi liền 10 s, chỉ quay đầu ở hai đầu đường]</item>
  > <item>Bước: kf.d(a[h]·i, b[h]·i) = A += a[h]·i, sqkf.a = {0, 0, −1, 1}, sqkf.b = {−1, 1, 0, 0}
  > (clinit 0x1063e80), tức chỉ đi ngang. Rồi hàng (B + D − d(5))/48, cột (A + (h == 3 ? hitbox.c : 0))/48 với
  > hitbox rộng C − d(12) (lúc sinh, 0xf129c0); ô đó chặn thì kf.c(0, h == 2 ? 3 : 2) (không lùi lại). Sau cùng
  > sqt.a(kf) (0x7384b0) kẹp hộp trong bản đồ; bị kẹp cũng quay đầu.</item>
  > <item>Tốc độ i = d(sqtf.a(2, 4)) = 3, 4 hay 6 đơn vị mỗi tick, hướng đầu sqtf.a(2, 3), trạng thái 0
  > (sqir.a(x, y, sqkh, Texture, bool) 0xf13228, 0xf13cb4). Video: Gà Điên đi 4,0 đơn vị/tick (99 đơn vị/giây). [Đo]</item>
  > <item>Sinh ở ô (cột, hàng) của s2c/43: x = cột·48, y = hàng·48 (0xefe224), hộp kf.a_(x + 48 − C, y + 48 − D)
  > (0xf13574). Frida 30/11: cả 34 quái M1 có B = hàng·48 + 48 − D đúng với ô (kh.k, kh.l) (Gà Điên hàng 14 → 649,
  > Heo Mọi hàng 21 → 995, Chỉ Huy Sơn Tặc hàng 20 → 916…), tốc độ i 3, 4, 6, sqfa.o tăng 1 mỗi ~40 ms, A đổi đúng i mỗi
  > tick, quay đầu không dừng. Hình lệch xuống so với lớp ô là do lớp vẽ (<see cref="MapEntityDraw.Drop"/>), không phải B. [Đo code + Frida]</item>
  > </list>
- `public static readonly int[] DirX = { 0, 0, -1, 1 };` (dòng 178)
  > Bảng dx theo hướng (sqkf.a).
- `public const int HitboxTrim = 18;` (dòng 181)
  > Hitbox hẹp hơn hộp d(12) = 18 (kf.b(d_(), l(), m() − d(12), d(18)) 0xf12ddc). [Đo code]
- `public const int RowLift = 7;` (dòng 183)
  > Hàng xét: đáy hộp − d(5) (0x1067cb0…0x1067db4). [Đo code]
- `public float SpeedScale = 1f;` (dòng 191)
  > Hệ số tốc độ của bản remake (1 = đúng game). Phần lẻ cộng dồn qua các tick nên quái vẫn đi đều; màn chơi đặt
  > MapEntityLayer.MobSpeedScale.
- `public static int RollSpeed(Random rng) => NpcPlacement.Client(rng.Next(2, 5));` (dòng 195)
  > Tốc độ như game: d(k) với k ∈ [2, 4].
- `public static MobWalker AtTile(int col, int row, int width, int height, int speed, int dir, int index = 0)` (dòng 205)
  > Quái ở ô (<paramref name="col"/>, <paramref name="row"/>) với hộp <paramref name="width"/> × <paramref name="height"/>.
- `public void Step(MobLanes lanes)` (dòng 221)
  > Một tick như sqkg.a.
- `public static List<(int row, int col)> ShuffledSpawnCells(MobLanes lanes, int count, int seed)` (dòng 241)
  > Không có ô của server (bản đồ chưa bắt s2c/43 0.0.7): <paramref name="count"/> quái lên các ô 2 (danh sách sqir.p của
  > sqir.J), bốc ngẫu nhiên bằng sqtf.a(n) rồi bỏ khỏi danh sách như sqir.a(byte[], byte) (0xefafd4, 0xefd68c);
  > hết ô thì dùng lại. Thứ tự ngẫu nhiên theo <paramref name="seed"/> (Random của Java không tái tạo được). [Đo code]
- `public static class MobLabel` (dòng 267)
  > Nhãn trên đầu quái (sqkf.a_(sql, x, y) 0x104e4a0): hộp NinePatch com.d.sqk.az rộng tên + ô hệ, cao
  > O = sqey.o.b() + 2, giữa ngang ở A + y (sqkf.y = C/2), đỉnh ở B + J − O/2 với J = K − (d(2) + O/2),
  > K = d(2) (sqkf.f(int) 0x10605a8, g(int) 0x1060bfc, gọi lúc sinh 0xf11cc4/0xf1228c). Frida 30/11 đọc ở cả
  > 12 quái: K = 3, O = 17, J = −8, y = C/2 (40, 41, 35, 36, 39), N = rộng tên + ô hệ. Ô hệ (sqds.b, ảnh
  > elementsicon 4 ô 15 × 15, sqds.f = 15 đọc bằng Frida) chỉ số sqkf.f() (0x105fd6c) = kh.c ≤ 5 ? kh.c &gt;&gt; 1 : −1
  > (kh.c = byte hệ của s2c/43: 0 Hỏa, 2 Lôi, 4 Thủy → 0 lửa, 1 sét, 2 giọt nước), rộng sqds.f + 2. Tên phông
  > sqey.o (chelthmsd12) căn trái sau ô hệ, màu sqkf.L, rồi trả màu trắng. Hình vẽ ở B + e(), e() = K khi
  > có tấm (0x1052d1c). [Đo code + Frida]
- `public const int SpriteDrop = 3;` (dòng 270)
  > K = d(2): hình vẽ thấp hơn B 3 (Frida: K = 3). [Đo code + Frida]
- `public const int IconSize = 15, IconGap = 2;` (dòng 272)
  > Ô hệ sqds.f = 15 (Frida) + 2. [Đo code + Frida]
- `public const int Line = 15;` (dòng 277)
  > Cao dòng sqey.o.b() = (int)(getLineHeight()·1,2) (com.a.sqd.b() 0x6c84fc) với chelthmsd12: Frida đọc
  > getLineHeight() = 12,5 → 15. [Đo code + Frida]
- `public const int Height = Line + 2;` (dòng 279)
  > Cao nhãn O = Line + 2 = 17 (Frida: sqkf.O = 17 ở mọi quái; ảnh chụp 30/11: hộp cao 37 điểm ảnh = 17,1 đơn vị). [Đo code + Frida]
- `public const int LabelOffset = SpriteDrop - (3 + Height / 2);` (dòng 281)
  > J = K − (d(2) + O/2) = −8 (Frida). [Đo code + Frida]
- `public const string BoxImage = "ui/x1/dim_plate.png";` (dòng 287)
  > Ảnh NinePatch com.d.sqk.az: sqk.b (0x241991c) nạp sqk.a("ui/dim_plate.png") (chuỗi
  > cstrings[86] của com.d.sqk, pool 0x2944a, 0x2433f84), lề 4 (Frida: ảnh 12 × 12, lề 4 cả bốn phía, màu
  > trắng). Ảnh là đen độ đục 77/255 với góc bo 2 điểm ảnh. [Đo code + Frida]
- `public const float BoxAlpha = 77 / 255f;` (dòng 290)
  > Độ đục của ảnh dim_plate.png (mọi điểm ảnh (0, 0, 0, 77)), dùng khi thiếu ảnh. [Đo file]
- `public static int ElementIcon(int element) => element >= 0 && element <= 5 ? element >> 1 : -1;` (dòng 293)
  > Chỉ số ô hệ như sqkf.f(): byte hệ 0…5 → hệ &gt;&gt; 1, còn lại −1 (không vẽ ô).
- `public static int BlobSheet(int element) => 9000 + Math.Max(0, Math.Min(2, ElementIcon(element) < 0 ? 0 : ElementIcon(element)));` (dòng 296)
  > Tấm hình trên bản đồ: tấm đi bộ sprite + 8, thiếu thì quả cầu 9000 + hệ (0xf10cec, 0xf10ea4). [Đo code]
- `public static (float left, float top, float width) Box(MobWalker w, float nameWidth, int element)` (dòng 299)
  > Hộp nhãn (trái, trên, rộng) cho tên rộng <paramref name="nameWidth"/>.
- `public static class MobNameColor` (dòng 307)
  > Màu tên quái như sqkf.a(sqkh, sqcc, Texture) (0x10480a0). [Đo code]
- `public static uint Of(int kind, int mobLevel, int playerLevel)` (dòng 315)
  > sqkh.g = 2 (boss) đỏ, = 1 vàng; còn lại theo cấp quái − cấp nhân vật (sqcc.M): ≥ 5 CYAN, còn lại trắng
  > (cả hai nhánh ≤ −10 và −9…4 đều là WHITE).
- `public static class NpcDialogLayout` (dòng 341)
  > Hộp thoại NPC com.g.e.sqey (cha com.g.h.sqg), mở bởi sqlf.a(String, String, Array) (0x1163eb0) qua
  > com.g.sqa.j(). Toạ độ stage, y hướng LÊN từ đáy màn như libGDX. [Đo code]
  > <list type="bullet">
  > <item>sqey.layout (0x2b2b678): g = (int)(W·0,4·0,5), h = (int)(W·0,6) (máy ngang, sqo.g false),
  > i = h − 40 (bề rộng xuống dòng của lời).</item>
  > <item>sqey.a() (0x2b2a1ac): j = J.b() + I.b()·số dòng(f, i) + 40 (J = regular18, I = regular16 của
  > com.mh.sqey).</item>
  > <item>sqey.draw (0x2b2c9cc): NinePatch com.d.sqk.aC ở (g, sqg.c(), h, j); tên J.a(…, g + 20, đỉnh − 20, 8)
  > màu Color.BLACK; lời I.a(…, g + 20, đỉnh − 20 − J.b(), i, 1) màu BLACK; rồi trả WHITE.</item>
  > <item>sqg.c() (0x304bb00) = sqg.b() + 114; sqg.b() (0x304b780) = com.g.t.sqag.a(sqo.g, 2) = 2 khi máy
  > ngang (0x36a2158 trả tham số khi cờ false). Hàng nút: ScrollPane (0, sqg.b(), W, 114) (sqg.layout 0x304ab80).</item>
  > <item>Chân dung sqey.a(Batch, float) (0x2b2ff2c): ảnh p chia sqk.b(), x = g + 8, đáy = đỉnh hộp − 6 (hằng
  > m = 8, o = 6 của jadx).</item>
  > <item>Nút com.g.h.sqe: mỗi nút com.g.c.sqa(nhãn, sqey.r, 114, 114) (0x3038fd8), f = 16 + 120·n + 16
  > (0x3039844), x đầu = (W − f)/2 + 16 nếu W &gt; f, không thì 16, bước 120 (0x303ae8c), Rectangle(x, 0, 114, 114).</item>
  > </list>
- `public static int BoxBottom => RowBottom + ButtonRow;` (dòng 350)
  > Đáy hộp tính từ đáy màn (sqg.c()).
- `public static float ButtonX(float stageWidth, int buttons, int index)` (dòng 355)
  > Mép trái nút thứ <paramref name="index"/> (từ trái màn).

## Core/World/PlatformBody.Attack.cs

- `public sealed partial class PlatformBody` (dòng 4)
  > Trạng thái chém (sqlp.j = 4) của <see cref="PlatformBody"/>; luật và địa chỉ ở <see cref="MapAttack"/>.
- `public int AttackElapsed { get; private set; }` (dòng 7)
  > Số tick đã chém (0 ngay khi bấm): bước vẽ là <see cref="MapAttack.StepAt"/>(AttackElapsed).
- `public int AttackStep => MapAttack.StepAt(AttackElapsed);` (dòng 10)
  > Bước động tác chém đang vẽ (động tác <see cref="MapAttack.Motion"/>).
- `public bool StartAttack()` (dòng 16)
  > Bấm chém: chỉ khi đang đứng hoặc chạy trên đất (sqlp.f(4)); trên không, trên thang hay đang chém thì bỏ qua. Đổi sang
  > trạng thái 4, giữ hướng nhìn. [Đo code + Frida: trạng thái 4, hết hoạt ảnh thì về 0, chém được lúc đứng và lúc chạy (j 1 → 4), bấm lại khi đang chém bị bỏ. Còn mở: chém trên không, trên thang]
- `void AttackTick()` (dòng 28)
  > Một tick của trạng thái 4: sqcf.a không đi, không rơi (không có nhánh cho 4); sqlp.a_() thấy hoạt ảnh hết bảng (sqci.c_())
  > thì sqlp.f(0). Hết bảng sau <see cref="MapAttack.Ticks"/> tick.

## Core/World/PlatformBody.cs

- `public enum MoveState` (dòng 6)
  > Trạng thái di chuyển, đánh số như trường state của gói c2s/1169, s2c/1262 và sqlp.j của game.
- `Ladder = 2,` (dòng 11)
  > Đang ở trên thang (leo lên, leo xuống hoặc đứng yên trên thang).
- `LeaveLadder = 3,` (dòng 13)
  > Rời thang: trèo qua đỉnh thang lên nền, hoặc bước xuống đất ở chân thang (3 tick).
- `Attack = 4,` (dòng 15)
  > Chém (nút tấn công): đứng yên hết bảng tick rồi về đứng (<see cref="MapAttack"/>, PlatformBody.Attack.cs).
- `GrabLadder = 8,` (dòng 20)
  > Vừa bám vào thang (3 tick) rồi sang <see cref="Ladder"/>.
- `public sealed partial class PlatformBody` (dòng 38)
  > Nhân vật đi trên lưới ô của bản đồ như game (docs/app/events/06-map-mobs.md#đi-lại): tick cố định <see cref="Tick"/>,
  > chạy ngang, nhảy, rơi, chạm đất, leo thang, bay khi đeo cánh. Toạ độ là chỗ chân, đơn vị client (ô 48).
  > Máy trạng thái đọc trong code game 1.1.2: com.mh.sqcf.a(sqfk, sqt) ở 0x8da148 (switch theo sqlp.j ở 0x8dc0c4, bảng nhảy
  > 0x5c7e30), đặt trạng thái là sqlp.f(int) ở 0x124b1e0, hết hoạt ảnh là sqlp.a_() ở 0x123c048. Hitbox sqlp.m (sqno a, b, c,
  > d) rộng 25, cao 48; X ở đây là giữa hitbox (m.a = X − 12,5), Y là chân (m.b + m.d). Chiều dọc khi nhảy, rơi tính theo đơn
  > vị server rồi đổi sang client bằng d(n) = floor(3n/2) (sqjp.a ở 0x101feb4).
  > Loại ô (lớp 2 của gói Map) là trường bit, đọc các hàm tĩnh của com.mh.sqt: c(t) = bit 0x20 thang (0x7377fc), d(t) = bit
  > 0x10 mặt đứng được (0x73794c), f(t) = (t &amp; 0x41) == 0x41 dốc lên bên phải (0x737d44), e(t) = (t &amp; 0x42) == 0x42 dốc
  > xuống bên phải (0x737bec), a(t) = bit 0x08 đầu đi qua được (0x7376ac; không khí 15, 11, 72 và nền 27 đều có bit này).
- `public const float Tick = 0.04f;` (dòng 41)
  > Thời gian một tick (giây): 40 ms, đọc trong com.mh.sqes.
- `public const int GravityUp = 1, GravityDown = 2;` (dòng 46)
  > Lúc lên, vận tốc l giảm 1 mỗi tick (sqcf.a 0x8e6248); lúc rơi, l tăng 2 mỗi tick (0x8e1b7c) rồi kẹp ở lực nhảy sqlp.a
  > (0x8e6098: l &gt; a thì l = a), nên tốc độ rơi tối đa bằng <see cref="JumpStrength"/>. Đơn vị server mỗi tick. [Đo code]
- `public const int FallStart = 1;` (dòng 48)
  > sqlp.f(6) đặt l = 1 khi vào trạng thái rơi từ trạng thái khác (0x1253bdc). [Đo code]
- `public const int LandTicks = 1;` (dòng 54)
  > Chạm đất kéo dài 1 tick: sqlp.f(7) đặt hình rơi sqem chế độ 2 (bảng sqem.g[2] = {2, 2}, clinit 0xbc5ddc); sqlp.a_()
  > chạy trước vật lý mỗi tick (sqir.e_ 0xf19ea8: 0xf2676c trước sqcf.a 0xf293ec), tăng bước rồi thấy hết hoạt ảnh và
  > sqlp.f(0). [Đo code]
- `public const int LadderHoldFrames = 3, LadderClimbFrames = 6;` (dòng 59)
  > Hai hàng của bảng tư thế thang sqcq.g (clinit 0x9a96bc): g[0] = {0, 0, 0} (rời thang, sqlp.f(3) đặt chế độ 0),
  > g[1] = {1, 2, 3, 1, 2, 3} (bám thang và leo, sqlp.f(8), f(2) đặt chế độ 1). [Đo code]
- `public const float LadderStepOff = 16;` (dòng 61)
  > Rời thang sang ngang: x ± 16 rồi rơi (sqlp.c_(m.a ∓ 16), sqlp.d(6, 4 hoặc 8), 0x903df8). [Đo code]
- `public int RunSpeed = Server(9);` (dòng 64)
  > Tốc độ chạy, đơn vị client mỗi tick (sqlp.i; mặc định ứng với M ≥ 20: 13 = d(9)). Leo thang và bay cùng tốc độ.
- `public int JumpStrength = 16;` (dòng 66)
  > Lực nhảy sqlp.a, đơn vị server mỗi tick (mặc định ứng với M ≥ 20: 16). Cũng là tốc độ rơi tối đa.
- `public bool Flying;` (dòng 73)
  > Bay bằng cánh: sqlp.t, chép từ sqcc.ak mỗi lần đổi trạng thái (sqlp.f 0x124b738); sqcc.b() (0x8ccd50) đặt ak = true khi
  > một món đang mặc (sqcc.J) có loại sqr.d == 4, tức "Cánh Tiên", "Cánh Quỷ" (data/items.json loại 4). Khi bay: không rơi
  > lúc đứng hay chạy, lên/xuống thành chạy theo hướng 1/2, đi 8 hướng theo bảng sqlp.b, sqlp.c. Client chưa có đồ mặc nên
  > màn chơi để false.
- `public static int Server(int n) => (int)Math.Floor(3 * n / 2.0);` (dòng 76)
  > d(n) của game: đơn vị server sang client, floor(3n / 2).
- `public void SetMoveStat(int m)` (dòng 79)
  > Tốc độ và lực nhảy theo chỉ số di chuyển M của nhân vật, như sqlp.c(sqcc) (0x1233408): i = d(b(M)), a = e(M).
- `const float Snap = 20f;` (dòng 87)
  > Khoảng bám mặt đất khi đang đứng hoặc chạy: lớn hơn RunSpeed (13) vì dốc đi 1:1.
- `public const float Width = 25, Height = 48;` (dòng 89)
  > Hitbox sqlp.m: rộng 25, cao 48 (đơn vị client).
- `const int HeadProbe = -33 + 30;` (dòng 91)
  > sqlp.ai = −33: đầu dò trần ở m.b + ai + d(20) = đỉnh hitbox − 3 (sqlp.l() 0x125fe24).
- `public static readonly int[] DirX = { 0, 0, 0, 0, -1, -1, -1, 0, 1, 1, 1 }, DirY = { 0, -1, 1, 0, 0, -1, 1, 0, 0, -1, 1 };` (dòng 96)
  > Hướng như sqlp.k (1 lên, 2 xuống, 4 trái, 8 phải, cộng lại là chéo) và bảng sqlp.b (dx), sqlp.c (dy) ở clinit 0x1298f58.
- `public float X, Y;` (dòng 103)
  > X: giữa hitbox 25 × 48 của game (sqlp.m), Y: chân (mặt đất dưới chân), đơn vị client.
- `int airH, airV;` (dòng 105)
  > sqlp.q (độ cao đã lên, server) và sqlp.l (vận tốc dọc, server).
- `public int LadderDir = 1;` (dòng 107)
  > Hướng leo thang như sqlp.k: 1 lên, 2 xuống.
- `public bool Climbing;` (dòng 109)
  > sqlp.o: đang bấm lên hoặc xuống trên thang (hoạt ảnh leo chỉ chạy khi true).
- `public int LadderMode, LadderFrame;` (dòng 115)
  > Hoạt ảnh thang sqcq (lớp sqfa): <see cref="LadderMode"/> là hàng l (0 = g[0], 1 = g[1]), <see cref="LadderFrame"/> là
  > bước o. Bước hiện ra là sqcq.g[l][o] (<see cref="LadderStep"/>). Hai giá trị giữ qua các trạng thái như đối tượng sqlp.g
  > của game (bước ra khỏi thang sang ngang không đổi chúng).
- `public int LadderStep => LadderMode == 1 ? LadderFrame % 3 + 1 : 0;` (dòng 117)
  > Bước của động tác thang (động tác 5) đang hiện: g[0] luôn 0, g[1] = {1, 2, 3, 1, 2, 3}.
- `int leaveStep;` (dòng 119)
  > sqcf.g: quãng đi mỗi tick lúc trèo qua đỉnh thang.
- `public int StateTicks;` (dòng 123)
  > Số tick đã ở trạng thái hiện tại (để chọn tư thế).
- `public int FlyDir;` (dòng 125)
  > Hướng bay sqlp.k khi <see cref="Flying"/> (0 là đứng yên).
- `public void Update(float seconds, int dir, bool jump) => Update(seconds, dir, 0, jump);` (dòng 147)
  > Chạy đủ số tick trong <paramref name="seconds"/> giây. <paramref name="dir"/>: −1 trái, 0 đứng, 1 phải.
- `public void Update(float seconds, int dir, int vertical, bool jump) => Update(seconds, dir, vertical, jump, jump || vertical < 0);` (dòng 150)
  > Như dưới, coi "lên" còn giữ khi vừa bấm hoặc đang đẩy lên.
- `public void Update(float seconds, int dir, int vertical, bool jump, bool upHeld)` (dòng 161)
  > <paramref name="vertical"/>: −1 đang giữ lên, 1 đang giữ xuống (leo thang, bay); <paramref name="jump"/>: vừa bấm nhảy
  > (nút nhảy hoặc vừa đẩy joystick lên); <paramref name="upHeld"/>: phím lên hay nút nhảy còn giữ.
  > Như sqcf.e[0] của game: bấm đặt cờ, nhả phím xoá cờ (sqcf.a(int) 0x93d550), nhảy hoặc bám thang xoá cờ (0x8f54fc). Cờ còn
  > tới tick sau dù khung hình này không có tick nào: trước đây lần bấm rơi vào khung không có tick 40 ms (60 khung/s thì
  > hơn nửa số khung) bị mất, nên nhảy (cả nhảy chéo) lúc được lúc không.
- `bool upLatch;` (dòng 174)
  > sqcf.e[0] còn đặt (đã bấm lên/nhảy, chưa dùng, chưa nhả).
- `bool upUsed;` (dòng 176)
  > Tick vừa rồi đã dùng cờ lên (nhảy hoặc bám thang).
- `case MoveState.GrabLadder: break;` (dòng 189)
  > trạng thái 8: chờ hết hoạt ảnh bám (LadderAnim)
- `void LadderAnim()` (dòng 203)
  > Phần thang của sqlp.a_() (0x123c048), chạy trước vật lý mỗi tick (sqir.e_ 0xf19ea8): trạng thái 8 xét sqci.c_() (bước
  > cuối, 0xc350f4) trước, hết thì sqlp.f(2) (0x123e384; b_(1) cùng chế độ nên giữ bước), rồi luôn tăng bước; trạng thái 2
  > tăng bước khi sqlp.o (tick trước có bấm lên/xuống); trạng thái 3 luôn tăng bước. Tăng bước = sqfa.a_() (0xc31af4):
  > o = (o + 1) mod độ dài hàng. Vậy bám thang kéo dài 6 tick, hiện bước 1, 2, 3, 1, 2, 3 (không phải tư thế đứng yên).
- `if ((jump || vertical < 0) && TryGrabUp()) { upUsed = true; return; }` (dòng 226)
  > Đứng/chạy: lên (sqcf.e[0]) thì bám thang nếu giữa thân là thang, không thì nhảy nếu đầu đi qua được
  > (sqcf.a, nhánh trạng thái 0 ở 0x8e02a4 và 0x8ecb94); xuống (e[1]) thì bám thang nếu ô dưới chân là thang (0x8ecee0).
- `airV = JumpStrength;` (dòng 231)
  > sqlp.f(5): l = a (+ sqlp.O = 0), q = 0 (0x12553b8, 0x12558bc)
- `if (Grounded) FacingRight = dir > 0;` (dòng 240)
  > Trên không giữ hướng nhìn (gói chạm đất giữ hướng cũ); vẫn đi ngang theo phím.
- `float? s = Surface(X, Y - Snap, Y + Snap) ?? Surface(X - Inset, Y - Snap, Y + Snap) ?? Surface(X + Inset, Y - Snap, Y + Snap);` (dòng 256)
  > Đứng được khi ô ở hàng chân, cột m.a + d(5) hoặc m.a + m.c − d(5), là đất hoặc dốc (đuôi trạng thái 0/1 của
  > sqcf.a, 0x8fa38c…0x9063c4; nhánh chạy 0x90c2b4…0x918d08): thử cột giữa trước (bám dốc), rồi hai cột lùi vào 7.
- `if (State != MoveState.Land || StateTicks + 1 >= LandTicks) Set(dir != 0 ? MoveState.Run : MoveState.Stand);` (dòng 261)
  > Tick chạm đất tính là tick đầu của Land: giữ đủ LandTicks tick rồi về đứng hoặc chạy.
- `int old = airH;` (dòng 269)
  > Trạng thái 5 (0x8dc6ec): q += l; m.b −= d(q) − d(q cũ); l −= 1; l = 0 thì rơi, đầu chạm ô không có bit 0x08 cũng rơi.
- `Y += Server(airV);` (dòng 279)
  > Trạng thái 6 (0x8dc864): m.b += d(l); l += 2; l = min(l, a); rồi xét chạm đất.
- `if (!TryLand()) ClampBottom();` (dòng 283)
  > Không chạm đất mà rơi quá đáy: sqt.b(sqno) (0x73a048) kẹp m.b + m.d ≤ D cuối tick, và sqss.c trả 0 ngoài lưới
  > (0x194e098) nên không bao giờ chạm đất ở đáy: nhân vật vẫn ở trạng thái rơi, nằm ở đáy bản đồ.
- `const float Inset = Width / 2 - 7;` (dòng 290)
  > Cột dò đất lùi vào trong hitbox d(5) = 7: m.a + 7 = X − 5,5 và m.a + m.c − 7 = X + 5,5.
- `bool TryLand()` (dòng 303)
  > Chạm đất lúc rơi (0x8e852c…0x8ff574): hàng chân rF = (m.b + m.d)/48, hàng trước rP = (m.b + m.d − d(a))/48. Ô dốc lên ở
  > cột mép phải hoặc dốc xuống ở cột mép trái thì đặt chân lên mặt dốc; không thì ô đất ở cột m.a + d(5) hoặc
  > m.a + m.c − d(5) và rP ≠ rF (chân vừa qua mép trên ô) thì đứng ở mép trên ô.
- `bool TryGrabUp()` (dòng 319)
  > Lên ở ô thang giữa thân (m.b + m.d/2, m.a + m.c/2): canh giữa ô (m.a = cột·48 + (48 − 25)/2), sqlp.d(8, 1).
- `bool TryGrabDown()` (dòng 330)
  > Xuống ở ô thang ngay dưới chân (hàng (m.b + m.d + d(8))/48): canh giữa ô, m.b = hàng·48 (thân vào ô thang), sqlp.d(8, 2).
- `void OnLadderTick(int dir, int vertical)` (dòng 348)
  > Trạng thái 2 (0x8dc3ec): leo bằng tốc độ chạy sqlp.i, hết thang thì rời thang, sang ngang thì bước ra và rơi. Hàng tính
  > bằng phép chia nguyên của Java (cắt về 0), và cuối mỗi tick sqt.b(sqno) (0x73a048) kẹp hitbox trong bản đồ (m.b ≥ 0):
  > thang chạm hàng 0 thì m.b + d(10) &lt; 48 vẫn là hàng 0, nhân vật dừng ở mép trên bản đồ, vẫn trên thang.
- `if (LadderDir == 2) LadderFrame = (LadderFrame + 1) % LadderClimbFrames;` (dòng 355)
  > Đổi từ xuống sang lên: k = 1 và sqcq.j() (0x8e2dd8; 0x9a710c: o + 1, quá cuối hàng thì 0).
- `leaveStep = (int)(Y - (upper + 1) * Tile) / 3;` (dòng 362)
  > Thân trên ra khỏi thang: sqcf.f = chân − đáy ô đó, sqcf.g = f/3, sqlp.f(3).
- `leaveStep = (int)(Y - (feet + 1) * Tile) / 3;` (dòng 373)
  > Chân vào ô thang có mặt đứng (nền thang xuyên qua, ô 51) mà đầu vẫn ở thang (0x8f6c14): sqcf.f = chân − đáy
  > ô chân (âm), sqcf.g = f/3, sqlp.f(3): lùi xuống |g| mỗi tick rồi m.b về bội 48, tức đứng lên mặt ô đó. Khi f chia
  > hết cho 3 thì chân về đúng đáy ô và m.b/48·48 không kéo lên, nhân vật đứng trên ô thang bên dưới rồi rơi.
- `if (LadderDir == 1) LadderFrame = (LadderFrame + LadderClimbFrames - 1) % LadderClimbFrames;` (dòng 382)
  > Đổi từ lên sang xuống: k = 2 và sqcq.k() (0x8e64cc; 0x9a7d08: o − 1, âm thì bước cuối). Hoạt ảnh vẫn chạy xuôi
  > bảng g[1] khi leo xuống (sqlp.a_ chỉ tăng bước).
- `Y = feet * Tile;` (dòng 389)
  > Chân vào ô không phải thang (hoặc ô thang có mặt đứng): chân lên mép trên ô, sqlp.f(3).
- `void ClampTop() => Y = Math.Max(Y, Height);` (dòng 407)
  > sqt.b(sqno): m.b &lt; 0 thì m.b = 0.
- `void ClampBottom() => Y = Math.Min(Y, height);` (dòng 409)
  > sqt.b(sqno): m.b + m.d &gt; D thì m.b = D − m.d.
- `void LeaveLadderTick()` (dòng 415)
  > Trạng thái 3 (0x8dc574): đi lên sqcf.g mỗi tick khi leo lên; hết hoạt ảnh (sqlp.d.c_(), bước 2 của g[0]) thì m.b về bội
  > 48, đứng, không có đất thì rơi. Hoạt ảnh tăng bước trước vật lý nên trạng thái 3 đi đúng 2 tick: f/3 hai lần.
- `bool BlockedAhead(int dir, bool grounded)` (dòng 434)
  > Dò tường trước khi đi ngang, như nhánh chạy (sqcf.b ở 0x90ba34, sqcf.a ở 0x90b2dc, cờ đẩy = 1) và điều khiển trên không
  > (sqcf.a(sqlp, sqno, sqss, sqt) 0x933078): ô (giữa thân, (m.a − i)/48) là tường khi đi trái, hoặc
  > (giữa thân, (m.a + m.c + i)/48) là tường khi đi phải, thì không đi; lúc chạy (cờ đẩy 1) còn dồn hitbox sát mép tường.
  > Trên không cờ đẩy = 0 (w7 = 0 ở 0x934758, 0x935eec): chỉ chặn, không dồn; rồi dò thêm ô ở hàng chân (m.b + m.d)/48,
  > cùng cột phía trước, bằng sqt.h khi đi trái, sqt.g khi đi phải (0x9347bc, 0x935f50): là tường cũng chặn. [Đo code]
- `void PushOutOfWall(int dir)` (dòng 460)
  > Sau khi chạy ngang (hướng 4 hoặc 8): ô (chân − 1, (m.a − 1)/48) hoặc (chân − 1, (m.a + m.c)/48) là tường theo sqt.h thì dồn ra mép ô (0x926c0c…0x928fb0).
- `public static bool WallLeft(int t) => (t & 0x02) == 0 && (t & 0x40) == 0;` (dòng 480)
  > Tường khi đi sang trái: sqt.h(t) (0x7381f0) = không có bit 0x02 và sqt.l(t) (bit 0x40) false. Ô có bit 0x02 (không khí
  > 15, 11, nền 27, ô mép 26, thang) cho đi qua; ô có bit 0x40 (không khí hang 72, đất 80, dốc) cũng cho qua; ô mép phải 25
  > (0x19), 20, 0 chặn.
- `public static bool WallRight(int t) => (t & 0x01) == 0 && (t & 0x40) == 0;` (dòng 482)
  > Tường khi đi sang phải: sqt.g(t) (0x737e9c) = không có bit 0x01 và không có bit 0x40: ô mép trái 26 (0x1a), 22, 20, 0 chặn.
- `void Fly(int dir, int vertical)` (dòng 494)
  > Bay (sqlp.t), trạng thái 1 với hướng k từ phím (sqcf.a 0x8eab0c…0x8ff090): đứng bấm lên/xuống thành chạy hướng 1/2
  > (sqlp.d(1, 1) ở 0x8df8ac). Mỗi tick, trước khi đi:
  > có thành phần xuống mà ô (chân + d(8), cột giữa) là đất không phải thang thì sqlp.f(0), đứng (0x8fcb48, 0x8feeec);
  > có thành phần trái thì sqcf.a(m, p, map, sqt, true) (0x92aad4): ô (giữa thân, (m.a − i)/48) là tường trái thì
  > m.a = (cột + 1)·48 và bỏ tick; có thành phần phải thì sqcf.b (0x92bd08): ô (giữa thân, (m.a + m.c + i)/48) là tường
  > phải thì m.a = cột·48 − m.c và bỏ tick. Rồi đi (b[k]·i, c[k]·i) (sqlp.e ở 0x926bc8); k là 4 hoặc 8 thì xét thêm ô
  > (chân − 1, (m.a − 1)/48) hoặc (chân − 1, (m.a + m.c)/48) bằng sqt.h, chạm thì dồn ra mép ô (0x926c0c…0x928fb0). Cuối
  > tick sqt.b kẹp hitbox trong bản đồ. Không có kiểm tra trần: bay lên chỉ dừng ở mép trên bản đồ.
- `int mode = s == MoveState.GrabLadder || s == MoveState.Ladder ? 1 : s == MoveState.LeaveLadder ? 0 : -1;` (dòng 558)
  > sqlp.f: 8 và 2 gọi sqci.b_(1), 3 gọi b_(0) (0xc307d0: cùng chế độ thì o = o mod độ dài, khác thì o = 0, l = chế độ).
- `static int Row(float v) => (int)(v / Tile);` (dòng 570)
  > Hàng (hoặc cột) như phép chia nguyên của Java: cắt về 0, nên −47…47 đều là 0.
- `public bool Is(int row, int col, int bits) => (TypeAt(row, col) & bits) == bits;` (dòng 575)
  > Ô (hàng, cột) có đủ các bit <paramref name="bits"/> không (ngoài bản đồ là không khí).
- `int TypeAt(int row, int col) => row < 0 || col < 0 || row >= layout.rows || col >= layout.cols ? 0 : layout.Type(row, col);` (dòng 578)
  > sqss.c(hàng, cột) (0x194e098): ngoài lưới trả 0 (không đứng được, không thang, đầu không qua được).
- `public float? Surface(float x, float from, float to)` (dòng 584)
  > Mặt đứng cao nhất có y trong [<paramref name="from"/>, <paramref name="to"/>] ở cột x: mép trên ô đất, hoặc mặt dốc trong ô
  > (dốc lên bên phải: đáy ô − (x − mép trái); dốc xuống bên phải: đỉnh ô + (x − mép trái)). Không có thì null.

## Core/World/StickSectors.cs

- `public static class StickSectors` (dòng 20)
  > Joystick của game (com.g.t.sqct, game 1.1.2) là joystick số: hướng đẩy rơi vào một trong 8 cung, mỗi cung bật một nhóm
  > trong bốn phím lên, xuống, trái, phải (docs/app/events/06-map-mobs.md#joystick). Đọc trong code:
  > <list type="bullet">
  > <item>sqct.a(float) (0x37b67c0) với cỡ 175 (hàm dựng): s = 0,3 × cỡ là bán kính núm đi tối đa, t = 0,5 × cỡ, vùng chết
  > u = 0,2 × s. sqct.a(float, float) (0x37b8ff8) kẹp độ lệch núm (y, z) trong bán kính s.</item>
  > <item>Mỗi khung sqct.f13 (0x37b981c): C = sqct.a(y, z, u, C) (0x37bc94c). sqct.b(dx, dy, chết) (0x37bbb8c): dx² + dy² ≤
  > chết² thì −1, không thì góc = toDegrees(atan2(dy, dx)), âm thì + 360. Có cung cũ và sqct.a(góc, cung cũ, 8) (0x37bc32c)
  > đúng (góc nằm trong cung cũ nới 8° mỗi bên) thì giữ cung cũ; không thì sqct.d(góc) (0x37bc060).</item>
  > <item>Cung (clinit 0x37c3ccc): bắt đầu i = {330, 30, 70, 110, 150, 210, 250, 290}, rộng j = {60, 40, 40, 40, 60, 40, 40,
  > 40}; phím của cung k = {8, 9, 1, 5, 4, 6, 2, 10} (1 lên, 2 xuống, 4 trái, 8 phải). Bốn phím đổi trạng thái thì gọi phím
  > ảo D = {−1, −2, −3, −4} (com.mh.sqla.d(int) nhấn, c(int) nhả).</item>
  > </list>
  > Vậy ngang rộng 60°, chéo và dọc 40°; lên chéo (30°–70°, 110°–150°) là lên + trái/phải, tức nhảy chéo.
- `public const float DeadZone = 0.2f;` (dòng 24)
  > Vùng chết u = 0,2 × s (sqct.a(float) 0x37b67c0: s = 0,3 × cỡ, u = s × 0,2), tính theo bán kính núm đi tối đa.
- `public const float Hysteresis = 8f;` (dòng 26)
  > Nới cung cũ 8° mỗi bên trước khi đổi cung (hằng 8.0 truyền cho sqct.a(float, int, float) ở 0x37bccc4).
- `public static float Angle(float dx, float dy, float dead)` (dòng 33)
  > sqct.b(dx, dy, chết): góc 0–360 (0 phải, 90 lên), −1 khi trong vùng chết.
- `public static int Of(float angle)` (dòng 43)
  > sqct.d(góc): cung chứa góc.
- `public static bool Inside(float angle, int sector, float margin)` (dòng 56)
  > sqct.a(góc, cung, nới): góc nằm trong cung nới thêm <paramref name="margin"/> độ mỗi bên.
- `public static int Sector(float dx, float dy, int previous, float dead = DeadZone)` (dòng 68)
  > sqct.a(dx, dy, chết, cũ): cung mới (−1 là không đẩy). <paramref name="dx"/>, <paramref name="dy"/> là độ lệch núm
  > (y lên), tính theo bán kính đi tối đa 1; <paramref name="previous"/> là cung của khung trước.
- `public static int Keys(int sector) => sector >= 0 && sector < 8 ? keys[sector] : 0;` (dòng 77)
  > Phím của cung (sqct.k): tổ hợp <see cref="Up"/>, <see cref="Down"/>, <see cref="Left"/>, <see cref="Right"/>; 0 khi không đẩy.

## Editor/Editor2D.cs

- `[InitializeOnLoad]` (dòng 9)
  > Game 2D: mỗi lần mở Editor, project ở chế độ 2D (hình mới nhập thành Sprite, scene mới mở dạng 2D)
  > và khung Scene nhìn thẳng dạng 2D thay vì góc nhìn 3D.

## Editor/LoginAssetImport.cs

- `[MenuItem("Games/Giao diện/Nhập assets đăng nhập")]` (dòng 15)
  > Giữ GUID của GameLogin.asset khi cập nhật liên kết để các tham chiếu hiện có vẫn dùng được.

## Editor/ProjectTools.cs

- `public static class ProjectTools` (dòng 14)
  > Menu "Games": tạo scene chính, build bản macOS. Build từ dòng lệnh:
  > Unity -batchmode -quit -projectPath games -executeMethod Games.EditorTools.ProjectTools.BuildMac
- `PlayerSettings.runInBackground = true;` (dòng 37)
  > Không dừng game khi cửa sổ bị che hay mất focus (sau này còn giữ kết nối server).
- `public static void EnsureMainScene()` (dòng 51)
  > Scene chính chỉ có GameApp (GameApp tự dựng camera và giao diện).
- `public sealed class LicensedTextureImporter : AssetPostprocessor` (dòng 68)
  > Nhập hình trong kho GameAssets và theme cục bộ, giữ nguyên kích thước tấm sprite.

## Editor/UiMock.cs

- `[InitializeOnLoad]` (dòng 31)
  > Mock các màn của bản Unity với dữ liệu giả rồi chụp từng màn ra PNG, để so với ảnh chụp game thật
  > (skill .claude/skills/mock-ui). Có kịch bản riêng cho các màn cần dữ liệu (<see cref="Screens"/>); mọi lớp
  > <see cref="UiScreen"/> khác mock được bằng tên lớp (ví dụ LobbyScreen), dựng bằng GameApp.Show&lt;T&gt;().
  > Chạy từ menu "Games/Mock UI/Chụp các màn", hoặc dòng lệnh (project không được mở ở Editor khác):
  > Unity -batchmode -projectPath games -executeMethod Games.EditorTools.UiMock.Batch -logFile mock.log.
  > Biến môi trường: CLLT_MOCK_OUT thư mục ảnh (mặc định captures/ui-mock), CLLT_MOCK_SCREENS danh sách
  > màn cách nhau bởi dấu phẩy (mặc định các kịch bản <see cref="Screens"/>; all thêm mọi lớp màn chưa có kịch
  > bản; list chỉ in danh sách), CLLT_MOCK_SIZE cỡ ảnh, mặc định
  > 2307x1080 = vùng game trên điện thoại 2400 × 1080 (bỏ phần tai thỏ 93 điểm ảnh bên trái).
  > Không đụng tài khoản thật: dùng LocalAuthService với kho tài khoản trong bộ nhớ, trả lại mọi thứ khi xong.
- `const double BatchTimeout = 600;` (dòng 36)
  > Batch chạy quá chừng này giây thì thoát với mã 2 thay vì treo (không thấy GameApp, lỗi giữa chừng).
- `public static readonly string[] Screens =` (dòng 41)
  > Tên màn → cách dựng. Thứ tự là thứ tự chụp.
- `public static void Batch() => Begin();` (dòng 54)
  > Điểm vào cho -executeMethod.
- `ProjectTools.EnsureMainScene();` (dòng 63)
  > Play đúng scene chính (chỉ có GameApp), không phải scene đang mở sẵn trong project.
- `public static Type[] ScreenTypes() => TypeCache.GetTypesDerivedFrom<UiScreen>()` (dòng 106)
  > Mọi lớp màn (UiScreen không trừu tượng) trong bản dựng, theo tên lớp.
- `var scripted = new HashSet<string> { "SplashScreen", "LoginScreen", "RegisterScreen", "ServerSelectScreen", "CharacterCreateScreen", "LobbyScreen", "WorldScreen` (dòng 120)
  > Màn đã có kịch bản thì không chụp lại bằng tên lớp.
- `MockWorld.Enabled = true;` (dòng 175)
  > MOCK DATA
- `static async Task<bool> Stage(GameApp app, LocalAuthService auth, string name)` (dòng 191)
  > Dựng màn <paramref name="name"/> với dữ liệu giả. Trả false nếu không biết tên màn.
- `MockWorld.Enabled = name.StartsWith("mock-");` (dòng 193)
  > MOCK DATA: dữ liệu giả chỉ cho kịch bản mock-*, các kịch bản so ảnh giữ số của mình
- `Find<InputField>(form, "Name").text = "";` (dòng 225)
  > Ô tên để trống (hiện gợi ý) như ảnh chụp game. Gõ chữ vào ô đang được chọn thì Unity bôi đen cả
  > chữ, nên không điền tên giả.
- `await SignIn(app, auth);` (dòng 246)
  > Như bấm Đăng nhập với tài khoản đã có nhân vật: EnterGame vào thẳng bản đồ, chưa có server thì
  > dùng gói Map dựng sẵn (Resources/OfflineMap.bytes).
- `return await WorldAt(app, auth, "M1+x=240+y=672+gender=1");` (dòng 258)
  > Chỗ đứng như ảnh chụp M1 trong game (s0s.png): chân trên mặt đất (hàng 21), cách mép trái ~360 đơn vị client.
- `case var npcName when npcName.StartsWith("npc"):` (dòng 260)
  > NPC: NPC, cổng, quái trên bản đồ và hộp thoại NPC — xem NpcScreens / NpcAt ở cuối lớp
- `case var attackName when attackName.StartsWith("attack") || attackName.StartsWith("jump:"):` (dòng 263)
  > ATTACK: tư thế chém ở một tick — xem AttackScreens / AttackAt ở cuối lớp
- `case var mockName when mockName.StartsWith("mock-"): // MOCK DATA: MockScreens / MockAt` (dòng 266)
  > ===== HUD bản đồ (WorldHud): các kịch bản hud* — xem HudScreens / HudAt ở cuối lớp =====
- `case var mockName when mockName.StartsWith("mock-"):` (dòng 266)
  > MOCK DATA: MockScreens / MockAt
- `case var hudName when HudScreens.Contains(hudName) || HudScreensB.Contains(hudName):` (dòng 268)
  > HUD group B: HudScreensB
- `Type type = ScreenTypes().FirstOrDefault(t => t.Name == name);` (dòng 275)
  > Tên lớp màn bất kỳ: đăng nhập giả, có máy chủ và nhân vật giả, rồi Show<T>().
- `static readonly Dictionary<string, string> MapNames = new Dictionary<string, string>` (dòng 287)
  > Tên các bản đồ gốc có lưới trong game-server/data/maps (gói s2c/11 đã bắt).
- `static readonly (int type, uint id, string name, int x, int y)[] M1Places =` (dòng 296)
  > NPC và cổng của M1 trong gói s2c/11 gốc, đổi sang chỗ chân (x + w/2, y + h) như gói Map của server.
- `public static string MapsDir() =>` (dòng 306)
  > Thư mục lưới bản đồ của server: biến CLLT_MAPS_DIR (mock.sh đặt), không thì ../game-server/data/maps.
- `static async Task<bool> WorldAt(GameApp app, LocalAuthService auth, string spec)` (dòng 314)
  > world:M8+cx=6132+cy=84+x=4704+y=272+gender=1: dựng gói Map như server (lưới từ game-server/data/maps/M8.bin),
  > đưa vào <see cref="WorldScreen.Enter"/>; camera có góc trên-trái ở (cx, cy) đơn vị client, chân nhân vật ở (x, y)
  > đơn vị server (mặc định (200, 0) rồi rơi xuống). Tên ảnh theo cùng luật: world_M8_cx-6132_cy-84.png.
- `id = int.TryParse(parts[0].Substring(1), out int mapId) ? mapId : 1,` (dòng 331)
  > NPC: mã số bản đồ để chọn quái của MapEntities.json
- `if (values.TryGetValue("hair", out float hr)) app.Character.appearance.hair = (int)hr;` (dòng 352)
  > Màu tóc, màu da, kiểu tóc (chỉ số trên bộ lựa chọn), cấp +N và hệ của vũ khí, sứ quân trên đầu (cờ sq_tag_N).
- `static readonly Dictionary<string, string> CreateRows = new Dictionary<string, string>` (dòng 366)
  > Tên hàng trên màn tạo nhân vật theo khoá dùng trong create:khoá=số+....
- `static async Task<bool> CreateWith(GameApp app, LocalAuthService auth, string spec)` (dòng 377)
  > create:gender=1+face=2+haircolor=6: màn tạo nhân vật với lựa chọn thứ N (đếm từ 0) ở từng hàng, bấm
  > mũi tên như người chơi (giới tính bấm trước vì nó đưa tóc và mặt về đầu danh sách). Tên ảnh: ':' và '+'
  > thành '_', '=' thành '-' (create_gender-1_haircolor-6.png).
- `public static readonly string[] HudScreens =` (dòng 407)
  > ===== HUD bản đồ (WorldHud) — kịch bản riêng, không nằm trong danh sách mặc định Screens =====
  > Kịch bản HUD, so với ảnh captures/ui1-2026-11-29: hud (00-map), hud-dpad (12), hud-collapsed (26), hud-chat (28),
  > hud-menu (07), hud-self / hud-self-stats / hud-self-skills (01–03), hud-mail (05), hud-settings (09), hud-worldmap (14),
  > hud-zone (16), hud-events (18), hud-welfare (20), hud-baodien (22), hud-bachho (24), hud-todo. Dữ liệu giả như
  > nhân vật trong ảnh (cấp 121, nữ, hệ Lôi, M24 Hang Bạch Hổ). Không ghi cài đặt (PlayerPrefs) của HUD.
- `"hud-nap", "hud-auto", "hud-auto-bottom", "hud-titles", "hud-quests", "hud-quests-side", "hud-friends", "hud-clan",` (dòng 412)
  > HUD group A (HudWindowsA.cs; dữ liệu giả trong HudStateA.cs)
- `HudFakeB(s);` (dòng 447)
  > HUD group B
- `if (name == "hud-titles" || name == "hud-quests" || name == "hud-quests-side")` (dòng 455)
  > HUD group A: các cửa sổ nhóm A so với ảnh captures/ui2-2026-11-30 (p10–p18) nên dùng lại dữ liệu giả của HudStateA (giống ảnh)
  > thay cho dữ liệu MockWorld đổ khi vào bản đồ.
- `Color clan = new Color32(0x8f, 0xe0, 0x7a, 255);` (dòng 467)
  > Ba dòng như ảnh 28 (kênh Sứ quân màu 8fe07a).
- `public static readonly string[] HudScreensB =` (dòng 480)
  > HUD group B ------------------------------------------------------------------------------------------------------
  > Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, các tab Phúc lợi (HudWindowsB/HudGuide/HudWelfareB). Chưa có ảnh chụp
  > các cửa sổ này (máy không chạy game 30/11): số giả theo hình gói, tên người chơi giả.
  > Kịch bản nhóm B: hud-&lt;tên WorldHud.Open&gt;.
- `s.rankLists.Clear();` (dòng 499)
  > BXH tab 0 (RK1: 100 dòng theo cấp, có "Đạt lúc"), tab 1 Sứ quân, tab 2 12 châu (không có mốc).
- `s.chatLines.Clear();` (dòng 515)
  > Trò chuyện.
- `s.marketCategories.Clear();` (dòng 523)
  > Chợ trời (s2c/116, s2c/1192; mục và số món như CT1).
- `s.marketCategory = 0; s.marketPage = 1; s.marketPages = 3;` (dòng 528)
  > Số liệu xếp theo các ảnh máy 30/11 (captures/ui2-2026-11-30/p04, p08-*) để so bố cục; tên món là tên vật phẩm, không phải người.
- `s.onlineMinutes = 1;` (dòng 536)
  > Phúc lợi: mốc LEVEL_UP, ONLINE_DAILY như PL1 (18-players-checkin.md), trạng thái như ảnh p08-wel-online.
- `s.rechargeTotal = 0; s.spendTotal = 0;` (dòng 551)
  > Tri ân: mốc và quà Xu khóa như ảnh p08-wel-trian.
- `s.groupBuyers = 526; s.groupBuyUntil = "04-12-2026";` (dòng 564)
  > Mua chung như ảnh p08-wel-muachung: 526/700 người mua, gói "Tân thủ" chưa mở khoá.
- `s.checkinDay = 30; s.checkedIn = false; s.checkinRewardIndex = -1;` (dòng 582)
  > Điểm danh như ảnh p07: ngày 30 chưa điểm danh; 10 quà ngày của CHECKIN_MONTHLY (18-players-checkin.md), đều khoá.
- `for (int d = 21; d <= 29; d++) s.checkinMask |= 1 << (d - 1);` (dòng 584)
  > như Frida b6-welfare: 9 ngày 21…29
- `s.firstChargeMilestones.Clear();` (dòng 591)
  > Nạp đầu như ảnh p08-wel-napdau: 3 mốc 20K, 50K, 100K.
- `public static readonly string[] MockScreens =` (dòng 608)
  > ===== MOCK DATA ================================================================================================
  > Dữ liệu giả của client chạy không có server (Runtime/App/MockWorld.cs, Hud/HudMock.cs): đồ thật của game, thư có quà,
  > chợ trời… Nhân vật nữ hệ Hỏa (testchar của WorldAt) trên M1, MockWorld đổ dữ liệu khi WorldScreen mở bản đồ.
  > Kịch bản dữ liệu giả: mock-world (nhân vật mặc bộ Anh Hùng trên M1), mock-world-male, mock-self (Bản thân: ô trang bị
  > và túi), mock-item (chi tiết một vũ khí trong túi), mock-item-worn (chi tiết vũ khí đang mặc), mock-item-phone (cùng món
  > với ảnh máy 02-worn-weapon, để compare.py), mock-item-potion (như ảnh 03-potion),
  > mock-equip (mặc Nón Đại Tướng, Áo Âu Cơ, Thanh Lam Đao từ túi rồi về bản đồ), mock-mail (thư có quà, đã chọn),
  > mock-self-stats, mock-quests, mock-titles, mock-market, mock-welfare, mock-ranking.
- `hud.State.mockFilled = false;` (dòng 633)
  > đổ lại từ đầu: kịch bản trước có thể đã mặc, vứt đồ
- `foreach (UiModal m in UnityEngine.Object.FindObjectsOfType<UiModal>()) UnityEngine.Object.Destroy(m.gameObject);` (dòng 635)
  > hộp Thông báo của kịch bản trước
- `await Task.Delay(100);` (dòng 637)
  > Destroy chạy cuối khung hình: đợi cửa sổ cũ mất hẳn rồi mới tìm theo tên
- `hud.State.equipped[4] = new Games.Core.Items.ItemStack { itemId = 286, element = 2, plus = 6, quality = 1, durability = 34, locked = true }` (dòng 660)
  > Cùng món với ảnh máy captures/item1-2026-11-30/02-worn-weapon.png: Kiếm Anh Hùng +6, Hiếm, hệ Lôi, 34/60.
- `UiKit.Notice(root, "Thông báo", "Bạn đã nhận được 30.000 Xu khóa từ thư.");` (dòng 668)
  > Hộp "Thông báo" như com.g.e.sqg (UiKit.Notice).
- `UiKit.Toast(root, "Đã trang bị Thanh Lam Đao");` (dòng 672)
  > Toast như com.g.o.sqt (UiKit.Toast).
- `public static readonly string[] NpcScreens = { "npc-m1", "npc-mobs", "npc-phone", "npc-talk:102", "npc-talk:104" };` (dòng 708)
  > ===== NPC: NPC, cổng và quái trên bản đồ (MapEntities.cs, docs/app/map-entities.md) =====
  > npc-m1: M1 với camera (0, 604) như captures/a1-2026-10-31/screens/s0s.png (Hương Lão Trần Bá, quái đi lại);
  > npc-mobs: M1 ở bãi quái phía đông (camera 1900, 520); npc-talk:102 (hay mã NPC khác của M1): chạm NPC rồi chụp hộp
  > thoại, so với captures/g1-2026-11-01/c2.png (102) và captures/ct1-2026-11-01/d3.png (104); npc-world:M24+cx=..+cy=..:
  > bản đồ bất kỳ như world: (chỉ M1 có NPC trong mock). Không nằm trong danh sách mặc định Screens.
- `if (name == "npc-phone") return await WorldAt(app, auth, "M1+cx=0+cy=230+x=110+y=320+gender=1");` (dòng 715)
  > NPC: như ảnh điện thoại 30/11 (captures/mob1-2026-11-30/m1-signpost-cam0-230.png): biển Cổ Phong, Gà Điên ở ô (5, 10).
- `int cx = Math.Max(0, (int)(place.x * MapData.ClientPerServer) - 480), cy = 604;` (dòng 721)
  > Camera để NPC ở khoảng giữa trái màn như ảnh chụp; nhân vật đứng cạnh NPC.
- `public static readonly string[] AttackScreens =` (dòng 738)
  > ATTACK =====================================================================================================
  > attack:N[:world-spec]: bấm chém (MapView.Attack.cs) rồi dừng sau N tick (0…8) để chụp tư thế (động tác 2, bảng
  > sqci.b[0]); mặc định đứng như npc-m1 (M1, camera (0, 604)). attack-seq: N = 0…8 liền nhau. So từng khung với video
  > điện thoại (captures/atk1-2026-11-30). Không nằm trong danh sách mặc định Screens.
- `string spec = name.Length > "attack-target:".Length ? name.Substring("attack-target:".Length) : "M1+cx=0+cy=230+x=110+y=320+gender=1";` (dòng 748)
  > attack-target[:world-spec]: bấm nút đổi mục tiêu một lần, chụp dấu iconfocus trên nhãn quái (bãi Gà Điên như npc-phone).
- `await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);` (dòng 760)
  > jump:N[:world-spec]: bấm nhảy, chạy N tick, chụp tư thế nhảy/rơi (xem chân có hiện không).
- `static async Task SignIn(GameApp app, LocalAuthService auth)` (dòng 773)
  > ATTACK (hết) =================================================================================================
- `public static async Task Capture(GameApp app, int width, int height, string file)` (dòng 793)
  > Vẽ canvas vào RenderTexture cỡ <paramref name="width"/> × <paramref name="height"/>, canvas cao 600 đơn vị như
  > CanvasScaler của game, rồi trả canvas về như cũ.

## Runtime/App/GameApp.cs

- `public sealed class FileAccountStore : IAccountStore` (dòng 14)
  > Lưu tài khoản ra file JSON trong thư mục dữ liệu của ứng dụng (chỉ để chạy thử trên máy).
- `public sealed class GameApp : MonoBehaviour` (dòng 55)
  > Điểm vào của game: dựng camera, canvas, các màn hình và chuyển giữa chúng.
  > Có sẵn trong scene thì dùng cái đó; không có thì tự tạo khi bấm Play (xem <see cref="Boot"/>).
- `public CharacterOptionSet CharacterOptions { get; set; } = CharacterOptionSet.Default();` (dòng 78)
  > Các lựa chọn của màn tạo nhân vật. Trong game do server gửi (s2c/8); ở đây là bộ tạm trên máy.
- `public Session Session { get; set; }` (dòng 81)
  > Phiên đang đăng nhập, máy chủ và nhân vật đang chọn.
- `public async Task EnterGame(ServerInfo server = null)` (dòng 155)
  > Vào game ngay sau đăng nhập/đăng ký: máy chủ là <paramref name="server"/>, hoặc máy chủ chơi lần trước,
  > hoặc máy chủ đầu tiên đang mở. Có nhân vật ở máy chủ đó thì vào thẳng bản đồ, chưa có thì vào tạo nhân vật.
  > Không còn máy chủ nào mở thì về màn chọn máy chủ.
- `public static class Prefs` (dòng 180)
  > Ghi nhớ giữa các lần mở game (chỉ tên tài khoản và máy chủ, không giữ mật khẩu).

## Runtime/App/MockWorld.cs

- `public static class MockWorld` (dòng 17)
  > Dữ liệu giả cho client chạy không có server: đổ vào <see cref="HudState"/> một nhân vật cấp 55 với đồ thật của game
  > (bảng vật phẩm và hình từ <see cref="ItemArt"/>): ô trang bị, túi đồ, nhiệm vụ, thư có quà, chợ trời, danh hiệu, phúc lợi,
  > bảng xếp hạng (tên người chơi là tên giữ chỗ). Mặc, cởi, dùng, vứt, nhận thư chỉ đổi dữ liệu trên máy; mặc/cởi nón, áo,
  > vũ khí đổi luôn tấm đồ trong <see cref="CharacterRecord"/> nên nhân vật trên bản đồ mặc theo. Khi nối server, gói
  > server sẽ thay cho lớp này (xem docs/app/hud-windows.md#dữ-liệu-giả).
- `public static bool Enabled = true;` (dòng 20)
  > Tắt thì <see cref="Fill"/> không làm gì (UiMock tắt cho các kịch bản so ảnh, bật cho kịch bản mock-*).
- `public const int Level = 55;` (dòng 23)
  > Cấp tối thiểu của nhân vật giả: đủ mặc đồ cấp 51.
- `public static void Fill(HudState s, CharacterRecord c)` (dòng 28)
  > Đổ dữ liệu giả một lần cho mỗi <see cref="HudState"/>, rồi mặc đồ cho <paramref name="c"/>.
- `if (c != null && !ReferenceEquals(c, filledFor)) { Prepare(c); Dress(s, c); filledFor = c; }` (dòng 34)
  > Đăng xuất rồi vào nhân vật khác: màn bản đồ (và HudState) dùng lại, chỉ mặc đồ cho nhân vật mới.
- `static void Prepare(CharacterRecord c)` (dòng 59)
  > Cấp đủ mặc đồ cấp 51 và thẻ sứ quân giữ chỗ trên đầu.
- `static void Character(HudState s, int element)` (dòng 68)
  > ------------------------------------------------------------------------------------------------ Nhân vật
- `s.attributes = element == 1 ? new[] { 160, 10, 20, 26 } : element == 2 ? new[] { 10, 20, 160, 26 } : new[] { 10, 160, 20, 26 };` (dòng 76)
  > Đã cộng: Cường Lực, Nội Lực, Thân Pháp, Thể Lực (thứ tự thẻ trong tab Chỉ số).
- `s.equipped[0] = Gear(female ? 130 : 78, element, 6, 2).Stat(6, 38).Stat(9, 210);` (dòng 95)
  > Vòng Anh Hùng
- `s.equipped[1] = Gear(female ? 229 : 178, element, 6, 2).Stat(6, 52).Stat(3, 18);` (dòng 96)
  > Giáp/Áo Anh Hùng
- `s.equipped[4] = Gear(286, element, 6, 3).Stat(5, 96).Stat(8, 4);` (dòng 97)
  > Kiếm Anh Hùng
- `s.equipped[5] = Gear(366, element, 6, 1, 55).Stat(5, 41).Stat(2, 12);` (dòng 98)
  > Nhẫn Quỷ
- `s.equipped[8] = Gear(female ? 689 : 683, element, 4, 1).Stat(7, 60).Stat(16, 45);` (dòng 99)
  > Giày Anh Hùng
- `s.equipped[9] = Gear(711, element, 6, 2).Stat(9, 150).Stat(4, 10);` (dòng 100)
  > Dây Chuyền Chữ Thập
- `s.equipped[6] = Gear(396, 0, 3, 3, -1).Stat(14, 5).Stat(15, 5);` (dòng 101)
  > Cánh Quỷ
- `s.equipped[7] = new ItemStack { itemId = 424, durability = -1 }.Stat(1, 19);` (dòng 102)
  > Thú cưng Chồn nhỏ
- `Gear(female ? 114 : 63, element, 0, 1).Stat(6, 30).Stat(9, 160),` (dòng 112)
  > Nón Đại Tướng
- `Gear(female ? 226 : 175, other, 2, 2).Stat(6, 47).Stat(1, 15),` (dòng 113)
  > Áo Âu Cơ / Áo Long Quân
- `Gear(277, element, 8, 2).Stat(5, 88).Stat(3, 14),` (dòng 114)
  > Thanh Lam Đao
- `Gear(283, other, 0, 1).Stat(5, 70).Stat(8, 3),` (dòng 115)
  > Xà Kiếm
- `Gear(282, element, 0, 3).Stat(5, 140).Stat(8, 6),` (dòng 116)
  > Lôi Kiếm (cấp 101)
- `Gear(female ? 127 : 75, element, 0, 1, 0).Stat(6, 32).Stat(9, 170),` (dòng 117)
  > Mão Âu Cơ / Khăn Long Quân, hỏng
- `Gear(363, element, 4, 2).Stat(5, 45).Stat(4, 11),` (dòng 118)
  > Nhẫn Long Cơ
- `Gear(female ? 688 : 684, other, 0, 1).Stat(7, 55).Stat(16, 40),` (dòng 119)
  > Giày Đại Tướng
- `Gear(393, 0, 0, 2, -1).Stat(14, 3).Stat(15, 3),` (dòng 120)
  > Cánh Tiên
- `new ItemStack { itemId = 423, durability = -1 }.Stat(1, 10),` (dòng 121)
  > Thú cưng Slime
- `public static void Dress(HudState s, CharacterRecord c)` (dòng 132)
  > ------------------------------------------------------------------------------------------------ Mặc đồ
  > Tấm đồ của nón, áo, vũ khí đang mặc → <see cref="CharacterRecord"/> (hình trên người = graphic của bảng vật phẩm).
- `public static bool AddToBag(HudState s, ItemStack it)` (dòng 157)
  > Thêm vào túi: dồn vào ô cùng món còn chỗ rồi sang ô trống. Trả false khi túi đầy.
- `public static string Equip(HudState s, CharacterRecord c, int slot)` (dòng 175)
  > Mặc món ở ô túi <paramref name="slot"/>; món cũ cùng ô trang bị về chỗ vừa trống. Trả câu báo.
- `public static string Unequip(HudState s, CharacterRecord c, int kind)` (dòng 192)
  > Cởi món ở ô trang bị <paramref name="kind"/> vào ô trống đầu tiên của túi.
- `public static string Use(HudState s, int slot)` (dòng 205)
  > Dùng một món ở ô túi (bình hồi HP, Tăng Kinh Nghiệm, trứng…): bớt 1, có tác dụng giả trên máy.
- `public static string Repair(HudState s, int kind)` (dòng 225)
  > Sửa món đang mặc về đầy độ bền, tốn 1 Búa Sửa Chữa (mã 2) như game.
- `public static void Sort(HudState s) => s.bagItems.RemoveAll(b => b == null);` (dòng 238)
  > Gộp các món về đầu túi, giữ thứ tự (nút Sắp xếp).
- `static void Quests(HudState s)` (dòng 242)
  > ------------------------------------------------------------------------------------------------ Nhiệm vụ
- `s.questId = 7;` (dòng 245)
  > Nhiệm vụ chính 7 của game (data/quests.json, s2c/39), đang ở bước diệt Chỉ Huy Sơn Tặc.
- `static HudState.Mail Mail(HudState s, string title, string sender, string time, string body, bool read, bool claimed, params ItemStack[] items)` (dòng 266)
  > ------------------------------------------------------------------------------------------------ Thư
- `public static string ClaimMail(HudState s, HudState.Mail m)` (dòng 294)
  > Nhận quà của thư vào túi (nút Nhận); đủ chỗ mới nhận.
- `if (it.itemId == 44 || it.itemId == 41) s.xuLock += it.quantity;` (dòng 303)
  > Xu khóa vào ví, như game
- `static HudState.MarketItem Sale(int id, string seller, int price, int quantity, int quality, string left)` (dòng 314)
  > ------------------------------------------------------------------------------------------------ Chợ trời
- `static void Titles(HudState s)` (dòng 342)
  > ------------------------------------------------------------------------------------------------ Danh hiệu
- `static HudState.Reward R(int id, int qty, bool locked = true)` (dòng 366)
  > ------------------------------------------------------------------------------------------------ Phúc lợi
- `static void Ranking(HudState s, CharacterRecord c)` (dòng 422)
  > ------------------------------------------------------------------------------------------------ BXH, chat

## Runtime/Controls/GameInput.cs

- `public enum GameAction` (dòng 10)
  > Các thao tác trong game, không gắn với phím hay nút cụ thể (đổi phím ở <see cref="GameInput.Keys"/>).
- `public static class GameInput` (dòng 28)
  > Một chỗ đọc điều khiển cho gameplay: bàn phím trên máy tính, joystick và nút ảo trên điện thoại.
  > Script nhân vật chỉ hỏi <see cref="Move"/>, <see cref="Pressed"/>, <see cref="Held"/>, không đọc phím trực tiếp.
  > Phím bị bỏ qua khi đang gõ vào ô nhập (gõ tên có chữ W không làm nhân vật đi).
- `public static bool Enabled { get; set; } = true;` (dòng 34)
  > Tắt khi mở hộp thoại, xem phim, chuyển cảnh: mọi hướng và nút trả về không.
- `public static readonly Dictionary<GameAction, KeyCode[]> Keys = DefaultKeys();` (dòng 37)
  > Phím cho từng thao tác; sửa được lúc chạy (màn cài đặt phím).
- `public static bool Typing` (dòng 53)
  > Có ô nhập đang được gõ.
- `public static bool TouchScreen => Application.isMobilePlatform || Input.touchSupported;` (dòng 65)
  > Máy có màn cảm ứng: nên hiện joystick và nút ảo.
- `public static Vector2 Move` (dòng 70)
  > Hướng đi, độ dài 0–1: joystick ảo nếu đang kéo, không thì mũi tên/WASD.
- `public static bool Pressed(GameAction action)` (dòng 87)
  > Vừa nhấn trong khung hình này (chỉ đúng một khung cho mỗi lần nhấn).
- `public static bool Held(GameAction action)` (dòng 99)
  > Đang giữ.
- `public static void Release()` (dòng 114)
  > Thả hết nút ảo và joystick (khi đổi màn).
- `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` (dòng 121)
  > Khi tắt "Reload Domain" lúc vào Play, biến static còn giữ từ lần chạy trước.

## Runtime/Controls/VirtualButton.cs

- `public sealed class VirtualButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler` (dòng 10)
  > Nút ảo trên màn cảm ứng cho một <see cref="GameAction"/>: chạm là nhấn, nhấc tay là thả.
  > Đọc bằng <see cref="GameInput.Pressed"/>/<see cref="GameInput.Held"/> như phím. Tạo sẵn bằng UiKit.ActionButton.

## Runtime/Controls/VirtualJoystick.cs

- `public sealed class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler` (dòng 11)
  > Joystick ảo: kéo núm trong vòng nền, hướng đẩy vào <see cref="GameInput.Move"/>.
  > Gắn vào vùng chạm (Image trong suốt, raycastTarget bật); tạo sẵn bằng UiKit.Joystick.
- `public Vector2 Value { get; private set; }` (dòng 25)
  > Hướng hiện tại, độ dài 0–1.
- `if (floating && RectTransformUtility.ScreenPointToLocalPointInRectangle(area, e.position, e.pressEventCamera, out Vector2 local))` (dòng 47)
  > Điểm chạm tính từ pivot của vùng; vòng nền neo ở giữa vùng nên trừ đi tâm vùng.

## Runtime/UI/Common/CharacterFxArt.cs

- `public sealed class CharacterFxArt : ScriptableObject` (dòng 13)
  > Hình và dữ liệu vẽ thêm quanh nhân vật trên bản đồ: phông tên, 8 biểu tượng thẻ sq_tag_0..7 (s2c/1267) và hiệu ứng
  > vũ khí wfx_&lt;meta&gt; (JSON đã giải mã + ảnh quầng, độ gần, lửa, sét, băng trong GameAssets/vfx/world).
  > Sinh bằng node --experimental-strip-types src/cli/export-character-fx.ts, không sửa tay.
- `public int id;` (dòng 19)
  > Mã .meta của tấm vũ khí (tấm + 99), như sqci.O.
- `[TextArea] public string json;` (dòng 21)
  > JSON của wfx_&lt;id&gt;.dat đã giải mã (file trong GameAssets vẫn mã hoá AES như trên máy).
- `public WfxSheet Sheet(int metaId)` (dòng 57)
  > Định nghĩa đã đọc của vũ khí; null khi không có file (game: sqg.a(O, v, H) trả false, không vẽ).

## Runtime/UI/Common/CharacterLabel.cs

- `public sealed class CharacterLabel` (dòng 17)
  > Tên và thẻ sứ quân trên đầu nhân vật bản đồ, như sqlp.b(sql, x, y) 0x1292fa4 và sqlp.c 0x1296694 của game
  > (toạ độ: <see cref="CharacterLabelLayout"/>; docs/app/character-sprites.md#tên-và-thẻ). Phông "chelthmsd14" (chelthm cỡ 14,
  > bóng đen 75 %), tên màu CYAN với nhân vật của mình, trắng với người khác; thẻ sứ quân là cờ 20 × 20 rồi tên sứ quân màu
  > (255, 214, 96), cả hàng căn giữa trên tên (<see cref="ClanTag"/>).
  > Gốc của parent là chân nhân vật (giữa hitbox, ở mặt đất), cùng gốc với <see cref="CharacterRig"/>. Không nằm trong
  > khung của rig nên không bị lật khi nhân vật quay phải.
- `public const float TextRaise = -0.5f;` (dòng 24)
  > Bù riêng của Unity: phông TTF chelthm của Unity đặt nét chữ trong hộp khác chữ msdf của libGDX. Không phải số của game, nên
  > đo trên ảnh chụp (đỉnh nét chữ tên cách viên ngọc băng đô 99 điểm ảnh ở bước thở 0, captures/ui1-2026-11-29/00-map.png và
  > captures/ui2-2026-11-30/p21-end.png). Còn mở: chưa đọc cách sqg.a(batch, font, chuỗi, x, y, căn) đặt nét chữ theo y.
- `const float UnityTextBox = 20f;` (dòng 26)
  > Cao hộp Text của Unity (đơn vị stage), riêng cho cách Unity xếp dòng; không phải cao dòng của game.
- `public const float ShadowOffset = 2f * 14f / 48f;` (dòng 31)
  > Độ lệch bóng chữ, đơn vị stage. Đọc được Vector2(2, 2) (com.a.sqc 0x6c1b34) và tỉ lệ phông scaleY = 0,2917 = 14/48
  > (Frida 30/11). Còn mở: chưa đọc shader msdf có nhân lệch bóng với tỉ lệ phông không; Unity dùng 2 × 14/48.
- `public CharacterLabel(RectTransform parent, CharacterFxArt art, float unit)` (dòng 42)
  > <param name="unit">Đơn vị giao diện cho một đơn vị stage của game (MapView.Scale).</param>
- `rt.sizeDelta = new Vector2(0, UnityTextBox * unit);` (dòng 73)
  > Hộp chữ Unity cao 20 đơn vị: hộp thấp hơn một dòng TTF cỡ 17 thì Unity dời nét chữ xuống; TextRaise đo với hộp này.
- `public void Show(string text, bool self, ClanTag t)` (dòng 83)
  > Tên, màu theo <paramref name="self"/> (của mình CYAN, người khác trắng), và sứ quân (null là chưa vào).
- `public void Place(float frameCenterX, float frameTopAbove)` (dòng 106)
  > Đặt theo khung nhân vật: <paramref name="frameCenterX"/> là giữa khung so với chân (đơn vị stage, sang phải dương),
  > <paramref name="frameTopAbove"/> là đỉnh khung cao hơn chân bao nhiêu (đơn vị stage).
- `int nameTop = CharacterLabelLayout.NameTop(0, lh);` (dòng 117)
  > Toạ độ game y hướng xuống; ở đây lấy đỉnh khung = 0 rồi đổi sang y hướng lên so với chân.

## Runtime/UI/Common/CharacterPreview.cs

- `public sealed class CharacterPreview` (dòng 9)
  > Nhân vật xem trước bằng khối màu (hình tạm, không dùng hình của game nào).
- `Color cloth = a.gender == 1 ? new Color(0.62f, 0.3f, 0.45f) : new Color(0.25f, 0.3f, 0.45f);` (dòng 39)
  > Áo theo giới tính (khối màu tạm): nam xanh, nữ hồng.
- `float[] spread = { 30, 26, 34, 28 };` (dòng 47)
  > Khuôn mặt: khoảng cách và cỡ mắt, cỡ miệng.
- `Vector2[] backSize = { new Vector2(190, 190), new Vector2(176, 176), new Vector2(200, 260), new Vector2(210, 150), new Vector2(0, 0) };` (dòng 57)
  > Kiểu tóc: phần tóc sau (dài/ngắn) và mái trên.

## Runtime/UI/Common/CharacterRig.cs

- `public sealed class CharacterRig` (dòng 25)
  > Một nhân vật ghép như com.mh.sqci của game (docs/app/character-sprites.md#công-thức-dựng-khung): năm lớp
  > <see cref="CharacterLook.Layers"/> vẽ theo thứ tự thân, mặt, mũ hoặc tóc, áo, vũ khí. Mỗi lớp là một tấm có .meta:
  > động tác đang chạy chọn bước theo bảng tick (<see cref="CharacterMotion"/>), bước cho khung và toạ độ (dx, dy) trên khung
  > chung 168 × 162, phóng ×zoom. Tấm không có thì vẽ đồ mặc định của ô đó, như game.
  > Đổi màu theo <b>ô</b> như com.mh.ac.sqa.a(ô): ô 0, 1 (thân, mặt) màu da, ô 2 (tóc hoặc mũ) màu tóc, ô 3, 4 không đổi
  > (<see cref="CharacterLook.RecolorChannel"/>), bằng mặt nạ mN.png và dải màu của game. Bảng màu là của chính nhân vật
  > (sqci.f(kênh) trả sqcc.Z tóc, sqcc.ab da): truyền vào <see cref="Show(CharacterLook, CharacterChoice, CharacterChoice, bool)"/>.
  > Gốc của parent là điểm chân: giữa đáy khung thân ở bước đứng đầu (x 101, y 164 trên khung chung), hoặc điểm đặt
  > riêng (<see cref="SetAnchor"/>). Hình gốc quay mặt sang trái; <see cref="FacingRight"/> lật ngang cả khung như game.
  > Quanh lớp vũ khí có hiệu ứng sáng (<see cref="WeaponFxView"/>); trên đầu có tên và thẻ sứ quân (<see cref="ShowLabel"/>).
- `public static readonly Vector2 BodyFoot = new Vector2(101, 164);` (dòng 28)
  > Điểm chân mặc định trên khung chung (điểm ảnh): giữa đáy khung thân ở bước đứng đầu (màn tạo nhân vật).
- `const int WeaponSlot = 4;` (dòng 32)
  > Ô vũ khí trong năm lớp.
- `public Sprite[][] sprites;` (dòng 37)
  > [động tác][bước], null với khung rỗng
- `public int[][] frames;` (dòng 39)
  > [động tác][bước] số khung trong .meta (−1 khi rỗng)
- `public float StageUnit => zoom * 2;` (dòng 90)
  > Đơn vị stage của game trên giao diện: tấm nhân vật là bản ×2, nên một đơn vị stage là 2 điểm ảnh × zoom.
- `public bool FacingRight` (dòng 93)
  > Quay mặt sang phải: lật ngang cả khung (hình gốc quay trái).
- `public void SetAnchor(Vector2 facingLeft, Vector2 facingRight)` (dòng 107)
  > Điểm trên khung chung (điểm ảnh, y xuống, khung chưa lật) đặt trùng gốc của parent, riêng cho từng hướng. Khung
  > quay phải được lật quanh gốc, nên điểm (fx, fy) của khung lật nằm ở x = fx − 168 tính từ mép phải.
- `public float FrameCenterX => FacingRight` (dòng 125)
  > Giữa khung trên màn so với gốc (đơn vị stage, sang phải dương). Quay trái: (84 − fx)/2; quay phải khung lật nên
  > (fx − 84)/2. Với neo bản đồ (89, 142) / (97, 142) ra −2,5 / +6,5: tên lệch khỏi giữa hitbox như game.
- `public float FrameTopAbove => (FacingRight ? footRight.y : footLeft.y) / 2f;` (dòng 130)
  > Đỉnh khung cao hơn gốc bao nhiêu đơn vị stage (neo bản đồ: 142/2 = 71).
- `public void Show(Appearance a, CharacterOptionSet options) => Show(new CharacterRecord { appearance = a }, options);` (dòng 133)
  > Nhân vật mới ở màn tạo nhân vật: chưa mặc gì, tóc và mặt theo lựa chọn.
- `public void Show(CharacterRecord c, CharacterOptionSet options) => Show(Look(c, options),` (dòng 139)
  > Nhân vật với ngoại hình, đồ đang mặc và vũ khí của bản ghi. Bản ghi giữ chỉ số màu trên bộ lựa chọn, nên bảng màu tóc,
  > da lấy từ <paramref name="options"/> (s2c/8): cùng bảng mà khối ngoại hình của server gửi cho nhân vật này.
- `public static CharacterLook Look(CharacterRecord c, CharacterOptionSet options)` (dòng 143)
  > Năm lớp và vũ khí của một bản ghi, tóc và mặt theo bộ lựa chọn.
- `public void Show(CharacterLook look, CharacterChoice hairColor, CharacterChoice skin, bool fxEnabled = true)` (dòng 166)
  > Vẽ <paramref name="look"/> với bảng màu tóc <paramref name="hairColor"/> và da <paramref name="skin"/> của chính nhân vật
  > (người chơi khác: hai bảng màu trong khối ngoại hình của s2c/1167, dựng bằng new CharacterChoice("", màu)).
  > <paramref name="fxEnabled"/> = false tắt hiệu ứng vũ khí, như game với người khác khi tắt cài đặt sqlr.l().
- `public void SetWeaponFx(int code)` (dòng 181)
  > Số hiệu ứng vũ khí (<see cref="WeaponFx.Code"/>); 0 tắt. Gọi lại <see cref="Show(CharacterLook, CharacterChoice, CharacterChoice, bool)"/> cũng đặt lại.
- `public CharacterLabel ShowLabel(string name, bool self, ClanTag clan)` (dòng 200)
  > Tên và thẻ sứ quân trên đầu (<see cref="CharacterLabel"/>), đặt theo khung nhân vật và hướng quay. <paramref name="self"/>:
  > nhân vật của mình (tên CYAN), người khác tên trắng. <paramref name="clan"/> null là chưa vào sứ quân. Gọi lại để đổi chữ.
- `public void Play(int motion, int[] steps, bool loop = true)` (dòng 211)
  > Chạy động tác <paramref name="motion"/> (0–9 trong .meta) theo bảng tick <paramref name="steps"/>, từ bước đầu.
- `double t = Time.unscaledTimeAsDouble;` (dòng 233)
  > Hiệu ứng chạy theo giờ chung, không theo bước động tác: vẽ lại khi sang khung vòng hoặc bước nhịp mới.
- `void PlaceFx(int s)` (dòng 256)
  > Hiệu ứng theo khung vũ khí đang vẽ: số khung trong .meta là chỉ số mục subs của wfx (16 khung ↔ 16 mục).
- `Part Get(int id)` (dòng 275)
  > Tấm theo số, đã cắt sẵn mọi khung của mọi động tác; null nếu không có tấm .meta phiên bản 3.
- `var rect = new Rect(f.x, texture.height - f.y - f.height, f.width, f.height);` (dòng 312)
  > Toạ độ trong .meta tính từ góc trên-trái của tấm; Unity tính từ góc dưới-trái.
- `void Paint(int i)` (dòng 326)
  > Đổi màu lớp <paramref name="i"/> theo kênh của ô (<see cref="CharacterLook.RecolorChannel"/>) khi lựa chọn có màu đích
  > khác màu gốc và tấm có mặt nạ; không thì giữ màu vẽ.
- `void Release()` (dòng 369)
  > Huỷ các Material đổi màu và dải màu của nhân vật này khi khung bị huỷ (đổi bản đồ, đóng cửa sổ Bản thân): chúng tạo bằng
  > new nên Unity không tự giải phóng theo GameObject.
- `static void Free(Object o)` (dòng 384)
  > Test EditMode huỷ bằng DestroyImmediate: khi đó Destroy báo lỗi, nên dùng DestroyImmediate ngoài chế độ chơi.

## Runtime/UI/Common/CharacterSheets.cs

- `public sealed class CharacterSheets : ScriptableObject` (dòng 11)
  > Mọi tấm nhân vật có .meta phiên bản 3 trong GameAssets/characters (tóc, mặt, mũ, áo, vũ khí, thân), tra theo số tấm.
  > Sinh bằng npm run export:characters (src/cli/export-character-sheets.ts), không sửa tay.
- `public Texture2D mask;` (dòng 20)
  > Mặt nạ đổi màu mN.png; null với tấm không đổi màu.

## Runtime/UI/Common/ItemArt.cs

- `public sealed class ItemArt : ScriptableObject` (dòng 11)
  > Hình mọi vật phẩm (GameAssets/items/i&lt;icon&gt;.png, ảnh 96 × 96 có sẵn khung màu) theo số icon, và bảng vật phẩm
  > Resources/ItemCatalog.txt. Sinh bằng npm run export:items (src/cli/export-item-art.ts), không sửa tay.
- `public List<Sprite> icons = new List<Sprite>();` (dòng 14)
  > Hình theo số icon (ô thứ N là i&lt;N&gt;.png; null khi thiếu file).
- `public static ItemCatalog Catalog` (dòng 32)
  > Bảng vật phẩm (rỗng khi thiếu asset).
- `public static Sprite ForItem(int itemId) => Catalog.Get(itemId) is ItemDef d ? Icon(d.icon) : null;` (dòng 50)
  > Hình của món theo mã vật phẩm.
- `public static Sprite ForKey(string key)` (dòng 53)
  > Khoá kiểu HudArt items/i&lt;icon&gt; → hình; null khi khoá không có dạng đó.

## Runtime/UI/Common/WeaponFxView.cs

- `sealed class WeaponFxView` (dòng 14)
  > Vẽ hiệu ứng vũ khí quanh lớp vũ khí của <see cref="CharacterRig"/>, như sqci.a(sql, x, y, lật, …) 0x95b030 của game:
  > trước lớp vũ khí là quầng (af.sqg.a(sql, O, v, khung, …) 0x23337d8), sau lớp vũ khí là vòng lửa/sét/băng
  > (af.sqg.a(sql, O, v, khung, bước, …) 0x23368dc) vẽ cộng sáng qua shader wfx.
  > Toạ độ là điểm ảnh của khung chung 168 × 162 (tấm ×2), cùng hệ với các lớp của rig.
  > Chưa làm: sao lấp lánh của +16 (af.sqg.b 0x2344080, mục flashStar của JSON). [Chưa rõ]
- `public void Set(int weaponMeta, int fxCode)` (dòng 39)
  > Đặt vũ khí (mã .meta = tấm + 99) và số hiệu ứng (<see cref="WeaponFx.Code"/>); 0 là tắt.
- `public void Release(System.Action<Object> free)` (dòng 54)
  > Huỷ hai Material tạo bằng new (Unity không tự giải phóng theo GameObject); gọi từ CharacterRig khi khung bị huỷ.
- `static readonly Vector2[] cornerBuf = new Vector2[4], uvBuf = new Vector2[4], posBuf = new Vector2[4], nearBuf = new Vector2[4];` (dòng 61)
  > Bộ đệm dùng lại mỗi khung hình (PlaceFx chạy ~37 lần/giây mỗi nhân vật); FxQuad chép ra mảng riêng của nó.
- `public void Place(int sub, float dx, float dy, int w, int h, double seconds)` (dòng 70)
  > Vẽ cho khung vũ khí <paramref name="sub"/> đặt ở (<paramref name="dx"/>, <paramref name="dy"/>) cỡ
  > <paramref name="w"/> × <paramref name="h"/> (điểm ảnh khung chung), lúc <paramref name="seconds"/>.
- `if (weapon.glow != null && glowMaterial != null && s.glow[2] > 0)` (dòng 80)
  > Quầng: ô glow của khung = khung vũ khí nới glowPad mỗi phía, tô màu bậc, độ đục có nhịp.
- `float[] affine = s.smear ? null : s.affine;` (dòng 101)
  > Khung loop vẽ theo toạ độ khung 0 rồi biến đổi affine sang khung này; khung smear đã ở toạ độ khung này.
- `float px = s.near[0] + sheet.nearPad + local[i].x, py = s.near[1] + sheet.nearPad + local[i].y;` (dòng 109)
  > Ảnh độ gần của khung = khung vũ khí nới nearPad mỗi phía; toạ độ ảnh y xuống, UV Unity y lên.
- `static Vector2[] Corners(float x, float y, float w, float h, float[] a, Vector2[] c)` (dòng 122)
  > Bốn góc (trên-trái, trên-phải, dưới-phải, dưới-trái) của chữ nhật, qua affine 2 × 3 nếu có, ghi vào <paramref name="c"/>.
- `sealed class FxQuad : MaskableGraphic` (dòng 140)
  > Một tứ giác bất kỳ của uGUI với UV0 (trang hiệu ứng) và UV1 (ảnh độ gần), toạ độ khung chung × zoom.
- `readonly Vector2[] pos = new Vector2[4], uv = new Vector2[4], nearUv = new Vector2[4];` (dòng 145)
  > Mảng riêng của quad (SetQuad chép vào): bộ đệm của WeaponFxView dùng chung giữa các quad.
- `if (texture != lastTexture)` (dòng 183)
  > Material chỉ cần làm bẩn khi đổi trang ảnh; thông số shader đặt thẳng lên Material dùng chung của quad.
- `float z = rectTransform.parent is RectTransform p && p.sizeDelta.x > 0 ? p.sizeDelta.x / SpriteMeta.CanvasWidth : 1f;` (dòng 196)
  > Khung chung dùng điểm ảnh, y xuống; rect của FxQuad cùng cỡ canvas của rig, gốc ở góc trên-trái.

## Runtime/UI/Framework/UiScreen.cs

- `public abstract class UiScreen` (dòng 9)
  > Một màn hình: dựng giao diện một lần trong <see cref="Build"/>, hiện/ẩn khi chuyển màn.
- `public virtual void OnShow() { }` (dòng 29)
  > Gọi mỗi lần màn hiện ra (sau khi chuyển tới).
- `protected void Keyboard(Action onSubmit, params InputField[] inputs)` (dòng 34)
  > Thứ tự ô nhập cho phím Tab, và việc làm khi bấm Enter.
- `if (UiKit.ModalOpen(Root))` (dòng 51)
  > Hộp thoại/màn chờ đang mở thì Tab/Enter không chạm tới form phía dưới.
- `protected UiToast Toast(string text, float seconds = 0f) => UiKit.Toast(Root, text, seconds); // 0: thời gian theo game (UiKit.Duration)` (dòng 71)
  > Dòng chữ nổi tự mờ, xem <see cref="UiKit.Toast"/>.
- `protected UiToast Toast(string text, float seconds = 0f) => UiKit.Toast(Root, text, seconds);` (dòng 71)
  > 0: thời gian theo game (UiKit.Duration)
- `protected GameObject Confirm(string title, string body, Action onYes, Action onNo = null) =>` (dòng 76)
  > Hỏi lại trước việc khó hoàn tác, xem <see cref="UiKit.Confirm"/>.
- `protected UiLoading Loading(string text = "Đang tải...") => UiKit.Loading(Root, text);` (dòng 80)
  > Màn chờ chặn thao tác; gọi Close() khi xong (nên để trong finally).
- `protected RectTransform Card(RectTransform root, string title, string subtitle, float width = 460, float height = 560)` (dòng 83)
  > Khung giữa màn có tiêu đề, dùng cho đăng nhập/đăng ký.
- `protected Text Message(Transform parent)` (dòng 98)
  > Dòng báo lỗi/thông báo dưới form.

## Runtime/UI/Kit/InputStyle.cs

- `public enum InputKind` (dòng 7)
  > Loại ô nhập của <see cref="UiKit.Input(string, Transform, string, InputKind, int, InputStyle)"/>.
- `Text,` (dòng 10)
  > Chữ một dòng.
- `Integer,` (dòng 13)
  > Số nguyên, cho phép dấu trừ.
- `Decimal,` (dòng 15)
  > Số thập phân.
- `Digits,` (dòng 17)
  > Chỉ chữ số 0–9 (số điện thoại, mã), bàn phím số trên điện thoại.
- `Multiline,` (dòng 20)
  > Nhiều dòng, Enter xuống dòng (chat, thư).
- `public sealed class InputStyle` (dòng 27)
  > Cách vẽ một ô nhập: nền, chữ, gợi ý, con trỏ. <see cref="Default"/> theo <see cref="UiKit.Theme"/>;
  > màn có hình riêng (đăng nhập, đăng ký) tạo style của nó rồi truyền vào UiKit.Input.
- `public Color? border;` (dòng 33)
  > Viền 1 px; null là không viền.
- `public float height;` (dòng 35)
  > Chiều cao trong layout (VerticalLayoutGroup); 0 là không đặt, dùng khi tự đặt vị trí.
- `public Font font;` (dòng 38)
  > null là font chung <see cref="UiKit.Font"/>.
- `public Vector2 padding = new Vector2(16, 6);` (dòng 44)
  > Khoảng cách chữ tới mép ô (trái/phải, trên/dưới).
- `public bool truncate;` (dòng 46)
  > Cắt chữ thừa theo chiều dọc (font to hơn ô).
- `public ColorBlock? colors;` (dòng 52)
  > null là giữ màu mặc định của Unity.
- `public static InputStyle Default()` (dòng 57)
  > Ô nhập theo bộ màu hiện tại (tối, viền mảnh, gợi ý in nghiêng).

## Runtime/UI/Kit/ThemeLoader.cs

- `public static class ThemeLoader` (dòng 14)
  > Nạp hình giao diện thật từ Assets/Licensed/Resources/Theme/ (thư mục không lên git).
  > Tên file (không cần đuôi): background, panel, button, field, logo; font chữ: font (.ttf/.otf).
  > Tuỳ chọn theme.json cùng thư mục: viền cắt 9 mảnh và màu, ví dụ
  > <code>{ "panelBorder": [40,40,40,40], "buttonBorder": [24,24,24,24], "fieldBorder": [16,16,16,16],
  >   "text": "#F4E9D0", "primary": "#C8902E", "primaryText": "#2A1A08" }</code>
  > Thiếu file nào thì phần đó giữ kiểu mặc định.
- `public static int Apply(Theme theme)` (dòng 26)
  > Số phần giao diện đã thay bằng hình thật.
- `if (theme.panelSprite != null && json.panel == null) theme.panel = Color.white;` (dòng 46)
  > Có hình thật thì nền ô/khung để trắng cho hình hiện đúng màu, trừ khi theme.json đặt màu.

## Runtime/UI/Kit/UiFrames.cs

- `public sealed class UiFrames : MonoBehaviour` (dòng 10)
  > Chạy lần lượt các khung hình trên một <see cref="Image"/>, lặp lại (như ảnh động của game, ví dụ mũi tên
  > pointer_arrow của bộ chọn đổi khung mỗi 0,08 giây). Dựng bằng <see cref="UiKit.Frames"/>.
- `public static Sprite[] Strip(Sprite sheet, int frameHeight = 0)` (dòng 34)
  > Cắt một dải ảnh (các khung xếp dọc từ trên xuống, như pointer_arrow 56 × 616 = 11 khung 56 × 56) thành từng
  > sprite. Khung vuông theo bề rộng khi <paramref name="frameHeight"/> là 0.
- `var rect = new Rect(r.x, r.y + r.height - (i + 1) * h, r.width, h);` (dòng 44)
  > Khung đầu ở trên cùng; toạ độ Unity tính từ dưới lên.
- `public static Image Frames(string name, Transform parent, Sprite sheet, float seconds, int frameHeight = 0)` (dòng 52)
  > Image chạy các khung của dải <paramref name="sheet"/> (xem <see cref="Strip"/>).

## Runtime/UI/Kit/UiKit.Controls.cs

- `public static partial class UiKit` (dòng 8)
  > Danh sách cuộn, thanh trượt, joystick và nút bấm trên màn cảm ứng.
- `public static ScrollRect ScrollList(string name, Transform parent, float spacing = 8, int padding = 8)` (dòng 14)
  > Danh sách cuộn dọc. Thêm dòng vào .content (mỗi dòng đặt chiều cao bằng <see cref="Size"/>);
  > thanh cuộn tự hiện khi nội dung dài hơn khung.
- `public static Slider Slider(string name, Transform parent, float min, float max, float value, bool whole = false)` (dòng 64)
  > Thanh trượt ngang (âm lượng, số lượng mua…). <paramref name="whole"/> là chỉ nhận số nguyên.
- `RectTransform Bar(string childName, Transform p, float inset, float height)` (dòng 71)
  > Dải ngang giữa chiều cao, thụt vào hai bên inset: không phụ thuộc chiều cao cha đặt cho thanh trượt.
- `Image fill = Image("Fill", Bar("Fill Area", root, knob / 2, bar), Theme.primary, Rounded);` (dòng 85)
  > Vùng tô và vùng núm thụt vào nửa núm, để núm không ra ngoài thanh; phần tô kéo dài về mép trái.
- `public static VirtualJoystick Joystick(Transform parent, float size = 200, bool floating = true)` (dòng 109)
  > Joystick ảo cho màn cảm ứng: vùng chạm vuông cạnh <paramref name="size"/> × 1,5, vòng nền và núm.
  > <paramref name="floating"/>: chạm chỗ nào trong vùng thì joystick dời tới đó. Đặt vị trí bằng <see cref="Corner"/>.
  > Hướng đọc ở <see cref="GameInput.Move"/>.
- `public static VirtualButton ActionButton(Transform parent, string label, GameAction action, float size = 96)` (dòng 126)
  > Nút tròn trên màn cảm ứng cho một <see cref="GameAction"/> (đánh, nhảy, kỹ năng…).

## Runtime/UI/Kit/UiKit.Dialogs.cs

- `public static partial class UiKit` (dòng 8)
  > Hộp thoại phủ lên màn: thông báo, xác nhận, toast, đang tải.
- `public readonly struct DialogButton` (dòng 11)
  > Một nút của <see cref="Dialog"/>. Bấm thì đóng hộp rồi gọi <see cref="onClick"/>.
- `public static Transform Overlay(Transform any)` (dòng 26)
  > Canvas gốc chứa <paramref name="any"/>, để hộp thoại luôn phủ cả màn dù gọi từ phần tử nào.
- `public static bool ModalOpen(Transform any) => Overlay(any).GetComponentInChildren<UiModal>() != null;` (dòng 33)
  > Đang có hộp thoại hoặc màn chờ che màn chứa <paramref name="any"/> (bỏ qua Tab/Enter của màn dưới).
- `public static GameObject Dialog(Transform parent, string title, string body, params DialogButton[] buttons)` (dòng 36)
  > Hộp giữa màn có nền tối phía sau, chặn bấm xuống dưới. Các nút xếp giữa, cách nhau 24.
- `public static GameObject Notice(Transform parent, string title, string body, string button = "Đóng", Action onClose = null)` (dòng 74)
  > Hộp thông báo một nút như com.g.e.sqg của game (jadx; skin trong com.g.sqe.a()) [Đo code]:
  > Dialog kiểu "default" (nền NinePatch(ui/window_bg, 30, 30, 30, 30) = com.d.sqk.aF; không làm tối nền, chặn chạm),
  > lề Dialog 10 + bảng 5; tiêu đề Label "lb-white-18" (chelthm 18) màu sqb.p 0b1b59 giữa; lời "lb-regular-16"
  > (chelthm_regular 16) màu BLACK, giữa, xuống dòng, rộng 600, cách trên 6; nút "Đóng" "btn-gray-bd-16" (NinePatch(btn_gray,
  > 14, 14, 14, 14), chữ chelthmbd16 trắng viền đen) 100 × 36, cách trên 10; Dialog đặt giữa màn. Đơn vị stage (cao 500).
- `public static GameObject Confirm(Transform parent, string title, string body, Action onYes, Action onNo = null,` (dòng 103)
  > Hỏi lại trước việc khó hoàn tác (xóa, bán, thoát): nút đồng ý bên phải, nút hủy bên trái.
- `public static UiToast Toast(Transform parent, string text, float seconds = 0f)` (dòng 119)
  > Dòng thông báo nổi như hệ toast com.g.o.sqt / sqy / squ / sqv của game [Đo code]:
  > nền NinePatch(ui/toast_bg, 110, 110, 11, 11) (com.d.sqk.aa, vẽ trong squ.draw 0x32f9598), chữ font
  > sqey.r (chelthm 16) trắng, căn giữa (Align 1); rộng = max(220, min(600, rộng stage − 64, chữ + 168)) (sqv.a1,
  > sqv.a3, chữ xuống dòng ở rộng − 168 sqv.b2); cao = max(44, chữ + 22) (sqv.a4); giữa ngang, tâm cụm toast ở
  > 0,58 × cao stage tính từ dưới (sqv.a5: H × 0,58 − nửa tổng cao); thời gian = max(2, min(min(8, 4,5 + 0,75 × (số dòng − 1)),
  > 1,8 + 0,035 × số ký tự)) giây (sqy.a(String) 0x3313c68). <paramref name="seconds"/> &gt; 0 thì dùng số đó.
  > Nhiều toast cùng lúc: tối đa 3 (sqy.a = 3, toast cũ nhất bị bỏ); toast mới nhất có tâm ở 0,58 × cao, các toast cũ
  > xếp lên trên, cách nhau 6 (sqv.a5 0x3309024: out[n−1] = H × 0,58 − h/2, out[i] = out[i+1] + h[i+1] + 6).
  > Còn mở: phần kẹp mép trong sqv.a5 (hằng 146 và −8) và đường mờ vào/ra (hằng 0,15 / 0,3 / 0,15 của sqy chưa đọc
  > chỗ dùng): giữ mờ 0,25 giây như trước.
- `float top = Games.UI.Screens.Hu.H0 * (1 - 0.58f) - h / 2;` (dòng 146)
  > Mới nhất ở dưới, tâm 0,58 × cao tính từ dưới (y xuống: 0,42 × cao); các toast cũ lên trên, cách 6.
- `public static float Duration(string text)` (dòng 157)
  > Thời gian hiện toast của game, com.g.o.sqy.a(String) (0x3313c68): số dòng theo ký tự xuống dòng (sqy.b). [Đo code]
- `public static UiLoading Loading(Transform parent, string text = "Đang tải...")` (dòng 167)
  > Màn chờ chặn mọi thao tác (đang gọi server…). Gọi <see cref="UiLoading.Close"/> khi xong.
- `public sealed class UiModal : MonoBehaviour { }` (dòng 193)
  > Đánh dấu lớp phủ chặn thao tác (hộp thoại, màn chờ), xem <see cref="UiKit.ModalOpen"/>.
- `public sealed class UiToast : MonoBehaviour` (dòng 196)
  > Đếm giờ và mờ dần toast (theo giờ thật, không bị dừng khi Time.timeScale = 0).
- `public sealed class UiLoading : MonoBehaviour` (dòng 216)
  > Màn chờ đang hiện: đổi chữ bằng <see cref="Message"/>, đóng bằng <see cref="Close"/>.

## Runtime/UI/Kit/UiKit.cs

- `[Serializable]` (dòng 12)
  > Màu và hình nền của giao diện. Mặc định là bộ màu tạm, trung tính. Khi có hình được cấp phép,
  > gán các Sprite vào đây (hoặc qua <see cref="GameApp"/>) để thay toàn bộ giao diện mà không sửa màn hình.
- `public static partial class UiKit` (dòng 36)
  > Dựng các phần tử uGUI bằng code, không cần prefab hay hình có sẵn.
- `public static Sprite Rounded` (dòng 57)
  > Hình chữ nhật bo góc trắng, cắt 9 mảnh, để tô màu cho nền, nút, ô nhập.
- `public static Sprite Circle` (dòng 84)
  > Hình tròn trắng mép mịn, để tô màu (chấm, nút tròn, joystick).
- `public static RectTransform Place(RectTransform rt, UnityEngine.Rect r)` (dòng 144)
  > Đặt theo (x, y, rộng, cao) tính từ góc trên-trái của cha, như số đo trong <see cref="UiSpec"/>.
- `public static RectTransform Corner(RectTransform rt, Vector2 corner, Vector2 size, Vector2 margin)` (dòng 154)
  > Đặt theo mép màn: <paramref name="corner"/> (0,1) là trên-trái, (1,1) trên-phải…; margin tính vào trong.
- `public static T Free<T>(T c) where T : Component` (dòng 163)
  > Không bị xếp lại bởi layout của cha.
- `public static RectTransform Panel(string name, Transform parent, Vector2 size, int padding = 32, float spacing = 14)` (dòng 189)
  > Khung nội dung có xếp dọc các con.
- `public static InputField Input(string name, Transform parent, string placeholder, bool password, int maxLength = 0) =>` (dòng 246)
  > Ô nhập theo bộ màu chung (giữ cho các màn cũ).
- `public static InputField Input(string name, Transform parent, string placeholder, InputKind kind = InputKind.Text,` (dòng 253)
  > Ô nhập dùng chung cho mọi màn. <paramref name="kind"/> chọn loại (chữ, mật khẩu, số, nhiều dòng…),
  > <paramref name="style"/> chọn cách vẽ (mặc định theo <see cref="Theme"/>; màn có hình riêng truyền style của nó).
- `input.lineType = multiline ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;` (dòng 299)
  > Đặt sau contentType: đổi contentType thì Unity đặt lại lineType và keyboardType.
- `input.keyboardType = TouchScreenKeyboardType.NumberPad;` (dòng 303)
  > Chỉ chữ số 0–9 (số điện thoại, mã): IntegerNumber còn cho gõ dấu trừ.
- `public static Button Link(string name, Transform parent, string label, Action onClick, int size = 18)` (dòng 334)
  > Chữ bấm được (liên kết), ví dụ "Chưa có tài khoản? Đăng ký".
- `public static Toggle Toggle(string name, Transform parent, string label, bool on)` (dòng 347)
  > Ô tích: một nút có ô vuông và chữ.
- `layout.childForceExpandHeight = false;` (dòng 353)
  > Ô vuông giữ đúng cỡ của nó, không bị kéo cao theo hàng (dòng chữ hai hàng).
- `public static Dropdown Dropdown(string name, Transform parent, int fontSize = 20)` (dòng 373)
  > Ô chọn một trong danh sách (dropdown), dùng cho ngày/tháng/năm sinh.
- `Transform arrow = go.transform.Find("Arrow");` (dòng 389)
  > Mũi tên: tam giác nhỏ bằng chữ, vì không có hình mũi tên riêng.

## Runtime/UI/Kit/UiSpec.cs

- `public static partial class UiSpec` (dòng 13)
  > Kích thước chuẩn của giao diện, theo đơn vị thiết kế: màn cao 600, rộng 1050 (ảnh nền 1050×600),
  > màn rộng hơn thì thêm chiều ngang, giữ chiều cao (CanvasScaler khớp theo chiều cao).
  > Đo trên ảnh chụp màn đăng nhập thật (2400×1080, 1 đơn vị = 1,8 px; vùng game 2306×1080 sau dải đen 94 px)
  > và kích thước các hình trong APK (docs: captures/ui-assets-apk/sizes.tsv). Toạ độ trong khung là
  > (x, y, rộng, cao) tính từ góc trên-trái của khung. Mục ghi "ước lượng" bị hộp thông báo che, cần đo lại.
- `public static class Chrome` (dòng 19)
  > Các phần quanh màn đăng nhập (toạ độ theo mép màn).
- `public static readonly Vector2 VersionMargin = new Vector2(40, 17);` (dòng 24)
  > Dòng phiên bản: cách mép phải 40, mép trên 17.
- `public static readonly Vector2 QuitSize = new Vector2(170, 36);` (dòng 27)
  > Nút thoát: 170×36, cách mép phải 40, mép trên 47.
- `public static readonly Vector2 AgeSize = new Vector2(295, 57);` (dòng 30)
  > Huy hiệu độ tuổi: 295×57, cách mép trái 38, mép trên 15.
- `public const float BottomMargin = 15, SideMargin = 38;` (dòng 33)
  > Chữ góc dưới (FPS, Xóa dữ liệu): cách mép 38–40, mép dưới 15.
- `public static class Notice` (dòng 38)
  > Hộp thông báo giữa màn: 758×167, nút 117×40.
- `public static class Native` (dòng 46)
  > Kích thước gốc của các hình trong APK (đơn vị thiết kế = pixel của hình x1).

## Runtime/UI/Screens/Auth/AuthArtwork.cs

- `static class AuthArtwork` (dòng 12)
  > Phần vẽ chung của màn đăng nhập (com.mh.sqht) và đăng ký (com.g.e.sqfx). Mọi màu và phông lấy từ skin
  > com.g.sqe.a() (0x26513e0) và bảng màu com.tlgdx.twelvelord.sqb (clinit 0x2544304);
  > bảng đầy đủ ở docs/app/ui-colors.md. Cỡ stage × 1,2 = cỡ canvas. [Đo code]
- `internal static readonly Color Ink = new Color32(0x0B, 0x1B, 0x59, 255);` (dòng 15)
  > Chữ ô nhập: skin TextField "default"/"tf-14" fontColor = sqb.p = Color.valueOf("0b1b59"). [Đo code]
- `internal static readonly Color Hint = new Color32(0x3F, 0x3F, 0x3F, 255);` (dòng 17)
  > Gợi ý ô nhập: messageFontColor = Color.DARK_GRAY (0x3f3f3f), phông regular16. [Đo code com.g.sqe.a()]
- `internal static readonly Color Stroke = Color.black;` (dòng 19)
  > Viền chữ của các phông "bd" (chelthmbd14/16/18): borderColor Color.BLACK (jadx com.mh.sqey). [Đo code]
- `internal static readonly Color Link = new Color32(0x00, 0x00, 0xFF, 255);` (dòng 21)
  > Chữ liên kết Điều khoản: Label lb-white-14 + setColor(Color.BLUE) = 0000ff (sqht.create 0xe41598). [Đo code]
- `internal const int Size14 = 17, Size16 = 19, Size18 = 22;` (dòng 23)
  > Cỡ canvas của phông 14/16/18 stage (× 1,2).
- `var title = ArtText("GameTitle", root, app.title, art.heading, 30, Color.white, TextAnchor.MiddleCenter, true);` (dòng 37)
  > Logo gốc đã được bỏ khỏi kho theo yêu cầu; dùng tên dự án hiện tại.
- `var version = ArtText("Version", root, $"Phiên bản: {GameApp.Version}", art.heading, Size16,` (dòng 40)
  > "Phiên bản: 1.1.2": Label lb-white-16 = chelthm16 (đậm) trắng, không viền (sqht.create 0xe477c0). [Đo code]
- `var quit = ArtButton(root, "Quit", "Thoát game", art.red, art, () =>` (dòng 44)
  > "Thoát game": com.g.sqe.b(text, "btn-red-new-16") = chelthmbd16 trắng viền BLACK (sqht.create 0xe4880c). [Đo code]
- `var fps = ArtText("Fps", root, "", art.heading, Size14, Color.white, TextAnchor.LowerLeft, true);` (dòng 56)
  > "FPS: n | Ping: nms" (com.mh.x.sqn.a): Label com.g.t.sqdo, style com.g.sqe.D = "lb-while-bd-14"
  > = chelthmbd14 trắng viền BLACK, không đổi màu trong act(). [Đo code]
- `var heading = ArtText("Title", panel, title, art.heading, Size18,` (dòng 66)
  > Tiêu đề khung: Label "lb-while-bd-18" = chelthmbd18 trắng viền BLACK (sqht.create 0xe38784). [Đo code]
- `internal static Toggle Agreement(RectTransform panel, LoginArt art, UnityEngine.Rect rect)` (dòng 78)
  > Dòng đồng ý: hai hàng, mỗi hàng một Label "lb-regular-14" + setColor(BLACK) (chelthm_regular 14 đen) và một Label
  > "lb-white-14" + setColor(BLUE) (chelthm 14 đậm, 0000ff): "Tôi đã đọc và đồng ý với " + "Điều khoản", " và " +
  > "Chính sách bảo mật." (sqht.create 0xe40b9c…0xe427e0). [Đo code]
- `internal static RectTransform Runs(Transform parent, Font regular, Font bold, float x, float y, float height, params string[] parts)` (dòng 95)
  > Một hàng chữ nối tiếp: các phần ở chỉ số chẵn chelthm_regular 14 đen, chỉ số lẻ chelthm 14 đậm màu <see cref="Link"/>,
  > như các Label đặt cạnh nhau trong HorizontalGroup của game.
- `internal static Button ArtButton(Transform parent, string name, string label, Sprite sprite, LoginArt art, Action onClick,` (dòng 136)
  > Nút ảnh có chữ chelthm đậm trắng viền BLACK; cỡ mặc định 22 = chelthmbd18 (style "orange"/"green"). [Đo code]
- `internal static InputStyle FieldStyle(LoginArt art)` (dòng 167)
  > Ô nhập: TextField style "default" = font chelthm16 (đậm) màu sqb.p 0b1b59, gợi ý regular16 (chelthm_regular)
  > Color.DARK_GRAY (sqht.create 0xe38bb0 / 0xe3a294 → com.g.sqe.a() 0x2656b10…0x2657b50). [Đo code]
- `sprite = art.input,` (dòng 178)
  > Nền khung-12 (sqh.cu) như TextField "default" (com.d.sqk.aH, NinePatch 10/10/10/10, com.mh.q.sqk pad 18,
  > tỉ lệ 0,8 ở 0x2438f6c); hệ số 9 mảnh như màn đăng ký. [Đo code ảnh; hệ số: Còn mở]
- `internal static Toggle ArtToggle(Transform parent, string name, string label, bool on, LoginArt art)` (dòng 192)
  > Ô đánh dấu; chữ mặc định theo CheckBox "default" = chelthm14 (đậm) màu sqb.p 0b1b59. [Đo code com.g.sqe.a()]
- `sealed class TextRow : MonoBehaviour` (dòng 217)
  > Đặt các Text con nối tiếp theo bề rộng thật. Bề rộng đo lúc dựng màn sai khi canvas đổi tỉ lệ sau đó (chữ dài thiếu vài
  > điểm ảnh), nên đo lại mỗi khi tỉ lệ canvas đổi.

## Runtime/UI/Screens/Auth/AuthChrome.cs

- `static class AuthChrome` (dòng 8)
  > Các phần quanh khung đăng nhập/đăng ký: logo, phiên bản, nút thoát, độ tuổi, FPS, xóa dữ liệu.
- `public static RectTransform Panel(RectTransform root, string title, Vector2 size, Vector2 offset, UnityEngine.Rect titleRect)` (dòng 71)
  > Khung có thẻ tiêu đề vắt trên mép trên.

## Runtime/UI/Screens/CharacterCreate/CharacterCreateArt.cs

- `public sealed class CharacterCreateArt : ScriptableObject` (dòng 10)
  > Hình của màn tạo nhân vật. Mỗi lớp nhân vật là một tấm ảnh kèm file .meta (toạ độ khung, có cả số tấm) và
  > có thể kèm mặt nạ đổi màu mN.png (docs/app/character-sprites.md). Mảng .meta và mặt nạ cùng thứ tự với mảng tấm;
  > tóc và mặt gồm cả hai giới, màn chọn tấm theo số tấm của lựa chọn.
- `public Sprite panel;` (dòng 18)
  > Khung có thanh tiêu đề xanh (ui/x1/panel_dialog_white).
- `[Tooltip("Vũ khí mặc định khi ô vũ khí trống: kiếm gỗ 89900, vẽ sau thân")]` (dòng 30)
  > Nhân vật mới không mặc gì (ô mũ, áo, vũ khí đều 0 ở người chơi cấp 1–4, bản ghi s2c/1167); khi ô trống game
  > vẽ đồ mặc định, không phải vật phẩm: áo nam 79800 (áo xanh lá, quần nâu), áo nữ 79900 (yếm cam, quần đen),
  > kiếm gỗ 89900 cho cả hai (docs/app/character-sprites.md#đồ-mặc-định).

## Runtime/UI/Screens/CharacterCreate/CharacterCreateScreen.cs

- `public sealed class CharacterCreateScreen : UiScreen` (dòng 16)
  > Tạo nhân vật theo màn của game (com.mh.sqda vẽ nền, bệ đá, nhân vật; com.g.t.sqbp là khung form, bản 1.1.2),
  > bố cục đo trong game (<see cref="UiSpec.CharacterCreate"/>): nền trời mây lobby0, dải 18+, nhân vật đứng trên bệ đá
  > bên trái, khung form bên phải có thanh tiêu đề "Tạo Nhân Vật" và nút đóng, ô "Nhập tên nhân vật", sáu hàng
  > chọn theo thứ tự Giới Tính, Hệ, Khuôn Mặt, Kiểu Tóc, Màu Tóc, Màu Da (mỗi hàng: tên, giá trị, mũi tên vàng sang
  > lựa chọn kế tiếp), nút "Thoát" góc dưới-trái và "Vào game" giữa đáy. Kiểu tóc và khuôn mặt theo giới tính đang chọn.
  > Danh sách lựa chọn lấy từ <see cref="GameApp.CharacterOptions"/>.
- `static readonly Color LabelInk = Color.black;` (dòng 19)
  > Nhãn hàng: Label "lb-white-16" + setColor(Color.BLACK) = chelthm16 (đậm) đen (com.g.t.sqbp.b 0x373bb80). [Đo code]
- `static readonly Color ValueInk = Color.black;` (dòng 21)
  > Giá trị bộ chọn: com.g.t.sqer vẽ bằng sqey.I (regular16) sau setColor(Color.BLACK) (0x38a7180). [Đo code]
- `static readonly Color Ink = new Color32(0x0B, 0x1B, 0x59, 0xFF);` (dòng 23)
  > Ô tên: TextField "default" = chelthm16 màu sqb.p 0b1b59 (com.g.t.sqbp.b 0x373c9e8 → com.g.sqe.a()). [Đo code]
- `static readonly Color Hint = new Color32(0x3F, 0x3F, 0x3F, 0xFF);` (dòng 25)
  > Gợi ý ô tên: messageFont regular16, Color.DARK_GRAY 3f3f3f. [Đo code com.g.sqe.a()]
- `readonly Image[] prevArrows = new Image[CharacterOptionSet.Rows], nextArrows = new Image[CharacterOptionSet.Rows];` (dòng 30)
  > Mũi tên lùi / tiến của từng hàng (ẩn ở đầu / cuối danh sách như com.g.t.sqer.draw).
- `if (art != null && art.background != null)` (dòng 45)
  > Như draw() của com.mh.sqda: nền kéo phủ cả màn (không giữ tỉ lệ), dải 18+ góc trên-trái, bệ đá, nhân vật.
- `artworkPreview = new CharacterRig(stage, CharacterSheets.Load(), Spec.CharacterZoom) { FacingRight = Spec.CharacterMirrored };` (dòng 69)
  > Game lật ngang cả nhân vật quanh điểm chân: nhân vật quay sang phải, về phía khung form.
- `RectTransform BuildPanel(RectTransform root)` (dòng 92)
  > Khung form có thanh tiêu đề, nút đóng và ô nhập tên.
- `Text title = Label(form, "Title", "Tạo Nhân Vật", HeadingFont, Spec.TitleFont, Color.white, TextAnchor.MiddleCenter, false);` (dòng 100)
  > "Tạo Nhân Vật": Label "lb-while-bd-18" = chelthmbd18 trắng viền BLACK (com.g.t.sqbp.b 0x3738fc8). [Đo code]
- `Text Selector(RectTransform form, int row, Rect rect)` (dòng 134)
  > Một hàng: tên bên trái, bộ chọn com.g.t.sqer bên phải (176 rộng). sqer.layout (0x38a4b94) đặt hai vùng bấm 30 rộng ở hai
  > đầu; draw (0x38a5fb4) vẽ pointer_arrow cỡ gốc, giữa vùng: mũi tên lùi (lật ngang) chỉ khi chỉ số ≥ 1, mũi tên tiến chỉ khi
  > chỉ số &lt; số lựa chọn − 1. Bấm lùi/tiến (sqer.c 0x38a2820 / d 0x38a37fc) không vòng lại. [Đo code]
- `stroke.effectColor = Color.black;` (dòng 199)
  > phông "bd": borderColor Color.BLACK (jadx com.mh.sqey) [Đo code]
- `look.face = 0;` (dòng 237)
  > Tóc và mặt của giới kia là danh sách khác: về lựa chọn đầu.

## Runtime/UI/Screens/CharacterCreate/CharacterCreateSpec.cs

- `public static class CharacterCreate` (dòng 13)
  > Màn tạo nhân vật, đo trong game 1.1.2 (lớp com.g.t.sqbp) bằng Frida: dựng màn, gọi layout() rồi đọc toạ độ từng
  > phần tử (captures/cc1-2026-11-29/layout.out, ảnh create-screen-1.1.2.png). Stage của game cao 500 đơn vị
  > (ExtendViewport), canvas ở đây cao 600, nên mọi số đo nhân <see cref="Scale"/> = 1,2. Toạ độ trong khung là
  > (x, y, rộng, cao) tính từ góc trên-trái của khung; số trong ngoặc là số gốc của game.
- `public static readonly Vector2 PanelSize = new Vector2(316, 330) * Scale;` (dòng 18)
  > Khung form 316 × 330, tâm ở (692, 250) trên stage rộng 1068: lệch phải 158 so với giữa màn.
- `public const float PanelSlice = 1f / Scale;` (dòng 26)
  > pixelsPerUnitMultiplier của khung: nền form là drawable skin "draw-bg-dlg-white" (com.g.t.sqbp.b 0x3738b8c) =
  > NinePatchDrawable(com.d.sqk.X) = new NinePatch(ui/panel_dialog_white.png, 20, 20, 44, 20) (com.d.sqk.b 0x242598c),
  > không đặt tỉ lệ: 1 điểm ảnh ảnh x1 = 1 đơn vị stage = 1,2 đơn vị canvas. Viền sprite trong Unity cũng là 20/20/44/20. [Đo code]
- `public static readonly Rect Title = new Rect(0, 9.5f * Scale, 316 * Scale, 19.9f * Scale);` (dòng 29)
  > Tiêu đề "Tạo Nhân Vật": nhãn của game rộng 111,8, cao 19,9, cách mép trên 9,5, căn giữa khung.
- `public static readonly Rect Close = new Rect(283 * Scale, 6 * Scale, 27 * Scale, 27 * Scale);` (dòng 31)
  > Nút đóng 27 × 27 ở (283, 6).
- `public static readonly Rect Name = new Rect(20 * Scale, 54 * Scale, 276 * Scale, 40 * Scale);` (dòng 33)
  > Ô nhập tên 276 × 40 ở (20, 54), nền khung-12 (123 × 39, ảnh CDN gấp đôi 246 × 78) vẽ 1:1.
- `public static readonly Rect FirstRow = new Rect(20 * Scale, 94 * Scale, 276 * Scale, 36 * Scale);` (dòng 36)
  > Hàng đầu ở (20, 94), mỗi hàng 276 × 36, sát nhau; chữ rộng 100, bộ chọn rộng 176.
- `public static readonly Vector2 ButtonSize = new Vector2(140, 42) * Scale;` (dòng 40)
  > Hai nút 140 × 42, cách mép dưới 20: "Vào game" giữa màn, "Thoát" cách mép trái 10.
- `public static readonly Vector2 Arrow = new Vector2(28, 28) * Scale;` (dòng 49)
  > Mũi tên của bộ chọn: ảnh động pointer_arrow (sqh.s, 28 × 28; dải 11 khung, đổi khung mỗi 0,08 giây theo
  > hằng số của com.g.t.sqer), vẽ cỡ gốc giữa vùng bấm 30 rộng ở mỗi đầu bộ chọn: tâm cách mép 15, giữa hàng theo
  > chiều dọc (sqer.layout 0x38a5268 / 0x38a5890 đặt vùng (0, 0, 30, h) và (w − 30, 0, 30, h); sqer.draw 0x38a90a8
  > x = vùng.x + (vùng.w − 28) / 2). [Đo code]
- `public static readonly Vector2 AgeBannerSize = new Vector2(246, 48) * Scale;` (dòng 57)
  > Phần vẽ của màn com.mh.sqda (constructor là Java, đọc được; draw() là native, chặn lệnh vẽ bằng Frida):
  > nền lobby0 kéo phủ cả stage, dải 18+ ở góc trên-trái, bệ đá "stone" bên trái khung form, nhân vật đứng
  > trên bệ. Toạ độ của game tính từ góc trên-trái stage (kiểu J2ME); stage cao 500 nên giữa màn là y 250.
  > Dải 18+ (ui/x1/age_banner, 492 × 96) vẽ ở (0, 0), cỡ 246 × 48.
- `public static readonly Vector2 StoneSize = new Vector2(147, 49) * Scale;` (dòng 64)
  > Bệ đá "stone" (96 × 32 gốc, game vẽ 147 × 49) ở góc trên-trái (368, 307) trên stage 1068 × 500.
  > Game tính x = (rộng stage − 135 − 147 − 50) / 2, tức mép trái luôn cách giữa màn 166 ở mọi tỉ lệ màn;
  > y = (500 − 21 − 255) / 2 + 255 − 60 = 307.
- `public static readonly Vector2 FeetOffset = new Vector2(-166 + 79.5f, 250 - 316) * Scale;` (dòng 73)
  > Điểm chân nhân vật (giữa đáy khung thân 99000 ở bước đứng đầu), đo trong game 1.1.2 bằng Frida: com.mh.sqda.a(sqeq[] × 6)
  > dựng nhân vật (sqci) với khung 168 × 162 thu ×0,5 thành 84 × 81, góc trên-trái ở (414, 234), lật ngang. Chân ở
  > x = 414 + 84 − 101 × 0,5 = 447,5; y = 234 + 164 × 0,5 = 316 (docs/app/character-sprites.md#nền-bệ-đá-và-nhân-vật-commhsqda),
  > tức 79,5 bên phải mép trái bệ (368). Chỉ đo ở stage rộng 1068; tính theo bệ để giữ khoảng cách ấy ở tỉ lệ màn khác.
- `public const float CharacterZoom = 0.5f * Scale;` (dòng 79)
  > Tấm nhân vật là bản ×2 (thư mục offline-a2 của game) và game vẽ mỗi lớp ở nửa cỡ: thân 82 × 158 điểm ảnh vẽ
  > thành 41 × 79 đơn vị stage. Đo bằng Frida (sql.a(sqp, …, rộng/2, cao/2, …) cho thân, áo, kiếm).
- `public const bool CharacterMirrored = true;` (dòng 82)
  > Game vẽ mọi lớp với phép biến đổi 2 (lật ngang, như TRANS_MIRROR của J2ME): nhân vật quay sang phải.

## Runtime/UI/Screens/Lobby/LobbyScreen.cs

- `public sealed class LobbyScreen : UiScreen` (dòng 9)
  > Sảnh sau khi vào game. Bản đồ, trận đấu, túi đồ… sẽ nối vào đây.

## Runtime/UI/Screens/Login/LoginArt.cs

- `public sealed class LoginArt : ScriptableObject` (dòng 6)
  > Liên kết đến hình và font của form đăng nhập trong kho GameAssets.
- `public Sprite blue;` (dòng 10)
  > btn-blue-2 (sqh.cy): nền TextButton "blue-bd-14" của skin, dùng cho nút "CHỌN" (com.g.sqe.a()). [Đo code]

## Runtime/UI/Screens/Login/LoginArtwork.cs

- `remember = ArtToggle(panel, "Remember", "Ghi nhớ đăng nhập", GameApp.Prefs.Remember, art);` (dòng 17)
  > CheckBox "Ghi nhớ đăng nhập" (bảng chuỗi com.mh.sqht số 23, sqht.create 0xe3bcf8). [Đo code]
- `var forgot = ArtText("Forgot", panel, "Quên mật khẩu?", art.heading, Size14, Ink, TextAnchor.MiddleRight);` (dòng 21)
  > "Quên mật khẩu?": sqai.a(text, x, y, w, h, align, sqao) → style null → com.g.sqe.d(text) = Label "default"
  > (chelthm14 màu sqb.p), căn phải (sqai.a 0x7b7128 → 0x7b7554). Game gắn listener sqao; hộp quên mật khẩu chưa đọc. [Đo code]
- `var clearText = ArtText("Clear", root, "Xóa dữ liệu", art.heading, AuthArtwork.Size16, Color.white, TextAnchor.LowerRight);` (dòng 33)
  > "Xóa dữ liệu": Label lb-white-16 = chelthm16 (đậm) trắng, không viền (sqht.create 0xe46860). [Đo code]
- `void BuildServerRow(RectTransform panel, LoginArt art)` (dòng 56)
  > Hàng máy chủ: TextField "tf-14" khoá (nền khung-12 như style default, chữ chelthm14 màu sqb.p) với chữ "Máy chủ: " +
  > tên máy chủ (sqht.n), và TextButton "CHỌN" style blue-bd-14 (nền btn-blue-2 = sqh.cy, chelthmbd14 trắng viền đen)
  > (sqht.create 0xe3cb14…0xe3dbbc). Game mở hộp danh sách máy chủ com.g.e.sqgj; remake chỉ có ít máy chủ nên nút chuyển
  > sang máy chủ mở kế tiếp và ghi nhớ như lần chơi trước. [Đo code; hành vi nút: remake]

## Runtime/UI/Screens/Login/LoginScreen.cs

- `fps.text = $"FPS: {Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f))} | Ping: --";` (dòng 52)
  > Chuỗi của com.mh.x.sqn.a(fps, ping): "FPS: " + fps + " | Ping: " + ping + "ms"; chưa có kết nối thì "--" như HUD. [Đo code]
- `new void Say(Text target, string text, bool ok = false)` (dòng 90)
  > Khung ảnh: hàng máy chủ (sqht.create) chiếm chỗ dòng báo cũ, và game báo lỗi đăng nhập bằng hộp thoại
  > ("Chưa nhập tài khoản và mật khẩu!" trong bảng chuỗi sqht), nên báo bằng toast thay vì dòng chữ trong khung.

## Runtime/UI/Screens/Login/LoginSpec.cs

- `public const float ArtworkTop = 12;` (dòng 10)
  > panel-login-3.png đã gồm thẻ tiêu đề cao 12 đơn vị ở trên thân khung.
- `public static readonly Rect ArtworkTitle = new Rect(-164 * 1.2f + 455 / 2f, 179.5f - (250 - 106) * 1.2f, 328 * 1.2f, 20 * 1.2f);` (dòng 14)
  > Tiêu đề: Label lb-while-bd-18 (x0, y0 − 34, 328, 20) (0xe38610…0xe38784); hộp cộng lại <see cref="ArtworkTop"/>. [Đo code]
- `public static readonly Vector2 PanelSize = new Vector2(455, 345);` (dòng 16)
  > Khung đăng nhập 455×345, giữa màn, lệch xuống 5.
- `public static readonly Rect Title = new Rect(92.5f, -12, 270, 33);` (dòng 19)
  > Thẻ tiêu đề "ĐĂNG NHẬP" nằm vắt trên mép trên của khung.
- `static Rect Stage(float xFromCenter, float y, float w, float h) =>` (dòng 25)
  > Toạ độ của com.mh.sqht.create (0xe336f0), stage J2ME (trên xuống, cao 500), đổi sang khung ảnh: x tính từ giữa
  > màn, y tính từ đỉnh stage. Gốc x0 = (W − 328) / 2 (0xe34e28), y0 = H / 2 − 150 + 40 = 140 (0xe34f58). Khung ảnh
  > rộng 455 lệch lên 1 nên đỉnh ở 179,5 trên giữa màn; <see cref="ArtworkTop"/> được cộng sau. [Đo code]
- `public static readonly Rect Username = Stage(-164, 140, 328, 40);` (dòng 29)
  > Ô tài khoản: setPosition(x0, H − y0 − 40), setSize(328, 40) (0xe3914c, 0xe3943c). [Đo code]
- `public static readonly Rect Password = Stage(-164, 188, 328, 40);` (dòng 31)
  > Ô mật khẩu: y0 + 48 (0xe3a6e0), 328 × 40 (0xe3ab20). [Đo code]
- `public static readonly Rect Remember = Stage(-164, 232, 164, 24);` (dòng 33)
  > "Ghi nhớ đăng nhập": CheckBox (x0, y0 + 92, 164, 24, true) (0xe3bb88…0xe3bcf8). [Đo code]
- `public static readonly Rect Forgot = Stage(0, 236, 164, 16);` (dòng 35)
  > "Quên mật khẩu?": Label (W / 2, y0 + 96, 164, 16, căn 16 = Align.right) (0xe3c2cc…0xe3c6d4). [Đo code]
- `public static readonly Rect Server = Stage(-164, 260, 328, 40);` (dòng 37)
  > "Máy chủ: …": TextField tf-14 khoá (x0, y0 + 120, 328, 40) (0xe3cff0…0xe3d158). [Đo code]
- `public static readonly Rect ServerPick = Stage(100, 264, 60, 32);` (dòng 39)
  > "CHỌN": TextButton blue-bd-14 (W / 2 + 100, y0 + 124, 60, 32) (0xe3d7a4…0xe3dbbc). [Đo code]
- `public static readonly Rect LoginButton = Stage(-142, 308, 134, 40);` (dòng 41)
  > "ĐĂNG NHẬP": TextButton orange (W / 2 − 142, y0 + 168, 134, 40) (0xe3ea54…0xe3ee44). [Đo code]
- `public static readonly Rect RegisterButton = Stage(8, 308, 134, 40);` (dòng 43)
  > "ĐĂNG KÝ": TextButton green (W / 2 + 8, y0 + 168, 134, 40) (0xe3f014…0xe3f434). [Đo code]

## Runtime/UI/Screens/Register/RegisterScreen.cs

- `public sealed class RegisterScreen : UiScreen` (dòng 15)
  > Đăng ký với đúng các ô của form trong game: tên đăng nhập, mật khẩu, nhập lại, họ và tên,
  > ngày sinh (ba ô chọn ngày/tháng/năm), số điện thoại (chỉ gõ được chữ số), đồng ý điều khoản.
- `var heading = AuthArtwork.ArtText("Title", title.transform, "Đăng ký", art.bold, AuthArtwork.Size18, Color.white, TextAnchor.MiddleCenter, true);` (dòng 41)
  > Tiêu đề: phông sqey.x = chelthmbd18 trắng viền BLACK (com.g.e.sqfx.c 0x2bcd13c). [Đo code]
- `var terms = AuthArtwork.ArtText("Label", row, "", art.regular, AuthArtwork.Size14, Color.black, TextAnchor.MiddleLeft);` (dòng 57)
  > Một hàng: "lb-regular-14" + BLACK rồi "lb-white-14" + BLUE, hai lần (com.g.e.sqfx.c 0x2bd2388…0x2bd3d08). [Đo code]
- `font = art.bold,` (dòng 110)
  > TextField "default": chelthm16 màu sqb.p 0b1b59, gợi ý regular16 DARK_GRAY (com.g.e.sqfx.c 0x2bcdbdc). [Đo code]
- `var label = AuthArtwork.ArtText("BirthLabel", panel, "Ngày sinh", art.bold, Layout.InputFont, Color.black, TextAnchor.MiddleLeft);` (dòng 126)
  > "Ngày sinh": Label lb-white-16 + setColor(BLACK) = chelthm16 đen (com.g.e.sqfx.c 0x2bd1548). [Đo code]
- `void RefreshDays()` (dòng 196)
  > Số ngày theo tháng và năm đang chọn (tháng 2 năm nhuận có 29 ngày); giữ ngày đã chọn nếu còn hợp lệ.
- `void Validate(InputField changed)` (dòng 238)
  > Báo lỗi của ô vừa sửa ngay khi gõ, chỉ khi ô đó đã có chữ.

## Runtime/UI/Screens/Register/RegisterSpec.cs

- `public static class Register` (dòng 8)
  > Game viewport 2306×1080, excluding the 94-pixel Android inset. Canvas height is 600.

## Runtime/UI/Screens/ServerSelect/ServerSelectScreen.cs

- `public sealed class ServerSelectScreen : UiScreen` (dòng 9)
  > Chọn máy chủ. Vào game: có nhân vật ở máy chủ đó thì tới sảnh, chưa có thì tạo nhân vật.

## Runtime/UI/Screens/Splash/SplashScreen.cs

- `public sealed class SplashScreen : UiScreen` (dòng 8)
  > Màn khởi động: tên game và thanh tải, rồi sang đăng nhập.

## Runtime/UI/Screens/World/AttackArt.cs

- `public sealed class AttackArt : ScriptableObject` (dòng 8)
  > Ảnh của nút chém trên bản đồ (Resources/AttackArt.asset): dấu iconfocus (com.mh.q.sqh.q, tam giác đỏ viền vàng) vẽ trên nhãn con quái đang chọn (sqlp.I; docs/app/map-entities.md#quái).
- `public static readonly Vector2 FocusSize = new Vector2(32.5f, 23.5f);` (dòng 17)
  > Cỡ vẽ của iconfocus (đơn vị stage): ảnh 65 × 47 là bản ×2 như các ảnh unclassified/, nên 32,5 × 23,5. Ảnh điện thoại 30/11
  > (captures/atk1-2026-11-30/s11.png) đo ~67 × 45 điểm ảnh = 31 × 21 đơn vị. Bảng ảnh sqh ghi iconfocus:18x13 (cỡ bản x1, không
  > khớp ảnh đang vẽ). [Đo ảnh]
- `public const float FocusGap = 9;` (dòng 19)
  > Khoảng từ đỉnh nhọn tới đỉnh hộp nhãn: s11 đo 19 điểm ảnh ≈ 9 đơn vị (dấu nhấp nhô, s0 là 17). [Đo ảnh, một thời điểm]

## Runtime/UI/Screens/World/FxView.cs

- `sealed class FxView` (dòng 14)
  > Vẽ một bước của động tác .fx (<see cref="FxSheet"/>) bằng RawImage: mỗi mảnh là khung cắt trên tấm, đặt ở (dx, dy)
  > trong hộp động tác, như com.mh.sqdx.a(sql, …). Tấm là bản ×2 nên một điểm ảnh tấm là nửa đơn vị stage
  > (<see cref="PixelScale"/>, như nhân vật và ô bản đồ). Lật ngang là lật cả hộp. Gốc của <see cref="Root"/> là góc
  > trên-trái hộp.
- `public const float PixelScale = 0.5f;` (dòng 17)
  > Đơn vị stage cho một điểm ảnh tấm (sqdx.c = 2). Frida 30/11: sqdx.c = 2 ở mọi NPC, quái, cổng của M1; C × D của sqfa = hộp ÷ 2 (Hương Lão 94 × 138 → 47 × 69). [Đo Frida]
- `public FxView(string name, Transform parent, FxSheet sheet, Texture2D texture, float unit)` (dòng 29)
  > <param name="unit">Đơn vị giao diện cho một đơn vị stage (MapView.Scale).</param>
- `public void Show(FxAction action, int step, bool flip)` (dòng 43)
  > Vẽ bước <paramref name="step"/> của <paramref name="action"/> (−1: không vẽ gì).
- `if (shown && action == lastAction && step == lastStep && flip == lastFlip) return;` (dòng 46)
  > NPC và cổng gọi mỗi tick (25 lần/giây) dù bước chưa đổi: bỏ qua để khỏi làm bẩn lưới vẽ của uGUI.
- `public void Place(float x, float y) => root.anchoredPosition = new Vector2(x, -y) * unit;` (dòng 90)
  > Đặt góc trên-trái hộp ở (<paramref name="x"/>, <paramref name="y"/>) đơn vị stage trong cha (y xuống dưới).

## Runtime/UI/Screens/World/MapArt.cs

- `public sealed class MapArt : ScriptableObject` (dòng 11)
  > Ảnh bản đồ theo số: mọi ảnh trong GameAssets/maps (tileset 1–17, nền 10000…). Dữ liệu bản đồ không ở đây mà đến
  > từ gói Map của server. File này do npm run export:maps sinh (Resources/MapArt.asset); đừng sửa tay.
- `public Texture2D Texture(int id) => pictures.Find(p => p.id == id)?.texture;` (dòng 25)
  > Ảnh GameAssets/maps/&lt;id&gt;.png, hoặc null.

## Runtime/UI/Screens/World/MapEntities.cs

- `sealed class MapEntityLayer` (dòng 21)
  > Lớp NPC, cổng và quái của bản đồ (docs/app/map-entities.md), vẽ trong nút "World" của <see cref="MapView"/> (đơn vị client
  > × <see cref="MapView.Scale"/>, gốc trên-trái), trước nhân vật nên nhân vật đè lên.
  > <list type="bullet">
  > <item>NPC (com.mh.sqkv): tấm p của s2c/11 vẽ động tác 0 (thở) theo bảng nhịp của .fx, tên vàng
  > chelthmsd14 trên đầu, ảnh chọn i-npc-action-normal trên NPC đang chọn; chạm vào thì mở <see cref="NpcDialog"/>.</item>
  > <item>Cổng (sqii + sqij): vòng xoáy 9206, tên vàng.</item>
  > <item>Quái (com.mh.sqkf + sqkg): client tự sinh trên lớp 3 của lưới và cho đi lại (<see cref="MobWalker"/>);
  > boss đứng ở ô của atlas.</item>
  > </list>
  > Client không nối server: mọi dữ liệu là Resources/MapEntities.json (<see cref="MapEntityArt"/>).
- `public const int NpcFontSize = 14, MobFontSize = 12;` (dòng 24)
  > Phông tên NPC sqey.p = chelthmsd14, tên quái sqey.o = chelthmsd12 (jadx sqey). [Đo code]
- `public const int NameLine = 20;` (dòng 26)
  > Cao dòng tên (như tên nhân vật, docs/app/character-sprites.md#tên-và-thẻ). [Đo ảnh]
- `public static readonly Color32 Gold = new Color32(255, 215, 0, 255);` (dòng 28)
  > Color.GOLD của libGDX (1, 0,843, 0).
- `const int MaxTicksPerUpdate = 2;` (dòng 30)
  > Tối đa 2 tick mỗi khung hình như vòng tick của game (com.mh.sqes, docs/app/events/06-map-mobs.md#đi-lại). [Đo code]
- `public const float MobSpeedScale = 0.75f;` (dòng 35)
  > Quái đi chậm hơn game một chút theo yêu cầu người dùng (30/11): 0,75 lần tốc độ d(2…4) của sqkg.a. Không phải số của
  > game; đặt 1 để về đúng game.
- `public MapEntityLayer(RectTransform world, RectTransform overlayParent, MapData map, float unit)` (dòng 52)
  > <param name="world">Nút "World" của MapView (gốc trên-trái bản đồ).</param>
  > <param name="overlayParent">Nơi đặt hộp thoại NPC (trên HUD): gốc của màn.</param>
- `Vector2 drop = new Vector2(0, -MapEntityDraw.Drop * unit);` (dòng 63)
  > NPC, cổng và quái vẽ sau lớp ô: Hương Lão trên s0s đè lên cỏ và hoa của ô (hoa hồng sau tay), quái trên g1/c2 đè lên
  > mép cỏ. Nhân vật MapView tạo sau cùng nên đè lên hết. [Đo ảnh]
  > Lớp vật vẽ thấp hơn lớp ô MapEntityDraw.Drop (7) đơn vị (Frida: sqkf.a_ nhận y = −camera + 7); toạ độ con giữ đúng
  > A, B của game. [Đo Frida]
- `public static RectTransform OverlayRoot(Transform from)` (dòng 87)
  > Gốc để đặt hộp thoại trên HUD: cha của nút "Viewport" của <see cref="WorldScreen"/> (HUD là anh em đứng sau nó); không
  > có thì canvas gốc.
- `public int PlayerLevel` (dòng 102)
  > Cấp nhân vật (sqcc.M) để tô tên quái (<see cref="MobNameColor"/>).
- `public void Update(float now)` (dòng 113)
  > Gọi mỗi khung với thời gian chạy (giây): đếm tick 40 ms, cho quái đi và chạy hoạt ảnh.
- `public void Talk(NpcView npc)` (dòng 131)
  > Chạm NPC: chọn nó (ảnh chọn trên đầu) và mở hộp thoại lời chào — lối tắt của bản offline. Game chọn đích bằng
  > sqlp.o() (0x127dea0) theo khoảng cách giữa nhân vật và NPC/quái/người chơi, ghi sqlp.H (0x1284b48); ngưỡng
  > chưa đọc (docs/app/map-entities.md, Còn mở).
- `void SpawnMobs(RectTransform parent)` (dòng 145)
  > Quái của bản đồ: đúng ô và thứ tự server gửi trong s2c/43 0.0.7 (spawns); bản đồ chưa bắt gói đó thì xáo các ô 2.
  > Boss của atlas đứng yên ở ô của nó.
- `void PutText(Text t, float x, float top) =>` (dòng 187)
  > Đặt chữ: giữa <paramref name="x"/>, đỉnh dòng ở <paramref name="top"/> (đơn vị client).
- `if (texture != null) img.rectTransform.sizeDelta = new Vector2(texture.width, texture.height) * (FxView.PixelScale * unit);` (dòng 199)
  > Ảnh sqh là bản ×2 của cỡ ghi trong bảng (36 × 36, 25 × 25): vẽ nửa cỡ.
- `public sealed class NpcView` (dòng 204)
  > Một NPC: hình thở, tên, ảnh chọn, vùng chạm.
- `public readonly int Left, Top, CenterX;` (dòng 214)
  > Góc trên-trái hộp và giữa, đơn vị client.
- `Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));` (dòng 237)
  > Vùng chạm phủ hộp vẽ (nửa cỡ).
- `public sealed class GateView` (dòng 270)
  > Một cổng loại 0: biển gỗ com.mh.sqfu (ảnh gate.png 192 × 96, vẽ nửa cỡ) sát mép bản đồ, tên trắng trên tấm
  > biển (<see cref="PortalPlacement"/>). Ảnh điện thoại 30/11 (captures/mob1-2026-11-30/m1-signpost-cam0-230.png): biển
  > "Cổ Phong" ở M1 có A = 0, mũi tên chỉ trái; Frida: A = 0, B = 480, C × D = 96 × 48 (đỉnh vẽ 487 sau MapEntityDraw.Drop, ảnh đo 488). Vòng xoáy 9206 (sqij) là của loại 1 (gói Map không gửi).
- `public sealed class MobView` (dòng 303)
  > Một quái (hay boss đứng yên). Hình: tấm đi bộ mapSprite + 8 (sqdw.a(kh.i + 8), 0xf10ea4; 2 động tác như nhau,
  > neo trên-trái), thiếu thì quả cầu theo hệ 9000 + hệ (0xf10cec; như game 1.0.3 trên ảnh g1/c2), vẽ ở (A, B + 3) và lật
  > khi đi sang phải (tấm vẽ quay trái; video mob1). Nhãn: hộp tối, ô hệ, tên (<see cref="MobLabel"/>).
- `Sprite plate = layer.art != null ? layer.art.NinePatch(layer.art.labelPlate, MobLabel.BoxInset) : null;` (dòng 336)
  > NinePatch com.d.sqk.az = ui/dim_plate.png, lề 4 (MobLabel.BoxImage). [Đo code + Frida]
- `public MapEntityArt.Mob Kind => kind;` (dòng 364)
  > Loại quái (tên, cấp: thẻ mục tiêu "tên lv cấp", MapView.Attack.cs).
- `name.rectTransform.anchoredPosition = new Vector2(textLeft, CharacterLabel.TextRaise) * layer.unit;` (dòng 392)
  > font.a(g, tên, trái + ô hệ, đỉnh hộp, 8): đỉnh dòng ở đỉnh hộp, căn trái (0x1052628). [Đo code]

## Runtime/UI/Screens/World/MapEntityArt.cs

- `public sealed class MapEntityArt : ScriptableObject` (dòng 14)
  > Hình và dữ liệu để vẽ NPC, cổng và quái trên bản đồ (docs/app/map-entities.md): mọi tấm của GameAssets/npcs và
  > GameAssets/mobs (ảnh + .fx số + 9), vòng xoáy cổng 9206, dấu hỏi nhiệm vụ, ảnh chọn NPC, phông tên, và
  > MapEntities.json (NPC → tấm, ảnh chân dung, lời chào; quái và boss của từng bản đồ).
  > Sinh bằng npm run export:entities (src/cli/export-map-entities.ts), không sửa tay.
- `[Serializable]` (dòng 45)
  > NPC như s2c/11 gửi (tấm p, chân dung q) và lời chào s2c/57 đã bắt (hay "Xin chào" + OK).
- `public int element = -1;` (dòng 62)
  > Byte hệ của s2c/43 (0 Hỏa, 2 Lôi, 4 Thủy), −1 chưa biết.
- `public int mapSprite = -1;` (dòng 64)
  > Tấm bản đồ sqkh.i = sqkh.a(e) = 100000 + 10·e (e của s2c/43 0.0.7, 0x1069828; Frida); tấm đi bộ là số này + 8. −1 chưa biết.
- `public Mob[] spawns = new Mob[0];` (dòng 75)
  > Quái một khu, đúng thứ tự và ô (cột, hàng) server gửi trong s2c/43 0.0.7; rỗng khi chưa bắt.
- `public Sprite NinePatch(Texture2D texture, int inset)` (dòng 108)
  > Ảnh NinePatch của libGDX (new NinePatch(TextureRegion, l, r, t, b), qua com.d.sqr) thành Sprite cắt 9 mảnh
  > với lề <paramref name="inset"/> điểm ảnh; đặt Image.type = Sliced và pixelsPerUnitMultiplier = 1/unit để lề là
  > <paramref name="inset"/> đơn vị stage như game (ảnh x1 vẽ 1 điểm ảnh = 1 đơn vị). Null khi thiếu ảnh.
- `public FxSheet Fx(int id)` (dòng 119)
  > Tấm .fx đã đọc của ảnh <paramref name="id"/>; null khi không có hay hỏng.

## Runtime/UI/Screens/World/MapView.Attack.cs

- `sealed partial class MapView` (dòng 15)
  > Nút chém và mục tiêu trên bản đồ (<see cref="MapAttack"/>; docs/app/events/06-map-mobs.md#tấn-công): bấm chém thì nhân vật
  > chạy động tác 2 (trạng thái 4) tại chỗ; hộp đánh chạm quái thì đó là trận: quái dừng (sqkf.m ≠ 0, kf.b(1)) và báo
  > <see cref="FightStarted"/>, chỗ game gửi c2s/15 (mobId, 1) rồi chờ s2c/22. Quái đang chọn có dấu iconfocus trên nhãn.
- `public event Action<int> FightStarted;` (dòng 18)
  > Chém trúng quái (chỉ số trong <see cref="MapEntityLayer.Mobs"/>): chỗ gửi c2s/15 và mở màn trận.
- `public int Target { get; private set; } = -1;` (dòng 21)
  > Quái đang chọn (sqlp.I), −1 khi chưa chọn.
- `public MapEntityLayer.NpcView TargetNpc { get; private set; }` (dòng 23)
  > NPC đang chọn (sqlp.H) bằng nút đổi mục tiêu, null khi không có.
- `public string TargetLabel` (dòng 25)
  > Chữ thẻ mục tiêu như sqlp.L (sqlp.j() 0x1279d7c): quái "tên lv cấp", NPC tên, không có thì rỗng.
- `public int Fighting { get; private set; } = -1;` (dòng 36)
  > Quái đang trong trận (đứng yên), −1 khi không có.
- `bool manualTarget;` (dòng 39)
  > Mục tiêu chọn bằng nút đổi mục tiêu: giữ, không để tự chọn bỏ (cách game bỏ chọn món này: Còn mở).
- `(float left, float top, float width, float height) attackBox;` (dòng 41)
  > Hộp đánh sqlp.n đặt lúc bấm chém (giữ nguyên suốt 9 tick, Frida 30/11).
- `public bool Attack()` (dòng 57)
  > Bấm chém (phím FIRE −5). Không chém được (trên không, trên thang, đang chém) thì false; bấm lại trong lúc chém bị bỏ qua
  > (Frida 30/11 press2.out: bấm ở tick 3 không có lần chém thứ hai). Đang chạy thì dừng và chém ngay (j 1 → 4). Hộp đánh đặt
  > trước mặt lúc bấm; mỗi tick của lần chém, quái nào chạm hộp thì vào trận (<see cref="CheckAttackHit"/>).
- `void CheckAttackHit()` (dòng 71)
  > Mỗi tick của trạng thái 4, sqir.e_() so hộp đánh với hitbox từng quái rồi thách đấu con được chọn (Frida 30/11 gate1.out:
  > sqpm.a gọi mỗi ~40 ms suốt lần chém). Nên quái đi vào hộp giữa chừng cũng vào trận.
- `public bool PoseAttack(int ticks)` (dòng 81)
  > Chém rồi chạy <paramref name="ticks"/> tick (tối đa hết bảng − 1) và vẽ bước đó: dùng cho ảnh mock.
- `public MoveState PoseJump(int ticks)` (dòng 93)
  > MOCK (UiMock "jump:N"): bấm nhảy rồi chạy <paramref name="ticks"/> tick và vẽ tư thế của tick đó (nhảy động tác 3,
  > rơi và chạm đất động tác 4, bước theo số tick đã ở trạng thái như bảng JumpUp / FallDown). Trả trạng thái lúc chụp.
- `public int SwitchTarget()` (dòng 124)
  > Nút đổi mục tiêu (sqlp.i(), <see cref="MapAttack.NextTarget"/>): NPC (sqjn.a == 2) rồi quái, món kế tiếp trong khung camera
  > thu vào 10. Toạ độ NPC là sqjn.d, e = góc trên-trái hộp chỗ đứng của s2c/11 đổi sang client (<see cref="MapAttack.NpcSwitchPoint"/>);
  > quái là A, B. Game còn xét người chơi khác (trước NPC) và đồ rơi (sau quái); Unity chưa có hai loại này.
- `w.Speed = 0;` (dòng 151)
  > sqkg.a: kf.b() ≠ 0 thì quái chỉ kẹp trong bản đồ, không đi (kf.b(1) ở 0xf24870). Tốc độ 0 làm đúng việc đó.
- `public void EndFightAfter(float seconds) => fightUntil = Time.unscaledTime + seconds;` (dòng 156)
  > Offline không có trận: thả quái sau <paramref name="seconds"/> giây (WorldScreen gọi sau thông báo "Vào trận").
- `public void EndFight()` (dòng 159)
  > Hết trận (offline: sau thông báo): quái đi tiếp với tốc độ cũ.
- `void UpdateTarget()` (dòng 170)
  > Mỗi khung: tự chọn quái gần (sqlp.o(), <see cref="MapAttack.AutoSelect"/>) và kiểm tra trúng đòn khi đang chém.
- `void PlaceFocus()` (dòng 185)
  > Dấu iconfocus (ảnh 65 × 47, bản ×2 → 32,5 × 23,5 đơn vị; đo trên ảnh 30/11 s11.png ~67 × 45 điểm ảnh = 31 × 21) giữa ngang
  > hộp nhãn, đỉnh nhọn cách đỉnh nhãn ~9 đơn vị (s11: 19 điểm ảnh). Dấu nhấp nhô lên xuống (s0: 37 điểm ảnh = 17 đơn vị), nhịp
  > chưa đo: Unity vẽ đứng yên ở chỗ s11. Code vẽ trong sqkf.a_(g, x, y) (0x104e4a0, đọc sqh.q ở 0x1050464). [Đo ảnh. Còn mở: toạ
  > độ trong code và nhịp nhấp nhô, xem docs/app/events/06-map-mobs.md#tấn-công]
- `float labelTop = w.B + MobLabel.LabelOffset - MobLabel.Height / 2 + MapEntityDraw.Drop;` (dòng 207)
  > Đỉnh nhãn như MobLabel.Box (B + J − O/2), cộng MapEntityDraw.Drop vì dấu nằm ở world, không trong nút Mobs (đã hạ 7).

## Runtime/UI/Screens/World/MapView.cs

- `sealed partial class MapView` (dòng 18)
  > Vẽ bản đồ server gửi trong gói Map (<see cref="MapData"/>): màu xoá màn đen, nền xa, nền gần, lớp hình ô, tên NPC và cổng,
  > nhân vật. Toạ độ ở đây là đơn vị client của game gốc (ô 48, stage cao 500), nhân <see cref="Scale"/> ra đơn vị giao diện.
  > Đo trên ảnh chụp M1 (s0s, o1/q2, ct1/c8; camera tìm bằng so ảnh với lớp ô): ô ảnh 96 px vẽ thành 48 đơn vị (như
  > nhân vật vẽ ×0,5), camera dừng ở mép bản đồ, nền gần vẽ ×0,5, bám đáy màn và trôi ~0,29 quãng camera đi ngang.
  > Nền xa đọc trong code (<see cref="FarTop"/>): đứng yên trên màn, không trôi. Lớp loại ô và lớp 3 không vẽ.
- `const float PictureScale = 0.5f;` (dòng 22)
  > Ảnh nền là bản ×2 như tileset: vẽ ở nửa cỡ.
- `const float NearDrift = 0.29f;` (dòng 24)
  > Nền gần trôi 0,29 quãng camera đi ngang (đo: camera 524 → lệch 146, 776 → 230).
- `static readonly Color Clear = Color.black;` (dòng 30)
  > Màu xoá màn của game: sqla.k() (0x10d9bb0) và sqla.show() (0x10d51f8) gọi glClearColor(0, 0, 0, 1). Bộ vẽ bản đồ
  > com.mh.sqt.b(sql, int, int) (0x726218) không tô gì ngoài vùng bản đồ: chỗ nào nền xa, nền gần và lớp ô không phủ thì
  > thấy màu đen này (kể cả dưới đáy bản đồ). [Đo code]
- `static readonly Color Sky = new Color32(109, 190, 212, 255);` (dòng 36)
  > Dải trời trên cùng: sqt.b tô fillRect(0, 0, rộng stage, sqt.l) bằng sqks.a(sqt.m, sqt.s), sqt.l = cao stage − 590 khi
  > stage cao hơn 600 (không thì 0), sqt.m = điểm ảnh trên-trái của nền xa (sqt.a() 0x722558…0x723364). Stage của bản này
  > cao 500 nên dải này không hiện. Màu dự phòng khi ảnh không đọc được điểm ảnh: hàng trên của nền xa 10019. [Đo code]
- `public Vector2 Camera;` (dòng 40)
  > góc trên-trái khung nhìn, đơn vị client
- `public Vector2 Feet;` (dòng 41)
  > chân nhân vật, đơn vị client
- `public readonly PlatformBody Body;` (dòng 43)
  > Thân vật lý của nhân vật (null khi bản đồ không có lưới ô).
- `public readonly MapEntityLayer Entities;` (dòng 50)
  > NPC, cổng và quái của bản đồ (MapEntities.cs).
- `SetBackdropTint(DayNight.BackdropTint(System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), HudPrefs.TimeOfDay, true));` (dòng 71)
  > Giờ UTC+7 cố định (sqtp.c), cài đặt "Thời gian" (time_of_day), cờ bậc tài nguyên bật (ảnh 1.1.2 lúc 22:58 có nhuộm đêm).
- `Entities = new MapEntityLayer(world, MapEntityLayer.OverlayRoot(viewport), map, Scale);` (dòng 89)
  > NPC, cổng (hình + tên) và quái: MapEntities.cs (docs/app/map-entities.md).
- `Body = new PlatformBody(layout, Feet.x, Feet.y);` (dòng 95)
  > Game đặt nhân vật ở chỗ gói Map nói rồi cho rơi (M7, M24: y = 5; M15: y = 32).
- `for (int i = 0; i < 500 && !Body.Grounded; i++) Body.Step(0, false);` (dòng 97)
  > Vào bản đồ thì đứng xuống đất ngay (không cho xem cảnh rơi lúc mở màn).
- `public static readonly Vector2 MapAnchorLeft = new Vector2(89, 142), MapAnchorRight = new Vector2(97, 142);` (dòng 117)
  > Neo khung nhân vật trên bản đồ, đọc trong code (sqjl.a → sqlp.a_ → sqci.a; docs/app/character-sprites.md#neo-trên-bản-đồ):
  > góc trên-trái khung ở (m.a + d(−17 + am), m.b + 10 + ai) với hitbox 25 × 48 có góc trên-trái (m.a, m.b) = (X − 12,5,
  > mặt đất − 48), ai = −33, am = −4 khi quay trái, +2 khi quay phải. Vậy khung ở mặt đất − 71, và cách giữa hitbox −44,5
  > (quay trái) hoặc −35,5 (quay phải, khung lật). Tính ra điểm ảnh của khung (×2): (89, 142) và (168 − 71, 142) = (97, 142).
  > Đáy thân (điểm ảnh 164) vì thế nằm dưới mặt đất 11 đơn vị: chân lún vào nền như trong game.
- `public void ShowHero(CharacterRecord character, CharacterOptionSet options)` (dòng 120)
  > Nhân vật của mình: năm lớp, hiệu ứng vũ khí, tên CYAN và thẻ sứ quân (sqlp.b, docs/app/character-sprites.md#tên-và-thẻ).
- `public void Move(float seconds, int dir, int vertical, bool jump) => Move(seconds, dir, vertical, jump, jump || vertical < 0);` (dòng 133)
  > Cho nhân vật đi <paramref name="seconds"/> giây theo phím (<paramref name="dir"/> −1, 0, 1; <paramref name="jump"/> vừa bấm
  > nhảy; <paramref name="vertical"/> −1 giữ lên, 1 giữ xuống để leo thang hoặc bay), rồi chọn tư thế như game: đứng động
  > tác 0, chạy động tác 1, nhảy động tác 3, rơi và chạm đất động tác 4, thang động tác 5 (bám thang bước 1-2-3-1-2-3, leo
  > bước 1-2-3 mỗi tick khi đang bấm, đứng yên trên thang thì giữ bước, rời thang bước 0).
- `public void Move(float seconds, int dir, int vertical, bool jump, bool upHeld)` (dòng 136)
  > Như trên; <paramref name="upHeld"/>: phím lên hoặc nút nhảy còn giữ (cờ sqcf.e[0], xem PlatformBody.Update).
- `hero.Play(CharacterMotion.LadderMotion, CharacterMotion.Single(Body.LadderStep), false);` (dòng 149)
  > Bước = sqcq.g[l][o] theo hoạt ảnh thang của thân: bám và leo hàng g[1] (1, 2, 3, …), rời thang g[0] (0).
- `case MoveState.Attack: ShowAttackPose(); break;` (dòng 155)
  > chém: động tác 2, bước theo tick của thân (MapView.Attack.cs)
- `sealed class Backdrop` (dòng 164)
  > Một ảnh nền lặp ngang: vài bản ảnh đặt cạnh nhau rồi dời theo camera, nên không cần ảnh đặt Wrap Mode = Repeat
  > (ảnh import dạng Sprite, kẹp mép) và không sửa texture dùng chung lúc chạy.
- `public Vector2 Size => texture == null ? Vector2.zero : new Vector2(texture.width, texture.height) * PictureScale;` (dòng 180)
  > Cỡ vẽ (đơn vị client) của một bản ảnh.
- `public void Place(float viewWidth, float top, float drift, float scale = 1)` (dòng 183)
  > Vẽ phủ bề ngang <paramref name="viewWidth"/>, mép trên ở <paramref name="top"/>, đã trôi <paramref name="drift"/> (đơn vị client).
- `const float ViewBottomBar = 0;` (dòng 213)
  > Cao khung camera = sqfr.f (cao stage), trừ sqfh.a (21, thanh đáy) chỉ khi sqag.g (sqt.a() 0x71f1d8). sqag.g chỉ được gán
  > false trong clinit của com.mh.sqag (0x7951fc), không hàm nào khác gán (quét mọi SetStaticBooleanField của 8 lớp có
  > nhắc tên com.mh.sqag), nên khung camera cao đúng bằng stage. [Đo code]
- `const float BelowMap = 110;` (dòng 221)
  > B của sqjf.a(y, D, h, B, h/2) (0xfdb470: y &gt; D − h + B thì y = D − h + B, không thì y &lt; −h/2 thì y = −h/2): B =
  > sqjf.a(sqo.g, …) = 110 khi com.tlgdx.twelvelord.sqo.g false (0xfdaee0). sqo.g = OrientationPolicy.b() (sqo.e5 0x25b5af4
  > truyền thẳng vào sqo.a(Z, II)) = cờ tĩnh OrientationPolicy.e (0x25df3c4), cũng là đối số của
  > OrientationControl.allowPortrait(e) (0x25e025c), mà AndroidLauncher dịch thành setRequestedOrientation(e ? 7 : 6): e true
  > là chơi dọc. Chơi ngang thì e = false, B = 110 (chơi dọc B = max(0, sqag.a(h)) + 140). [Đo code]
- `const float MapHeightTrim = 0;` (dòng 228)
  > D = sqfk.D của sqt = cao bản đồ: lúc vào bản đồ sqir.J (0xee3c40) dựng com.mh.sqss(ảnh, lưới, 48, 48) (0xee9eec, hàm
  > dựng Java: D = số hàng × 48, C = số cột × 48) rồi gọi sqt.j(sqss.m()) (0xeebe70) và sqt.k(sqss.n()) (0xeec454); sqfk.k
  > gán D, sqfk.n() trả D. Vậy camera xuống quá đáy bản đồ tối đa 110. Ảnh M1 s0s (31/10, bản game cũ) dừng ở đáy map, khác
  > bản 1.1.2. [Đo code]
- `public void Follow()` (dòng 235)
  > Camera như com.mh.sqt.a(sqno) mỗi tick (0x72e6bc, kẹp dọc ở 0x733810): mép trái khung = m.a − (rộng &gt;&gt; 1), mép trên
  > = m.b − (cao &gt;&gt; 1) (sqt.n = sqmh(c &gt;&gt; 1, d &gt;&gt; 1), 0x720d20); không trễ, không vùng chết. Ngang: quá phải thì
  > kẹp C − rộng, rồi âm thì 0. Dọc: sqjf.a như trên, xét cận dưới trước. [Đo code]
- `public void Look(Vector2 center)` (dòng 252)
  > Đặt tâm khung nhìn vào <paramref name="center"/> (đơn vị client), kẹp trong bản đồ.
- `public void SetBackdropTint(int rgb)` (dòng 264)
  > Nhuộm ảnh nền như sql.b(sqt.s) trước khi vẽ nền trong sqt.b (0x726218): <paramref name="rgb"/> là 0xRRGGBB của
  > <see cref="DayNight"/>, −1 là không nhuộm. Mặc định theo giờ máy lúc mở bản đồ.
- `static Color? TopLeftPixel(Texture2D t)` (dòng 273)
  > Điểm ảnh trên-trái của ảnh (sqx.a đọc điểm ảnh đầu tiên); null khi ảnh không đọc được.
- `static float FarScale(float stageHeight) => stageHeight >= 601 ? stageHeight / 600f : 1;` (dòng 288)
  > Nền xa là com.mh.sqt.e, ảnh nền thứ nhất của gói Map (sqir.J 0xee42f4 dựng sqt từ sqjh.f; ảnh thứ hai sqjh.g thành
  > đối tượng squ, nền gần). sqt.a() (0x71db58) tính một lần: hệ số s = sqos.a(cao stage) (0x172797c: cao ≥ 601 thì
  > cao/600, không thì 1), rộng f = round(rộng ảnh·s), cao g = round(cao ảnh·s), y đáy j = sqos.a(sqt.a(600, cao ảnh),
  > cao stage, s) = cao stage − round((634 − cao ảnh)·s) (sqt.a(int, int) 0x72457c = a + b − 634; sqos.a(int, int, float)
  > 0x1727d28 = b − round((600 − a)·s)), số bản k phủ đủ rộng stage. sqt.b(sql, 0, 1) (0x726218) vẽ k bản ở (i·f, j) neo
  > trái-dưới (0x24), không cộng camera: nền xa đứng yên trên màn, mép trên ở cao stage − round(634·s) (stage 500: −134).
  > [Đo code]
- `static float FarTop(float stageHeight, float pictureHeight, float scale) =>` (dòng 291)
  > Mép trên nền xa (đơn vị client từ mép trên màn), xem <see cref="FarScale"/>.
- `UpdateTarget();` (dòng 300)
  > chọn quái khi chạm, dấu iconfocus (MapView.Attack.cs)
- `near.Place(view.x, view.y - near.Size.y, Camera.x * NearDrift);` (dòng 307)
  > Nền gần bám đáy màn, không trôi dọc: ở ba ảnh M1 với camera y 520, 568, 604, mép trên đều ở 500 − 528 = −28.

## Runtime/UI/Screens/World/NpcDialog.cs

- `sealed class NpcDialog` (dòng 12)
  > Hộp thoại NPC (lời chào s2c/57: tên NPC, lời, các dòng; docs/app/events/14-npc.md#hộp-thoại), như
  > com.g.e.sqey (cha com.g.h.sqg) mà sqlf.a(String, String, Array) (0x1163eb0) mở. Bố cục:
  > <see cref="NpcDialogLayout"/> (đọc code 30/11). Client offline: chọn dòng nào cũng chỉ đóng hộp, không gửi c2s/57.
- `public const int NameLine = 22, TextLine = 20;` (dòng 19)
  > Cao dòng sqey.J.b() (regular18) và sqey.I.b() (regular16): com.a.sqd.b() (0x6c84fc) =
  > (int)(BitmapFont.getLineHeight() · 1,2) với phông msdf. Frida 30/11 (mapentities.js): getLineHeight() của J = 18,75
  > → 22, của I = 16,67 → 20. [Đo code + Frida]
- `public const float NameSize = 18, TextSize = 16, ButtonText = 16;` (dòng 21)
  > Cỡ chữ theo bảng phông com.mh.sqey (jadx): J = "regular18", I = "regular16", nút sqey.r = "chelthm16".
- `static readonly Color TextColor = Color.black;` (dòng 23)
  > Chữ tên và lời: Color.BLACK (0x2b2e30c, 0x2b2f30c), rồi trả Color.WHITE. [Đo code]
- `public const int BoxInset = 8;` (dòng 28)
  > Hộp NinePatch com.d.sqk.aC = ui/npc_talk_box.png lề 8 (sqk.b 0x241991c: chuỗi pool 0x28f56, trường
  > "aC" pool 0x1ce90, sqr(…, 8) 0x2436034; Frida: ảnh 24 × 24, lề 8, màu trắng). [Đo code + Frida]
- `public const int ButtonInset = 14;` (dòng 33)
  > Nút: NinePatch com.d.sqk.ab = ui/btn_blue.png (thường), ac = ui/btn_blue_pressed.png (bấm), lề 14
  > (chuỗi pool 0x28cbb…; Frida: 124 × 40 và 105 × 40, lề 14). [Đo code + Frida]
- `readonly Font bold, regular;` (dòng 38)
  > chelthm (đậm) và chelthm_regular của HudArt; null thì dùng phông chung.
- `Image catcher = UiKit.Image("Catcher", root, new Color(0, 0, 0, 0));` (dòng 53)
  > Chạm ra ngoài: com.g.h.sqh.clicked (0x30451c0) → sqg.a() (0x3047830) → hide(), rồi báo người nghe (z()). [Đo code]
- `public static void Clear(Transform parent)` (dòng 62)
  > Bỏ hộp thoại của bản đồ trước: nó nằm ở gốc màn, không trong nút bản đồ, nên không bị xoá cùng bản đồ.
- `public string[] Options { get; private set; } = new string[0];` (dòng 77)
  > Nhãn các nút đang hiện (để test và mock).
- `content = UiKit.Stretch(UiKit.Node("Content", root));` (dòng 88)
  > Phủ màn, y hướng lên từ đáy như libGDX. Hộp neo theo tỉ lệ bề rộng (g = 0,2·W, h = 0,6·W), hàng nút neo giữa đáy, nên
  > đúng cả khi canvas đổi cỡ sau khi mở (mock chụp ở cỡ khác). Phần lẻ của (int) trong sqey.layout (≤ 1 đơn vị) bỏ qua.
- `Image panel = Patch("Box", box, art != null ? art.talkBox : null, BoxInset);` (dòng 114)
  > sqey.draw (0x2b2c9cc): sqg.draw (nút), chân dung sqey.a(Batch, float) (0x2b2d470), rồi NinePatch aC đè lên đáy chân
  > dung, rồi tên và lời. [Đo code]
- `Text name = Label("Name", box, npc.name, NameSize, TextAnchor.UpperLeft, false, TextColor);` (dòng 118)
  > Tên: J.a(…, g + 20, đỉnh − 20, 8) — căn trái, đỉnh dòng 20 dưới đỉnh hộp.
- `for (int i = 0; i < lines.Length; i++)` (dòng 121)
  > Lời: I.a(…, g + 20, đỉnh − 20 − J.b(), i = h − 40, 1) — căn giữa trong bề rộng i, mỗi dòng I.b().
- `for (int i = 0; i < n; i++)` (dòng 136)
  > Nút i: x = (W − f)/2 + 16 + 120·i với f = 32 + 120·n, tức tính từ giữa màn −f/2 + 16 + 120·i.
- `Image outer = Patch("Option " + i, content, art != null ? art.button : null, ButtonInset);` (dòng 143)
  > Rectangle(x, 0, 114, 114) trong ScrollPane (0, sqg.b() = 2, W, 114).
- `Image Patch(string name, Transform parent, Texture2D texture, int inset)` (dòng 163)
  > Ảnh NinePatch cắt 9 mảnh, lề <paramref name="inset"/> đơn vị stage; thiếu ảnh thì ô trắng.
- `Text Label(string name, Transform parent, string text, float size, TextAnchor align, bool heavy, Color color)` (dòng 178)
  > Chữ chelthm (<paramref name="heavy"/>) hay chelthm_regular; thiếu HudArt thì phông chung, đậm bằng FontStyle.
- `void Put(RectTransform rt, float x, float y, Vector2 size)` (dòng 191)
  > Đặt góc dưới-trái ở (x, y) đơn vị stage tính từ góc dưới-trái màn (y lên, như libGDX), cỡ <paramref name="size"/>.

## Runtime/UI/Screens/World/TileLayer.cs

- `[RequireComponent(typeof(CanvasRenderer))]` (dòng 12)
  > Một lớp ô của bản đồ vẽ bằng một mesh: mỗi ô có mã khác 0 là một hình vuông lấy ô (mã − 1) của tileset 96 px.
  > Gốc ở góc trên-trái (pivot 0, 1), y hướng xuống theo hàng. Toạ độ UV lùi vào nửa điểm ảnh để lọc bilinear không
  > lấy màu ô bên cạnh.
- `public void Show(byte[] layer, int rows, int cols, Texture2D texture, float cellSize)` (dòng 23)
  > Vẽ lưới <paramref name="layer"/> (rows × cols mã) với mỗi ô rộng <paramref name="cellSize"/> đơn vị giao diện.

## Runtime/UI/Screens/World/WorldScreen.Attack.cs

- `public sealed partial class WorldScreen` (dòng 8)
  > Nút chém trên màn bản đồ (MapView.Attack.cs, docs/app/events/06-map-mobs.md#tấn-công). Trúng quái thì game gửi c2s/15
  > (mobId, cờ 1), server trả s2c/22 sau ~2,5 s và mở màn trận (màn VS rồi bàn cờ). Client chưa có màn trận: dừng ở đây với
  > thông báo "Vào trận", quái đứng yên trong lúc đó rồi đi tiếp.
- `const float FightNotice = 2f;` (dòng 11)
  > Thời gian thông báo và giữ quái đứng (giây), bằng thời gian toast mặc định.
- `public bool PoseAttack(int ticks) => view != null && view.PoseAttack(ticks);` (dòng 14)
  > MOCK (UiMock "attack:"): bấm chém rồi chạy <paramref name="ticks"/> tick, dừng ở bước đó để chụp. False khi không chém được.
- `public Games.Core.World.MoveState PoseJump(int ticks)` (dòng 17)
  > MOCK (UiMock "jump:N"): nhảy rồi dừng sau N tick để chụp tư thế.
- `free = true;` (dòng 21)
  > Dừng vật lý sau khi đặt tư thế (như camera đặt tay): Update không cho nhân vật rơi tiếp trước lúc chụp.
- `public int MockSwitchTarget() => view != null ? view.SwitchTarget() : -1;` (dòng 26)
  > MOCK (UiMock "attack-target"): như bấm nút đổi mục tiêu một lần; trả chỉ số quái được chọn (−1 khi không có).
- `void SyncTarget()` (dòng 31)
  > Thẻ mục tiêu góc trên-trái theo mục tiêu đang chọn (WorldHud.ShowTarget, chữ như sqlp.L).
- `Toast("Vào trận", FightNotice);` (dòng 42)
  > HOOK trận: nối server thì gửi c2s/15 (mobId của quái, 1) ở đây và chờ s2c/22 (05-battle.md#c2s-15).

## Runtime/UI/Screens/World/WorldScreen.cs

- `public sealed partial class WorldScreen : UiScreen` (dòng 16)
  > Màn trong game: vẽ bản đồ từ gói Map của server (<see cref="Enter"/>). Khi chưa nhận gói nào (client chưa nối
  > server) màn đọc gói Map dựng sẵn Resources/OfflineMap.bytes (M1, npm run export:maps), nên luôn có
  > bản đồ; gói của server tới sau thì thay. Joystick hoặc phím trái/phải cho nhân vật chạy, nút nhảy (Space, K, hoặc đẩy
  > joystick lên) để nhảy; đứng ở thang thì lên/xuống để bám và leo, trên thang sang ngang thì bước ra (<see cref="PlatformBody"/>);
  > camera bám nhân vật như game.
- `int stickSector = -1;` (dòng 22)
  > Cung joystick của khung trước (sqct.C), −1 là không đẩy. Joystick của game là joystick số (<see cref="StickSectors"/>):
  > vùng chết 0,2 bán kính núm, 8 cung, giữ cung cũ khi lệch chưa quá 8°.
- `static readonly float StickDead = (StickSectors.DeadZone - Games.Core.Controls.Stick.DefaultDeadZone) / (1 - Games.Core.Controls.Stick.DefaultDeadZone);` (dòng 27)
  > Vùng chết của game (0,2 bán kính núm) đổi sang thang của GameInput.Move: joystick ảo đã bỏ vùng chết riêng
  > (Stick.DefaultDeadZone) rồi giãn phần còn lại về 0–1, nên 0,2 bán kính thành (0,2 − 0,15)/(1 − 0,15).
- `hud.SwitchTarget += () => view?.SwitchTarget(); // nút đổi mục tiêu (WorldScreen.Attack.cs)` (dòng 45)
  > Ẩn Nón đổi trên máy: vẽ lại nhân vật trên bản đồ (mũ hay tóc).
- `hud.SwitchTarget += () => view?.SwitchTarget();` (dòng 45)
  > nút đổi mục tiêu (WorldScreen.Attack.cs)
- `public void Enter(byte[] mapPayload)` (dòng 59)
  > Gói Map (opcode 14) vừa nhận: đọc và vẽ bản đồ. Gọi được trước hoặc sau khi màn hiện. Gói hỏng thì ném
  > <see cref="FormatException"/> và giữ bản đồ cũ.
- `public void LookAt(Vector2? camera)` (dòng 66)
  > Đặt góc trên-trái camera (đơn vị client) thay vì theo nhân vật; null là theo nhân vật. Dùng khi so ảnh chụp.
- `public const string OfflineMap = "OfflineMap";` (dòng 74)
  > Gói Map dựng sẵn trong client, dùng khi server chưa gửi gói nào.
- `view.FightStarted += OnFight;` (dòng 92)
  > chém trúng quái: chỗ gửi c2s/15 (WorldScreen.Attack.cs)
- `MockWorld.Fill(hud.State, App.Character);` (dòng 93)
  > MOCK DATA: đồ, thư, chợ… giả khi chưa có server (Runtime/App/MockWorld.cs)
- `view.Layout();` (dòng 115)
  > Camera đặt tay (so ảnh chụp): không cho nhân vật đi.
- `bool busy = hud.WindowOpen || (view.Entities?.Dialog?.Open ?? false);` (dòng 120)
  > Cửa sổ HUD hoặc hộp thoại NPC đang mở: nhân vật đứng yên.
- `stickSector = StickSectors.Sector(move.x, move.y, stickSector, StickDead);` (dòng 123)
  > Joystick (hoặc phím mũi tên) thành bốn phím như sqct.f13: cung theo góc, phím theo bảng sqct.k.
- `int vertical = up ? -1 : (keys & StickSectors.Down) != 0 ? 1 : 0;` (dòng 128)
  > Giữ lên/xuống (sqcf.e[0], e[1]): leo thang, bay; vừa đẩy lên hoặc bấm nhảy: bám thang nếu đứng ở thang, không thì nhảy.
- `if (!busy && GameInput.Pressed(GameAction.Attack)) view.Attack();` (dòng 132)
  > nút chém / phím J (WorldScreen.Attack.cs)
- `SyncTarget();` (dòng 135)
  > thẻ mục tiêu góc trên-trái (WorldScreen.Attack.cs)

## Runtime/UI/Screens/World/Hud/HudArt.cs

- `public sealed class HudArt : ScriptableObject` (dòng 17)
  > Hình của HUD bản đồ và các cửa sổ mở từ HUD, tra theo đường dẫn trong GameAssets bỏ đuôi (ví dụ ui/hud_panel,
  > unclassified/iconmenu, ui/x1/btn_attack). Tên là tên ảnh game đọc trong com.mh.q.sqh (images.js,
  > captures/cc1-2026-11-29/sqh-images.txt) hoặc trong skin scene2d (thư mục ui/x1). Resources/HudArt.asset do script
  > scratchpad/agents/hudwork/hud-art.py sinh từ các chuỗi khoá trong mã thư mục Hud/, đừng sửa tay.
  > Ảnh trong ui/ và unclassified/ là bản CDN ×2 (2 điểm ảnh = 1 đơn vị stage); ảnh ui/x1 là ×1. <see cref="Density"/> trả
  > số điểm ảnh của một đơn vị stage, dùng để cắt 9 mảnh theo số của game (đơn vị gốc).
- `public static float Density(string key) => key != null && key.StartsWith("ui/x1/") ? 1 : 2;` (dòng 53)
  > Điểm ảnh trên một đơn vị stage: ảnh ui/x1 là 1, ảnh CDN (ui/, unclassified/) là 2.
- `public Sprite Sliced(string key, float left, float right, float top, float bottom)` (dòng 59)
  > Bản 9 mảnh của ảnh <paramref name="key"/> với lề trái/phải/trên/dưới theo đơn vị gốc của game (như NinePatch(l, r, t, b)
  > của libgdx), đổi sang điểm ảnh theo <see cref="Density"/>. Tạo một lần rồi giữ.
- `public Sprite Cell(string key, int count, int index)` (dòng 74)
  > Cắt ảnh dải ngang <paramref name="key"/> thành <paramref name="count"/> ô bằng nhau, lấy ô <paramref name="index"/>.

## Runtime/UI/Screens/World/Hud/HudChat.cs

- `sealed class HudChat` (dòng 14)
  > Nút chat com.g.t.sqci (Actor 44 × 44, ảnh iconchat) và khung chat nhỏ com.g.t.sqba (464 × 174, ẩn lúc đầu): nền
  > chat_mini_bg 9 mảnh (4, 4, 4, 4); nút kênh chat_channel_btn 9 mảnh (12, 12, 0, 0) chữ "Lân cận"; ô nhập chat_input_bg
  > 9 mảnh (6, 6, 0, 0), gợi ý "Nhập tin nhắn...", tối đa 100 ký tự; nút gửi chat_send 44; nút mở rộng chat_expand 36.
  > Hằng sqba: 4, 3, 10, 44, 44, 36, 76, 24, 8, 24. Hàng dưới xếp từ trái: lề 10, kênh 76, cách 6, ô nhập, cách 6, gửi 44,
  > lề 10 — cộng đúng 464 với ô nhập 312 đo trên 28-chat.png. Chỉ chạy trên máy: chưa gửi c2s/1174.
- `static readonly Color NameColor = Hu.Hex(0x9fd3ff), NearColor = Hu.Hex(0xd6d6d6);` (dòng 18)
  > Màu com.g.t.sqba (clinit 1665): o 9fd3ff = tên; sqba.a(kênh): 2 d6d6d6 (Lân cận), 3 ffb347, 4 8fe07a (Sứ quân, ảnh 28), 5 ff9ac1,
  > khác ff7a6e. Số kênh ↔ tên: com.mh.d.sqf.a(int) lúc chạy (0 Chung … 5 Hệ thống). [Đo code + Đo Frida]
- `Image outside = UiKit.Image("Outside", root, new Color(0, 0, 0, 0));` (dòng 36)
  > Khung chat 302…766 × 317…491 (đo 28-chat; mép trái gần trùng nút chat). Chạm ra ngoài khung thì đóng: [Còn mở], chưa đọc listener.
- `RectTransform view = Hu.Node(bg.transform, "Messages", 9, 5, 404, 110);` (dòng 44)
  > Danh sách dòng, mới nhất ở dưới: 311…708 × 322…432 (chữ dài xuống dòng ở ~706). [Đo-ảnh]
- `Image expand = Hu.Img(bg.transform, "Expand", "ui/chat_expand", 420, 7, 36, 36);` (dòng 65)
  > Nút mở rộng chat_expand 36 ở (722, 324): mở khung Trò chuyện (com.g.e.sqkb, chưa làm).
- `Image channel = Hu.Nine(bg.transform, "Channel", "ui/chat_channel_btn", 12, 12, 0, 0, 10, 130, 76, 24);` (dòng 69)
  > Hàng dưới, tâm y 459: kênh 76 × 24, ô nhập 312 × 42, gửi 44 × 44.
- `placeholder = new Color(0.75f, 0.75f, 0.75f, 1),` (dòng 78)
  > com.g.t.sqba: messageFontColor = Color.LIGHT_GRAY (Java) [Đo code]
- `Image open = Hu.Img(root, "ChatButton", "unclassified/iconchat", 304.6f, 438, 44, 44, Edge.BL);` (dòng 90)
  > Nút chat iconchat 44 ở (304,6; 438) (đo; sqci.g(W, H, …) đặt lúc chạy).
- `void Submit()` (dòng 113)
  > Gửi dòng đang gõ: rỗng thì báo "Chưa nhập nội dung chat." (com.g.t.sqbc), không thì thêm vào danh sách.
- `public const int MaxLines = 100;` (dòng 127)
  > Số dòng chat giữ lại trong khung (đặt tạm; game gốc chưa đo).
- `public void Add(string channel, string name, string text, Color? channelColor = null)` (dòng 133)
  > Thêm một dòng "[Kênh] tên: chữ" vào khung. Như ảnh 28: ba cột, chữ dài xuống dòng thụt vào dưới phần nội dung (sau
  > tên), cỡ chữ ~16, dòng cách ~16. [Đo-ảnh]
- `while (list.childCount >= MaxLines)` (dòng 136)
  > Giữ tối đa MaxLines dòng: bỏ dòng cũ nhất, để khung chat không lớn mãi khi nối chat của server.
- `t.lineSpacing = 0.88f;` (dòng 154)
  > dòng xuống trong cùng tin cách ~16 đơn vị

## Runtime/UI/Screens/World/Hud/HudCluster.cs

- `sealed class HudCluster` (dòng 14)
  > Cụm góc trên-phải com.g.t.sqfq (WidgetGroup, setBounds(W − 300, H − 150, 300, 150)): 4 nút tròn (Thư, Nạp, Menu,
  > Bản đồ), tên map, ô "Khu N", hàng sự kiện thu/mở được. Hằng của lớp (Java): c = 44 cỡ icon, d = 10 khoảng cách,
  > i = 40 cỡ nút tròn, j = 14, s = 10 lề phải, w = 0,25f thời gian trượt; chạm xử lý ở com.g.t.sqfr.touchDown
  > (native 0x390d584). Vị trí từng phần đo trên 00-map.png / 26-collapsed.png (±1 đơn vị) vì các Rectangle D…N của sqfq
  > chỉ tính lúc chạy. Mọi phần neo góc trên-phải (x ghi theo stage rộng 1068).
- `const float CollapseShift = 280;` (dòng 29)
  > Hàng thu lại thì trượt sang phải 280 = 5 × 54 + 10 (26-collapsed: mũi tên 764,6 → 1044,4). [Đo-ảnh]
- `Hu.Img(root, "NameBacking", "ui/x1/dim_overlay", 918, 22, 150, 28, Edge.TR);` (dòng 37)
  > Nền mờ sau tên map và ô Khu: đen trong suốt 918…1068 × 22…50 (ảnh tối đi ~0,42, khớp ui/x1/dim_overlay alpha 0,4).
  > [Đo-ảnh; tên ảnh: CÒN MỞ — com.g.t.sqfq tự vẽ, không có trong cây actor]
- `Round(root, "Mail", "ui/btn_mail", 718, a.mail);` (dòng 40)
  > Nút tròn vẽ 44 × 44 (hằng c = U = 44; phần đặc đo 42,7 khớp 86/88 của ảnh), bước 50, mép trên 14 (hằng j = 14):
  > thư 718, nạp 768, menu 818, bản đồ 868 (W − 350 … W − 200), tâm 740/790/840/890 × 36. [Đo-ảnh + hằng]
- `mailDot = Hu.Img(root, "MailDot", "ui/x1/badge_dot_red", 746.5f, 12.5f, 12, 12, Edge.TR).gameObject;` (dòng 45)
  > Chấm đỏ thư: tròn ~12 tâm (752,5; 18,5). [Đo-ảnh; tên ảnh badge_dot_red: CÒN MỞ]
- `mapName = Hu.Txt(root, "MapName", "", 16.5f, Color.white, false, // regular16 trắng [Đo Frida 30/11 com.a.sqd a14]` (dòng 48)
  > Tên map: chữ thường trắng, tâm (992, 35). [Đo-ảnh]
- `mapName = Hu.Txt(root, "MapName", "", 16.5f, Color.white, false,` (dòng 48)
  > regular16 trắng [Đo Frida 30/11 com.a.sqd a14]
- `RectTransform zone = Hu.Node(root, "Zone", 919.5f, 53, 148, 25, Edge.TR);` (dòng 53)
  > Ô Khu 919,5…1067,5 × 53…78 (phần vàng quét được 921,5…1065 × 54,9…75,8): 9 mảnh A = new sql(sqh.bn = quest-tab-active, 20, 20, 9, 0) (lề tính theo điểm ảnh bản ×2 = 10, 10, 4,5, 0 đơn vị) — lề dưới 0 nên vẽ nửa trên rồi
  > lật dọc cho nửa dưới (ảnh chụp đối xứng trên/dưới, hai vệt sáng ở mép trái). [Đo-bin 9 mảnh; Đo-ảnh chỗ; cách lật nửa dưới: CÒN MỞ]
- `Hu.Img(zone, "Arrow", "unclassified/menu-tamgiac2", 123.5f, 9.5f, 14, 9.5f);` (dòng 59)
  > Mũi tên menu-tamgiac2 (40 × 26) vẽ 14 × 9,5 ở 1043…1056, 62,5…72. [Đo-ảnh]
- `row = Hu.Node(root, "QuickRow", 0, 0, Hu.W0, 150, Edge.TR);` (dòng 64)
  > Hàng sự kiện: mũi tên menu-tamgiac vẽ nguyên cỡ 26 × 40, tâm (775,25; 102,25); icon c = 44 bước c + d = 54, icon phải nhất
  > ở W − s − c = 1014, mép trên 88; nhãn dưới icon tâm y 137,5, chữ đậm trắng viền đen. [Đo-ảnh + hằng c, d, s]
- `slide.seconds = 0.25f;` (dòng 67)
  > sqfq.w = 0,25f, sqfd(0.25f, sqlr.g())
- `Hu.Img(row, "RowBacking", "ui/x1/dim_overlay", 790, 83, 278, 63);` (dòng 70)
  > Ảnh menu-tamgiac gốc chỉ sang phải; trên màn chỉ sang trái ở cả hai trạng thái (00-map, 26-collapsed) → vẽ lật ngang.
  > Nền mờ của hàng 790…1068 × 83…146 (dim_overlay), trượt cùng hàng: ảnh 26-collapsed không còn vệt tối. [Đo-ảnh]
- `Text label = Hu.Txt(row, names[i] + " Label", names[i], 12, Color.white, true, TextAnchor.MiddleCenter, x - 13, 128, 70, 15, Edge.TL);` (dòng 84)
  > chelthmsd12: chelthm 12 trắng, bóng sqb.v = Color(0, 0, 0, 0.75) (không viền) [Đo Frida 30/11 com.a.sqd a12; Đo code sqey + bảng màu]

## Runtime/UI/Screens/World/Hud/HudControls.cs

- `sealed class HudControls` (dòng 16)
  > Nút điều khiển com.g.t.sqag (setBounds(0, 0, W, 150)), toạ độ trong constructor (Java, y lên):
  > tấn công btn-analog-4 (ảnh a04; W − 105 − 100, 20, 100, 100), đổi mục tiêu btn-analog-10 (W − 100, 120, 44, 44), nhảy
  > btn-analog-jump (W − 206, 129, 72, 72) — đổi sang y xuống: (863, 380), (968, 336), (862, 299); khớp ảnh 00-map ±2.
  > Joystick com.g.t.sqct (hằng 15 vùng chết, 175 cỡ vẽ, 140, 1,8, 8, 250 ms) và 4 nút btn-analog-0..3 (bước k = 66).
  > Chế độ đọc từ cài đặt move_mode (sqlr.d()). Joystick/4 nút ghi hướng vào <see cref="GameInput"/>; nhảy và tấn công là
  > <see cref="GameAction.Jump"/> / <see cref="GameAction.Attack"/>; đổi mục tiêu chưa có GameAction nên gọi <see cref="SwitchTarget"/>.
- `readonly System.Collections.Generic.HashSet<Vector2> held = new System.Collections.Generic.HashSet<Vector2>();` (dòng 20)
  > Các nút 4 hướng đang giữ (mỗi nút một phím riêng như game, sqcf.e[0..3]): giữ lên + phải là nhảy chéo.
- `const float cx = 198.5f, cy = 378, size = 175, areaW = 449, areaH = 250, areaY = 250;` (dòng 33)
  > Joystick: vòng joystick_ring và núm joystick_knob (320 × 320, bản ×2) cùng vẽ 175 × 175 (hằng 175): vòng ngoài thấy
  > được Ø160 và mép núm Ø95 đo trên ảnh khớp đúng 294/320 và 173/320 của hai ảnh. Tâm đo (198,5; 378), trùng tâm nút
  > "lên" của chế độ 4 nút. (Binary ghi sqct(…, 199, 114): 114 theo y lên là 386, lệch 8 so với ảnh; dùng số đo.)
  > Vùng chạm = actor com.g.t.sqct 449 × 250 ở góc dưới-trái (0, 250…500) [Đo Frida 30/11 treewalk.js]. Núm đi tối đa 40:
  > CÒN MỞ (giữ (175 − 95) / 2, chưa đọc hằng của sqct).
- `knob.rectTransform.anchorMin = knob.rectTransform.anchorMax = knob.rectTransform.pivot = new Vector2(0.5f, 0.5f);` (dòng 40)
  > VirtualJoystick dời núm theo anchoredPosition tính từ tâm vòng: neo núm vào giữa.
- `RectTransform pad = UiKit.Stretch(UiKit.Node("Dpad", root));` (dòng 51)
  > 4 nút btn-analog-0..3 = ảnh a00 lên, a01 trái, a02 phải, a03 xuống (ảnh nhấn a05…a08; 112 × 112 bản ×2) vẽ 56 × 56
  > (hằng sqag.p = 56; vành vàng đo ~52 khớp phần đặc 3…109 của ảnh); tâm lên (199, 378), trái (132,6; 444,5), xuống
  > (199, 444,5), phải (264,6; 444,5), bước 66 = hằng k. Thứ tự đặt a(button, cột, hàng) của sqag: 0 → (1,1) lên,
  > 1 → (0,0) trái, 2 → (2,0) phải, 3 → (1,0) xuống. [Đo-bin bước + thứ tự; Đo-ảnh 12-4buttons tâm]
- `Image jump = Hu.Img(root, "Jump", "ui/btn_jump", 862, 299, 72, 72, Edge.BR);` (dòng 59)
  > Nhảy: btn-analog-jump = sqh btn_jump / btn_jump_down (72 × 72).
- `Image target = Hu.Img(root, "Target", "unclassified/a10", 968, 336, 44, 44, Edge.BR);` (dòng 62)
  > Đổi mục tiêu: a10 / a11 (44 × 44).
- `Image attack = Hu.Img(root, "Attack", "unclassified/a04", 863, 380, 100, 100, Edge.BR);` (dòng 65)
  > Tấn công: btn-analog-4 = ảnh a04 (200 × 200 bản ×2), nhấn a09; vẽ 100 × 100.
- `void ApplyHeld()` (dòng 82)
  > Hướng gộp của các nút đang giữ, chuẩn hoá về độ dài 1 (lên + phải → (0,707; 0,707)).
- `public void SetMode(bool fourButtons)` (dòng 90)
  > Chế độ di chuyển: 4 nút (true) hay joystick (false, mặc định), như Cài đặt → Di chuyển.

## Runtime/UI/Screens/World/Hud/HudGuide.cs

- `[Serializable]` (dòng 13)
  > Nội dung Cẩm nang: file offline/cam-nang.json của game (com.g.i.sqa.f4317a; bản tải từ CDN, chép vào
  > Resources/CamNang.json). Tab → mục (tên, icon) → khối: text (dấu ** in đậm, "- " gạch đầu dòng: com.mh.n.sqg),
  > icons (hình + nhãn), figure + caption + side. Icon: "art:tên" (unclassified/), "chess:n"
  > (chess_piece_n), "element:n" (elementsicon), "skill:n".
- `public static GuideData Load()` (dòng 35)
  > Đọc Resources/CamNang.json một lần; thiếu hay hỏng thì rỗng ("Không có nội dung Cẩm nang.").
- `public void Guide()` (dòng 60)
  > Cẩm nang (Menu id 9): com.g.e.sqbw, toàn màn (rộng W = sqo.f(), cao H = sqo.g()) [Đo-bin Java]. Nền draw-bg-vn-1 phủ màn
  > (sqat.a(drawable, W, H)) = ui/bg_fullscreen.png (skin 0x2655550, 0x2655bcc) [Đo code]. Tiêu đề sqiu(draw-title-bg, 240, 24) "Cẩm nang",
  > hàng cao 44, padTop −4; hàng tab com.g.t.sqfj cao 32; bảng dưới pad 12: danh sách mục com.g.i.sqh rộng min(330, 0,42 ×
  > (W − 24)) cao H − 100, nội dung com.g.i.sqd rộng W − 24 − 330 − 8, cách 8; nút đóng 36 × 36 [Đo-bin Java]. Dòng mục
  > com.g.i.sqk: icon 30 × 30 padLeft 12, chữ padLeft 12 cỡ 0,8; cao dòng 46 (sqh.f4358a) [Đo-bin]. Nội dung: pad 4/15/10/15
  > [Đo-bin], lưới icon ô 154 bước 162 [Đo Frida stagewalk b5]; cỡ hình icon và khối figure: [Còn mở]. Nền hai cột panel_list: [Còn mở]. Không gửi gói (11-panels.md).
- `RectTransform fitter = Hu.Fill(screen, "Fit");` (dòng 71)
  > Bố cục tính cho màn 1068 × 500 của máy chụp (game tính theo rộng màn thật); màn hẹp hơn thì thu nhỏ đều. [Còn mở]: game đặt theo rộng màn thật, chưa đọc cách co.
- `Image plate = Hu.Nine(root, "TitlePlate", "ui/x1/title_plate", 20, 20, 8, 8, (W - 234) / 2, 3, 234, 34);` (dòng 76)
  > Tấm tiêu đề 234 × 34 ở y 3, nút đóng 32 ở (1017, 21) — không sát góc. [Đo ảnh p20-camnang]
- `Hu.Txt(plate.transform, "Title", "Cẩm nang", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 0, 234, 34, Edge.TL, 1, Color.black);` (dòng 77)
  > tiêu đề sqiu: chelthmbd18 [Đo Frida]
- `Panel(root, "Detail", 12, 52, W - 24, H - 64);` (dòng 84)
  > "Không có nội dung Cẩm nang." trên draw-detail-bg, pad 12. [Đo-bin Java]
- `Image row = Card(topics, "Topic " + i, "ui/x1/row_card", 31, 23 + 52 * i, listW - 62, 44.4f);` (dòng 119)
  > Dòng mục = thẻ row_card 268 × 44,4 ở x 31, bước 52 từ y 23; đang chọn row_card_selected; icon 30 ở x 10,7, chữ đậm
  > 17 ở x 52,3. [Đo ảnh p20]
- `float tabsW = 118 * names.Length - 5;` (dòng 133)
  > Tab 113 × 29 bước 118, cả hàng giữa màn, y 44,4. [Đo ảnh p20]
- `static readonly Color GuideInk = Hu.Hex(0x0b1b59), GuideBodyInk = Hu.Hex(0x3c3c3c);` (dòng 142)
  > Chữ Cẩm nang theo Frida b5-camnang: mục chelthm16 0b1b59, tiêu đề chelthm18 × 1,2222 (hằng sqd.f4345h) 0b1b59, nội
  > dung regular16 3c3c3c, phần đậm chelthm16 c45c12, nhãn icon chelthm14 0b1b59. Đường kẻ cbab74 + hình thoi e8bb5f [Đo ảnh p20].
  > Chữ mục / tiêu đề: sqb.p 0b1b59 (com.g.i.sqk: new sqc(…, sqb.f12360p, …)); chữ nội dung: com.g.i.sqf.f4350a = new
  > Color(0x3c3c3cff) (clinit 1397) [Đo code + Đo Frida]. Phần đậm c45c12 [Đo Frida].
- `static float GuideBody(RectTransform body, GuideData.GuideTopic topic, float w)` (dòng 148)
  > Vẽ các khối của một mục từ trên xuống, trả chiều cao đã dùng. Ảnh p20: tiêu đề đậm 22 ở x 27 tâm y 32,7; đường kẻ ngang y 56 có
  > hình thoi ở giữa; chữ 16 bước dòng 26; lưới icon 4 cột đều nhau, icon 40, nhãn đậm 15 tâm dưới đỉnh icon 51, bước hàng 72. [Đo ảnh]
- `Hu.Txt(body, "Title", topic.name, 18 * 1.2222222f, GuideInk, true, TextAnchor.MiddleLeft, x, 18.2f, w, 29);` (dòng 151)
  > chelthm18 × f4345h
- `if (!string.IsNullOrEmpty(block.text)) y = GuideText(body, "Text " + b, block.text, x, y, w + 8) + 4;` (dòng 164)
  > Chữ xuống dòng ở bề rộng w + 8 (ảnh p20: dòng dài nhất tới x 1015 stage). [Đo ảnh]
- `const float cw = 162;` (dòng 171)
  > Ô nhãn icon rộng 154, bước 162, ô đầu cách mép bảng nội dung 33 (stagewalk b5-camnang: nhãn x 383/545/707/869,
  > bảng nội dung bắt đầu ở x 350). [Đo Frida]
- `static float GuideText(RectTransform parent, string name, string text, float x, float y, float w)` (dòng 210)
  > Một dòng chữ Cẩm nang (16, 3e3e3e): **…** đậm cam; dòng "- **X:** …" giữ "- " và in cam đậm cả "- X:"; dòng xuống
  > không thụt. Bước dòng 26 (chữ 20 + cách 6). [Đo ảnh p20] Trả đáy dòng.
- `internal static float WrapHeight(Text t, float x, float y, float w)` (dòng 223)
  > Đo chiều cao chữ xuống dòng rồi đặt hộp. Đo ở bề rộng hẹp hơn 2 %: lúc dựng, canvas chưa ở tỉ lệ lúc vẽ nên số chữ trên
  > một dòng có thể lệch chút ít (6 % thì dư dòng trống ở dòng sát mép). Chữ tràn dọc vẫn vẽ (verticalOverflow).
- `static Image GuideIconImage(Transform parent, string name, string reference, float x, float y, float size)` (dòng 247)
  > Hình theo mã Cẩm nang: art:tên → unclassified/tên; chess:n → khung đầu của chess_piece_n (dải 7 khung);
  > element:n → ô n của elementsicon (4 ô); skill:n → battle_skill: [Còn mở], chưa đọc com.mh.n.sqf.b.

## Runtime/UI/Screens/World/Hud/HudInfo.cs

- `sealed class HudInfo` (dòng 16)
  > Khung thông tin nhân vật góc trên-trái, như com.mh.o.sqv.a(sql, x, y, squ, boolean, TextureRegion) (native 0x1cfd974)
  > gọi từ com.mh.o.sql.a(sql). Gốc (x, y) = (6, 4): vòng vàng vẽ ở x + 2 (add w8, w22, 2), nền chân dung và huy hiệu cấp
  > căn giữa ở x + 38 (add w8, w22, 0x26; anchor 3), nền chân dung ở y + 36 (add w6, w20, 0x24), biểu tượng đồ hỏng ở
  > (x + 60, y + 52). Giá trị gốc lấy từ ảnh 00-map.png: khung nền hud_panel 178 × 52 có mép phải ở 254, mép trên 24 (quét
  > điểm ảnh), tức (x + 70, y + 20), và vòng vàng 4…76 tâm (44, 40) — khớp cả hai hằng của binary.
  > Chạm khung mở Bản thân (com.g.e.sqca).
- `const float X = 6, Y = 4;` (dòng 19)
  > Gốc khung (sql.e()/f() + 4); mọi số dưới cộng vào gốc này. [Đo-ảnh khớp hằng Đo-bin]
- `Hu.Img(root, "Panel", "ui/hud_panel", X + 70, Y + 20, 178, 52);` (dòng 31)
  > 1. Khung nền N = hud_panel 178 × 52 ở (x + 70, y + 20). [Đo-bin tên ảnh; Đo-ảnh vị trí]
- `Hu.Img(root, "HpTrough", "ui/hud_bar_trough", X + 83, Y + 26, 156, 18);` (dòng 33)
  > 2. Rãnh HP O = hud_bar_trough 156 × 18: 89…245, 30…48. [Đo-ảnh]
- `lagFill = Bar(root, "HpLag", "ui/hud_bar_fill_lag", X + 86, Y + 29, 150, 12);` (dòng 35)
  > 3. Thanh HP: P vẽ hai lần trong sqv.a → phần "trễ" R = hud_bar_fill_lag rồi P = hud_bar_fill_hp, 150 × 12, lùi 3 vào rãnh.
- `Hu.Nine(root, "ExpTrough", "ui/hud_bar_trough", 9, 9, 0, 0, X + 83, Y + 48, 148, 14);` (dòng 38)
  > 4. Rãnh EXP: O vẽ 9 mảnh 148 × 14 (mov w8, 0x94; mov w9, 0xe ngay trước lệnh vẽ), mép trái 89, mép trên 52. [Đo-bin cỡ, Đo-ảnh chỗ]
- `expFill = Bar(root, "Exp", "ui/hud_bar_fill_exp", X + 86, Y + 51, 142, 8);` (dòng 40)
  > 5. Thanh EXP Q = hud_bar_fill_exp 142 × 8, lùi 3.
- `hpText = Hu.Txt(root, "HpText", "", 14.2f, Color.white, true, TextAnchor.MiddleCenter, X + 110, Y + 26, 100, 18, Edge.TL, 1.3f, Color.black); // chelthmbd14: vi` (dòng 42)
  > 6–7. Chữ HP "hp/max" và EXP "x,y%" căn giữa ở x + 160 (add w24, w22, 0xa0), font com.a.sqd.t, trắng viền tối. [Đo-bin + Đo-ảnh]
- `hpText = Hu.Txt(root, "HpText", "", 14.2f, Color.white, true, TextAnchor.MiddleCenter, X + 110, Y + 26, 100, 18, Edge.TL, 1.3f, Color.black);` (dòng 42)
  > chelthmbd14: viền BLACK [Đo code com.mh.sqey; Đo ảnh 00: viền đen]
- `Hu.Img(root, "PortraitBg", "ui/hud_portrait_bg", X + 38 - 28, Y + 36 - 28, 56, 56);` (dòng 45)
  > 8. Nền chân dung K = hud_portrait_bg 56 × 56, anchor 3 ở (x + 38, y + 36).
- `Image mask = UiKit.Image("Portrait", root, Color.white, UiKit.Circle);` (dòng 47)
  > 9. Chân dung: com.mh.o.sqr dựng sẵn đầu nhân vật; ở đây là CharacterRig cắt theo vòng tròn nền chân dung.
- `fallback = Hu.Img(portrait, "Fallback", "ui/hud_portrait_fallback", -1, -1, 60, 60);` (dòng 53)
  > 12. L = hud_portrait_fallback 60 × 60 khi chưa có chân dung.
- `Hu.Img(root, "Ring", "ui/hud_portrait_ring", X + 2, Y, 72, 72);` (dòng 55)
  > 10. Vòng vàng J = hud_portrait_ring 72 × 72 ở x + 2.
- `Hu.Img(root, "LevelBadge", "ui/hud_level_badge", X + 38 - 32, Y + 72 - 13, 64, 26);` (dòng 57)
  > 11. Huy hiệu cấp M = hud_level_badge 64 × 26, anchor 3 tâm (x + 38, y + 72) (add w23, w22, 0x26; mov w8, 3). [Đo-bin x, Đo-ảnh y]
- `if (Hu.Art != null && Hu.Art.title != null) levelText.font = Hu.Art.title;` (dòng 60)
  > Số cấp vẽ bằng azukibd16 (azuki, trắng viền BLACK) [Đo Frida 30/11 com.a.sqd a11].
- `nameText = Hu.Txt(root, "Name", "", 14, Color.white, true, TextAnchor.MiddleLeft, X + 86, Y + 2, 150, 18, Edge.TL, 1, Color.black); // chelthmbd14 trắng viền BL` (dòng 62)
  > 13. Tên, font com.a.sqd.n, trắng: mép trái 92, dòng 8…20. [Đo-ảnh]
- `nameText = Hu.Txt(root, "Name", "", 14, Color.white, true, TextAnchor.MiddleLeft, X + 86, Y + 2, 150, 18, Edge.TL, 1, Color.black);` (dòng 62)
  > chelthmbd14 trắng viền BLACK [Đo Frida 30/11 com.a.sqd a10]
- `broken = Hu.Img(root, "Broken", "ui/hud_broken_equip", X + 60, Y + 52, 20, 18);` (dòng 64)
  > 14. S = hud_broken_equip 20 × 18 ở (x + 60, y + 52) khi có đồ hết độ bền.
- `const float PortraitZoom = 1.0f;` (dòng 110)
  > Cỡ và chỗ chân của nhân vật trong vòng chân dung (đầu nhân vật phóng như com.mh.o.sqr). [Đo-ảnh 00-map: đầu rộng gần
  > hết vòng 58, mắt hơi dưới tâm; ước lượng]
- `public static string Percent(float p) => (Mathf.Floor(p * 10) / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";` (dòng 114)
  > EXP một chữ số thập phân, dấu phẩy, như "56,5%" (com.mh.o.sqh có chuỗi "%" và ","). [Đo-bin + Đo-ảnh]

## Runtime/UI/Screens/World/Hud/HudMock.cs

- `public sealed partial class HudState` (dòng 14)
  > MOCK DATA: túi đồ, ô trang bị, phần đính kèm của thư — dữ liệu chưa có trường trong các phần HudState khác. Đổ bởi
  > <see cref="MockWorld"/> khi chưa có server; gói server (s2c/9 đuôi trang bị, s2c/42, s2c/1187, s2c/1215) sẽ đổ vào đây sau.
- `public List<ItemStack> bagItems = new List<ItemStack>();` (dòng 17)
  > Túi: ô i là bagItems[i] (null: ô trống), tối đa <see cref="bagOpen"/> ô.
- `public ItemStack[] equipped = new ItemStack[10];` (dòng 19)
  > Đồ đang mặc theo ô của cửa sổ Bản thân (<see cref="ItemCatalog.EquipKind"/>: 0 nón … 9 dây chuyền).
- `public sealed class MailExtra` (dòng 22)
  > Nội dung và quà đính kèm của một thư (s2c/1215 có cả hai; lớp <see cref="Mail"/> chỉ giữ dòng danh sách).
- `public bool mockFilled;` (dòng 30)
  > <see cref="MockWorld.Fill"/> đã đổ dữ liệu giả vào đây.
- `sealed partial class HudWindows` (dòng 37)
  > MOCK DATA: vẽ đồ thật trong ô trang bị, ô túi của Bản thân, quà trong thư, và bảng chi tiết khi chạm một món. Các nút chỉ
  > đổi dữ liệu trên máy qua <see cref="MockWorld"/>.
- `static readonly Color[] QualityInk = { Hu.Hex(0x0b1b59), Hu.Hex(0x0f7a24), Hu.Hex(0x1565c0), Hu.Hex(0x8e24aa) };` (dòng 47)
  > ------------------------------------------------------------------------------------------------ Màu đọc từ code
  > Bảng màu com.tlgdx.twelvelord.sqb (clinit 0x2544304: Color.valueOf chuỗi hex của bảng chuỗi lớp; a = new Color(0,4; 0,4;
  > 0,4; 1)), phẩm chất com.mh.s.sqm.h = {sqb.p, sqb.w, sqb.x, sqb.y} theo field4 0…3 (clinit 0x1edbb98). [Đo code]
  > Kiểm lại trên ảnh máy captures/item1-2026-11-30 (02-worn-weapon, 03-potion): đúng từng màu (ink.py).
  > Màu tên vật phẩm theo phẩm chất (com.mh.s.sqm.b): Thường #0b1b59, Hiếm #0f7a24, Quý #1565c0, Sử Thi #8e24aa. [Đo code]
- `static readonly Color LineInk = Hu.Hex(0xb4cce0), SetOffInk = Hu.Hex(0x666666);` (dòng 53)
  > sqb.u #b4cce0: vạch ngăn dưới tên. sqb.a #666666 (new Color(0,4; 0,4; 0,4; 1)): dòng bộ đồ chưa có, người gửi thư; dòng bộ
  > đồ đang có là sqb.t #165526 (dữ liệu giả chưa có bộ đồ nên chưa vẽ). [Đo code]
- `static readonly Color StatInk = new Color(0, 0, 1, 1), WarnInk = new Color(1, 0, 0, 1), TextInk = Color.black;` (dòng 55)
  > Color.BLUE (dòng chỉ số), Color.RED (thiếu cấp, độ bền dưới 30 %, dòng sửa chữa), Color.BLACK của libGDX. [Đo code]
- `static readonly Color PlusInk = new Color32(0xff, 0xd7, 0x00, 0xff);` (dòng 57)
  > "+N" trên ô vật phẩm: Color.GOLD (com.mh.s.sqf.a(Batch, x, y), 0x1e94760). [Đo code; ảnh #ffd701]
- `static Image ItemSlot(Transform parent, string name, ItemStack it, float x, float y, float size, Action click)` (dòng 65)
  > Ô vật phẩm như com.mh.s.sqf.a(Batch, x, y) (0x1e94760, ô 48): hình theo icon (ảnh có sẵn khung màu) phủ cả ô; ổ khoá lock2
  > (sqh.h) góc trên-trái cách 3; chữ góc dưới-phải cách 3, căn phải (Align.right 16), font sqey.t (chelthm 14, viền đen 1,
  > bóng 1): "+N" màu GOLD với đồ đã cường hoá (field0 ≥ 1), số lượng màu trắng với món xếp chồng (cả khi là 1). Toạ độ theo
  > cỡ ô <paramref name="size"/> (48 trong game). [Đo code; khớp ảnh 01-self]
- `void HudToast(string text)` (dòng 93)
  > Thông báo nổi sau mỗi nút của dữ liệu giả: toast của game (<see cref="UiKit.Toast"/>, com.g.o.sqt).
- `void MockEquipment(RectTransform f, HudState s)` (dòng 99)
  > Đồ đang mặc trong 10 ô quanh nhân vật (cùng toạ độ với <see cref="EquipSlot"/>).
- `void MockBag(RectTransform page, HudState s)` (dòng 114)
  > Đồ trong túi, cùng lưới với <see cref="BagPage"/>; nút Sắp xếp dồn các món về đầu túi.
- `public void ItemInfo(ItemStack it, int wornKind, int bagSlot)` (dòng 142)
  > Bảng chi tiết một món như game: khung com.g.e.sqcl (Dialog "Chi tiết vật phẩm", bảng 360 × 380: vùng cuộn
  > "inventory-detail" 360 × 270, hàng nút com.g.h.sqn cao 42 cách 6; nút "btn-close" 36) và nội dung com.g.a.sqe.a(Batch, sqf,
  > x, y, w, h) (0x26d997c), theo thứ tự vẽ [Đo code]:
  > ô vật phẩm 48 giữa trên cùng (com.d.sqk.aM + sqf.a); biểu tượng hệ (sqds) rồi tên + " +N" font sqey.J (chelthm_regular 18)
  > màu phẩm chất (sqm.b; món không phẩm chất: #0b1b59), căn trái; vạch 1 điểm màu sqb.u dưới tên 5; cách 10 rồi các dòng font
  > sqey.I (chelthm_regular 16): "Phẩm chất: " đen + tên phẩm màu phẩm chất (sqe.a static, chỉ đồ mặc); "Yêu cầu cấp: N" đen,
  > đỏ khi cấp nhân vật (sqcc.M) thấp hơn; "Độ bền: r/l" đen, đỏ khi r × 100 / l &lt; 30; từng dòng chỉ số (sqj.a()) màu
  > Color.BLUE; dòng bộ đồ (sqe.b) sqb.t / sqb.a; mô tả (sqr.c) đen; đồ khác giới tính: "Đồ giành cho NAM/NỮ" đỏ (sqf.n); đồ
  > có độ bền: "Cần N búa để sửa chữa" (hoặc "Không thể sửa chữa") đỏ. Chạm ra ngoài thì đóng (Dialog không làm tối nền).
  > Toạ độ đo trên ảnh máy 02-worn-weapon/03-potion (khung ngoài 397 × 356 giữa màn, vùng trong lề 20,6/19,5, dòng 20, nút
  > btn_blue cao 39 rộng chữ + 30 cách 10). Nút như popup máy: đồ đang mặc "Cởi ra", "Sửa chữa"; đồ trong túi "Trang bị" hay
  > "Sử dụng", "Vứt bỏ" (com.g.l.sqe). Chỉ đổi dữ liệu trên máy (MockWorld).
- `Transform old = current.transform.Find("ItemInfo");` (dòng 150)
  > Lớp chạm trong suốt phủ màn: chạm ra ngoài bảng thì đóng bảng, cửa sổ dưới vẫn giữ (sqcl: Widget fillParent + sqcm).
- `const float W = 400, H = 358, X = (1068 - W) / 2, Y = (494 - H) / 2;` (dòng 159)
  > Bảng com.g.e.sqcl: nội dung 360 × (270 + 6 + 42) trong Table nền draw-bg-5 (lề = lề 9 mảnh 20) → 400 × 358 [Đo code],
  > giữa vùng nội dung Dialog cao 494: góc trên-trái (334, 68) trên stage 1068 × 500 [Đo Frida skinprobe.js 30/11].
- `const float IX = 20, IY = 20, IW = 360, IH = 270;` (dòng 160)
  > vùng cuộn 360 × (380 − 110) ở lề 20 [Đo code]
- `const float Left = 14, Width = IW - 28, NameTop = 14 + 54, NameH = 22, Step = 20;` (dòng 164)
  > Nội dung com.g.a.sqe.a(Batch, món, x, y, w, h) nằm trong vùng cuộn, lùi lề nền 14 (panel_list): x 14, rộng 332. Dòng tên
  > cách đỉnh 54, cao sqey.J.b() = (int)(lineHeight × 1,2) = 22 (com.a.sqd.b 0x6c84fc, chelthm_regular lineHeight 50 ở cỡ 48);
  > vạch dưới dòng tên 5; dòng sau cách 10; mỗi dòng sqey.I.b() = 20. [Đo code]
- `Image frame = Hu.Nine(block.transform, "Frame", "ui/x1/panel_plain", 20, 20, 20, 20, X, Y, W, H);` (dòng 167)
  > Chỗ x của tên khi có biểu tượng hệ: Còn mở (code: x + sqds.b() + một số chưa đọc ra); giữ số cũ 35 đo trên ảnh 02.
  > Nền "draw-bg-5" = NinePatchDrawable(com.d.sqk.Y) = NinePatch(ui/panel_plain, 20, 20, 20, 20) (skin 0x2686108, nạp 0x2426144). [Đo code]
- `frame.raycastTarget = true;` (dòng 168)
  > chạm trong bảng không đóng bảng
- `Image inner = Hu.Nine(f, "Detail", "ui/x1/panel_list", 14, 14, 14, 14, IX, IY, IW, IH);` (dòng 172)
  > Vùng cuộn "inventory-detail": nền NinePatch(ui/panel_list, 14, 14, 14, 14) (com.d.sqk.aB, nạp 0x24355a0). [Đo code]
- `Image close = Hu.Img(f, "Close", "ui/x1/btn_close", W - 24, -12, 36, 36);` (dòng 174)
  > nút btn-close 36 ở (710, 56) [Đo Frida]
- `Hu.Img(b, "IconFrame", "ui/x1/slot_empty", (IW - 48) / 2, 14, 48, 48);` (dòng 178)
  > Ô 48: com.d.sqk.aM = ui/slot_empty (nạp 0x241a9ac) rồi hình món (com.g.a.sqe.a 0x26d9c28…0x26d9ecc). [Đo code]
- `Image el = Hu.Img(b, "Element", "unclassified/elementsicon", Left, NameTop + 3, 15, 15);` (dòng 185)
  > com.mh.sqds.a(Batch, x, y, hệ): ô elementsicon 60 × 15 chia 4 (sqds.b/c = 15), đáy ở dòng tên − (22 + 15) / 2. [Đo code]
- `float cy = NameTop + NameH + 10 + Step / 2;` (dòng 196)
  > tâm dòng đầu
- `const float bh = 42, gap = 8, by = IY + IH + 6;                // hàng nút com.g.h.sqn cao 42, cách trên 6; nút cách 8 [Đo code]` (dòng 246)
  > Hàng nút com.g.h.sqn cao 42, cách 8 [Đo code]. Rộng nút: Còn mở (com.g.c.sqa(chữ, font) cho max(140, chữ + 30), không khớp máy); giữ chữ + 30.
- `const float bh = 42, gap = 8, by = IY + IH + 6;` (dòng 246)
  > hàng nút com.g.h.sqn cao 42, cách trên 6; nút cách 8 [Đo code]
- `Text probe = Hu.Txt(f, "Probe", bt.label, 16, Color.white, false, TextAnchor.MiddleCenter, 0, 0, 10, 10);` (dòng 250)
  > rộng như ảnh: Cởi ra 77, Vứt bỏ 78, Sử dụng 80,5, Sửa chữa 89
- `Image bg = Hu.Nine(f, buttons[i].label, "ui/x1/btn_blue", 14, 14, 14, 14, bx, by, widths[i], bh);` (dòng 259)
  > com.d.sqk.ab: NinePatch(btn_blue, 14, 14, 14, 14) [Đo code]
- `void MockMail(RectTransform f, RectTransform list, HudState s)` (dòng 270)
  > Hòm thư: chạm một dòng thì khung phải hiện tiêu đề, người gửi, nội dung và quà đính kèm (ô vật phẩm, chạm xem chi tiết);
  > nút Nhận / Nhận hết nhận quà vào túi trên máy. Chỗ đặt trong khung HudPanels.Mail: Còn mở (com.g.t.sqcy.layout chưa đọc hết).
- `Label(detail, "Title", m.title, 16, QualityOf(0), true, TextAnchor.MiddleLeft, 14, 10, 310, 22);` (dòng 286)
  > com.g.t.sqda (0x37d9c44): tiêu đề font sqey.r (chelthm 16) màu sqb.p #0b1b59; người gửi, giờ font sqey.y
  > (chelthm_regular 14) màu sqb.a #666666; nội dung đen; vạch sqb.u trước phần quà. [Đo code màu, font]; chỗ đặt: Còn mở.
- `if (f.Find("Line") is Transform ln && ln.GetComponent<Image>() is Image li) li.color = LineInk;` (dòng 290)
  > Vạch ngăn trước phần quà: dùng vạch "Line" có sẵn của HudPanels.Mail (y 309), màu game là sqb.u #b4cce0.
- `Image cell = ItemSlot(detail, "Gift " + i, it, 14 + 50 * i, 236, 48, () => ItemInfo(it, -1, -1));` (dòng 298)
  > com.g.t.sqdc (0x37e41ac): ô 48 bước 50; thư đã nhận vẽ mờ (Batch.setColor alpha 0,4). [Đo code]

## Runtime/UI/Screens/World/Hud/HudPanels.cs

- `sealed partial class HudWindows` (dòng 13)
  > Các cửa sổ một chạm từ HUD: Hòm thư, Khu vực, Lật hình may mắn (Sự kiện), Bảo Điển, Kết quả Bạch Hổ, Phúc lợi (Điểm danh),
  > Bản đồ thế giới. Lớp game và chuỗi theo hud.md §2/§6; toạ độ đo trên ảnh UI1 (ước lượng ±2 đơn vị). Dữ liệu server chưa
  > có: danh sách lấy từ <see cref="HudState"/> (rỗng mặc định), nút chỉ chạy trên máy.
- `public void Mail()` (dòng 22)
  > ------------------------------------------------------------------------------------------------ Hòm thư (05)
  > Hòm thư: danh sách com.g.t.sqdf, nội dung com.g.t.sqda; tab Danh sách thư / Thư đã gửi / Gửi thư; nút Xóa hết, Xóa,
  > Nhận, Nhận hết. Khung 170…896 × 24…467. Dữ liệu thật: c2s/1215 → s2c/1215. Không nối server: các nút chỉ báo trên máy
  > (không có Xóa hết thật — xem cảnh báo c2s/1221 xoá cả thư chưa nhận).
- `RectTransform f = Dialog("Mail", "HÒM THƯ", 170, 24, 726, 443, 4, 1, 6, 4);` (dòng 25)
  > khung 166,23 736 × 448 [Đo Frida treewalk]
- `MockMail(f, list, s);` (dòng 48)
  > MOCK DATA: nội dung, quà đính kèm, Nhận (HudMock.cs)
- `Label(row.transform, "Title", m.title, 14, m.read ? Hu.Hex(0x666666) : Ink, true,` (dòng 56)
  > chelthm14 0b1b59 / 666666 [Đo Frida 30/11 com.a.sqd]
- `Label(row.transform, "Time", m.time, 13, Hu.Hex(0x666666), false, TextAnchor.MiddleRight, m.claimed ? 106 : 172, 24, 120, 18);` (dòng 60)
  > Giờ căn phải ở 292; thư đã nhận có dấu "ĐÃ NHẬN" (stamp_claimed, nghiêng) ở 231…292 nên giờ lùi về 226. [Đo-ảnh 05]
- `public void Zone()` (dòng 75)
  > ------------------------------------------------------------------------------------------------ Khu vực (16)
  > Khu vực com.g.e.sqks ("Khu vực", "Khu vực: N"), ô khu com.g.t.sqgc ("Dân số: n/20"): lưới 2 cột, ô số slot_zone. Khung
  > 316…751 × 78…413. Chọn khu = c2s/1173 (08-server-map-zone.md#zone-list); ở đây gọi <see cref="WorldHud.ZoneSelected"/>.
- `RectTransform f = Dialog("Zone", "Khu vực", 316, 78, 435, 335, 2, 0, 3, 4);` (dòng 78)
  > khung 314,78 440 × 339 [Đo Frida treewalk]
- `bool full = (i < s.zoneStatus.Length ? s.zoneStatus[i] : 0) == 2;` (dòng 91)
  > squd.g = 2: số khu và số người RED ff0000 [Đo Frida 30/11 heap + com.a.sqd]
- `Hu.Txt(box.transform, "N", i.ToString(), 18, full ? Color.red : Color.white, true, TextAnchor.MiddleCenter, 0, 0, 48, 46.7f, Edge.TL, 1, Color.black);` (dòng 92)
  > chelthmbd18 viền BLACK [Đo code com.g.t.sqgc.draw]
- `public void Events()` (dòng 106)
  > ------------------------------------------------------------------------------------------------ Sự kiện (18)
  > Sự kiện → Lật hình may mắn com.g.e.sqcp: lưới 3 × 3 thẻ úp (slot_card_back 48), khung thông tin, "Số lượt lật còn lại của
  > bạn là: n", nút Chọn / Lật x10. Khung 288…779 × 78…413.
- `RectTransform f = Dialog("Events", "Lật hình may mắn", 288, 78, 491, 335, 2, -1, 2, 3);` (dòng 109)
  > khung 286,79 495 × 337 [Đo Frida treewalk]
- `Hu.Para(f, "Text", "Chọn vật phẩm để xem thông tin.", 16, Color.black, false,` (dòng 112)
  > regular16 000000 [Đo Frida 30/11]
- `Image card = Card(f, $"Card {r}{c}", "ui/x1/row_card", 36.7f + 56.7f * c, 64 + 56.2f * r, 48, 48);` (dòng 120)
  > Thẻ úp: ô tím nhạt (màu ô vật phẩm bậc tím trong túi) + dấu hỏi vàng sqh r = quest (25 × 25; ảnh 43 × 59).
  > CÒN MỞ: thẻ do com.g.t.sqfs tự vẽ (lưới 172 × 172 ở (34, 58) trong khung, Frida treewalk 30/11), ảnh và cách ghép chưa đọc được;
  > giữ số đo ảnh 18 (ảnh slot_card_back của skin là thẻ xanh, không giống ảnh chụp).
- `Hu.Img(card.transform, "Mark", "unclassified/quest", 9, 3.5f, 30, 41);` (dòng 123)
  > Dấu hỏi vẽ ~30 × 41 (đo; tức ảnh 43 × 59 gần 1 : 1 điểm ảnh), giữa thẻ.
- `public void BaoDien()` (dòng 137)
  > ------------------------------------------------------------------------------------------------ Bảo Điển (22)
  > Bảo Điển com.g.e.sqr (chứa com.g.t.sqg, sqc): toàn màn, nền ui/x1/bg_fullscreen, tấm tiêu đề, tab Bảo Điển / Nhiệm vụ,
  > khung nội dung 12,5…W−12,5 × 84…447. Không có mùa: "Hiện chưa có mùa Bảo Điển nào" (ảnh 22). Dữ liệu c2s/1240, 1241.
- `Text empty = Hu.Txt(content.transform, "Empty", "Hiện chưa có mùa Bảo Điển nào", 16, Hu.Hex(0x666666), false,` (dòng 154)
  > regular16 666666 [Đo Frida 30/11 Label]
- `public void BachHo()` (dòng 179)
  > ------------------------------------------------------------------------------------------------ Bạch Hổ (24)
  > Kết quả Bạch Hổ com.g.e.sqjv: dòng trạng thái, phiên, người kết liễu; tab Bậc 1–4; dòng "Cấp a - b  Ngưỡng n  m người";
  > bảng hạng (3 hạng đầu nền hồng, số đỏ/xanh/cam); "Bạn: Bậc n, hạng m"; nút Làm mới. Khung 235…835 × 13…478. Dữ liệu
  > c2s/1275 (17-bach-ho.md).
- `RectTransform f = Dialog("BachHo", "Kết quả Bạch Hổ", 235, 13, 600, 465, 2, 0, 0, 4);` (dòng 182)
  > khung 233,13 602 × 469 [Đo Frida treewalk]
- `Label(f, "Status", s.bossStatus, 18, Ink, false,` (dòng 183)
  > regular18 0b1b59 [Đo Frida 30/11 Label]
- `Label(f, "Session", s.bossSession, 13, Hu.Hex(0x3f3f3f), false,` (dòng 185)
  > regular14 DARK_GRAY
- `Label(f, "Killer", s.bossKiller, 16.5f, Hu.Hex(0xfe0000), false,` (dòng 187)
  > regular16 sqb.r fe0000
- `Text info = Label(f, "TierInfo", "", 14, Hu.Hex(0x3f3f3f), false,` (dòng 189)
  > regular14 DARK_GRAY [Đo Frida 30/11]
- `Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? new Color32(0xff, 0xa5, 0x00, 0xff) : Color.black;` (dòng 225)
  > Hạng chelthm18: RED / BLUE / ORANGE cho 3 hạng đầu, BLACK còn lại; cấp và sát thương regular18 BLACK [Đo Frida 30/11 com.a.sqd a12]
- `Label(row.transform, "Name", r.name, 18, Color.black, false,` (dòng 227)
  > regular18 000000 [Đo Frida 30/11 com.a.sqd]
- `public void Welfare()` (dòng 241)
  > ------------------------------------------------------------------------------------------------ Phúc lợi (20)
  > Phúc lợi com.g.g.sqc, mở ở tab Điểm danh: khung gift_frame, tấm tiêu đề gift_title_plum, nút đóng gift_btn_close, 6 tab
  > phải gift_tab / gift_tab_on (Online, Tri ân, Mua chung, Điểm danh, Giftcode, Nạp đầu), nội dung gift_trough. Chỉ tab Điểm
  > danh dựng bố cục (thẻ "Ngày n", "Quà hôm nay", "Có thể nhận được", nút Đã điểm danh); tab khác "Chưa làm". Khung
  > 18…940 × 44…489; tab 940…1063, bước 71 từ y 58. Icon tab theo tên ảnh gift_ic_* (CÒN MỞ: chưa đọc tab nào dùng ảnh nào). Dữ liệu 18-players-checkin.md.
- `RectTransform fit = Hu.Fill(root, "Fit");` (dòng 246)
  > Màn hẹp hơn 1068 (16:9): thu nhỏ đều cả cửa sổ quanh tâm để không tràn mép. CÒN MỞ: cách game xử lý màn hẹp chưa đọc.
- `Image frame = Hu.Nine(w, "Frame", "ui/gift_frame", 40, 40, 40, 40, -5, 35, 927, 445);` (dòng 250)
  > Khung đo trên ảnh 20 bắt đầu ở x 13 (so ảnh), tấm tiêu đề 318…646.
- `Image plate = Hu.Img(w, "TitlePlate", "ui/gift_title_plum", 286.7f, -3.9f, 352.4f, 77.8f);` (dòng 254)
  > HUD group B: tấm tiêu đề vẽ giãn 352,4 × 77,8 ở stage (304,7; 5,1) — đo ở ảnh p07 (30/11) theo dải tím 14,8…53,7 và
  > 341,7…621,3 khớp hàng/cột tím của ảnh 600 × 160 (tỉ lệ ngang 0,587, dọc 0,486). Chữ giữa dải tím. [Đo ảnh]
- `Text title = Hu.Txt(plate.transform, "Title", "Điểm Danh", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 9.2f, 352.4f, 40, Edge.TL, 1, Color.black);` (dòng 255)
  > chelthmbd18 [Đo Frida]
- `title.text = WelfareTitle(k, names, title.transform.parent);` (dòng 266)
  > HUD group B: HudWelfareB.cs (đổi cả ảnh tấm tiêu đề)
- `WelfareTabLabel(tabs[j], j == k);` (dòng 270)
  > HUD group B: chelthmsd14 trắng / chelthm14 6e320a [Đo Frida]
- `else WelfareTab(k, page, s, hud.Character != null ? hud.Character.level : 0);` (dòng 273)
  > HUD group B
- `page = CheckinScroll(page);` (dòng 289)
  > HUD group B: trang cuộn dọc (HudWelfareB) [Đo Frida]
- `Hu.Img(page, "DayCard", s.checkedIn ? "ui/gift_card_done" : "ui/gift_card_on", 51.4f, 124.5f, 126, 176);` (dòng 295)
  > Thẻ ngày: gift_card_done (đã điểm danh, dấu tích) / gift_card_on (hôm nay), 292 × 404 ×2 vẽ 126 × 176 (đo 51…177 ×
  > 124…300, đúng tỉ lệ ảnh). Rương checkin_chest giữa vòng tròn. [Đo-ảnh 20]
- `CheckinCells(page, s);` (dòng 299)
  > HUD group B: 10 quà ngày (HudWelfareB)
- `GiftBtn(page, s.checkedIn ? "Đã điểm danh" : "Điểm danh", s.checkedIn ? "ui/btn_yellow_disabled" : "ui/btn_yellow", false,` (dòng 301)
  > Nút vàng btn_yellow "Điểm danh" / btn_yellow_disabled "Đã điểm danh" (ảnh p07, 20). [Đo ảnh]
- `CheckinCalendar(page, s);` (dòng 305)
  > HUD group B: lịch tháng + mốc tháng (HudWelfareB) [Đo Frida]
- `public void WorldMap()` (dòng 315)
  > ------------------------------------------------------------------------------------------------ Bản đồ thế giới (14)
  > Bản đồ thế giới (J2ME, com.mh.sqlf/sqla; c2s/11 "M99" → s2c/11, 08-server-map-zone.md#world-map): toàn màn, tên vùng và
  > "(Lv.n)" ở chỗ đo trên 14-worldmap.png, vùng đang đứng chữ đỏ, nút "Vào thành", nút đóng. Ảnh nền giấy cát và hình thành
  > trì của game chưa tìm được trong GameAssets: nền là màu cát lấy mẫu từ ảnh (tạm).
- `var towns = new (string name, float x, float y, float lx, float ly, int level)[]` (dòng 324)
  > (tên, tâm tên x, y, tâm "(Lv.n)" x, y, cấp yêu cầu; −1 = không ghi). [Đo-ảnh 14]
- `var names = new Text[towns.Length];` (dòng 335)
  > Vùng đang chọn chữ đỏ + bàn tay (unclassified/hand) phía trên: ảnh 14 chụp khi đứng ở Hang Bạch Hổ mà "Thanh Khê" đỏ, nên
  > đỏ là vùng đang chọn (mặc định Thanh Khê). Chạm tên vùng để chọn. Màu đỏ ff0000 [Đo Frida 30/11 Label sqbz]; CÒN MỞ: đỏ theo vùng
  > đang chọn hay vùng đang đứng (lần đọc Frida đứng ở Làng Thanh Khê nên không phân biệt được).
- `for (int j = 0; j < names.Length; j++) names[j].color = j == k ? Color.red : Color.white;` (dòng 339)
  > ff0000 [Đo Frida 30/11 Label sqbz]
- `t.x - 80, t.y - 13, 160, 26, Edge.TL, 1.4f, Color.black);` (dòng 347)
  > azukibd24 viền BLACK
- `Hu.Txt(map, t.name + " Lv", $"(Lv.{t.level})", 14, level < t.level ? Hu.Hex(0xff7366) : Color.black, false,` (dòng 351)
  > regular14 000000 / ff7366 [Đo Frida 30/11]

## Runtime/UI/Screens/World/Hud/HudQuest.cs

- `sealed class HudQuest` (dòng 13)
  > Bảng nhiệm vụ bên trái: com.g.t.sqeb, cỡ (260, 106) (240 khi màn dọc), setPosition(0, H − 285) → y 179…285; tab
  > com.g.t.sqdz (x 30, rộng 72, cao 22, khoảng 10; ảnh quest-tab-active / quest-tab-inactive 104 × 22, 9 mảnh). Chuỗi của
  > lớp: "NHIỆM VỤ", "Chưa có nhiệm vụ", "Nhiệm vụ hằng ngày", "Đang tìm đường...". Thu/mở bằng sqfd(0,25, sqlr.f()), nhớ ở
  > hud_quest_panel. Chạm dòng nhiệm vụ = tự tìm đường. Chữ đo trên 00-map.png. [Đo-bin + Đo-ảnh]
- `mainTab = Tab(body, "Chính", 30, () => Select(false));` (dòng 34)
  > Tab Chính 30…102, Phụ 112…184, y 157…179 (toạ độ trong root: trừ 150).
- `title = Hu.Txt(body, "Title", "", 16, new Color32(0xff, 0xd7, 0x00, 0xff), true, TextAnchor.MiddleLeft, 28, 29, 250, 21); // Color.GOLD [Đo code com.g.t.sqeb.k/` (dòng 38)
  > Tiêu đề vàng đậm (mép trái 28, chữ hoa 183…195), mục tiêu xanh lá (mép trái 30, tâm ~207), "Ấn để tìm đường" xám (tâm ~224).
- `title = Hu.Txt(body, "Title", "", 16, new Color32(0xff, 0xd7, 0x00, 0xff), true, TextAnchor.MiddleLeft, 28, 29, 250, 21);` (dòng 38)
  > Color.GOLD [Đo code com.g.t.sqeb.k/m/n]
- `goal = Hu.Txt(body, "Goal", "", 14, Hu.Hex(0x00ff00), true, TextAnchor.MiddleLeft, 30, 48, 250, 18);` (dòng 39)
  > Color.GREEN [Đo code com.g.t.sqeb.a/n]
- `hint = Hu.Txt(body, "Hint", "Ấn để tìm đường", 14, Hu.Hex(0xd1d1d1), true, TextAnchor.MiddleLeft, 30, 65, 250, 18);` (dòng 40)
  > d1d1d1 [Đo Frida 30/11 Label, chelthm14]
- `arrow = Hu.Img(root, "Toggle", "unclassified/menu-tamgiac", 0.2f, 28.7f, 26, 40);` (dòng 45)
  > Mũi tên thu bảng: menu-tamgiac nguyên cỡ 26 × 40, phần đặc 2,8…23,6 × 182…215,4 (quét điểm ảnh). [Đo-ảnh]
- `Image bg = Hu.Nine(parent, label, "unclassified/quest-tab-active", 10, 10, 4.5f, 0, x, 7, 72, 22);` (dòng 54)
  > 9 mảnh (20, 20, 9, 0) theo điểm ảnh của bản ×2 = 10, 10, 4,5, 0 đơn vị: góc bo nhỏ như ảnh chụp (tab thấy rộng ~69).
- `void Place(bool instant)` (dòng 80)
  > Thu lại: bảng trượt ra mép trái, mũi tên lật quay sang phải. CÒN MỞ: chưa đọc trạng thái thu (khoảng trượt −290 giữ tạm).
- `Hu.Put(arrow.rectTransform, 0.2f, 28.7f, 26, 40);` (dòng 84)
  > Mở: mũi tên chỉ sang trái (ảnh gốc chỉ phải, vẽ lật) như 00-map; thu: chỉ sang phải.

## Runtime/UI/Screens/World/Hud/HudSelfWindow.cs

- `sealed partial class HudWindows` (dòng 15)
  > "Bản thân" com.g.e.sqca (chạm khung thông tin, hoặc Menu → Nhân vật): tab Trang bị / Chỉ số (com.g.t.sqax: "ĐIỂM TIỀM
  > NĂNG", "CHỈ SỐ") / Kỹ năng (cây com.g.e.sqv); bên trái tên + hệ, "ID:" + nút copy, 10 ô trang bị quanh nhân vật, thanh
  > HP/EXP/thể lực, ô "Ẩn Nón" (com.g.h.sqp); dưới là tiền Xu / Xu khoá / Lượng với nút +, nút "Sắp xếp". [Đo-bin chuỗi]
  > Toạ độ đo trên 01/02/03-avatar.png (khung 102…966 × 7…488), trong khung tính từ góc trên-trái khung.
  > Dữ liệu túi đồ, trang bị, chỉ số chưa có từ server: ô trống, số tạm trong <see cref="HudState"/>.
- `static readonly int[] EquipLeft = { 0, 1, 8, 2, 3 }, EquipRight = { 4, 5, 9, 6, 7 };` (dòng 23)
  > Ô trang bị: cột trái x 29, cột phải x 209, hàng 70 + 49,5 × n, ô 47 × 47; ảnh chờ ui/x1/equip_slot_placeholders
  > (10 ô: 0 mũ, 1 áo, 2 tóc, 3 huy hiệu, 4 vũ khí, 5 nhẫn, 6 cánh, 7 thú, 8 giày, 9 dây chuyền) theo ảnh 01.
  > Kiểm 30/11 bằng icon món đang mặc trong ảnh 01 so với data/icons: ô trên-trái là Nón (Vòng Anh Hùng, mã 130, icon 73,
  > loại 0, nhân vật đội trên trán; trông như dây chuyền), ô phải hàng 2 là Nhẫn (Nhẫn Quỷ, mã 366, icon 154, loại 3; trông
  > như mũ tím), ô phải hàng 3 là Dây Chuyền Chữ Thập (mã 711, icon 311, loại 9). Ô trống thấy được: trái hàng 4 tóc, hàng 5 huy hiệu; phải hàng 4 cánh,
  > hàng 5 thú. Thứ tự dưới khớp cả mười ô [Đo-ảnh 01 + bảng vật phẩm]; ảnh chờ của ô có đồ thì chưa thấy trên máy.
- `Panel(f, "Left", 20, 42, 246, 380);` (dòng 32)
  > Bên trái: khung panel_list 20…266 × 42…422.
- `MockEquipment(f, s);` (dòng 45)
  > MOCK DATA: đồ đang mặc (HudMock.cs)
- `RectTransform stand = Hu.Node(f, "Character", 146, 253, 0, 0);` (dòng 47)
  > Nhân vật giữa hai cột, chân ở (146, 253), cỡ như trên bản đồ (×0,5), quay phải. [Đo-ảnh 01]
- `StatBar(f, "Hp", "unclassified/i-heart", 24, 22, "ui/x1/hud_bar_hp", 322, s.maxHp > 0 ? (float)s.hp / s.maxHp : 0, $"{s.hp}/{s.maxHp}");` (dòng 56)
  > Thanh HP / EXP / thể lực: icon 29…52, thanh 55…254 cao 20, hàng 322, 345,5, 369. Rãnh ui/x1/hud_bar_trough, thanh
  > ui/x1/hud_bar_hp / hud_bar_exp / hud_bar_gold (202 × 20 ×1). Chữ trắng đậm viền tối căn giữa.
- `Image hide = Hu.Img(f, "HideHat", c != null && c.hideHat ? "ui/x1/checkbox_on" : "ui/x1/checkbox_off", 29, 394, 20, 20);` (dòng 61)
  > Ẩn Nón: ô tích ×1 checkbox_off/on 20 × 20 ở (29, 394). Bấm đổi Ẩn Nón (chỉ trên máy).
- `Money(f, "Xu", "unclassified/m-xu", 20, 159, s.xu, true);` (dòng 73)
  > Tiền: ô box_money 9 mảnh, icon, số, nút +. [Đo-ảnh 01: 122…281, 290…451, 459…614 × 439…470]
- `var tabs = new Image[3];` (dòng 78)
  > Tab: 112 × 31 ở x 386,6 / 503 / 619,4, y 43.
- `MockBag(pages[0], s);` (dòng 91)
  > MOCK DATA: đồ trong túi (HudMock.cs)
- `Vector2 size = iconKey.EndsWith("m-gold") ? new Vector2(29, 18) : iconKey.EndsWith("m-xu-lock") ? new Vector2(24, 20) : new Vector2(21, 20);` (dòng 118)
  > Icon giữ tỉ lệ ảnh: m-xu 21 × 20, m-xu-lock 24 × 20, m-gold 29 × 18 (sqh), phóng ×1,25.
- `Label(f, name + " Value", Dots(value), 16, Color.black, false,` (dòng 121)
  > regular16 000000 [Đo Frida 30/11 com.a.sqd a12]
- `if (plus) Hu.Click(Hu.Img(f, name + " Plus", "ui/btn_coin_plus", x + w - 31, 435.5f, 24, 24), TopUp);` (dòng 124)
  > Nút + tròn cam: sqh btn_coin_plus (24 × 24), nhấn btn_coin_plus_pressed.
- `public static string Dots(long v) => v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');` (dòng 128)
  > Số có dấu chấm ngăn nghìn như game ("9.392.274").
- `void BagPage(RectTransform page, HudState s)` (dòng 132)
  > Tab Trang bị: khung lưới 277…845 × 74…422, 10 × 5 ô 46 × 46 bước 49,4 từ (314,4; 91,3); ô khoá slot_locked. Nút "Sắp xếp"
  > btn_blue 707,7…844 × 429…467.
- `void StatsPage(RectTransform page, HudState s)` (dòng 148)
  > Tab Chỉ số (02): "ĐIỂM TIỀM NĂNG" + số điểm còn; 4 thẻ row_card (Cường Lực, Nội Lực / Thân Pháp, Thể Lực) có nút +;
  > "CHỈ SỐ" rồi hai cột chỉ số. Tâm dòng 245 + 20 × n.
- `Label(page, attrs[i] + " Name", attrs[i], 16, Color.black, false,` (dòng 158)
  > regular16 000000 (một dòng đỏ ff0000 trên máy, chưa rõ luật) [Đo Frida 30/11]
- `Label(page, stats[i].Key, stats[i].Key, 16, Color.black, false,` (dòng 173)
  > tên regular16, số chelthm16, BLACK [Đo Frida 30/11]
- `void SkillsPage(RectTransform page, HudState s)` (dòng 191)
  > Tab Kỹ năng (03): cây 9 ô (cột x 312,7 / 403,8 / 493,8 tâm; giữa: 109,7, 230,8, 301,9; hai bên: 198,6, 265, 337 tâm y),
  > đường nối vàng; khung chi tiết bên phải "Chọn kỹ năng để xem chi tiết."; "Điểm kỹ năng: n". Ảnh kỹ năng chưa biết theo hệ:
  > ô trống (chờ dữ liệu).
- `Label(page, "Points", "Điểm kỹ năng: " + s.skillPoints, 16, Color.black, false,` (dòng 195)
  > regular16 000000 [Đo Frida 30/11]

## Runtime/UI/Screens/World/Hud/HudSettingsWindow.cs

- `sealed partial class HudWindows` (dòng 21)
  > Cài đặt com.g.e.sqgn (Menu → Cài đặt). Cả cây scene2d đọc lúc chạy [Đo Frida 30/11 treewalk.js, game 1.1.2]: khung 274,22
  > 520 × 450; ScrollPane (20, 50) 480 × 370, nội dung cao 1112; nhãn chelthm14 0b1b59 cao 16 (mục ở x 0, dòng ở x 12); thanh chọn
  > com.g.t.sqeq (ảnh sqh cK set_seg_track, cL set_seg_on, cM set_seg_press: bảng chuỗi sqeq) gồm TextButton 116 (115) × 34 cách 2;
  > CheckBox 32; hàng trượt com.g.h.sqah: − icon_minus 32, thanh com.g.t.sqeu 218 × 44, + icon_plus 32, số chelthm14 căn phải ô 56,
  > mốc regular14 5a6a80. Thứ tự (y trong nội dung): ĐIỀU KHIỂN 0, Di chuyển 32 [Joystick | 4 nút] 20; MÀN HÌNH 68, Hướng 100
  > [Ngang | Dọc] 88; KHUNG CẢNH 136, Thời gian 156, [Tự động | Sáng | Hoàng hôn | Đêm] 174; ô "Hiệu ứng vũ khí người khác" 214;
  > TRẬN ĐẤU 260; Bảng ghép 280 (50 % / tối đa 120 %), Nhân vật 333 (50 % / 200 %), Chữ thông báo 386 (25 % / 100 %), "Mặc định"
  > 140 × 36 ở (164, 445); ô "Rung máy khi chí mạng" 485; TỰ ĐỘNG 531 (khối com.g.b.sql như cửa sổ Tự động); ÂM THANH 744: "Bật âm
  > thanh" 764, "Nhạc nền" / "Hiệu ứng" (x 40) 800 / 836, Âm lượng 874; THÔNG BÁO 926: "Thông báo boss, chat thế giới" 946;
  > TÀI KHOẢN 990: "ID nhân vật" + id + nút copy 20, "Danh sách chặn (n)" 208 × 32 ở 1040, "Xóa tài khoản" 156 × 32 ở 1080.
  > CÒN MỞ: màu chữ mục đang chọn của thanh chọn (ảnh: nâu 3a2400; Label fontColor đọc được là trắng nên màu đổi lúc vẽ), cách
  > sqeq / sqeu vẽ rãnh, viên, núm trong ô. Chỉ Di chuyển đổi thật chế độ điều khiển; mục khác lưu trên máy hoặc chưa làm gì.
- `b.color = new Color(1, 1, 1, s.autoRepair ? 1 : 0.35f);` (dòng 79)
  > CheckBox màu ffffff/0,35 khi tắt "Tự sửa" [Đo Frida]
- `static void Marks(RectTransform c, float y, string min, string max, float maxW)` (dòng 101)
  > Mốc dưới thanh trượt: regular14 màu 5a6a80, trái ở x 158 (đầu thanh), phải kết thúc ở x 376 (cuối thanh).
- `static void Segments(RectTransform f, string name, string[] options, int selected, float x, float y, float w, float h, Action<int> pick)` (dòng 114)
  > Thanh chọn: rãnh set_seg_track (120 × 34, 9 mảnh), viên set_seg_on (100 × 28) dưới mục đang chọn.
- `static void SliderRow(RectTransform f, string name, float x, float y, int min, int max, int value, Action<int> set)` (dòng 138)
  > Hàng trượt com.g.h.sqah: − (icon_minus 32 ở x, đỉnh +6), thanh com.g.t.sqeu 218 × 44 ở x + 36, + (icon_plus 32 ở
  > x + 258), số "N %" chelthm14 căn phải ô 56 ở x + 290, đỉnh +14. Rãnh / fill / núm set_slider_* (sqh fm, fn, fo) trong ô sqeu:
  > chỗ vẽ CÒN MỞ (giữ cỡ cũ, căn giữa ô).

## Runtime/UI/Screens/World/Hud/HudState.cs

- `public sealed partial class HudState` (dòng 12)
  > Số liệu HUD chưa có trong <see cref="Games.Core.Auth.CharacterRecord"/>: HP, EXP, khu, nhiệm vụ, chấm đỏ, tiền, chỉ số.
  > Trong game các số này đến từ server (s2c/9 và s2c/10 cho HP/EXP, s2c/39 nhiệm vụ, s2c/1172 khu, s2c/1215 thư); remake
  > chưa có gói nên giữ giá trị tạm ở đây (đánh dấu "tạm") để HUD có gì để vẽ. Đổi số rồi gọi <see cref="WorldHud.Refresh"/>.
- `public long hp = 100, maxHp = 100;` (dòng 15)
  > HP hiện tại và tối đa (s2c/9, cập nhật s2c/10 kiểu 2). Tạm: 100/100.
- `public float expPercent;` (dòng 17)
  > Phần trăm EXP trong cấp, 0–100 (HUD = (EXP − mốc cấp) / khoảng cấp). Tạm: 0.
- `public long stamina = 10000, maxStamina = 10000;` (dòng 19)
  > Thể lực (thanh vàng trong Bản thân, "9842/10000"). Tạm.
- `public int zone;` (dòng 22)
  > Khu đang đứng (s2c/1172). Tạm: 0.
- `public int[] zonePopulation = new int[0];` (dòng 25)
  > Số người mỗi khu (Dân số n/20); thiếu thì 0.
- `public bool mailDot, welfareDot;` (dòng 27)
  > Có thư chưa đọc / Phúc lợi chưa nhận: chấm đỏ trên icon (04-push.md).
- `public bool brokenEquip;` (dòng 29)
  > Có đồ hết độ bền: hiện hud_broken_equip.
- `public string questTitle = "", questGoal = "";` (dòng 31)
  > Nhiệm vụ chính đang theo dõi (s2c/39). Rỗng: "Chưa có nhiệm vụ".
- `public int[] attributes = { 0, 0, 0, 0 };` (dòng 36)
  > Điểm tiềm năng đã cộng: Cường Lực, Nội Lực, Thân Pháp, Thể Lực.
- `public List<KeyValuePair<string, string>> stats = new List<KeyValuePair<string, string>>();` (dòng 38)
  > Chỉ số (cặp tên, giá trị) cột trái rồi cột phải, như tab Chỉ số.
- `public int bagOpen = 40;` (dòng 40)
  > Số ô túi đã mở (còn lại vẽ ổ khoá). Túi có 50 ô (10 × 5).
- `public int ping = -1;` (dòng 42)
  > Ping (ms) hiện ở dòng FPS; chưa nối server thì -1 (hiện "--").
- `public sealed class Mail` (dòng 45)
  > Một thư trong Hòm thư (s2c/1215).
- `public sealed class BossRow` (dòng 54)
  > Một dòng bảng Kết quả Bạch Hổ (c2s/1275): tên, cấp, sát thương.
- `public string bossStatus = "", bossSession = "", bossKiller = "", bossMine = "", bossMineValue = "";` (dòng 62)
  > Kết quả Bạch Hổ: dòng trạng thái, phiên, người kết liễu, bảng theo bậc (4 bậc), dòng của mình.
- `public int luckyFlips;` (dòng 68)
  > Số lượt Lật hình may mắn còn lại.
- `public int checkinDay = 1;` (dòng 70)
  > Ngày điểm danh trong tháng (Phúc lợi → Điểm danh), đã điểm danh hôm nay chưa.
- `public static class HudPrefs` (dòng 78)
  > Cài đặt của người chơi, khoá như game (com.mh.sqlr): move_mode (joystick/dpad), hud_quick_grid
  > (open/closed), hud_quest_panel, time_of_day… Lưu ở PlayerPrefs.
- `public static bool Dpad` (dòng 91)
  > Di chuyển bằng 4 nút thay vì joystick (move_mode = dpad). Mặc định joystick.
- `public static bool QuickGridOpen` (dòng 98)
  > Hàng sự kiện góc phải đang mở (hud_quick_grid = open). Mặc định mở.
- `public static bool QuestPanelOpen` (dòng 105)
  > Bảng nhiệm vụ đang mở (hud_quest_panel). Mặc định mở.
- `public static int Orientation` (dòng 112)
  > Hướng màn: 0 Ngang, 1 Dọc (chỉ lưu, remake chưa xoay màn).
- `public static int TimeOfDay` (dòng 119)
  > time_of_day: 0 Tự động, 1 Sáng, 2 Hoàng hôn, 3 Đêm (chỉ lưu).
- `public static bool OtherWeaponFx` (dòng 126)
  > "Hiệu ứng vũ khí người khác" (chỉ lưu). Mặc định bật.
- `public static int BoardScale` (dòng 133)
  > Cỡ bàn ghép trong trận, 50–120 %. Mặc định 100.
- `public static int CharacterScale` (dòng 140)
  > Cỡ nhân vật trong trận, %. Mặc định 100.

## Runtime/UI/Screens/World/Hud/HudStateA.cs

- `public sealed partial class HudState` (dòng 10)
  > Số liệu tạm cho các cửa sổ nhóm A (Nạp Lượng, Tự động, Sổ danh hiệu, Nhiệm vụ, Bạn bè, Sứ quân). Hình dạng theo lớp dữ
  > liệu của game (jadx 1.1.2) và gói server khi đã biết; giá trị là dữ liệu giả (tên người chơi, sứ quân là chỗ giữ chỗ). Xem
  > docs/app/hud-windows.md.
- `public sealed class TopUpPack` (dòng 19)
  > ------------------------------------------------------------------------------------------------ Nạp Lượng
  > Một gói nạp: com.mh.iap.sqc(String sản phẩm, int lượng, int tặng thêm, String tên, String nhãn, int thứ tự, bool hot,
  > bool đã mua). Danh sách đến trong gói s2c/1249 (com.mh.iap.sqb.f7959a = 1249: bool mở, sqc[], String ghi chú) [Đo-bin
  > hằng số; thứ tự trường trong gói: CÒN MỞ]. Giá lấy từ cửa hàng Google Play, chưa có thì game ghi "Chưa có giá".
- `public bool topUpOpen = true;` (dòng 27)
  > s2c/1249: cửa hàng mở; false thì "Cửa hàng nạp tạm đóng, vui lòng quay lại sau."
- `public List<TopUpPack> topUpPacks = new List<TopUpPack>` (dòng 29)
  > Các gói (tạm: 6 gói, giá trống vì remake không nối cửa hàng).
- `new TopUpPack { productId = "luong_1", title = "Gói 1", luong = 16, price = "20.000 đ", sort = 1 },` (dòng 32)
  > Tạm, giống ảnh p16-nap (30/11): tên "Gói n", số Lượng, giá cửa hàng.
- `public int topUpPending;` (dòng 40)
  > Số giao dịch đang xử lý (" giao dịch đang xử lý, Lượng sẽ về hộp thư.") và nợ Lượng do hoàn tiền.
- `public int[] zoneStatus = new int[0];` (dòng 50)
  > ------------------------------------------------------------------------------------------------ Khu vực
  > Trạng thái từng khu, trường g của com.mh.squd (f số khu, g trạng thái, h số người, i sức chứa) trong danh sách com.g.t.sqgc.f
  > [Đo Frida 30/11 heap]. g = 2: số khu và "n/20" vẽ RED (khu 0 16/20 và khu 1 15/20 đều đỏ, nên không theo số người); g = 0:
  > trắng / BLACK. g = 1 (thấy ở lần đọc khác, chưa đọc màu cùng lúc): CÒN MỞ. Thiếu phần tử thì coi 0.
- `public sealed class AutoMob` (dòng 55)
  > ------------------------------------------------------------------------------------------------ Tự động
  > Quái thường của bản đồ đang đứng cho cửa sổ Tự động (tên, cấp, đã chọn). Tạm: ba loài cấp 105–114.
- `public List<AutoMob> autoMobs = new List<AutoMob>();` (dòng 62)
  > M24 Hang Bạch Hổ không có quái thường (ảnh p18-tudong)
- `public int autoSeconds;` (dòng 64)
  > Giờ tự động còn lại (giây; "Giờ tự động còn: ..."), đang chạy, kỹ năng chọn (-1: không dùng).
- `public List<int> autoSkillIds = new List<int> { 2000, 2001, 2002, 2003, 2004, 2006, 2007 };` (dòng 66)
  > Kỹ năng đã học hiện trong dải chọn (mã kỹ năng; icon = ô mã % 1000 của skills/skill&lt;mã / 1000&gt;). Tạm: 7 kỹ năng Lôi như ảnh p18 (không có 2005).
- `public int autoFreeUsed = -1, autoFreeMax;` (dòng 68)
  > Dòng hai của com.mh.a.sqf: lượt miễn phí hôm nay (a / b), -1 nếu không có (game ghi "Mua thêm giờ: …").
- `public bool autoPotion = true;` (dòng 72)
  > "Dùng bình máu khi HP dưới n %" (com.mh.a.sqc: potion, pct).
- `public int[] autoPieceOrder = { 0, 1, 2, 3, 4, 5, 6 };` (dòng 75)
  > Thứ tự ăn quân (com.mh.a.sqs; mã quân 0 kiếm, 1 tim, 2 âm dương, 3 đào, 4 nước, 5 sao, 6 vàng), hai ô tích.
- `public bool autoPickChest = true, autoRepair;` (dòng 78)
  > Tự nhặt rương, tự sửa đồ, và bit các ô được sửa (1 &lt;&lt; i theo com.mh.a.sqo: Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền).
- `public sealed class TitleEntry` (dòng 88)
  > ------------------------------------------------------------------------------------------------ Sổ danh hiệu
  > Một danh hiệu trong sổ: com.mh.ae.sqb(int mã vật phẩm, int nhóm, bool đã có, long hạn (ms, 0 = vĩnh viễn), String cách
  > lấy). Nhóm theo com.mh.ae.sqa: 0 Chung, 1 Sứ quân / Châu, 2 Sự kiện, 3 Mùa [Đo-bin]. Gói server: com.g.r.sqi.a(sqm, int)
  > đọc sổ, opcode [Chưa rõ].
- `public string name = "";` (dòng 95)
  > Tên và số icon (items/i&lt;icon&gt;) game tra trong bảng vật phẩm it1 theo mã (sqa.b, sqr.f8680e); ở đây ghi sẵn.
- `public string desc = "";` (dòng 98)
  > Mô tả và hình danh hiệu (bảng vật phẩm: desc, graphic = sheet vfx/battle/&lt;graphic&gt;, khung đầu, vẽ ×0,45).
- `public int titleWorn = -1;` (dòng 103)
  > Mã vật phẩm danh hiệu đang đeo (com.mh.ae.sqa.f7388e), -1 nếu không đeo.
- `new TitleEntry { itemId = 427, name = "Tân binh Cờ Lau", icon = 210, graphic = 9260, group = 0, source = "Tân thủ nhận khi vào game", desc = "Danh hiệu dành cho` (dòng 107)
  > Tạm: nhóm Chung như ảnh p10-danhhieu (chưa có), một danh hiệu đã có ở nhóm Sứ quân / Châu.
- `public sealed class QuestStep` (dòng 120)
  > ------------------------------------------------------------------------------------------------ Nhiệm vụ
  > Một bước của nhiệm vụ (s2c/39: i32 stt; string nộiDung; i32 thamSố; i32 cần; i32 npcId).
- `public int questId = 61, questStep = 1, questProgress;` (dòng 130)
  > Nhiệm vụ chính đang làm, đúng các trường s2c/39 (10-quests.md#s2c-39): i32 questId; string tên; string môTả; string loại;
  > i32 bướcHiệnTại; i32 tiếnĐộ; bước. Tạm: nhiệm vụ trong ảnh 00-map ("Tiêu diệt Mầm Yêu (0/10)").
- `public sealed class Friend` (dòng 145)
  > ------------------------------------------------------------------------------------------------ Bạn bè
  > Một người bạn: com.mh.sqfd(int id, String tên, int cấp, bool online); danh sách s2c/1196 (trả c2s/1196).
- `public sealed class Clan` (dòng 162)
  > ------------------------------------------------------------------------------------------------ Sứ quân
  > Một sứ quân trong danh sách (c2s/1265 01 → s2c/1265 lệnh 1: tên, cấp, số người/20, kiểu duyệt).
- `public string clanName = "";` (dòng 170)
  > Sứ quân của mình (s2c/1265 lệnh 0; 16 byte 0 = chưa vào). Rỗng: hiện danh sách để xin vào.
- `public string clanLeader = "";` (dòng 174)
  > Tổng quan (ảnh p13-suquan): chủ soái, sức chứa, mốc Thanh thế lên cấp, trần Quân lương, quân công đã góp / trần tuần.
- `public int clanRaidLeft, clanRaidMax, clanBossLeft, clanBossMax;` (dòng 177)
  > Hoạt động: lượt Tiễu phỉ / Phỉ tướng còn trong tuần (còn / tối đa).
- `public sealed class ClanGoal` (dòng 180)
  > Một mục tiêu tuần của sứ quân (icon sq_goal_n, tên, phần mình góp, tiến độ 0–1, đã đạt).
- `public sealed class ClanLog` (dòng 191)
  > Một dòng Nhật ký sứ quân (giờ "HH:mm dd/MM", nội dung).
- `public sealed class ClanMember` (dòng 199)
  > Thành viên sứ quân (Thành viên, Cấp, Chức, Quân công).

## Runtime/UI/Screens/World/Hud/HudStateB.cs

- `public sealed partial class HudState` (dòng 10)
  > Số liệu tạm cho các cửa sổ nhóm B (Thế Giới, Cộng đồng, Bảo Các, BXH, Cẩm nang, các tab Phúc lợi), xếp theo hình gói
  > server sẽ đổ vào (ghi gói ở từng trường). Mặc định rỗng, trừ những thứ server gửi cố định lúc vào game (link Cộng đồng
  > s2c/1271, tab BXH s2c/1254 kiểu 0). Đổ số giả rồi mở cửa sổ; cửa sổ đọc lúc mở.
- `public sealed class RankTab` (dòng 15)
  > ------------------------------------------------------------------------------------------------ BXH (s2c/1254)
  > Một tab BXH (s2c/1254 kiểu 0: u8 tab; string tên; string cột).
- `public sealed class RankRow` (dòng 22)
  > Một dòng BXH (s2c/1254 kiểu 1: i32 hạng; i32 id; string tên; i32 0; i32 giá trị; 0.0.7 thêm i64 "Đạt lúc").
- `public long reachedAt;` (dòng 27)
  > Mốc đạt (ms từ 1970, giờ VN); 0 = không có (tab 12 châu).
- `public sealed class RankList` (dòng 31)
  > Danh sách một tab: các dòng rồi ba số của mình (hạng −1 = "Bạn chưa có tên trong bảng").
- `public List<RankTab> rankTabs = new List<RankTab>` (dòng 39)
  > Tab BXH theo RK1 (game 1.1.1, khai 0.0.7): 7 tab, tên và tên cột do server gửi. [Đo RK1]
- `public List<RankList> rankLists = new List<RankList>();` (dòng 51)
  > Danh sách theo chỉ số tab (thiếu = "Chưa có dữ liệu xếp hạng."). Đổi tab: c2s/1254 01 &lt;tab&gt;.
- `public static readonly string[] ChatChannels = { "Chung", "Lân cận", "Thế giới", "Sứ quân", "Riêng", "Hệ thống" };` (dòng 57)
  > ------------------------------------------------------------------------------------------------ Thế Giới (Trò chuyện)
  > Kênh chat theo thứ tự tab của cửa sổ Trò chuyện (com.mh.d, chuỗi "Chung", "Lân cận"…). Số kênh 0…5 = com.mh.d.sqf.a(int) lúc chạy [Đo Frida]
- `public sealed class ChatLine` (dòng 61)
  > Một tin: Lân cận s2c/1174, Thế giới s2c/1205 (id, tên, nội dung), Riêng s2c/1199, Hệ thống s2c/1256.
- `public int worldChatPrice = 1;` (dòng 69)
  > Lượng mỗi tin Thế giới (gợi ý ô nhập "Chat thế giới mất N lượng / tin"; ảnh p06-thegioi 30/11: 1). [Đo ảnh]
- `public bool hideWorldChat;` (dòng 71)
  > Ô " Ẩn chat thế giới trên màn chơi" (chỉ lưu trên máy).
- `public sealed class SocialLink` (dòng 76)
  > ------------------------------------------------------------------------------------------------ Cộng đồng (s2c/1271)
  > Một link Cộng đồng (s2c/1271: u8 n; n × {u8 loại; i32 ?; string tên; string url}). Loại 1 Fanpage, 2 Nhóm Facebook, 3 Zalo.
- `public List<SocialLink> socialLinks = new List<SocialLink>` (dòng 83)
  > Ba link server gửi lúc vào game (s2c/1271, bh2-2026-11-21, tên rỗng). [Đo]
- `public sealed class MarketCategory` (dòng 93)
  > ------------------------------------------------------------------------------------------------ Bảo Các (Chợ trời)
  > Một mục chợ (s2c/116: i32 mục; string tên; i32 số món).
- `public sealed class MarketItem` (dòng 100)
  > Một món chợ (s2c/1192 loại 1/2): mã, tên (tra data/items.json), người bán, giá Xu, số lượng, phẩm chất, hết hạn.
- `public string timeLeft = "";` (dòng 105)
  > Thời gian còn lại, đã định dạng ("23 giờ 10 phút").
- `public List<MarketItem> marketSelling = new List<MarketItem>();` (dòng 112)
  > Tab Đang bán: c2s/1192 (0, −1, 1) → s2c/1192 loại 2.
- `public sealed class Reward` (dòng 117)
  > ------------------------------------------------------------------------------------------------ Phúc lợi (s2c/1236, s2c/1239)
  > Một phần quà trong mốc (bản ghi vật phẩm: mã, số lượng, khoá). Tên để vẽ khi chưa có bảng vật phẩm.
- `public int itemId, icon = -1, quantity = 1;` (dòng 120)
  > Mã vật phẩm và số hình (data/items.json icon → GameAssets/items/i&lt;icon&gt;.png); −1 = không hình.
- `public sealed class Milestone` (dòng 126)
  > Một mốc (s2c/1236 {i64 mã; i32 điều kiện; i32 n; n × vật phẩm} + trạng thái s2c/1239: 0 chưa đủ, 1 nhận được, 2 đã nhận).
- `public string note = "";` (dòng 132)
  > Dòng thưởng thêm dưới quà (tab Tri ân: "+10% EXP\n+5% Xu khóa"); rỗng = không vẽ hộp. [Đo ảnh p08-wel-trian]
- `public List<Milestone> levelUpMilestones = new List<Milestone>(), onlineMilestones = new List<Milestone>();` (dòng 136)
  > LEVEL_UP (sự kiện 65, tiến độ = cấp) và ONLINE_DAILY (sự kiện 21, tiến độ = phút online hôm nay).
- `public List<Milestone> rechargeMilestones = new List<Milestone>(), spendMilestones = new List<Milestone>();` (dòng 139)
  > RECHARGE_TOTAL ("Đã nạp N") và SPEND_TOTAL ("Đã tiêu N") của tab Tri ân.
- `public sealed class GroupPack` (dòng 143)
  > Một gói Mua chung (com.g.g.sqs, com.mh.m.sqe): giá Lượng, đã mở khoá, số người mua, mốc theo số người mua.
- `public List<Reward> rewards = new List<Reward>();` (dòng 149)
  > Quà trong thẻ gói (ảnh p08-wel-muachung: thẻ "Tân thủ" có 2 ô quà trên nút "Mở khoá").
- `public string groupBuyUntil = "";` (dòng 156)
  > Hết hạn mở bán ("Mở bán đến hết ngày dd-MM-yyyy"); rỗng = "Chương trình chưa mở".
- `public sealed class GiftCode` (dòng 159)
  > Giftcode: danh sách mã đã biết (c2s/1278 u8 0?) với cờ "Đã nhập".
- `public List<Reward> checkinRewards = new List<Reward>();` (dòng 167)
  > 10 quà ngày của CHECKIN_MONTHLY (s2c/1236, thứ tự là chỉ số) và chỉ số quà hôm nay đã nhận (s2c/1232, −1 = chưa).
- `public int checkinYear = 2026, checkinMonth = 11, checkinMask, checkinDaysInMonth = 30;` (dòng 170)
  > Lịch tháng (s2c/1239 CHECKIN_MONTHLY): kỳ "yyyy-MM", mặt nạ ngày đã điểm danh (bit ngày − 1), số ngày của tháng.
- `public List<Milestone> firstChargeMilestones = new List<Milestone>();` (dòng 173)
  > FIRST_CHARGE (Nạp đầu): các mốc quà.

## Runtime/UI/Screens/World/Hud/HudUi.cs

- `enum Edge { TL, TR, BL, BR, T, B, C }` (dòng 9)
  > Góc màn mà một phần tử HUD bám theo (game dùng ExtendViewport: cao 500 cố định, rộng giãn).
- `static class Hu` (dòng 16)
  > Dựng phần tử HUD theo số đo của game. Mọi số là đơn vị stage 1068 × 500 của máy chụp (y tính từ <b>trên</b> xuống, như
  > số đo trên ảnh chụp và lệnh vẽ J2ME); <see cref="Edge"/> chọn góc phần tử bám theo khi màn rộng khác 1068. Canvas Unity
  > cao 600 nên nhân <see cref="S"/> = 1,2.
- `public static RectTransform Put(RectTransform rt, Edge e, float x, float y, float w, float h)` (dòng 38)
  > Đặt hộp (x, y, w, h) đo trên stage 1068 × 500; neo theo <paramref name="e"/>. Với <see cref="Edge.TL"/> số tính từ góc
  > trên-trái của cha, nên dùng được cho con của cửa sổ.
- `public static Image Img(Transform parent, string name, string key, float x, float y, float w, float h, Edge e = Edge.TL)` (dòng 56)
  > Ảnh <paramref name="key"/> vẽ nguyên cỡ hộp. Không có ảnh thì là ô xám mờ để vẫn thấy chỗ.
- `Sprite s = (Art != null ? Art.Get(key) : null) ?? ItemArt.ForKey(key);` (dòng 58)
  > MOCK DATA: mọi hình items/i<N> (ItemArt)
- `public static Image Nine(Transform parent, string name, string key, float l, float r, float t, float b,` (dòng 66)
  > Ảnh 9 mảnh: lề (trái, phải, trên, dưới) theo đơn vị gốc của game, vẽ đúng tỉ lệ stage.
- `Sprite s = (Art != null ? Art.Get(key) : null) ?? ItemArt.ForKey(key);` (dòng 80)
  > MOCK DATA: mọi hình items/i<N> (ItemArt)
- `public static Text Txt(Transform parent, string name, string text, float size, Color color, bool bold,` (dòng 89)
  > Chữ cỡ <paramref name="size"/> đơn vị stage. <paramref name="bold"/> dùng chelthm, không thì chelthm_regular.
  > <paramref name="outline"/> &gt; 0 thêm viền (đơn vị stage) màu <paramref name="stroke"/> (mặc định đen).
- `public static Text Para(Transform parent, string name, string text, float size, Color color, bool bold,` (dòng 109)
  > Chữ nhiều dòng tự xuống dòng trong hộp.
- `public static Button Click(Graphic g, Action click)` (dòng 118)
  > Bấm vào <paramref name="g"/> thì gọi <paramref name="click"/>; tối đi một chút khi đang giữ.
- `b.onClick.AddListener(() => EventSystem.current?.SetSelectedGameObject(null));` (dòng 132)
  > Bỏ chọn nút ngay sau khi bấm: nút còn được chọn thì phím Submit của StandaloneInputModule (Enter, và Space là
  > phím phụ trong InputManager) bấm lại nó mỗi lần nhảy.
- `public static Image Hit(Transform parent, string name, float x, float y, float w, float h, Edge e = Edge.TL)` (dòng 138)
  > Vùng chạm trong suốt (không vẽ gì) phủ hộp.
- `public static void FlipX(RectTransform rt, bool flip = true)` (dòng 146)
  > Lật ngang tại chỗ (ảnh menu-tamgiac gốc chỉ sang phải; game vẽ lật cho mũi tên chỉ sang trái).
- `sealed class HudPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler` (dòng 161)
  > Nút giữ của HUD: chạm đổi sang ảnh nhấn (btn_jump_down, btn_attack_pressed, a11, dpad_*_pressed như game), nhấc tay
  > hoặc kéo ra ngoài thì về ảnh thường. Gọi <see cref="down"/>/<see cref="up"/> (đẩy vào GameInput).
- `sealed class HudSlide : MonoBehaviour` (dòng 202)
  > Trượt một RectTransform tới vị trí đích trong <see cref="seconds"/> giây (giờ thật), như sqfd(0,25f) của game.
- `sealed class HudFitWidth : MonoBehaviour` (dòng 229)
  > Thu nhỏ đều (quanh tâm) khi cha hẹp hơn <see cref="width"/> đơn vị stage.

## Runtime/UI/Screens/World/Hud/HudWelfareB.cs

- `sealed partial class HudWindows` (dòng 16)
  > Các tab Phúc lợi ngoài Điểm danh (com.g.g.sqc, mảng tab sqab: 0 Online com.g.g.sqv, 1 Tri ân sqae, 2 Mua chung sqs,
  > 3 Điểm danh sql, 4 Giftcode sqn, 5 Nạp đầu = null → hộp riêng com.g.g.sqb "Quà Nạp Đầu"). Chữ từ bảng chuỗi từng lớp
  > [Đo-bin]; chỗ đặt đo trên ảnh máy 30/11 (captures/ui2-2026-11-30/p08-wel-*.png, máy 2400 × 1080 lỗ camera bên phải:
  > đơn vị stage = px × 500 / 1080) [Đo ảnh, ±1]. Toạ độ trong code là toạ độ của trang Phúc lợi (= stage − (18, 9)).
  > Dữ liệu: s2c/1236 (mốc) + s2c/1239 (trạng thái 0 chưa đủ / 1 nhận được / 2 đã nhận) theo khoá LEVEL_UP, ONLINE_DAILY,
  > RECHARGE_TOTAL, SPEND_TOTAL, FIRST_CHARGE (18-players-checkin.md). Nút không gửi gì.
- `static readonly Color GiftInk = Hu.Hex(0x5c2e16), GiftAccent = Hu.Hex(0x82321e), GiftMuted = Hu.Hex(0x826450),` (dòng 22)
  > Bảng màu com.g.g.sqd (clinit 1292: 12 lần sqd.a(r, g, b), theo thứ tự khai báo f3807a…f3818l) [Đo code]:
  > a 5c2e16, b 82321e, c 826450, d fff4d6, e 5c2800, f 4a2c18, g ffd640, h 96281e, i 6e503c, j 96877d, k 6e320a, l ffffff.
  > Java xác nhận a, c: ô Giftcode TextField fontColor = sqd.f3807a, messageFontColor = sqd.f3809c. Chỗ dùng các màu khác gán theo
  > ảnh p07/p08 (mỗi màu đo trên ảnh khớp đúng một màu trong bảng).
- `static string WelfareTitle(int tab, string[] names, Transform plateHost = null)` (dòng 30)
  > Tiêu đề tấm theo tab ("Quà Online", "Quà Tri Ân", "Quà Mua Chung", "Điểm Danh", "Giftcode" [Đo-bin + Đo ảnh]); đổi luôn ảnh
  > tấm: Online gift_title_orange, các tab khác gift_title_plum (ảnh p07, p08). <paramref name="plateHost"/> là cha của chữ tiêu đề.
- `static void WelfareTabLabel(Image tab, bool active)` (dòng 49)
  > Chữ tab cột phải của Phúc lợi: tab thường chelthmsd14 trắng có bóng đen 75 % (sqb.v), tab đang chọn chelthm14 sqd.k 6e320a,
  > không viền, không bóng. Tiêu đề tấm: chelthmbd18 trắng viền đen. [Đo Frida b6-*]
- `void WelfareTab(int tab, RectTransform page, HudState s, int level)` (dòng 64)
  > Dựng tab Phúc lợi <paramref name="tab"/> (khác 3) vào trang. Tab 5 mở hộp "Quà Nạp Đầu" riêng (ảnh p08-wel-napdau).
- `static Button GiftBtn(Transform parent, string label, string key, bool dim, float x, float y, float w, float h, Action click)` (dòng 78)
  > Nút ảnh 9 mảnh (btn_yellow / btn_red / btn_plum, CDN ×2), chữ trắng viền; <paramref name="dim"/> tô tối 50 % như
  > nút "Nhận quà" khi không còn mốc nhận được (ảnh p08: nâu = btn_red × 0,5, tím = btn_plum × 0,5). [Đo ảnh]
- `Hu.Txt(bg.transform, "Label", label, 16, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL, 1, Color.black);` (dòng 83)
  > Chữ nút: chelthmbd16 trắng viền đen ("Nhận quà", "Xác nhận", "Mở khoá", "Nạp", "Điểm danh"). [Đo Frida b6-*]
- `static string ShortQty(int q) =>` (dòng 92)
  > Số lượng gọn như ô quà của game: &lt; 10.000 viết đủ ("3000"), từ 10.000 "10K", từ 1.000.000 "1.5Tr" / "1Tr".
  > [Đo Frida b6-trian: "1.5Tr", "1Tr"]
- `static void GiftCell(Transform parent, string name, HudState.Reward r, bool dim, float x, float y, float size = 47)` (dòng 98)
  > Ô quà 47 × 47: nền row_card, hình, ổ khoá lock2 góc trên-trái, số lượng góc dưới-phải; <paramref name="dim"/> tô tối
  > (thẻ đã nhận hay gói chưa mở khoá, ảnh p08-wel-online/muachung). [Đo ảnh]
- `Hu.Txt(cell.transform, "Qty", ShortQty(r.quantity), 14, dim ? Hu.Hex(0x737373) : Color.white, true, TextAnchor.LowerRight, 0, 0,` (dòng 111)
  > Game ghi cả số 1 (ảnh p08: "1" ở góc ô). [Đo ảnh]
  > Số lượng chelthmbd14 trắng; ô tối (thẻ đã nhận / gói khoá) vẽ 737373. [Đo Frida b6-online, b6-muachung]
- `static Image GiftCard(Transform parent, string name, HudState.Milestone m, string label, bool locked, float x, float y, float w, float h,` (dòng 121)
  > Thẻ mốc: gift_card_done (đã nhận, dấu tích) / gift_card_on (nhận được) / gift_card_off (chưa đủ) / gift_card_lock (gói chưa
  > mở khoá); nhãn trên tấm đầu thẻ ở 12 % chiều cao; ô quà 47 cách nhau 52, hai ô một hàng, đầu hàng ở <paramref name="cellTop"/>.
  > [Đo ảnh p08]
- `Color labelInk = !locked && m.state == 1 ? GiftDark : GiftCardInk;` (dòng 128)
  > Nhãn thẻ chelthm16: thẻ nhận được (gift_card_on) sqd.e 5c2800, thẻ khác sqd.f 4a2c18 ("30'" và "60'" ở b6-online). [Đo Frida]
- `Hu.Txt(card.transform, "Label", label, 16, labelInk, true, TextAnchor.MiddleRight, 0, ly - 11, w / 2 + 6, 22);` (dòng 132)
  > "40 [thỏi vàng]": số rồi hình m-gold (ảnh p08-wel-trian).
- `float bw = w * 0.865f, by = cellTop + 52 * ((n + 1) / 2) + 6;` (dòng 147)
  > Hộp xám dưới quà: rộng 87 % thẻ, cao 40, chữ trắng đậm hai dòng (ảnh p08-wel-trian). [Đo ảnh]
- `static RectTransform WelfareScroll(RectTransform page, float height)` (dòng 157)
  > Vùng cuộn dọc của trang (dưới tấm tiêu đề): trang (0, 46, 922, 428). Trả nội dung; toạ độ con = toạ độ trang − 46.
- `static RectTransform CardRow(Transform parent, string name, float x, float y, float w, float h, float contentW)` (dòng 165)
  > Máng gift_trough chứa một hàng thẻ cuộn ngang (Tri ân có 7 thẻ dài hơn máng). Trả nội dung hàng.
- `static void FocusRow(RectTransform row, List<HudState.Milestone> list, float x0, float step, float cardW, float viewW = 877)` (dòng 189)
  > Cuộn hàng thẻ để thấy thẻ đầu tiên chưa nhận (hết thẻ chưa nhận thì cuộn tới cuối): ảnh p08-wel-online có 7 mốc đã nhận và
  > hàng cuộn sát phải (thẻ cuối cách mép 9, thẻ đầu bị che). Quy tắc cuộn: [Còn mở] (log nativecolors b6-online: thẻ "Lv.21" ở x 61, không cuộn hết).
- `static void SectionHeader(Transform parent, string name, string label, bool plum, string progress, string extra, string btnKey,` (dòng 203)
  > Hàng đầu một phần: tấm nhãn gift_label_gold / gift_label_plum 161 × 30 ở x 26,4, chữ tiến độ ở x 203 (nâu đỏ đậm 17), nút
  > "Nhận quà" 140,5 × 35 ở x 762,6. [Đo ảnh p08-wel-online/trian]
- `Hu.Txt(plate.transform, "Text", label, 16, plum ? GiftCream : GiftInk, true, TextAnchor.MiddleCenter, 0, 0, 161, 30);` (dòng 208)
  > Chữ nhãn chelthm16: nhãn vàng sqd.a 5c2e16, nhãn tím sqd.d fff4d6, không viền. [Đo Frida b6-online]
- `static void CheckinCells(RectTransform page, HudState s)` (dòng 224)
  > 10 ô "Có thể nhận được" của tab Điểm danh: quà ngày CHECKIN_MONTHLY (s2c/1236, chỉ số 0…9), mỗi ô GiftCell 47 ở chỗ cũ của
  > HudPanels.Checkin (bước 55,6, hai hàng y 152 / 244); ảnh p07 có hình, ổ khoá và số lượng. Ô quà hôm nay (khi đã điểm danh,
  > <see cref="HudState.checkinRewardIndex"/>) đóng khung. [Đo ảnh p07; dữ liệu 18-players-checkin.md]
- `static RectTransform CheckinScroll(RectTransform page)` (dòng 240)
  > Trang Điểm danh cuộn dọc như game (com.g.g.sql vẽ trong ScrollPane của khung sqf): vùng nhìn (0, 46, 922, 428) của trang; trả nút
  > "Inner" có toạ độ bằng toạ độ trang để code cũ của Checkin giữ nguyên số. Cao nội dung 1100: chữ thấp nhất ("Đã điểm danh n /
  > N ngày") ở toạ độ trang 1074. [Đo Frida b6-welfare: toạ độ vẽ trong nội dung, trang = (x + 18,5; 1099 − y)]
- `static void CheckinCalendar(RectTransform page, HudState s)` (dòng 255)
  > Lịch tháng và mốc tháng của Điểm danh, chữ đặt đúng toạ độ Frida đọc lúc chạy (nativecolors b6-welfare, đổi sang toạ độ trang
  > x + 18,5, 1099 − y): "Tháng m / yyyy" chelthm16 sqd.a tâm (464,5; 643); thứ "T2"…"CN" chelthm14 sqd.i tâm x 284,5 + 60·k, y 684;
  > số ngày chelthm14 canh trái x 263,5 + 60·cột, y 711 + 60·hàng (ngày đã điểm danh và hôm nay sqd.a, ngày khác sqd.j); "Đã điểm danh
  > n / N ngày" chelthm14 sqd.a canh trái (257,5; 1074); mốc tháng: "n / 28 ngày" chelthmbd14 trắng tâm (466,5; 554), "7 / 14 / 21 / 28
  > ngày" chelthm14 sqd.i tâm x 257,5 / 466,5 / 675,5 / 862,5, y 584. [Đo Frida] Ô lịch, thanh mốc và quà mốc: chưa đọc được, chưa vẽ.
- `int first = ((int)new DateTime(s.checkinYear, s.checkinMonth, 1).DayOfWeek + 6) % 7;` (dòng 265)
  > 0 = thứ Hai
- `static void WelfareOnline(RectTransform page, HudState s, int level)` (dòng 288)
  > ---------------------------------------------------------------- Online (com.g.g.sqv: LEVEL_UP + ONLINE_DAILY)
  > Tab Online (ảnh p08-wel-online): "Quà thăng cấp:" (nhãn vàng, "Cấp hiện tại: N", nút btn_red) + hàng thẻ 141 × 196 bước 150,
  > nhãn "Lv.N"; "Quà online:" (nhãn tím, "Hôm nay đã online N phút", nút btn_plum) + thẻ 124 × 172 bước 134, nhãn "N'". Mỗi
  > nút "Nhận quà" nhận mọi mốc đủ điều kiện (c2s/1233 i64 sự kiện 65 / 21). [Đo ảnh; chữ Đo-bin sqv]
- `int maxNeed = 0; foreach (HudState.Milestone m in s.onlineMilestones) maxNeed = Mathf.Max(maxNeed, m.need);` (dòng 311)
  > "n / N phút" chelthmbd14 trắng viền đen, tâm ở toạ độ Frida (718; 110) của nội dung sqv = trang (736; 477), N = mốc lớn nhất.
  > [Đo Frida b6-online] Thanh tiến độ phía sau (sqd.a(batch, q, r, s, …) với q/r/s tính trong sqv.a6) chưa đọc ra số: chưa vẽ.
- `static void WelfareThanks(RectTransform page, HudState s)` (dòng 322)
  > ---------------------------------------------------------------- Tri ân (com.g.g.sqae: RECHARGE_TOTAL + SPEND_TOTAL)
  > Tab Tri ân (ảnh p08-wel-trian): "Quà nạp:" / "Quà tiêu:" (nhãn vàng, nút btn_red), "Đã nạp N [thỏi vàng]",
  > "Chưa đạt mốc" đỏ khi chưa đủ mốc nạp nào; thẻ 126,7 × 174,4 bước 134, nhãn "N [thỏi vàng]", hộp thưởng thêm xám. [Đo ảnh;
  > chữ Đo-bin sqae, "Chưa đạt mốc" Đo ảnh]
- `static void WelfareGroupBuy(RectTransform page, HudState s)` (dòng 346)
  > ---------------------------------------------------------------- Mua chung (com.g.g.sqs)
  > Tab Mua chung (ảnh p08-wel-muachung): "Mở bán đến hết ngày dd-MM-yyyy" (trái) và "Càng nhiều người mua, quà càng nhiều." (phải);
  > huy hiệu gift_medal 60 + thanh gift_bar_track / gift_bar_fill "n/N" (N = mốc lớn nhất); mỗi gói một phần: nhãn vàng "Tên:",
  > máng có thẻ gói gift_pack_gold 164 × 157 (tên, ô quà, nút "Mở khoá" / "Mua thêm") rồi thẻ mốc 129 × 176,7 bước 136 nhãn số người
  > mua, gói chưa mở khoá vẽ gift_card_lock và ô quà tối. [Đo ảnh; chữ Đo-bin sqs]
- `Edge.TL, 1, Color.black);` (dòng 360)
  > chelthmbd14 [Đo Frida]
- `Hu.Txt(card.transform, "Name", pack.name, 16, GiftCream, true, TextAnchor.MiddleCenter, 0, 1, 164, 22, Edge.TL, 1, Color.black);` (dòng 370)
  > chelthmbd16 fff4d6 [Đo Frida]
- `static void WelfareGiftcode(RectTransform page, HudState s)` (dòng 392)
  > ---------------------------------------------------------------- Giftcode (com.g.g.sqn)
  > Tab Giftcode (ảnh p08-wel-giftcode): hai máng gift_trough. Trái 378 × 393: vé gift_ic_ma_qua 64, "Nhập mã quà tặng của bạn:",
  > ô gift_input 330,6 × 54 (gợi ý "Nhập mã tại đây", tối đa 32, chữ giữa), hai dòng "Lưu ý…" đỏ nâu, "Phần thưởng sẽ được gửi vào
  > hộp thư." nhạt, nút "Xác nhận" vàng 140,5 × 34. Phải 497 × 393: nhãn vàng "Danh sách mã quà", dòng gift_row_dim 472 × 72 (mã,
  > ghi chú, "Đã nhập" bên phải, chữ xám khi đã nhập). [Đo ảnh; chữ Đo-bin sqn]
- `public void FirstCharge()` (dòng 446)
  > ---------------------------------------------------------------- Nạp đầu (hộp riêng com.g.g.sqb "Quà Nạp Đầu")
  > Hộp "Quà Nạp Đầu" com.g.g.sqb (khung sqf như Phúc lợi, không có cột tab; ảnh p08-wel-napdau): khung gift_frame 996 × 450 ở
  > (36, 44), tấm gift_title_red, nút đóng gift_btn_close; mỗi mốc FIRST_CHARGE một thẻ gift_column_red 245,6 × 359 (bước 290 từ
  > x 121), nhãn gift_price_tab 188 × 43 ("20K", nâu đậm 20), ô quà hai ô một hàng quanh giữa thẻ, nút "Nạp" vàng 140,5 × 34. [Đo
  > ảnh; chữ Đo-bin sqb]. Không bao giờ nạp: nút chỉ báo trên máy.
- `Image plate = Hu.Img(w, "TitlePlate", "ui/gift_title_red", 357.8f, 5.1f, 352.4f, 77.8f);` (dòng 456)
  > Tấm tiêu đề cùng cỡ với Phúc lợi (352,4 × 77,8, y 5,1), giữa khung (tâm x 534). [Đo ảnh p08-wel-napdau]
- `Hu.Txt(plate.transform, "Title", "Quà Nạp Đầu", 18, Color.white, true, TextAnchor.MiddleCenter, 0, 9.2f, 352.4f, 40, Edge.TL, 1, Color.black);` (dòng 457)
  > chelthmbd18 [Đo Frida]

## Runtime/UI/Screens/World/Hud/HudWindows.cs

- `sealed partial class HudWindows` (dòng 13)
  > Lớp cửa sổ của HUD (Dialog scene2d của game nằm trên stage): khung, tiêu đề, nút đóng, tab, nút bấm dựng từ ảnh skin
  > ui/x1 (panel_dialog_white, panel_plain, title_plate, btn_close, tab, tab_active, btn_blue, btn_gray, panel_list,
  > row_card, frame_corner_*). Mỗi lần chỉ một cửa sổ; mở cửa sổ mới thì đóng cửa sổ cũ. Game không làm tối nền sau cửa sổ
  > (ảnh 01, 05, 09, 16…), nhưng chặn chạm xuống bản đồ. Toạ độ cửa sổ đo trên ảnh chụp UI1 (ước lượng ±2).
- `public static readonly Color Ink = Hu.Hex(0x0b1b59); // [Đo code] bảng màu com.tlgdx.twelvelord.sqb.p = "0b1b59" (clinit 0x2544304)` (dòng 16)
  > Chữ xanh đậm trong cửa sổ (đo ảnh 01: tên, ID, nhãn chỉ số).
- `public static readonly Color Ink = Hu.Hex(0x0b1b59);` (dòng 16)
  > [Đo code] bảng màu com.tlgdx.twelvelord.sqb.p = "0b1b59" (clinit 0x2544304)
- `public static readonly Color GroupInk = Hu.Hex(0x416cae); // [Đo code] com.tlgdx.twelvelord.sqb.n = "416cae"` (dòng 18)
  > Tiêu đề nhóm của Menu ("Nhân vật", "Xã hội"…), xanh nhạt. [Đo-ảnh 07]
- `public static readonly Color GroupInk = Hu.Hex(0x416cae);` (dòng 18)
  > [Đo code] com.tlgdx.twelvelord.sqb.n = "416cae"
- `public static readonly Color Muted = Hu.Hex(0x5f6b85);` (dòng 19)
  > [Đo code] "5f6b85" (bảng chuỗi com.g.r.sqa, com.g.p.sqcj, com.g.a.sqn)
- `RectTransform Begin(string name, bool outsideCloses)` (dòng 53)
  > Lớp chặn chạm phủ màn (trong suốt); <paramref name="outsideCloses"/>: chạm ra ngoài thì đóng (Menu).
- `RectTransform Dialog(string name, string title, float x, float y, float w, float h,` (dòng 70)
  > Khung Dialog của game (com.g.e.sqba và các Dialog cùng skin): nền draw-bg-dlg-white = NinePatch(panel_dialog_white,
  > 20, 20, 44, 20) và bảng nội dung lùi đúng (20, 44, 20, 20); 4 góc com.g.e.sqas (Image 36 × 36); tấm tiêu đề com.g.e.sqiu
  > 240 × 40 giữa khung, đỉnh cao hơn mép khung 5; nút đóng btn-close Button 36 × 36 sát góc trên-phải khung. [Đo Frida 30/11
  > treewalk.js: Bạn bè, Nhiệm vụ, Sứ quân, Khu vực, Thư, Sự kiện, Bạch Hổ, Cài đặt cùng các số này; tiêu đề chelthmbd18]
- `RectTransform root = Begin(name, false);` (dòng 75)
  > (x, y, w, h) là hộp mà toạ độ nội dung tính theo; khung thật nới thêm (growL, growT, growR, growB) cho khớp mép khung
  > đo bằng edges.py trên ảnh (mép viền xanh nhạt), không phải dời từng phần tử bên trong.
- `Hu.Txt(plate.transform, "Title", title, 18, Color.white, true, TextAnchor.MiddleCenter, 0, 0, plateW, plateH, Edge.TL, 1, Color.black);` (dòng 83)
  > chelthmbd18: trắng viền BLACK [Đo code com.mh.sqey]
- `const float c = 36;` (dòng 92)
  > frame_corner_* 36 × 36 ×1 vẽ 1 : 1 (góc đo ~35 trên ảnh 09)
- `static Button Btn(Transform parent, string label, bool blue, float x, float y, float w, float h, Action click)` (dòng 109)
  > Nút chữ: btn_blue / btn_gray (×1, 9 mảnh), chữ trắng đậm viền tối.
- `Color.black);` (dòng 114)
  > TextButton btn-*-bd-16: chelthmbd16 trắng viền BLACK [Đo code com.g.sqe.a()]
- `static Image Tab(Transform parent, string label, bool active, float x, float y, float w, float h, Action click)` (dòng 119)
  > Tab: tab_active vàng (đang chọn) / tab xanh (116 × 50 ×1, 9 mảnh), chữ trắng đậm viền tối.
- `Image bg = Hu.Nine(parent, label, active ? "ui/x1/tab_active" : "ui/x1/tab", 14, 14, 14, 14, x, y, w, h);` (dòng 121)
  > btn-tab NinePatch 14×4 [Đo Frida treewalk]
- `Color.black);` (dòng 123)
  > btn-tab / btn-tab-active: chelthmbd16 trắng viền BLACK [Đo code com.g.sqe.a()]
- `public void Todo(string title)` (dòng 160)
  > ---------------------------------------------------------------------------------------------------- Chưa làm
  > Mục chưa dựng được giống game: cửa sổ nhỏ "Chưa làm".
- `public void Menu()` (dòng 174)
  > ---------------------------------------------------------------------------------------------------- Menu ≡
  > Menu ≡: com.g.e.sqbl (Dialog). Rộng 300 (màn dọc: min(300, 0,82 × rộng)), table3.top().right().padTop(150) → khung dính
  > mép phải, đỉnh ở y 150 (đo 07-menu: 768…1068 × 152…490). Tiêu đề "Menu". Bốn nhóm, mỗi mục com.g.t.sqce(icon, ảnh cũ, nhãn,
  > id) trong lưới 4 cột com.g.t.sqcc. [Đo-bin sqbl.java:53-97] Đo ảnh: tiêu đề nhóm tâm y 211,7 (+84 mỗi nhóm), icon 44 tâm
  > +31, nhãn tâm +62,5; cột tâm x 812,5 + 70 × cột; vùng cuộn 200…462. Chạm ra ngoài thì đóng.
- `Image frame = Hu.Nine(root, "Frame", "ui/x1/panel_plain", 16, 16, 16, 16, 768, 150, 300, 342, Edge.TR);` (dòng 178)
  > Khung đo (edges.py): 768…1068 × 150…492.
- `("unclassified/i-char", "Nhân vật", () => hud.OpenSelf(0)),` (dòng 189)
  > id 1 → com.g.e.sqca
- `("unclassified/i-title-badge", "Danh hiệu", Titles),` (dòng 190)
  > id 14 → com.g.r.sqa
- `("unclassified/i-task", "Nhiệm vụ", () => Quests()),` (dòng 191)
  > id 3 → com.g.e.sqir
- `("unclassified/i-book", "Bảo điển", BaoDien),` (dòng 192)
  > id 8 → com.g.e.sqr
- `("unclassified/i-friend", "Bạn bè", Friends),` (dòng 196)
  > id 6 → com.g.e.sqbe
- `("unclassified/i-clan", "Sứ quân", () => Clan()),` (dòng 197)
  > id 12 → com.g.p.sqi
- `("unclassified/i-ctg", "Thế Giới", World),` (dòng 198)
  > id 5 → com.g.e.sqkb (HudWindowsB)
- `("unclassified/i-social", "Cộng đồng", Community),` (dòng 199)
  > id 16 → com.g.e.sqai (HudWindowsB)
- `("unclassified/i-market", "Bảo Các", Market),` (dòng 203)
  > id 17 → Chợ trời com.g.e.sqdi [Đo trên máy p04: Menu → Bảo Các mở Chợ trời] (HudWindowsB)
- `("ui/btn_topup", "Nạp Lượng", TopUp),` (dòng 204)
  > id 18, chỉ khi IAP bật → com.g.g.sqag
- `("unclassified/i-rank", "BXH", Ranking),` (dòng 205)
  > id 7 → com.g.e.sqfr, c2s/1254 (HudWindowsB)
- `("unclassified/i-tutorial", "Cẩm nang", Guide),` (dòng 209)
  > id 9 → com.g.e.sqbw (HudGuide)
- `("unclassified/i-config", "Cài đặt", Settings),` (dòng 210)
  > id 13 → com.g.e.sqgn
- `("unclassified/i-logout", "Đăng xuất", hud.AskLogout),` (dòng 211)
  > id 10
- `for (int g = 0; g < groups.Length; g++)` (dòng 215)
  > Toạ độ trong vùng cuộn: gốc (772, 200) trên stage.
- `Label(icon.transform, "Label", item.label, 14, Ink, false,` (dòng 226)
  > regular14 0b1b59 [Đo Frida 30/11 com.a.sqd a12]

## Runtime/UI/Screens/World/Hud/HudWindowsA.cs

- `sealed partial class HudWindows` (dòng 14)
  > Cửa sổ HUD nhóm A: Nạp Lượng (com.g.g.sqag), Tự động (com.g.b.sqa), Sổ danh hiệu (com.g.r.sqa), Nhiệm vụ (com.g.e.sqir),
  > Bạn bè (com.g.e.sqbe), Sứ quân (com.g.p.sqi). Chữ lấy từ bảng chuỗi native của từng lớp (docs/app/hud-windows.md); khung,
  > chỗ đặt, cỡ chữ và màu đo trên ảnh máy captures/ui2-2026-11-30 (p10–p18, 30/11) [Đo ảnh, ±1 đơn vị stage]. Toạ độ trong mỗi
  > cửa sổ tính từ góc trên-trái khung ngoài. Không nối server: bấm nút chỉ đổi trên máy, không gửi gì, Nạp không mua gì.
- `static readonly Color NavyA = Hu.Hex(0x0b1b59);      // com.tlgdx.twelvelord.sqb.p "0b1b59" (clinit 0x2544304); ảnh 0c1c5a` (dòng 17)
  > Màu chữ lấy từ code [Đo code]; chỗ dùng chọn theo ảnh p10–p18 (màu đo trên ảnh gần nhất), xem docs/app/hud-windows.md.
- `static readonly Color NavyA = Hu.Hex(0x0b1b59);` (dòng 17)
  > com.tlgdx.twelvelord.sqb.p "0b1b59" (clinit 0x2544304); ảnh 0c1c5a
- `static readonly Color SlateA = Hu.Hex(0x26324f);` (dòng 18)
  > com.g.p.sqcj / com.g.r.sqa "26324f" (bảng chuỗi); ảnh 34405b
- `static readonly Color GreyA = Hu.Hex(0x5f6b85);` (dòng 19)
  > com.g.p.sqcj "5f6b85"; ảnh 727e95
- `static readonly Color MissingInk = Hu.Hex(0x5f6b85);` (dòng 20)
  > com.g.r.sqa "5f6b85"; ảnh 5f6b85
- `static readonly Color StatusInk = Hu.Hex(0x5f6b85);` (dòng 21)
  > com.g.r.sqa "5f6b85"; ảnh 767c87 (chữ regular14 mảnh nên nhạt hơn)
- `static readonly Color DescInk = Hu.Hex(0x26324f);` (dòng 22)
  > com.g.r.sqa "26324f"; ảnh 3d4964
- `static readonly Color SourceInk = Hu.Hex(0xd06a10);` (dòng 23)
  > com.g.r.sqa "d06a10"; ảnh d17b2e
- `static readonly Color OwnedInk = Hu.Hex(0x1f8a3a), ExpireInk = Hu.Hex(0xd06a10), DarkInk = Hu.Hex(0x26324f);` (dòng 24)
  > com.g.r.sqa
- `static readonly Color GreenA = Hu.Hex(0x228b22);` (dòng 25)
  > Color.FOREST (com.g.a.sqc.a: dòng bạn online); ảnh 2f9131 / 309232
- `static readonly Color MemberInk = Hu.Hex(0xd06a10);` (dòng 26)
  > com.g.p.sqcj "d06a10"; ảnh d06b11
- `static readonly Color GoalDoneInk = Hu.Hex(0x1f8a3a);` (dòng 27)
  > com.g.p.sqcj "1f8a3a"; ảnh 31934b
- `static readonly Color LightGrayA = Hu.Hex(0xbfbfbf);` (dòng 28)
  > Color.LIGHT_GRAY (com.g.a.sqc.a: dòng bạn offline)
- `static readonly Color RedA = Hu.Hex(0xff0000);` (dòng 29)
  > Color.RED: tên nhiệm vụ regular18 ff0000 [Đo Frida 30/11 com.a.sqd a13]
- `static readonly Color NapBrown = Hu.Hex(0x5c2e16), NapPlate = Hu.Hex(0x4a2c18), NapNote = Hu.Hex(0x82321e);` (dòng 33)
  > Màu của com.g.g.sqag: clinit 0x3025a0c dựng 10 màu bằng sqag.a(r, g, b) ("(III)Lcom/badlogic/gdx/graphics/Color;"; r = w8,
  > g = w4, b = w9): 82321e, be1e1e, 8a281a, fffaf0, 4a2c18, 5c2818, 48423e, 5c2e16, fff4d6, 862c12. [Đo code] Chỗ dùng theo ảnh
  > p16: nhãn và số 5c2e16 (ảnh 5d2f16 / 5b2e16), tên gói 4a2c18 (ảnh 4b2c18), dòng ghi chú 82321e (ảnh 82331f).
- `RectTransform Win(string name, string title, float left, float top, float w, float h, float scale = 1)` (dòng 41)
  > Khung Dialog của game (xem <see cref="Dialog"/>) ở hộp ngoài (<paramref name="left"/>, <paramref name="top"/>) trên stage,
  > cỡ <paramref name="w"/> × <paramref name="h"/> theo đơn vị của cửa sổ. Cửa sổ cao quá stage thì game thu cả Dialog (Sổ danh hiệu
  > 1068/1143 = 0,9344, Bản thân 1068/1079), <paramref name="scale"/> làm như vậy quanh góc trên-trái. [Đo Frida 30/11 treewalk.js]
  > Trả khung (gốc toạ độ = góc trên-trái khung ngoài, đơn vị cửa sổ).
- `static Button BtnA(Transform parent, string label, string style, float x, float y, float w, float h, Action click, float size = 17)` (dòng 53)
  > Nút chữ kiểu skin: btn-yellow-bd-16 (btn_yellow), btn-red-bd-16 (btn_red), btn-green-bd-16 (btn_green),
  > blue-bd-2-16 / btn-blue-bd-14 (btn_blue), btn-gray-bd-16 (btn_gray).
- `Color stroke = Color.black;` (dòng 57)
  > TextButton btn-*-bd-16: chelthmbd16 trắng viền BLACK [Đo code com.g.sqe.a()]
- `static Image CheckA(Transform parent, string label, bool on, float x, float y, Action<bool> changed, float size = 14, float box = 32)` (dòng 65)
  > Ô tích skin (checkbox_off/on ×1) và nhãn bên phải; bấm đổi trên máy.
  > CheckBox style default của skin: ảnh checkbox_off/on vẽ 32 × 32, nhãn chelthm14 0b1b59 cách ô 6, cao 16, giữa ô
  > (CheckBox 32 cao; Cài đặt, Tự động) [Đo Frida 30/11 treewalk.js / stagewalk.js].
- `static InputField FieldA(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h)` (dòng 84)
  > Ô nhập tf-18 (chelthm18 0b1b59, docs/app/ui-colors.md). Nền: CÒN MỞ (default/tf-14 dùng NinePatch khung-12 10×4;
  > nền của tf-18 chưa đọc), tạm vẽ input_bg ×1 9 mảnh.
- `static float WidthA(Text t) => t.preferredWidth / Hu.S;` (dòng 110)
  > Bề rộng chữ theo đơn vị stage (để đặt icon ngay sau số).
- `public static string ExpiryText(long ms)` (dòng 114)
  > "Còn 3 ngày 5 giờ" / "Vĩnh viễn" / "Đã hết hạn" / "Còn dưới 1 phút" như com.mh.ae.sqe.a(long, long). [Đo-bin chuỗi;
  > CÒN MỞ: thứ tự ghép trong sqe.a8 0x2305760 chưa đọc]
- `public void TopUp()` (dòng 136)
  > ------------------------------------------------------------------------------------------------ Nạp Lượng
  > Nạp Lượng com.g.g.sqag (lớp nền com.g.g.sqf). Đọc trên đối tượng đang chạy [Đo Frida 30/11 heapfields.js + treewalk.js]:
  > khung sqf k, l, m, n = (34, 42) 1000 × 454; vùng thẻ ScrollPane com.g.g.sqj (58, 78) 952 × 400; com.g.g.sqai: dải đầu 48, thẻ
  > rộng 146, cao 332, cách 8, lề trái 18 (6 thẻ: 916). Chữ (lệnh vẽ com.a.sqd, toạ độ trong sqj): "Lượng hiện có:" chelthm16
  > 5c2e16 giữa x 88, đỉnh 10; số Lượng chelthm18 82321e trái x 190; ghi chú chelthm16 82321e; trong thẻ: "Gói n" chelthm14 4a2c18
  > giữa, đỉnh 27; số Lượng chelthm18 5c2e16 đỉnh 189 (số + thỏi vàng giữa thẻ); giá chelthmbd16 trắng giữa, đỉnh 294.
  > CÒN MỞ (giữ số đo ảnh p16): chỗ vẽ ảnh thẻ trong ô 146 × 332 (thấy lùi ~2 hai bên, xuống 11,5), tấm tiêu đề cam, nút đóng, nhãn
  > vàng, hình iap_pile và nút giá; thẻ HOT, đã mua, tặng thêm. Chỉ là giao diện: bấm thẻ không mua.
- `Hu.Txt(plate.transform, "Title", "Nạp Lượng", 19, Color.white, true, TextAnchor.MiddleCenter, 0, 17, 331, 34, Edge.TL, 1, Color.black);` (dòng 146)
  > chelthmbd18 viền BLACK
- `int n = s.topUpPacks.Count;` (dòng 166)
  > Ô thẻ theo com.g.g.sqai (146 × 332, cách 8, lề 18; hơn 6 gói thì cuộn ngang, lề 10). Ảnh thẻ vẽ lùi trong ô như ảnh p16.
- `float x = slotX + 1.8f, y = slotY + 11.5f, w = slotW - 4.3f, h = slotH - 3;` (dòng 172)
  > CÒN MỞ: lùi đo ảnh p16
- `Hu.Click(card, null);` (dòng 175)
  > chỉ giao diện: không mua
- `float ox = slotX - x, oy = slotY - y;` (dòng 178)
  > gốc ô của game trong thẻ
- `float pileW = Mathf.Min(w - 8, 136), pileH = pileW * 116f / 136f;` (dòng 181)
  > Hình iap_pile_1…6 (272 × 232 ×2 = 136 × 116 gốc) vẽ gần nguyên cỡ (rộng thẻ − 8), giữa y 98,5 trong thẻ. [Đo ảnh p16]
- `if (p.bonus > 0)` (dòng 187)
  > CÒN MỞ: chưa thấy gói có tặng thêm, chỗ vẽ chưa đọc
- `public void Auto(bool bottom = false)` (dòng 218)
  > ------------------------------------------------------------------------------------------------ Tự động
  > Tự động com.g.b.sqa (sqba "Tự động"). Vị trí mọi nhãn đọc lúc chạy (stagewalk.js, 30/11) [Đo Frida], khớp hàm dựng Java
  > [Đo code]: khung 284,14 500 × 466 (cột rộng 460 = sqa.f2356c ở (20, 44); vùng cuộn cao 348: nút "Bắt đầu" 130 × 40 ở (185, 400)
  > trong khung, cách 8). Toạ độ dưới đây tính trong vùng cuộn: nhãn chelthm14 0b1b59 cao 16: "Giờ tự động còn" 10, dòng hai 28,
  > "Chọn quái" 54, danh sách 74…254 (CheckBox 32 ở x 18, đỉnh 90 + 34n), "Kỹ năng" 262, dải 282…352 (com.g.b.sqi 42 × 42; bước và
  > ô tích bên dưới: CÒN MỞ, đo ảnh), ghi chú 354, bình máu 376 (ô 32 ở x 0, TextField 64 × 36, "%" x 294), "Thứ tự ưu tiên" 422,
  > lời dẫn 442 (2 dòng, 31), quân 36 trong ô 50 bước 54 (đỉnh 477) và số thứ tự chelthm14 1…7 dưới quân (521), trạng thái 539,
  > nút 100 / 100 / 110 × 36 ở x 0 / 108 / 216 đỉnh 561, ô "Ưu tiên ăn hàng 4, 5" 603, lời chú x 24 đỉnh 637, ô "HP thấp" 674,
  > "Chỉ tự dừng" 714, "Nhặt rương" 742, lời chú 762 (31), "Tự nhặt" 797, "Tự sửa" 833, 7 ô sửa đồ x 24 / 103 / 179 / 302 đỉnh 869
  > + 36n (mờ 0,35 khi tắt "Tự sửa", như Cài đặt). <paramref name="bottom"/>: cuộn xuống cuối.
- `string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };` (dòng 280)
  > com.mh.a.sqo.f6863c: Nón, Áo, Vũ khí, Nhẫn, Cánh, Giày, Dây chuyền; 4 cột. [Đo code + Đo Frida]
- `void PieceOrder(RectTransform c, HudState s, float W)` (dòng 306)
  > com.g.b.sqp [Đo Frida 30/11 stagewalk + Đo code hằng 36/50/4/36]: lời dẫn (2 dòng), hàng quân 36 trong ô 50 bước 54, số
  > thứ tự dưới mỗi quân, dòng trạng thái, nút "&lt; Trước" / "Sau &gt;" 100 × 36, "Mặc định" 110 × 36 (cách 8), hai ô tích.
- `static readonly Dictionary<int, Vector2> TitleArtSize = new Dictionary<int, Vector2>` (dòng 355)
  > ------------------------------------------------------------------------------------------------ Sổ danh hiệu
  > Cỡ khung đầu (điểm ảnh) của sheet danh hiệu vfx/battle/9260…9291, đọc từ &lt;id&gt;.fx.bytes (bản ghi đầu: x, y,
  > w, h big-endian ở byte 12). Khung đầu luôn ở góc trên-trái sheet. [Đo-bin tệp fx]
- `static Sprite TitleArt(int graphic, out Vector2 size)` (dòng 370)
  > Khung đầu của hình danh hiệu <paramref name="graphic"/>, hoặc null nếu chưa có trong HudArt.
- `public void Titles()` (dòng 392)
  > Menu → Danh hiệu: "Sổ danh hiệu" com.g.r.sqa (sqba). Số đo đọc trên cây scene2d lúc chạy (treewalk.js, đơn vị cửa sổ, cửa sổ thu
  > 0,9344 quanh góc trên-trái ở stage 207,4; 4,8) [Đo Frida 30/11]: khung 700 × 518; tab com.g.t.sqfj ở y 46, TextButton cao 32,
  > rộng 116 (138 cho "Sứ quân / Châu"), x 103 / 221 / 361 / 479; danh sách (20, 86) 340 × 400, dòng com.g.r.sqm (50, 106 + 66n)
  > 280 × 60; cột phải: hình (372, 86) 308 × 72, khung chi tiết (372, 162) 308 × 272, chữ lùi 14. Chữ (lệnh vẽ com.a.sqd, Frida
  > nativecolors.js): dòng: tên chelthm16 ở (66, 11), trạng thái regular14 ở (66, 33); chi tiết: tên chelthm18 giữa, đỉnh 14; trạng
  > thái regular14 giữa, đỉnh 42; mô tả regular14 đỉnh 65, dòng cao 20, "Cách lấy" ngay sau. Nút Đeo / Tháo 120 × 40 dưới khung chi
  > tiết cách 8 (Java hàm dựng sqa: table3 72 + 4 + 272 + 8). Màu: bảng chuỗi sqa (Frida statfields: c 0b1b59, d 26324f, e 5f6b85,
  > f 1f8a3a, g d06a10).
- `float aw = size.x * 0.45f, ah = size.y * 0.45f;` (dòng 449)
  > com.g.r.sqm.f5075d = 0,45
- `desc.lineSpacing = 20f / (14 * 1.16f);` (dòng 457)
  > dòng cao 20 (đỉnh 65 → 85 → 105)
- `static (string name, string desc, int graphic, int icon) TitleInfo(HudState.TitleEntry e)` (dòng 477)
  > Tên, mô tả, hình và icon của danh hiệu: lấy ở mục, thiếu thì tra bảng vật phẩm (ItemArt.Catalog) như game (sqa.b).
- `static Image ItemIconA(Transform parent, string name, int icon, float x, float y, float size)` (dòng 487)
  > Icon vật phẩm: HudArt items/i&lt;icon&gt;, không có thì ItemArt.
- `public void Quests(int tab = 0)` (dòng 513)
  > ------------------------------------------------------------------------------------------------ Nhiệm vụ
  > Nhiệm vụ com.g.e.sqir [Đo Frida 30/11 treewalk.js + nativecolors.js]: khung 233,65 602 × 364; tab com.g.t.sqfj "Chính" /
  > "Phụ" TextButton 116 × 32 ở (183, 44) / (301, 44); Stack nội dung (20, 76) 562 × 268 (ScrollPane inventory-detail), com.g.t.sqcn
  > lùi 14 (534 × 240). Chữ com.g.t.sqcn: tên regular18 RED giữa, đỉnh 14; bước regular16 trái x 14, đỉnh 36 + 20n (xong
  > LIGHT_GRAY, đang làm FOREST, sau BLACK); mô tả regular16 BLACK ngay sau bước cuối, dòng cao 20. Phụ: "Chưa có thông tin nhiệm
  > vụ." regular16 BLACK. Dữ liệu s2c/39, mở bảng không gửi gói.
- `public void Friends()` (dòng 560)
  > ------------------------------------------------------------------------------------------------ Bạn bè
  > Bạn bè com.g.e.sqbe [Đo Frida 30/11 treewalk.js + nativecolors.js]: khung 300,70 468 × 354; ScrollPane "inventory" (20, 44)
  > 428 × 290, danh sách com.g.t.sqbn lùi 14 (400 × 262). Dòng com.g.a.sqc: tên regular18 0b1b59 ở (24, 14) trong ScrollPane, dòng
  > hai "Lv n - Đang online" regular16 FOREST ở (24, 36); offline " - Đang offline" LIGHT_GRAY (chuỗi + màu trong com.g.a.sqc.a,
  > Đo code). Bước dòng 46 (hằng com.g.a.sqc.a = 46 đọc Frida, sqbe.b() nạp 46). Chạm dòng: popup com.g.h.sqbe "Chat với …" / "Xóa"
  > (hỏi "Xóa … khỏi danh sách bạn bè?", Xóa / Hủy). Chấm online và popup: Còn mở (xem docs). Không gửi gì.
- `const float ClanL = 24, ClanW = 472;` (dòng 612)
  > ------------------------------------------------------------------------------------------------ Sứ quân
  > Sứ quân com.g.p.sqi: khung 274,16 520 × 462; nội dung (Stack) từ (20, 44) rộng 480. [Đo Frida 30/11 treewalk.js]
- `public void Clan(int tab = 0)` (dòng 620)
  > Sứ quân com.g.p.sqi (sqba "Sứ quân") [Đo Frida 30/11 treewalk.js + nativecolors.js, đơn vị trong khung]: khung 274,16
  > 520 × 462; tab com.g.t.sqfj (ScrollPane 480 × 36 ở (20, 44)) TextButton 116 × 32 ở x 24 / 142 / 260 / 378, y 46; nội dung
  > Stack (20, 80) 480 × 350. Tài khoản thành viên có 4 tab "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký". Màn chưa vào sứ quân
  > và các nút của Chủ soái: Còn mở (chưa có tài khoản ở trạng thái đó). Không gửi gì.
- `void ClanList(RectTransform f, HudState s)` (dòng 629)
  > Màn chưa vào sứ quân: chữ từ bảng chuỗi com.g.p.sqi [Đo code]; chỗ đặt CÒN MỞ (giữ bố cục cũ, chưa có trạng thái này để đọc).
- `static void ClanOverview(RectTransform page, HudState s)` (dòng 688)
  > Tổng quan [Đo Frida 30/11]: cờ com.g.p.sqa (28, 88) 64 × 80 (sq_banner_n); com.g.p.sqcx (106, 88) 386 × 80: tên
  > chelthm18 0b1b59 đỉnh 89, "Cấp n, a / b quân" và "Chủ soái: …" regular16 26324f đỉnh 111 / 131; bốn dòng chỉ số đỉnh 176 + 30n,
  > cao 30: icon com.g.p.sqa (31) 24 × 30, nhãn sqcx (63) 126 rộng regular16 0b1b59, thanh com.g.p.sqat (189) 150 rộng, số sqcx (339)
  > 150 rộng căn phải regular16 26324f, chữ cách đỉnh dòng 5; cáo thị com.g.p.sqce (24, 306) 472 × 74 (lề 10, 10, 4, 4), chữ regular16
  > 26324f đỉnh 333; nút "Góp" btn-yellow-bd-16 và "Rời" btn-red-bd-16 124 × 40 ở (131, 384) / (265, 384).
- `Hu.Img(page, rows[i].label + " Trough", "ui/x1/hud_bar_trough", 189, top + 8, 150, 14);` (dòng 714)
  > Ống và thanh trong com.g.p.sqat (150 × 30): cỡ vẽ 150 × 14 giữa ô là CÒN MỞ (đo ảnh).
- `static void ClanActivity(RectTransform page, HudState s)` (dòng 735)
  > Hoạt động [Đo Frida 30/11]: ScrollPane (20, 80) 480 × 350, thẻ com.g.p.sqce rộng 472 ở x 4: Tiễu phỉ / Phỉ tướng / Tranh
  > hùng đỉnh 6 / 72 / 138 cao 60 (icon com.g.p.sqa 48 ở (14, +6); tên chelthm18 0b1b59 ở (72, +11); dòng phụ regular14 5f6b85 ở
  > (72, +33); nút "Xem" 90 × 34 ở (376, +13)); thẻ trạng thái đỉnh 206 cao 53 (chelthm16 0b1b59 giữa +8; regular14 5f6b85 giữa
  > +28); "Mục tiêu tuần" chelthm16 0b1b59 ở (4, 271); mục tiêu đỉnh 297 + 50n cao 46: icon 28 ở (14, +9), tên regular16 26324f ở
  > (52, +5), "Bạn góp n" regular14 5f6b85 ở (52, +25), bên phải ô 150 ở x 316: "Đã đạt" regular14 1f8a3a hay "a / b" regular14
  > 26324f căn phải +8, thanh com.g.p.sqat 150 × 14 ở +26.
- `static void ClanMembers(RectTransform page, HudState s)` (dòng 779)
  > Thành viên [Đo Frida 30/11]: đầu cột (bảng 480 × 26 ở (20, 82)) chelthm16 0b1b59 đỉnh 85: "Thành viên" trái x 43 (196),
  > "Cấp" giữa ô (239, 46), "Chức" giữa ô (285, 96), "Quân công" phải ô (381, 92); danh sách com.g.p.sqcb (20, 108) 480 × 266; dòng
  > com.g.p.sqce (44, 128 + 46n) 432 × 40: chấm online 14 × 15 ở (54, +13), mũ theo chức 20 × 20 ở (74, +10), tên chelthm16 ở
  > (100, +10) ô 150 (Chủ soái 0b1b59, còn lại d06a10 bảng chuỗi sqcj), cấp / chức regular16 26324f giữa ô (250, 46) / (296, 96),
  > icon quân công 20 ở (396, +10), số regular16 26324f phải ô (416, 50). Mũ: Chủ soái sq_role_4, Tinh binh sq_role_1 (ảnh p13);
  > chức khác CÒN MỞ.
- `static void ClanLog(RectTransform page, HudState s)` (dòng 806)
  > Nhật ký [Đo Frida 30/11]: com.g.p.sqcb (20, 84) 480 × 342; dòng com.g.p.sqce (36, 104 + 53n) 448 × 47 (lề 10, 10, 4, 4):
  > giờ regular14 5f6b85 ở (+10, +5), nội dung regular16 26324f ở (+10, +22). Trống: "Chưa có nhật ký." (bảng chuỗi).
- `internal static void DemoClan(HudState s)` (dòng 824)
  > Dữ liệu giả "đã vào sứ quân" cho mock hud-clan-member, cùng số với ảnh p13 nhưng tên là chỗ giữ chỗ.

## Runtime/UI/Screens/World/Hud/HudWindowsB.cs

- `sealed partial class HudWindows` (dòng 16)
  > Cửa sổ nhóm B mở từ Menu ≡: Thế Giới (Trò chuyện, com.g.e.sqkb), Cộng đồng (com.g.e.sqai), Bảo Các (Chợ trời,
  > com.g.e.sqdi), BXH (com.g.e.sqfr + dòng com.g.a.sqj). Cẩm nang ở HudGuide.cs, các tab Phúc lợi ở HudWelfareB.cs.
  > Chữ lấy từ bảng chuỗi của lớp trong libgdx-flashds.so (1.1.2) [Đo-bin]; cỡ lấy từ hằng Java/native khi có [Đo-bin], còn lại
  > lấy từ ảnh máy hay Frida (walkall/stagewalk/nativecolors) ghi ở từng chỗ; số chưa đọc được từ code hay Frida ghi [Còn mở].
  > Ghi chép: docs/app/hud-windows.md.
  > Không cửa sổ nào gửi gói: nút mua/gửi/nạp chỉ báo "Chưa nối máy chủ".
- `static readonly Color SqbGray = Hu.Hex(0x666666), SqbBlue = Hu.Hex(0x416cae), Navy = Hu.Hex(0x0b1b59), SqbRed = Hu.Hex(0xfe0000),` (dòng 22)
  > ---- Bảng màu đọc từ code (docs/app/hud-windows.md#bảng-màu-nhóm-b). [Đo code]
  > com.tlgdx.twelvelord.sqb (clinit 884: Color.valueOf theo thứ tự khai báo, new Color(0,4,0,4,0,4,1), new Color(0,0,0,0,75)).
- `static readonly Color GdxRed = new Color(1, 0, 0, 1);` (dòng 25)
  > Đỏ Color.RED ff0000 (giá, "Trang n/N" ở Chợ trời: Frida đo set = ff0000, không phải sqb.r fe0000). [Đo Frida]
- `static readonly Color GdxGray = new Color(0.5f, 0.5f, 0.5f, 1), GdxDarkGray = new Color(0.25f, 0.25f, 0.25f, 1),` (dòng 27)
  > Hằng màu libGDX: GRAY (0,5), DARK_GRAY (0,25), LIGHT_GRAY (0,75).
- `public bool OpenB(string name)` (dòng 35)
  > Tên mở cửa sổ nhóm B cho <see cref="WorldHud.Open"/> (mock, phím tắt): world, chat-near, community, market, market-sell,
  > market-selling, ranking, ranking-N (tab N), guide, guide-N (tab N), welfare-online, welfare-thanks, welfare-groupbuy,
  > welfare-giftcode, welfare-firstcharge. Trả false nếu không phải tên của nhóm B.
- `bool ScrollToEnd(string path)` (dòng 74)
  > Cuộn vùng cuộn <paramref name="path"/> của cửa sổ đang mở xuống cuối (mock lịch Điểm danh, thanh Quà online).
- `int cut = path.LastIndexOf('/');` (dòng 77)
  > Trang cũ bị Destroy cuối khung nên có thể còn một "Scroll" cũ: lấy con cùng tên sau cùng.
- `static InputField Field(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h,` (dòng 98)
  > Ô nhập: chữ sqb.p, gợi ý DARK_GRAY (style tf-18, com.g.sqe.a() [Đo code]). Ảnh nền ô (input_bg ×1, 9 mảnh 6): [Còn mở].
- `placeholder = GdxDarkGray,` (dòng 108)
  > skin tf-*: messageFontColor = Color.DARK_GRAY (com.g.sqe) [Đo code]
- `static Image[] TabRow(Transform parent, string name, string[] labels, int active, float x, float y, float w, float h,` (dòng 119)
  > Hàng tab cuộn ngang (com.g.t.sqfj trong ScrollPane khi tab dài hơn chỗ). Trả các tab.
- `static void Clear(Transform t)` (dòng 152)
  > Xoá hết con của <paramref name="t"/>: tách khỏi cha trước rồi mới Destroy (Destroy chạy cuối khung), để
  > childCount / GetChild ngay sau đó chỉ thấy các con mới dựng.
- `static void VBar(ScrollRect scroll, float viewW, float viewH)` (dòng 167)
  > Thanh cuộn dọc như ScrollPaneStyle "default"/"inventory" của skin (com.g.sqe.a(): vScroll = "kscroll" = ui/scroll_track_v.png,
  > vScrollKnob = "scroll" = ui/scroll_knob_v.png; skin trace 0x268a600, 0x268d018) [Đo code]: rộng bằng ảnh (15), sát mép phải
  > của vùng cuộn như libGDX vẽ (x = rộng − 15). Ẩn khi nội dung không dài hơn vùng nhìn.
- `static Text Azuki(Text t)` (dòng 185)
  > Đổi chữ sang phông azuki (Hu.Art.title): số hạng BXH azuki24 / azukibd16. [Đo Frida]
- `static string NoTags(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("<", "<\u200B");` (dòng 192)
  > Chặn thẻ rich text trong chữ người chơi/server: chèn ký tự rộng 0 sau mỗi '&lt;' để Text không đọc thành thẻ.
- `static void ItemCell(Transform parent, string name, int icon, string label, int quantity, bool locked, float x, float y, float size)` (dòng 195)
  > Ô vật phẩm: nền row_card, hình items/i&lt;icon&gt; nếu có, không thì tên tắt; số lượng góc dưới phải; ổ khoá nhỏ khi khoá.
- `Hu.Txt(cell.transform, "Qty", Dots(quantity), 14, Color.white, true, TextAnchor.LowerRight, 0, 0, size - 3, size - 1, Edge.TL, 1, Color.black);` (dòng 201)
  > chelthmbd14 [Đo Frida]
- `if (locked) Hu.Img(cell.transform, "Lock", "unclassified/lock2", 2, 1, 10, 12);` (dòng 203)
  > Ổ khoá nhỏ góc trên-trái như ô quà Điểm danh (ảnh 20): lock2 10 × 12 (sqh.h) [Đo-bin tên + cỡ; chỗ Đo-ảnh 20 ước lượng].
- `static Image IconTab(Transform parent, string label, string icon, bool active, float x, float y, float w, float h, Action click,` (dòng 209)
  > ------------------------------------------------------------------------------------------------ Thế Giới (Trò chuyện)
  > Tab có hình bên trái chữ (tab kênh chat chat_ch_* 18, tab chợ). Chữ dời sang phải để cả cụm nằm giữa. [Đo ảnh p06]
- `public void World() => Chat(HudState.ChatWorld);` (dòng 229)
  > Thế Giới (Menu id 5) và nút mở rộng của khung chat: cửa sổ "Trò chuyện" com.g.e.sqkb (hằng 720 × 436 [Đo-bin]). Đo trên ảnh
  > p06-thegioi (30/11): khung 157…911 × 14…477 (754 × 463, giữa màn); 6 tab có hình kênh 114 × 30 bước 117,8 từ (23,4; 46): Chung,
  > Lân cận, Thế giới, Sứ quân, Riêng, Hệ thống; danh sách panel_list xanh nhạt (17,8; 83) 718 × 280, rỗng "Chưa có tin nhắn nào."
  > đen 17; ô "Ẩn chat thế giới trên màn chơi" (ô 19 ở (18,4; 375), chữ đậm xanh đậm 16); ô nhập (17,8; 407) 620,6 × 38, gợi ý
  > Thế giới "Chat thế giới mất N lượng / tin" (N = 1 trên ảnh); nút "Gửi" btn_blue (648,4; 408) 87 × 37. [Đo ảnh; chữ Đo-bin]
  > Gửi Thế giới tốn Lượng: ở đây chỉ báo trên máy (gói gửi chat Thế giới chưa bắt, 09-players-chat.md).
- `Text empty = Label(list.transform, "Empty", "Chưa có tin nhắn nào.", 16, Color.black, false, TextAnchor.MiddleCenter, 0, -10, W, 280);` (dòng 238)
  > trên tâm 10 (ảnh p06)
- `string who = string.IsNullOrEmpty(line.name) ? "" : $"<color=#9fd3ff>{NoTags(line.name)}</color>: ";` (dòng 260)
  > Tên: com.g.t.sqba.o 9fd3ff; kênh: sqba.a(kênh) [Đo Frida]; màu chữ nội dung tin trong cửa sổ: [Còn mở], giữ sqb.p.
- `string hint = k switch` (dòng 271)
  > Gợi ý ô nhập theo kênh (chuỗi sqkb, com.mh.d.sqi). Thế giới: "Chat thế giới mất N lượng / tin" (ảnh p06). [Đo-bin + Đo ảnh]
- `static Color ChannelColor(int channel) => channel switch` (dòng 324)
  > Màu kênh = com.g.t.sqba.a(int kênh), gọi lúc chạy bằng Frida 30/11 (chan.js): 0 Chung d6d6d6, 1 Lân cận d6d6d6, 2 Thế giới ffb347,
  > 3 Sứ quân 8fe07a, 4 Riêng ff9ac1, 5 Hệ thống ff7a6e; tên kênh com.mh.d.sqf.a(int) 0…5 = Chung, Lân cận, Thế giới, Sứ quân, Riêng,
  > Hệ thống (đúng thứ tự tab, = HudState.Chat*). Màu tên com.g.t.sqba.o 9fd3ff. [Đo Frida]
- `public void Community()` (dòng 341)
  > ------------------------------------------------------------------------------------------------ Cộng đồng
  > Cộng đồng (Menu id 16): com.g.e.sqai extends sqba("Cộng đồng"), lưới 3 cột, ô 124 [Đo-bin]. Ảnh p15-congdong: khung 307…761 ×
  > 146…346 (454 × 200, giữa màn); hình 60 × 60 tâm cách nhau 124 (tâm cột đầu x 103 trong khung), đỉnh 73; nhãn đậm xanh đậm 16
  > tâm y 149. Link s2c/1271: loại 1 Fanpage, 2 Nhóm Facebook, 3 Zalo (đúng thứ tự trên ảnh). [Đo ảnh]
- `public void Ranking()` (dòng 379)
  > ------------------------------------------------------------------------------------------------ BXH
  > BXH (Menu id 7): "Bảng xếp hạng" com.g.e.sqfr, dòng com.g.a.sqj [Đo-bin]. Ảnh p17-bxh: khung 288…779 × 44…447 (491 × 403); tab
  > 114 × 30,5 bước 117,8 từ (19,4; 45), hàng tab rộng 453,6 cuộn ngang; panel_list (18,4; 77) 455 × 308,5; đầu bảng đậm xanh đậm 16
  > tâm y 101: "Hạng" tâm x 63,7, "Tên nhân vật" 212, cột số 383,7; dòng = thẻ row_card trắng 405,6 × 38 ở x 33, bước 43,9 từ y 117;
  > huy hiệu rank_medal 51 × 30,6 (số trắng đè lên), hạng khác số đậm đen 22; tên ở giữa (17, tâm y +9,6), "Đạt lúc dd/MM/yyyy HH:mm"
  > xám 808080 15 (tâm +28); số 18 tâm x 350,7; dòng của mình (33; 328,8) nền vàng row_card_selected, "Bạn chưa có tên trong bảng"
  > 18 giữa. [Đo ảnh]. Đổi tab gửi c2s/1254 01 &lt;tab&gt; (11-panels.md).
- `VBar(scroll, 425, 207);` (dòng 388)
  > ScrollPane(list, skin) style "default" (sqfr.c 0x2b99574), setFadeScrollBars(true) [Đo code]
- `Azuki(Hu.Txt(row, "Rank", rank.ToString(), 16, Color.white, true, TextAnchor.MiddleCenter, 15.7f, 0, 30, 38, Edge.TL, 1, Color.black));` (dòng 429)
  > Số trên huy hiệu: azukibd16 trắng viền đen; hạng khác: azuki24 đen. [Đo Frida b4-bxh]
- `static string AtText(long ms) =>` (dòng 439)
  > "23/11/2026 18:53" (giờ VN) như RK1 và ảnh p17. [Đo]
- `public void Market()` (dòng 454)
  > ------------------------------------------------------------------------------------------------ Bảo Các (Chợ trời)
  > Bảo Các (Menu id 17) mở cửa sổ "Chợ trời" com.g.e.sqdi [Đo ảnh p04-baocac]. Khung 89…978 × 22…472 (889 × 450). Tab Mua / Bán /
  > Đang bán 114 × 31 bước 117,8 từ (19,4; 43,6) (có hình riêng trên ảnh, chưa tìm được tên ảnh); hàng mục kiểu chip (btn_yellow
  > chọn / btn_gray) 116 × 25,6 bước 122 từ (20,5; 83,6); panel_list (19,4; 115,8) 853 × 228; món xếp 2 cột: thẻ row_card 396 ×
  > 66,7 ở x 36 / 441,6, bước dọc 76 từ y 132,5; trong thẻ: ô hình 47 ở (9,4; 9,4), tên xanh đậm 17 ở x 63,9 tâm y 16, "Giá: N" đỏ
  > ff0101 17 tâm y 36 + hình Xu, thời gian còn cam fe7f01 17 canh phải ở x 387; "Trang n/N" đỏ 17 tâm (444; 373) với mũi tên
  > icon_next 22 ở x 502,7 (icon_prev đối xứng khi trang &gt; 1); "Làm mới" btn_blue (733; 353,6) 137 × 39; ba ô tiền box_money
  > 159,5 × 31 ở x 18 / 187,7 / 358, y 407,5. [Đo ảnh] Chữ tab Bán / Đang bán [Đo-bin]. Gói: c2s/116, c2s/1192 (0, mục, trang)
  > — không gửi; Mua / Rao bán / Rút về không làm gì (UI thôi).
- `RectTransform f = Dialog("Market", "Chợ trời", 87, 19, 894, 456);` (dòng 458)
  > Khung sqas (87, 19, 894, 456) trên stage; nút đóng 36 × 36 ở (945, 19). [Đo Frida walkall 30/11, wa-market-mua.log]
- `float[] tw = { 116, 116, 125 };` (dòng 476)
  > sqfj tab: TextButton 116 × 32 (tab cuối 125), bước 118, góc (20, 46) trong khung; hình 26 × 26 trái chữ. [Đo Frida walkall]
- `static void ChipRow(Transform parent, string[] labels, int active, float x, float y, float w, float h, float chipW, float step, Action<int> pick)` (dòng 493)
  > Hàng mục kiểu chip: btn_yellow (chọn) / btn_gray, chữ trắng đậm viền. [Đo ảnh p04]
- `Hu.Txt(chips[i].transform, "Label", labels[i], 14, Color.white, true, TextAnchor.MiddleCenter, 0, 0, chipW, h, Edge.TL, 1, Color.black);` (dòng 515)
  > btn-chip: chelthmbd14 [Đo Frida]
- `if (cats.Length > 0)` (dòng 530)
  > Hàng mục: ScrollPane (20, 80, 854, 38) cuộn ngang; chip TextButton 120 × 28 bước 122 ở y +5 ("Vật Phẩm Khác" 126). [Đo Frida walkall]
- `void PageRow(RectTransform page, HudState s)` (dòng 541)
  > Hàng dưới của Mua và Đang bán: com.g.t.sqdt 260 × 30 ở (317, 361) trong khung ("Trang n/N" đỏ regular16 + mũi tên), nút "Làm mới"
  > (com.g.e.sqff) 140 × 42 ở (734, 355). [Đo Frida walkall] Chỗ mũi tên trong sqdt: [Còn mở] giữ số đo ảnh p04.
- `void MarketSell(RectTransform page, HudState s)` (dòng 561)
  > Tab Bán (wa-market-ban.log): nhãn "Chọn vật phẩm trong hành trang để rao bán" regular14, màu actor sqb.n 416cae, góc (20, 80) rộng
  > 267 cao 26, canh trái; ScrollPane (20, 106, 854, 290) chứa lưới túi com.g.t.sqck (34, 120, 826 × 262): ô 48, cách 2, lề 14
  > (hằng sqck f5604g/f5606i/f5605h), 16 cột vừa 826. Ô chưa mở vẽ ổ khoá. [Đo Frida walkall + Đo-bin] Lề trên của hàng ô: [Còn mở].
- `void MarketSelling(RectTransform page, HudState s)` (dòng 578)
  > Tab Đang bán (wa-market-dangban.log): ScrollPane (20, 80, 854, 268), danh sách sqar lề 14; rỗng "Bạn chưa ký gửi vật phẩm
  > nào." regular16 đen (nativecolors). Hàng dưới như Mua. [Đo Frida]
- `void MarketList(RectTransform page, List<HudState.MarketItem> items, float top, float h, string emptyText, bool mine = false)` (dòng 589)
  > Danh sách món: ScrollPane style "inventory" ở (20, top) 854 × h, thanh cuộn 15 luôn hiện (fadeScrollBars false lúc chạy), nội dung
  > com.g.a.sqar lề 14. Mỗi món: tên regular16 sqb.p cho mọi phẩm chất (Frida: "Lôi Kiếm", "Ma Kiếm" đều 0b1b59), "Giá: N" ff0000,
  > thời gian còn ff7f00. [Đo Frida] Thẻ món 396 × 66,7 và chỗ chữ trong thẻ: đo ảnh p04, [Còn mở]. Nút "Rút về" của món đang bán: [Còn mở].

## Runtime/UI/Screens/World/Hud/WorldHud.cs

- `public sealed class WorldHud` (dòng 17)
  > HUD của màn bản đồ như game (com.mh.sqlf.create, native 0x1123b38; ghi chép scratchpad hud.md → docs/app): khung thông tin
  > nhân vật, cụm nút trên-phải, hàng sự kiện, khung nhiệm vụ, nút điều khiển (joystick / 4 nút, nhảy, đánh, đổi mục tiêu),
  > chat và các cửa sổ. Thứ tự vẽ như game (dưới → trên): khung thông tin (J2ME) → bảng nhiệm vụ → cụm góc phải → điều khiển
  > → khung chat + nút chat → dải 18+ và dòng FPS → cửa sổ (Dialog trên stage).
  > Điều khiển ghi vào <see cref="Games.Controls.GameInput"/> (Move, Jump, Attack); WorldScreen đọc từ đó để cho nhân vật đi.
  > Việc cần server (đổi mục tiêu, chọn khu, tìm đường, gửi chat) báo ra bằng sự kiện để WorldScreen nối.
- `public event Action SwitchTarget;` (dòng 32)
  > Bấm nút đổi mục tiêu (btn-analog-10 → sqan: chọn mục tiêu kế tiếp).
- `public event Action QuestPathFind;` (dòng 34)
  > Chạm dòng nhiệm vụ: tự tìm đường ("Đang tìm đường...").
- `public event Action<int> ZoneSelected;` (dòng 36)
  > Chọn khu trong cửa sổ Khu vực (game gửi c2s/1173). HUD đã đổi số khu trên ô "Khu N".
- `public event Action<string> ChatSent;` (dòng 38)
  > Gửi một dòng chat Lân cận (game gửi c2s/1174). HUD đã thêm dòng vào khung chat.
- `public event Action AppearanceChanged;` (dòng 40)
  > Ngoại hình nhân vật vừa đổi trên máy (Ẩn Nón): vẽ lại nhân vật trên bản đồ.
- `chat.Expand += () => windows.Chat(HudState.ChatNear);` (dòng 68)
  > HUD group B: cửa sổ Trò chuyện com.g.e.sqkb, mở ở kênh Lân cận (CÒN MỞ: kênh mở đầu chưa đọc)
- `Hu.Img(root, "AgeBanner", "ui/x1/age_banner", 255, 0, 246, 48);` (dòng 71)
  > Dải 18+ ui/x1/age_banner (492 × 96) vẽ 246 × 48 ở (255, 0) (tải trong com.d.sqk). [Đo-ảnh 00-map: 254…498 × 0…47]
- `fps = Hu.Txt(root, "Fps", "", 14, Color.white, true, TextAnchor.LowerLeft, 11, 472, 260, 19, Edge.BL, 1);` (dòng 73)
  > "FPS: n | Ping: nms" (com.mh.x.sqn): chữ trắng đậm viền, mép trái 11, đáy 490. [Đo-bin chuỗi + Đo-ảnh]
- `public HudState State { get; } = new HudState();` (dòng 78)
  > Số liệu tạm của HUD (HP, EXP, khu, nhiệm vụ…) cho tới khi có gói server.
- `public void Show(CharacterRecord character, MapData map)` (dòng 85)
  > Đổ dữ liệu nhân vật và bản đồ vào HUD (gọi khi vào bản đồ và khi số liệu đổi).
- `public void Refresh()` (dòng 93)
  > Vẽ lại theo <see cref="State"/> và nhân vật hiện tại.
- `internal void SelectZone(int zone)` (dòng 101)
  > Tạm thời: game gửi c2s/1173 rồi chờ s2c đổi khu; ở đây đổi luôn trên máy.
- `public void SetQuickRowOpen(bool open, bool instant = false) => cluster.SetOpen(open, instant);` (dòng 119)
  > Thu/mở hàng sự kiện góc phải (mũi tên ◄), trượt 0,25 s; <paramref name="instant"/> đặt ngay.
- `public void ShowTarget(string text)` (dòng 129)
  > ATTACK: thẻ mục tiêu góc trên-trái (chữ sqlp.L dựng trong sqlp.j() 0x1279d7c: quái "tên lv cấp", NPC tên). Frida 30/11
  > (captures/atk1-2026-11-30/combo1.out, chọn Heo Mọi): vẽ "Heo Mọi lv7" bằng com.a.sqd a11 (0x6ca8fc), phông chelthmsd14,
  > màu ffd700, tại (22, 132) đơn vị stage, neo 8 (trái-trên như tên quái). Dấu iconfocus đứng trước chữ: Còn mở. null hay
  > rỗng thì ẩn.
- `public void AddChat(string channel, string name, string text, Color? channelColor = null) => chat.Add(channel, name, text, channelColor);` (dòng 147)
  > Thêm một dòng vào khung chat (tin từ server: s2c/1174, s2c/1205).
- `public bool Open(string name)` (dòng 153)
  > Mở một phần của HUD theo tên (cho mock và phím tắt): menu, self, self-stats, self-skills, mail, settings, worldmap,
  > zone, events, welfare, baodien, bachho, chat, todo. Trả false nếu không biết tên.
- `case "nap": windows.TopUp(); return true;` (dòng 172)
  > HUD group A
- `default: return windows.OpenB(name);` (dòng 184)
  > HUD group B: HudWindowsB.OpenB
- `public bool WindowOpen => windows.Current != null || logoutDialog != null;` (dòng 189)
  > Đang mở cửa sổ (Bản thân, Menu…): nhân vật đứng yên như khi game mở cửa sổ.
- `internal void LookChanged()` (dòng 192)
  > Ngoại hình nhân vật đổi (Ẩn Nón): vẽ lại HUD và báo <see cref="AppearanceChanged"/>.
- `public void CloseAll()` (dòng 199)
  > Đóng cửa sổ đang mở và khung chat.

## Tests/EditMode/AttackTests.cs

- `public class AttackTests` (dòng 8)
  > Nút chém trên bản đồ: trạng thái 4, bảng tick sqci.b[0], hộp đánh, chọn và đổi mục tiêu (MapAttack, PlatformBody.Attack.cs).
- `static MapLayout Floor()` (dòng 11)
  > 10 cột × 8 hàng không khí (15), hàng 6 là đất (27).
- `b.Step(1, 0, true);` (dòng 42)
  > Bấm chạy và nhảy trong lúc chém: game không có nhánh cho trạng thái 4 trong sqcf.a, nên không đi, không nhảy.
- `Assert.AreEqual((487f, 528f, 39f, 48f), MapAttack.Box(462 + 12.5f, 528 + 48, true));` (dòng 73)
  > Frida 30/11: m = (462, 528, 25, 48) quay phải → n = (487, 528, 39, 48); m = (298, 349) quay trái → n = (259, 349).
- `var mobs = new List<MobWalker> { Mob(400, 248), Mob(330, 248), Mob(230, 248) };` (dòng 82)
  > Giữa hitbox x = 300, chân y = 288: quay phải hộp đánh [312,5; 351,5], quay trái [248,5; 287,5], cao [240; 288].
- `Assert.AreEqual(1, MapAttack.Target(300, 288, true, mobs), "quay phải: con trước mặt");` (dòng 84)
  > Hitbox quái rộng C − 18 = 32: con 1 [330; 362] ở bên phải, con 2 [230; 262] ở bên trái, con 0 xa.
- `MobWalker pig = Mob(2750, 419);` (dòng 96)
  > selwatch2.out: m = (2690, 432), Heo Mọi B = 419; chọn ở A − m.a = 54, chưa ở 60; giữ ở 96, bỏ ở 102.
- `Assert.AreEqual((480f, 840f), NpcPoint(352, 608), "Hương Lão Trần Bá");` (dòng 115)
  > combo1.out: sqjn.d, e của NPC M1; chỗ chân MapPlace (đơn vị server) như UiMock.M1Places.
- `var c = new List<(float x, float y)> { (600, 248), (320, 248), (995, 248), (150, 248), (300, 495), (5, 248), (990, 490) };` (dòng 127)
  > sqlp.i(): khung = |camX| + 10 … |camX| + rộng − 10, |camY| + 10 … |camY| + cao − 10, so ≤ hai đầu; giữ thứ tự danh sách.
- `int t = MapAttack.NextTarget(c, -1, 0, 0, 1000, 500);` (dòng 129)
  > Camera (0, 0), 1000 × 500: khung [10; 990] × [10; 490]. Ngoài: 2 (995), 4 (y 495), 5 (x 5). Trong: 0, 1, 3, 6 (mép).

## Tests/EditMode/CharacterFxTests.cs

- `public class CharacterFxTests` (dòng 8)
  > Tên, thẻ sứ quân và hiệu ứng vũ khí quanh nhân vật bản đồ (docs/app/character-sprites.md#tên-và-thẻ, #hiệu-ứng-vũ-khí).
- `int[] tiers = { 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 4, 4 };` (dòng 14)
  > Bậc theo q.sqe.d: +1…+4 không sáng, +5…+8 bậc 1, +9…+12 bậc 2, +13, +14 bậc 3, +15, +16 bậc 4.
- `const string Wfx = @"{` (dòng 57)
  > Rút gọn từ wfx_83199.dat (GameAssets/vfx/world): hai khung loop, một khung smear.
- `int cx = CharacterLabelLayout.CenterX(300);` (dòng 105)
  > Khung có đỉnh ở y = 100 (y xuống), mép trái 300; phông 14: tên ở 100 − 14 − 10.
- `Assert.AreEqual(342 - 27, CharacterLabelLayout.IconLeft(cx, 30));` (dòng 114)
  > Chữ "SuQuanA" rộng 30: cả hàng 20 + 4 + 30 = 54 căn giữa.
- `Assert.AreEqual(17, CharacterLabelLayout.NameLineHeight);` (dòng 121)
  > Frida 30/11: chelthmsd14 getLineHeight 14,583 → b() = (int)(× 1,2) = 17; tên vẽ ở y(sqlp.b) − 27.
- `Assert.AreEqual(1, CharacterLook.RecolorChannel(0));` (dòng 138)
  > com.mh.ac.sqa.a(ô): thân, mặt da; ô tóc/mũ màu tóc; áo, vũ khí không đổi.
- `public class CharacterPoseTests` (dòng 153)
  > Tư thế nhảy (động tác 3) và rơi (động tác 4) đọc từ chính các tấm trong GameAssets/characters: chân là của lớp thân 99000,
  > mọi lớp có cùng số bước nên không lớp nào bị kẹp sang bước khác (docs/app/character-sprites.md#nhảy-và-rơi).
- `for (int tick = 0; tick < 3; tick++)` (dòng 191)
  > sqci G3: m[0] = {0, 0, 0} (Frida), rồi hàng 1 giữ bước 1; G4: m[0] = {0, 0}, rồi bước 1; chạm đất bước 2.
- `foreach (int outfit in new[] { CharacterLook.MaleClothing, CharacterLook.FemaleClothing })` (dòng 205)
  > Rơi bước 1 (tay dang, chân duỗi, như video ở 3,85 s): chân thân 99000 thò dưới áo mặc định của cả hai giới.
- `Assert.AreEqual(Span(body, 3, 0).bottom, Span(Load(CharacterLook.FemaleClothing), 3, 0).bottom, 2);` (dòng 208)
  > Lên bước 0 (3 tick thu chân lúc bật): đáy thân trùng đáy áo 79900, chân nằm sau váy và kiếm, đúng như tấm vẽ.
- `Assert.GreaterOrEqual(Span(Load(77400), 4, 1).bottom + 4, Span(body, 4, 1).bottom);` (dòng 210)
  > Bộ 77400 của nhân vật trong video có giày đỏ ngay trong tấm áo: đáy áo xuống tới đáy thân khi rơi.

## Tests/EditMode/CoreTests.cs

- `var m = new Move(6, 2, 7, 2);` (dòng 48)
  > Hàng 7: "00123012", đổi (6,2)=0 với (7,2)=1 thành "000" ở hàng 7.
- `Assert.AreEqual(5, o.Total);` (dòng 90)
  > Đoạn F00 ở hàng 0, nổ 3×3 quanh (0,0) thêm (1,0),(1,1).
- `CharacterOptionSet o = CharacterOptionSet.Default();` (dòng 264)
  > s2c/8 bắt ngày 29/11 (captures/co1-2026-11-29/s2c8-items.json): 18 mục, docs/app/character-creation-options.md.
- `Assert.AreEqual(18, CharacterMotion.Stand.Length);` (dòng 288)
  > sqci.a[0] đọc bằng Frida (game 1.1.2, 29/11); tick 40 ms (video: 0,40 s rồi 0,32 s).
- `static MapLayout Field()` (dòng 303)
  > Bản đồ 10 cột × 8 hàng toàn không khí (15), hàng 6 là đất (27), một nền mỏng (27) ở hàng 3 cột 5–9, và một ô dốc
  > lên bên phải (89) ở hàng 5 cột 2.
- `var b = new PlatformBody(Field(), 6 * 48 + 10, 6 * 48);` (dòng 345)
  > Nền ở hàng 3 (y 144), mặt đất y 288: cao 144 < 205 nên nhảy xuyên lên rồi đứng trên nền.
- `var b = new PlatformBody(Field(), 90, 6 * 48);` (dòng 355)
  > Dốc 89 ở hàng 5 cột 2: mặt dốc = đáy ô − (x − mép trái), từ 288 ở x 96 lên 240 ở x 144.
- `var b = new PlatformBody(Field(), 30, 0);` (dòng 365)
  > sqcf.a trạng thái 6: m.b += d(l); l += 2; l = min(l, a); sqlp.f(6) đặt l = 1. d(1, 3, 5 … 15, 16) = 1, 4, 7 … 22, 24.
- `b.SetMoveStat(0);` (dòng 381)
  > a = 14, i = d(7) = 10
- `static MapLayout LadderField()` (dòng 391)
  > 10 × 10: đất ở hàng 8, nền ở hàng 4 cột 3–9 với ô 51 (đất + thang) ở cột 5, thang 47 ở cột 5 hàng 5–7.
- `var b = new PlatformBody(Field(), 7 * 48, 3 * 48);` (dòng 489)
  > Field: đất hàng 6 khắp nơi; nền hàng 3 cột 5–9. Mép trái nền ở x = 240: cột dò m.a + m.c − 7 = X + 5,5.
- `MapLayout l = Field();` (dòng 502)
  > Cột không có đất: sqt.b kẹp chân ở đáy (D), sqss.c ngoài lưới trả 0 nên không chạm đất, vẫn trạng thái rơi.
- `var b = new PlatformBody(Field(), 30, 6 * 48);` (dòng 515)
  > 60 khung/s: khung 16 ms đầu không có tick 40 ms; trước đây cờ nhảy mất ngay khung đó.
- `b.Update(0.04f, 0, -1, false, true);` (dòng 526)
  > Nhảy xoá cờ (0x8f54fc): giữ lên mà không bấm lại thì chạm đất không nhảy tiếp.
- `MapLayout l = LadderField();` (dòng 545)
  > Thang cột 5 từ hàng 0 tới hàng 7 (không có ô 51): hàng (m.b + d(10))/48 chia nguyên kiểu Java vẫn là 0, sqt.b kẹp m.b ≥ 0.
- `MapLayout l = LadderField();` (dòng 559)
  > Thang tiếp lên trên nền (ô 51 ở hàng 4): chân vào ô 51 mà đầu vẫn ở thang thì sqcf.f = chân − đáy ô (âm), rời thang.
- `MapLayout l = LadderField();` (dòng 574)
  > sqlp.a_() chỉ tăng bước (o + 1) khi sqlp.o; đổi lên → xuống gọi sqcq.k() (o − 1), xuống → lên gọi sqcq.j() (o + 1).
- `MapLayout f = Field();` (dòng 594)
  > sqcf.a(sqlp, sqno, sqss, sqt) 0x933078: cờ đẩy 0, rồi dò thêm ô ở hàng chân (m.b + m.d)/48 bằng sqt.g khi đi phải.
- `MapLayout f = Field();` (dòng 609)
  > Cột 4 là mã 0 (không bit nào): sqt.g và sqt.h đều true, tường cả hai phía.
- `[Test]` (dòng 634)
  > Thả nhân vật ở mỗi 3 cột rồi chạy hết bản đồ hai chiều, mọi lưới server: không bao giờ ra ngoài bản đồ (sqt.b kẹp).
- `b.Update(1 / 60f, 1, -1, true, true);` (dòng 682)
  > 60 khung/s, bấm nhảy một khung rồi giữ chéo lên-phải (cờ sqcf.e[0] giữ tới tick sau).
- `Assert.AreEqual(46, 153 * 0x4D / 255);` (dòng 727)
  > Đáy ảnh 10045 (153, 149, 181) × 0x4D619E ≈ (46, 56, 112): màu tối dưới nền ở Hang Bạch Hổ (ảnh 1.1.2).
- `Assert.AreEqual(7, DayNight.Hour(0));` (dòng 736)
  > sqtp.c(ms) = ((ms + 25 200 000) mod 86 400 000)/3 600 000: giờ UTC+7 cố định.
- `Assert.AreEqual(DayNight.Dusk, DayNight.Period(2, 12));` (dòng 740)
  > sqst.a(int, int): time_of_day 1–3 thì dùng, 0 (auto) hay lạ thì theo giờ.
- `CollectionAssert.AreEqual(new[] { false, true, true, false, true, false }, Enumerable.Range(0, 6).Select(DayNight.Enabled).ToArray());` (dòng 744)
  > sqk.b(int): bậc 1, 2, 4.
- `long night = new DateTimeOffset(2026, 11, 30, 16, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();` (dòng 746)
  > 23:00 ở Việt Nam
- `var worn = new CharacterLook { gender = 1, face = 60100, hair = 50000, hat = 97400, clothing = 77400, weapon = 83100 };` (dòng 786)
  > Nhân vật thử trên Hang Bạch Hổ (Frida đọc sqci.x, 29/11): 99000, 60100, 97400, 77400, 83100.
- `static readonly byte[] Version3 =` (dòng 860)
  > 60399.meta rút gọn: một khung, một động tác hai bước (đứng thở), như docs/app/character-sprites.md.
- `static readonly byte[] Version1 = { 1, 0, 1, 0x64, 0xA4, 1, 0, 1, 2, 0, 0, 12, 0xFF, 0xEE, 0, 0, 12, 0xFF, 0xED };` (dòng 870)
  > 91399.meta rút gọn: đồ sự kiện, động tác 0 có hai bước với toạ độ âm.
- `uint[] hair = Recolor.Ramp(RecolorChannel.Hair, 0xFFD1F9FF);` (dòng 921)
  > Đọc trong game 1.1.2 bằng Frida (captures/cc1-2026-11-29/ramps.json): tóc D1F9FF, ô 112 = CCF9FF, ô 0 đen, ô 255 trắng.
- `for (int i = 1; i < CharacterOptionSet.HairColors.Length; i++)` (dòng 928)
  > Mọi màu trong bộ lựa chọn (tóc số 2–15, da số 2–5) đều có dải do game dựng (ramps2.json); số 1 giữ nguyên màu.
- `uint[] grey = Recolor.Ramp(RecolorChannel.Hair, 0xFF82817E);` (dòng 933)
  > Tóc số 3 (82817E, đọc 29/11 lần hai): ô 0 đen, ô 255 trắng như mọi dải.
- `Assert.AreEqual(0xFFCA1C19u, o.Get(CharacterOptionSet.HairColor, 3).palette[0]);` (dòng 946)
  > Số 4 của server (ô 3) là đỏ CA1C19, như khối ngoại hình của người chơi.
- `int at = (int)(Recolor.Anchor(RecolorChannel.Hair) * 255);` (dòng 958)
  > Mốc tóc ở 121,5/255, giữa hai ô: cả hai ô đều sát màu đích.
- `static string MapsDir() =>` (dòng 1012)
  > Thư mục lưới của server; test đọc file chỉ chạy khi có (mock.sh và lệnh test đặt CLLT_MAPS_DIR).
- `byte[] payload =` (dòng 1025)
  > Như map_body của game-server: u16 mã, str tên, u16 rộng, u16 cao, u16 x, u16 y, NPC, cổng, u8 có lưới, lưới.
- `var asset = UnityEngine.Resources.Load<UnityEngine.TextAsset>("OfflineMap");` (dòng 1085)
  > WorldScreen.OfflineMap

## Tests/EditMode/ItemCatalogTests.cs

- `public class ItemCatalogTests` (dòng 8)
  > Bảng vật phẩm sinh từ data/items.json (npm run export:items) đọc đúng, và mọi món có hình trong GameAssets/items.
- `Assert.AreEqual("+ 62 sức tấn công", Catalog.StatText(5, 62));` (dòng 37)
  > ảnh máy 02-worn-weapon
- `Assert.AreEqual(0, ItemCatalog.EquipKind(0));` (dòng 43)
  > nón
- `Assert.AreEqual(1, ItemCatalog.EquipKind(1));` (dòng 44)
  > áo
- `Assert.AreEqual(4, ItemCatalog.EquipKind(2));` (dòng 45)
  > vũ khí
- `Assert.AreEqual(5, ItemCatalog.EquipKind(3));` (dòng 46)
  > nhẫn
- `Assert.AreEqual(6, ItemCatalog.EquipKind(4));` (dòng 47)
  > cánh
- `Assert.AreEqual(8, ItemCatalog.EquipKind(8));` (dòng 48)
  > giày
- `Assert.AreEqual(9, ItemCatalog.EquipKind(9));` (dòng 49)
  > dây chuyền
- `Assert.AreEqual(-1, ItemCatalog.EquipKind(22));` (dòng 50)
  > nguyên liệu
- `int[] a = { 0, 1, 8, 6, 7, 2, 3, 9, 4, 5 }, h = { 0, 1, 8, 2, 3, 4, 5, 9, 6, 7 };` (dòng 57)
  > com.g.h.sqp clinit 0x30a4538: ô i giữ loại a[i], vẽ ảnh chờ h[i].

## Tests/EditMode/MapEntityTests.cs

- `public class MapEntityTests` (dòng 11)
  > NPC, cổng và quái trên bản đồ (docs/app/map-entities.md): tấm .fx, chỗ vẽ, quái đi lại.
- `Assert.AreEqual(18, idle.Length);` (dòng 41)
  > Bước 0 giữ 10 nhịp, bước 1 giữ 8 nhịp (0,40 s + 0,32 s), như nhân vật đứng thở.
- `int[] expected = { 0, 1, 2, 1 };` (dòng 84)
  > Gà Điên lặp bước 0, 1, 2, 1, mỗi bước 7 nhịp (06-map-mobs.md).
- `var live = new (string name, int feetX, int feetY, int w, int h, int A, int B, int C)[]` (dòng 119)
  > Frida 30/11 (mapentities.js) trên M1: (chân trong gói Map = ô s2c/11 + (16, 32), hộp tấm) → A, B, C, D của sqkv.
- `Assert.AreEqual(842, t + MapEntityDraw.Drop);` (dòng 144)
  > Ảnh s0s (camera (0, 604)): khung 0 của Hương Lão ở (480,5; 842) = B + Drop (mảnh dy 2 → +1 nữa: 843, lệch 1).
- `(int left, int top) = PortalPlacement.Box(4976, 368, 82, 82);   // Lạc Cốc, ô (4960, 336)` (dòng 151)
  > sqij: hộp 82 × 82 điểm ảnh → C × D = 41 × 41 (Frida).
- `(int left, int top) = PortalPlacement.Box(4976, 368, 82, 82);` (dòng 151)
  > Lạc Cốc, ô (4960, 336)
- `Assert.IsTrue(lanes.Open(652 / 32, 599 / 32));` (dòng 168)
  > Ảnh bộ nhớ khu 20 (06-map-mobs.md): Gà Điên mob1166 có hitbox (599, 652) đơn vị server → ô (20, 18), trên đường quái.
- `MobWalker w = MobWalker.AtTile(5, 10, 70, 71, 4, MobWalker.DirRight);` (dòng 198)
  > Gà Điên ở ô (5, 10) của M1, tấm đi bộ 100008 hộp 140 × 142 → 70 × 71.
- `Assert.AreEqual(649, MobWalker.AtTile(35, 14, 70, 71, 4, 2).B);` (dòng 204)
  > Frida: Gà Điên ô (35, 14) → B 649, Heo Mọi ô (53, 21) hộp 82 × 61 → B 995, Chỉ Huy Sơn Tặc ô (121, 20) 80 × 92 → B 916.
- `Assert.AreEqual(466, w.B + MobLabel.SpriteDrop + MapEntityDraw.Drop, 1);` (dòng 208)
  > Video mob1, camera (0, 230): hộp vẽ ở 466…537 = B + K + Drop (±1).
- `int cameraY = -10, translate = 17;` (dòng 222)
  > drawhook.js: sqkf.a_ nhận y = 17 khi camera sqt.d.b = −10; sqdx.a nhận B + 3 + 17.
- `var w = new MobWalker { A = 4 * 48 + 30, B = 48 - 40, C = 30, D = 40, Dir = MobWalker.DirRight, Speed = 6 };` (dòng 262)
  > Hộp 30 × 40 ở hàng 0: mép hitbox phải = A + 12.
- `(int left, int top, bool pointsLeft) = PortalPlacement.Sign(50, 368, 96, 48, 156);` (dòng 293)
  > Cổ Phong, ô (34, 336)
- `(left, _, pointsLeft) = PortalPlacement.Sign(4976, 368, 96, 48, 156);` (dòng 298)
  > Lạc Cốc
- `Assert.AreEqual(213, NpcDialogLayout.BoxX(1068));` (dòng 317)
  > Stage 1068 rộng (máy thử): hộp 213 + 640, đáy 116 từ đáy màn; 4 nút: f = 512, nút đầu 294, bước 120.

