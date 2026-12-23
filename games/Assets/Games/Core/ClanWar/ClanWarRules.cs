using System;

namespace Games.Core.ClanWar
{
    /// <summary>
    /// Luật phía game của Tranh Bá Sứ Quân (docs/remake/clan-war-plan.md): ở chiến trường hay không, Khiêu chiến có vào trận ngay không,
    /// màu tên, đồng hồ. Server kiểm lại mọi thứ; client chỉ chọn cách hiện.
    /// </summary>
    public static class ClanWarRules
    {
        /// <summary>Đang đứng ở chiến trường Tranh Bá.</summary>
        public static bool OnField(int mapId) => mapId == ClanWarSpec.Map;

        /// <summary>Bấm Khiêu chiến là vào trận luôn, không hộp mời (mục 5): ở chiến trường trong giai đoạn Tàn Sát.</summary>
        public static bool DirectChallenge(int mapId, ClanWarPhase phase) => OnField(mapId) && phase == ClanWarPhase.Slaughter;

        /// <summary>
        /// Màu tên của người có sứ quân <paramref name="otherClan"/> khi mình ở sứ quân <paramref name="myClan"/> (0: chưa biết hay không có
        /// sứ quân): chỉ ở chiến trường, và chỉ khi biết sứ quân của cả hai bên.
        /// </summary>
        public static ClanWarNameTint Tint(int mapId, long myClan, long otherClan)
        {
            if (!OnField(mapId) || myClan == 0 || otherClan == 0) return ClanWarNameTint.Normal;
            return myClan == otherClan ? ClanWarNameTint.Ally : ClanWarNameTint.Enemy;
        }

        /// <summary>Màu ARGB của tên theo <paramref name="tint"/>; null là giữ màu tên thường.</summary>
        public static uint? NameColor(ClanWarNameTint tint) => tint switch
        {
            ClanWarNameTint.Ally => ClanWarSpec.AllyNameColor,
            ClanWarNameTint.Enemy => ClanWarSpec.EnemyNameColor,
            _ => null,
        };

        /// <summary>Giờ server lúc giờ máy là <paramref name="nowMs"/>: giờ máy cộng <see cref="ClockOffset"/>.</summary>
        public static long ServerNow(ClanWarStatus s, long nowMs) => nowMs + ClockOffset(s);

        /// <summary>
        /// Lệch giờ máy so với server: giờ server của gói (<see cref="ClanWarStatus.ServerNowMs"/>) trừ giờ máy lúc nhận
        /// (<see cref="ClanWarStatus.ReceivedMs"/>), đúng ở mọi giai đoạn dù máy chỉnh giờ sai bao nhiêu (chỉ lệch bằng độ trễ mạng của gói).
        /// Gói không có giờ server thì ước từ giai đoạn (<see cref="EstimatedOffset"/>). Chưa có giờ nhận: 0.
        /// </summary>
        public static long ClockOffset(ClanWarStatus s)
        {
            if (s.ReceivedMs <= 0) return 0;
            return s.ServerNowMs > 0 ? (long)Math.Min(s.ServerNowMs, long.MaxValue) - s.ReceivedMs : EstimatedOffset(s);
        }

        /// <summary>
        /// Lệch giờ ước khi gói không mang giờ server, như Đấu Trường (<c>ArenaTab.ClockOffset</c>) [project đặt]: giờ máy lúc nhận nằm trong
        /// giai đoạn server báo thì 0; trước lúc giai đoạn bắt đầu thì dời tới lúc bắt đầu, từ lúc giai đoạn hết trở đi thì dời tới ngay trước
        /// lúc hết. Máy chỉnh sai giờ không làm đồng hồ báo 00:00 hay đếm thừa. Chưa mở, Đã hết: 0.
        /// </summary>
        static long EstimatedOffset(ClanWarStatus s)
        {
            if (s.PhaseEndMs == 0) return 0;
            ulong start = s.PhaseStartMs;
            if (start == 0) return 0;
            long from = (long)Math.Min(start, long.MaxValue), until = (long)Math.Min(s.PhaseEndMs, long.MaxValue);
            if (s.ReceivedMs < from) return from - s.ReceivedMs;
            if (s.ReceivedMs >= until) return until - 1 - s.ReceivedMs;
            return 0;
        }

        /// <summary>Giây còn lại tới <paramref name="untilMs"/> (giờ server), làm tròn lên; 0 khi đã qua hay không có giờ.</summary>
        public static long SecondsLeft(ClanWarStatus s, ulong untilMs, long nowMs)
        {
            if (untilMs == 0) return 0;
            long left = (long)Math.Min(untilMs, long.MaxValue) - ServerNow(s, nowMs);
            return left <= 0 ? 0 : (left + 999) / 1000;
        }

        /// <summary>
        /// Giai đoạn lúc <paramref name="nowMs"/> (giờ máy): gói tới mỗi 5 giây, nên tính từ các mốc giờ của gói (boss ra, Tàn Sát, kết thúc)
        /// theo giờ server (<see cref="ServerNow"/>), không lùi về trước giai đoạn gói báo. Chưa mở, Đã hết giữ như gói.
        /// </summary>
        public static ClanWarPhase PhaseAt(ClanWarStatus s, long nowMs)
        {
            if (s.Phase == ClanWarPhase.Closed || s.Phase == ClanWarPhase.Over) return s.Phase;
            long t = ServerNow(s, nowMs);
            ClanWarPhase at = Reached(s.EndAtMs, t) ? ClanWarPhase.Over
                : Reached(s.SlaughterAtMs, t) ? ClanWarPhase.Slaughter
                : Reached(s.BossAtMs, t) ? ClanWarPhase.Boss
                : ClanWarPhase.Open;
            return at > s.Phase ? at : s.Phase;
        }

        /// <summary>
        /// Giai đoạn để bật, tắt nút (Khiêu chiến): như <see cref="PhaseAt"/> nhưng chỉ coi là Đã hết khi gói báo Đã hết. Giờ tính ở máy
        /// (trễ mạng, gói không có giờ server) có thể hết sớm hơn server trong khi server vẫn nhận trận; gói tới mỗi 5 giây nên chậm nhất 5
        /// giây là khớp.
        /// </summary>
        public static ClanWarPhase ActionPhaseAt(ClanWarStatus s, long nowMs)
        {
            ClanWarPhase p = PhaseAt(s, nowMs);
            return p == ClanWarPhase.Over && s.Phase != ClanWarPhase.Over ? s.Phase : p;
        }

        static bool Reached(ulong mark, long t) => mark != 0 && t >= (long)Math.Min(mark, long.MaxValue);

        /// <summary>Lúc giai đoạn <paramref name="phase"/> hết: của gói khi đúng giai đoạn gói báo, không thì mốc giờ kế tiếp của buổi.</summary>
        public static ulong PhaseEnd(ClanWarStatus s, ClanWarPhase phase) =>
            phase == s.Phase ? s.PhaseEndMs : phase switch
            {
                ClanWarPhase.Open => s.BossAtMs,
                ClanWarPhase.Boss => s.SlaughterAtMs,
                ClanWarPhase.Slaughter => s.EndAtMs,
                _ => 0,
            };

        /// <summary>Giây còn lại của giai đoạn đang chạy (<see cref="PhaseAt"/>); Chưa mở và Đã hết không có đồng hồ.</summary>
        public static long PhaseSecondsLeft(ClanWarStatus s, long nowMs)
        {
            ClanWarPhase p = PhaseAt(s, nowMs);
            return p == ClanWarPhase.Closed || p == ClanWarPhase.Over ? 0 : SecondsLeft(s, PhaseEnd(s, p), nowMs);
        }

        /// <summary>Giây miễn PK còn lại (sau khi thua ở Tàn Sát); 0 khi không miễn.</summary>
        public static long ProtectionSecondsLeft(ClanWarStatus s, long nowMs) =>
            PhaseAt(s, nowMs) == ClanWarPhase.Slaughter ? SecondsLeft(s, s.ProtectedUntilMs, nowMs) : 0;

        /// <summary>Trước Tàn Sát khung đếm sát thương boss, từ Tàn Sát trở đi đếm điểm PK.</summary>
        public static ClanWarBoardKind Counting(ClanWarPhase phase) =>
            phase == ClanWarPhase.Slaughter || phase == ClanWarPhase.Over ? ClanWarBoardKind.Pk : ClanWarBoardKind.Boss;

        /// <summary>Dòng của sứ quân mình (tô sáng trong cửa sổ xếp hạng).</summary>
        public static bool IsMine(ClanWarRow row, ulong myClanId) => myClanId != 0 && row.ClanId == myClanId;

        /// <summary>Quái <paramref name="mobId"/> (gói Mobs) là Đại Thú Vương.</summary>
        public static bool IsWarBoss(long mobId) => mobId == ClanWarSpec.BossMobId;

        /// <summary>Tab BXH của Tranh Bá (dòng là sứ quân, không phải người).</summary>
        public static bool IsRankingTab(int tab) => tab == ClanWarSpec.BossRankingTab || tab == ClanWarSpec.PkRankingTab;

        /// <summary>
        /// Gắn sứ quân của mình vào bảng vừa nhận (ClanWarBoard không mang mã sứ quân của người xem): mã từ ClanWarState, tên lấy dòng của
        /// nó trong bảng, không có dòng thì tên sứ quân của mình (<paramref name="myClanName"/>). Trả lại chính <paramref name="board"/>.
        /// </summary>
        public static ClanWarBoard? Own(ClanWarBoard? board, ulong myClanId, string? myClanName)
        {
            if (board == null) return null;
            board.MyClanId = myClanId;
            ClanWarRow? row = myClanId == 0 ? null : board.Rows.Find(r => r.ClanId == myClanId);
            board.MyClanName = row?.Name ?? myClanName ?? "";
            return board;
        }

        /// <summary>Chuỗi đã tới mức có điểm Liên Trảm.</summary>
        public static bool StreakPays(int streak) => streak >= ClanWarSpec.StreakBonusFrom;
    }
}
