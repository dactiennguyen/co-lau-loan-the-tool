---
name: mock-ui
description: Mock any screen of the Unity remake (games/) with fake data, screenshot it, and check it against the real game element by element (assets, sizes, positions, colours, fonts, animation). Use when the user asks to mock, screenshot, preview, "chụp lại", "so sánh", "check xem chuẩn chưa" for a games/ screen, when building or changing any screen in games/Assets/Games/Runtime/UI, or when adding a new screen.
---

# Mock a screen and compare it with the real game

The loop: **render the Unity screen → get a real-game reference → compare, measure, fix → render again**.
Do not report a screen as matching until the overlay lines up and each item on the checklist (step 4) has a
number or an asset name behind it. Say which numbers are measured and which are estimated.

Accounts are never touched. The mock uses an in-memory `LocalAuthService`; the phone is only screenshotted or
probed, never logged in.

## 1. Render the Unity screens

```bash
.claude/skills/mock-ui/scripts/mock.sh OUT_DIR [screens]
#   screens: comma list; default = all scenarios; `all` = scenarios + every other UiScreen class;
#            `list` = only write the available names into OUT_DIR/mock.txt
```

- Runs `Games.EditorTools.UiMock.Batch` ([UiMock.cs](../../../games/Assets/Games/Editor/UiMock.cs)) in Unity batch mode,
  1–3 minutes. Output: `<screen>.png`, `mock.txt` (OK/FAIL per screen), `unity.log`.
- **Every screen can be mocked:** a screen with no scenario is shown by its class name (e.g. `LobbyScreen`)
  after a fake login, server and character. When a screen needs data or clicks to reach a state (a filled
  list, a popup, a selected tab, a battle), add a scenario: a `case "name":` in `UiMock.Stage` that sets
  the fake data on `GameApp`, calls `app.Show<TheScreen>()` and clicks with `Click(Find<Button>(root, "Path"))`.
  Then add the name to `UiMock.Screens`. Current scenarios: `splash, login, register, server, create,
  create-female, create-colors, lobby`.
- Size: 2307×1080 by default, the game area of the 2400×1080 test phone (its left 93 px is the camera
  cutout). Override with `CLLT_MOCK_SIZE=1280x720` to check other aspect ratios. The canvas is always 600
  units high, as in the game.
- The user's Editor normally has `games/` open, so the script syncs `Assets/Games` (and new art) into a mirror
  project under `scratchpad/` (gitignored, with its own Library) and runs there. Never run batch Unity on
  `games/` while the Editor is open.
- No `mock.txt` means Unity stopped before the mock ran. The script prints the compile errors.
- Look at every PNG with the Read tool.

## 2. Get a real-game reference

Use existing screenshots first: `captures/*/` (gitignored) holds phone shots. Examples:

| Screen | Reference | Notes |
|---|---|---|
| Login | a new `phone-shot.sh` at the login screen | the phone sits at login when idle; a notice popup may cover the panel |
| Character creation | `captures/cc1-2026-11-29/create-screen-1.1.2.png` | the form was injected on top of the login screen by Frida, so the login screen shows behind it, and the option values ("Khôi Ngô", "Màu 1") were typed in by us. Real background etc. in `docs/app/character-sprites.md#màn-tạo-nhân-vật` |
| In-game (map, HUD, NPC, battle) | `captures/o1-*`, `captures/ct1-*`, `captures/q26-*`, ... | taken while playing; check the date/version |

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
- Read the code first. Pull the installed APK (`adb shell pm path com.lotasoft.colauloanthe`, `adb pull`) and
  run `jadx --no-res`. Constructors and static fields are often plain Java even when the method bodies are
  native, and they give layout maths and image field names directly. Classes are renamed between builds
  (1.1.1 `com.g.r.*`, 1.1.2 `com.g.t.*`).
- Risk: on 29/11 the game exited after `drawprobe.js` detached, and once on attach. `images.js` and
  `layout.js` were safe. After any probe: kill frida-server, `adb forward --remove tcp:27042`, check the game
  pid, relaunch if needed (`adb shell monkey -p com.lotasoft.colauloanthe -c android.intent.category.LAUNCHER 1`)
  and tell the user.

## Where the truth comes from

Do not trust a reference that we produced ourselves. Check each claim against one of these sources:

| Question | Source |
|---|---|
| What a screen looks like | phone screenshot (`phone-shot.sh`), `captures/*/*.png` |
| Which image the game draws | `frida/images.js` names, `frida/drawprobe.js`, jadx constructors and static fields |
| Where things are and how big | `frida/layout.js` (scene2d), jadx constructor maths, pixel measurement with `zoom.py` |
| Texts and options of a screen | the server packet that fills it (`docs/app/events/*.md`, `src/protocol/events.ts`), e.g. `s2c/8` for character creation (only its first 128 bytes are saved: names "Khôi Ngô", "Ngố", hair colour "Đen") |
| What characters wear | `scripts/players.py` reads every `s2c/1167` in `captures/`: gear `[hat, outfit, weapon]`, level, gender. Level 1–4 players have `[0, 0, 0]` |
| Item names and graphics | `data/items.json` (`graphic` = sheet number; a sheet that no item uses is a default) |
| How a character is composed | `docs/app/character-sprites.md` |

## Pitfalls already hit (29/11)

- **Injected text is not a reference.** The creation form was shown on the phone with option names typed
  by hand ("Khôi Ngô", "Màu 1"). They are not the game's values. Write such texts down next to the
  capture so nobody compares against them.
- **A look-alike asset is not the asset:** `arrow` vs `pointer_arrow`, `input_bg` vs `khung-12`,
  `createcs/bk` vs `lobby0`. Find the name the game uses.
- **The starter item is not the default look.** The bag/quest set "Hào Kiệt" (70100 / 75300 / 80200) only
  appears around level 5. A new character has empty slots, and the game draws the default outfit 79900 and
  wooden sword 89900, as in a level-3 player on `captures/ct1-2026-11-01/c8.png` (behind "manina").
- **Unity InputField selects all its text** when text is set while it has focus, which looks like a
  selection bug in the mock. Leave mock inputs empty or set them before focusing.
- **The game may exit** when Frida detaches after hooking draw methods. Read-only scripts are safe.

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

1. **Asset**: the same image as the game, found by name (`images.js`, jadx strings, `sizes.tsv` in
   `captures/ui-assets-apk`), not a look-alike. Look-alikes found on 29/11: `arrow` vs `pointer_arrow`,
   `input_bg` vs `khung-12`, `createcs/bk` vs `lobby0`.
2. **Position and size**: from code or Frida numbers, converted to Unity units (below). The overlay must not
   ghost.
3. **9-slice scale**: compare border and bar thickness in pixels with `zoom.py`, then set
   `pixelsPerUnitMultiplier` (new = old × mock px / game px).
4. **Colours**: sample fills, borders and text with `zoom.py`. A colour difference usually means a
   different asset, not a different tint.
5. **Fonts**: the face (heading `chelthm` = bold, body `chelthm_regular`), the size (compare text widths in
   pixels), and outline or none.
6. **Animation**: strips (frames stacked vertically) play with `UiKit.Frames(name, parent, sheet, seconds)`.
   Take the frame time from the class constants.
7. **Characters**: layers, draw order and anchor from `docs/app/character-sprites.md`. Gear from
   `players.py`, not from guesses: empty slots draw the defaults (outfit 79900, wooden sword 89900).
   Compare the composed sprite with a real player of the same level in a capture.
8. **Texts**: every label and option value, word for word, from a real screenshot or the packet that
   fills the screen. If the real text is unknown, say so and keep a neutral placeholder.
9. **Other aspect ratios**: render at 1280×720 too. The game uses ExtendViewport, so the height is fixed at
   500 and the width grows.

## Converting game numbers to Unity

- Game stage: 500 units high; Unity canvas: 600 high, so multiply by 1.2 (`UiSpec.*.Scale`). scene2d numbers are
  y up from the bottom-left. J2ME-style screens (`sql` draws, `sqai` screens) are y down from the top-left,
  with the screen centre at y 250.
- Put the numbers in the screen's `UiSpec` class, with a comment giving the source (class, field, capture) and
  marking estimates. Write findings into `docs/app/` (for example `docs/app/character-sprites.md`).
