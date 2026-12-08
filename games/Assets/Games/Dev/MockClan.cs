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
        readonly List<ClanTactic> _tactics = new List<ClanTactic>();
        readonly ClanSupplies _supplies = new ClanSupplies();
        readonly long _now;
        ClanMine _mine;
        /// <summary>Lượt tuần như sqg của DP1 trước khi khởi binh (Tiễu phỉ 2 / 2, Phỉ tướng 1 / 1).</summary>
        readonly ClanRaidTurns _turns = new ClanRaidTurns { Left = 2, Total = 2, WarlordLeft = 1, WarlordTotal = 1 };
        ClanRaid _raid;
        /// <summary>Bảng 12 châu giả; <see cref="SiegeBoard.InClan"/>, <see cref="SiegeBoard.Leader"/> lấy theo Mine lúc trả.</summary>
        readonly SiegeBoard _board;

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
            _board = SampleBoard(_now);
        }

        /// <summary>
        /// 12 châu như bảng <c>sqc.b/c/d(i)</c> của game gốc (docs/app/events/22-su-quan.md#12-châu); Bạch Nham do SuQuanB giữ, Tiên Cốc do
        /// SuQuanA giữ, Phong Nguyên và Huyền Hồ mỗi châu có một sứ quân khác khởi binh (như gói mẫu guild.jsonl:327). Giờ Công thành là
        /// Chủ nhật 19:00–21:00 (giờ Việt Nam) của tuần có <paramref name="now"/>.
        /// </summary>
        static SiegeBoard SampleBoard(long now)
        {
            var vn = TimeSpan.FromHours(7);
            DateTimeOffset today = DateTimeOffset.FromUnixTimeMilliseconds(now).ToOffset(vn);
            int toSunday = ((int)DayOfWeek.Sunday - (int)today.DayOfWeek + 7) % 7;
            var start = new DateTimeOffset(today.Year, today.Month, today.Day, 19, 0, 0, vn).AddDays(toSunday);
            var b = new SiegeBoard
            {
                StartAtMs = (ulong)start.ToUnixTimeMilliseconds(), EndAtMs = (ulong)start.AddHours(2).ToUnixTimeMilliseconds(),
            };
            b.LeaderGifts.Add(new SiegeGift { Item = 10_402, Quantity = 1, Name = "Trứng Phượng Hoàng" });
            (string name, int xu, int stone, int raid, int warlord)[] rows =
            {
                ("Hồng Giang", 4, 0, 0, 0), ("Cửu Phong", 0, 0, 1, 0), ("Lạc Cốc", 4, 0, 0, 0), ("Bạch Nham", 0, 25, 0, 0), ("Phong Nguyên", 6, 0, 0, 0),
                ("Tiên Cốc", 0, 30, 0, 0), ("Tam Khê", 0, 0, 1, 0), ("Huyền Hồ", 0, 30, 0, 0), ("Nguyệt Đàm", 8, 0, 0, 0), ("Tân Trạch", 8, 0, 0, 0),
                ("Lam Lĩnh", 0, 0, 1, 1), ("Cổ Phong", 0, 35, 0, 0),
            };
            for (int i = 0; i < rows.Length; i++)
                b.Rows.Add(new SiegeChau
                {
                    Id = i + 1, Name = rows[i].name, Level = 20 + 10 * i, Map = 4 + i, XuKhoaPercent = rows[i].xu, StonePercent = rows[i].stone,
                    RaidTurns = rows[i].raid, WarlordTurns = rows[i].warlord,
                });
            b.Rows[3].Holder = 1002;
            b.Rows[3].HolderName = "SuQuanB";
            b.Rows[3].HolderFlag = 1;
            b.Rows[5].Holder = 1001;
            b.Rows[5].HolderName = "SuQuanA";
            b.Rows[4].Declared = 1;
            b.Rows[7].Declared = 1;
            b.Rows[7].Best = 42;
            return b;
        }

        /// <summary>
        /// Đã vào SuQuanA với chức <paramref name="role"/>; sứ quân đã khởi binh châu <paramref name="declared"/> (0 = chưa);
        /// <paramref name="phase"/>: giai đoạn của tuần (đang / đã Công thành thì có điểm giả).
        /// </summary>
        public static MockClanServer Siege(ClanRole role, int declared, SiegePhase phase = SiegePhase.Declare)
        {
            MockClanServer s = Joined(role);
            s._board.Phase = phase;
            if (declared != 0) s.Declare(declared);
            if (phase >= SiegePhase.Running && declared != 0)
            {
                s._board.ClanPoints = 37;
                s._board.MyPoints = 9;
                SiegeChau mine = s._board.Find(declared);
                if (mine != null) mine.Best = 42;
            }
            return s;
        }

        /// <summary>Khởi binh châu <paramref name="chau"/> (0 = huỷ): bỏ lượt khởi binh cũ, cộng vào châu mới.</summary>
        void Declare(int chau)
        {
            SiegeChau old = _board.Find(_board.Mine);
            if (old != null) old.Declared = Math.Max(0, old.Declared - 1);
            _board.Mine = chau;
            SiegeChau now = _board.Find(chau);
            if (now != null) now.Declared++;
        }

        void SendBoard()
        {
            _board.InClan = _mine.Joined;
            _board.Leader = _mine.Joined && _mine.MyRole == ClanRole.Leader;
            if (!_mine.Joined) _board.Mine = 0;
            Reply(new ClanReply { Kind = ClanKind.SiegeBoard, Board = _board });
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

        /// <summary>
        /// Đã vào sứ quân cấp 5 như gói thật của Doanh Trại (<c>captures/arena-2026-12-04/doanh.jsonl</c> dòng 164–172: Quân lương 16.011,
        /// Quân công 216, Luyện binh cấp 1, Trận pháp cấp 2); <paramref name="unpaid"/>: sứ quân thiếu lương, binh pháp đã học tạm ngưng.
        /// </summary>
        public static MockClanServer Camp(ClanRole role, bool unpaid = false)
        {
            MockClanServer s = Joined(role);
            s._mine.Level = 5;
            s._mine.Capacity = Capacity(5);
            s._mine.Fund = 16011;
            s._mine.UnpaidWeeks = unpaid ? 1 : 0;
            (int id, string name, string desc, int need, int level, string[] effects)[] rows =
            {
                (1, "Luyện binh", "Tăng EXP nhận được khi đánh quái cho mọi thành viên.", 2, 1, Levels("+{0}% EXP đánh quái", 2)),
                (2, "Trận pháp", "Tăng sát thương và sinh lực khi đánh Tiễu phỉ, Phỉ tướng.", 3, 2, Levels("+{0}% sát thương, +{0}% sinh lực", 2)),
                (3, "Tiếp tế", "Thêm lượt Tiễu phỉ mỗi tuần khi đạt cấp tối đa.", 4, 0,
                    new[] { "Chưa có tác dụng", "Chưa có tác dụng", "Chưa có tác dụng", "Chưa có tác dụng", "+1 lượt Tiễu phỉ mỗi tuần" }),
                (4, "Lương thảo", "Tăng Xu khóa nhặt được trên bản đồ cho mọi thành viên.", 5, 0, Levels("+{0}% Xu khóa nhặt trên bản đồ", 1)),
                (5, "Hiệu triệu", "Tăng quân công thưởng Phỉ tướng; cấp tối đa thêm một lượt Phỉ tướng mỗi tuần.", 6, 0, Levels("+{0}% quân công Phỉ tướng", 10)),
                (6, "Hậu cần", "Tăng quân công và Xu khóa thưởng cuối lượt Tiễu phỉ.", 7, 0, Levels("+{0}% quân công và Xu khóa thưởng cuối Tiễu phỉ", 2)),
                (7, "Uy danh", "Dấu hiệu uy danh của sứ quân (cờ hiệu viền vàng, danh hiệu Danh tướng cho Chủ soái).", 10, 0,
                    new[] { "Chưa có tác dụng, phần hình sắp có" }),
            };
            foreach ((int id, string name, string desc, int need, int level, string[] effects) in rows)
            {
                var t = new ClanTactic { Id = id, Name = name, Description = desc, Need = need, Level = level, Max = effects.Length, Active = level > 0 && !unpaid };
                t.Effects.AddRange(effects);
                t.Cost = TacticCost(t);
                s._tactics.Add(t);
            }
            s._supplies.Merit = 216;
            // Mã vật phẩm của server (Trứng Gà, Trứng Linh Điểu: 10000 + mã game).
            (uint item, uint price, int week, int need)[] goods =
            {
                (10003, 7, 7, 1), (21, 35, 10, 1), (10004, 29, 3, 2), (16, 110, 3, 3), (5, 77, 1, 5), (6, 230, 1, 8), (12, 550, 1, 9),
            };
            for (int i = 0; i < goods.Length; i++)
                s._supplies.Rows.Add(new ClanSupply
                {
                    Row = (uint)(i + 1), Item = goods[i].item, Price = goods[i].price, Week = goods[i].week, Need = goods[i].need, Open = s._mine.Level >= goods[i].need,
                });
            return s;
        }

        /// <summary>
        /// Sứ quân cấp 5 đang đánh Tiễu phỉ như gói 103 của DP1 (docs/app/events/23-danh-phi.md: ải 1 còn 19 / 20, mình đã đánh 1 / 12, người
        /// khởi binh là Chủ soái); <paramref name="lair"/>: đã tới sào huyệt (Thủ lĩnh 1 / 1, mình đánh 9 / 12).
        /// </summary>
        public static MockClanServer Raiding(ClanRole role, bool lair = false)
        {
            MockClanServer s = Camp(role);
            s._turns.Left = 1;
            s._raid = new ClanRaid
            {
                Kind = ClanRaidKind.Bandits, Stage = lair ? 4 : 1, Left = lair ? 1u : 19u, Total = lair ? 1u : 20u, EndsAtMs = (ulong)(s._now + 47L * 60_000 + 30_000),
                Fought = lair ? 9 : 1, Max = 12, Stages = 3, Starter = role == ClanRole.Leader ? Me : "NguoiChoiA",
            };
            return s;
        }

        /// <summary>Lượt Phỉ tướng như server gửi (game-server/docs/rules/clan.md): ải 1, số ải 0, quái còn / của ải là khí lực còn / tổng
        /// của Phỉ tướng (số giữ chỗ 37 / 50), mình đã đánh 2 / 5.</summary>
        public static MockClanServer Warlord(ClanRole role)
        {
            MockClanServer s = Camp(role);
            s._turns.WarlordLeft = 0;
            s._raid = new ClanRaid
            {
                Kind = ClanRaidKind.Warlord, Stage = 1, Left = 37, Total = 50, EndsAtMs = (ulong)(s._now + 47L * 60_000 + 30_000),
                Fought = 2, Max = 5, Stages = 0, Starter = "NguoiChoiA",
            };
            return s;
        }

        static string[] Levels(string format, int step)
        {
            var list = new string[5];
            for (int k = 0; k < 5; k++) list[k] = string.Format(format, step * (k + 1));
            return list;
        }

        /// <summary>Giá lên cấp kế như <c>[[clan_camp.tactic]] costs</c> của server: 50.000 × 2^cấp, Uy danh 500.000; 0 khi đã tối đa.</summary>
        static ulong TacticCost(ClanTactic t) => t.Level >= t.Max ? 0 : t.Id == 7 ? 500000UL : 50000UL << t.Level;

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
                case ClanCommand.Detail: SendDetail(q.ClanId); break;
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
                case ClanCommand.Activity: Reply(new ClanReply { Kind = ClanKind.Activity, Goals = new List<ClanGoal>(_goals), Turns = _turns, Raid = _raid }); break;
                case ClanCommand.RaidEnter: Notice("Hãy vào ải qua doanh trại."); break;
                case ClanCommand.Tactics: Reply(new ClanReply { Kind = ClanKind.Tactics, Tactics = new List<ClanTactic>(_tactics) }); break;
                case ClanCommand.Research:
                    ClanTactic tactic = _tactics.Find(x => x.Id == q.TacticId);
                    if (tactic == null) break;
                    if (!ClanCamp.ShowsResearch(me)) { Notice("Bạn không có quyền làm việc này"); break; }
                    if (!ClanCamp.CanResearch(tactic, _mine.Level)) { Notice("Mở ở sứ quân cấp " + tactic.Need); break; }
                    if (_mine.Fund < tactic.Cost) { Notice("Cần " + ClanText.Money(tactic.Cost) + " Xu quân lương"); break; }
                    _mine.Fund -= tactic.Cost;
                    tactic.Level++;
                    tactic.Active = _mine.UnpaidWeeks == 0;
                    tactic.Cost = TacticCost(tactic);
                    Log(Me + " nghiên cứu " + tactic.Name + " lên cấp " + tactic.Level);
                    Notice("Đã nghiên cứu " + tactic.Name + " cấp " + tactic.Level);
                    SendMine();
                    Reply(new ClanReply { Kind = ClanKind.Research, Tactics = new List<ClanTactic>(_tactics) });
                    break;
                case ClanCommand.Supplies: Reply(new ClanReply { Kind = ClanKind.Supplies, Supplies = _supplies }); break;
                case ClanCommand.Buy:
                    ClanSupply good = _supplies.Rows.Find(x => x.Row == q.SupplyRow);
                    if (good == null || ClanCamp.Status(good, _supplies.Merit) != SupplyStatus.Ready) break;
                    _supplies.Merit -= good.Price;
                    good.Bought++;
                    Notice("Đã mua 1 món, tiêu " + good.Price + " quân công");
                    Reply(new ClanReply { Kind = ClanKind.Buy, Supplies = _supplies });
                    break;
                case ClanCommand.SiegeBoard: SendBoard(); break;
                case ClanCommand.SiegeDeclare:
                    if (!joined) { Notice("Gia nhập một sứ quân để tranh châu"); break; }
                    if (me != ClanRole.Leader) { Notice("Chỉ Chủ soái mới khởi binh được"); break; }
                    if (_board.Phase != SiegePhase.Declare) { Notice("Chỉ khởi binh được từ thứ Hai đến thứ Bảy"); break; }
                    SiegeChau target = _board.Find(q.Chau);
                    if (q.Chau != 0 && target == null) break;
                    Declare(q.Chau);
                    Notice(target == null ? "Đã huỷ khởi binh" : "Đã khởi binh châu " + target.Name);
                    SendMine();
                    SendBoard();
                    break;
            }
        }

        /// <summary>Chi tiết một sứ quân của danh sách giả: hạng theo thứ tự danh sách, Thanh thế giả theo cấp, cáo thị ở sứ quân thứ 3.</summary>
        void SendDetail(uint id)
        {
            int i = _clans.FindIndex(c => c.Id == id);
            if (i < 0)
            {
                Notice("Không tìm thấy sứ quân này");
                return;
            }
            ClanListRow c = _clans[i];
            Reply(new ClanReply
            {
                Kind = ClanKind.Detail,
                Detail = new ClanDetail
                {
                    Id = c.Id, Name = c.Name, Flag = c.Flag, Level = c.Level, Prestige = Prestige[Math.Min(c.Level, Prestige.Length - 1)] + 2062UL * (ulong)(i + 1),
                    Members = c.Members, Capacity = c.Capacity, Admission = c.Admission, MinLevel = c.MinLevel, Leader = c.Leader,
                    Notice = i == 2 ? "Tối nay 21:00 đánh Phỉ tướng, ae vào đủ nhé." : "", Applied = _mine.Applied.Contains(c.Id), Rank = i + 1,
                },
            });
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
