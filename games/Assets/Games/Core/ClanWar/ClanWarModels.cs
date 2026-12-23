using System.Collections.Generic;

namespace Games.Core.ClanWar
{
    /// <summary>Giai đoạn của buổi Tranh Bá (số trên gói ClanWarState, như <c>WarPhase</c> của server).</summary>
    public enum ClanWarPhase
    {
        /// <summary>Tắt, hay chưa tới giờ mở cửa của tuần.</summary>
        Closed = 0,
        /// <summary>Mở cửa, chưa bắt đầu: vào đứng chờ.</summary>
        Open = 1,
        /// <summary>Giai đoạn 1: Săn Boss.</summary>
        Boss = 2,
        /// <summary>Giai đoạn 2: Tàn Sát.</summary>
        Slaughter = 3,
        /// <summary>Buổi tuần này đã hết giờ.</summary>
        Over = 4,
    }

    /// <summary>Hai bảng xếp hạng sứ quân của Tranh Bá.</summary>
    public enum ClanWarBoardKind
    {
        /// <summary>Tổng sát thương lên Đại Thú Vương.</summary>
        Boss = 0,
        /// <summary>Tổng điểm PK (thắng + Liên Trảm + Chấm Dứt Liên Trảm).</summary>
        Pk = 1,
    }

    /// <summary>Màu tên người khác trên đầu ở chiến trường Tranh Bá.</summary>
    public enum ClanWarNameTint
    {
        /// <summary>Ngoài chiến trường, hay chưa biết sứ quân của một bên: màu tên thường.</summary>
        Normal,
        /// <summary>Cùng sứ quân với mình: không đánh được.</summary>
        Ally,
        /// <summary>Khác sứ quân: đánh được ở giai đoạn Tàn Sát.</summary>
        Enemy,
    }

    /// <summary>
    /// Trạng thái Tranh Bá của mình (ClanWarState, S2C 310; docs/remake/clan-war-plan.md mục 14): giai đoạn và các mốc giờ của buổi, số
    /// của mình và của sứ quân mình, chuỗi thắng, miễn PK. Giờ là ms Unix của server; lệch giờ máy tính từ giờ server của gói
    /// (<see cref="ServerNowMs"/>) và <see cref="ReceivedMs"/> (<see cref="ClanWarRules.ClockOffset"/>).
    /// </summary>
    public sealed class ClanWarStatus
    {
        public ClanWarPhase Phase;
        /// <summary>Lúc giai đoạn hiện tại hết; Chưa mở và Đã hết: lúc mở cửa buổi kế tiếp.</summary>
        public ulong PhaseEndMs;
        /// <summary>Các mốc của buổi: mở cửa, boss ra (giai đoạn 1), Tàn Sát (giai đoạn 2), kết thúc.</summary>
        public ulong OpenAtMs, BossAtMs, SlaughterAtMs, EndAtMs;
        /// <summary>Đang ở chiến trường (server nói).</summary>
        public bool Inside;
        /// <summary>Khu chiến trường đang đứng (từ 0); <see cref="ClanWarSpec.NoZone"/> khi không ở chiến trường.</summary>
        public int Zone = ClanWarSpec.NoZone;
        /// <summary>Điểm PK, sát thương boss của riêng mình trong buổi.</summary>
        public uint MyPoints;
        public ulong MyDamage;
        /// <summary>Số trận thắng liên tiếp đang có (Liên Trảm tính từ trận thứ 5).</summary>
        public int Streak;
        /// <summary>Thắng, thua ở Tàn Sát trong buổi.</summary>
        public uint Wins, Losses;
        /// <summary>Miễn PK tới lúc này; 0 là không miễn.</summary>
        public ulong ProtectedUntilMs;
        /// <summary>Mã sứ quân của mình; 0 là chưa có sứ quân.</summary>
        public ulong ClanId;
        /// <summary>Điểm PK, sát thương boss của cả sứ quân mình (cộng mọi khu).</summary>
        public uint ClanPoints;
        public ulong ClanDamage;
        /// <summary>Hạng hiện tại của sứ quân mình trên bảng boss, bảng PK; 0 là chưa có hạng.</summary>
        public int ClanBossRank, ClanPkRank;
        /// <summary>Giờ server lúc dựng gói; 0 là gói không có giờ server (lệch giờ máy chỉ ước được từ giai đoạn).</summary>
        public ulong ServerNowMs;
        /// <summary>Giờ máy lúc nhận gói (client đặt); 0 là không tính lệch giờ.</summary>
        public long ReceivedMs;

        /// <summary>Lúc giai đoạn đang chạy bắt đầu; 0 khi Chưa mở, Đã hết.</summary>
        public ulong PhaseStartMs => Phase switch
        {
            ClanWarPhase.Open => OpenAtMs,
            ClanWarPhase.Boss => BossAtMs,
            ClanWarPhase.Slaughter => SlaughterAtMs,
            _ => 0,
        };
    }

    /// <summary>Một dòng bảng xếp hạng: một sứ quân.</summary>
    public sealed class ClanWarRow
    {
        public int Rank;
        public ulong ClanId;
        public string Name = "";
        /// <summary>Mã cờ của sứ quân (như ClanTag.icon).</summary>
        public int Flag;
        public ulong Value;
    }

    /// <summary>Một bảng xếp hạng Tranh Bá (gói ClanWarBoard): đang diễn ra, hay bảng đã chốt của buổi gần nhất.</summary>
    public sealed class ClanWarBoard
    {
        public ClanWarBoardKind Kind;
        /// <summary>Buổi đang chạy (số trực tiếp); false: kết quả đã chốt gần nhất (<see cref="SettledAtMs"/>, 0 khi chưa có buổi nào).</summary>
        public bool Live;
        public ulong SettledAtMs;
        public List<ClanWarRow> Rows = new List<ClanWarRow>();
        /// <summary>Sứ quân của mình (0 khi chưa vào sứ quân; gói không có, lấy từ ClanWarState), tên (dòng của nó trong bảng, hay tên
        /// sứ quân của mình), hạng và số của nó (của gói); hạng 0 là chưa có hạng.</summary>
        public ulong MyClanId;
        public string MyClanName = "";
        public int MyRank;
        public ulong MyValue;
    }
}
