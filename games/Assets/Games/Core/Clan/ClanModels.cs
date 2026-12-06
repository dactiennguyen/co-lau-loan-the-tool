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

        /// <summary>Thẻ trên đầu của chính mình (client không biết mã nhân vật của mình nên dựng từ Mine); null khi chưa vào.</summary>
        public ClanTag? Tag => Joined ? new ClanTag { id = (int)Id, name = Name, icon = Flag, role = (int)MyRole } : null;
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

    /// <summary>Một dòng ClanTags (S2C 251): thẻ của một nhân vật; mã sứ quân 0 là bỏ thẻ.</summary>
    public sealed class ClanTagEntry
    {
        public ulong CharacterId;
        public uint ClanId;
        public string Name = "";
        public int Flag;
        public ClanRole Role;

        /// <summary>Thẻ vẽ trên đầu; null khi không có sứ quân.</summary>
        public ClanTag? Tag => ClanId == 0 ? null : new ClanTag { id = (int)ClanId, name = Name, icon = Flag, role = (int)Role };
    }
}
