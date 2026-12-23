using System.Collections.Generic;
using Games.Core.Common;

namespace Games.Core.Clan
{
    /// <summary>
    /// Sứ quân của mình (Mine, như <c>sqad</c>). <see cref="Joined"/> false: chỉ <see cref="RejoinAtMs"/> và <see cref="Applied"/> có
    /// nghĩa; true: các trường còn lại.
    /// </summary>
    public sealed class ClanMine
    {
        public bool Joined;

        /// <summary>Chưa vào: lúc được vào sứ quân khác (ms Unix, 0 = ngay) sau khi rời.</summary>
        public ulong RejoinAtMs;

        /// <summary>Chưa vào: mã các sứ quân đang có đơn xin của mình.</summary>
        public List<uint> Applied = new List<uint>();

        public uint Id;
        public string Name = "";
        public int Flag, Level;
        public ulong Prestige;
        /// <summary>Thanh thế cần để lên cấp kế; 0 = cấp tối đa.</summary>
        public ulong PrestigeNext;
        public ulong Fund;
        /// <summary>Quân lương tiêu khi lên cấp kế; 0 = cấp tối đa.</summary>
        public ulong UpgradeCost;
        public int Members, Capacity;
        /// <summary>Duy trì mỗi tuần (Xu quân lương); 0 = "Miễn phí".</summary>
        public uint Upkeep;
        public int UnpaidWeeks;
        /// <summary>Giải tán lúc (ms Unix); 0 = không đang giải tán.</summary>
        public ulong DisbandAtMs;
        public string Notice = "";
        public ClanAdmission Admission;
        public int MinLevel;
        public ulong LeaderId;
        public string LeaderName = "";
        public ClanRole MyRole;
        public ulong JoinedAtMs;
        public uint WeekMerit;
        public ulong TotalMerit;
        /// <summary>Quân công từ góp tuần này / tối đa mỗi tuần.</summary>
        public int DonatedMerit, DonatedMeritMax;
        public int PendingApplications;

        public bool Disbanding => DisbandAtMs != 0;

        public bool MaxLevel => PrestigeNext == 0;

        /// <summary>Thẻ trên đầu của chính mình (client không biết mã nhân vật của mình nên dựng từ Mine); null khi chưa vào. Mine không có
        /// Uy danh: <paramref name="honor"/> lấy từ dòng ClanTags của sứ quân mình (<see cref="RemoteClan.MyTag"/>).</summary>
        public ClanTag? TagWith(bool honor) => Joined ? new ClanTag { id = (int)Id, name = Name, icon = Flag, role = (int)MyRole, honor = honor } : null;
    }

    /// <summary>Một trang danh sách sứ quân (List, như <c>sqp</c>).</summary>
    public sealed class ClanListPage
    {
        public int Page = 1, Pages = 1;
        public List<ClanListRow> Rows = new List<ClanListRow>();
    }

    /// <summary>Một dòng danh sách sứ quân (như <c>sqq</c>).</summary>
    public sealed class ClanListRow
    {
        public uint Id;
        public string Name = "";
        public int Flag, Level, Members, Capacity;
        public ClanAdmission Admission;
        public int MinLevel;
        public string Leader = "";
        public bool Applied;
    }

    /// <summary>Một đơn xin (Applications, như <c>sqw</c>).</summary>
    public sealed class ClanApplication
    {
        public ulong CharacterId;
        public string Name = "";
        public int Level;
        public ulong AppliedAtMs;
    }

    /// <summary>Một thành viên (Members, như <c>sqs</c>).</summary>
    public sealed class ClanMember
    {
        public ulong CharacterId;
        public string Name = "";
        public int Level;
        public ClanRole Role;
        public uint WeekMerit;
        public ulong TotalMerit;
        public bool Online;
        public ulong JoinedAtMs;
    }

    /// <summary>Một dòng nhật ký (Logs, như <c>sqr</c>); câu server dịch sẵn.</summary>
    public sealed class ClanLogLine
    {
        public ulong AtMs;
        public string Text = "";
    }

    /// <summary>Một mục tiêu tuần (Activity, như <c>sqh</c>).</summary>
    public sealed class ClanGoal
    {
        public ClanGoalKind Kind;
        public ulong Progress, Target, Mine;

        public bool Done => Target > 0 && Progress >= Target;
    }

    /// <summary>Lượt đánh phỉ mỗi tuần còn lại (bốn byte <c>a, b, c, d</c> của <c>sqg</c>, đo DP1: 2,2,1,1 → 1,2,1,1 sau khi khởi binh).</summary>
    public sealed class ClanRaidTurns
    {
        public int Left, Total, WarlordLeft, WarlordTotal;
    }

    /// <summary>Lượt đánh phỉ đang diễn ra (<c>sqz</c>; docs/app/events/23-danh-phi.md#sqz-lượt-đang-diễn-ra-lệnh-103-và-trong-sqg).</summary>
    public sealed class ClanRaid
    {
        public ClanRaidKind Kind;
        /// <summary>Ải đang đánh, 1 = ải 1 (<c>g</c>); <see cref="Stages"/> + 1 là sào huyệt.</summary>
        public int Stage;
        /// <summary>Quái còn lại / quái của ải (<c>h</c>, <c>i</c>).</summary>
        public uint Left, Total;
        /// <summary>Giờ hết lượt, mili giây Unix (<c>j</c>).</summary>
        public ulong EndsAtMs;
        /// <summary>Số trận mình đã đánh / tối đa trong lượt (<c>k</c>, <c>l</c>).</summary>
        public int Fought, Max;
        /// <summary>Số ải trước sào huyệt (chỉ có ở remake; game gốc chỉ nói "3 ải và sào huyệt" trong kênh).</summary>
        public int Stages;
        /// <summary>Người khởi binh (<c>m</c>).</summary>
        public string Starter = "";

        /// <summary>Đang ở sào huyệt (sau ải cuối).</summary>
        public bool InLair => Stages > 0 && Stage > Stages;
    }

    /// <summary>Cấu hình sứ quân server gửi lúc vào game (Config, như <c>sqm</c>). Giá trị mặc định = mẫu <c>guild.jsonl:276</c>.</summary>
    public sealed class ClanConfig
    {
        public int Flags = 8;
        public uint CreateCost = 500;
        public int CreateLevel = 30;
        public uint DonateMin = 1000, XuPerMerit = 200;
        public int DonateMeritMax = 50;
        public int NameMin = 4, NameMax = 14;
        public int NoticeMax = 150;
        public int MinLevelLow = 10, MinLevelHigh = 300;
        /// <summary>Bản đồ Doanh Trại (hộp khu ghi tên sứ quân); 0 khi server chưa mở doanh trại (giao thức 10).</summary>
        public int CampMap = 26;
        /// <summary>Bản đồ không đổi khu được (<c>sqm.p</c>; game gốc thứ tự 25, 26, 27 = M26, M27, M28), có cả <see cref="CampMap"/>.</summary>
        public List<int> FixedMaps = new List<int> { 26, 27, 28 };
    }

    /// <summary>Một Binh pháp (<c>sqah</c>): số của sứ quân mình và chữ của mục.</summary>
    public sealed class ClanTactic
    {
        public int Id;
        /// <summary>Cấp hiện tại / tối đa (<c>b</c>, <c>c</c>).</summary>
        public int Level, Max;
        /// <summary>Cấp sứ quân cần để mở (<c>d</c>).</summary>
        public int Need;
        /// <summary>Xu quân lương lên cấp kế (<c>e</c>; 0 khi đã tối đa).</summary>
        public ulong Cost;
        /// <summary>Đang có tác dụng (<c>f</c>, server gửi): đã học mà false là tạm ngưng vì thiếu lương.</summary>
        public bool Active;
        public string Name = "";
        /// <summary>Mô tả (<c>h</c>); rỗng thì hộp chi tiết ghi "Chưa có mô tả.".</summary>
        public string Description = "";
        /// <summary>Chữ hiệu ứng từng cấp (<c>i</c>), phần tử k − 1 là cấp k.</summary>
        public List<string> Effects = new List<string>();
    }

    /// <summary>Một mục Quân nhu (<c>sqab</c>).</summary>
    public sealed class ClanSupply
    {
        /// <summary>Mã mục, gửi kèm lệnh Mua (<c>a</c>).</summary>
        public uint Row;
        /// <summary>Mã vật phẩm của server (<c>b</c>; đổi sang mã client bằng <c>ServerItemIds</c>).</summary>
        public uint Item;
        /// <summary>Giá quân công (<c>c</c>).</summary>
        public uint Price;
        /// <summary>Đã mua tuần này / giới hạn tuần (<c>d</c>, <c>e</c>).</summary>
        public int Bought, Week;
        /// <summary>Cấp sứ quân cần (<c>f</c>).</summary>
        public int Need;
        /// <summary>Mục đã mở (<c>g</c>, server gửi; client không tự so cấp).</summary>
        public bool Open;
    }

    /// <summary>Thẻ Quân nhu (<c>sqaa</c>): quân công còn dùng được, các mục, số ngày phải ở sứ quân mới được mua.</summary>
    public sealed class ClanSupplies
    {
        public ulong Merit;
        public List<ClanSupply> Rows = new List<ClanSupply>();
        public int StayDays = 3;
    }

    /// <summary>Lời mời vào sứ quân (Invite, như <c>sqo</c>).</summary>
    public sealed class ClanInvite
    {
        public uint ClanId;
        public string Name = "";
        public int Flag, Level, Members, Capacity;
        public string Inviter = "";
        /// <summary>Giây còn lại lúc server gửi.</summary>
        public int Seconds;
    }

    /// <summary>Một dòng ClanTags (S2C 251): thẻ của một nhân vật; mã sứ quân 0 là bỏ thẻ. <see cref="Honor"/>: sứ quân có Uy danh đang có
    /// tác dụng (giao thức 12).</summary>
    public sealed class ClanTagEntry
    {
        public ulong CharacterId;
        public uint ClanId;
        public string Name = "";
        public int Flag;
        public ClanRole Role;
        public bool Honor;

        /// <summary>Thẻ vẽ trên đầu; null khi không có sứ quân.</summary>
        public ClanTag? Tag => ClanId == 0 ? null : new ClanTag { id = (int)ClanId, name = Name, icon = Flag, role = (int)Role, honor = Honor };
    }

    /// <summary>
    /// Bảng Tranh hùng 12 châu (gói Clan loại 31; game gốc <c>sqa</c> = danh sách <c>sqb</c> + châu đang khởi binh, docs/app/events/22-su-quan.md#sqa--sqb-12-châu-lệnh-31).
    /// Ngoài các trường của game gốc, server bản làm lại gửi thêm giai đoạn, giờ Công thành, điểm, mình có sứ quân / là Chủ soái và số
    /// của quyền lợi (game gốc viết cứng trong <c>com.mh.ah.sqc</c>).
    /// </summary>
    public sealed class SiegeBoard
    {
        public SiegePhase Phase;
        /// <summary>Giờ bắt đầu / kết thúc Công thành của tuần này, mili giây Unix (0 khi server không gửi).</summary>
        public ulong StartAtMs, EndAtMs;
        public List<SiegeChau> Rows = new List<SiegeChau>();
        /// <summary>Châu sứ quân mình khởi binh tuần này (<c>sqa.b</c>); 0 = chưa.</summary>
        public int Mine;
        /// <summary>Điểm Công thành của sứ quân mình / của mình tuần này.</summary>
        public uint ClanPoints, MyPoints;
        /// <summary>Mình đang ở sứ quân / là Chủ soái (hai cờ <c>Z</c> của <c>sqc.a(sqa, châu, Z, Z, I)</c>, server gửi).</summary>
        public bool InClan, Leader;
        /// <summary>Thuế châu mỗi tuần: <see cref="TaxXu"/> + <see cref="TaxXuPerLevel"/> × cấp map Xu và <see cref="TaxPrestige"/> Thanh thế
        /// (game gốc "10.000 + 1.000 x cấp map Xu và 1.000 Thanh thế").</summary>
        public uint TaxXu = 10000, TaxXuPerLevel = 1000, TaxPrestige = 1000;
        /// <summary>Quà Chủ soái mỗi tuần giữ châu (game gốc 1 Trứng Phượng Hoàng).</summary>
        public List<SiegeGift> LeaderGifts = new List<SiegeGift>();
        /// <summary>Số ngày ở sứ quân để có quyền lợi.</summary>
        public int StayDays = 3;
        /// <summary>Điểm mỗi trận thắng Lính / Tướng thủ thành.</summary>
        public int SoldierPoints = 1, GeneralPoints = 3;

        /// <summary>Châu mã <paramref name="id"/>; null khi không có.</summary>
        public SiegeChau? Find(int id) => id == 0 ? null : Rows.Find(c => c.Id == id);
    }

    /// <summary>Một châu (<c>sqb</c>): mã, tên, cấp map, chủ châu, số sứ quân khởi binh (<c>f</c>), cộng số của bản làm lại.</summary>
    public sealed class SiegeChau
    {
        public int Id;
        public string Name = "";
        /// <summary>Cấp map (<c>sqc.c(id)</c>): thuế châu và cấp quái thủ thành.</summary>
        public int Level;
        public int Map;
        /// <summary>Mã sứ quân giữ châu (<c>sqb.d</c>); 0 = chưa có chủ.</summary>
        public uint Holder;
        public string HolderName = "";
        public int HolderFlag;
        /// <summary>Số sứ quân khởi binh tuần này (<c>sqb.f</c>).</summary>
        public int Declared;
        /// <summary>Điểm cao nhất của các sứ quân khởi binh châu này tuần này.</summary>
        public uint Best;
        /// <summary>Quyền lợi riêng (<c>sqc.d(id)</c>): +% Xu khóa nhặt được, % dòng Đá rơi (0 = như thường), lượt Tiễu phỉ / Phỉ tướng thêm.</summary>
        public int XuKhoaPercent, StonePercent, RaidTurns, WarlordTurns;
    }

    /// <summary>Một món quà Chủ soái của châu (mã vật phẩm của server, số lượng, tên server gửi).</summary>
    public sealed class SiegeGift
    {
        public uint Item;
        public int Quantity;
        public string Name = "";
    }
}
