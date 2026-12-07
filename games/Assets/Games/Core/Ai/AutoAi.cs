using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Skills;

namespace Games.Core.Ai
{
    /// <summary>Một bên như phép tìm nước thấy (Fighter của app/core/src/battle.rs): HP, nội lực, sức mạnh và giá trị một viên.</summary>
    public struct AiSide
    {
        public double Hp, HpMax, Mana, ManaMax, Power, PowerMax;
        public double Sword, Heart, YinYang, Peach, SkillCost, SkillDamage;

        public bool Full => PowerMax > 0 && Power >= PowerMax;
    }

    /// <summary>Cách chấm nước của từng mức (Strategy của battle.rs): Thường trừ nước đáp của quái (như <c>Strategy::kill</c>, quái chọn
    /// như quái thật), Thông minh thêm nhìn nước sau lượt được thêm (như <c>Strategy::win</c>).</summary>
    public sealed class AiStrategy
    {
        /// <summary>Giữ lượt đáng bao nhiêu kiếm của bên đi.</summary>
        public double ExtraTurn = AutoAiSpec.ExtraTurnSwords;
        /// <summary>Phần nước đáp của quái bị trừ (0: chỉ nhìn một nước). Nước đáp tính trung bình theo cách quái thật chọn (MobAi).</summary>
        public double Reply;
        /// <summary>Nước được thêm lượt đáng phần này của nước tốt nhất sau nó (thay cho ExtraTurn cố định).</summary>
        public double Lookahead;
        /// <summary>Số mẫu phá thử cho mỗi kỹ năng (<see cref="AutoPlaySpec.Levels.Samples"/>).</summary>
        public int Samples = 16;

        public static AiStrategy For(int level) =>
            AutoPlaySpec.Levels.Clamp(level) == AutoPlaySpec.Levels.Normal
                ? new AiStrategy { Reply = AutoAiSpec.Reply, Samples = AutoPlaySpec.Levels.Samples(level) }
                : new AiStrategy { Reply = AutoAiSpec.Reply, Lookahead = AutoAiSpec.Lookahead, Samples = AutoPlaySpec.Levels.Samples(level) };

        public AiStrategy Flat() => new AiStrategy { ExtraTurn = 0, Reply = Reply, Lookahead = Lookahead, Samples = Samples };
    }

    public sealed class AiPick
    {
        public Move Move;
        public double Score;
        public int Rank;
        public Outcome? Outcome;
    }

    /// <summary>
    /// Tự đánh trong trận của bản làm lại: thuật toán riêng (chuyển từ app/core/src/battle.rs, battle_actions.rs v3 và cách runner_v3
    /// học giá trị quân), không phải của game gốc. Một đối tượng cho một trận: nó học sát thương mỗi kiếm, máu mỗi tim, nội lực mỗi
    /// âm dương, sức mạnh mỗi đào, sát thương kỹ năng của quái từ các nước đã thấy; nhớ kỹ năng tăng chỉ số còn hiệu lực, kỹ năng
    /// máy chủ đã từ chối và số bình nội lực đã uống.
    /// </summary>
    // docs/app/auto-fight-levels.md
    public sealed class AutoAi : IBattleAdvisor
    {
        const int Kinds = 5;
        const int KSword = 0, KHeart = 1, KYin = 2, KPeach = 3, KSkill = 4;

        static readonly MobAiWeights MobModel = new MobAiWeights
        {
            name = "mob_ai",
            piece = AutoAiSpec.Mob.Piece.Copy(),
            cascade = AutoAiSpec.Mob.Cascade,
            extraTurn = AutoAiSpec.Mob.ExtraTurn,
            firstFound = AutoAiSpec.Mob.FirstFound,
            castChance = AutoAiSpec.Mob.Cast,
        };

        /// <summary>Bảng kỹ năng (Resources/SkillTree.txt) để đọc hiệu ứng các kỹ năng đã học; null thì chỉ đổi chỗ và uống bình.</summary>
        public SkillTree? Tree { get; set; }

        /// <summary>Trọng số quái thật chọn nước (mob_ai của battle.rs).</summary>
        public static MobAiWeights MobWeights => MobModel.Clone();

        // Tổng và số viên đã thấy, theo bên (0 mình, 1 quái) và loại giá trị.
        readonly double[,] _sum = new double[2, Kinds], _count = new double[2, Kinds];

        public int Observed { get; private set; }

        // Lượt của mình còn lại của kỹ năng tăng chỉ số đã dùng (theo BuffStat), kỹ năng máy chủ đã từ chối, bình nội lực đã uống.
        readonly int[] _buffs = new int[3];
        readonly HashSet<int> _refused = new HashSet<int>();
        int _lastSkill = -1;
        public int ManaPotions { get; private set; }

        // docs/app/auto-fight-levels.md#học-giá-trị-quân
        /// <summary>Những gì các trận trước trong phiên đã thấy (<see cref="Meet"/>); null: trận không gắn, không nhớ.</summary>
        AiMemory? _memory;
        readonly string[,] _keys = new string[2, Kinds];

        /// <summary>Gắn trận với nhân vật và loại quái: nạp những gì đã học ở các trận trước (<paramref name="memory"/>, của cả phiên),
        /// và từ giờ học thêm vào đó.</summary>
        public void Meet(Fighter me, Fighter mob, AiMemory memory)
        {
            if (memory == null || string.IsNullOrEmpty(me?.Name) || string.IsNullOrEmpty(mob?.Name)) return;
            _memory = memory;
            Dictionary<string, (double sum, double n)> table = memory.Seen;
            for (int kind = 0; kind < Kinds; kind++)
            {
                _keys[0, kind] = kind == KSword ? $"me:{me.Name}>{mob.Name}.{kind}" : $"me:{me.Name}.{kind}";
                _keys[1, kind] = $"{mob.Name}.{kind}";
            }
            lock (table)
                for (int side = 0; side < 2; side++)
                    for (int kind = 0; kind < Kinds; kind++)
                        if (table.TryGetValue(_keys[side, kind], out var seen))
                        {
                            _sum[side, kind] += seen.sum;
                            _count[side, kind] += seen.n;
                        }
        }

        public double Value(int side, int kind)
        {
            double prior = Prior(side, kind), weight = PriorWeight(side, kind);
            if (kind == KSkill)
                return _count[side, kind] > 0 ? _sum[side, kind] / _count[side, kind] : Value(side, KSword) * AutoAiSpec.Prior.SkillSwords;
            return (prior * weight + _sum[side, kind]) / (weight + _count[side, kind]);
        }

        public double Sword(int side) => Value(side, KSword);

        static double Prior(int side, int kind)
        {
            switch (kind)
            {
                case KSword: return side == 0 ? AutoAiSpec.Prior.OwnSword : AutoAiSpec.Prior.MobSword;
                case KHeart: return AutoAiSpec.Prior.Heart;
                case KYin: return AutoAiSpec.Prior.YinYang;
                case KPeach: return AutoAiSpec.Prior.Peach;
                default: return 0;
            }
        }

        static double PriorWeight(int side, int kind) =>
            kind == KSword && side == 0 ? AutoAiSpec.Weight.OwnSword : kind == KSkill ? AutoAiSpec.Weight.Skill : AutoAiSpec.Weight.Piece;

        void Learn(int side, int kind, double total, double pieces)
        {
            _sum[side, kind] += total;
            _count[side, kind] += pieces;
            Observed++;
            string key = _keys[side, kind];
            if (key == null || _memory == null) return;
            Dictionary<string, (double sum, double n)> table = _memory.Seen;
            lock (table)
            {
                table.TryGetValue(key, out var seen);
                table[key] = (seen.sum + total, seen.n + pieces);
            }
        }

        /// <summary>
        /// Học từ một kết quả (learn_from của runner_v3): <paramref name="before"/> là bên đi trước khi áp kết quả, <paramref name="o"/>
        /// là các viên nước đổi chỗ đã ăn (null với kỹ năng, bình). Sát thương mỗi kiếm (bỏ đòn gấp đôi), máu mỗi tim (bỏ khi chạm
        /// đỉnh), nội lực mỗi âm dương, sức mạnh mỗi đào, sát thương kỹ năng.
        /// </summary>
        public void Observe(MoveResult r, Outcome? o, Fighter before, int side)
        {
            if (r == null || before == null || r.Item >= 0 || side < 0 || side > 1) return;
            // Kỹ năng tăng chỉ số của mình: nhớ ⌈lượt / 2⌉ lượt của mình (runner_v3), kể cả khi gói không có dòng của mình.
            if (r.Skill > 0 && side == 0 && AutoActions.Effect(Tree, r.Skill, before.SkillLevel(r.Skill)) is SkillEffect fx && fx.IsBuff)
                _buffs[(int)fx.Buff] = (int)Math.Ceiling(fx.BuffTurns / 2.0);
            UnitChange? found = null;
            foreach (UnitChange x in r.Units)
                if (x.Id == before.Id) { found = x; break; }
            if (found == null) return;
            UnitChange u = found.Value;
            if (r.Skill > 0)
            {
                if (u.Damage >= 0) Learn(side, KSkill, u.Damage, 1);
                return;
            }
            if (o == null) return;
            int swords = o.Count(Piece.Sword), hearts = o.Count(Piece.Heart), yins = o.Count(Piece.YinYang), peaches = o.Count(Piece.Peach);
            if (swords > 0 && u.Damage >= 0 && !before.PowerFull) Learn(side, KSword, u.Damage, swords);
            if (hearts > 0 && u.Hp != UnitChange.Same && before.Hp > 0 && u.Hp >= before.Hp && (before.HpMax <= 0 || u.Hp < before.HpMax))
                Learn(side, KHeart, u.Hp - before.Hp, hearts);
            if (yins > 0 && u.Mana != UnitChange.Same && u.Mana >= before.Mana && (before.ManaMax <= 0 || u.Mana < before.ManaMax))
                Learn(side, KYin, u.Mana - before.Mana, yins);
            if (peaches > 0 && u.Power != UnitChange.Same && !before.PowerFull && u.Power >= before.Power && (before.PowerMax <= 0 || u.Power < before.PowerMax))
                Learn(side, KPeach, u.Power - before.Power, peaches);
        }

        /// <summary>Một bên cho phép tìm nước: chỉ số thật của client cộng giá trị quân đã học. <paramref name="skill"/>: kỹ năng bên đó
        /// tích nội lực để dùng (−1: không có, nội lực không đáng gì).</summary>
        public AiSide Side(Fighter f, int side, int skill)
        {
            double hp = f.Hp, max = f.HpMax;
            if (max <= 0 && hp <= 0) hp = max = double.PositiveInfinity;
            else if (max < hp) max = hp;
            return new AiSide
            {
                Hp = hp, HpMax = max,
                Mana = f.Mana, ManaMax = f.ManaMax > 0 ? f.ManaMax : AutoAiSpec.DefaultBar,
                Power = f.Power, PowerMax = f.PowerMax > 0 ? f.PowerMax : AutoAiSpec.DefaultBar,
                Sword = Value(side, KSword), Heart = Value(side, KHeart), YinYang = Value(side, KYin), Peach = Value(side, KPeach),
                SkillCost = skill >= 0 ? BattleSkillSpec.Cost(skill) : 0,
                SkillDamage = Value(side, KSkill),
            };
        }

        /// <summary>Kỹ năng quái tích nội lực để dùng: kỹ năng đầu tiên nó có (bản Offline xét giá của kỹ năng đầu).</summary>
        public static int MobSkill(Fighter mob)
        {
            if (mob?.Skills == null) return -1;
            foreach (FighterSkill s in mob.Skills)
                if (s.Id >= 0) return s.Id;
            return -1;
        }

        /// <summary>
        /// Việc làm trong lượt của mình (choose_action của runner_v3): <see cref="AutoActions.Best"/> chấm nước đổi chỗ tốt nhất, mọi kỹ
        /// năng đã học đủ nội lực và các bình được phép uống trên cùng thang HP; <see cref="AutoActions.Choose"/> lấy việc theo luật người chơi
        /// (hạ được quái, bình máu lúc nguy, chưởng ưu tiên, bình mana, rồi điểm cao nhất). Bình máu chỉ khi bật, máu
        /// dưới ngưỡng % và chưa uống trong trận; bình nội lực chỉ khi bật, nội lực dưới ngưỡng % và chưa uống đủ
        /// <see cref="AutoAiSpec.Actions.MaxMpPotions"/>. Máy chủ vừa từ chối thì lượt này chỉ đổi chỗ, và kỹ năng bị từ chối không thử lại
        /// trong trận. <paramref name="bonusLeft"/>: số lượt thêm còn sau lượt này (<c>BattleFlow.TurnsLeft</c>); còn thì chưa uống bình:
        /// quái chưa tới lượt đánh nên để bình tới lượt cuối (bình tốn một lượt, game-server/docs/rules/battle.md#thêm-lượt).
        /// </summary>
        public AutoChoice Decide(Board board, BattleStart start, AutoPlayConfig cfg, bool rejected, int bonusLeft = 0)
        {
            Fighter me = start.Player, mob = start.Opponent;
            AiStrategy s = AiStrategy.For(cfg.Level);
            if (rejected && _lastSkill >= 0) _refused.Add(_lastSkill);
            _lastSkill = -1;
            // Một lượt đếm một lần: chọn lại sau khi máy chủ từ chối vẫn là lượt đó.
            if (!rejected)
                for (int i = 0; i < _buffs.Length; i++) _buffs[i] = Math.Max(0, _buffs[i] - 1);
            // Giá trị âm dương theo các kỹ năng đã học (trừ kỹ năng bị từ chối) cả lượt vừa bị từ chối; lượt đó chỉ không dùng kỹ năng, bình.
            List<SkillEffect> learnt = AutoActions.Learnt(Tree, me, _refused);
            AiSide mine = Side(me, 0, -1), theirs = Side(mob, 1, MobSkill(mob));
            (mine.SkillDamage, mine.SkillCost) = AutoActions.SkillWorth(mine.Sword, learnt);
            List<SkillEffect> skills = rejected ? new List<SkillEffect>() : learnt;
            List<AiPotion> potions = rejected || bonusLeft > 0 ? new List<AiPotion>() : Potions(start, cfg, mine);
            List<ScoredAction> all = AutoActions.Best(board, mine, theirs, s, skills, potions, _buffs, Ranks(cfg.PieceOrder));
            if (all.Count == 0) return new AutoChoice { Kind = AutoChoiceKind.None };
            int preferred = Preferred(cfg.Skill, learnt, mine);
            ScoredAction a = AutoActions.Choose(all, preferred, mine.Hp <= AutoActions.MobThreat(theirs), SavesFor(preferred, learnt, mine.Mana));
            switch (a.Kind)
            {
                case AutoChoiceKind.Skill:
                    _lastSkill = a.SkillId;
                    return new AutoChoice { Kind = AutoChoiceKind.Skill, SkillId = a.SkillId };
                case AutoChoiceKind.Item:
                    Drank(a.Item!.Slot, a.HpPotion);
                    return new AutoChoice { Kind = AutoChoiceKind.Item, Slot = a.Item.Slot, HpPotion = a.HpPotion };
                default:
                    return new AutoChoice { Kind = AutoChoiceKind.Swap, Move = a.Move };
            }
        }

        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        /// <summary>Chưởng ưu tiên của cửa sổ Tự động (<c>AutoPlayConfig.Skill</c>) khi dùng được ở lượt này: đã học, máy chủ chưa
        /// từ chối, thanh nội lực chứa nổi giá của nó, và với chưởng hồi máu thì máu đã mất ít nhất bằng phần nó hồi (đầy máu mà dùng
        /// là phí nội lực và lượt; mô phỏng 07/12: 28,9 → 25,7 lượt); không thì không có (−1), tự đánh cân mọi kỹ năng như thường.</summary>
        public static int Preferred(int skill, IReadOnlyList<SkillEffect> learnt, in AiSide mine)
        {
            if (skill < 0 || learnt == null) return SkillTreeSpec.Auto.None;
            foreach (SkillEffect e in learnt)
                if (e.Id == skill && e.Kind != SkillKind.Unknown && e.Cost <= mine.ManaMax &&
                    (e.Kind != SkillKind.Heal || mine.HpMax - mine.Hp >= Math.Floor(e.Heal * mine.HpMax)))
                    return skill;
            return SkillTreeSpec.Auto.None;
        }

        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        /// <summary>Có để dành nội lực cho chưởng ưu tiên khi chưa đủ không: chỉ chưởng đánh (gây sát thương, phá viên, Kiếm lửa), và chỉ
        /// khi <paramref name="mana"/> đã từ <see cref="AutoAiSpec.Actions.SaveFrom"/> giá của nó; ít hơn thì tự đánh dùng kỹ năng khác như
        /// thường. Chưởng hồi máu, tăng chỉ số, triệt nội lực thì đủ nội lực mới dùng, không để dành.</summary>
        public static bool SavesFor(int skill, IReadOnlyList<SkillEffect> learnt, double mana)
        {
            if (skill < 0 || learnt == null) return false;
            foreach (SkillEffect e in learnt)
                if (e.Id == skill)
                    return (e.Kind == SkillKind.Damage || e.Kind == SkillKind.Fire) && mana >= AutoAiSpec.Actions.SaveFrom * e.Cost;
            return false;
        }

        /// <summary>Các bình được phép uống lượt này: bình máu khi bật, máu dưới ngưỡng và chưa uống bình máu trong trận; bình nội lực khi
        /// bật, nội lực dưới ngưỡng và chưa đủ số bình mỗi trận.</summary>
        public List<AiPotion> Potions(BattleStart start, AutoPlayConfig cfg, in AiSide mine)
        {
            var list = new List<AiPotion>();
            if (start?.Items == null) return list;
            Fighter me = start.Player;
            bool hp = cfg.Potion && !cfg.PotionTaken && Below(me.Hp, me.HpMax, cfg.PotionPct);
            bool mp = cfg.MpPotion && ManaPotions < AutoAiSpec.Actions.MaxMpPotions && Below(me.Mana, me.ManaMax, cfg.MpPotionPct);
            foreach (BattleItem it in start.Items)
                if (it.Quantity >= 1 && (it.Potion ? hp : mp)) list.Add(AutoActions.Potion(it, mine.HpMax));
            return list;
        }

        /// <summary>Đã chọn uống một bình ở ô <paramref name="slot"/> (tính cả khi máy chủ từ chối, để không thử mãi). Số bình trong
        /// <c>BattleStart.Items</c> thì màn trận trừ khi kết quả về (<c>BattleController.SpendItem</c>), không trừ ở đây.</summary>
        public void Drank(int slot, bool hp)
        {
            if (!hp) ManaPotions++;
        }

        /// <summary>Số lượt của mình còn lại của kỹ năng tăng chỉ số <paramref name="stat"/> đã dùng.</summary>
        public int BuffTurns(BuffStat stat) => stat == BuffStat.None ? 0 : _buffs[(int)stat];

        /// <summary>Thanh dưới ngưỡng % (như <c>AutoPlay.WantsPotion</c>: giá trị × 100 &lt; tối đa × %).</summary>
        static bool Below(long value, long max, int pct) => max >= 1 && value * SkillTreeSpec.Auto.Percent < max * pct;

        /// <summary>Hạng của từng loại quân theo "Thứ tự ưu tiên ăn quân" (0 = ưu tiên nhất); loại không có trong danh sách xếp cuối.</summary>
        public static int[] Ranks(int[] order)
        {
            var rank = new int[Match3Spec.KindCount];
            for (int k = 0; k < rank.Length; k++) rank[k] = rank.Length + k;
            if (order == null) return rank;
            for (int i = order.Length - 1; i >= 0; i--)
                if (order[i] >= 0 && order[i] < rank.Length) rank[order[i]] = i;
            return rank;
        }

        static double SwordDamage(Outcome o, in AiSide f) => o.Count(Piece.Sword) * f.Sword * (f.Full ? AutoAiSpec.FullFactor : 1);

        /// <summary>
        /// Lượng HP một nước đổi được cho <paramref name="actor"/> (move_value): sát thương, máu hồi tới mức còn thiếu, nội lực quy ra
        /// sát thương kỹ năng (tới đầy thanh), sức mạnh (đầy thanh = 3 kiếm), giữ lượt. Nước hạ được đối thủ là Kill.
        /// </summary>
        public static double MoveValue(Outcome o, in AiSide actor, in AiSide target, AiStrategy s)
        {
            double damage = SwordDamage(o, actor);
            if (damage >= target.Hp) return AutoAiSpec.Kill;
            double missing = actor.HpMax - actor.Hp;
            if (double.IsNaN(missing) || missing < 0) missing = 0;
            double v = damage + Math.Min(o.Count(Piece.Heart) * actor.Heart, missing) + (o.ExtraTurn ? s.ExtraTurn * actor.Sword : 0);
            if (actor.SkillCost > 0)
                v += Math.Min(Math.Max(0, actor.ManaMax - actor.Mana), o.Count(Piece.YinYang) * actor.YinYang) * actor.SkillDamage / actor.SkillCost;
            if (actor.PowerMax > 0 && actor.Power < actor.PowerMax)
                v += Math.Min(actor.PowerMax - actor.Power, o.Count(Piece.Peach) * actor.Peach) / actor.PowerMax * AutoAiSpec.PowerSwords * actor.Sword;
            return v;
        }

        /// <summary>Bên đi sau nước <paramref name="o"/>: máu, nội lực, sức mạnh thêm; đòn kiếm lúc đầy sức mạnh tiêu hết sức mạnh.</summary>
        static AiSide After(in AiSide f, Outcome o)
        {
            AiSide a = f;
            a.Hp = Math.Min(f.HpMax, f.Hp + o.Count(Piece.Heart) * f.Heart);
            a.Mana = Math.Min(f.ManaMax, f.Mana + o.Count(Piece.YinYang) * f.YinYang);
            a.Power = f.Full && o.Count(Piece.Sword) > 0 ? 0 : Math.Min(f.PowerMax, f.Power + o.Count(Piece.Peach) * f.Peach);
            return a;
        }

        /// <summary>
        /// Nước đáp của quái trên <paramref name="t"/> (lượt nó) đáng bao nhiêu cho nó (answer_value với mob_move_odds): trung bình
        /// theo cách quái thật chọn, có kỹ năng nửa số lần khi đủ nội lực.
        /// </summary>
        public static double AnswerValue(Board t, in AiSide mob, in AiSide me, AiStrategy s)
        {
            double v = 0;
            foreach (MobOption a in MobAi.Options(t, MobModel)) v += a.Probability * MoveValue(a.Outcome, mob, me, s);
            if (mob.SkillCost > 0 && mob.Mana >= mob.SkillCost)
            {
                double skill = mob.SkillDamage >= me.Hp ? AutoAiSpec.Kill : mob.SkillDamage;
                v = AutoAiSpec.Mob.Cast * skill + (1 - AutoAiSpec.Mob.Cast) * v;
            }
            return v;
        }

        /// <summary>Nước tốt nhất sau một nước được thêm lượt, không nhìn tiếp (best_next).</summary>
        public static double BestNext(Board t, in AiSide me, in AiSide mob, AiStrategy own)
        {
            double next = 0;
            foreach (Move m in Rules.LegalMoves(t))
            {
                Board u = t.Clone();
                u.Swap(m);
                next = Math.Max(next, MoveValue(Rules.Settle(u, null), me, mob, own));
            }
            return next;
        }

        static int MoveRank(Board t, int[]? rank)
        {
            if (rank == null) return 0;
            bool[] first = Rules.FindRuns(t, out _);
            int best = int.MaxValue;
            for (int i = 0; i < first.Length; i++)
            {
                if (!first[i]) continue;
                int k = Piece.KindIndex(t[i]);
                if (k >= 0 && k < rank.Length && rank[k] < best) best = rank[k];
            }
            return best;
        }

        /// <summary>
        /// Nước đổi chỗ tốt nhất trên các ô đã biết (best_move): giá trị của mình, trừ nước đáp của quái trên bàn còn lại;
        /// nước được thêm lượt không bị đáp, ở Thông minh đáng thêm nước tốt nhất sau nó. Hai nước bằng điểm: nước ăn loại quân xếp trước
        /// trong <paramref name="rank"/> thắng.
        /// </summary>
        public static AiPick? BestMove(Board b, in AiSide me, in AiSide mob, AiStrategy s, int[]? rank = null)
        {
            AiStrategy own = s.Lookahead != 0 ? s.Flat() : s;
            AiPick? best = null;
            foreach (Move m in Rules.LegalMoves(b))
            {
                Board t = b.Clone();
                t.Swap(m);
                int r = MoveRank(t, rank);
                Outcome o = Rules.Settle(t, null);
                double score = MoveValue(o, me, mob, own);
                if (score < AutoAiSpec.Kill)
                {
                    AiSide meAfter = After(me, o), mobAfter = mob;
                    mobAfter.Hp = mob.Hp - SwordDamage(o, me);
                    if (o.ExtraTurn && s.Lookahead != 0) score += s.Lookahead * BestNext(t, meAfter, mobAfter, own);
                    else if (!o.ExtraTurn && s.Reply != 0) score -= s.Reply * AnswerValue(t, mobAfter, meAfter, s);
                }
                if (best == null || score > best.Score + AutoAiSpec.TieEps || (score >= best.Score - AutoAiSpec.TieEps && r < best.Rank))
                    best = new AiPick { Move = m, Score = score, Rank = r, Outcome = o };
            }
            return best;
        }
    }
}
