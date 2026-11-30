using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/battle-screen.md#tài-sản
    public static class BattleViewSpec
    {
        public const string ArtResource = "BattleArt";

        public const string Background = "bkplay";
        public const string PiecePrefix = "chess_piece_";
        public const string Crystal = "chess_crystal";
        public const string Numbers = "mb_numbers";
        public const string BoardFrame = "mb_board_frame";
        public const string Win = "text_win", Lose = "text_lose";
        public const string TurnMine = "turn_mine", TurnTheirs = "turn_theirs", NoMove = "txt_no_move", Waiting = "txt_waiting";
        public const string CountGold = "txt_con_gold", CountRed = "txt_con_red", TurnsGold = "txt_luot_gold", TurnsRed = "txt_luot_red";

        public const int CursorSheetMine = 9243, CursorSheetTheirs = 9245, ArrowMine = 9241, ArrowTheirs = 9244;
        public const int SheetDivisor = 4, SmallSheetDivisor = 2;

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
            public const string Trough = "hud_bar_trough", HpFill = "hud_bar_fill_hp";
            public const string ManaTrough = "bhud_mp_trough", ManaFill = "bhud_mp_fill";
            public const string PowerTrough = "bhud_power_trough", PowerFill = "bhud_power_fill";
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
            public const int Size = 52, SmallSize = 44;
            public const int ChatRight = 105;
            public const int LabelFont = 16;
            public const string NotYourTurn = "Chưa tới lượt của bạn.";
            public const string AutoOn = "Bạn tự đánh tiếp trận này.";
            public const string ConfirmTitle = "Chú ý", ConfirmBody = "Bạn muốn thoát khỏi trận đấu", Yes = "Có", No = "Không";
        }

        // docs/app/battle-transition.md#hộp-đối-đầu-commhsqdm
        public static class Vs
        {
            public const string Panel = "panel_plain", Dragon = "hdragon", Spark = "crystal_blue";
            public const int PanelSlice = 20;
            public const int NameTop = 12, LevelTop = 40, IqTop = 64;
        }

        // docs/app/battle-video.md#bố-cục-một-khung-ảnh-2400×1080
        public static class Open
        {
            public const float ClockRaise = 41;
            public const float ButtonX = 34.5f;
            public static readonly float[] ButtonY = { 225.5f, 300.9f, 377.3f };
            public const float AutoY = 150f;
            public const float LabelDrop = 34f;
            public const float SettingsRight = 79f, SettingsY = 22.5f;
            public const float FrameOut = 7f, FrameSlice = 16f;
            public static readonly Color CheckerDark = new Color(0, 0, 0, 0.45f), CheckerLight = new Color(0, 0, 0, 0.3f);
            public const bool TallPanel = true;
            public const int ManaRowY = 49, PowerRowY = 65;
            public const int PanelSlice = 20;
            public const float BarRate = 0.3f;
            public const int LungeGap = 25;
            public const float BannerRise = 1f;
            public const float FighterScale = 1f;
            public const float EndDensity = 1f;
            public const int ExplosionDelay = 0;
        }
    }
}
