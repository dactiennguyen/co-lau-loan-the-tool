using System.Collections.Generic;
using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/battle-screen.md#tài-sản
    public static class BattleViewSpec
    {
        public const string ArtResource = "BattleArt";

        public const string Crystal = "chess_crystal";
        public const string Numbers = "mb_numbers";
        public const string BoardFrame = "mb_board_frame", BoardFrameRed = "mb_board_frame_red";
        public const string Win = "text_win", Lose = "text_lose";
        public const string TurnMine = "turn_mine", TurnTheirs = "turn_theirs", NoMove = "txt_no_move", Waiting = "txt_waiting";
        // docs/app/battle-screen.md#bàn-client-lệch-bàn-server
        public const string DesyncLog = "Trận: bàn lệch server (CRC server {0:x8}, client {1:x8})";
        public const string StuckLog = "Battle: fighters never settled, forced home (me state {0} x {1}/{2}, opponent state {3} x {4}/{5})";

        // docs/app/battle-screen.md#tua-các-lượt-dồn
        /// <summary>Tua các lượt dồn: mỗi khung chạy tối đa chừng này tick, hay chừng này mili giây, cái nào tới trước thì nghỉ để vẽ.</summary>
        public static class CatchUp
        {
            public const int MaxSteps = 400;
            public const double BudgetMs = 10;
        }

        public const string CountGold = "txt_con_gold", CountRed = "txt_con_red", TurnsGold = "txt_luot_gold", TurnsRed = "txt_luot_red";

        public const int CursorSheetMine = 9243, CursorSheetTheirs = 9245, ArrowMine = 9241, ArrowTheirs = 9244;
        public const int SheetDivisor = 4, SmallSheetDivisor = 2;
        // docs/app/battle-screen.md#viên-cờ-commhsqck
        public const int PieceSheet = 9220, PieceSheets = 9;

        public const int FighterSlotPlayer = 2, FighterSlotOpponent = 5;

        public const int DevTimeoutTicks = 200;

        public const string SoundHit = "atk_hit", SoundVs = "atk_vs";

        // docs/app/battle-screen.md#đồng-hồ-lượt
        public static class Clock
        {
            public const string Plate = "mb_clock_plate", Digits = "mb_digits", DigitsRed = "mb_digits_red";
        }

        // docs/app/battle-screen.md#hai-bên-chân-dung-tên-thanh
        public static class Side
        {
            public const string PanelTall = "bhud_panel_tall", PanelShort = "hud_panel";
            public static readonly Vector4 PanelSlice = new Vector4(11, 0, 63, 0);
            public const string Trough = "hud_bar_trough", HpFill = "hud_bar_fill_hp";
            public static readonly string[] HpFills = { HpFill, "bhud_hp_fill_bonus1", "bhud_hp_fill_bonus2", "bhud_hp_fill_bonus3", "bhud_hp_fill_bonus4" };
            public static readonly Vector4 HpSlice = new Vector4(6, 0, 6, 0);
            public const string ManaTrough = "bhud_mp_trough", ManaFill = "bhud_mp_fill";
            public const string PowerTrough = "bhud_power_trough", PowerFill = "bhud_power_fill";
            public const string TimeTrough = "bhud_time_trough", TimeFill = "bhud_time_fill";
            public const string Badge = "hud_level_badge";
            public const int NameFont = 14, LevelFont = 16;
            public static string LevelPrefix => L.T("battle.side.level_prefix");
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public static class Buttons
        {
            public static readonly string[] Main = { "battle_skill", "battle_bag", "battle_surrender" };
            public static readonly string[] Disabled = { "battle_skill_disabled", "battle_bag_disabled", "battle_surrender_disabled" };
            public static readonly IReadOnlyList<string> Labels = new TextList(
                "battle.button.skill", "battle.button.bag", "battle.button.surrender");
            public static string Leave => L.T("common.button.quit");
            public const string Auto = "battle_manual";
            public static string AutoLabel => L.T("battle.button.auto");
            /// <summary>Nút Đánh hộ: máy đánh nốt trận này (bản làm lại, design/ui-art/auto/battle_button.py).</summary>
            public const string Assist = "battle_assist";
            public static string AssistLabel => L.T("battle.button.assist");
            public static string AutoThisBattle => L.T("battle.button.auto_this_battle");
            public const string Chat = "iconchat";
            public static string ChatLabel => L.T("battle.chat.label");
            public const string Settings = "battle_setting";
            public const int LabelFont = 16;
            public const float DisabledInk = 0.62f;
            public static string NotYourTurn => L.T("battle.button.not_your_turn");
            public static string AutoStopped => L.T("battle.button.auto_stopped");
            public static string ConfirmBody => L.T("battle.button.confirm_leave");
            public static string Yes => L.T("common.button.ok");
            public static string No => L.T("common.button.cancel");
            public const int Skill = 0, Bag = 1, Surrender = 2;
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public static class ButtonMode
        {
            public const int Off = 0, Theirs = 1, Mine = 2;
        }

        // docs/app/battle-transition.md#hộp-đối-đầu-commhsqdm
        public static class Vs
        {
            public const string Panel = "panel_plain", Dragon = "hdragon", Spark = "crystal_blue";
            public const int PanelSlice = 20;
            public static readonly Color Ink = Color.black;
        }

        // docs/remake/portrait-mode.md#trận-đánh: game 1.1.2 with sqo.g (portrait) on, every value emulated from the native code
        // (scripts in captures/portrait-2026-12-03/emu/battle/), checked against P-battle4.png (stage 500 × 1068).
        public static class Portrait
        {
            // o.sqb.e(W, H) 0x1c9f5c8 (sqmx.d 0x13e3c3c): cell at 100 % = max(36, min(52, (H − 520) / 8, (W − 84) / 8)).
            public const int CellMin = 36, CellMax = 52, CellTrimH = 520, CellTrimW = 84;
            // o.sqo.a(W, H) 0x1cda54c (sqmx.e 0x13e457c): largest cell = max(max(1, min(⌊(W − 27.24) / 8⌋, ⌊(H − 460) / 8⌋)), cell at 100 %).
            public const float MaxTrimW = 27.24f;
            public const int MaxTrimH = 460;
            // sqmx.v 0x13e6500: x = (W − 8u) / 2, y = o.sqb.g(H, u) 0x1c9fb4c = H − 8u − 110.
            public const int BoardBottom = 110;
            // sqll.c(Z) 0x11cd274: panels at x = o.sqb.a() = 6 and o.sqb.l(W) = W − 213, top = o.sqb.m(board y) = board y − 96.
            public const int PanelLeft = 6, PanelRightTrim = 213, PanelRaise = 96;
            // Bars beside the board (BattlePortrait.BarsBesideBoard): sqll.a28 0x11df098 passes −1 as the mana width → o.sqa.a1 0x1c8c2b8
            // draws hud_panel 207 × 52 and shifts the HP row by 12. Board too wide: same call as landscape (bhud_panel_tall 207 × 60, no shift).
            public const int PanelHeight = 52, RowShift = 12;
            // o.sqa.a6 0x1c95f9c (portrait flag): name font sqey.u = chelthmbrown14, ink sqey.v 3d2610, outline sqey.P fff4dc.
            public const uint NameInk = 0x3d2610, NameOutline = 0xfff4dc;
            // sqll.layout8 0x11bb1b4: x = X[i] + W / 5 + 30 (0x11bc37c) on the left, X[i] + W − 490 (0x11bc320) on the right,
            // y = o.sqb.p(board y) = board y − 134; no tier offset.
            public const int SpotLeftDiv = 5, SpotLeftAdd = 30, SpotRightTrim = 490, SpotRaise = 134;
            // sqmx.d31 0x13f1ff4: 64 opaque cells, colour sqmx.z[(r + c) % 2] (clinit 0x149d698) instead of black with alpha sqmx.A.
            public static readonly uint[] Checker = { 0x384f55, 0x2b3e43 };
            // sqmx.z36 0x13fc288: clock centre (W / 2, o.sqb.n(board y) = board y − 110).
            public const int ClockRaise = 110;

            // sqmx.a40 0x140d550 → sqlm.a4 0x120d6a4 (sql, board y, board y − 134): bkplay_v drawn square with
            // s = o.sqb.h 0x1ca03e0 = max(1, (board y − 134) / 451, W / 512) at ((W − 512 s) / 2, board y − 134 − 451 s).
            public const float BackdropSize = 512, BackdropGround = 451;
            // Then mb_panel_fill 96 × 96 tiled from (0, o.sqb.o(board y) = board y − 110) to the right and bottom edges, and the strip
            // at y − 2.5, 25 high: mb_panel_top_mid (56, W − 112 wide), mb_panel_top_end 56 wide at 0 and W − 56 (flipped).
            public const string PanelFill = "mb_panel_fill", StripMid = "mb_panel_top_mid", StripEnd = "mb_panel_top_end";
            public const int PanelTopRaise = 110, Tile = 96, StripEndW = 56, StripH = 25;
            public const float StripLift = 2.5f;

            // Vertical bars (only while BattlePortrait.BarsBesideBoard): sqll.layout8 → o.sqb.a(IIZZ) and sqll.a([IIII) 0x11d348c, drawn by o.sqa.a2 0x1c91f10.
            // Trough 10 × (8u + 6) at y = board y − 3 (o.sqb.q, o.sqb.j); mana x = board x − 36 | board right + 26,
            // power x = board x − 22 | board right + 12. Fill 6 wide at (x + 2, y + 2), (8u + 2) high, rising from the bottom.
            public const string ManaTrough = "bhud_mp_trough_v", ManaFill = "bhud_mp_fill_v", PowerTrough = "bhud_power_trough_v",
                PowerFill = "bhud_power_fill_v";
            public const int BarW = 10, BarInset = 2, FillW = 6, BarRise = 3, BarExtra = 6;
            public const int ManaOut = 36, PowerOut = 22, ManaOutRight = 26, PowerOutRight = 12;
            // Fill pixels (of the 418 px art): mana o.sqb.d(JJ) 0x1c9dcd8 = round(418 · now / max); power o.sqb.b(I) 0x1c9db74 =
            // 21 n − 2 with n = o.sqb.c(JJ) 0x1c9d5f8 = ⌊20 · now / max⌋; drawn height = round(fill · (h − 4) / 418).
            public const int FillArt = 418, PowerSteps = 20, PowerStep = 21, PowerTrim = 2;

            // com.g.t.sqdk: slot x = sqdk.a(IF) 0x3819678 = round((W − 382) / 2) + 110 · position; Skill, Bag, Surrender sit at positions
            // 0, 1, 3 (sqdk.a(IFZF) 0x3819220, safe inset ignored), Chat at 2 (sqad.layout3 0x3683964); bottom (y up) sqdk.a(IZ) = 36.
            public const int ButtonSpan = 382, ButtonPitch = 110, ButtonBottom = 36, ChatPosition = 2;
            public static readonly int[] Positions = { 0, 1, 3 };
            // sqad.draw5 0x3687a40 → sqad.a6 0x368b794: chat icon iconchat 44 × 44 at the slot + 4, label "Chat" like the others.
            public const int ChatInset = 4;
            // sqad.layout3: settings l = (W − 52, H − 44) y up = top-right, 44 × 44.
            public const int SettingsRight = 52;
            // Khác game gốc (chủ game 16/12): màn có tai thỏ thì nút lên cạnh tai thỏ, cách đỉnh màn 30 cho khỏi góc bo của máy.
            public const int SettingsScreenTop = 30;
        }

        // docs/app/battle-screen.md#còn-mở-bố-cục
        public static class Open
        {
            public const float EndDensity = 1f;
        }
    }
}
