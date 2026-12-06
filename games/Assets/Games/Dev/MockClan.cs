using System;
using System.Collections.Generic;
using Games.Core.Clan;
using Games.Core.Net;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Server Sứ quân giả cho chế độ Offline và ảnh mock: nhận gói c2s 250 thật (<see cref="ClanMessages.ReadRequest"/>), đổi dữ liệu giả
    /// theo luật của game-server/docs/rules/clan.md (bản rút gọn: không trừ Lượng, Xu, không chờ 24 giờ) và trả gói s2c 250 / 251 / Notice
    /// thật vào router của <see cref="Client"/>, ngay trong lúc gửi. Tên trong dữ liệu là tên giữ chỗ (repo công khai).
    /// </summary>
    public sealed class MockClanServer
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Clan = () => NotJoined().Client;

        const int PageRows = 10;
        const string Me = "NhanVat";
        const ulong MyId = 100005016;
        static readonly ulong[] Prestige = { 0, 1000, 4000, 9500, 18000, 29500, 45000, 65000, 90000, 120000 };

        readonly PacketRouter _router = new PacketRouter();
        readonly List<ClanListRow> _clans = new List<ClanListRow>();
        readonly List<ClanMember> _members = new List<ClanMember>();
        readonly List<ClanApplication> _applications = new List<ClanApplication>();
        readonly List<ClanLogLine> _logs = new List<ClanLogLine>();
        readonly List<ClanGoal> _goals = new List<ClanGoal>();
        readonly ClanConfig _config = new ClanConfig();
        readonly long _now;
        ClanMine _mine;

        MockClanServer()
        {
            _now = GameClock.UtcNowMs;
            Client = new RemoteClan(_router, Receive, hearNotices: true);
            string[] leaders = { "NguoiChoiA", "NguoiChoiB", "NguoiChoiC", "NguoiChoiD", "NguoiChoiE", "NguoiChoiF" };
            (string name, int level, int members, ClanAdmission admission)[] rows =
            {
                ("SuQuanA", 5, 11, ClanAdmission.Auto), ("SuQuanB", 4, 35, ClanAdmission.Review), ("SuQuanC", 4, 16, ClanAdmission.Review),
                ("SuQuanD", 3, 30, ClanAdmission.Auto), ("SuQuanE", 2, 3, ClanAdmission.Closed), ("SuQuanF", 1, 5, ClanAdmission.Auto),
            };
            for (int i = 0; i < rows.Length; i++)
                _clans.Add(new ClanListRow
                {
                    Id = (uint)(1001 + i), Name = rows[i].name, Flag = i, Level = rows[i].level, Members = rows[i].members, Capacity = Capacity(rows[i].level),
                    Admission = rows[i].admission, MinLevel = 10, Leader = leaders[i],
                });
            _mine = new ClanMine { Joined = false };
        }

        /// <summary>Phía client: đưa vào <see cref="Games.UI.Screens.WorldHud.ClanService"/> hay đăng ký Offline.</summary>
        public RemoteClan Client { get; }

        /// <summary>Chưa vào sứ quân; <paramref name="waitMinutes"/> &gt; 0: vừa rời, còn chờ bấy nhiêu phút mới được xin.</summary>
        public static MockClanServer NotJoined(int waitMinutes = 0)
        {
            var s = new MockClanServer();
            if (waitMinutes > 0) s._mine.RejoinAtMs = (ulong)(s._now + waitMinutes * 60_000L);
            s._mine.Applied.Add(1003);
            s._clans[2].Applied = true;
            return s;
        }

        /// <summary>Đã vào SuQuanA (cấp 3) với chức <paramref name="role"/>; <paramref name="disbanding"/>: Chủ soái vừa bấm Giải tán.</summary>
        public static MockClanServer Joined(ClanRole role, bool disbanding = false)
        {
            var s = new MockClanServer();
            ClanListRow c = s._clans[0];
            c.Level = 3;
            c.Capacity = Capacity(3);
            s._mine = new ClanMine
            {
                Joined = true, Id = c.Id, Name = c.Name, Flag = c.Flag, Level = 3, Prestige = 12692, PrestigeNext = 9500, Fund = 123011, UpgradeCost = 150000,
                Capacity = c.Capacity, Upkeep = 15000, Notice = "Tối nay 21:00 đi Bạch Hổ.", Admission = ClanAdmission.Review, MinLevel = 30,
                MyRole = role, JoinedAtMs = (ulong)(s._now - 20L * 86_400_000), WeekMerit = 30, TotalMerit = 420, DonatedMerit = 0, DonatedMeritMax = 50,
                DisbandAtMs = disbanding ? (ulong)(s._now + 23L * 3_600_000 + 40 * 60_000) : 0,
            };
            (string name, int level, ClanRole role, uint merit, bool online)[] people =
            {
                ("NguoiChoiA", 124, ClanRole.Leader, 36, true), ("NguoiChoiB", 134, ClanRole.Strategist, 51, true), ("NguoiChoiC", 131, ClanRole.Commander, 36, true),
                ("NguoiChoiD", 121, ClanRole.Elite, 36, false), ("NguoiChoiE", 102, ClanRole.Elite, 30, false), ("NguoiChoiF", 98, ClanRole.Soldier, 12, true),
            };
            for (int i = 0; i < people.Length; i++)
                s._members.Add(new ClanMember
                {
                    CharacterId = 100000001UL + (ulong)i, Name = people[i].name, Level = people[i].level, Role = people[i].role, WeekMerit = people[i].merit,
                    TotalMerit = people[i].merit * 4, Online = people[i].online, JoinedAtMs = (ulong)(s._now - (30L - i) * 86_400_000),
                });
            // Mình giữ chức đã chọn; Chủ soái là mình thì NguoiChoiA lùi xuống Quân sư.
            if (role == ClanRole.Leader) s._members[0].Role = ClanRole.Strategist;
            s._members.Insert(role == ClanRole.Leader ? 0 : s._members.Count, new ClanMember
            {
                CharacterId = MyId, Name = Me, Level = 121, Role = role, WeekMerit = 30, TotalMerit = 420, Online = true, JoinedAtMs = s._mine.JoinedAtMs,
            });
            s.Refresh();
            foreach ((string name, int level, int hours) in new[] { ("NguoiChoiG", 87, 0), ("NguoiChoiH", 64, 3), ("NguoiChoiK", 120, 30) })
                s._applications.Add(new ClanApplication
                {
                    CharacterId = 100000100UL + (ulong)s._applications.Count, Name = name, Level = level, AppliedAtMs = (ulong)(s._now - hours * 3_600_000L - 5 * 60_000),
                });
            s._mine.PendingApplications = s._applications.Count;
            s._goals.Add(new ClanGoal { Kind = ClanGoalKind.MobWins, Progress = 2000, Target = 2000, Mine = 214 });
            s._goals.Add(new ClanGoal { Kind = ClanGoalKind.Activity, Progress = 1240, Target = 3000, Mine = 96 });
            s._goals.Add(new ClanGoal { Kind = ClanGoalKind.Raid, Progress = 0, Target = 20, Mine = 0 });
            s.Log("Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900", 26 * 60);
            s.Log("Đã trả duy trì tuần này 15.000 Xu", 26 * 60);
            foreach (string n in new[] { "NguoiChoiF", "NguoiChoiE", "NguoiChoiD" }) s.Log(n + " được phong Tinh binh", 26 * 60);
            s.Log("NguoiChoiF vào sứ quân", 50 * 60);
            return s;
        }

        /// <summary>Lời mời mẫu cho hộp "Lời mời".</summary>
        public static ClanInvite SampleInvite() => new ClanInvite
        {
            ClanId = 1002, Name = "SuQuanB", Flag = 1, Level = 4, Members = 35, Capacity = Capacity(4), Inviter = "NguoiChoiB", Seconds = 60,
        };

        static int Capacity(int level) => 20 + 5 * (level - 1);

        /// <summary>Thêm một dòng nhật ký; danh sách giữ mới nhất trước như server.</summary>
        void Log(string text, int minutesAgo = 0)
        {
            _logs.Add(new ClanLogLine { AtMs = (ulong)(_now - minutesAgo * 60_000L), Text = text });
            _logs.Sort((a, b) => b.AtMs.CompareTo(a.AtMs));
        }

        ClanMember Find(ulong id) => _members.Find(m => m.CharacterId == id);

        void Refresh()
        {
            _mine.Members = _members.Count;
            ClanMember leader = _members.Find(m => m.Role == ClanRole.Leader);
            _mine.LeaderId = leader?.CharacterId ?? 0;
            _mine.LeaderName = leader?.Name ?? "";
            _mine.PendingApplications = _applications.Count;
        }

        bool Receive(int opcode, byte[] payload)
        {
            if (opcode != Opcodes.C2S.Clan) return false;
            Answer(ClanMessages.ReadRequest(payload));
            return true;
        }

        void Reply(ClanReply reply) => _router.Dispatch(new Frame(Opcodes.S2C.Clan, ClanMessages.Write(reply)));

        void Notice(string text) => _router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str(text).ToArray()));

        void SendMine()
        {
            Refresh();
            Reply(new ClanReply { Kind = ClanKind.Mine, Mine = _mine });
        }

        void Answer(ClanRequest q)
        {
            bool joined = _mine.Joined;
            ClanRole me = _mine.MyRole;
            switch (q.Command)
            {
                case ClanCommand.Mine: SendMine(); break;
                case ClanCommand.List: SendList(q.Text, q.Page); break;
                case ClanCommand.Create:
                    if (joined) Notice("Bạn đã ở trong một sứ quân");
                    else if (ClanRules.CheckName(q.Text, _config) != ClanError.None) Notice("Tên sứ quân không hợp lệ");
                    else if (_clans.Exists(c => string.Equals(c.Name, q.Text, StringComparison.OrdinalIgnoreCase))) Notice("Tên sứ quân đã có");
                    else
                    {
                        _mine = new ClanMine
                        {
                            Joined = true, Id = 2001, Name = q.Text, Flag = q.Flag, Level = 1, PrestigeNext = Prestige[1], UpgradeCost = 50000, Capacity = Capacity(1),
                            MyRole = ClanRole.Leader, JoinedAtMs = (ulong)_now, DonatedMeritMax = _config.DonateMeritMax, MinLevel = _config.MinLevelLow,
                        };
                        _members.Clear();
                        _members.Add(new ClanMember { CharacterId = MyId, Name = Me, Level = 121, Role = ClanRole.Leader, Online = true, JoinedAtMs = (ulong)_now });
                        Log(Me + " lập sứ quân " + q.Text);
                        Notice("Lập sứ quân thành công");
                        SendMine();
                    }
                    break;
                case ClanCommand.Apply:
                case ClanCommand.CancelApply:
                    ClanListRow row = _clans.Find(c => c.Id == q.ClanId);
                    if (row == null || joined) break;
                    bool apply = q.Command == ClanCommand.Apply;
                    row.Applied = apply;
                    if (apply && !_mine.Applied.Contains(row.Id)) _mine.Applied.Add(row.Id);
                    if (!apply) _mine.Applied.Remove(row.Id);
                    Notice(apply ? "Đã gửi đơn xin vào " + row.Name : "Đã huỷ đơn");
                    SendMine();
                    SendList("", 1);
                    break;
                case ClanCommand.Applications: Reply(new ClanReply { Kind = ClanKind.Applications, Applications = new List<ClanApplication>(_applications) }); break;
                case ClanCommand.Approve:
                case ClanCommand.Reject:
                    ClanApplication a = _applications.Find(x => x.CharacterId == q.CharacterId);
                    if (a == null || !ClanRules.CanRecruit(me)) break;
                    _applications.Remove(a);
                    if (q.Command == ClanCommand.Approve)
                    {
                        _members.Add(new ClanMember { CharacterId = a.CharacterId, Name = a.Name, Level = a.Level, Role = ClanRole.Soldier, Online = true, JoinedAtMs = (ulong)_now });
                        Log(a.Name + " vào sứ quân");
                        Notice(a.Name + " đã vào sứ quân");
                    }
                    else Notice("Đã từ chối " + a.Name);
                    Reply(new ClanReply { Kind = ClanKind.Applications, Applications = new List<ClanApplication>(_applications) });
                    SendMine();
                    break;
                case ClanCommand.Invite: Notice("Đã gửi lời mời tới " + q.Text); break;
                case ClanCommand.AnswerInvite: Notice(q.Accept ? "Sứ quân đã đầy" : "Đã từ chối lời mời"); break;
                case ClanCommand.Members: Reply(new ClanReply { Kind = ClanKind.Members, Members = new List<ClanMember>(_members) }); break;
                case ClanCommand.Kick:
                case ClanCommand.SetRole:
                case ClanCommand.Transfer:
                    ClanMember t = Find(q.CharacterId);
                    if (t == null) break;
                    if (q.Command == ClanCommand.Kick)
                    {
                        if (!ClanRules.CanKick(me, t.Role)) { Notice("Bạn không có quyền làm việc này"); break; }
                        _members.Remove(t);
                        Log(t.Name + " bị trục xuất");
                    }
                    else if (q.Command == ClanCommand.SetRole)
                    {
                        if (!ClanRules.CanSetRole(me)) { Notice("Bạn không có quyền làm việc này"); break; }
                        t.Role = q.Role;
                        Log(t.Name + " được phong " + ClanText.Role(q.Role));
                    }
                    else
                    {
                        if (!ClanRules.CanTransfer(me)) { Notice("Bạn không có quyền làm việc này"); break; }
                        ClanMember self = Find(MyId);
                        if (self != null) self.Role = ClanRole.Strategist;
                        t.Role = ClanRole.Leader;
                        _mine.MyRole = ClanRole.Strategist;
                        Log(Me + " nhường Chủ soái cho " + t.Name);
                    }
                    Reply(new ClanReply { Kind = ClanKind.Members, Members = new List<ClanMember>(_members) });
                    SendMine();
                    break;
                case ClanCommand.Leave:
                    if (!joined || !ClanRules.CanLeave(me)) break;
                    _mine = new ClanMine { Joined = false, RejoinAtMs = (ulong)(_now + 24L * 3_600_000) };
                    Notice("Bạn đã rời sứ quân");
                    SendMine();
                    break;
                case ClanCommand.Disband:
                    if (!ClanRules.CanDisband(me) || ClanRules.CheckDisband(q.Text, _mine) != ClanError.None) break;
                    _mine.DisbandAtMs = (ulong)(_now + 24L * 3_600_000);
                    Log("Chủ soái bấm giải tán");
                    SendMine();
                    break;
                case ClanCommand.CancelDisband:
                    _mine.DisbandAtMs = 0;
                    Log("Chủ soái huỷ giải tán");
                    SendMine();
                    break;
                case ClanCommand.SetNotice:
                    _mine.Notice = q.Text;
                    Notice("Đã đổi cáo thị");
                    SendMine();
                    break;
                case ClanCommand.SetAdmission:
                    _mine.Admission = q.Admission;
                    _mine.MinLevel = q.MinLevel;
                    Notice("Đã lưu cách nhận người");
                    SendMine();
                    break;
                case ClanCommand.Donate:
                    int merit = (int)Math.Min(q.Xu / Math.Max(1, _config.XuPerMerit), (uint)Math.Max(0, _mine.DonatedMeritMax - _mine.DonatedMerit));
                    _mine.Fund += q.Xu;
                    _mine.DonatedMerit += merit;
                    _mine.WeekMerit += (uint)merit;
                    Log(Me + " góp " + ClanText.Money(q.Xu) + " Xu");
                    Notice("Góp quân lương thành công, công trạng +" + merit);
                    SendMine();
                    break;
                case ClanCommand.Upgrade:
                    if (_mine.MaxLevel || _mine.Fund < _mine.UpgradeCost || _mine.Prestige < _mine.PrestigeNext) { Notice("Chưa đủ Thanh thế hay quân lương"); break; }
                    _mine.Fund -= _mine.UpgradeCost;
                    _mine.Level++;
                    _mine.Capacity = Capacity(_mine.Level);
                    _mine.PrestigeNext = _mine.Level < Prestige.Length ? Prestige[_mine.Level] : 0;
                    Log("Sứ quân lên cấp " + _mine.Level);
                    SendMine();
                    break;
                case ClanCommand.Logs: Reply(new ClanReply { Kind = ClanKind.Logs, Logs = new List<ClanLogLine>(_logs) }); break;
                case ClanCommand.Activity: Reply(new ClanReply { Kind = ClanKind.Activity, Goals = new List<ClanGoal>(_goals) }); break;
            }
        }

        void SendList(string search, int page)
        {
            List<ClanListRow> found = _clans.FindAll(c => string.IsNullOrEmpty(search) || c.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0);
            int pages = Math.Max(1, (found.Count + PageRows - 1) / PageRows);
            page = ClanRules.ClampPage(page, pages);
            var list = new ClanListPage { Page = page, Pages = pages };
            list.Rows.AddRange(found.GetRange((page - 1) * PageRows, Math.Min(PageRows, found.Count - (page - 1) * PageRows)));
            Reply(new ClanReply { Kind = ClanKind.List, List = list });
        }
    }
}
