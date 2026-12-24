---
name: mock-ui
description: Check a screen of the Unity remake (games/) against the real game, using the game's binary as the standard (jadx + the protected arm64 code in libgdx-flashds.so + Frida), then mock it with fake data, screenshot it and compare element by element (assets, sizes, positions, defaults, option lists, texts, colours, fonts, animation). Use when the user asks to mock, screenshot, preview, "chụp lại", "so sánh", "check xem chuẩn chưa" for a games/ screen, when building or changing any screen in games/Assets/Games/Runtime/UI, or when adding a new screen. Also use for any REA of the game for the remake (positions, sizes, colours, fonts, animation tables, tick timing, battle and map gameplay) and for writing REA, blind-verify or fixer briefs: see REA.md.
---

# Mock a screen and check it against the real game

**The standard is the app binary.** Every asset name, position, size, default, option list, text, colour, font,
timing and animation table must come from the game's own code (APK + `libgdx-flashds.so`), or from the data the
server sends. Screenshots and videos are only for checking the result.

**Confirming from the binary is mandatory. Do not infer.** (User rule, 30/11: "bắt buộc phải confirm từ rea chứ ko
suy luận".) A value is done only when it has been read from the code (REA / `native.py` / the JNI tracer / jadx) or
from the running game (Frida). Never fill a gap with a value guessed from a screenshot, a video, the declaration
order or "it looks like". Example of what goes wrong: the jump table `{1,1,0}` was taken from video, came out
backwards, and the character's legs vanished at takeoff; the code (Frida dump of `sqfa.m`) gave `{0,0,0,1}`.
- If static reading can't reach a value, read it live with Frida before writing any code (see "Frida rules" below).
- If both fail, the value is **open**, not inferred. Leave it out or keep the old value, list it under "Còn mở" in
  the report and docs with what was tried (addresses, scripts), and say so to the user. Don't tag it [Suy luận]
  and move on.
- Screenshot and video measurements may confirm a code value. They never replace one.

**Frida rules** (the game crashes easily):
- Attach to the running pid; never spawn.
- Read once, then detach. Java-bridge hooks (GlyphLayout, Label, `com.a.sqd` Java side) made the game exit within
  20 s. Native hooks inside `libgdx-flashds.so` and plain memory reads are safe in short sessions (5–10 s).
- Start `frida-server-17233` only if it isn't running, never kill one somebody else started, and leave the
  `adb forward tcp:27042` alone if it's there.
- When several agents share the phone, take the lock `mkdir captures/phone.lock` first. Every command chain stops
  if the `mkdir` fails, and the lock is released with `rmdir`.
- Before each tap, check that no notification banner covers the spot. After each tap, check that
  `dumpsys window | grep mCurrentFocus` is still the game. Never press BACK.

**Before any REA, fix or verify brief, read [REA.md](REA.md).** It covers the dual-REA flow, the battle and map class map,
the order of one frame (per tick vs per `A()` step, 3:2), the emulator rules that caused wrong conclusions, the
position/size/colour/animation rules (scene2d Dialog/Button/MSDF font sizes: `scripts/gdx_layout.py`), the brief
templates, and `scripts/unity-tests.sh` for the EditMode suite.

The loop:
**0. read the binary → 1. render the Unity screen → 2. get a real-game picture → 3. compare and measure →
4. go through the checklist → fix → render again.**
Do not report a screen as matching until every checklist item has a source in the code (class/method/field and
address, packet, or a Frida read), and the overlay lines up. A measurement alone is not a source.

Accounts are never touched. The mock uses an in-memory `LocalAuthService`; the phone is only read (pull,
screenshot, Frida), never logged in. **Ask the user before using the phone**, every time.

## 0. Read the app binary (the standard)

### Get the binary

```bash
.claude/skills/mock-ui/scripts/pull-app.sh            # from the phone: APKs, lib/libgdx-flashds.so, jadx/, version.txt
```

Use the build the phone runs: classes are renamed between builds (1.1.1 `com.g.r.*` → 1.1.2 `com.g.t.*`,
`com.mh.ab` → `com.mh.ac`, `com.mh.p` → `com.mh.q`). Older builds already pulled: `captures/apk-1.1.1*/`
(jadx + arm64 lib), the 1.1.2 jadx used on 29/11 lived in the session scratchpad. Check `version.txt`.

### Read it, in this order

1. **jadx (Java)**: the protector keeps constructors, `static final` constants, field types and plain
   helper classes as Java. Most method bodies are `native`.
   - Find the class of a screen from its visible texts, which constructors often hold in plain Java:
     `grep -rn '"Vào game"' jadx/sources`. You can also search by shape: widget base class, fields,
     interfaces.
   - Examples: the `com.mh.sqda` constructor gives the pedestal position (`(W − 135 − 147 − 50) / 2`); the
     `com.g.t.sqer` fields give the arrow image (`sqh.s`) and frame time (0.08 s); `sqbp` gives the button
     labels.
2. **Native code (arm64)**: `native` bodies are compiled into `libgdx-flashds.so` with readable symbols
   (`__ngen_com_mh_sqda_90::__ngen_native_a6` = `com.mh.sqda.a`). Constants are still loaded with MOVZ/MOVK:
   ```bash
   N=".claude/skills/mock-ui/scripts/native.py"; SO=captures/apk-<ver>/lib/libgdx-flashds.so
   /usr/bin/python3 $N methods $SO com.mh.sqda          # the class's compiled methods
   /usr/bin/python3 $N consts  $SO com_mh_sqda_90       # numbers each method loads
   /usr/bin/python3 $N find    $SO 79899 89999          # which methods load these numbers
   /usr/bin/python3 $N dis     $SO 0x84f0b4             # read the logic around it (r2)
   ```
   Sheets are referenced by their metadata number (sheet + 99). Example: `com.mh.sqbr.a()` loads `79899`, and
   `cmp w8, 1; orr w21, w21, 0x64` adds 100 for gender 1, so the default outfit is sheet 79800 for male and
   79900 for female. `com.mh.sqda.a()` (the creation screen's option setter) loads `79899` and `89999`
   (wooden sword 89900). Constants 4000–30000 are often string-pool offsets: read the disassembly.
   **Colours and fonts** are mostly JNI call chains (`new Label(text, skin, "lb-white-14")`, `setColor(Color.BLUE)`,
   `GetStaticObjectField sqb.p`). `scripts/jni/trace.sh ADDR SIZE CLASSKEY NAME` prints every JNI call of one native method
   with field/method names, class strings and float args (first run builds `jni/strref.json`, about a minute):
   ```bash
   OUT=/tmp/jni .claude/skills/mock-ui/scripts/jni/trace.sh 0xe336f0 93292 com_mh_sqht_205 login
   grep "Skin;Ljava/lang/String;)V\|setColor" /tmp/jni/login.trace
   ```
   Then look the style up in docs/app/ui-colors.md (the whole skin is decoded there).
3. **Runtime (Frida)**: required for whatever static reading cannot settle, before you write any code. That
   covers values computed at runtime, image names behind obfuscated strings, animation tables (`sqfa.m/l/o` of
   each `sqci`), colours read through cached field IDs and the final layout. Proven scripts:
   `scripts/frida/nativecolors.js` (font draws and colours), `scripts/frida/stagewalk.js` (the scene2d actor tree), and
   `scripts/frida/statics.js`, `scripts/frida/phone.sh` (lock, guarded tap, focus and banner check, relogin), and a memory scan for grids. See step 2 and the Frida rules above.
4. **Server data** for lists and texts the client receives: the packet docs (`docs/app/events/*.md`), saved
   packets in `captures/**/*.jsonl`, and `scripts/players.py`, which rebuilds lists from what players carry
   (`--colours`: hair 1–15, skin 1–5).

### Known classes (1.1.2)

| Class | What it is | Read from it |
|---|---|---|
| `com.mh.sqda` | character creation screen (J2ME-style `sqai`, screen 3) | constructor: pedestal position; `a(sqeq[]×6)`: option lists, default outfit/sword |
| `com.g.t.sqbp` | creation form (scene2d) | layout via `layout.js`; button texts in the constructor |
| `com.g.t.sqer` | selector row (value + arrow) | arrow image `sqh.s` = `pointer_arrow`, 0.08 s frames |
| `com.mh.q.sqh` / `sqc` / `sqj` | named image table / descriptor / tiered image | `images.js` dump: field = name:w×h |
| `com.mh.sqbr` | character composer (sheet loader) | default sheets: body 99099, outfit 79899(+100), sword 89999 |
| `com.mh.ac.sqh/sqk/sqb/sql` | hair/skin recolour ramps | `scripts/frida/ramps.js` calls them for exact ramps |
| `com.mh.sqeq` / `sqer` | creation option / palette entry | fields: id, name, sheet, palettes |
| `com.mh.sqkv` / `sqii` / `sqij` | NPC / map place / portal swirl 9206 | docs/app/map-entities.md: placement, name (GOLD, B − 20), select icon |
| `com.mh.sqkf` / `sqkg` / `sqir` | map mob / mob AI / map scene (spawn) | walk sheet sprite + 8, speed d(2…4), layer 3 = mob lanes |
| `sqlf.a(String,String,Array)` (0x1163eb0) → `com.g.e.sqey` | NPC dialogue (s2c/57); not `com.f.sqa`/`sqcs` | layout, fonts (regular18/16 BLACK, buttons chelthm16) and NinePatch `sqk.aC` from code: docs/app/map-entities.md#hộp-thoại-npc |
| `com.g.sqe.a()` (0x26513e0) | the scene2d Skin: every style's font and colour | `scripts/jni/trace.sh` + `jni/styles.py`; table in docs/app/ui-colors.md |
| `com.tlgdx.twelvelord.sqb` | game colours (`p` 0b1b59, `n` 416cae, `a` 666666…) | clinit 0x2544304, docs/app/ui-colors.md |
| `com.mh.sqht` / `com.g.e.sqfx` / `com.g.t.sqbp` | login / register / creation form | `create` 0xe336f0, `c` 0x2bc8938, `b` 0x3738864: Label(text, skin, style) + setColor |
| `com.g.e.sqkm` / `com.g.h.sqby` / `sqbx` | Bản đồ thế giới 1.1.2 (Dialog + Group, bảng toạ độ 17 vùng) | `sqby` constructor (Java), `sqbx` statics `m/n/o/p/q` via Frida; docs/app/hud-windows.md#bản-đồ-thế-giới-đọc-lúc-chạy-3011 |
| `com.mh.sqew` / `com.mh.sql` / `com.mh.z.*` | cánh (`trangBị[4]`, `.fx` graphic+99) / hào quang (`trangBị[5]`, `.fx` 9110–9112) / thú cưng 9300–9399 | docs/app/character-sprites.md#cánh-sau-lưng; `sqci.a_` 0x951314 vẽ cánh → 5 lớp → hào quang; thú: #thú-cưng (`z.sqi` đi theo, `z.sqd` động tác, `z.sqf` SplitMix64). `jni/emu/tracer.py` ghi từng lệnh số học/nhánh/biến cục bộ `[sp,#]` của một hàm khi chạy trong giả lập; `jni/emu/jmap.py` giả Map/List/StringBuilder/Math cho JSON |
| `com.mh.sqlp.b(sqcc)` / `com.mh.sqmu` | người chơi khác / nội suy vị trí (trễ 200 ms, nội suy thẳng) | docs/app/map-players.md |
| `com.mh.o.sqv` / `com.mh.o.sqr` / `com.mh.o.sqs` | HUD top-left cluster / "PortraitCapture" (FrameBuffer of the standing `sqci`, 4 layers, circle mask) / its constants | `sqv.a1` 0x1cfd974, `sqr.a` 0x1ce4750; docs/app/hud-windows.md#khung-nhân-vật-góc-trên-trái |
| `com.mh.sqhp` / `com.mh.sqho` | ngôi sao hiệu ứng ("x2" + giờ) dưới khung nhân vật / hiệu ứng của gói (`a` = mã ảnh, `b` = ms) | `sqir.b` 0xed34a4 (88, 78, + 32), `sqhp.a_` 0xe2022c, chữ `b(J)` 0xe1dcec; docs/app/hud-windows.md#ngôi-sao-x2-exp |
| `com.mh.sqnc` / `sqmx` / `sqll` / `sqjv` | battle state machine / battle view / fighters / 3:2 step pacer | REA.md §1–2 |
| `com.g.e.sqam` | shared OK/Hủy confirm (scene2d Dialog, 636 wide) | docs/app/battle-screen.md#hộp-đầu-hàng |
| `com.g.e.sqg` | shared "Thông báo" box, one button (title fixed, 3rd arg = button label) | docs/app/hud-windows.md#hộp-thông-báo-comgesqg |
| `com.mh.sqdn` | post-battle reward dialog Thưởng/Điểm Phạt | `b` 0xa7bc20, `h()` 0xaa00fc; captures/evidence-battle-end/reward/report.md |
| `com.mh.sqcf` / `sqlp` / `sqir` | map hero controller / hero / map scene (real key path `sqir.a(I)`) | REA.md §1, docs/app/events/06-map-mobs.md#cờ-phím |
| `com.g.t.sqdo` + `com.mh.x.sqn` | FPS line (lb-while-bd-14 at 10,10) / its text | `act` 0x3826f54 |
| `com.g.g.sqc` / `sqy` / `sql` / `sqv` / `sqa` | Phúc lợi frame / one per event key (state `g` waiting, `f` loaded) / Điểm danh tab / Online tab / packet router (`c` → 1236, `d` → 1239) | `sqy.f` 0x2fcdd4c (Nhận quà), `sql.a28` 0x2f51244 (touch), `sql.a7` 0x2f2d3c8 (check-in result); docs/app/hud-windows.md#phúc-lợi-nối-máy-chủ |

Add a row whenever a new screen's class is found.

## 1. Render the Unity screens

```bash
.claude/skills/mock-ui/scripts/mock.sh OUT_DIR [screens]
#   screens: comma list; default = all scenarios; `all` = scenarios + every other UiScreen class;
#            `list` = only write the available names into OUT_DIR/mock.txt
```

- Runs `Games.EditorTools.UiMock.Batch` ([UiMock.cs](../../../games/Assets/Games/Editor/UiMock.cs)) in Unity batch mode,
  1–3 minutes. Output: `<screen>.png`, `mock.txt` (OK/FAIL per screen), `unity.log`.
- **Repeatable renders:** UiMock calls `GameClock.Freeze` before each scenario, so absolute time is fixed (character,
  mob, NPC and weapon-glow frames, mob walk steps, day/night tint, FPS text); frame deltas still run so toasts and slide-ins finish.
- **Every screen can be mocked:** a screen with no scenario is shown by its class name (e.g. `LobbyScreen`)
  after a fake login and character (the game has one server, `AppSpec.Server`). When a screen needs data or clicks to reach a state (a filled
  list, a popup, a selected tab, a battle), add a scenario: a `case "name":` in `UiMock.Stage` that sets
  the fake data on `GameApp` (`app.Session`, `app.Character`, `app.Services.Auth`), calls `app.Show<TheScreen>()` and clicks with `Click(Find<Button>(root, "Path"))`.
  Then add the name to `UiMock.Screens`. Current scenarios: `splash, login, register, create,
  create-female, create-colors, create-filled, lobby, enter, world, world-female` (`enter` = press Đăng nhập with a character: straight into the map, the built-in `Resources/OfflineMap.bytes` while no server; `world-female` stands the character where the M1
  screenshot `captures/a1-2026-10-31/screens/s0s.png` has it, for `compare.py`). Any map and camera:
  `world:M8+cx=6132+cy=84+x=4704+y=240+gender=1` (camera top-left in client units, character in server units).
  Find the camera of a screenshot with `scripts/map-locate.py game-server/data/maps/M8.bin SHOT`, then check it by eye.
- **Every state of a selector screen:** `create:gender=1+face=2+hair=1+haircolor=6+skin=2+element=1` opens the
  creation screen and picks choice N of each row (index from 0; gender first). Output
  `create_gender-1_face-2_....png`. Mock each value of a row that changes the look and check that every part
  depending on it changes: gender → hair, face and outfit lists; colours → hair or skin layer only. Build new
  screens with the same `screen:key=n+...` pattern when they have selectors.
- Size: 2307×1080 by default, the game area of the 2400×1080 test phone (its left 93 px is the camera
  cutout). Override with `CLLT_MOCK_SIZE=1280x720` to check other aspect ratios. The canvas is always 600
  units high, as in the game. A portrait phone with a notch / Dynamic Island: the whole screen plus
  `CLLT_MOCK_SAFE=top,bottom` in pixels, e.g. `CLLT_MOCK_SIZE=1206x2622 CLLT_MOCK_SAFE=186,102` (iPhone 16 Pro):
  the HUD stays in the safe area, the map fills the screen (docs/remake/portrait-mode.md).
- The user's Editor normally has `games/` open, so the script syncs `Assets/Games` (and new art) into a mirror
  project under `scratchpad/` (gitignored, with its own Library) and runs there. Never run batch Unity on
  `games/` while the Editor is open.
- No `mock.txt` means Unity stopped before the mock ran. The script prints the compile errors.
- Look at every PNG with the Read tool.

## 2. Get a real-game picture

Use existing screenshots first: `captures/*/` (gitignored) holds phone shots. Examples:

| Screen | Reference | Notes |
|---|---|---|
| Login | a new `phone-shot.sh` at the login screen | the phone sits at login when idle; a notice popup may cover the panel |
| Character creation | `captures/cc1-2026-11-29/create-screen-1.1.2.png` | the form was injected on top of the login screen by Frida, so the login screen shows behind it, and the option values ("Khôi Ngô", "Màu 1") were typed in by us. Real background etc. in `docs/app/character-sprites.md#màn-tạo-nhân-vật` |
| Map M1 (Làng Thanh Khê) | `captures/a1-2026-10-31/screens/s0s.png` (camera 0, 604), `captures/o1-2026-11-01/q2.png` (524, 520), `captures/ct1-2026-11-01/c8.png` (776, 568) | o1/ct1 shots are 1200 wide with no black bar: mock them with `CLLT_MOCK_SIZE=2400x1080` |
| Map M8 (Bạch Nham) | `captures/q26-2026-11-01/a5.png` (camera ~6132, 84) | dark tint (17h) over the scene |
| In-game (map, HUD, NPC, battle) | `captures/o1-*`, `captures/ct1-*`, `captures/q26-*`, `captures/a1-*/screens` | taken while playing; check the date/version |

New screenshots need the phone. **Ask the user before using the phone**, every time. Never log in; if a
login is ever needed, check `pidof com.lotasoft.colauloanthe` first (memory rule).

```bash
.claude/skills/mock-ui/scripts/phone-shot.sh $SCRATCH/game.png   # adb screencap only
```

Screens the phone cannot reach without an account can be read from the running game with Frida
(frida-server `/data/local/tmp/frida-server-17233` via `su`, `adb forward tcp:27042 tcp:27042`, the Frida 17
CLI `frida -H 127.0.0.1:27042 -p PID -l script.js -q -t 8`, because the Python API has no Java bridge):

- `scripts/frida/images.js`: the game's named images (`com.mh.q.sqh`: field = name:w×h). The native code
  draws images by these names: `stone` is the creation pedestal, `pointer_arrow` the selector arrow. A dump
  is saved in `captures/cc1-2026-11-29/sqh-images.txt`. Find the file in `games/Assets/GameAssets`; CDN
  copies are 2× the base size.
- `scripts/frida/layout.js`: build a scene2d widget (set `CLASS`), lay it out, print every child's box.
  Units: stage units, y up, stage 1068×500 on the phone.
- `scripts/frida/drawprobe.js`: construct a J2ME-style native screen (set `SCREEN`, a `com.mh.sqai`
  subclass), hook its image/texture draws, call its draw once. It prints texture size and source, position,
  size and anchor, in stage units with y down from the top.
- `scripts/frida/ramps.js`: the game's own recolour ramps for hair/skin colours (`com.mh.ac.sqh/sqb/sqk/sql`),
  pure function calls. Output → `Recolor.GameRamps.cs` (every option colour is exact there; read again only for
  a new colour or a new game build). Safe on 29/11 (twice).
- `scripts/frida/creation-character.js`: where the creation screen draws the character, with fake option rows
  (no s2c/8 needed). Read-only, safe on 29/11. Result: frame 168 × 162 drawn at half size (the character sheets
  are the ×2 `offline-a2` set), mirrored, top-left (414, 234).
- Risk: on 29/11 the game exited after `drawprobe.js` detached, and once on attach. `images.js` and
  `layout.js` were safe. After any probe: kill frida-server, `adb forward --remove tcp:27042`, check the game
  pid, relaunch if needed (`adb shell monkey -p com.lotasoft.colauloanthe -c android.intent.category.LAUNCHER 1`)
  and tell the user.

## Where the truth comes from

Binary first, then server data, then screenshots. Do not trust a reference that we produced ourselves.

| Question | Source (in order) |
|---|---|
| Which image the game draws | jadx field → `images.js` name → `native.py find` of its number → `drawprobe.js` |
| Where things are and how big | jadx constructor maths → `native.py consts`/`dis` → `layout.js` → `zoom.py` measurement (estimate) |
| Defaults (gear, first option, fallback sheets) | `native.py find`/`dis` in the composer/screen methods |
| What a screen looks like | phone screenshot (`phone-shot.sh`), `captures/*/*.png`: for checking only |
| Texts and options of a screen | the server packet that fills it (`docs/app/events/*.md`, `src/protocol/events.ts`), e.g. `s2c/8` for character creation (only its first 128 bytes are saved: names "Khôi Ngô", "Ngố", hair colour "Đen") |
| What characters wear | `scripts/players.py` reads every `s2c/1167` in `captures/`: gear `[hat, outfit, weapon]`, level, gender. Level 1–4 players have `[0, 0, 0]`; the defaults drawn for empty slots are in the native code (`native.py`) |
| Option lists (colours, faces, hairs) | `players.py --colours` (server index → colour), face index = (sheet − 60000) / 100 + 1 in the appearance block |
| Item names and graphics | `data/items.json` (`graphic` = sheet number; a sheet that no item uses is a default) |
| How a character is composed | `docs/app/character-sprites.md` |
| Maps (tiles, tileset, backgrounds, NPC/portal places) | every captured `s2c/11`: `npm run export:maps` writes the server's layouts `game-server/data/maps/<id>.bin` (sent in the Map packet, opcode 14), the client's built-in Map packet `Resources/OfflineMap.bytes` (M1) and `Resources/MapArt.asset` (pictures only); world mocks read the `.bin` from `CLLT_MAPS_DIR`; layout in `docs/app/events/06-map-mobs.md#vẽ-bản-đồ`. The map files on the phone (`rs_map*.bin`) are encrypted |

## Pitfalls already hit (29/11)

- **Guessing from pictures when the binary has the answer.** Default outfit, pedestal position, arrow image
  and option lists were all in the code; guessing them from screenshots got two of them wrong first.

- **Injected text is not a reference.** The creation form was shown on the phone with option names typed
  by hand ("Khôi Ngô", "Màu 1"). They are not the game's values. Write such texts down next to the
  capture so nobody compares against them.
- **A look-alike asset is not the asset:** `arrow` vs `pointer_arrow`, `input_bg` vs `khung-12`,
  `createcs/bk` vs `lobby0`. Find the name the game uses.
- **The starter item is not the default look.** The bag/quest set "Hào Kiệt" (70100 / 75300 / 80200) only
  appears around level 5. A new character has empty slots, and the game draws the default outfit (79800 male,
  79900 female, read from the native code) and the wooden sword 89900.
- **One gender is not both.** A female screenshot showed 79900, so it was used for both genders; the code
  switches on gender. Check every value against each state of the row that drives it.
- **A partial list is not the list.** The first colour table came from part of the captures (6 hair, 3 skin
  colours). The full one (15 and 5) was in the same data. Count over all captures.
- **Unity InputField selects all its text** when text is set while it has focus, which looks like a
  selection bug in the mock. Leave mock inputs empty or set them before focusing.
- **The game may exit** when Frida detaches after hooking draw methods. Read-only scripts are safe.
- **Character sheets are ×2.** The game draws them at half size (body 82 × 158 px → 41 × 79 stage units). Never
  assume 1 sheet pixel = 1 stage unit; read the draw size (`sql.a(..., w/2, h/2, ...)`).
- **Attaching Frida while the game is starting** killed it once (29/11): wait ~50 s after launch.
- **A part placed by its parent's centre (02/12).** The battle clock's digits used the plate centre minus 14.
  The binary uses the plate top + 46.7 (the circle under the roof) − 14, so they sat 8 units high. The seconds
  were also rounded to the nearest second instead of up. The first REA had read only the plate position and
  the constant −14. Fix: read every part's own draw call (checklist item 2).

## 3. Compare and measure

```bash
P=/usr/bin/python3; K=.claude/skills/mock-ui/scripts
$P $K/compare.py GAME.png MOCK.png OUT.png            # game / mock / 50-50 overlay, cutout trimmed
$P $K/zoom.py GAME.png MOCK.png X,Y,W,H OUT.png --zoom 3 [--col X | --row Y]
```

- `compare.py`: anything misplaced shows twice (ghosted) in the overlay row.
- `zoom.py`: crops the same box (mock pixel coordinates) from both images and prints pixel colours down a
  column or across a row. Use it to measure border and bar thickness, text size, and exact colours.

## 4. Checklist for each element

1. **Asset**: the same image as the game, found by name or number in the binary (jadx field, `images.js`,
   `native.py find`, `sizes.tsv` in `captures/ui-assets-apk`), not a look-alike. Look-alikes found on 29/11: `arrow` vs `pointer_arrow`,
   `input_bg` vs `khung-12`, `createcs/bk` vs `lobby0`.
2. **Position and size of every drawn part**: from the binary (constructor maths, native constants) or Frida
   layout, converted to Unity units (below). A value measured on a screenshot is an estimate. The overlay must
   not ghost.
   - **Part by part, not the container.** A composite element (clock plate + digits, panel + bars + texts,
     button + label, icon + count) is several draw calls. Read the draw call of **each** part: its x and y
     expressions, the constants added, the rounding, the anchor and the draw order.
   - **Child offsets come from their own code.** Never derive a child's offset from the parent's centre or
     size. The clock digits sit at `round(plateTop + 46.7 − 14)`, below the plate centre, because the plate has
     a roof. Placing them by the plate centre put them 8 units too high (02/12).
   - **Copy the rounding exactly.** `Math.round(float)` (half up), `(int)` (toward zero), integer division,
     and rounding before or after an addition each give different pixels. The same goes for any value that
     drives a threshold. The clock rounds the seconds **up**; rounding to the nearest second showed the
     wrong number and turned red 0.5 s early.
   - **Write a positions table** into the screen's `docs/app/` section, one row per part: part | formula |
     address | worked example. The remake must cite that table. A part without a row is not done.
   - **Zoom check per part:** after the mock, zoom each part against its art with `zoom.py`. Do the digits sit
     in the circle? Is the label centred under the button? Does the bar fill start at the trough edge? A part
     that looks off-centre on its own art is a missed offset, even when no game screenshot exists.
3. **9-slice scale**: compare border and bar thickness in pixels with `zoom.py`, then set
   `pixelsPerUnitMultiplier` (new = old × mock px / game px).
4. **Colours**: read every colour from the binary: `setColor`, `sqb.*` statics, `sql.a(colour, alpha)`,
   and which sheet variant each state uses (for example `mb_digits` vs `mb_digits_red`). Also read the
   condition that switches it, with its exact threshold and rounding. Then sample fills, borders and text with
   `zoom.py`. A colour difference usually means a different asset, not a different tint.
5. **Fonts**: the face (heading `chelthm` = bold, body `chelthm_regular`), the size (compare text widths in
   pixels), and outline or none.
6. **Animation**: strips (frames stacked vertically) play with `UiKit.Frames(name, parent, sheet, seconds)`.
   Take the frame time from the class constants.
7. **Characters**: layers, draw order and anchor from `docs/app/character-sprites.md`. Gear from
   `players.py` and the native code, not from guesses: empty slots draw the defaults (outfit 79800 male /
   79900 female, wooden sword 89900). Compare the composed sprite with a real player of the same level and
   gender in a capture.
8. **State changes**: mock every value of each selector (`create:...`) and check every dependent part.
9. **Texts**: every label and option value, word for word, from a real screenshot or the packet that
   fills the screen. If the real text is unknown, say so and keep a neutral placeholder.
10. **Other aspect ratios**: render at 1280×720 too. The game uses ExtendViewport, so the height is fixed at
   500 and the width grows.

## Converting game numbers to Unity

- Game stage: 500 units high; Unity canvas: 600 high, so multiply by 1.2 (`UiSpec.*.Scale`). scene2d numbers are
  y up from the bottom-left. J2ME-style screens (`sql` draws, `sqai` screens) are y down from the top-left,
  with the screen centre at y 250.
- Put the numbers in the screen's `UiSpec` class, with a comment giving the source (class, field, capture) and
  marking estimates. Write findings into `docs/app/` (for example `docs/app/character-sprites.md`).
