using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Players
{
    /// <summary>
    /// Phần nhiều người chơi của chế độ Online (bước 5 của docs/remake/client-server-plan.md): người chơi khác trong khu
    /// (Players, PlayerEnter, PlayerLeave, PlayerMove, PlayerUpdate, PlayerHp, PlayerLook), chat, khu (Zones, Zone) và đồ trên đất (GroundList,
    /// GroundAdd, GroundRemove). Giữ bản mới nhất để màn bản đồ dựng sau vẫn đọc được; gửi Chat, ZoneList, ZoneSwitch,
    /// PickUp. Đăng ký gói ngay khi dựng (trước EnterGame). Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemotePlayers
    {
        readonly Func<int, byte[], bool> _send;
        readonly Dictionary<ulong, PlayerInfo> _players = new Dictionary<ulong, PlayerInfo>();
        readonly Dictionary<ulong, GroundItemInfo> _ground = new Dictionary<ulong, GroundItemInfo>();

        public RemotePlayers(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemotePlayers(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            // Bản đồ mới: người, đồ và danh sách khu của bản đồ cũ hết hiệu lực; server gửi Zone, Players, GroundList của chỗ mới ngay sau.
            r.On(Opcodes.S2C.Map, f =>
            {
                Map = -1;
                _players.Clear();
                _ground.Clear();
                Zones = Array.Empty<ZoneRow>(); // danh sách khu của bản đồ cũ: xin lại khi mở cửa sổ Khu vực
                Version++;
                GroundChanged?.Invoke();
            });
            // Ảnh chụp cả danh sách: đọc hết gói rồi mới thay. Gói sai bố cục (đọc ném lỗi) thì danh sách và Version giữ nguyên,
            // màn bản đồ không lệch với trạng thái.
            r.On(Opcodes.S2C.Players, f =>
            {
                List<PlayerInfo> list = PlayerMessages.Players(f.Payload);
                _players.Clear();
                foreach (PlayerInfo p in list) _players[p.Id] = p;
                Version++;
            });
            r.On(Opcodes.S2C.PlayerEnter, f =>
            {
                PlayerInfo p = PlayerMessages.PlayerEnter(f.Payload);
                _players[p.Id] = p;
                Version++;
            });
            r.On(Opcodes.S2C.PlayerLeave, f =>
            {
                if (_players.Remove(PlayerMessages.PlayerLeave(f.Payload))) Version++;
            });
            r.On(Opcodes.S2C.PlayerMove, f =>
            {
                (ulong id, int x, int y, int state, bool right) = PlayerMessages.PlayerMove(f.Payload);
                if (!_players.TryGetValue(id, out PlayerInfo p)) return;
                (p.X, p.Y, p.State, p.FacingRight) = (x, y, state, right);
                Version++;
            });
            r.On(Opcodes.S2C.PlayerUpdate, f =>
            {
                (ulong id, int level, bool battle) = PlayerMessages.PlayerUpdate(f.Payload);
                if (!_players.TryGetValue(id, out PlayerInfo p)) return;
                (p.Level, p.Battle) = (level, battle);
                Version++;
            });
            r.On(Opcodes.S2C.PlayerHp, f =>
            {
                (ulong id, uint hp, uint hpMax) = PlayerMessages.PlayerHp(f.Payload);
                if (!_players.TryGetValue(id, out PlayerInfo p)) return;
                (p.Hp, p.HpMax) = (hp, hpMax);
                Version++;
            });
            r.On(Opcodes.S2C.PlayerLook, f =>
            {
                (ulong id, PlayerLook look) = PlayerMessages.PlayerLookOf(f.Payload);
                if (!_players.TryGetValue(id, out PlayerInfo p)) return;
                p.Look = look;
                Version++;
            });
            r.On(Opcodes.S2C.Chat, f => Hear(PlayerMessages.Chat(f.Payload)));
            r.On(Opcodes.S2C.Zones, f =>
            {
                Zones = ZoneMessages.Zones(f.Payload);
                ZonesReceived?.Invoke(Zones);
            });
            // Vào khu (sau Map, hay đổi khu cùng bản đồ): đồ của khu cũ hết hiệu lực. Khu mới không có món thì server không gửi
            // GroundList, nên phải bỏ ở đây, kẻo hòm khu cũ nằm lại mà nhặt không được.
            r.On(Opcodes.S2C.Zone, f =>
            {
                (Map, Zone, ZoneCount) = ZoneMessages.Zone(f.Payload);
                bool hadGround = _ground.Count > 0;
                _ground.Clear();
                if (hadGround) GroundChanged?.Invoke();
                ZoneChanged?.Invoke(Zone);
            });
            r.On(Opcodes.S2C.GroundList, f =>
            {
                var (_, items) = GroundMessages.Items(f.Payload);
                _ground.Clear();
                foreach (GroundItemInfo it in items) _ground[it.Id] = it;
                GroundChanged?.Invoke();
            });
            r.On(Opcodes.S2C.GroundAdd, f =>
            {
                var (_, items) = GroundMessages.Items(f.Payload);
                foreach (GroundItemInfo it in items) _ground[it.Id] = it;
                GroundChanged?.Invoke();
            });
            r.On(Opcodes.S2C.GroundRemove, f =>
            {
                var (_, id, _) = GroundMessages.Remove(f.Payload);
                if (_ground.Remove(id)) GroundChanged?.Invoke();
            });
        }

        /// <summary>Người chơi khác trong khu đang đứng, theo mã nhân vật (server không gửi chính mình).</summary>
        public IReadOnlyDictionary<ulong, PlayerInfo> Players => _players;

        /// <summary>Tăng mỗi khi danh sách người chơi hay vị trí, cấp, máu, trạng thái trận, đồ, thú cưng của ai đó đổi.</summary>
        public int Version { get; private set; }

        /// <summary>Bản đồ, khu đang đứng (gói Zone); <see cref="Map"/> là -1 từ lúc nhận Map tới lúc nhận Zone.</summary>
        public int Map { get; private set; } = -1;

        public int Zone { get; private set; }
        public int ZoneCount { get; private set; }
        public IReadOnlyList<ZoneRow> Zones { get; private set; } = Array.Empty<ZoneRow>();

        /// <summary>Đồ trên đất của khu đang đứng, theo mã món trên đất.</summary>
        public IReadOnlyDictionary<ulong, GroundItemInfo> Ground => _ground;

        public event Action<IReadOnlyList<ZoneRow>>? ZonesReceived;
        public event Action<int>? ZoneChanged;
        public event Action? GroundChanged;

        /// <summary>Tin chat. Không ai nghe (đang trong trận, đang tải) thì giữ lại tối đa <see cref="BacklogMax"/> tin cho
        /// <see cref="TakeBacklog"/>.</summary>
        public event Action<ChatMessage>? ChatReceived;

        /// <summary>Tin của server (kênh <see cref="ChatMessage.Server"/>) cho thanh tin chạy: báo ngay cả khi đang trong trận, không
        /// giữ lại (dòng chat của tin vẫn qua <see cref="ChatReceived"/>). Tin <see cref="ChatMessage.ChatOnly"/> không báo.</summary>
        public event Action<ChatMessage>? ServerNotice;

        public const int BacklogMax = 50;
        readonly List<ChatMessage> _backlog = new List<ChatMessage>();

        void Hear(ChatMessage m)
        {
            if (m.Channel == ChatMessage.Server && m.Name != ChatMessage.ChatOnly) ServerNotice?.Invoke(m);
            if (ChatReceived != null)
            {
                ChatReceived(m);
                return;
            }
            _backlog.Add(m);
            if (_backlog.Count > BacklogMax) _backlog.RemoveAt(0);
        }

        /// <summary>Lấy và xoá các tin chat chưa ai nghe.</summary>
        public List<ChatMessage> TakeBacklog()
        {
            var list = new List<ChatMessage>(_backlog);
            _backlog.Clear();
            return list;
        }

        /// <summary>Đăng xuất, mất kết nối: quên người, khu, đồ của phiên cũ.</summary>
        public void Reset()
        {
            _players.Clear();
            _ground.Clear();
            _backlog.Clear();
            Map = -1;
            Zone = ZoneCount = 0;
            Zones = Array.Empty<ZoneRow>();
            Version++;
        }

        /// <summary>Gửi chat kênh <see cref="ChatMessage.Map"/>, <see cref="ChatMessage.World"/> hay <see cref="ChatMessage.Clan"/>; tin hiện khi server gửi lại.</summary>
        public bool SendChat(int channel, string text) => _send(Opcodes.C2S.Chat, PlayerMessages.SendChat(channel, text));

        public bool RequestZones() => _send(Opcodes.C2S.ZoneList, ZoneMessages.ZoneList());

        public bool SwitchZone(int zone) => _send(Opcodes.C2S.ZoneSwitch, ZoneMessages.ZoneSwitch(zone));

        public bool PickUp(ulong id) => _send(Opcodes.C2S.PickUp, GroundMessages.PickUp(id));
    }
}
