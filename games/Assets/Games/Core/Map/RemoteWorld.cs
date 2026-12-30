using System;
using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.Text;

namespace Games.Core.Map
{
    /// <summary>
    /// Phần bản đồ của chế độ Online (bước 2 của docs/remake/client-server-plan.md): nhận Map, Position, Mobs, NpcSay,
    /// Quests, QuestDone, Notice, WorldMap và giữ bản mới nhất; gửi Move, UsePortal, WorldMap, EnterRegion, TalkNpc, NpcChoose. Đăng ký gói ngay khi dựng (trước
    /// EnterGame) vì server gửi Map, Mobs, Quests liền sau EnterResult. Event chạy trên luồng gọi Pump (Unity: luồng chính).
    /// </summary>
    public sealed class RemoteWorld
    {
        /// <summary>Gửi Move không dày hơn mỗi 100 ms (server giới hạn 30 gói/giây; luật đi lại cần ít nhất mỗi giây).</summary>
        public const int MoveIntervalMs = 100;

        readonly Func<int, byte[], bool> _send;
        bool _hasLast;
        int _lastX, _lastY, _lastState;
        bool _lastFacing;
        long _lastAt;

        public RemoteWorld(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send) { }

        /// <summary>Dựng trên router và hàm gửi bất kỳ (test).</summary>
        public RemoteWorld(PacketRouter r, Func<int, byte[], bool> send)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            r.On(Opcodes.S2C.Map, f =>
            {
                MapPayload = f.Payload;
                Mobs = Array.Empty<MobInfo>(); // server gửi Mobs của bản đồ mới ngay sau Map
                _hasLast = false;
                MapEntered?.Invoke(f.Payload);
            });
            r.On(Opcodes.S2C.Position, f =>
            {
                (int x, int y) = WorldMessages.Position(f.Payload);
                _lastX = x;
                _lastY = y;
                _hasLast = true;
                PositionCorrected?.Invoke(x, y);
            });
            r.On(Opcodes.S2C.Mobs, f =>
            {
                List<MobInfo> mobs = WorldMessages.Mobs(f.Payload);
                WorldMessages.ApplyBosses(mobs, _bosses);
                Mobs = mobs;
                MobsChanged?.Invoke(Mobs);
            });
            // Server luôn gửi ngay trước Mobs (vào bản đồ, đổi khu, quản trị viên sửa quái): chỉ giữ lại, gói Mobs kế tiếp mang cờ.
            // Không gắn vào Mobs đang có: lúc đổi bản đồ đó còn là quái của bản đồ cũ.
            r.On(Opcodes.S2C.MobBosses, f => _bosses = new HashSet<uint>(WorldMessages.MobBosses(f.Payload)));
            r.On(Opcodes.S2C.NpcSay, f =>
            {
                (uint npc, string name, string text, NpcRow[] rows) = WorldMessages.NpcSay(f.Payload);
                NpcSaid?.Invoke(npc, name, text, rows);
            });
            r.On(Opcodes.S2C.NpcClose, f => NpcClosed?.Invoke());
            r.On(Opcodes.S2C.WorldMap, f =>
            {
                WorldMap = WorldMessages.WorldMap(f.Payload);
                WorldMapReceived?.Invoke(WorldMap);
            });
            r.On(Opcodes.S2C.Quests, f =>
            {
                List<QuestInfo> quests = WorldMessages.Quests(f.Payload);
                WorldMessages.ApplyGoals(quests, _goals);
                WorldMessages.ApplyMaps(quests, _maps);
                Quests = quests;
                QuestsChanged?.Invoke(Quests);
            });
            // Gói riêng sau Quests (dấu hỏi trên NPC, tìm đường): tới trước thì giữ lại cho Quests kế, tới sau thì gộp vào bản
            // đang có rồi báo lại.
            r.On(Opcodes.S2C.QuestGoals, f =>
            {
                _goals = WorldMessages.QuestGoals(f.Payload);
                WorldMessages.ApplyGoals(Quests, _goals);
                QuestsChanged?.Invoke(Quests);
            });
            // docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác: bản đồ có đích của từng bước (sqpo.h), gửi sau QuestGoals; gộp như QuestGoals.
            r.On(Opcodes.S2C.QuestMaps, f =>
            {
                _maps = WorldMessages.QuestMaps(f.Payload);
                WorldMessages.ApplyMaps(Quests, _maps);
                QuestsChanged?.Invoke(Quests);
            });
            // Đồ thị cổng (như s2c/1274, sqf.a(sqf) 0x1a71a0c giữ bản mới).
            r.On(Opcodes.S2C.MapGraph, f => Graph = MapGraph.Read(f.Payload));
            r.On(Opcodes.S2C.QuestDone, f =>
            {
                (uint id, string name, string[] rewards) = WorldMessages.QuestDone(f.Payload);
                QuestCompleted?.Invoke(id, name, rewards);
                Announce(Completed(name, rewards));
            });
            r.On(Opcodes.S2C.Notice, f =>
            {
                string text = WorldMessages.Notice(f.Payload);
                Noticed?.Invoke(text);
                Announce(text);
            });
        }

        /// <summary>Gói Map gần nhất (vào game, qua cổng); null khi chưa vào game.</summary>
        public byte[]? MapPayload { get; private set; }

        public IReadOnlyList<MobInfo> Mobs { get; private set; } = Array.Empty<MobInfo>();

        /// <summary>Mã quái boss của khu theo gói MobBosses mới nhất; null khi server không gửi gói đó (server cũ).</summary>
        HashSet<uint>? _bosses;
        public IReadOnlyList<QuestInfo> Quests { get; private set; } = Array.Empty<QuestInfo>();
        Dictionary<uint, QuestStepInfo[]>? _goals;
        Dictionary<uint, int[][]>? _maps;

        /// <summary>Đồ thị cổng (gói MapGraph); <see cref="MapGraph.None"/> khi server chưa gửi (server cũ).</summary>
        public MapGraph Graph { get; private set; } = MapGraph.None;

        public event Action<byte[]>? MapEntered;

        /// <summary>Gói WorldMap gần nhất (cấp, khoá từng dòng); null khi server chưa gửi.</summary>
        public WorldMapInfo? WorldMap { get; private set; }

        /// <summary>Gói WorldMap tới: trả lời <see cref="RequestWorldMap"/>, hay sau biển "Bản đồ" (<see cref="WorldMapInfo.Open"/>).</summary>
        public event Action<WorldMapInfo>? WorldMapReceived;

        /// <summary>Đã gửi EnterRegion: màn bản đồ hiện hộp chờ như khi qua cổng, tới khi có Map hay Notice.</summary>
        public event Action? RegionRequested;

        /// <summary>Server từ chối Move: đưa nhân vật về (x, y) đơn vị server.</summary>
        public event Action<int, int>? PositionCorrected;

        public event Action<IReadOnlyList<MobInfo>>? MobsChanged;
        /// <summary>Hộp thoại NPC: mã NPC, tên, lời, các nút (gói NpcSay).</summary>
        public event Action<uint, string, string, NpcRow[]>? NpcSaid;
        /// <summary>Server trả lời NpcChoose mà không mở menu con, không báo gì (NpcClose).</summary>
        public event Action? NpcClosed;
        public event Action<IReadOnlyList<QuestInfo>>? QuestsChanged;
        public event Action<uint, string, string[]>? QuestCompleted;
        public event Action<string>? Noticed;

        /// <summary>
        /// Câu cần báo người chơi (Notice; QuestDone và nhiệm vụ ngày đã trả, đã ghép chữ). Không ai nghe (đang trong trận, đang tải)
        /// thì giữ lại tối đa <see cref="BacklogMax"/> câu cho <see cref="TakeBacklog"/>.
        /// </summary>
        public event Action<string>? Announced;

        public const int BacklogMax = 20;
        readonly List<string> _backlog = new List<string>();

        /// <summary>Lời báo xong nhiệm vụ (QuestDone, nhiệm vụ ngày): "Hoàn thành X: quà, quà" hay "Hoàn thành X".</summary>
        static string Completed(string name, string[] rewards) => rewards.Length > 0
            ? L.F("quest.notice.completed_rewards", ("name", name), ("rewards", string.Join(", ", rewards)))
            : L.F("quest.notice.completed", ("name", name));

        /// <summary>
        /// Báo xong một nhiệm vụ không đến qua gói của bản đồ (nhiệm vụ ngày: <c>RemoteDaily.Completed</c>, nối khi dựng phiên), cùng
        /// lời và hàng chờ như QuestDone.
        /// </summary>
        public void AnnounceCompleted(string name, string[] rewards) => Announce(Completed(name, rewards));

        void Announce(string text)
        {
            if (Announced != null)
            {
                Announced(text);
                return;
            }
            _backlog.Add(text);
            if (_backlog.Count > BacklogMax) _backlog.RemoveAt(0);
        }

        /// <summary>Lấy và xoá các câu báo chưa ai nghe.</summary>
        public List<string> TakeBacklog()
        {
            var list = new List<string>(_backlog);
            _backlog.Clear();
            return list;
        }

        /// <summary>Đăng xuất, mất kết nối: quên bản đồ cũ (lần vào game sau server gửi lại).</summary>
        public void Reset()
        {
            MapPayload = null;
            WorldMap = null;
            Mobs = Array.Empty<MobInfo>();
            Quests = Array.Empty<QuestInfo>();
            _goals = null;
            _maps = null;
            Graph = MapGraph.None;
            _backlog.Clear();
            _hasLast = false;
        }

        public static int ToServer(float client) => (int)Math.Round(client / MapSpec.ClientPerServer, MidpointRounding.AwayFromZero);

        /// <summary>
        /// Báo vị trí chân (đơn vị client) và trạng thái sau mỗi bước vật lý. Chỉ gửi khi có thay đổi và đã qua
        /// <see cref="MoveIntervalMs"/> từ lần gửi trước; thay đổi chưa gửi sẽ đi ở lần gọi sau. Trạng thái đánh (4) gửi là
        /// đứng (server không có trạng thái này). <paramref name="nowMs"/> nên là đồng hồ đơn điệu. Trả true khi đã gửi.
        /// </summary>
        public bool ReportMove(float feetX, float feetY, int state, bool facingRight, long nowMs) => ReportMove(feetX, feetY, state, facingRight, nowMs, false);

        /// <summary>Như <see cref="ReportMove(float, float, int, bool, long)"/> nhưng không chờ đủ 100 ms (trước khi thách đấu: server so
        /// chỗ đứng gần nhất với đường đi của quái).</summary>
        public bool FlushMove(float feetX, float feetY, int state, bool facingRight, long nowMs) => ReportMove(feetX, feetY, state, facingRight, nowMs, true);

        bool ReportMove(float feetX, float feetY, int state, bool facingRight, long nowMs, bool force)
        {
            int x = ToServer(feetX), y = ToServer(feetY);
            if (state == 4 || state < 0 || state > 8) state = 0;
            bool changed = !_hasLast || x != _lastX || y != _lastY || state != _lastState || facingRight != _lastFacing;
            if (!changed) return false;
            long since = nowMs - _lastAt;
            if (!force && _hasLast && since >= 0 && since < MoveIntervalMs) return false; // đồng hồ lùi: coi như đã đủ giờ
            if (!_send(Opcodes.C2S.Move, WorldMessages.Move(x, y, state, facingRight))) return false;
            (_lastX, _lastY, _lastState, _lastFacing, _lastAt, _hasLast) = (x, y, state, facingRight, nowMs, true);
            return true;
        }

        public bool UsePortal(uint portal) => _send(Opcodes.C2S.UsePortal, WorldMessages.UsePortal(portal));

        /// <summary>Xin Bản đồ thế giới (WorldMap rỗng, như c2s/11 "M99" lúc mở bảng).</summary>
        public bool RequestWorldMap() => _send(Opcodes.C2S.WorldMap, Array.Empty<byte>());

        /// <summary>Vào thành ở dòng <paramref name="row"/> (như c2s/13 ("M99", dòng)): server kiểm khoá, được thì gửi Map.</summary>
        public bool EnterRegion(int row)
        {
            if (row < 0 || row >= WorldMapInfo.NoRow || !_send(Opcodes.C2S.EnterRegion, WorldMessages.EnterRegion(row))) return false;
            RegionRequested?.Invoke();
            return true;
        }

        public bool TalkNpc(uint npc) => _send(Opcodes.C2S.TalkNpc, WorldMessages.TalkNpc(npc));

        /// <summary>Bấm nút <paramref name="row"/> của hộp thoại NPC đang mở; server trả đúng một gói: NpcSay (menu con, menu cha khi <paramref name="row"/> là <see cref="WorldMessages.NpcBack"/>), Notice, hay NpcClose (OK, nút cũ).</summary>
        public bool ChooseNpc(uint npc, byte row) => _send(Opcodes.C2S.NpcChoose, WorldMessages.NpcChoose(npc, row));
    }
}
