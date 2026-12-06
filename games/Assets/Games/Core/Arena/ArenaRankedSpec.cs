using System.Collections.Generic;

namespace Games.Core.Arena
{
    /// <summary>Bậc của Đấu Trường xếp hạng, đúng số trên gói ArenaStatus / ArenaMatchFound / WatchList (<c>sqa.c</c>).</summary>
    public enum ArenaBracket
    {
        /// <summary>Dưới cấp 30. Số lạ trên gói (ngoài 0–4) giữ nguyên khi đọc để tab vẫn ra "Bậc ?" như game gốc.</summary>
        None = 0,
        Lv30 = 1,
        Lv51 = 2,
        Lv101 = 3,
        Lv151 = 4,
    }

    /// <summary>
    /// Hằng của tab "Đấu" và Đấu Trường xếp hạng phía client (<c>com.mh.u.sqb</c>, <c>com.g.v.sqed</c>; docs/app/hud-windows.md#tab-đấu).
    /// </summary>
    public static class ArenaRankedSpec
    {
        /// <summary>Lôi Đài Quan (NPC 168): mở BXH Đấu Trường (server: game-server/docs/rules/arena.md#gói-1).</summary>
        public const uint Npc = 168;

        /// <summary>Cấp báo danh (chữ "Đạt cấp 30 để báo danh Đấu trường" của <c>sqb.p</c>).</summary>
        public const int Level = 30;

        /// <summary>Số chấm "Hôm nay" của game gốc (<c>sqb.b</c> = 3; <c>sqb.d(sqa)</c> = clamp(hôm nay, 0, 3)). Remake lấy số chấm từ
        /// <see cref="ArenaStatus.DailyNeeded"/> của server, tối đa <see cref="MaxPips"/> [Suy luận].</summary>
        public const int DailyPips = 3;

        /// <summary>Trần số chấm khi server đổi số trận mỗi ngày: năm chấm còn chừa chỗ cho "Tuần N/M" bản ngắn ở bảng ngang [Suy luận].</summary>
        public const int MaxPips = 5;

        /// <summary>Chấm "Hôm nay": cách chữ 6, bước 18, cỡ 12 × 12 (giả lập <c>sqei.draw</c>: x 94, 112, 130 khi W("Hôm nay") = 56).</summary>
        public const int PipGap = 6, PipStep = 18, PipSize = 12;

        /// <summary>Khoảng bậc của chữ "Bậc …" (<c>sqb.q</c>), theo bậc 1–4.</summary>
        public static readonly IReadOnlyList<string> BracketRanges = new[] { "30-50", "51-100", "101-150", "151+" };

        /// <summary>Giờ Việt Nam cố định của <c>com.mh.sqtx</c> (<c>a</c> = 25 200 000 ms), không theo múi giờ máy.</summary>
        public const long ClockOffsetMs = 25_200_000, DayMs = 86_400_000;

        /// <summary>Đổi bậc trên gói thành enum; ngoài 1–4 là <see cref="ArenaBracket.None"/>.</summary>
        public static ArenaBracket BracketOf(int code) => code >= 1 && code <= 4 ? (ArenaBracket)code : ArenaBracket.None;
    }
}
