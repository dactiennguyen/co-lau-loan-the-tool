using Games.Core.Common;

namespace Games.Core.ClanWar
{
    /// <summary>Hằng số Tranh Bá Sứ Quân phía game (docs/remake/clan-war-plan.md mục 9).</summary>
    public static class ClanWarSpec
    {
        /// <summary>Chiến trường Tranh Bá (M32): bản chép lưới và hình của Đấu Trường M29 (game-server/data/maps/maps.toml).</summary>
        public const int Map = 32;

        /// <summary>Tên người khác sứ quân (đánh được) và cùng sứ quân trên đầu, ở chiến trường; còn lại màu tên thường của game.</summary>
        public const uint EnemyNameColor = Palette.Opaque | 0xFF4A3D, AllyNameColor = Palette.Opaque | 0x6BFF5A;

        /// <summary>Khu 255 của ClanWarState: không ở chiến trường.</summary>
        public const int NoZone = 255;

        /// <summary>Đại Thú Vương (mã quái 49020 của gói Mobs): boss của giai đoạn Săn Boss, tên vàng như boss Hoàng Kim.</summary>
        public const uint BossMobId = 49020;

        /// <summary>Hai tab BXH của Tranh Bá (RankingTabs, giao thức 18): mỗi dòng là một sứ quân.</summary>
        public const int BossRankingTab = 12, PkRankingTab = 13;

        /// <summary>Khiêu chiến ở Tàn Sát chờ DuelStart hay Notice tối đa chừng này (ms) trước khi cho bấm lại.</summary>
        public const long ChallengeWaitMs = 3000;

        /// <summary>Liên Trảm bắt đầu cộng điểm từ trận thắng liên tiếp này (mục 6): chuỗi từ đây trở lên tô màu khác trên khung.</summary>
        public const int StreakBonusFrom = 5;
    }
}
