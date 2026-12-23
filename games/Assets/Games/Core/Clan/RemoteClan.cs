using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Clan
{
    /// <summary>
    /// Nơi bảng Sứ quân gửi lệnh và đọc dữ liệu: server (Online) hay server giả của Games.Dev (Offline). Giữ bản mới nhất của mỗi
    /// loại trả lời để mở lại hiện ngay trong lúc chờ số mới. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public interface IClanService
    {
        /// <summary>Config của server (mặc định = mẫu game gốc khi chưa nhận).</summary>
        ClanConfig Config { get; }

        /// <summary>Mine gần nhất; null khi chưa nhận trong phiên.</summary>
        ClanMine? Mine { get; }

        ClanListPage? List { get; }
        IReadOnlyList<ClanApplication>? Applications { get; }
        IReadOnlyList<ClanMember>? Members { get; }
        IReadOnlyList<ClanLogLine>? Logs { get; }
        IReadOnlyList<ClanGoal>? Goals { get; }

        /// <summary>Lượt đánh phỉ mỗi tuần còn lại (Activity); null khi chưa nhận.</summary>
        ClanRaidTurns? Turns { get; }

        /// <summary>Lượt đánh phỉ đang diễn ra (Activity, Raid); null khi không có hay chưa nhận.</summary>
        ClanRaid? Raid { get; }

        /// <summary>Chi tiết sứ quân gần nhất (lệnh 2); null khi chưa nhận.</summary>
        ClanDetail? Detail { get; }

        /// <summary>ClanChat gần nhất (màn thế giới gắn sau khi gói vào game đã tới thì đọc ở đây); null khi chưa nhận.</summary>
        ClanChatHistory? History { get; }

        /// <summary>Thẻ Binh pháp gần nhất (Tactics, Research); null khi chưa nhận.</summary>
        IReadOnlyList<ClanTactic>? Tactics { get; }

        /// <summary>Thẻ Quân nhu gần nhất (Supplies, Buy); null khi chưa nhận.</summary>
        ClanSupplies? Supplies { get; }

        /// <summary>Bảng Tranh hùng 12 châu gần nhất (loại SiegeBoard); null khi chưa nhận.</summary>
        SiegeBoard? Board { get; }

        /// <summary>Thẻ sứ quân của một người chơi khác (ClanTags); null khi không có.</summary>
        ClanTag? TagOf(ulong characterId);

        /// <summary>Thẻ trên đầu của chính mình: dựng từ Mine (client không biết mã nhân vật của mình), Uy danh lấy từ dòng ClanTags gần
        /// nhất của sứ quân mình; null khi chưa nhận Mine hay chưa vào.</summary>
        ClanTag? MyTag { get; }

        /// <summary>Tăng mỗi lần thẻ của ai đó đổi (ClanTags, hay Mine đổi thẻ của mình).</summary>
        int TagsVersion { get; }

        /// <summary>Gửi một lệnh; false khi không gửi được (mất kết nối).</summary>
        bool Send(ClanRequest request);

        /// <summary>Có gói trả lời tới (loại của gói).</summary>
        event Action<ClanKind>? Changed;

        /// <summary>Có người mời mình vào sứ quân (Invite).</summary>
        event Action<ClanInvite>? InviteReceived;

        /// <summary>Thẻ đổi: các dòng ClanTags vừa tới (rỗng khi chỉ thẻ của mình đổi theo Mine).</summary>
        event Action<IReadOnlyList<ClanTagEntry>>? TagsChanged;

        /// <summary>Server bảo mở bảng Hậu cần ở một thẻ (NPC Hậu Cần Trại, loại OpenLogistics).</summary>
        event Action<LogisticsTab>? LogisticsOpened;

        /// <summary>Lời báo của server cần cửa sổ tự hiện (chỉ nguồn giả Offline; Online thì Notice đã hiện qua RemoteWorld).</summary>
        event Action<string>? Told;

        /// <summary>Lịch sử kênh sứ quân (ClanChat, S2C 252): lúc vào game, khi vào hay rời sứ quân.</summary>
        event Action<ClanChatHistory>? ChatHistory;
    }

    /// <summary>
    /// Sứ quân qua gói c2s 250 Clan, s2c 250 Clan, s2c 251 ClanTags, s2c 252 ClanChat (game-server/docs/rules/clan.md). Mọi lời từ chối và báo thành
    /// công là Notice: Online đã hiện toast qua RemoteWorld nên không báo lại (<see cref="Told"/> chỉ chạy khi dựng với
    /// <c>hearNotices</c>, cho server giả của Offline). Lúc nhận Config (server gửi lúc vào game) thì xin Mine để có thẻ của chính mình.
    /// </summary>
    public sealed class RemoteClan : IClanService
    {
        readonly Func<int, byte[], bool> _send;
        readonly Dictionary<ulong, ClanTag> _tags = new Dictionary<ulong, ClanTag>();
        /// <summary>Byte danh (Uy danh) của dòng ClanTags gần nhất theo mã sứ quân; Mine không có trường này nên thẻ của mình đọc ở đây.</summary>
        readonly Dictionary<uint, bool> _honorByClan = new Dictionary<uint, bool>();
        static readonly IReadOnlyList<ClanTagEntry> NoEntries = new ClanTagEntry[0];

        public RemoteClan(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test, server giả Offline).</summary>
        /// <param name="hearNotices">báo Notice qua <see cref="Told"/> (Offline: không có RemoteWorld hiện Notice).</param>
        public RemoteClan(PacketRouter r, Func<int, byte[], bool> send, bool hearNotices = false)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.Clan, f => Take(ClanMessages.Read(f.Payload)));
            r.On(Opcodes.S2C.ClanTags, f => TakeTags(ClanMessages.Tags(f.Payload)));
            r.On(Opcodes.S2C.ClanChat, f => TakeHistory(ClanInfoMessages.ReadChat(f.Payload)));
            if (hearNotices) r.On(Opcodes.S2C.Notice, f => Told?.Invoke(WorldMessages.Notice(f.Payload)));
        }

        public ClanConfig Config { get; private set; } = new ClanConfig();
        public ClanMine? Mine { get; private set; }
        public ClanListPage? List { get; private set; }
        public IReadOnlyList<ClanApplication>? Applications { get; private set; }
        public IReadOnlyList<ClanMember>? Members { get; private set; }
        public IReadOnlyList<ClanLogLine>? Logs { get; private set; }
        public IReadOnlyList<ClanGoal>? Goals { get; private set; }
        public ClanRaidTurns? Turns { get; private set; }
        public ClanRaid? Raid { get; private set; }
        public ClanDetail? Detail { get; private set; }
        public ClanChatHistory? History { get; private set; }
        public IReadOnlyList<ClanTactic>? Tactics { get; private set; }
        public ClanSupplies? Supplies { get; private set; }
        public SiegeBoard? Board { get; private set; }
        public int TagsVersion { get; private set; }

        /// <summary>Người chơi khác đang có trong khu (WorldScreen đặt theo RemotePlayers). Dòng ClanTags của mã không thuộc ai trong số
        /// đó có thể là của chính mình (client không biết mã của mình): xin lại Mine để dựng thẻ mình.</summary>
        public Func<ulong, bool>? IsOtherPlayer { get; set; }

        public event Action<ClanKind>? Changed;
        public event Action<ClanInvite>? InviteReceived;
        public event Action<IReadOnlyList<ClanTagEntry>>? TagsChanged;
        public event Action<LogisticsTab>? LogisticsOpened;
        public event Action<string>? Told;
        public event Action<ClanChatHistory>? ChatHistory;

        public ClanTag? TagOf(ulong characterId) => _tags.TryGetValue(characterId, out ClanTag t) ? t : null;

        public ClanTag? MyTag => Mine?.TagWith(Mine.Joined && _honorByClan.TryGetValue(Mine.Id, out bool honor) && honor);

        public bool Send(ClanRequest request) => _send(Opcodes.C2S.Clan, ClanMessages.Write(request ?? throw new ArgumentNullException(nameof(request))));

        void Take(ClanReply reply)
        {
            switch (reply.Kind)
            {
                case ClanKind.Mine:
                    ClanTag? before = MyTag;
                    Mine = reply.Mine;
                    if (!SameTag(before, MyTag))
                    {
                        TagsVersion++;
                        TagsChanged?.Invoke(NoEntries);
                    }
                    break;
                case ClanKind.List: List = reply.List; break;
                case ClanKind.Detail: Detail = reply.Detail; break;
                case ClanKind.Applications: Applications = reply.Applications; break;
                case ClanKind.Members: Members = reply.Members; break;
                case ClanKind.Logs: Logs = reply.Logs; break;
                case ClanKind.Activity:
                    Goals = reply.Goals;
                    Turns = reply.Turns;
                    Raid = reply.Raid;
                    break;
                case ClanKind.Raid: Raid = reply.Raid; break;
                case ClanKind.Config:
                    Config = reply.Config ?? new ClanConfig();
                    Send(ClanRequest.Mine());
                    break;
                case ClanKind.Invite:
                    if (reply.Invite != null) InviteReceived?.Invoke(reply.Invite);
                    break;
                case ClanKind.Tactics:
                case ClanKind.Research:
                    Tactics = reply.Tactics;
                    break;
                case ClanKind.Supplies:
                case ClanKind.Buy:
                    Supplies = reply.Supplies;
                    break;
                case ClanKind.OpenLogistics:
                    LogisticsOpened?.Invoke(reply.Tab);
                    break;
                case ClanKind.SiegeBoard:
                    Board = reply.Board;
                    break;
            }
            Changed?.Invoke(reply.Kind);
        }

        void TakeHistory(ClanChatHistory h)
        {
            History = h;
            ChatHistory?.Invoke(h);
        }

        void TakeTags(List<ClanTagEntry> entries)
        {
            bool maybeMine = false;
            foreach (ClanTagEntry e in entries)
            {
                ClanTag? tag = e.Tag;
                if (tag == null) _tags.Remove(e.CharacterId);
                else _tags[e.CharacterId] = tag;
                if (e.ClanId != 0) _honorByClan[e.ClanId] = e.Honor;
                if (IsOtherPlayer == null || !IsOtherPlayer(e.CharacterId)) maybeMine = true;
            }
            TagsVersion++;
            TagsChanged?.Invoke(entries);
            if (maybeMine && IsOtherPlayer != null) Send(ClanRequest.Mine());
        }

        /// <summary>Hai thẻ vẽ giống nhau (cùng có/không, cùng mã, tên, cờ, chức, Uy danh).</summary>
        public static bool SameTag(ClanTag? a, ClanTag? b) =>
            a == null ? b == null : b != null && (a.id, a.name, a.icon, a.role, a.honor) == (b.id, b.name, b.icon, b.role, b.honor);

        /// <summary>Đăng xuất, mất kết nối: quên dữ liệu của phiên cũ.</summary>
        public void Reset()
        {
            Config = new ClanConfig();
            Mine = null;
            List = null;
            Applications = null;
            Members = null;
            Logs = null;
            Goals = null;
            Turns = null;
            Raid = null;
            Detail = null;
            History = null;
            Tactics = null;
            Supplies = null;
            Board = null;
            _tags.Clear();
            _honorByClan.Clear();
            TagsVersion++;
        }
    }
}
