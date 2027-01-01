using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.Trials;

namespace Games.Core.Ai
{
    /// <summary>Một bên như phép tìm nước thấy (Fighter của app/core/src/battle.rs): HP, nội lực, sức mạnh và giá trị một viên.</summary>
    public struct AiSide
    {
        public double Hp, HpMax, Mana, ManaMax, Power, PowerMax;
        public double Sword, Heart, YinYang, Peach, SkillCost, SkillDamage;
        /// <summary>Đòn theo đồng hồ trung bình của quái ở trận tính giờ; 0: trận theo lượt hay chưa thấy đòn nào.</summary>
        public double Blow;

        public bool Full => PowerMax > 0 && Power >= PowerMax;
    }

    /// <summary>Cách chấm nước (<c>Strategy::win</c> của battle.rs): trừ nước đáp của quái (quái chọn như quái thật), cộng nước tốt nhất sau lượt
    /// được thêm.</summary>
    public sealed class AiStrategy
    {
        /// <summary>Giữ lượt đáng bao nhiêu kiếm của bên đi.</summary>
        public double ExtraTurn = AutoAiSpec.ExtraTurnSwords;
        /// <summary>Phần nước đáp của quái bị trừ (0: chỉ nhìn một nước). Nước đáp tính trung bình theo cách quái thật chọn (MobAi).</summary>
        public double Reply;
        /// <summary>Nước được thêm lượt đáng phần này của nước tốt nhất sau nó (thay cho ExtraTurn cố định).</summary>
        public double Lookahead;
        /// <summary>Số mẫu phá thử cho mỗi kỹ năng (samples của ActionOptions).</summary>
        public int Samples = AutoAiSpec.SkillSamples;
        /// <summary>Số lượt thêm còn sau nước này: còn thì nước kế vẫn của mình, quái chưa đáp.</summary>
        public int BonusLeft;
        /// <summary>Trận tính giờ (Luyện Ngục, Bạch Hổ): lượt luôn của mình, quái không đi viên (Timed của battle.rs).</summary>
        public bool Timed;
        /// <summary>Trận tính giờ: âm dương nào trên bàn được ăn trước.</summary>
        public YinYangFirst YinYang;
        /// <summary>Farm nhanh: máu nguy vẫn giữ thứ tự ăn kiếm trước, không chuyển sang hồi máu.</summary>
        public bool Race;
        /// <summary>Trận Thập Nhị Ải: tuyệt chiêu lúc này (<see cref="TrialPlan"/>); null: trận thường.</summary>
        public TrialCharge? Trial;

        /// <summary>Đi xong nước này, dù ăn gì, vẫn tới lượt mình.</summary>
        public bool Keeps => Timed || BonusLeft > 0;

        // docs/app/auto-fight-levels.md#trận-tính-giờ-và-lượt-thêm
        public static AiStrategy For(bool timed = false, int bonusLeft = 0) => new AiStrategy
        {
            ExtraTurn = timed ? 0 : AutoAiSpec.ExtraTurnSwords,
            Reply = timed ? 0 : AutoAiSpec.Reply,
            Lookahead = timed ? AutoAiSpec.TimedFollow : AutoAiSpec.Lookahead,
            BonusLeft = timed ? 0 : Math.Max(0, bonusLeft),
            Timed = timed,
        };

        public AiStrategy Flat()
        {
            var flat = (AiStrategy)MemberwiseClone();
            flat.ExtraTurn = 0;
            return flat;
        }
    }

    // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
    /// <summary>Âm dương được ăn trước ở trận tính giờ: hàng 4; không gì cả (Farm nhanh còn bình để bơm); mọi bộ ba (Thông minh, trước khi bơm).</summary>
    public enum YinYangFirst { Four, None, Any }

    // docs/app/auto-fight-levels.md#hàng-4-và-kiếm-lửa
    /// <summary>Nước đổi chỗ được ăn trước vì sao, lớn hơn thì trước: hạ được quái, được thêm lượt (hàng 4 trở lên, chữ L/T), nổ kiếm lửa
    /// (trận tính giờ: cả hàng 4 kiếm, vì ở đó hàng 4 không cho thêm lượt), hàng 4 âm dương của trận tính giờ, ăn kiếm, ăn âm dương trước khi bơm (<see cref="YinYangFirst.Any"/>). Từ <see cref="Sword"/> xuống chỉ hơn các
    /// nước đổi chỗ khác và bình đang bơm, không đi trước chưởng. <see cref="Break"/>: trận Thập Nhị Ải, nước làm xong Phản (được gấp đôi rồi mới dùng
    /// lượt thêm); ở trận đó các nước còn lại chỉ xét theo điểm.</summary>
    public enum EatRank { None = 0, Mana = 1, Sword = 2, FourMana = 3, FireSword = 4, ExtraTurn = 5, Break = 6, Kill = 7 }

    public sealed class AiPick
    {
        /// <summary>Nước này thuộc loại ăn trước nào; nước loại cao hơn thắng dù điểm thấp hơn.</summary>
        public EatRank First;
        public Move Move;
        public double Score;
        public int Rank;
        public Outcome? Outcome;
        /// <summary>Đổi xong có ngay một hàng kiếm đủ dài để được thêm lượt (<see cref="Match3Spec.ExtraTurnRun"/>), không kể hàng ở đợt rơi.</summary>
        public bool FourSwords;
        /// <summary>Trận tính giờ: đổi xong có ngay hàng 4 âm dương, và nội lực đó dùng được (có chưởng, thanh còn chỗ).</summary>
        public bool FourMana;
        /// <summary>Đang bơm ở Thông minh: nước ăn được âm dương (<see cref="YinYangFirst.Any"/>).</summary>
        public bool AnyMana;
        /// <summary>Trên bàn có nước ăn được kiếm (cả kiếm lửa), hàng 4 âm dương (trận tính giờ) hay được thêm lượt (trận tính giờ không có), không nhất thiết là nước này.</summary>
        public bool EatFirst;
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
        const int Kinds = 6;
        const int KSword = 0, KHeart = 1, KYin = 2, KPeach = 3, KSkill = 4, KBlow = 5;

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

        // Số nước còn lại, đếm như máy chủ (nước của cả hai bên), của kỹ năng tăng chỉ số đã dùng (theo BuffStat); kỹ năng máy chủ đã từ
        // chối; bình nội lực đã uống.
        readonly int[] _buffs = new int[3];
        readonly HashSet<int> _refused = new HashSet<int>();
        int _lastSkill = -1;
        /// <summary>Lượt vừa chọn là của trận tính giờ.</summary>
        bool _timed;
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
            if (kind == KBlow) return _count[side, kind] > 0 ? _sum[side, kind] / _count[side, kind] : 0;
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
            double most = kind == KSkill || kind == KBlow ? AutoAiSpec.Remembered.Skill : AutoAiSpec.Remembered.Piece;
            (_sum[side, kind], _count[side, kind]) = AiMemory.Add((_sum[side, kind], _count[side, kind]), total, pieces, most);
            Observed++;
            string key = _keys[side, kind];
            if (key == null || _memory == null) return;
            Dictionary<string, (double sum, double n)> table = _memory.Seen;
            lock (table)
            {
                table.TryGetValue(key, out var seen);
                table[key] = AiMemory.Add(seen, total, pieces, most);
            }
        }

        /// <summary>
        /// Học từ một kết quả (learn_from của runner_v3): <paramref name="before"/> là bên đi trước khi áp kết quả, <paramref name="o"/>
        /// là các viên nước đổi chỗ đã ăn (null với kỹ năng, bình). Sát thương mỗi kiếm (bỏ đòn gấp đôi), máu mỗi tim (bỏ khi chạm
        /// đỉnh), nội lực mỗi âm dương, sức mạnh mỗi đào, sát thương kỹ năng, đòn theo đồng hồ của trận tính giờ (bỏ đòn hụt).
        /// </summary>
        public void Observe(MoveResult r, Outcome? o, Fighter before, int side)
        {
            if (side == 0) _lastSkill = -1; // máy chủ đã nhận nước trước: lời từ chối sau đó là của việc khác (bấm tay khi đang đánh hộ)
            if (r == null || before == null || r.Item >= 0 || side < 0 || side > 1) return;
            // Kỹ năng tăng chỉ số của mình: nhớ số nước nó còn hiệu lực, kể cả khi gói không có dòng của mình.
            SkillEffect? cast = r.Skill > 0 && side == 0 ? AutoActions.Effect(Tree, r.Skill, before.SkillLevel(r.Skill)) : null;
            if (cast != null && cast.IsBuff) _buffs[(int)cast.Buff] = cast.BuffTurns;
            UnitChange? found = null;
            foreach (UnitChange x in r.Units)
                if (x.Id == before.Id) { found = x; break; }
            if (found == null) return;
            UnitChange u = found.Value;
            if (r.Unusual && r.Skill > 0) return;
            if (r.Skill > 0)
            {
                if (u.Damage >= 0) Learn(side, KSkill, u.Damage, 1);
                // Trận tính giờ chưa đổi viên nào ăn kiếm (Farm nhanh gần như chỉ tung chưởng): đoán sát thương mỗi kiếm từ chưởng, để ManaPlan so đúng các chưởng.
                if (_timed && cast?.Kind == SkillKind.Damage && _count[side, KSword] <= 0 && !before.PowerFull)
                {
                    double hit = u.Damage - Math.Max(0, cast.Damage) * AutoAiSpec.Actions.KeepK;
                    if (hit > 0) Learn(side, KSword, hit, ManaPlan.Swords(cast));
                }
                return;
            }
            if (r.Blow)
            {
                if (u.Damage > 0) Learn(side, KBlow, u.Damage, 1);
                return;
            }
            if (o == null) return;
            int swords = o.Count(Piece.Sword), hearts = o.Count(Piece.Heart), yins = o.Count(Piece.YinYang), peaches = o.Count(Piece.Peach);
            if (swords > 0 && u.Damage >= 0 && !before.PowerFull && !r.Unusual) Learn(side, KSword, u.Damage, swords);
            // Mưa tên, hay Phản Kích của người chơi, trừ máu ngay trong gói của nước này: phần hồi của tim bị che mất.
            bool riposte = side == 1 && r.Trial != null && r.Trial.Shield == 0 && r.Trial.HandLevel(TrialCards.Riposte) > 0;
            // Hết giờ thì sứ quân hồi máu mà gói bỏ lượt không ghi: phần đó lẫn vào nước kế của nó.
            bool mends = side == 1 && r.Trial?.Trick == TrialTrick.Heal;
            if (hearts > 0 && !riposte && !mends && r.Trial?.Trick != TrialTrick.Volley && u.Hp != UnitChange.Same && before.Hp > 0 && u.Hp >= before.Hp && (before.HpMax <= 0 || u.Hp < before.HpMax))
                Learn(side, KHeart, u.Hp - before.Hp, hearts);
            // Chiêu hút nội lực lấy đi, hay trả lại, ngay trong gói của nước này.
            bool sapped = side == 0 && r.Trial?.Trick == TrialTrick.Sap;
            if (yins > 0 && !sapped && u.Mana != UnitChange.Same && u.Mana >= before.Mana && (before.ManaMax <= 0 || u.Mana < before.ManaMax))
                Learn(side, KYin, u.Mana - before.Mana, yins);
            // Thẻ Liệt Hỏa thêm nộ cho kiếm lửa nổ: không tách được phần của đào.
            bool blaze = side == 0 && r.Trial != null && r.Trial.HandLevel(TrialCards.Blaze) > 0;
            if (peaches > 0 && !blaze && u.Power != UnitChange.Same && !before.PowerFull && u.Power >= before.Power && (before.PowerMax <= 0 || u.Power < before.PowerMax))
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
        /// (hạ được quái, thêm lượt, bình máu lúc nguy, kiếm lửa, rồi bình và điểm; kỹ năng chỉ trong các chưởng tích, <see cref="Usable"/>).
        /// Bình máu chỉ khi bật, máu dưới ngưỡng % và chưa uống đủ <see cref="AutoPlayConfig.PotionMax"/>;
        /// bình nội lực chỉ khi bật, nội lực dưới ngưỡng % hay đang bơm để tung chưởng (<see cref="CanPump"/>), chưa uống đủ
        /// <see cref="AutoPlayConfig.MpPotionMax"/> và bình có ích (<see cref="WantsMana"/>). Máy chủ vừa từ chối thì lượt này chỉ đổi chỗ, và kỹ năng
        /// bị từ chối không thử lại trong trận. <paramref name="bonusLeft"/>: số lượt thêm còn sau lượt này (<c>BattleFlow.TurnsLeft</c>); còn thì chưa uống bình máu:
        /// quái chưa tới lượt đánh nên để bình tới lượt cuối, bình mana thì chỉ uống khi đang bơm (bình tốn một lượt, game-server/docs/rules/battle.md#thêm-lượt).
        /// </summary>
        public AutoChoice Decide(Board board, BattleStart start, AutoPlayConfig cfg, bool rejected, int bonusLeft = 0)
        {
            Fighter me = start.Player, mob = start.Opponent;
            TrialCharge? trial = start.Trial;
            // Sứ quân sắp mất lượt: đi xong vẫn tới lượt mình, như còn một lượt thêm.
            AiStrategy s = AiStrategy.For(start.Kind == BattleFlowSpec.TimedKind, bonusLeft + (trial != null && trial.Stunned ? 1 : 0));
            s.Trial = trial;
            _timed = s.Timed;
            if (rejected && _lastSkill >= 0) _refused.Add(_lastSkill);
            _lastSkill = -1;
            // Một lượt đếm một lần: chọn lại sau khi máy chủ từ chối vẫn là lượt đó. Từ lượt trước của mình tới giờ đã qua một nước của mình
            // và một nước của quái, trận tính giờ thì chỉ nước của mình.
            if (!rejected)
                for (int i = 0; i < _buffs.Length; i++) _buffs[i] = Math.Max(0, _buffs[i] - (s.Timed ? 1 : AutoAiSpec.SidesMoving));
            // Giá trị âm dương theo các kỹ năng đã học (trừ kỹ năng bị từ chối) cả lượt vừa bị từ chối; lượt đó chỉ không dùng kỹ năng, bình.
            List<SkillEffect> learnt = Usable(AutoActions.Learnt(Tree, me, _refused), cfg.Skills, me, Tree, trial);
            if (trial != null && trial.Thrift > 0) learnt = learnt.ConvertAll(e => e.Priced(TrialCharge.Cost(e.Cost, trial)));
            AiSide mine = Side(me, 0, -1), theirs = Side(mob, 1, MobSkill(mob));
            if (s.Timed) theirs.Blow = Value(1, KBlow);
            mine.Sword *= TrialPlan.Factor(trial);
            bool bottle = s.Timed && cfg.MpPotion, fast = bottle && cfg.FastFarm, safe = s.Timed && Safe(mine, theirs);
            // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ: chưa thể chết ở đòn kế thì máu không đáng một lượt nào, kể cả lượt uống bình.
            if (safe) mine.Heart = 0;
            // Chưởng đánh để dành nội lực cho; âm dương, bình mana cân theo nó. Chưởng đánh khác chỉ xét khi một lần tung hạ được quái.
            SkillEffect? plan = ManaPlan.Pick(learnt, mine, theirs, s.Timed, cfg.MpPotion ? Bottles(start, cfg) : 0) ?? (bottle ? ManaPlan.Fire(learnt, mine) : null);
            bool strikes = plan?.Kind == SkillKind.Damage;
            List<SkillEffect> kept = learnt.FindAll(e => e.Kind != SkillKind.Damage || plan == null || e == plan);
            if (strikes && safe) kept.RemoveAll(e => e.Kind == SkillKind.Heal);
            if (strikes && bottle) kept.RemoveAll(e => e.Kind == SkillKind.Fire);
            (mine.SkillDamage, mine.SkillCost) = AutoActions.SkillWorth(mine.Sword, kept);
            List<SkillEffect> skills = rejected ? new List<SkillEffect>() : learnt.FindAll(e => kept.Contains(e) || Finishes(e, mine, theirs));
            if (TrialPlan.SavesSkill(mine, trial)) skills.RemoveAll(e => e.Kind == SkillKind.Damage && !Finishes(e, mine, theirs));
            bool wants = WantsMana(kept, me, s.Timed), pump = cfg.MpPotion && CanPump(start, cfg, plan) && wants;
            s.Race = fast;
            if (pump && s.Timed) s.YinYang = fast ? YinYangFirst.None : YinYangFirst.Any;
            List<AiPotion> potions = rejected || bonusLeft > 0 && !pump ? new List<AiPotion>() : Potions(start, cfg, mine, pump, s.Timed);
            if (bonusLeft > 0) potions.RemoveAll(p => p.Hp);
            if (!wants || !pump && Dying(mine, theirs)) potions.RemoveAll(p => !p.Hp);
            if (safe || s.Timed && !Saves(potions, cfg.PotionMax - cfg.PotionsTaken, mine, theirs)) potions.RemoveAll(p => p.Hp);
            List<ScoredAction> all = AutoActions.Best(board, mine, theirs, s, skills, potions, _buffs, Ranks(cfg.PieceOrder));
            if (all.Count == 0) return new AutoChoice { Kind = AutoChoiceKind.None };
            ScoredAction a = AutoActions.Choose(all, !fast && mine.Hp <= AutoActions.MobThreat(theirs),
                cfg.PotionsTaken < cfg.PotionMin, pump || ManaPotions < cfg.MpPotionMin, s.Timed, pump && s.Timed);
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

        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        /// <summary>Trận tính giờ: đòn kế của quái chắc chắn không hạ được mình. Chưa thấy đòn nào của loại quái này thì xét phần máu còn lại.</summary>
        static bool Safe(in AiSide me, in AiSide mob) =>
            mob.Blow > 0 ? me.Hp > AutoActions.MobThreat(mob) : me.Hp > me.HpMax * AutoAiSpec.TimedSafeShare;

        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        /// <summary>Uống hết <paramref name="left"/> bình máu còn được uống thì chịu nổi một đòn trung bình của quái; không thì uống chỉ phí lượt. Xếp
        /// luôn bình hồi nhiều nhất lên đầu để uống trước.</summary>
        static bool Saves(List<AiPotion> potions, int left, in AiSide me, in AiSide mob)
        {
            potions.Sort((a, b) => b.HpGain.CompareTo(a.HpGain));
            double hp = me.Hp;
            foreach (AiPotion p in potions)
            {
                if (!p.Hp) continue;
                int n = Math.Min(left, p.Item.Quantity);
                hp += n * p.HpGain;
                left -= n;
            }
            return Math.Min(hp, me.HpMax) > mob.Blow;
        }

        /// <summary>Một lần tung chưởng này có thể hạ được quái, đoán trước khi thấy chỗ bị phá.</summary>
        static bool Finishes(SkillEffect e, in AiSide mine, in AiSide mob) =>
            mob.Hp <= mine.Sword * AutoAiSpec.Actions.SkillGuessSwords + Math.Max(0, e.Damage);

        // docs/app/auto-fight-levels.md#đủ-mana-thì-tung-chưởng
        /// <summary>Bình nội lực có ích: có chưởng để dùng, chưa đủ nội lực cho chưởng đánh đang để dành (<see cref="ManaPlan"/>).
        /// Trận tính giờ (<paramref name="timed"/>) không có chưởng đánh thì tính theo Hỏa Kiếm Thuật.</summary>
        static bool WantsMana(List<SkillEffect> skills, Fighter me, bool timed)
        {
            if (skills.Count == 0) return false;
            foreach (SkillEffect e in skills)
                if ((e.Kind == SkillKind.Damage || timed && e.Kind == SkillKind.Fire && skills.TrueForAll(x => x.Kind != SkillKind.Damage)) && me.Mana >= e.Cost) return false;
            return true;
        }

        // docs/app/auto-fight-levels.md#đủ-mana-thì-tung-chưởng
        /// <summary>Quái còn ít máu: không uống bình nội lực nữa, trừ khi đang bơm để tung chưởng. Bàn hết kiếm mới bơm, và một lần tung
        /// nhanh hơn là đổi viên chờ kiếm rơi; người chơi mạnh thì cả con quái cũng chỉ bằng vài kiếm.</summary>
        static bool Dying(in AiSide me, in AiSide mob) => mob.Hp <= AutoAiSpec.Actions.DyingMobSwords * me.Sword;

        // docs/app/auto-fight-levels.md#chưởng-tự-đánh-dùng
        /// <summary>Chưởng tự đánh được cân ở lượt này (chủ game 11/12): trong <paramref name="learnt"/> (đã học, máy chủ chưa từ chối),
        /// chỉ các chưởng tích trong cửa sổ Tự động (<paramref name="picked"/>) mà thanh nội lực chứa nổi giá. Không tích chưởng nào, hay
        /// không chưởng tích nào còn học và vừa thanh nội lực (cài đặt cũ sau khi tẩy điểm kỹ năng, chưởng đắt hơn cả thanh) thì mọi
        /// chưởng đã học, như trước khi có ô tích. Chưởng tích bị máy chủ từ chối hết thì không dùng chưởng nào (không thay bằng chưởng
        /// không tích).</summary>
        /// <param name="trial">Trận Vượt Tháp: giá so với thanh là giá sau thẻ Tiết Khí (<see cref="TrialCharge.Cost"/>, làm tròn như server);
        /// null: giá gốc.</param>
        public static List<SkillEffect> Usable(List<SkillEffect> learnt, IReadOnlyList<int>? picked, Fighter me, SkillTree? tree, TrialCharge? trial = null)
        {
            if (picked == null || picked.Count == 0) return learnt;
            // ManaMax 0 là chưa biết thanh (như Side dùng DefaultBar): không loại chưởng nào vì giá.
            bool Fits(SkillEffect? e) => e != null && (me.ManaMax <= 0 || TrialCharge.Cost(e.Cost, trial) <= me.ManaMax);
            bool any = false;
            foreach (int id in picked)
            {
                int level = me.SkillLevel(id);
                if (level >= 1 && Fits(AutoActions.Effect(tree, id, level))) { any = true; break; }
            }
            if (!any) return learnt;
            var only = new List<SkillEffect>();
            foreach (SkillEffect e in learnt)
                if (Fits(e))
                    for (int i = 0; i < picked.Count; i++)
                        if (picked[i] == e.Id) { only.Add(e); break; }
            return only;
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        /// <summary>Thiếu nội lực cho <paramref name="plan"/> mà số bình còn được uống đủ để lên tới giá của nó: hết kiếm là bơm luôn, bỏ qua ngưỡng %.
        /// Không đủ bình thì uống cũng không tung được, theo luật thường.</summary>
        bool CanPump(BattleStart start, AutoPlayConfig cfg, SkillEffect? plan) =>
            plan != null && start.Player.Mana < plan.Cost && start.Player.Mana + Bottles(start, cfg) * AutoAiSpec.Actions.ManaPotion >= plan.Cost;

        /// <summary>Số bình mana còn uống được trận này: trong túi và chưa quá tối đa mỗi trận.</summary>
        int Bottles(BattleStart start, AutoPlayConfig cfg)
        {
            if (start.Items == null) return 0;
            int left = 0;
            foreach (BattleItem it in start.Items)
                if (!it.Potion) left += Math.Max(0, it.Quantity);
            return Math.Max(0, Math.Min(left, cfg.MpPotionMax - ManaPotions));
        }

        /// <summary>Các bình được phép uống lượt này: bình máu khi bật, máu dưới ngưỡng; bình nội lực khi bật, nội lực dưới ngưỡng (hay đang bơm
        /// để tung chưởng, <paramref name="pump"/>); mỗi loại chưa đủ số bình tối đa mỗi trận. <paramref name="timed"/>: trận tính giờ, ngưỡng bình máu
        /// không thấp hơn <see cref="AutoAiSpec.TimedPotionPct"/>.</summary>
        public List<AiPotion> Potions(BattleStart start, AutoPlayConfig cfg, in AiSide mine, bool pump = false, bool timed = false)
        {
            var list = new List<AiPotion>();
            if (start?.Items == null) return list;
            Fighter me = start.Player;
            bool hp = cfg.Potion && cfg.PotionsTaken < cfg.PotionMax && Below(me.Hp, me.HpMax, timed ? Math.Max(cfg.PotionPct, AutoAiSpec.TimedPotionPct) : cfg.PotionPct);
            bool mp = cfg.MpPotion && ManaPotions < cfg.MpPotionMax && (pump || Below(me.Mana, me.ManaMax, cfg.MpPotionPct));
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

        /// <summary>Số nước còn lại, đếm như máy chủ (cả hai bên; trận tính giờ chỉ có mình đi), của kỹ năng tăng chỉ số <paramref name="stat"/> đã dùng.</summary>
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

        /// <summary>Nước tốt nhất sau một nước được thêm lượt, không nhìn tiếp (best_next). Nước hạ được quái tính <see cref="AutoAiSpec.KillNext"/>:
        /// đang có nước hạ ngay thì không bao giờ để sang nước sau.</summary>
        public static double BestNext(Board t, in AiSide me, in AiSide mob, AiStrategy own)
        {
            double next = 0;
            foreach (Move m in Rules.LegalMoves(t))
            {
                Board u = t.Clone();
                u.Swap(m);
                next = Math.Max(next, MoveValue(Rules.Settle(u, null), me, mob, own));
            }
            return Math.Min(next, AutoAiSpec.KillNext);
        }

        // docs/app/auto-fight-levels.md#trận-tính-giờ-và-lượt-thêm
        /// <summary>Hai nước kế của mình (trận tính giờ): như <see cref="BestNext"/>, mỗi nước cộng thêm phần của nước sau nó. Chỉ nhìn tiếp
        /// các nước điểm cao nhất (<see cref="AutoAiSpec.TimedSecondMoves"/>) cho nhẹ máy.</summary>
        public static double BestNextTwo(Board t, in AiSide me, in AiSide mob, AiStrategy own)
        {
            var moves = new List<(double score, Board board, Outcome outcome)>();
            foreach (Move m in Rules.LegalMoves(t))
            {
                Board u = t.Clone();
                u.Swap(m);
                Outcome o = Rules.Settle(u, null);
                double score = MoveValue(o, me, mob, own);
                if (score >= AutoAiSpec.Kill) return score;
                moves.Add((score, u, o));
            }
            moves.Sort((a, b) => b.score.CompareTo(a.score));
            double next = 0;
            for (int i = 0; i < moves.Count && i < AutoAiSpec.TimedSecondMoves; i++)
            {
                (double score, Board board, Outcome outcome) = moves[i];
                AiSide mobAfter = mob;
                mobAfter.Hp = mob.Hp - SwordDamage(outcome, me);
                next = Math.Max(next, score + own.Lookahead * BestNext(board, After(me, outcome), mobAfter, own));
            }
            return next;
        }

        /// <summary>Phần sau một nước để lại bàn <paramref name="t"/> và được <paramref name="extra"/> lượt thêm: nước kế còn của mình thì cộng
        /// nước tốt nhất sau nó (và các lượt để dành sau nữa), rồi tới lượt quái thì trừ nước đáp của nó.</summary>
        public static double Rest(Board t, int extra, in AiSide me, in AiSide mob, AiStrategy s, AiStrategy own)
        {
            if (!s.Keeps && extra <= 0) return s.Reply == 0 ? 0 : -s.Reply * AnswerValue(t, mob, me, s);
            if (s.Lookahead == 0) return 0;
            if (s.Timed) return s.Lookahead * BestNextTwo(t, me, mob, own);
            int banked = s.BonusLeft + extra - 1;
            // Còn lượt thêm từ trước thì việc nào cũng vậy; lượt thêm do chính nước này thì sau nước kế quái vẫn đáp (chấm trên bàn trước nước kế).
            double answer = s.Keeps ? 0 : s.Reply * AnswerValue(t, mob, me, s);
            return s.Lookahead * BestNext(t, me, mob, own) - answer + banked * AutoAiSpec.BankedTurnSwords * me.Sword;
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

        /// <summary>Đổi xong, trước khi xoá, bàn có ngay hàng 4 trở lên của loại <paramref name="piece"/>.</summary>
        static bool HasFour(Board t, short piece)
        {
            var runs = new List<(short kind, int length)>();
            Rules.FindRuns(t, out _, runs);
            foreach ((short kind, int length) in runs)
                if (kind == piece && length >= Match3Spec.ExtraTurnRun) return true;
            return false;
        }

        static bool Explodes(Outcome o)
        {
            foreach (Wave w in o.Waves)
                if (w.Blasted.Count > 0) return true;
            return false;
        }

        // docs/app/auto-fight-levels.md#hàng-4-và-kiếm-lửa
        /// <summary>Loại ăn trước của một nước. Nổ kiếm lửa chỉ được ưu tiên khi ăn không ít kiếm hơn nước kiếm thường nhiều nhất
        /// (<paramref name="plainSwords"/>), mình không nguy (<paramref name="danger"/>) và nước đó không để quái có nước hạ được mình. Hàng 4 kiếm
        /// (<see cref="AiPick.FourSwords"/>) ở trận tính giờ được ưu tiên ngang kiếm lửa, cũng trừ lúc nguy; kế đó là hàng 4 âm dương
        /// (<see cref="AiPick.FourMana"/>). Còn lại, nước ăn được một bộ kiếm hơn nước ăn thứ khác, cùng hai điều kiện đó.</summary>
        static EatRank First(AiPick p, AiStrategy s, int plainSwords, bool danger)
        {
            if (p.Score >= AutoAiSpec.Actions.SureKill) return EatRank.Kill;
            Outcome o = p.Outcome!;
            if (TrialPlan.Breaks(o, s.Trial)) return EatRank.Break;
            if (o.ExtraTurn && !s.Timed) return EatRank.ExtraTurn;
            if (s.Trial != null) return EatRank.None;
            if (danger || p.Score <= -AutoAiSpec.DeadlyReply) return EatRank.None;
            int swords = o.Count(Piece.Sword);
            if (s.Timed && p.FourSwords || Explodes(o) && swords >= plainSwords) return EatRank.FireSword;
            if (p.FourMana) return EatRank.FourMana;
            if (swords >= Match3Spec.MinRun) return EatRank.Sword;
            return p.AnyMana ? EatRank.Mana : EatRank.None;
        }

        /// <summary>
        /// Nước đổi chỗ tốt nhất trên các ô đã biết (best_move): giá trị của mình, trừ nước đáp của quái trên bàn còn lại;
        /// nước kế còn của mình (được thêm lượt, còn lượt thêm, trận tính giờ) thì không bị đáp, ở Thông minh đáng thêm nước tốt nhất
        /// sau nó (<see cref="Rest"/>). Nước ăn trước (<see cref="EatRank"/>) thắng mọi nước khác; cùng loại thì theo điểm. Hai nước bằng
        /// điểm: nước ăn loại quân xếp trước trong <paramref name="rank"/> thắng.
        /// </summary>
        public static AiPick? BestMove(Board b, in AiSide me, in AiSide mob, AiStrategy s, int[]? rank = null)
        {
            AiStrategy own = s.Lookahead != 0 ? s.Flat() : s;
            var picks = new List<AiPick>();
            // Trận tính giờ: hàng 4 âm dương chỉ đáng giành khi có chưởng để tung và thanh nội lực còn chỗ cho ít nhất một bộ ba. Đang bơm thì chưởng nào
            // cũng vậy, kể cả Hỏa Kiếm Thuật (không tính là chưởng đánh nên SkillCost là 0).
            bool wantsMana = s.Timed && (s.YinYang == YinYangFirst.Any || me.SkillCost > 0 && me.ManaMax - me.Mana >= Match3Spec.MinRun * me.YinYang);
            bool eatFirst = false;
            int plainSwords = 0;
            foreach (Move m in Rules.LegalMoves(b))
            {
                Board t = b.Clone();
                t.Swap(m);
                int r = MoveRank(t, rank);
                bool four = HasFour(t, Piece.Sword), mana = wantsMana && s.YinYang != YinYangFirst.None && HasFour(t, Piece.YinYang);
                Outcome o = Rules.Settle(t, null);
                TrialPlan.Drown(o, s.Trial);
                bool any = wantsMana && s.YinYang == YinYangFirst.Any && o.Count(Piece.YinYang) >= Match3Spec.MinRun;
                eatFirst |= mana || any || o.ExtraTurn && !s.Timed || o.Count(Piece.Sword) > 0;
                double score = MoveValue(o, me, mob, own);
                if (score < AutoAiSpec.Kill)
                {
                    score += TrialPlan.Worth(o, me, s.Trial);
                    AiSide meAfter = After(me, o), mobAfter = mob;
                    mobAfter.Hp = mob.Hp - SwordDamage(o, me);
                    score += Rest(t, o.ExtraTurns, meAfter, mobAfter, s, own);
                }
                if ((s.Timed || !o.ExtraTurn) && !Explodes(o)) plainSwords = Math.Max(plainSwords, o.Count(Piece.Sword));
                picks.Add(new AiPick { Move = m, Score = score, Rank = r, Outcome = o, FourSwords = four, FourMana = mana, AnyMana = any });
            }
            bool danger = !s.Race && me.Hp <= AutoActions.MobThreat(mob);
            AiPick? best = null;
            foreach (AiPick p in picks)
            {
                p.First = First(p, s, plainSwords, danger);
                if (best == null || p.First > best.First || p.First == best.First &&
                    (p.Score > best.Score + AutoAiSpec.TieEps || p.Score >= best.Score - AutoAiSpec.TieEps && p.Rank < best.Rank))
                    best = p;
            }
            if (best != null) best.EatFirst = eatFirst;
            return best;
        }
    }
}
