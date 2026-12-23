using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Clan
{
    /// <summary>
    /// Một lệnh c2s 250 Clan: <see cref="Command"/> và các trường của lệnh đó (trường khác bỏ qua). Dựng bằng các hàm tĩnh theo
    /// lệnh; bố cục ở game-server/docs/rules/clan.md#c2s-250-clan-u8-lệnh--trường.
    /// </summary>
    public sealed class ClanRequest
    {
        public ClanCommand Command;
        /// <summary>Chữ của lệnh: từ tìm (List), tên (Create), tên nhân vật (Invite), tên gõ lại (Disband), cáo thị (SetNotice).</summary>
        public string Text = "";
        public int Page;
        public int Flag;
        public uint ClanId;
        public ulong CharacterId;
        public ClanRole Role;
        public bool Accept;
        public ClanAdmission Admission;
        public int MinLevel;
        public uint Xu;
        /// <summary>Mã Binh pháp (Research).</summary>
        public int TacticId;
        /// <summary>Mã mục Quân nhu và số lượng (Buy; client gốc luôn mua 1).</summary>
        public uint SupplyRow;
        public int Quantity;
        /// <summary>Mã châu của lệnh SiegeDeclare (1–12; 0 = huỷ khởi binh).</summary>
        public int Chau;

        public static ClanRequest Mine() => new ClanRequest { Command = ClanCommand.Mine };
        public static ClanRequest List(string search, int page) => new ClanRequest { Command = ClanCommand.List, Text = search ?? "", Page = page };
        public static ClanRequest Create(string name, int flag) => new ClanRequest { Command = ClanCommand.Create, Text = name ?? "", Flag = flag };
        public static ClanRequest Detail(uint clanId) => new ClanRequest { Command = ClanCommand.Detail, ClanId = clanId };
        public static ClanRequest Apply(uint clanId) => new ClanRequest { Command = ClanCommand.Apply, ClanId = clanId };
        public static ClanRequest CancelApply(uint clanId) => new ClanRequest { Command = ClanCommand.CancelApply, ClanId = clanId };
        public static ClanRequest Applications() => new ClanRequest { Command = ClanCommand.Applications };
        public static ClanRequest Approve(ulong id) => new ClanRequest { Command = ClanCommand.Approve, CharacterId = id };
        public static ClanRequest Reject(ulong id) => new ClanRequest { Command = ClanCommand.Reject, CharacterId = id };
        public static ClanRequest Invite(string name) => new ClanRequest { Command = ClanCommand.Invite, Text = name ?? "" };
        public static ClanRequest AnswerInvite(uint clanId, bool accept) => new ClanRequest { Command = ClanCommand.AnswerInvite, ClanId = clanId, Accept = accept };
        public static ClanRequest Members() => new ClanRequest { Command = ClanCommand.Members };
        public static ClanRequest Kick(ulong id) => new ClanRequest { Command = ClanCommand.Kick, CharacterId = id };
        public static ClanRequest SetRole(ulong id, ClanRole role) => new ClanRequest { Command = ClanCommand.SetRole, CharacterId = id, Role = role };
        public static ClanRequest Transfer(ulong id) => new ClanRequest { Command = ClanCommand.Transfer, CharacterId = id };
        public static ClanRequest Leave() => new ClanRequest { Command = ClanCommand.Leave };
        public static ClanRequest Disband(string typedName) => new ClanRequest { Command = ClanCommand.Disband, Text = typedName ?? "" };
        public static ClanRequest CancelDisband() => new ClanRequest { Command = ClanCommand.CancelDisband };
        public static ClanRequest SetNotice(string notice) => new ClanRequest { Command = ClanCommand.SetNotice, Text = notice ?? "" };
        public static ClanRequest SetAdmission(ClanAdmission admission, int minLevel) =>
            new ClanRequest { Command = ClanCommand.SetAdmission, Admission = admission, MinLevel = minLevel };
        public static ClanRequest Donate(uint xu) => new ClanRequest { Command = ClanCommand.Donate, Xu = xu };
        public static ClanRequest Upgrade() => new ClanRequest { Command = ClanCommand.Upgrade };
        public static ClanRequest Logs() => new ClanRequest { Command = ClanCommand.Logs };
        public static ClanRequest Activity() => new ClanRequest { Command = ClanCommand.Activity };
        public static ClanRequest RaidEnter() => new ClanRequest { Command = ClanCommand.RaidEnter };
        public static ClanRequest Tactics() => new ClanRequest { Command = ClanCommand.Tactics };
        public static ClanRequest Research(int tacticId) => new ClanRequest { Command = ClanCommand.Research, TacticId = tacticId };
        public static ClanRequest Supplies() => new ClanRequest { Command = ClanCommand.Supplies };
        public static ClanRequest Buy(uint row, int quantity = 1) => new ClanRequest { Command = ClanCommand.Buy, SupplyRow = row, Quantity = quantity };
        /// <summary>Xin bảng Tranh hùng 12 châu (<c>1f</c>).</summary>
        public static ClanRequest SiegeBoard() => new ClanRequest { Command = ClanCommand.SiegeBoard };
        /// <summary>Khởi binh châu <paramref name="chau"/>, hay đổi sang châu đó khi đã khởi binh châu khác (<c>1e châu</c>).</summary>
        public static ClanRequest SiegeDeclare(int chau) => new ClanRequest { Command = ClanCommand.SiegeDeclare, Chau = chau };
        /// <summary>Huỷ khởi binh (<c>1e 00</c>).</summary>
        public static ClanRequest SiegeCancel() => SiegeDeclare(0);

        /// <summary>Lệnh xin dữ liệu của một thẻ Hậu cần (<c>sqcl.a(I, Z)</c>: <c>1c</c> cho Quân nhu, <c>1a</c> cho thẻ khác).</summary>
        public static ClanRequest ForTab(LogisticsTab tab) => tab == LogisticsTab.Supplies ? Supplies() : Tactics();

        /// <summary>Lệnh xin dữ liệu của một tab (<c>sqi.a(I,Z)</c>).</summary>
        public static ClanRequest ForTab(ClanTab tab) => tab switch
        {
            ClanTab.Members => Members(),
            ClanTab.Applications => Applications(),
            ClanTab.Log => Logs(),
            ClanTab.Activity => Activity(),
            _ => Mine(),
        };
    }

    /// <summary>Một gói s2c 250 Clan đã đọc: <see cref="Kind"/> và đúng một thân theo loại.</summary>
    public sealed class ClanReply
    {
        public ClanKind Kind;
        public ClanMine? Mine;
        public ClanListPage? List;
        public List<ClanApplication>? Applications;
        public List<ClanMember>? Members;
        public List<ClanLogLine>? Logs;
        public List<ClanGoal>? Goals;
        /// <summary>Activity: lượt Tiễu phỉ / Phỉ tướng mỗi tuần còn lại.</summary>
        public ClanRaidTurns? Turns;
        /// <summary>Activity, Raid: lượt đang diễn ra; null khi không có.</summary>
        public ClanRaid? Raid;
        public ClanConfig? Config;
        public ClanInvite? Invite;
        public ClanDetail? Detail;
        /// <summary>Tactics, Research.</summary>
        public List<ClanTactic>? Tactics;
        /// <summary>Supplies, Buy.</summary>
        public ClanSupplies? Supplies;
        /// <summary>OpenLogistics.</summary>
        public LogisticsTab Tab;
        /// <summary>SiegeBoard.</summary>
        public SiegeBoard? Board;
    }

    /// <summary>
    /// Gói Sứ quân: c2s 250 Clan, s2c 250 Clan, s2c 251 ClanTags (giao thức 9, Hậu cần từ giao thức 10; game-server/docs/rules/clan.md). Mỗi chiều có cả hàm
    /// đọc lẫn ghi: client ghi lệnh, đọc trả lời; chiều ngược lại cho test vector và cho server giả của chế độ Offline
    /// (<c>Games.Dev.MockClanServer</c>). Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class ClanMessages
    {
        public static byte[] Write(ClanRequest q)
        {
            if (q == null) throw new ArgumentNullException(nameof(q));
            PacketWriter w = new PacketWriter().U8((int)q.Command);
            switch (q.Command)
            {
                case ClanCommand.List: w.Str(q.Text).U16(q.Page); break;
                case ClanCommand.Create: w.Str(q.Text).U8(q.Flag); break;
                case ClanCommand.Detail:
                case ClanCommand.Apply:
                case ClanCommand.CancelApply: w.U32(q.ClanId); break;
                case ClanCommand.Approve:
                case ClanCommand.Reject:
                case ClanCommand.Kick:
                case ClanCommand.Transfer: w.U64(q.CharacterId); break;
                case ClanCommand.Invite:
                case ClanCommand.Disband:
                case ClanCommand.SetNotice: w.Str(q.Text); break;
                case ClanCommand.AnswerInvite: w.U32(q.ClanId).U8(q.Accept ? 1 : 0); break;
                case ClanCommand.SetRole: w.U64(q.CharacterId).U8((int)q.Role); break;
                case ClanCommand.SetAdmission: w.U8((int)q.Admission).U16(q.MinLevel); break;
                case ClanCommand.Donate: w.U32(q.Xu); break;
                case ClanCommand.Research: w.U8(q.TacticId); break;
                case ClanCommand.Buy: w.U32(q.SupplyRow).U8(q.Quantity); break;
                case ClanCommand.SiegeDeclare: w.U8(q.Chau); break;
            }
            return w.ToArray();
        }

        public static ClanRequest ReadRequest(byte[] payload)
        {
            var r = new PacketReader(payload);
            var q = new ClanRequest { Command = (ClanCommand)r.U8() };
            switch (q.Command)
            {
                case ClanCommand.List: q.Text = r.Str(); q.Page = r.U16(); break;
                case ClanCommand.Create: q.Text = r.Str(); q.Flag = r.U8(); break;
                case ClanCommand.Detail:
                case ClanCommand.Apply:
                case ClanCommand.CancelApply: q.ClanId = r.U32(); break;
                case ClanCommand.Approve:
                case ClanCommand.Reject:
                case ClanCommand.Kick:
                case ClanCommand.Transfer: q.CharacterId = r.U64(); break;
                case ClanCommand.Invite:
                case ClanCommand.Disband:
                case ClanCommand.SetNotice: q.Text = r.Str(); break;
                case ClanCommand.AnswerInvite: q.ClanId = r.U32(); q.Accept = r.U8() != 0; break;
                case ClanCommand.SetRole: q.CharacterId = r.U64(); q.Role = (ClanRole)r.U8(); break;
                case ClanCommand.SetAdmission: q.Admission = (ClanAdmission)r.U8(); q.MinLevel = r.U16(); break;
                case ClanCommand.Donate: q.Xu = r.U32(); break;
                case ClanCommand.Research: q.TacticId = r.U8(); break;
                case ClanCommand.Buy: q.SupplyRow = r.U32(); q.Quantity = r.U8(); break;
                case ClanCommand.SiegeDeclare: q.Chau = r.U8(); break;
            }
            r.End();
            return q;
        }

        /// <summary>Đọc s2c 250 Clan; loại lạ là lỗi bố cục (handler của router bắt).</summary>
        public static ClanReply Read(byte[] payload)
        {
            var r = new PacketReader(payload);
            var reply = new ClanReply { Kind = (ClanKind)r.U8() };
            switch (reply.Kind)
            {
                case ClanKind.Mine: reply.Mine = ReadMine(r); break;
                case ClanKind.List: reply.List = ReadList(r); break;
                case ClanKind.Detail: reply.Detail = ClanInfoMessages.ReadDetail(r); break;
                case ClanKind.Applications:
                    reply.Applications = new List<ClanApplication>();
                    for (int i = r.U8(); i > 0; i--)
                        reply.Applications.Add(new ClanApplication { CharacterId = r.U64(), Name = r.Str(), Level = r.U16(), AppliedAtMs = r.U64() });
                    break;
                case ClanKind.Members:
                    reply.Members = new List<ClanMember>();
                    for (int i = r.U8(); i > 0; i--)
                        reply.Members.Add(new ClanMember
                        {
                            CharacterId = r.U64(), Name = r.Str(), Level = r.U16(), Role = (ClanRole)r.U8(), WeekMerit = r.U32(), TotalMerit = r.U64(),
                            Online = r.U8() != 0, JoinedAtMs = r.U64(),
                        });
                    break;
                case ClanKind.Logs:
                    reply.Logs = new List<ClanLogLine>();
                    for (int i = r.U8(); i > 0; i--) reply.Logs.Add(new ClanLogLine { AtMs = r.U64(), Text = r.Str() });
                    break;
                case ClanKind.Activity:
                    reply.Goals = new List<ClanGoal>();
                    for (int i = r.U8(); i > 0; i--)
                        reply.Goals.Add(new ClanGoal { Kind = (ClanGoalKind)r.U8(), Progress = r.U64(), Target = r.U64(), Mine = r.U64() });
                    reply.Turns = new ClanRaidTurns { Left = r.U8(), Total = r.U8(), WarlordLeft = r.U8(), WarlordTotal = r.U8() };
                    reply.Raid = ReadRaid(r);
                    break;
                case ClanKind.Raid:
                    reply.Raid = ReadRaid(r);
                    break;
                case ClanKind.Config:
                    reply.Config = new ClanConfig
                    {
                        Flags = r.U8(), CreateCost = r.U32(), CreateLevel = r.U16(), DonateMin = r.U32(), XuPerMerit = r.U32(), DonateMeritMax = r.U8(),
                        NameMin = r.U8(), NameMax = r.U8(), NoticeMax = r.U16(), MinLevelLow = r.U16(), MinLevelHigh = r.U16(),
                    };
                    reply.Config.CampMap = r.U16();
                    reply.Config.FixedMaps = new List<int>();
                    for (int i = r.U8(); i > 0; i--) reply.Config.FixedMaps.Add(r.U16());
                    break;
                case ClanKind.Tactics:
                case ClanKind.Research:
                    reply.Tactics = ReadTactics(r);
                    break;
                case ClanKind.Supplies:
                case ClanKind.Buy:
                    reply.Supplies = new ClanSupplies { Merit = r.U64() };
                    for (int i = r.U8(); i > 0; i--)
                        reply.Supplies.Rows.Add(new ClanSupply
                        {
                            Row = r.U32(), Item = r.U32(), Price = r.U32(), Bought = r.U8(), Week = r.U8(), Need = r.U8(), Open = r.U8() != 0,
                        });
                    reply.Supplies.StayDays = r.U8();
                    break;
                case ClanKind.OpenLogistics:
                    reply.Tab = r.U8() == (int)LogisticsTab.Supplies ? LogisticsTab.Supplies : LogisticsTab.Tactics;
                    break;
                case ClanKind.SiegeBoard:
                    reply.Board = ReadBoard(r);
                    break;
                case ClanKind.Invite:
                    reply.Invite = new ClanInvite
                    {
                        ClanId = r.U32(), Name = r.Str(), Flag = r.U8(), Level = r.U8(), Members = r.U8(), Capacity = r.U8(), Inviter = r.Str(), Seconds = r.U16(),
                    };
                    break;
                default:
                    throw new InvalidOperationException($"Gói Clan loại lạ {(int)reply.Kind}");
            }
            r.End();
            return reply;
        }

        public static byte[] Write(ClanReply reply)
        {
            if (reply == null) throw new ArgumentNullException(nameof(reply));
            PacketWriter w = new PacketWriter().U8((int)reply.Kind);
            switch (reply.Kind)
            {
                case ClanKind.Mine: WriteMine(w, reply.Mine ?? new ClanMine()); break;
                case ClanKind.List: WriteList(w, reply.List ?? new ClanListPage()); break;
                case ClanKind.Detail: ClanInfoMessages.WriteDetail(w, reply.Detail ?? new ClanDetail()); break;
                case ClanKind.Applications:
                    w.U8(Count(reply.Applications));
                    foreach (ClanApplication a in reply.Applications ?? new List<ClanApplication>()) w.U64(a.CharacterId).Str(a.Name).U16(a.Level).U64(a.AppliedAtMs);
                    break;
                case ClanKind.Members:
                    w.U8(Count(reply.Members));
                    foreach (ClanMember m in reply.Members ?? new List<ClanMember>())
                        w.U64(m.CharacterId).Str(m.Name).U16(m.Level).U8((int)m.Role).U32(m.WeekMerit).U64(m.TotalMerit).U8(m.Online ? 1 : 0).U64(m.JoinedAtMs);
                    break;
                case ClanKind.Logs:
                    w.U8(Count(reply.Logs));
                    foreach (ClanLogLine l in reply.Logs ?? new List<ClanLogLine>()) w.U64(l.AtMs).Str(l.Text);
                    break;
                case ClanKind.Activity:
                    w.U8(Count(reply.Goals));
                    foreach (ClanGoal g in reply.Goals ?? new List<ClanGoal>()) w.U8((int)g.Kind).U64(g.Progress).U64(g.Target).U64(g.Mine);
                    ClanRaidTurns t = reply.Turns ?? new ClanRaidTurns();
                    w.U8(t.Left).U8(t.Total).U8(t.WarlordLeft).U8(t.WarlordTotal);
                    WriteRaid(w, reply.Raid);
                    break;
                case ClanKind.Raid:
                    WriteRaid(w, reply.Raid);
                    break;
                case ClanKind.Config:
                    ClanConfig c = reply.Config ?? new ClanConfig();
                    w.U8(c.Flags).U32(c.CreateCost).U16(c.CreateLevel).U32(c.DonateMin).U32(c.XuPerMerit).U8(c.DonateMeritMax).U8(c.NameMin).U8(c.NameMax)
                        .U16(c.NoticeMax).U16(c.MinLevelLow).U16(c.MinLevelHigh).U16(c.CampMap).U8(c.FixedMaps.Count);
                    foreach (int m in c.FixedMaps) w.U16(m);
                    break;
                case ClanKind.Tactics:
                case ClanKind.Research:
                    WriteTactics(w, reply.Tactics ?? new List<ClanTactic>());
                    break;
                case ClanKind.Supplies:
                case ClanKind.Buy:
                    ClanSupplies s = reply.Supplies ?? new ClanSupplies();
                    w.U64(s.Merit).U8(s.Rows.Count);
                    foreach (ClanSupply x in s.Rows) w.U32(x.Row).U32(x.Item).U32(x.Price).U8(x.Bought).U8(x.Week).U8(x.Need).U8(x.Open ? 1 : 0);
                    w.U8(s.StayDays);
                    break;
                case ClanKind.OpenLogistics:
                    w.U8((int)reply.Tab);
                    break;
                case ClanKind.SiegeBoard:
                    WriteBoard(w, reply.Board ?? new SiegeBoard());
                    break;
                case ClanKind.Invite:
                    ClanInvite v = reply.Invite ?? new ClanInvite();
                    w.U32(v.ClanId).Str(v.Name).U8(v.Flag).U8(v.Level).U8(v.Members).U8(v.Capacity).Str(v.Inviter).U16(v.Seconds);
                    break;
            }
            return w.ToArray();
        }

        static int Count<T>(List<T>? list) => list?.Count ?? 0;

        /// <summary>
        /// Lượt đang diễn ra (<c>sqz</c>): <c>u8 có</c>; có thì <c>u8 loại, u8 ải, u32 còn, u32 tổng, u64 hết lúc (ms), u8 mình đã đánh,
        /// u8 tối đa, u8 số ải, str người khởi binh</c>. Game gốc không có <c>số ải</c> (game-server/docs/rules/clan.md#tiễu-phỉ).
        /// </summary>
        static ClanRaid? ReadRaid(PacketReader r)
        {
            if (r.U8() == 0) return null;
            return new ClanRaid
            {
                Kind = (ClanRaidKind)r.U8(), Stage = r.U8(), Left = r.U32(), Total = r.U32(), EndsAtMs = r.U64(), Fought = r.U8(), Max = r.U8(),
                Stages = r.U8(), Starter = r.Str(),
            };
        }

        static void WriteRaid(PacketWriter w, ClanRaid? x)
        {
            if (x == null)
            {
                w.U8(0);
                return;
            }
            w.U8(1).U8((int)x.Kind).U8(x.Stage).U32(x.Left).U32(x.Total).U64(x.EndsAtMs).U8(x.Fought).U8(x.Max).U8(x.Stages).Str(x.Starter);
        }

        /// <summary>
        /// Thẻ Binh pháp: <c>u8 n, n × {u8 mã, u8 cấp, u8 tối đa, u8 cấp sứ quân cần, u64 giá, u8 có tác dụng}</c>, rồi chữ
        /// <c>u8 m, m × {u8 mã, str tên, str mô tả, u8 k, k × str hiệu ứng}</c>; hai phần ghép theo mã, mục chỉ có chữ thì cấp 0.
        /// </summary>
        static List<ClanTactic> ReadTactics(PacketReader r)
        {
            var list = new List<ClanTactic>();
            for (int i = r.U8(); i > 0; i--)
                list.Add(new ClanTactic { Id = r.U8(), Level = r.U8(), Max = r.U8(), Need = r.U8(), Cost = r.U64(), Active = r.U8() != 0 });
            for (int i = r.U8(); i > 0; i--)
            {
                int id = r.U8();
                ClanTactic? t = list.Find(x => x.Id == id);
                if (t == null) list.Add(t = new ClanTactic { Id = id });
                t.Name = r.Str();
                t.Description = r.Str();
                for (int k = r.U8(); k > 0; k--) t.Effects.Add(r.Str());
            }
            return list;
        }

        static void WriteTactics(PacketWriter w, List<ClanTactic> list)
        {
            w.U8(list.Count);
            foreach (ClanTactic t in list) w.U8(t.Id).U8(t.Level).U8(t.Max).U8(t.Need).U64(t.Cost).U8(t.Active ? 1 : 0);
            w.U8(list.Count);
            foreach (ClanTactic t in list)
            {
                w.U8(t.Id).Str(t.Name).Str(t.Description).U8(t.Effects.Count);
                foreach (string e in t.Effects) w.Str(e);
            }
        }

        /// <summary>
        /// Bảng 12 châu (loại 31): <c>u8 giai đoạn, u64 bắt đầu, u64 kết thúc, u8 n, n × {u8 mã, str tên, u16 cấp map, u16 bản đồ,
        /// u32 mã chủ châu, str tên chủ châu, u8 cờ chủ châu, u8 số khởi binh, u32 điểm cao nhất, u8 % Xu khóa, u8 % đá rơi, u8 + lượt
        /// Tiễu phỉ, u8 + lượt Phỉ tướng}, u8 châu của mình, u32 điểm sứ quân, u32 điểm của mình, u8 có sứ quân, u8 Chủ soái, u32 thuế
        /// Xu, u32 thuế Xu mỗi cấp, u32 thuế Thanh thế, u8 m, m × {u32 vật phẩm, u16 số lượng, str tên}, u8 số ngày, u16 điểm Lính,
        /// u16 điểm Tướng</c> (game-server <c>packets/clan.rs</c> <c>board_body</c>).
        /// </summary>
        static SiegeBoard ReadBoard(PacketReader r)
        {
            var b = new SiegeBoard { Phase = (SiegePhase)r.U8(), StartAtMs = r.U64(), EndAtMs = r.U64() };
            for (int i = r.U8(); i > 0; i--)
                b.Rows.Add(new SiegeChau
                {
                    Id = r.U8(), Name = r.Str(), Level = r.U16(), Map = r.U16(), Holder = r.U32(), HolderName = r.Str(), HolderFlag = r.U8(), Declared = r.U8(),
                    Best = r.U32(), XuKhoaPercent = r.U8(), StonePercent = r.U8(), RaidTurns = r.U8(), WarlordTurns = r.U8(),
                });
            b.Mine = r.U8();
            b.ClanPoints = r.U32();
            b.MyPoints = r.U32();
            b.InClan = r.U8() != 0;
            b.Leader = r.U8() != 0;
            b.TaxXu = r.U32();
            b.TaxXuPerLevel = r.U32();
            b.TaxPrestige = r.U32();
            for (int i = r.U8(); i > 0; i--) b.LeaderGifts.Add(new SiegeGift { Item = r.U32(), Quantity = r.U16(), Name = r.Str() });
            b.StayDays = r.U8();
            b.SoldierPoints = r.U16();
            b.GeneralPoints = r.U16();
            return b;
        }

        static void WriteBoard(PacketWriter w, SiegeBoard b)
        {
            w.U8((int)b.Phase).U64(b.StartAtMs).U64(b.EndAtMs).U8(b.Rows.Count);
            foreach (SiegeChau c in b.Rows)
                w.U8(c.Id).Str(c.Name).U16(c.Level).U16(c.Map).U32(c.Holder).Str(c.HolderName).U8(c.HolderFlag).U8(c.Declared).U32(c.Best).U8(c.XuKhoaPercent)
                    .U8(c.StonePercent).U8(c.RaidTurns).U8(c.WarlordTurns);
            w.U8(b.Mine).U32(b.ClanPoints).U32(b.MyPoints).U8(b.InClan ? 1 : 0).U8(b.Leader ? 1 : 0).U32(b.TaxXu).U32(b.TaxXuPerLevel).U32(b.TaxPrestige)
                .U8(b.LeaderGifts.Count);
            foreach (SiegeGift g in b.LeaderGifts) w.U32(g.Item).U16(g.Quantity).Str(g.Name);
            w.U8(b.StayDays).U16(b.SoldierPoints).U16(b.GeneralPoints);
        }

        static ClanMine ReadMine(PacketReader r)
        {
            var m = new ClanMine { Joined = r.U8() != 0 };
            if (!m.Joined)
            {
                m.RejoinAtMs = r.U64();
                for (int i = r.U8(); i > 0; i--) m.Applied.Add(r.U32());
                return m;
            }
            m.Id = r.U32();
            m.Name = r.Str();
            m.Flag = r.U8();
            m.Level = r.U8();
            m.Prestige = r.U64();
            m.PrestigeNext = r.U64();
            m.Fund = r.U64();
            m.UpgradeCost = r.U64();
            m.Members = r.U8();
            m.Capacity = r.U8();
            m.Upkeep = r.U32();
            m.UnpaidWeeks = r.U8();
            m.DisbandAtMs = r.U64();
            m.Notice = r.Str();
            m.Admission = (ClanAdmission)r.U8();
            m.MinLevel = r.U16();
            m.LeaderId = r.U64();
            m.LeaderName = r.Str();
            m.MyRole = (ClanRole)r.U8();
            m.JoinedAtMs = r.U64();
            m.WeekMerit = r.U32();
            m.TotalMerit = r.U64();
            m.DonatedMerit = r.U8();
            m.DonatedMeritMax = r.U8();
            m.PendingApplications = r.U16();
            return m;
        }

        static void WriteMine(PacketWriter w, ClanMine m)
        {
            w.U8(m.Joined ? 1 : 0);
            if (!m.Joined)
            {
                w.U64(m.RejoinAtMs).U8(m.Applied.Count);
                foreach (uint id in m.Applied) w.U32(id);
                return;
            }
            w.U32(m.Id).Str(m.Name).U8(m.Flag).U8(m.Level).U64(m.Prestige).U64(m.PrestigeNext).U64(m.Fund).U64(m.UpgradeCost).U8(m.Members).U8(m.Capacity)
                .U32(m.Upkeep).U8(m.UnpaidWeeks).U64(m.DisbandAtMs).Str(m.Notice).U8((int)m.Admission).U16(m.MinLevel).U64(m.LeaderId).Str(m.LeaderName)
                .U8((int)m.MyRole).U64(m.JoinedAtMs).U32(m.WeekMerit).U64(m.TotalMerit).U8(m.DonatedMerit).U8(m.DonatedMeritMax).U16(m.PendingApplications);
        }

        static ClanListPage ReadList(PacketReader r)
        {
            var p = new ClanListPage { Page = r.U16(), Pages = r.U16() };
            for (int i = r.U8(); i > 0; i--)
                p.Rows.Add(new ClanListRow
                {
                    Id = r.U32(), Name = r.Str(), Flag = r.U8(), Level = r.U8(), Members = r.U8(), Capacity = r.U8(), Admission = (ClanAdmission)r.U8(),
                    MinLevel = r.U16(), Leader = r.Str(), Applied = r.U8() != 0,
                });
            return p;
        }

        static void WriteList(PacketWriter w, ClanListPage p)
        {
            w.U16(p.Page).U16(p.Pages).U8(p.Rows.Count);
            foreach (ClanListRow c in p.Rows)
                w.U32(c.Id).Str(c.Name).U8(c.Flag).U8(c.Level).U8(c.Members).U8(c.Capacity).U8((int)c.Admission).U16(c.MinLevel).Str(c.Leader).U8(c.Applied ? 1 : 0);
        }

        /// <summary>ClanTags (S2C 251): <c>u16 n, n × {u64 mã nhân vật, u32 mã sứ quân, str tên, u8 cờ, u8 chức, u8 danh}</c> (danh = 1: Uy danh
        /// đang có tác dụng, giao thức 12).</summary>
        public static List<ClanTagEntry> Tags(byte[] payload)
        {
            var r = new PacketReader(payload);
            var list = new List<ClanTagEntry>();
            for (int i = r.U16(); i > 0; i--)
                list.Add(new ClanTagEntry { CharacterId = r.U64(), ClanId = r.U32(), Name = r.Str(), Flag = r.U8(), Role = (ClanRole)r.U8(), Honor = r.U8() != 0 });
            r.End();
            return list;
        }

        public static byte[] Tags(IReadOnlyList<ClanTagEntry> tags)
        {
            PacketWriter w = new PacketWriter().U16(tags.Count);
            foreach (ClanTagEntry t in tags) w.U64(t.CharacterId).U32(t.ClanId).Str(t.Name).U8(t.Flag).U8((int)t.Role).U8(t.Honor ? 1 : 0);
            return w.ToArray();
        }
    }
}
