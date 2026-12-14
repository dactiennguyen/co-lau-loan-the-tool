# REA for the remake: fast and exact (1.1.2)

This file lists what has already been proven and what went wrong before, so you don't rediscover either. Read it before any REA, fix or verify brief. Every value still needs its own address; this file only says where to look and how to read.

## 0. The flow (user rule)

**Current default (user, 02/12 evening):** Claude REA → fix right away → one Claude verifier re-REAs the fix with
its own emulation → commit/merge. Run the blind second side (steps 2 and 5 below) only when the user asks for an
independent review again.


1. **Claude REA.** Write a "part | formula | address | value" table for every drawn part.
2. **Blind second side.** Use Codex, or a blind Opus 5.5 agent when Codex is out of quota. The blind side reads only the remake C#, the binary and jadx. No `docs/`, no `*.md`, no `captures/` other than the APK, no `Tests/`, no git history.
3. **Settle by emulation.** Where the two sides disagree, the emulator decides. A disagreement is never resolved by vote or by "looks right".
4. **Fix** in a worktree. Put constants in Specs, no comments except `// docs/app/...#anchor`, and add EditMode tests.
5. **Both sides re-verify the fix** with their own emulation. "Unproven" is not a pass.
6. **Commit, rebase, run the full suite, push.** First run `scripts/unity-tests.sh` on the rebased tree and secret-scan the diff. Then fast-forward main, push, and remove the worktree and branch.

**Subagents cannot write report files** (`report.md`, `out.md` are often refused). Tell every agent to put the whole report in its final reply, and save it yourself under `captures/evidence-*/`.

## 1. Class map

### Battle

| Class | Role | Key addresses |
|---|---|---|
| `com.mh.sqnc` | battle state machine. States: 8 = waiting for input, 9 = End, 15, 16 = Leave. `w()` takes queued messages, but only when both fighters are idle (action 0 or 6) | `a()`, `d(int)` 0x14c4cf0, `w()` 0x155f1a8, `a48` end store 0x1534078, `a38` button command switch 0x150f9fc |
| `com.mh.sqmx` | battle view. `j()` 0x13fe63c calls `A()` 0x1407844 `sqjv.a()` times | `a40` draw 0x140d550, `i()` layout 0x13fa124, `c(Z)` clears effect lists 0x149c2f4 |
| `com.mh.sqjv` | step pacer: `s = c+3; n = s/2; c = s−2n` gives 1, 2, 1, 2 … A new one per battle | 0x10386a0 |
| `com.mh.sqll` | fighters and bars; `a_()` is only called from `A()` | `h(won)` loser pose 0x11fe9d0 |
| `com.mh.sqeb` / `sqed` / `sqea` | player / mob / other fighter. `sqa.f()` 0x6d6d70 means idle (action 0 or 6) | `sqeb.b(I)` 0xb499a4, `sqed.a(ZZ)` 0xb77a18 |
| `com.mh.sqcz` | turn clock | update 0xa0c9d4, draw 0xa06a4c |
| `com.mh.sqdt` | win/lose banner (extends `sqfa`). Table `{0,0,0,2,1,2},{2}`, hidden at step 51 | `a(tex)` 0xafa964, `b_` 0xafb780 |
| `com.mh.sqdn` | reward dialog "Thưởng" / "Điểm Phạt" | draw `b` 0xa7bc20, tick `h()` 0xaa00fc, `d(int)` number text 0xa9ee34 |
| `com.mh.sqpv` | packet parsers. End tail: has-end flag, won byte, r1 (EXP), r2, r3 (x), n, then n pairs (A, B) | 0x18cdac4 |
| `com.mh.sqnj` / `sqfp` | sound play / variant picker. `sqnl()` sets the last variant to −1 | `sqnj.c` 0x1689a2c, `sqfp.a(IIF)` 0xc7b040 |
| `com.mh.sqdb` | vibration, stepped once per tick in `sqaf.j_` | `b()` |
| `com.g.t.sqad` / `sqae` / `sqdk` | battle HUD buttons. They fire on touch-down (`sqae.touchDown` → `a16` → `sqad.a(I)`). Mode `sqdk.a(ZZI)` 0x3816390 | `sqad.a2` 0x3682a64 |
| `com.g.e.sqam` | shared OK/Hủy confirm dialog (scene2d Dialog) | show `a3` 0x28e30c0 |

### Map

| Class | Role | Key addresses |
|---|---|---|
| `com.mh.sqcf` | hero controller | tick 0x8da148, key down 0x938f14 / 0x9407cc, key up 0x93d550 / 0x9415bc, `b()` clears keys, `e()` 0x9431b0 re-asserts the held side key, attack a14 0x9424b0 |
| `com.mh.sqlp` | hero (state `f(n)`, direction `k`: 1 up, 2 down, 4 left, 8 right) | `f(int)`, `d(II)` |
| `com.mh.sqir` | map scene. Real key path: `sqir.a(I)` 0xf70714 → `sqcf.a(code, code, sqlp)` (records the `sqfw` side slot) | |
| `com.mh.sqss` / `sqt` | tile layer / ground test | `sqss.c` 0x8f4c28, `sqt.d` 0x8f5690 |
| `com.g.t.sqct` | joystick: sectors 0x37bc94c, `f()` 0x37b981c sends U, D, L, R | |
| `com.mh.sqfr` | engine key table `d[]`, clear `d()` 0xc8b954 | |
| `com.g.t.sqag` / `com.g.c.sqa` | map touch HUD (`sqlf.t`) and its command button `a` ("Chọn", hidden while the map command is `sqa.o`; "Đóng" 113 for the reward dialog). Fires on touch-up inside (`sqap`) | `layout` 0x36a2698, `draw` 0x36aa72c, `a(sqd)` 0x36b1fc4, `b()` 0x36b33c8, `sqa.a(Batch,…)` 0x27e5ccc |
| `com.g.e.sqjk(sqjp)` / `com.mh.sqiz` | timed wait box ("Vui lòng chờ...", `sqjp.a(10)` = 10 s, `h` in seconds) / its timeout Runnable → `sqir.z()`. Gate wait: `sqir.q` blocks a second send, `sqir.aa` only gates `A()`/`g()`/`e()`; `s2c/11` closes it via `com.f.sqa.x`, `s2c/1256` via `sqlf.q` → `sqir.A` → `z()` then `sqjk.a()` | `sqjk.act` 0x2db0874, `sqjk.g` 0x2db2d34, `sqir.M` 0xf7ce2c, `sqir.z` 0xf7abd0, `sqir.A` 0xf7dc7c; docs/app/events/06-map-mobs.md#chờ-qua-cổng |
| `com.tlgdx.twelvelord.squ` / `sqo` | safe-area insets: `squ.e()` 0x25e8730 = `sqo.g ? (squ.c ≥ 0 ? squ.c : round(getSafeInsetTop · sqo.i / getHeight)) : 0`; `squ.c` = property `colau.safetop` (−1). `sqo.g` = portrait (`OrientationPolicy.b()`, set in `sqo.a(ZII)` 0x25b5e28), false on Android landscape, so every inset is 0 there | `squ.d` 0x25e7958, `squ.a(II)` 0x25eaad0, clinit 0x25eac30 |
| `com.mh.sqiq` / `com.mh.sqio` | scene holder of the main screen (`p` = `sqir` map or `sqmb` battle) / its worker thread "MainScreen-N". `d(n)` only sets `t`; the next `e_` tick runs `e(t)` instead of `p.e_()`: `p.s()` (hides HUD), `p = null`, queue `m_`; `m_` builds `new sqir`/`sqmb`, sets `p`, `p.r()`. While `p` is null nothing is drawn: black clear (`sqla.k` `glClearColor(0,0,0,1)`). No fade (docs/app/map-swap.md) | `sqiq.e_` 0xeabd64, `e(I)` 0xeb0e38, `m_` 0xeb512c, draw `a(sql,II)` 0xead988 |
| `com.mh.sqaq` (`sqcx`, `sqcy`) / `com.mh.sqtq` (`sqdq`) | dialog open/close effect `sqaf.d`/`sqaf.e` (set in `com.f.sqa.n` 0x24b859c) / loading spinner of top-level screen switches `sqaf.a(IZZ[Object)` 0x776ec4. Neither is used for map or zone changes | `sqaf.j_` 0x75b420, `sqaf.a12` 0x75e508 |
| `com.mh.sqlf` | map screen controller: shows the reward dialog `D()` 0x1139a14, closes it `d(?, 113)` 0x113f2d4 | `v()` 0x1150828, `E()` 0x1160f60, resize `a(IIZ)` 0x112dc4c |

Add a row whenever you prove a new class.

## 2. One frame, in order

```
sqla.render 0x10e3fc8
  n = sqes.a(dt)  0xbdbbe0   (dt ≤ 0.25 s, one step per 0.04 s, at most 2 steps per frame)
  n × sqla.l() 0x10ebd84 → sqaf.j_ 0x75b420
        e(); screen shake counter (sqaf.q, sqnf: 20 ticks, amplitude 7); sqdb.b() vibration
        → sqai.g → sqiq.e_ → sqmb.e_ 0x1308dcc:  if (!x) { sqnc.p(); sqnc.a(); sqmx.j(); }
              sqmx.j(): sqjv.a() × sqmx.A()  → fighters sqll.a_, bars, sparks, effects, banner
  sqla.k() draw 0x10d93fc: camera shifted for the shake → sql batch → screen draw (shakes) → camera restored
  Stage.act / Stage.draw (scene2d: buttons and dialogs, do not shake)
```

So:
- **Per tick (40 ms):** state counters (`E`), the clock, shake, vibration, the board.
- **Per `A()` step (3 per 2 ticks):** fighters, bars, sparks, skill effects, the end banner.

Tables in `battle-fighters.md` count `A()` steps. The remake uses `StepPacer` and `BattleStage.Advance()` to match.

## 3. Emulator rules (each of these has caused a wrong conclusion before)

- **Run the Java constructors and `clinit`** of every object you build before calling methods on it. `sqnl()` sets d = −1; skipping it gave the wrong first sound variant on both sides.
- **Build start states from a real sequence.** Don't set fields by hand. With `k = 8` set by hand, "y frozen while leaving a ladder" came out wrong; a real climb leaves k = 1.
- **Send input through the real path** (`sqir.a(I)` / `sqir.e_(I)`), not into `0x938f14`. Calling the inner handler skips the `sqfw` slot, and the side-key re-assert after an attack was missed that way.
- **Record the address of the `bl`, not the return address.** For example 0x8ddcc0, not 0x8ddcc4.
- **Record each call with its JNI method name and the return address it came from.** Don't infer call order from listing order.
- **Ready-made pieces** in `scripts/jni/emu/`:
  - `emux.py`: emulator with args 9+ on the stack, private-field collisions, nonvirtual dispatch, draw hooks.
  - `game/fighters.py`: battle fighters built like `sqll.c`. Use `make()`, `stubs()`, `builder_stubs()`, `player()`, `mob()`, `battle()`, `snap()`, `fmt()`.
  - `game/hero_game.py <scenario>`: map hero per tick. The scenario format is in `game/hero_example.txt`: a grid line, then "left top state ticks dir", then events like "0 down 99".
  - `tracer.py`: every arithmetic and branch operation of one function.
  - `jmap.py`: stand-in Map, List and StringBuilder objects.

## 4. Positions and sizes

- **Read each drawn part's own draw call.** Never offset a child from its parent's centre. Write a positions table in `docs/app`.
- **Coordinates.**
  - The `sql` wrapper (`com.mh.sql`) is y-down with a top-left origin.
  - scene2d/libGDX is y-up: `top = 500 − y − h` on the 1068×500 stage.
  - `sqd.a` text draws at y − 4 in libGDX y-up. The `sql` overloads compute `H − y − 4`, so on screen (y-down) the text sits 4 **lower**. The `− 4` in `sqv.a(sqd, F)` only cancels that: the digit centre lands on F (within about 1 unit on the phone). Missing this put the battle HP number 4 units too high (14/12).
- **Anchors** (J2ME style):
  - 0 = top-left
  - 1 = horizontal centre
  - 3 = centre
  - 8 = left
  - 33 = horizontal centre + bottom
  - 40 = bottom-right
  - Halves use integer division (`w >> 1`). Check `sqdr.a8` 0xacfbbc.
- **Rounding.** Copy it exactly: Java `Math.round` is half-up (C# `Math.Round` is half-even), `(int)` truncates, `/` is integer division, and Table rounds up sizes and floors y-up positions.
- **scene2d sizes.** `scripts/gdx_layout.py` covers these:
  - **MSDF fonts:** built at 48 px, scale = size/48. One-line Label height = cap − 2·descent (regular16 → 17, regular18 → 20 after ceil). `sqd.b()` = (int)(lineHeight·1.2) (18 → 22).
  - **Button:** `getPrefWidth` = max(label + 28, up art width, down art width). NinePatch min size is the full texture size unless the skin calls `setMinSize`; only `window_bg` (100×100) does.
  - **Dialog:** `initialize` adds `contentTable` (row 0, column 0) and `buttonTable` (row 1, column 0) with `space(6)`. `dialog.add(x)` goes to row 1, column 1, so +6 left and +6 top even though those cells are empty.
  - **Table rows never go negative:** row height = `max(0, cell h + padTop + padBottom)` (Table.java:259–261). With a
    negative padTop (title plates: `padTop(−44 − 14)`) the row is 0 high and the actor sits at
    `padTop + (row − padTop − padBottom − h)/2` inside it (plate −5, content at 44). y-up positions are floored, which is a
    ceil in y-down. Missing this cost a wrong merge (574bbb92, fixed in the next commit).
  - **Centring:** `Math.round((stage − size) × 0.5)`. Read whether it re-centres on resize (`sqt.a(F,F)`).
- **Art sizes.** The APK `.dat` files are encrypted. The decoded PNGs in `games/Assets/GameAssets` have the same pixel size (the `.dat` files are larger by 1–16 bytes of padding). A texture's `getWidth()` is that size; frame width = width / number of columns (`sqfa.a3` 0xc10e44).

## 5. Colours and fonts

- **Skin styles:** `com.g.sqe.a1` / `com.d.sqk.b2`, for example `lb-regular-16`, `blue-bd-2-16`, `btn-gray-bd-16`. `jni/trace.sh` on the constructor gives `Label(text, skin, "style")` and `setColor`. Look the style up in `docs/app/ui-colors.md`.
- **Actor colour multiplies the style colour.** For example, `sqam`'s body has style white × `setColor(BLACK)`, so it is black.
- **Fixed colours:** `com.tlgdx.twelvelord.sqb` (clinit 0x2544304) and `Color.*` statics, read through `GetStaticObjectField`.
- **Per-state colour or art:** find the threshold and its rounding. For example, the clock turns red when `s < 6` on the rounded-up seconds; disabled labels use ink 0.62; the disabled button art is `g[i]`.
- **Native-drawn fonts:** `sqey` fields, for example `J` = regular18, `I` = regular16, `t` = chelthmbd14, `w` = chelthmbd16. On Android `sqey.a(Z,F)` 0xc00e14 returns 1, which selects the MSDF path.
- **Number formats** often hide special cases. For example, `sqdn.d` prints 0 as "   0" (three spaces) and a negative n as "-n"; `sqte.a(long, ".")` groups thousands.

## 6. Animation

- **Frame tables:** `sqfa.m` (frames per step), `l`, `o`, read from the Java constructor or a Frida dump. Step with `sqfa.a_()` 0xc31af4.
- **Know whether a counter counts ticks or `A()` steps** (section 2), and whether a value returned from a function is actually waited on. `sqdt.a` returns 51, but `d(16)` overwrites it with 15.
- **Easing:** integer formulas, for example `sqeh.a(I)` 0xb90c24: 0 below N = 26, then 1000 − (1000 − 40(N − 25))²/1000, then 1000 from N = 50. Copy the integer division and the truncation.
- **Random:** `nextInt(n)` / `MathUtils.random()`. Note when the draw happens (each play, each state change) and whether the remake can match only the distribution or also the sequence.
- **"Done" conditions:** the end of an action, idle checks (`sqa.f`), and holds. Read the exact branch.

## 7. Brief templates

**Claude REA**
- Goal; files to write; the rules in `captures/evidence-audit-battle/cx/common.md` and this file.
- Known leads, marked "verify, don't trust".
- The numbered questions.
- The remake files to compare.
- The report: ❌/❓/✅ table (part | remake file:line | game address | how sure), per-part positions and timings, ❓ list, all in the final reply.

**Blind REA or blind verify**
- Same questions, named by behaviour and class only, never by conclusion.
- The blind rules from section 0.
- The emulator rules from section 3.
- An overall PASS/FAIL for a verify.

**Claude verifier**
- The fixer's claims with their addresses, to re-prove one by one.
- Regressions.
- Re-run the earlier scenario sets.
- PASS/FAIL with every ❌ given as address plus file:line.

**Fixer**
- Both REA reports.
- What you settled yourself.
- What is still open: the fixer must settle it from the binary before changing code.
- The rules; the docs to update; the tests; `scripts/unity-tests.sh`; the mock.
- The diff written to `captures/`.
- No commit, no `git stash`.

## 8. Tests

`scripts/unity-tests.sh <worktree> <mirror>`. Seed `SEED_LIBRARY` with an existing mirror's Library. Run one mirror per agent, and never run tests in the user's open `games/` project. 0 failed is the bar; the Net* live tests skip.

## 9. Real battles against a local server (battle probe)

`GAME_SERVER_BIN=<built game-server> scripts/battle-probe.sh [out_dir] [normal,auto,timed]`. It refuses to start if a Unity already has the mirror open (checked before copying), starts an in-memory game-server on 127.0.0.1:27877 (admin 27880, CI test admin), syncs `games/` into the mirror `/Volumes/D/TEST/unity-mirror-battle-probe` (`PROBE_MIRROR`, never `games/`), runs `Games.EditorTools.BattleProbe.Batch` (Editor/BattleProbe*.cs) in batch mode with graphics, and kills the server and Unity on exit, Ctrl-C or timeout (trap).

- Own PlayerPrefs: the script appends ` probe` to the mirror's `productName` (`ProjectSettings.asset`, after the rsync). Editor PlayerPrefs (`~/Library/Preferences/unity.<company>.<product>.plist`) and `persistentDataPath` follow company + product, so the mirror never reads the user's `cllt.net.*` override and never writes their Ghi nhớ / `lastUser` / `lastPassword`, even when killed. `Batch` refuses to run (exit 2, `BattleProbe từ chối: …` in unity.log) unless the product ends with ` probe`.
- No non-local connection: before Play mode, `Batch` refuses if `NetConfig.Load()` would boot Online to a host other than exactly `127.0.0.1`/`localhost`, or if `PROBE_SERVER_URI` (`ServerUri.TryParse`) or `PROBE_ADMIN_URI` (http) is not one of those hosts; `Run` checks again. The mirror boots Offline; the probe switches to the local server with `GameApp.SwitchNet` (old session unsubscribed and disposed), which writes the override into the mirror's own prefs, and clears it at the end.
- It also refuses when a private member it reads by reflection is gone (names it: `GameInput.SetStick`, `ButtonBar._main`, `WorldHud._windows`, `BoardView._hintOn`…).
- Run bound: `PROBE_TIMEOUT_MIN` (default 40). BattleProbe writes `verdicts.txt` with `probe: hết giờ … FAIL` and exits 2 at the limit; the script kills Unity and the server `PROBE_KILL_GRACE_MIN` (default 5) minutes later (exit 124).

- Each run registers fresh throwaway characters and sets them up through the admin API: A lv12 at M1 with 10 HP potions (normal, auto), B lv21 at M18 with ring 375 (Luyện Ngục) and 5 potions (timed).
- Moves go through `BoardView.Down` (same path as a touch), the bag and auto buttons through `ButtonBar` pointer-down, bag slots and the auto window through pointer-click.
- Output in `captures/battle-probe/<run>/`: `events.log` (every BattleFlow state, turn, result, reject, hint, clock, banner, HP and auto wait, with tick and wall time), `verdicts.txt` (PASS/FAIL/UNVERIFIED per check), `NN-*.png`, `unity.log`, `server.log`.
- To compare with an older commit: `git worktree add --detach <dir> <commit>`, copy the three `BattleProbe*.cs(.meta)` and the script in, run with `PROBE_WT=<dir> PROBE_MIRROR=<another mirror> SEED_LIBRARY=<a mirror's Library>`.
- Local-server limits: the server answers in a few ms, so "Đang đợi đối thủ" (turn unknown when Fill ends) and a timed blow landing before the own result arrives cannot be produced; the server's BattleSkip comes ~27.5 s into the client's 30 s clock, so the turn is lost by the server, not by the client's own timeout.
- Reading the verdicts: a timed blow that lands while the own result is not yet applied (`_active`, applied when leaving Idle) is held and applied after the move; a 0-damage blow changes no HP; the first blow arrives ~1.4 s before Fill + `TurnSeconds` (server clock starts at BattleStart, the client at Fill). The "potion keeps the turn" case needs `TurnsLeft ≥ 1` while hurt, so it is UNVERIFIED in some runs. MobDelay only applies when the first Turn is the mob's; the server always lets the player start.
- The admin JWT lasts 15 min; the probe signs in again on HTTP 401 and retries PATCH on HTTP 409 (character still saving). The server binary may carry a compiled-in maps path from another worktree: the script sets `GAME_MAPS`.
