using System;
using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Skills;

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
    /// <item>Server từ chối (chỉ gửi Notice) khi đang chờ kết quả một nước: <see cref="Rejected"/> để client trả lượt lại. Notice tới lúc
    /// chờ chỉ tính là từ chối khi kết quả không về trong <see cref="RemoteBattleSpec.RejectWaitTicks"/> tick (Notice khác cũng tới giữa
    /// trận).</item>
    /// </list>
    /// Chạy trên luồng gọi Pump và Tick (luồng chính).
    /// </summary>
    public sealed class RemoteBattle
    {
        public const string PlayerId = "player", MobId = "mob";
        const int Idle = 0, Challenging = 1, Fighting = 2, Leaving = 3;

        readonly Func<int, byte[], bool> _send;
        readonly Func<CharacterInfo> _info;
        readonly List<(int at, Action run)> _due = new List<(int, Action)>();
        readonly Queue<MoveResult> _mob = new Queue<MoveResult>();
        readonly List<Action> _held = new List<Action>();
        int _state, _now, _itemSlot = -1, _rejectAt = -1;
        /// <summary>Lượt thêm còn lại của bên đang đi, đếm như <c>Battle::bonus</c> của server (BattleItem không có byte bên đi tiếp).</summary>
        int _bonus;
        uint _seq;
        string _rejectText;
        bool _pending, _mobWanted, _rewardOpen;
        BattleStartInfo _offer, _info0;
        CharacterInfo _before;
        MoveResult _final;
        BattleReward _reward;

        public RemoteBattle(NetClient net, Func<CharacterInfo> info) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send, info) { }

        public RemoteBattle(PacketRouter r, Func<int, byte[], bool> send, Func<CharacterInfo> info)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _info = info ?? (() => null);
            r.On(Opcodes.S2C.BattleStart, f => OnStart(BattleMessages.Start(f.Payload)));
            r.On(Opcodes.S2C.BattleTurn, f => OnOutcome(BattleMessages.Turn(f.Payload)));
            r.On(Opcodes.S2C.BattleCast, f => OnOutcome(BattleMessages.Cast(f.Payload)));
            r.On(Opcodes.S2C.BattleItem, f => OnItem(BattleMessages.Item(f.Payload)));
            r.On(Opcodes.S2C.BattleSkip, f => OnSkip(BattleMessages.Skip(f.Payload)));
            r.On(Opcodes.S2C.BattleBlow, f => OnBlow(BattleMessages.Blow(f.Payload)));
            r.On(Opcodes.S2C.BattleEnd, f => OnEnd(BattleMessages.End(f.Payload)));
            r.On(Opcodes.S2C.Notice, f => OnNotice(WorldMessages.Notice(f.Payload)));
            r.On(Opcodes.S2C.CharacterInfo, f => OnCharacter(CharacterMessages.Info(f.Payload)));
        }

        /// <summary>Server mở trận: thông số gói BattleStart (chỉ số, bàn) đã đổi sang mô hình của client.</summary>
        public event Action<BattleStart, BattleStartInfo> Started;
        /// <summary>Lượt kế: true là lượt mình.</summary>
        public event Action<bool> Turn;
        public event Action<MoveResult> Moved;
        /// <summary>Server từ chối lời thách đấu hay nước vừa gửi (lời Notice).</summary>
        public event Action<string> Rejected;
        /// <summary>Server tự mở trận khi client không thách đấu (tỷ thí với NPC sau TalkNpc, spawn 0). Gọi <see cref="Challenge"/> với
        /// spawn của trận để nhận.</summary>
        public event Action<BattleStartInfo> Offered;
        /// <summary>Server bỏ lượt của mình (BattleSkip): thôi nhận nước ngay, lượt kế tới sau (docs/app/battle-screen.md#số-thứ-tự-gói-trận).</summary>
        public event Action TurnLost;

        public bool InBattle => _state == Fighting || _state == Challenging;
        public BattleStartInfo Current => _info0;

        /// <summary>Thách con quái <paramref name="spawn"/> (gói Mobs). Trận server đã mở sẵn (<see cref="Offered"/>) cùng spawn thì
        /// nhận luôn, không gửi gì.</summary>
        public bool Challenge(uint spawn)
        {
            if (_state == Fighting || _state == Challenging) return false;
            bool accept = _offer != null && _offer.Spawn == spawn;
            var held = accept ? new List<Action>(_held) : null;
            Reset();
            _before = _info();
            if (accept)
            {
                BattleStartInfo s = _offer;
                _offer = null;
                Begin(s);
                _held.AddRange(held);
                return true;
            }
            _offer = null;
            if (!_send(Opcodes.C2S.Challenge, BattleMessages.Challenge(spawn))) return false;
            _state = Challenging;
            return true;
        }

        /// <summary>Hoạt cảnh mở trận xong: lượt đầu (server luôn cho người chơi đi trước, nhưng đọc theo gói).</summary>
        public void Join()
        {
            if (_state != Fighting || _info0 == null) return;
            bool mine = _info0.First == 0;
            Later(1, () => Turn?.Invoke(mine));
            // docs/app/battle-screen.md#số-thứ-tự-gói-trận
            var held = _held.ToArray();
            _held.Clear();
            foreach (Action replay in held) replay();
        }

        /// <summary>Số thứ tự gói trận mới nhất đã nhận; nước, kỹ năng, bình gửi kèm số này (docs/app/battle-screen.md#số-thứ-tự-gói-trận).</summary>
        public uint Seq => _seq;

        public bool Swap(Move m) => Act(Opcodes.C2S.BattleMove, BattleMessages.BattleMove(m, _seq));

        public bool UseSkill(int skill) => skill >= 0 && Act(Opcodes.C2S.BattleSkill, BattleMessages.BattleSkill((uint)skill, _seq));

        /// <summary>Dùng bình ở ô túi <paramref name="bagSlot"/> (UseItem 14, cùng gói như ngoài trận).</summary>
        public bool UseItem(int bagSlot)
        {
            if (bagSlot < 0 || !Act(Opcodes.C2S.UseItem, BattleMessages.BattleUseItem(bagSlot, _seq))) return false;
            _itemSlot = bagSlot;
            return true;
        }

        /// <summary>Bỏ chạy (Flee): client rời trận ngay, các gói còn lại của trận này (BattleEnd 2) bỏ qua.</summary>
        public void Surrender()
        {
            if (_state == Idle && _offer != null)
            {
                // Không nhận trận server đã mở (tỷ thí NPC): vẫn phải Flee, server đang giữ trận.
                _offer = null;
                _held.Clear();
                _send(Opcodes.C2S.Flee, BattleMessages.Flee());
                _state = Leaving;
                return;
            }
            if (_state == Idle) return;
            if (_state == Fighting || _state == Challenging) _send(Opcodes.C2S.Flee, BattleMessages.Flee());
            Reset();
            _state = Leaving;
        }

        /// <summary>Client sẵn sàng diễn lượt quái kế tiếp.</summary>
        public void RequestMobMove() => _mobWanted = true;

        public void Tick()
        {
            _now++;
            if (_rejectAt >= 0 && _now >= _rejectAt)
            {
                string text = _rejectText;
                bool waiting = _pending && _state == Fighting;
                _rejectAt = -1;
                _rejectText = null;
                if (waiting)
                {
                    _pending = false;
                    _itemSlot = -1;
                    Rejected?.Invoke(text);
                }
            }
            if (_mobWanted && _mob.Count > 0)
            {
                MoveResult r = _mob.Peek();
                if (!r.End || _reward != null)
                {
                    _mob.Dequeue();
                    _mobWanted = false;
                    Moved?.Invoke(r);
                    if (!r.End) Later(1, () => GiveTurn(r));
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

        bool Act(int opcode, byte[] payload)
        {
            if (_state != Fighting || _pending) return false;
            if (!_send(opcode, payload)) return false;
            _pending = true;
            return true;
        }

        void Reset()
        {
            _due.Clear();
            _mob.Clear();
            _pending = _mobWanted = false;
            _rejectAt = -1;
            _rejectText = null;
            _final = null;
            _reward = null;
            _rewardOpen = false;
            _itemSlot = -1;
            _bonus = 0;
            _seq = 0;
            _held.Clear();
            _state = Idle;
        }

        void Begin(BattleStartInfo s)
        {
            _info0 = s;
            _state = Fighting;
            BattleStart start = ToStart(s);
            Later(0, () => Started?.Invoke(start, s));
        }

        void OnStart(BattleStartInfo s)
        {
            switch (_state)
            {
                case Challenging:
                    Begin(s);
                    break;
                case Leaving:
                    // Đã bỏ chạy lúc còn chờ: trận mở muộn thì bỏ chạy luôn.
                    _send(Opcodes.C2S.Flee, BattleMessages.Flee());
                    break;
                case Idle:
                    _offer = s;
                    _held.Clear();
                    if (Offered != null) Offered(s);
                    else Surrender();
                    break;
            }
        }

        void OnOutcome(BattleOutcomeInfo o)
        {
            if (o == null || Held(() => OnOutcome(o)) || _state != Fighting) return;
            _seq = o.Seq;
            MoveResult r = Result(o);
            CountBonus(r);
            if (r.Side == 0)
            {
                Answered();
                if (r.End) _final = r;
                else
                {
                    Later(1, () => Moved?.Invoke(r));
                    Later(2, () => GiveTurn(r));
                }
                return;
            }
            _mob.Enqueue(r);
        }

        void OnItem(BattleItemInfo it)
        {
            if (Held(() => OnItem(it)) || _state != Fighting) return;
            _seq = it.Seq;
            Answered();
            var r = new MoveResult { Side = it.Side, Item = it.Side == 0 ? _itemSlot : -1, Skill = 0 };
            r.Units.Add(new UnitChange(it.Side == 0 ? PlayerId : MobId, UnitChange.Same, (int)it.Player.Hp, (int)it.Player.Mp, (int)it.Player.Rage));
            _itemSlot = -1;
            // Không có byte "bên đi tiếp": dùng bình tốn một lượt (game-server/docs/rules/battle.md#thêm-lượt): còn lượt thêm thì bớt một
            // và đi tiếp, hết thì chuyển lượt; trận tính giờ lượt luôn của mình.
            bool timed = _info0 != null && _info0.Kind == RemoteBattleSpec.TimedKind;
            bool keep = timed || _bonus > 0;
            _bonus = keep && !timed ? _bonus - 1 : 0;
            Later(1, () => Moved?.Invoke(r));
            Later(2, () => Turn?.Invoke(keep == (it.Side == 0)));
        }

        /// <summary>Đếm lượt thêm sau một nước như <c>Battle::end_turn</c>: cộng lượt thêm của nước, đi tiếp thì bớt một, chuyển lượt (hay
        /// hết trận, trận tính giờ) thì không còn.</summary>
        void CountBonus(MoveResult r)
        {
            bool timed = _info0 != null && _info0.Kind == RemoteBattleSpec.TimedKind;
            _bonus = r.End || timed || r.NextSide != r.Side ? 0 : Math.Max(0, _bonus + r.ExtraTurns - 1);
        }

        // game-server/docs/rules/battle.md#trận-tính-giờ: đòn theo đồng hồ tới bất cứ lúc nào, cả khi nước của mình đang chờ.
        void OnBlow(BattleBlowInfo b)
        {
            if (b == null || Held(() => OnBlow(b)) || _state != Fighting) return;
            MoveResult r = BlowResult(b);
            if (r.End) _final = r;
            // Sau các kết quả server gửi trước nó (Later(1) của nước, bình), đúng thứ tự gói.
            else Later(1, () => Moved?.Invoke(r));
        }

        /// <summary>Đổi BattleBlow sang <see cref="MoveResult"/> (bên quái, <see cref="MoveResult.Blow"/>).</summary>
        public static MoveResult BlowResult(BattleBlowInfo b)
        {
            bool end = b.Next == BattleOutcomeInfo.Over;
            var r = new MoveResult
            {
                Side = 1,
                Blow = true,
                End = end,
                NextSide = end ? -1 : b.Next,
                NextMs = b.NextSeconds * BattleClockSpec.SecondMs,
                ColorFlag = b.Missed ? BattleFighterSpec.Flags.Miss
                    : b.Blocked ? BattleFighterSpec.Flags.Block
                    : b.Crit ? BattleFighterSpec.Flags.Heavy : 0,
            };
            r.Units.Add(new UnitChange(MobId, (int)b.Damage, (int)b.Mob.Hp, (int)b.Mob.Mp, (int)b.Mob.Rage));
            r.Units.Add(new UnitChange(PlayerId, UnitChange.Same, (int)b.Player.Hp, (int)b.Player.Mp, (int)b.Player.Rage));
            return r;
        }

        // docs/app/battle-screen.md#số-thứ-tự-gói-trận
        void OnSkip((int side, uint seq) s)
        {
            if (Held(() => OnSkip(s)) || _state != Fighting) return;
            _seq = s.seq;
            _bonus = 0;
            if (s.side == 0) TurnLost?.Invoke();
            if (_pending)
            {
                _pending = false;
                _itemSlot = -1;
                _rejectAt = -1;
                _rejectText = null;
                Rejected?.Invoke(null);
            }
            Later(1, () => Turn?.Invoke(s.side != 0));
        }

        void OnEnd(BattleEndInfo e)
        {
            if (_state == Leaving)
            {
                _state = Idle;
                return;
            }
            if (Held(() => OnEnd(e))) return;
            if (_state != Fighting) return;
            bool won = e.Result == BattleEndInfo.Won;
            _reward = Reward(e, _before);
            _rewardOpen = true;
            MoveResult last = _final;
            if (last == null)
                foreach (MoveResult m in _mob)
                    if (m.End) last = m;
            if (last == null)
            {
                // Hết trận không qua lượt cuối (vd. bị đá khỏi trận): một kết quả rỗng để client diễn cảnh hết trận.
                last = new MoveResult { Side = 0, End = true, Aborted = true };
                _final = last;
            }
            foreach (UnitChange u in last.Units)
                if (u.Id == PlayerId && u.Hp != UnitChange.Same) _reward.Now.Hp = u.Hp;
            last.End = true;
            last.Won = won;
            last.Reward = _reward;
            if (_final == last)
            {
                _final = null;
                Later(1, () => Moved?.Invoke(last));
            }
            _state = Idle;
            Answered();
        }

        // docs/app/battle-screen.md#số-thứ-tự-gói-trận
        bool Held(Action replay)
        {
            if (_state != Idle || _offer == null) return false;
            _held.Add(replay);
            return true;
        }

        // Kết quả nước đi đã về: thôi chờ, Notice tới trong lúc chờ là của việc khác.
        void Answered()
        {
            _pending = false;
            _rejectAt = -1;
            _rejectText = null;
        }

        void OnNotice(string text)
        {
            if (_state == Challenging)
            {
                _state = Idle;
                Rejected?.Invoke(text);
                return;
            }
            if (_state == Fighting && _pending && _rejectAt < 0)
            {
                _rejectAt = _now + RemoteBattleSpec.RejectWaitTicks;
                _rejectText = text;
            }
        }

        // CharacterInfo tới sau BattleEnd: chỉ số mới (cấp, EXP, HP) cho hộp kết quả.
        void OnCharacter(CharacterInfo c)
        {
            if (!_rewardOpen || _reward == null || c == null) return;
            _rewardOpen = false;
            _reward.Now = Stats(c);
        }

        void GiveTurn(MoveResult r)
        {
            if (r.End || r.NextSide < 0) return;
            Turn?.Invoke(r.NextSide == 0);
        }

        void Later(int ticks, Action run) => _due.Add((_now + ticks, run));

        /// <summary>Đổi BattleStart của server sang <see cref="BattleStart"/>; tên, cấp, ngoại hình, kỹ năng, túi của người chơi và hình
        /// của quái do lớp gọi điền thêm.</summary>
        public static BattleStart ToStart(BattleStartInfo s)
        {
            var b = new BattleStart
            {
                Uuid = s.Spawn.ToString(System.Globalization.CultureInfo.InvariantCulture),
                Board = (short[])s.Board.Clone(),
                TurnSeconds = s.TurnSeconds,
                PlayerFirst = s.First == 0,
                Kind = s.Kind,
            };
            b.Player.Id = PlayerId;
            Fill(b.Player, s.Player);
            b.Opponent.Id = MobId;
            b.Opponent.Name = s.Name;
            b.Opponent.Level = s.Level;
            b.Opponent.Element = s.Element;
            b.Opponent.Sprite = s.Sprite;
            b.Opponent.IsMob = true;
            Fill(b.Opponent, s.Mob);
            MobSkills(b.Opponent);
            return b;
        }

        // game-server/docs/rules/battle.md#quái-dùng-kỹ-năng
        /// <summary>
        /// Kỹ năng của quái theo luật mặc định của server: mọi kỹ năng cùng hệ, cấp <see cref="RemoteBattleSpec.MobSkillLevel"/>
        /// (quái khai <c>skills</c> riêng trong world.toml thì khác: gói BattleStart không gửi). Tự đánh dùng để đoán đòn kỹ năng của quái
        /// (<c>AutoAi.MobSkill</c>); thiếu thì tự đánh tưởng quái chỉ đánh kiếm và không uống bình máu kịp.
        /// </summary>
        static void MobSkills(Fighter f)
        {
            if (Array.IndexOf(BattleSkillSpec.Elements, f.Element) < 0) return;
            f.Skills = new int[SkillTreeSpec.Slots];
            f.SkillLevels = new int[SkillTreeSpec.Slots];
            for (int i = 0; i < SkillTreeSpec.Slots; i++)
            {
                f.Skills[i] = f.Element * BattleSkillSpec.Stride + i;
                f.SkillLevels[i] = RemoteBattleSpec.MobSkillLevel;
            }
        }

        static void Fill(Fighter f, BattleSideInfo s)
        {
            f.Hp = (int)s.Hp;
            f.HpMax = (int)s.MaxHp;
            f.Mana = (int)s.Mp;
            f.ManaMax = (int)s.MaxMp;
            f.Power = (int)s.Rage;
            f.PowerMax = RemoteBattleSpec.RageFull;
        }

        /// <summary>Đổi BattleTurn / BattleCast sang <see cref="MoveResult"/>; <see cref="MoveResult.NextSide"/> giữ bên đi tiếp.</summary>
        public static MoveResult Result(BattleOutcomeInfo o)
        {
            var r = new MoveResult
            {
                Side = o.Side,
                Refill = (short[])o.Spawns.Clone(),
                Reshuffle = o.Reshuffled != null ? (short[])o.Reshuffled.Clone() : null,
                ExtraTurns = o.ExtraTurns,
                End = o.Next == BattleOutcomeInfo.Over,
                NextSide = o.Next == BattleOutcomeInfo.Over ? -1 : o.Next,
                ColorFlag = o.Missed ? BattleFighterSpec.Flags.Miss
                    : o.Blocked ? BattleFighterSpec.Flags.Block
                    : o.Crit ? BattleFighterSpec.Flags.Heavy : 0,
                Crc = o.Crc,
            };
            if (o is BattleTurnInfo t) r.Move = t.Move;
            if (o is BattleCastInfo c)
            {
                r.Skill = (int)c.Skill;
                r.Fire = c.Mode == BattleCastInfo.FireSwords;
                if (c.Mode != BattleCastInfo.NoBoard) r.Cells.AddRange(c.Cells);
                r.Targets.AddRange(SkillTargets(r.Skill, c.Cells));
                if (c.Weakened) r.SkillArg = 0;
            }
            BattleSideInfo actor = o.Side == 0 ? o.Player : o.Mob, target = o.Side == 0 ? o.Mob : o.Player;
            r.Units.Add(new UnitChange(o.Side == 0 ? PlayerId : MobId, (int)o.Damage, (int)actor.Hp, (int)actor.Mp, (int)actor.Rage));
            r.Units.Add(new UnitChange(o.Side == 0 ? MobId : PlayerId, UnitChange.Same, (int)target.Hp, (int)target.Mp, (int)target.Rage));
            return r;
        }

        /// <summary>
        /// Điểm neo của hiệu ứng kỹ năng từ các ô server phá (đã sắp, đã bỏ trùng): ô trên trái của từng vùng (lấy tham lam theo thứ
        /// tự ô), ô đầu của từng hàng hay cột. Kỹ năng phá ngẫu nhiên, kiếm lửa: không có điểm neo.
        /// </summary>
        public static List<int> SkillTargets(int skill, IReadOnlyList<int> cells)
        {
            var anchors = new List<int>();
            if (cells == null || cells.Count == 0 || !SkillBoardSpec.Pattern.TryGetValue(skill, out var p)) return anchors;
            const int n = Match3Spec.BoardSize;
            var set = new HashSet<int>(cells);
            switch (p.kind)
            {
                case SkillBoardSpec.Block:
                {
                    var covered = new HashSet<int>();
                    foreach (int a in cells)
                    {
                        if (covered.Contains(a) || a / n + p.h > n || a % n + p.w > n) continue;
                        bool full = true;
                        for (int dr = 0; dr < p.h && full; dr++)
                            for (int dc = 0; dc < p.w && full; dc++) full = set.Contains(a + dr * n + dc);
                        if (!full) continue;
                        anchors.Add(a);
                        for (int dr = 0; dr < p.h; dr++)
                            for (int dc = 0; dc < p.w; dc++) covered.Add(a + dr * n + dc);
                    }
                    break;
                }
                case SkillBoardSpec.Row:
                    for (int row = 0; row < n; row++)
                        if (set.Contains(row * n) && AllInLine(set, row * n, 1, n)) anchors.Add(row * n);
                    break;
                case SkillBoardSpec.Column:
                    for (int col = 0; col < n; col++)
                        if (set.Contains(col) && AllInLine(set, col, n, n)) anchors.Add(col);
                    break;
            }
            return anchors;
        }

        static bool AllInLine(HashSet<int> set, int start, int step, int n)
        {
            for (int i = 0; i < n; i++)
                if (!set.Contains(start + i * step)) return false;
            return true;
        }

        /// <summary>
        /// Hộp kết quả: EXP, Xu của BattleEnd; chỉ số trước trận là CharacterInfo lúc thách đấu. Server tính EXP theo cấp (về 0 khi lên
        /// cấp, mốc là "EXP lên cấp"), nên chỉ có một mốc (0, EXP lên cấp). EXP bị trừ khi thua server không gửi.
        /// </summary>
        public static BattleReward Reward(BattleEndInfo e, CharacterInfo before)
        {
            bool won = e.Result == BattleEndInfo.Won;
            var w = new BattleReward
            {
                Won = won,
                Exp = (int)Math.Min(e.Exp, int.MaxValue),
                Money = (int)Math.Min(e.Xu, int.MaxValue),
                From = new[] { 0 },
                To = new[] { before != null ? (int)Math.Min(before.ExpNext, int.MaxValue) : 0 },
                Before = before != null ? Stats(before) : default,
            };
            w.Now = w.Before;
            return w;
        }

        static ResultStats Stats(CharacterInfo c) => new ResultStats
        {
            Level = c.Character != null ? c.Character.Level : 0,
            Exp = (long)Math.Min(c.Exp, long.MaxValue),
            Points = RemoteBattleSpec.Stamina,
            PointsMax = RemoteBattleSpec.Stamina,
            Hp = c.Hp,
            HpMax = c.MaxHp,
        };
    }
}
