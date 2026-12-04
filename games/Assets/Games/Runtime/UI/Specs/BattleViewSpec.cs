using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/battle-screen.md#tài-sản
    public static class BattleViewSpec
    {
        public const string ArtResource = "BattleArt";

        public const string Background = "bkplay";
        public const string Crystal = "chess_crystal";
        public const string Numbers = "mb_numbers";
        public const string BoardFrame = "mb_board_frame", BoardFrameRed = "mb_board_frame_red";
        public const string Win = "text_win", Lose = "text_lose";
        public const string TurnMine = "turn_mine", TurnTheirs = "turn_theirs", NoMove = "txt_no_move", Waiting = "txt_waiting";
        // docs/app/battle-screen.md#bàn-client-lệch-bàn-server
        public const string DesyncLog = "Trận: bàn lệch server (CRC server {0:x8}, client {1:x8})";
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
            public const string LevelPrefix = "Lv.";
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public static class Buttons
        {
            public static readonly string[] Main = { "battle_skill", "battle_bag", "battle_surrender" };
            public static readonly string[] Disabled = { "battle_skill_disabled", "battle_bag_disabled", "battle_surrender_disabled" };
            public static readonly string[] Labels = { "Kỹ năng", "Túi đồ", "Đầu hàng" };
            public const string Leave = "Thoát";
            public const string Auto = "battle_manual", AutoLabel = "Tự chơi";
            public const string Chat = "iconchat", ChatLabel = "Chat", Settings = "battle_setting";
            public const int LabelFont = 16;
            public const float DisabledInk = 0.62f;
            public const string NotYourTurn = "Chưa tới lượt của bạn.";
            public const string AutoStopped = "Bạn tự đánh tiếp trận này.";
            public const string ConfirmBody = "Bạn muốn thoát khỏi trận đấu", Yes = "OK", No = "Hủy";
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

        // docs/app/battle-screen.md#còn-mở-bố-cục
        public static class Open
        {
            public const float EndDensity = 1f;
        }
    }
}
