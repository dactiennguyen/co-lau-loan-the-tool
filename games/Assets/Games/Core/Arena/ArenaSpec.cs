namespace Games.Core.Arena
{
    /// <summary>
    /// Số đo của Khiêu chiến ở Đấu Trường (docs/app/events/20-dau-truong.md DT1–DT3; luật server: game-server/docs/rules/arena.md).
    /// </summary>
    public static class ArenaSpec
    {
        /// <summary>Cấp tối thiểu để mời và được mời (Luật của Lôi Đài Quan: "từ cấp 10"; client gốc <c>com.mh.p.sqt</c> báo
        /// "Cần đạt cấp 10 để khiêu chiến", "Người chơi này chưa đạt cấp 10").</summary>
        public const int DuelLevel = 10;

        /// <summary>Hộp lời mời tự đóng (và tự từ chối) sau 20 giây (<c>com.g.m.sqf</c>, hằng 20; DT3).</summary>
        public const int InviteSeconds = 20;

        /// <summary>Mặc định hai ô của hộp gửi lời mời (<c>com.g.m.sqj</c>): "Cho xem" bật, "Không dùng kỹ năng" tắt.</summary>
        public const bool WatchDefault = true, NoSkillsDefault = false;

        /// <summary>Map Đấu Trường (M29, thứ tự 28 của client gốc): trận đánh ở đây dùng nền <c>bkplay_arena</c> (docs/app/battle-screen.md#nền,
        /// DT1).</summary>
        public const int Map = 29;
    }
}
