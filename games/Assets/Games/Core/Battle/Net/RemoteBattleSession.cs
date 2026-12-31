using System;
using System.Collections.Generic;
using Games.Core.Ai;
using Games.Core.Arena;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Trials;

namespace Games.Core.Battle.Net
{
    /// <summary>
    /// Trận đấu của chế độ Online (bước 4 của docs/remake/client-server-plan.md). Server tính mọi thứ; client chỉ chạy hoạt cảnh.
    /// Đổi gói server thành sự kiện <see cref="Started"/>, <see cref="Moved"/>, <see cref="Turn"/> theo đúng nhịp mà
    /// <c>BattleFlow</c> chờ (như bản Offline):
    /// <list type="bullet">
    /// <item>Server gửi lượt của mình và mọi lượt quái liền một mạch. Lượt của mình nhả ngay (kết quả, rồi lượt kế ở tick sau);
    /// lượt quái giữ lại, nhả từng lượt khi client hỏi (<see cref="RequestMobMove"/>, lúc hoạt cảnh trước đã xong).</item>
    /// <item>Lượt cuối (bên đi tiếp 255) chờ BattleEnd để có thắng/thua và phần thưởng; CharacterInfo tới sau đó điền chỉ số mới.</item>
    /// <item>Server từ chối khi đang chờ kết quả một nước hay trả lời thách đấu: <see cref="Rejected"/> để client trả lượt lại, đóng hộp
    /// VS. Server từ giao thức <see cref="Opcodes.RefusedProtocol"/> gửi Notice rồi Refused mang opcode của yêu cầu
    /// (<see cref="PendingRequests"/>): chỉ Refused đúng yêu cầu đang chờ mới là từ chối, Notice của việc khác (thư thưởng boss, báo
    /// toàn server) không làm hết chờ. Server cũ chỉ gửi Notice (<see cref="OnNotice"/>): Notice tới lúc chờ chỉ tính là từ chối khi kết
    /// quả (BattleStart) không về trong <see cref="RemoteBattleSpec.RejectWaitTicks"/> tick; kết quả về muộn hơn hạn đó vẫn nhận ra được
    /// nhờ seq (<see cref="Sent"/>).</item>
    /// </list>
    /// Gói đổi sang mô hình của client ở <see cref="BattleWireMapper"/>; lớp này chỉ giữ nhịp và trạng thái phiên. Chạy trên luồng gọi
    /// Pump và Tick (luồng chính).
    /// </summary>
    public sealed class RemoteBattleSession
    {
        /// <summary>Pha của phiên: không có trận, đã gửi thách đấu, đang đánh, đã bỏ chạy (chờ BattleEnd của trận cũ).</summary>
        enum Phase
        {
            Idle,
            Challenging,
            Fighting,
            Leaving,
        }

        readonly Func<int, byte[], bool> _send;
        readonly Func<CharacterInfo?> _info;
        readonly Func<int> _protocol;
        /// <summary>Yêu cầu đang chờ trả lời (lời thách đấu, nước, kỹ năng, bình): nhiều nhất một, đồng hồ là <see cref="_now"/> (tick).</summary>
        readonly PendingRequests _requests;
        /// <summary>
        /// Một gói của bên kia (lượt quái, đối thủ, hay cả hai bên khi xem trận) chờ client diễn: kết quả nước, hay BattleSkip / BattleItem tới
        /// sau một kết quả còn chờ. Giữ đúng thứ tự gói: app ở nền (tắt màn hình) thì server cứ hết giờ lượt mình, bỏ lượt rồi cho quái đi,
        /// lặp nhiều lần; quay lại thì mọi gói tới cùng lúc. BattleSkip mà trao lượt ngay thì lượt mình mở trên bàn chưa diễn các lượt quái
        /// sau nó, nước gửi đi lệch bàn server (docs/app/battle-screen.md#bỏ-lượt-khi-app-ở-nền).
        /// </summary>
        sealed class Queued
        {
            /// <summary>Kết quả để diễn; null với BattleSkip.</summary>
            public MoveResult? Result;
            /// <summary>Lượt kế sau kết quả là của mình (BattleItem: tự đếm lượt thêm); null thì đọc <see cref="MoveResult.NextSide"/>.</summary>
            public bool? NextMine;
            /// <summary>BattleSkip: bên bị bỏ lượt.</summary>
            public int SkipSide;
            /// <summary>BattleSkip của trận Thập Nhị Ải: tuyệt chiêu sau lượt bị bỏ.</summary>
            public TrialCharge? SkipTrial;
        }

        /// <summary>
        /// Một nước đã gửi (đổi chỗ, kỹ năng, bình) và seq gửi kèm. Server trả lời nước hợp lệ bằng gói seq + 1; nước mang seq cũ thì bỏ
        /// không trả lời (game-server handlers/fight: <c>stale</c>).
        /// </summary>
        sealed class Sent
        {
            public int Op;
            public Move Move;
            public int Skill = -1, Slot = -1;
            public uint Seq;

            /// <summary>Kết quả <paramref name="r"/> (bên 0) là của nước này: cùng loại, cùng ô đổi chỗ hay cùng kỹ năng.</summary>
            public bool Answers(MoveResult r) =>
                r.ItemUsed ? Op == Opcodes.C2S.UseItem
                : r.Skill > 0 ? Op == Opcodes.C2S.BattleSkill && r.Skill == Skill
                : Op == Opcodes.C2S.BattleMove && r.Move.Equals(Move);
        }

        readonly List<(int at, Action run)> _due = new List<(int, Action)>();
        readonly Queue<Queued> _mob = new Queue<Queued>();
        readonly List<Action> _held = new List<Action>();
        /// <summary>
        /// Trận mở sẵn vừa nhận (<see cref="Challenge"/>), màn trận chưa vào (<see cref="Join"/>): gói trận tới trong lúc hộp VS vẫn giữ vào
        /// <see cref="_held"/> sau các gói giữ từ trước, để Join phát lại đúng thứ tự và <see cref="_seq"/> dừng ở gói mới nhất.
        /// </summary>
        bool _awaitJoin;
        /// <summary><see cref="_held"/> có gói bỏ lượt: lượt đầu đã qua, Join không báo lại.</summary>
        bool _heldSkip;
        Phase _state;
        int _now, _itemSlot = -1, _rejectAt = -1, _answerBy = -1;
        /// <summary>Lượt thêm còn lại của bên đang đi, đếm như <c>Battle::bonus</c> của server (BattleItem không có byte bên đi tiếp).</summary>
        int _bonus;
        uint _seq;
        string? _rejectText;
        bool _pending, _mobWanted, _rewardOpen;
        /// <summary>Nước đang chờ kết quả (cùng lúc với <see cref="_pending"/>).</summary>
        Sent? _sent;
        /// <summary>
        /// Nước client đã tự tính là bị từ chối (Notice của việc khác + kết quả chưa về trong hạn chờ) mà server có thể đã đi: gói trận
        /// có seq kế tiếp quyết định. Kết quả bên 0 seq + 1 khớp nước này (không khớp nước gửi sau) là kết quả muộn của nó.
        /// </summary>
        Sent? _lost;
        /// <summary>Đã nhả một kết quả của bên kia, chưa trao lượt kế (<see cref="AfterQueued"/> ở tick sau).</summary>
        bool _afterQueued;
        /// <summary>Kết quả nhả sau cùng từ hàng chờ đã hết lượt của bên nó, và từ đó mình chưa đi nước nào: kết quả còn chờ là của lượt sau
        /// (<see cref="Behind"/>).</summary>
        bool _turnPassed;
        BattleStartInfo? _offer, _info0;
        /// <summary>Trận khiêu chiến đang mời hay đang đánh (DuelStart); null với trận quái, NPC.</summary>
        DuelStartInfo? _duel;
        /// <summary><see cref="_duel"/> là trận xếp hạng (xét một lần lúc DuelStart tới, trước khi ai lấy ArenaMatchFound).</summary>
        bool _duelRanked;
        /// <summary><see cref="_duel"/> là trận bị kéo vào (<see cref="IsForced"/>, xét một lần lúc DuelStart tới).</summary>
        bool _duelForced;
        /// <summary>Trận xếp hạng hay trận bị kéo vào tới lúc chưa rảnh (Leaving, Challenging): nhận ở <see cref="Tick"/> đầu tiên khi về Idle.</summary>
        DuelStartInfo? _heldRanked;
        /// <summary><see cref="_heldRanked"/> là trận bị kéo vào, không phải xếp hạng.</summary>
        bool _heldForced;
        /// <summary>Trận đang xem (WatchStart, game-server/docs/rules/arena.md#xem-trận); null khi mình đánh.</summary>
        WatchStartInfo? _watch;
        CharacterInfo? _before;
        MoveResult? _final;
        /// <summary>Trận đã giao cho màn trận: <see cref="BattleStart.Trial"/> của nó đổi theo các lượt bị bỏ.</summary>
        BattleStart? _begun;
        /// <summary>Gói TrialCharge vừa tới, của gói trận kế tiếp.</summary>
        TrialCharge? _charge;
        /// <summary>Sát thương nước kế của người chơi, của sứ quân đang bị chiêu làm khác thường (theo gói trước).</summary>
        bool _scaled, _mobScaled;
        BattleReward? _reward;

        public RemoteBattleSession(NetClient net, Func<CharacterInfo?>? info)
            : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send, info, () => net.ServerVersion) { }

        /// <summary>
        /// Dựng trên router và hàm gửi bất kỳ (test). <paramref name="protocol"/>: số giao thức đã bắt tay
        /// (<see cref="NetClient.ServerVersion"/>); null là <see cref="Opcodes.ProtocolVersion"/>.
        /// </summary>
        public RemoteBattleSession(PacketRouter r, Func<int, byte[], bool> send, Func<CharacterInfo?>? info, Func<int>? protocol = null)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _info = info ?? (() => null);
            _protocol = protocol ?? (() => Opcodes.ProtocolVersion);
            _requests = new PendingRequests(r, () => _now, RemoteBattleSpec.AnswerWaitTicks);
            _requests.Refused += OnRefused;
            _requests.TimedOut += OnNoAnswer;
            r.On(Opcodes.S2C.TrialCharge, f => _charge = TrialMessages.Charge(f.Payload));
            r.On(Opcodes.S2C.BattleStart, f =>
            {
                BattleStartInfo s = BattleMessages.Start(f.Payload);
                s.Trial = TakeCharge(out _);
                OnStart(s);
            });
            r.On(Opcodes.S2C.DuelStart, f => OnDuelStart(DuelMessages.Start(f.Payload)));
            r.On(Opcodes.S2C.WatchStart, f => OnWatchStart(WatchMessages.Start(f.Payload)));
            r.On(Opcodes.S2C.BattleTurn, f => OnOutcome(WithTrial(BattleMessages.Turn(f.Payload))));
            r.On(Opcodes.S2C.BattleCast, f => OnOutcome(WithTrial(BattleMessages.Cast(f.Payload))));
            r.On(Opcodes.S2C.BattleItem, f => OnItem(BattleMessages.Item(f.Payload)));
            r.On(Opcodes.S2C.BattleSkip, f => OnSkip(BattleMessages.Skip(f.Payload), TakeCharge(out _)));
            r.On(Opcodes.S2C.BattleBlow, f => OnBlow(BattleMessages.Blow(f.Payload)));
            r.On(Opcodes.S2C.BattleEnd, f => OnEnd(BattleMessages.End(f.Payload)));
            r.On(Opcodes.S2C.Notice, f => OnNotice(WorldMessages.Notice(f.Payload)));
            r.On(Opcodes.S2C.CharacterInfo, f => OnCharacter(CharacterMessages.Info(f.Payload)));
            r.On(Opcodes.S2C.BattleChat, f => OnHeard(DuelMessages.Heard(f.Payload)));
        }

        /// <summary>Tuyệt chiêu đi kèm gói trận vừa tới; <paramref name="wasScaled"/>: sát thương nước của gói này đã nhân theo tuyệt chiêu.</summary>
        TrialCharge? TakeCharge(out bool wasScaled)
        {
            TrialCharge? c = _charge;
            _charge = null;
            wasScaled = _scaled;
            _scaled = TrialPlan.Factor(c) != 1;
            _mobScaled = c != null && (c.Stolen > 0 || c.Shield > 0 || c.Charging && c.Trick == TrialTrick.Rally && c.Left < c.Total);
            return c;
        }

        BattleOutcomeInfo WithTrial(BattleOutcomeInfo o)
        {
            bool mobScaled = _mobScaled;
            o.Trial = TakeCharge(out bool wasScaled);
            o.Unusual = o.Trial != null && (o.Side == 0 ? wasScaled || Carded(o, o.Trial) : mobScaled || o.Trial.Struck);
            return o;
        }

        /// <summary>Sát thương nước này có thể đã được thẻ cộng: Liên Hoàn khi được thêm lượt, Tử Chiến khi cạn máu (mốc là của server, ở
        /// đây lấy nửa máu cho chắc).</summary>
        static bool Carded(BattleOutcomeInfo o, TrialCharge t) =>
            o.ExtraTurns > 0 && t.HandLevel(TrialCards.Chain) > 0 ||
            (ulong)o.Player.Hp * 2 < o.Player.MaxHp && t.HandLevel(TrialCards.LastStand) > 0;

        /// <summary>Server mở trận: thông số gói BattleStart (chỉ số, bàn) đã đổi sang mô hình của client.</summary>
        public event Action<BattleStart, BattleStartInfo>? Started;
        /// <summary>Lượt kế: true là lượt mình.</summary>
        public event Action<bool>? Turn;
        public event Action<MoveResult>? Moved;
        /// <summary>Server từ chối lời thách đấu hay nước vừa gửi (lời Notice).</summary>
        public event Action<string?>? Rejected;
        /// <summary>Server tự mở trận khi client không thách đấu (tỷ thí với NPC sau TalkNpc, spawn 0). Gọi <see cref="Challenge"/> với
        /// spawn của trận để nhận.</summary>
        public event Action<BattleStartInfo>? Offered;
        /// <summary>Trận khiêu chiến với người chơi khác vừa mở (DuelStart, game-server/docs/rules/arena.md). Như <see cref="Offered"/>:
        /// gọi <see cref="Challenge"/> với spawn 0 để nhận; lượt của đối thủ tới như lượt quái (bên 1).</summary>
        public event Action<DuelStartInfo>? DuelOffered;
        /// <summary>Server cho xem một trận khiêu chiến (WatchStart, game-server/docs/rules/arena.md#xem-trận). Như <see cref="DuelOffered"/>:
        /// gọi <see cref="Challenge"/> với spawn 0 để nhận. Mọi lượt của hai bên tới như lượt quái (chờ <see cref="RequestMobMove"/>);
        /// <see cref="Surrender"/> gửi WatchLeave.</summary>
        public event Action<WatchStartInfo>? WatchOffered;
        /// <summary>Server bỏ lượt của mình (BattleSkip): thôi nhận nước ngay, lượt kế tới sau (docs/app/battle-screen.md#số-thứ-tự-gói-trận).</summary>
        public event Action? TurnLost;
        /// <summary>Câu chat của người khác trong trận khiêu chiến đang đánh hay đang xem (game-server/docs/rules/arena.md#chat-trong-trận).</summary>
        public event Action<BattleChatLine>? Heard;

        public bool InBattle => _state == Phase.Fighting || _state == Phase.Challenging;

        /// <summary>
        /// DuelStart này là trận xếp hạng: hỏi đúng một lần lúc DuelStart tới, và câu hỏi lấy luôn ArenaMatchFound (<see cref="UseArena"/>:
        /// <see cref="IArenaRanked.TakeMatch"/>), nên không còn gói nào để lấy sau, không phụ thuộc màn nào gắn trước.
        /// Trận xếp hạng không bao giờ tự bỏ chạy: đang đánh trận khác thì bỏ qua gói (server huỷ trận vì người này đang bận); đang
        /// chờ BattleEnd của trận vừa bỏ hay chờ trả lời thách đấu thì giữ, về rảnh thì nhận (BattleStart tới trước: server đã huỷ, bỏ);
        /// chưa có màn nhận thì giữ chờ (<see cref="PendingDuel"/>) [Suy luận].
        /// </summary>
        public Func<DuelStartInfo, bool>? IsRanked;

        /// <summary>
        /// DuelStart này là trận người khác kéo mình vào, không qua lời mời (Tàn Sát của Tranh Bá Sứ Quân, docs/remake/clan-war-plan.md mục
        /// 5): như trận xếp hạng, không bao giờ tự bỏ chạy (bỏ là thua), chưa có màn nhận thì giữ chờ (<see cref="PendingDuel"/>). Hỏi một lần
        /// lúc DuelStart tới; trận xếp hạng không hỏi.
        /// </summary>
        public Func<DuelStartInfo, bool>? IsForced;

        /// <summary>
        /// Trận xếp hạng đã ghép không còn mở được ở client: DuelStart xếp hạng bị bỏ qua vì đang đánh, hay một trận quái mở (server đã
        /// huỷ trận xếp hạng). Services gắn <see cref="RemoteArenaRanked.ForgetMatch"/> để ArenaMatchFound cũ không làm một khiêu
        /// chiến tự do sau đó với cùng đối thủ trông như xếp hạng [Suy luận].
        /// </summary>
        public Action? RankedDropped;

        /// <summary>
        /// Nối với Đấu Trường xếp hạng (Services; test dùng cùng cách nối): DuelStart lấy ArenaMatchFound của đúng đối thủ ngay lúc
        /// quyết định xếp hạng hay không (mọi DuelStart đều lấy, gói cũ của đối thủ khác bị quên), trận xếp hạng bị bỏ thì quên gói.
        /// </summary>
        public void UseArena(IArenaRanked arena)
        {
            IsRanked = d => arena.TakeMatch(d.Foe.Id) != null;
            RankedDropped = arena.ForgetMatch;
        }

        /// <summary>Trận xếp hạng server đã mở, chưa nhận (màn thế giới đang ẩn lúc DuelStart tới); mở bằng <see cref="Challenge"/>
        /// spawn 0.</summary>
        public DuelStartInfo? PendingDuel => _state == Phase.Idle && _offer != null ? _duel : null;
        public BattleStartInfo? Current => _info0;

        /// <summary>Trận đang đánh (hay đang mời) là khiêu chiến: đối thủ và hai ô của lời mời; null với trận quái, NPC.</summary>
        public DuelStartInfo? Duel => _duel;

        /// <summary>
        /// <paramref name="d"/> là trận xếp hạng đang mời (hay đang đánh) của phiên này. Xét một lần lúc DuelStart tới nên vẫn đúng khi màn
        /// thế giới mời lại trận đang giữ (ArenaMatchFound đã bị lấy ở lần mời trước) [Suy luận].
        /// </summary>
        public bool IsRankedDuel(DuelStartInfo? d) => d != null && ReferenceEquals(d, _duel) && _duelRanked;

        /// <summary><paramref name="d"/> là trận đang mời (hay đang đánh) của phiên này mà màn phải mở ngay, không bỏ: xếp hạng hay bị kéo vào.</summary>
        public bool IsKeptDuel(DuelStartInfo? d) => d != null && ReferenceEquals(d, _duel) && (_duelRanked || _duelForced);

        /// <summary>Trận đang xem (hay server vừa cho xem); null khi mình đánh hay không có trận.</summary>
        public WatchStartInfo? Watching => _watch;

        /// <summary>Thách con quái <paramref name="spawn"/> (gói Mobs). Trận server đã mở sẵn (<see cref="Offered"/>) cùng spawn thì
        /// nhận luôn, không gửi gì.</summary>
        public bool Challenge(uint spawn)
        {
            if (_state == Phase.Fighting || _state == Phase.Challenging) return false;
            bool accept = _offer != null && _offer.Spawn == spawn;
            var held = accept ? new List<Action>(_held) : null;
            bool heldSkip = accept && _heldSkip;
            DuelStartInfo? duel = accept ? _duel : null;
            WatchStartInfo? watch = accept ? _watch : null;
            Reset();
            _duel = duel;
            _watch = watch;
            _before = _info();
            if (accept)
            {
                BattleStartInfo? s = _offer;
                _offer = null;
                Begin(s!);
                _held.AddRange(held);
                _heldSkip = heldSkip;
                _awaitJoin = true;
                return true;
            }
            _offer = null;
            if (!_send(Opcodes.C2S.Challenge, BattleMessages.Challenge(spawn))) return false;
            _state = Phase.Challenging;
            Wait(Opcodes.C2S.Challenge);
            return true;
        }

        /// <summary>Hoạt cảnh mở trận xong: lượt đầu (server luôn cho người chơi đi trước, nhưng đọc theo gói).
        /// <paramref name="firstTurn"/> false: lượt đầu đã qua (server bỏ lượt lúc hộp VS còn hiện, lượt kế đã báo), không báo lại.</summary>
        public void Join(bool firstTurn = true)
        {
            _awaitJoin = false;
            if (_state != Phase.Fighting || _info0 == null) return;
            bool mine = _info0.First == 0;
            // docs/app/battle-screen.md#số-thứ-tự-gói-trận: phát lại gói giữ theo thứ tự tới, rồi mới lượt đầu (sau kết quả của chúng).
            var held = _held.ToArray();
            bool skipped = _heldSkip;
            _held.Clear();
            _heldSkip = false;
            foreach (Action replay in held) replay();
            if (firstTurn && !skipped && _state == Phase.Fighting) Later(1, () => Turn?.Invoke(mine));
        }

        /// <summary>Số thứ tự gói trận mới nhất đã nhận; nước, kỹ năng, bình gửi kèm số này (docs/app/battle-screen.md#số-thứ-tự-gói-trận).</summary>
        public uint Seq => _seq;

        public bool Swap(Move m) => Act(new Sent { Op = Opcodes.C2S.BattleMove, Move = m }, BattleMessages.BattleMove(m, _seq));

        public bool UseSkill(int skill) => skill >= 0 && Act(new Sent { Op = Opcodes.C2S.BattleSkill, Skill = skill }, BattleMessages.BattleSkill((uint)skill, _seq));

        /// <summary>Dùng bình ở ô túi <paramref name="bagSlot"/> (UseItem 14, cùng gói như ngoài trận).</summary>
        public bool UseItem(int bagSlot)
        {
            if (bagSlot < 0 || !Act(new Sent { Op = Opcodes.C2S.UseItem, Slot = bagSlot }, BattleMessages.BattleUseItem(bagSlot, _seq))) return false;
            _itemSlot = bagSlot;
            return true;
        }

        /// <summary>
        /// Chat trong trận (BattleChat): chỉ gửi khi đang đánh khiêu chiến hay xếp hạng (trận quái và người xem chỉ hiện bong bóng trên máy
        /// mình). Trả false khi không gửi.
        /// </summary>
        public bool Say(string text)
        {
            if (_duel == null || _watch != null || _state != Phase.Fighting || string.IsNullOrWhiteSpace(text)) return false;
            return _send(Opcodes.C2S.BattleChat, DuelMessages.Chat(text));
        }

        /// <summary>Câu tới ngoài trận khiêu chiến (trận vừa hết, đã về Idle, đang đánh quái) thì bỏ.</summary>
        void OnHeard(BattleChatLine line)
        {
            if (line == null || _state != Phase.Fighting || (_duel == null && _watch == null)) return;
            Heard?.Invoke(line);
        }

        /// <summary>Bỏ chạy (Flee): client rời trận ngay, các gói còn lại của trận này (BattleEnd 2) bỏ qua.</summary>
        public void Surrender()
        {
            if (_state == Phase.Idle && _offer != null)
            {
                // Không nhận trận server đã mở (tỷ thí NPC, khiêu chiến): vẫn phải Flee, server đang giữ trận.
                _offer = null;
                _duel = null;
                DropHeld();
                if (StopWatching()) return;
                _send(Opcodes.C2S.Flee, BattleMessages.Flee());
                _state = Phase.Leaving;
                return;
            }
            if (_state == Phase.Idle) return;
            if (_watch != null && _state == Phase.Fighting)
            {
                Reset();
                StopWatching();
                return;
            }
            if (_state == Phase.Fighting || _state == Phase.Challenging) _send(Opcodes.C2S.Flee, BattleMessages.Flee());
            Reset();
            _state = Phase.Leaving;
        }

        /// <summary>
        /// Hết phiên (mất kết nối, đăng xuất): server đã bỏ trận đang đánh, đang xem hay đang mời cùng kết nối cũ, nên quên hết, không
        /// gửi gì. Kết nối mới bắt đầu ở <c>Idle</c>, không bị kẹt ở "đang đánh" (games/README.md#kết-nối-lại).
        /// </summary>
        public void Clear()
        {
            _heldRanked = null;
            _heldForced = false;
            Reset();
            _offer = null;
            _duel = null;
            _watch = null;
            _info0 = null;
            _before = null;
            // Gói TrialCharge tới ngay trước lúc mất kết nối không thuộc trận nào của phiên sau.
            _charge = null;
            _scaled = _mobScaled = false;
            _begun = null;
        }

        /// <summary>Thôi xem (WatchLeave, như <c>c2s/49 (tên mình, 0)</c> của game gốc): server không trả gì, gói trận còn trên đường tới lúc
        /// Idle thì bỏ, nên về Idle ngay (không chờ BattleEnd như bỏ chạy).</summary>
        bool StopWatching()
        {
            if (_watch == null) return false;
            _watch = null;
            _send(Opcodes.C2S.WatchLeave, WatchMessages.Leave());
            return true;
        }

        /// <summary>
        /// Lượt đang diễn đã cũ: sau nó server còn gửi trọn lượt khác của bên kia. Xảy ra khi game bị ngừng hay chạy chậm (app ở nền, máy
        /// ngủ) mà server vẫn bỏ lượt và cho quái đi. Màn trận tua nhanh tới khi hết cũ, chỉ diễn lượt cuối
        /// (docs/app/battle-screen.md#tua-các-lượt-dồn). Lượt thêm của quái vẫn là một lượt, không tính. Xem trận: hai bên đi liền nhau
        /// nên phải dồn từ <see cref="RemoteBattleSpec.WatchBehindTurns"/> lượt mới tua.
        /// </summary>
        public bool Behind
        {
            get
            {
                int turns = 0;
                bool result = false;
                foreach (Queued q in _mob)
                {
                    // Nhát cuối chờ BattleEnd mới diễn được: chưa có thì không tua gì.
                    if (q.Result != null && q.Result.End && _reward == null) break;
                    if (q.Result != null) result = true;
                    if (Passes(q)) turns++;
                }
                if (_watch != null) return turns >= RemoteBattleSpec.WatchBehindTurns;
                return result && _turnPassed || turns >= 2;
            }
        }

        /// <summary>Hết gói này thì lượt sang bên khác (BattleSkip cũng vậy).</summary>
        static bool Passes(Queued q) =>
            q.Result == null || !q.Result.End && (q.NextMine ?? q.Result.NextSide != q.Result.Side);

        /// <summary>Client sẵn sàng diễn lượt quái kế tiếp.</summary>
        public void RequestMobMove() => _mobWanted = true;

        public void Tick()
        {
            _now++;
            OfferHeldDuel();
            // docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời
            if (_pending && _state == Phase.Fighting && _rejectAt < 0 && _answerBy >= 0 && _now >= _answerBy) _rejectAt = _now;
            if (_rejectAt >= 0 && _now >= _rejectAt) Refuse(_rejectText, true);
            _requests.Expire();
            if (_mobWanted && _mob.Count > 0)
            {
                Queued q = _mob.Peek();
                if (q.Result == null)
                {
                    // Bỏ lượt của bên kia ngay sau một bỏ lượt khác (hai bên cùng hết giờ khi khiêu chiến, xem trận).
                    _mob.Dequeue();
                    _mobWanted = false;
                    _turnPassed = true;
                    PassTurn(q.SkipSide, q.SkipTrial);
                }
                else if (!q.Result.End || _reward != null)
                {
                    _mob.Dequeue();
                    _mobWanted = false;
                    _turnPassed = Passes(q);
                    if (!q.Result.End)
                    {
                        _afterQueued = true;
                        Later(1, () => AfterQueued(q));
                    }
                    Moved?.Invoke(q.Result);
                }
            }
            for (int i = 0; i < _due.Count; i++)
            {
                if (_due[i].at > _now) continue;
                Action run = _due[i].run;
                _due.RemoveAt(i--);
                run();
            }
        }

        bool Act(Sent act, byte[] payload)
        {
            if (_state != Phase.Fighting || _pending) return false;
            if (!_send(act.Op, payload)) return false;
            act.Seq = _seq;
            _sent = act;
            _pending = true;
            _answerBy = _now + RemoteBattleSpec.AnswerWaitTicks;
            Wait(act.Op);
            return true;
        }

        /// <summary>Server của kết nối này báo từ chối bằng gói Refused.</summary>
        bool Explicit => _protocol() >= Opcodes.RefusedProtocol;

        /// <summary>Vừa gửi yêu cầu <paramref name="opcode"/> (mỗi lúc chỉ chờ một yêu cầu): chờ Refused của nó khi server có gói đó.</summary>
        void Wait(int opcode)
        {
            _requests.Clear();
            if (Explicit) _requests.Sent(opcode);
        }

        /// <summary>
        /// Thôi chờ yêu cầu đang chờ và báo <see cref="Rejected"/>: trả lượt lại, hay đóng hộp VS. <paramref name="mayArrive"/>: chỉ là
        /// đoán (hết hạn chờ, Notice của server cũ), server có thể đã đi nước đó: nhớ nước để nhận ra kết quả muộn của nó. Refused của
        /// server thì nước chắc chắn không được đi.
        /// </summary>
        void Refuse(string? text, bool mayArrive)
        {
            bool waiting = _pending && _state == Phase.Fighting;
            _rejectAt = -1;
            _rejectText = null;
            _requests.Clear();
            if (waiting)
            {
                _pending = false;
                _itemSlot = -1;
                _lost = mayArrive ? _sent : null;
                _sent = null;
                Rejected?.Invoke(text);
            }
            else if (_state == Phase.Challenging)
            {
                _state = Phase.Idle;
                Rejected?.Invoke(text);
            }
        }

        /// <summary>Refused của server: chỉ là lời từ chối khi đúng opcode của yêu cầu đang chờ (lời là Notice ngay trước).</summary>
        void OnRefused(int opcode, string text)
        {
            bool move = _pending && _state == Phase.Fighting && _sent != null && _sent.Op == opcode;
            bool challenge = _state == Phase.Challenging && opcode == Opcodes.C2S.Challenge;
            if (move || challenge) Refuse(text, false);
        }

        /// <summary>
        /// Lời thách đấu quá <see cref="RemoteBattleSpec.AnswerWaitTicks"/> tick không có BattleStart hay Refused: đóng hộp VS thay vì chờ
        /// mãi. Nước đi có hạn riêng (<see cref="_answerBy"/>, cùng số tick).
        /// </summary>
        void OnNoAnswer(int opcode)
        {
            if (_state == Phase.Challenging && opcode == Opcodes.C2S.Challenge) Refuse(RemoteBattleSpec.NoAnswer, true);
        }

        void Reset()
        {
            _due.Clear();
            _mob.Clear();
            _pending = _mobWanted = _afterQueued = _turnPassed = false;
            _sent = _lost = null;
            _rejectAt = -1;
            _answerBy = -1;
            _rejectText = null;
            _requests.Clear();
            _final = null;
            _reward = null;
            _rewardOpen = false;
            _itemSlot = -1;
            _bonus = 0;
            _seq = 0;
            DropHeld();
            _awaitJoin = false;
            _state = Phase.Idle;
        }

        /// <summary>Đã rảnh: mời nhận trận xếp hạng / bị kéo vào đang giữ. Gọi ngay khi trận trước hết (không chờ nhịp kế), để các gói
        /// của trận đang giữ tới sau đó được giữ cho trận ấy chứ không rơi vào trận vừa hết.</summary>
        void OfferHeldDuel()
        {
            if (_heldRanked == null || _state != Phase.Idle) return;
            DuelStartInfo held = _heldRanked;
            bool forced = _heldForced;
            _heldRanked = null;
            _heldForced = false;
            OnDuelStart(held, !forced, forced);
        }

        void Begin(BattleStartInfo s)
        {
            _info0 = s;
            _state = Phase.Fighting;
            BattleStart start = _begun = BattleWireMapper.ToStart(s);
            Later(0, () => Started?.Invoke(start, s));
        }

        void OnStart(BattleStartInfo s)
        {
            // Trận quái mở sau trận xếp hạng đang giữ: server đã huỷ trận xếp hạng (không ai ở hai trận một lúc).
            _heldRanked = null;
            _heldForced = false;
            RankedDropped?.Invoke();
            if (_state != Phase.Leaving)
            {
                _duel = null;
                _watch = null;
            }
            switch (_state)
            {
                case Phase.Challenging:
                    // Trả lời thách đấu, cả khi một Notice (của việc khác) đang chờ hết hạn để tính là từ chối.
                    _rejectAt = -1;
                    _rejectText = null;
                    _requests.Clear();
                    Begin(s);
                    break;
                case Phase.Leaving:
                    // Đã bỏ chạy lúc còn chờ: trận mở muộn thì bỏ chạy luôn.
                    _send(Opcodes.C2S.Flee, BattleMessages.Flee());
                    break;
                case Phase.Idle:
                    _offer = s;
                    DropHeld();
                    if (Offered != null) Offered(s);
                    else Surrender();
                    break;
            }
        }

        // Server chỉ mở khiêu chiến cho người không ở trong trận; lúc đang chờ thách đấu quái thì trận quái mở sau sẽ bị từ chối, nên
        // khiêu chiến cũng chỉ nhận ở Idle (còn lại thì bỏ chạy như trận mở muộn).
        void OnDuelStart(DuelStartInfo d, bool? knownRanked = null, bool knownForced = false)
        {
            // Trận đang giữ (_heldRanked) đã biết loại: không hỏi lại (ArenaMatchFound có thể đã bị quên lúc đó).
            bool ranked = knownRanked ?? (IsRanked != null && IsRanked(d));
            bool forced = !ranked && (knownRanked == null ? IsForced != null && IsForced(d) : knownForced);
            if (_state != Phase.Idle)
            {
                // Trận xếp hạng (hay bị kéo vào) tới giữa trận khác: không Flee (Flee lúc đó là bỏ trận quái đang đánh); xếp hạng tới lúc
                // đang đánh thì server tự huỷ trận tới, chưa đánh (vừa bỏ trận trước, đang chờ trả lời thách đấu) thì giữ tới khi rảnh.
                // Bị kéo vào lúc client còn "đang đánh": server chỉ kéo người đã hết trận, nên trận client đang giữ đã hết ở server
                // (BattleEnd còn chờ hộp VS, hay tới ngay sau); giữ trận mới tới khi trận cũ hết, không thì mất trận và thua vì lỡ lượt.
                if (!ranked && !forced) _send(Opcodes.C2S.Flee, BattleMessages.Flee());
                else if (_state != Phase.Fighting || forced)
                {
                    _heldRanked = d;
                    _heldForced = forced;
                }
                else if (ranked) RankedDropped?.Invoke();
                return;
            }
            _duel = d;
            _duelRanked = ranked;
            _duelForced = forced;
            _watch = null;
            _offer = d.Battle;
            DropHeld();
            if (DuelOffered != null) DuelOffered(d);
            else if (!ranked && !forced) Surrender();
        }

        // Server chỉ cho xem khi mình không đánh, không xem trận khác. Đang có trận (chưa kịp về Idle) thì thôi xem luôn.
        void OnWatchStart(WatchStartInfo w)
        {
            if (_state != Phase.Idle)
            {
                _send(Opcodes.C2S.WatchLeave, WatchMessages.Leave());
                return;
            }
            _duel = null;
            _watch = w;
            _offer = w.Battle;
            DropHeld();
            if (WatchOffered != null) WatchOffered(w);
            else Surrender();
        }

        void OnOutcome(BattleOutcomeInfo o)
        {
            if (o == null || Held(() => OnOutcome(o)) || _state != Phase.Fighting) return;
            _seq = o.Seq;
            MoveResult r = BattleWireMapper.Result(o);
            CountBonus(r);
            // Xem trận: cả hai bên là người khác, diễn từng lượt khi client hỏi như lượt quái.
            if (r.Side == 0 && _watch == null)
            {
                LateAnswer(r, o.Seq);
                Answered();
                _turnPassed = false;
                if (r.End) _final = r;
                else
                {
                    Later(1, () => Moved?.Invoke(r));
                    Later(2, () => GiveTurn(r));
                }
                return;
            }
            _lost = null;
            _mob.Enqueue(new Queued { Result = r });
        }

        void OnItem(BattleItemInfo it)
        {
            if (Held(() => OnItem(it)) || _state != Phase.Fighting) return;
            _seq = it.Seq;
            int slot = _itemSlot;
            if (it.Side != 0 || _watch != null) _lost = null;
            else if (LateAnswer(new MoveResult { ItemUsed = true }, it.Seq) is Sent late) slot = late.Slot;
            Answered();
            if (it.Side == 0) _turnPassed = false;
            MoveResult r = BattleWireMapper.ItemResult(it, slot);
            _itemSlot = -1;
            // Không có byte "bên đi tiếp": dùng bình tốn một lượt (game-server/docs/rules/battle.md#thêm-lượt): còn lượt thêm thì bớt một
            // và đi tiếp, hết thì chuyển lượt; trận tính giờ lượt luôn của mình.
            bool timed = _info0 != null && _info0.Kind == BattleFlowSpec.TimedKind;
            bool keep = timed || _bonus > 0;
            _bonus = keep && !timed ? _bonus - 1 : 0;
            bool mine = keep == (it.Side == 0);
            // Bình của đối thủ sau các nước còn chờ diễn của họ: diễn sau các nước đó.
            if (it.Side != 0 && QueueBusy)
            {
                _mob.Enqueue(new Queued { Result = r, NextMine = mine });
                return;
            }
            // Bình của bên kia (hay bên 0 khi xem trận) diễn ngay là câu trả lời cho lời hỏi lượt đang treo: lượt kế client hỏi lại.
            if (it.Side != 0 || _watch != null) _mobWanted = false;
            Later(1, () => Moved?.Invoke(r));
            Later(2, () => Turn?.Invoke(mine));
        }

        /// <summary>Đếm lượt thêm sau một nước như <c>Battle::end_turn</c>: cộng lượt thêm của nước, đi tiếp thì bớt một, chuyển lượt (hay
        /// hết trận, trận tính giờ) thì không còn.</summary>
        void CountBonus(MoveResult r)
        {
            bool timed = _info0 != null && _info0.Kind == BattleFlowSpec.TimedKind;
            _bonus = r.End || timed || r.NextSide != r.Side ? 0 : Math.Max(0, _bonus + r.ExtraTurns - 1);
        }

        // game-server/docs/rules/battle.md#trận-tính-giờ: đòn theo đồng hồ tới bất cứ lúc nào, cả khi nước của mình đang chờ.
        void OnBlow(BattleBlowInfo b)
        {
            if (b == null || Held(() => OnBlow(b)) || _state != Phase.Fighting) return;
            MoveResult r = BattleWireMapper.BlowResult(b);
            if (r.End) _final = r;
            // Sau các kết quả server gửi trước nó (Later(1) của nước, bình), đúng thứ tự gói.
            else Later(1, () => Moved?.Invoke(r));
        }

        // docs/app/battle-screen.md#số-thứ-tự-gói-trận
        void OnSkip((int side, uint seq) s, TrialCharge? trial)
        {
            if (Held(() => OnSkip(s, trial)))
            {
                _heldSkip = true;
                return;
            }
            if (_state != Phase.Fighting) return;
            _seq = s.seq;
            _bonus = 0;
            // Lượt hết trước khi server đi nước đã tự tính là bị từ chối: nước đó đúng là không được đi.
            _lost = null;
            // Còn lượt của bên kia chưa diễn (app vừa ở nền): bỏ lượt tới sau chúng, lượt mình chưa từng mở nên không có TurnLost.
            if (QueueBusy && !_pending)
            {
                _mob.Enqueue(new Queued { SkipSide = s.side, SkipTrial = trial });
                return;
            }
            _turnPassed = false;
            if (s.side == 0 && _watch == null) TurnLost?.Invoke();
            if (_pending)
            {
                _pending = false;
                _sent = null;
                _itemSlot = -1;
                _rejectAt = -1;
                _rejectText = null;
                Rejected?.Invoke(null);
            }
            PassTurn(s.side, trial);
        }

        void OnEnd(BattleEndInfo e)
        {
            if (_state == Phase.Leaving)
            {
                _state = Phase.Idle;
                OfferHeldDuel();
                return;
            }
            if (Held(() => OnEnd(e))) return;
            if (_state != Phase.Fighting) return;
            bool won = e.Result == BattleEndInfo.Won;
            _reward = BattleWireMapper.Reward(e, _before);
            // Người xem không nhận CharacterInfo sau trận (không có thưởng).
            _rewardOpen = _watch == null;
            MoveResult? last = _final;
            if (last == null)
                foreach (Queued q in _mob)
                    if (q.Result != null && q.Result.End) last = q.Result;
            if (last == null)
            {
                // Hết trận không qua lượt cuối (vd. bị đá khỏi trận): một kết quả rỗng để client diễn cảnh hết trận.
                last = new MoveResult { Side = 0, End = true, Aborted = true };
                _final = last;
            }
            foreach (UnitChange u in last.Units)
                if (u.Id == BattleWireMapper.PlayerId && u.Hp != UnitChange.Same) _reward.Now.Hp = u.Hp;
            last.End = true;
            last.Won = won;
            last.Reward = _reward;
            if (_final == last)
            {
                _final = null;
                Later(1, () => Moved?.Invoke(last));
            }
            _state = Phase.Idle;
            Answered();
            OfferHeldDuel();
        }

        void DropHeld()
        {
            _held.Clear();
            _heldSkip = false;
        }

        // docs/app/battle-screen.md#số-thứ-tự-gói-trận
        bool Held(Action replay)
        {
            if (!_awaitJoin && (_state != Phase.Idle || _offer == null)) return false;
            _held.Add(replay);
            return true;
        }

        // Kết quả nước đi đã về: thôi chờ, Notice tới trong lúc chờ là của việc khác.
        void Answered()
        {
            _pending = false;
            _sent = null;
            _rejectAt = -1;
            _answerBy = -1;
            _rejectText = null;
            _requests.Clear();
        }

        /// <summary>
        /// Server cũ hơn <see cref="Opcodes.RefusedProtocol"/> từ chối chỉ bằng Notice: đoán theo hạn chờ như trước. Xoá hàm này,
        /// <see cref="_rejectText"/> và <see cref="RemoteBattleSpec.RejectWaitTicks"/> khi <see cref="Opcodes.MinServerProtocol"/> lên
        /// tới <see cref="Opcodes.RefusedProtocol"/>.
        /// </summary>
        void OnNotice(string text)
        {
            if (Explicit) return;
            // Đang chờ trả lời thách đấu: Notice của việc khác (thư thưởng boss, Hiệu triệu, công thành) cũng tới lúc này, nên như lúc chờ
            // kết quả nước: chỉ là từ chối khi BattleStart không về trong hạn chờ (từ chối ngay thì BattleStart tới sau thành trận server
            // tự mở, màn thế giới đang có hộp VS sẽ bỏ chạy, mất EXP).
            if ((_state == Phase.Challenging || (_state == Phase.Fighting && _pending)) && _rejectAt < 0)
            {
                _rejectAt = _now + RemoteBattleSpec.RejectWaitTicks;
                _rejectText = text;
            }
        }

        // CharacterInfo tới sau BattleEnd: chỉ số mới (cấp, EXP, HP, thanh vàng) cho hộp kết quả.
        void OnCharacter(CharacterInfo c)
        {
            if (!_rewardOpen || _reward == null || c == null) return;
            _rewardOpen = false;
            BattleWireMapper.Settle(_reward, c);
        }

        /// <summary>
        /// Kết quả bên 0 (seq <paramref name="seq"/>) là kết quả muộn của nước client đã tự tính là bị từ chối (<see cref="_lost"/>):
        /// server đã đi nước đó, nên nước gửi sau (cùng seq cũ) bị bỏ: báo <see cref="Rejected"/> cho nước đó; kết quả muộn tới client lúc
        /// không chờ gì, <c>BattleFlow</c> diễn nó như một nước đã tới (docs/app/battle-screen.md#số-thứ-tự-gói-trận). Nước gửi sau cũng
        /// khớp kết quả (cùng nước) thì là kết quả của nó. Luôn quên <see cref="_lost"/>: gói có seq kế đã tới. Trả nước của kết quả muộn,
        /// null khi không phải.
        /// </summary>
        Sent? LateAnswer(MoveResult r, uint seq)
        {
            Sent? lost = _lost;
            _lost = null;
            if (lost == null || seq != lost.Seq + 1 || !lost.Answers(r)) return null;
            if (_pending && _sent != null && _sent.Answers(r)) return null;
            if (_pending)
            {
                _pending = false;
                _sent = null;
                _itemSlot = -1;
                _rejectAt = -1;
                _rejectText = null;
                Rejected?.Invoke(null);
            }
            return lost;
        }

        void GiveTurn(MoveResult r)
        {
            if (r.End || r.NextSide < 0) return;
            Turn?.Invoke(r.NextSide == 0);
        }

        /// <summary>Kết quả của bên kia vừa diễn: BattleSkip xếp ngay sau nó thì bỏ lượt đó (lượt kế đã hết giờ ở server), không thì trao lượt.</summary>
        void AfterQueued(Queued q)
        {
            _afterQueued = false;
            // Không xét _state: BattleEnd có thể tới trước tick này (quái kết liễu ở lượt thêm), lượt kế vẫn phải trao để client hỏi
            // và diễn kết quả cuối đang giữ (như GiveTurn).
            if (_mob.Count > 0 && _mob.Peek().Result == null)
            {
                Queued skip = _mob.Dequeue();
                PassTurn(skip.SkipSide, skip.SkipTrial);
                return;
            }
            if (q.NextMine.HasValue) Turn?.Invoke(q.NextMine.Value);
            else GiveTurn(q.Result!);
        }

        /// <summary>Còn gói của bên kia chưa diễn, hay vừa nhả một kết quả mà chưa trao lượt kế: gói mới phải xếp sau.</summary>
        bool QueueBusy => _mob.Count > 0 || _afterQueued;

        /// <summary>
        /// Bên <paramref name="side"/> mất lượt: lượt sang bên kia ở tick sau. Lời hỏi lượt quái (đối thủ, người đang xem) còn treo là của
        /// lượt vừa bỏ: bỏ luôn, không thì nước kế của bên kia nhả ngay khi tới, trước khi client hỏi.
        /// </summary>
        void PassTurn(int side, TrialCharge? trial)
        {
            _mobWanted = false;
            Later(1, () =>
            {
                if (trial != null && _begun != null) _begun.Trial = trial;
                Turn?.Invoke(side != 0);
            });
        }

        void Later(int ticks, Action run) => _due.Add((_now + ticks, run));
    }
}
