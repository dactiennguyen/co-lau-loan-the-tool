using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.Text;
using AiActions = Games.Core.Ai.AutoAiSpec.Actions;

namespace Games.Core.Ai
{
    public enum SkillKind { Damage, Heal, Buff, Sap, Fire, Unknown }

    public enum BuffStat { None = -1, Attack = 0, Defense = 1, Dodge = 2 }

    /// <summary>
    /// Một cấp của một kỹ năng như mô tả của nó nói (SkillEffect của app/core/src/battle_actions.rs): loại quyết định cách chấm,
    /// Unknown thì không bao giờ dùng.
    /// </summary>
    public sealed class SkillEffect
    {
        public int Id, Level, Cost;
        public SkillKind Kind = SkillKind.Unknown;
        /// <summary>"gây N sát thương": K của công thức sát thương; −1 khi không có.</summary>
        public int Damage = -1;
        /// <summary>"phá hủy (từ min đến) max vùng HxW".</summary>
        public int AreaMin, AreaMax, AreaH, AreaW;
        public bool Areas;
        /// <summary>"phá hủy ngẫu nhiên từ a đến b quân cờ".</summary>
        public int RandomMin, RandomMax;
        public bool Random;
        /// <summary>"phá hủy N hàng ngang / dọc".</summary>
        public int Rows, Cols;
        /// <summary>"Phục hồi N% sinh lực": phần HP tối đa hồi.</summary>
        public double Heal;
        /// <summary>"có P% cơ hội hấp thu N sinh lực".</summary>
        public double DrainChance;
        public int DrainHp;
        /// <summary>"có P% cơ hội làm đối phương bị giảm N lực phòng thủ trong T lượt".</summary>
        public double WeakenChance;
        public int WeakenAmount, WeakenTurns;
        /// <summary>"Tăng N lực tấn công / lực phòng thủ / né tránh … trong T lượt".</summary>
        public BuffStat Buff = BuffStat.None;
        public int BuffAmount, BuffTurns;
        /// <summary>"Tăng N% …": <see cref="BuffAmount"/> là % chỉ số gốc, không phải số cộng thẳng.</summary>
        public bool BuffPercent;
        /// <summary>"Triệt tiêu N% năng lượng của kẻ thù": phần nội lực của quái bị lấy.</summary>
        public double Sap;
        /// <summary>"Biến từ a đến b quân cờ thành kiếm lửa".</summary>
        public int FireMin, FireMax;
        public bool Fire;
        /// <summary>Khả năng giữ lượt: 1 với "Được đi tiếp", P với "có P% cơ hội đi tiếp", 0 khi không nói.</summary>
        public double KeepTurn;

        public bool IsBuff => Kind == SkillKind.Buff;

        /// <summary>Kỹ năng này với giá khác.</summary>
        public SkillEffect Priced(int cost)
        {
            var e = (SkillEffect)MemberwiseClone();
            e.Cost = cost;
            return e;
        }
    }

    /// <summary>Một hành động của mình và điểm (tính bằng HP), như Scored của battle_actions.rs.</summary>
    public sealed class ScoredAction
    {
        public AutoChoiceKind Kind;
        public Move Move;
        public int SkillId = -1;
        public BattleItem? Item;
        public bool HpPotion;
        public double Score;
        /// <summary>Nước đổi chỗ: trên bàn có nước nên ăn trước khi uống bình (<see cref="AiPick.EatFirst"/>).</summary>
        public bool EatFirst;
        /// <summary>Nước đổi chỗ: loại ăn trước của chính nước này (<see cref="AiPick.First"/>).</summary>
        public EatRank First;
        /// <summary>Nước đổi chỗ chỉ thêm nội lực: ăn âm dương, không ăn kiếm nào.</summary>
        public bool OnlyMana;
        /// <summary>Chưởng gây sát thương (<see cref="SkillKind.Damage"/>) và điểm của nó khi không tính giá nội lực.</summary>
        public bool Strikes;
        /// <summary>Hỏa Kiếm Thuật (<see cref="SkillKind.Fire"/>).</summary>
        public bool Fires;
        public double FreeScore;
        /// <summary>Bình: điểm để so với việc khác (<see cref="AutoActions.Choose"/>), phần hồi được tính
        /// (<see cref="AutoAiSpec.Actions.HpPotionWorth"/>, <see cref="AutoAiSpec.Actions.ManaPotionWorth"/>) trừ nước đáp của quái, không
        /// trừ giá bình như <see cref="Score"/>.</summary>
        public double Worth;
    }

    /// <summary>Một bình trong túi được phép uống ở lượt này: ô, máu hồi, nội lực thêm (theo luật của server, world.toml).</summary>
    public struct AiPotion
    {
        public BattleItem Item;
        public bool Hp;
        public double HpGain, ManaGain;
    }

    /// <summary>
    /// Chọn hành động của một lượt: chuyển từ app/core/src/battle_actions.rs (v3, docs/app/events/07-auto-battle.md#chọn-hành-động).
    /// Mọi hành động chấm trên cùng một thang (HP): nước đổi chỗ tốt nhất (<see cref="AutoAi.BestMove"/>), mỗi kỹ năng đã học đủ nội
    /// lực, mỗi bình được phép uống. Giá trị của kỹ năng lấy từ mô tả (Resources/SkillTree.txt, như s2c/30 của game gốc) và công
    /// thức sát thương; chỗ bị phá đoán bằng các mẫu ngẫu nhiên có hạt giống theo bàn.
    /// </summary>
    // docs/app/auto-fight-levels.md#chọn-hành-động
    public static class AutoActions
    {
        static readonly Dictionary<long, SkillEffect> Cache = new Dictionary<long, SkillEffect>();

        // Các mẫu như regex không cờ của battle-actions.ts (số là chữ số ASCII); chữ của mô tả kỹ năng (server) ở ServerTextSpec.Skill.
        static readonly Regex DamageRx = new Regex(ServerTextSpec.Skill.Damage, RegexOptions.CultureInvariant);
        static readonly Regex AreasFromTo = new Regex(ServerTextSpec.Skill.AreasFromTo, RegexOptions.CultureInvariant);
        static readonly Regex AreasN = new Regex(ServerTextSpec.Skill.AreasN, RegexOptions.CultureInvariant);
        static readonly Regex RandomRx = new Regex(ServerTextSpec.Skill.Random, RegexOptions.CultureInvariant);
        static readonly Regex RowsRx = new Regex(ServerTextSpec.Skill.Rows, RegexOptions.CultureInvariant);
        static readonly Regex ColsRx = new Regex(ServerTextSpec.Skill.Cols, RegexOptions.CultureInvariant);
        static readonly Regex DrainRx = new Regex(ServerTextSpec.Skill.Drain, RegexOptions.CultureInvariant);
        static readonly Regex WeakenRx = new Regex(ServerTextSpec.Skill.Weaken, RegexOptions.CultureInvariant);
        static readonly Regex HealRx = new Regex(ServerTextSpec.Skill.Heal, RegexOptions.CultureInvariant);
        static readonly Regex SapRx = new Regex(ServerTextSpec.Skill.Sap, RegexOptions.CultureInvariant);
        static readonly Regex FireRx = new Regex(ServerTextSpec.Skill.Fire, RegexOptions.CultureInvariant);
        static readonly (string text, BuffStat stat)[] BuffTexts =
        {
            (ServerTextSpec.Skill.BuffAttack, BuffStat.Attack), (ServerTextSpec.Skill.BuffDefense, BuffStat.Defense),
            (ServerTextSpec.Skill.BuffDodge, BuffStat.Dodge),
        };
        static readonly Regex[] BuffRx = Array.ConvertAll(BuffTexts,
            b => new Regex(ServerTextSpec.Skill.BuffHead + Regex.Escape(b.text) + ServerTextSpec.Skill.BuffTail, RegexOptions.CultureInvariant));

        static int N(Group g) => int.Parse(g.Value, NumberStyles.Integer, CultureInfo.InvariantCulture);

        /// <summary>skill_effect của battle_actions.rs: một cấp của kỹ năng làm gì, đọc từ mô tả.</summary>
        public static SkillEffect Parse(int id, int level, string d, int cost)
        {
            var e = new SkillEffect { Id = id, Level = level, Cost = cost };
            d ??= "";
            Match m;
            if ((m = DamageRx.Match(d)).Success) { e.Damage = N(m.Groups[1]); e.Kind = SkillKind.Damage; }
            if ((m = AreasFromTo.Match(d)).Success)
            {
                e.Areas = true;
                e.AreaMin = N(m.Groups[1]); e.AreaMax = N(m.Groups[2]); e.AreaH = N(m.Groups[3]); e.AreaW = N(m.Groups[4]);
            }
            else if ((m = AreasN.Match(d)).Success)
            {
                e.Areas = true;
                e.AreaMin = e.AreaMax = N(m.Groups[1]); e.AreaH = N(m.Groups[2]); e.AreaW = N(m.Groups[3]);
            }
            if ((m = RandomRx.Match(d)).Success) { e.Random = true; e.RandomMin = N(m.Groups[1]); e.RandomMax = N(m.Groups[2]); }
            if ((m = RowsRx.Match(d)).Success) e.Rows = N(m.Groups[1]);
            if ((m = ColsRx.Match(d)).Success) e.Cols = N(m.Groups[1]);
            if ((m = DrainRx.Match(d)).Success) { e.DrainChance = N(m.Groups[1]) / 100.0; e.DrainHp = N(m.Groups[2]); }
            if ((m = WeakenRx.Match(d)).Success)
            {
                e.WeakenChance = N(m.Groups[1]) / 100.0; e.WeakenAmount = N(m.Groups[2]); e.WeakenTurns = N(m.Groups[3]);
            }
            if ((m = HealRx.Match(d)).Success) { e.Heal = N(m.Groups[1]) / 100.0; e.Kind = SkillKind.Heal; }
            for (int i = 0; i < BuffRx.Length; i++)
                if ((m = BuffRx[i].Match(d)).Success)
                {
                    e.Buff = BuffTexts[i].stat; e.BuffAmount = N(m.Groups[1]); e.BuffPercent = m.Groups[2].Length > 0; e.BuffTurns = N(m.Groups[3]);
                    e.Kind = SkillKind.Buff;
                }
            if ((m = SapRx.Match(d)).Success) { e.Sap = N(m.Groups[1]) / 100.0; e.Kind = SkillKind.Sap; }
            if ((m = FireRx.Match(d)).Success)
            {
                e.Fire = true; e.FireMin = N(m.Groups[1]); e.FireMax = N(m.Groups[2]);
                e.KeepTurn = N(m.Groups[3]) / 100.0;
                e.Kind = SkillKind.Fire;
            }
            if (d.Contains(ServerTextSpec.Skill.KeepTurn)) e.KeepTurn = 1;
            return e;
        }

        /// <summary>Hiệu ứng của kỹ năng <paramref name="id"/> ở cấp <paramref name="level"/> theo bảng kỹ năng; null khi bảng không có.</summary>
        public static SkillEffect? Effect(SkillTree? tree, int id, int level)
        {
            SkillLevel? l = tree?.Get(id)?.At(level);
            if (l == null) return null;
            long key = ((long)id << 16) | (uint)level;
            lock (Cache)
            {
                if (Cache.TryGetValue(key, out SkillEffect hit)) return hit;
                SkillEffect e = Parse(id, level, l.Description, l.Mana > 0 ? l.Mana : BattleSkillSpec.Cost(id));
                Cache[key] = e;
                return e;
            }
        }

        /// <summary>Các kỹ năng đã học của <paramref name="me"/> ở cấp của chúng (learnt_skills), bỏ các kỹ năng trong <paramref name="skip"/>.</summary>
        public static List<SkillEffect> Learnt(SkillTree? tree, Fighter me, ICollection<int>? skip = null)
        {
            var list = new List<SkillEffect>();
            if (tree == null || me?.Skills == null) return list;
            foreach (FighterSkill skill in me.Skills)
            {
                int id = skill.Id;
                if (skip != null && skip.Contains(id)) continue;
                int level = me.SkillLevel(id);
                if (level < 1) continue;
                SkillEffect? e = Effect(tree, id, level);
                if (e != null) list.Add(e);
            }
            return list;
        }

        /// <summary>Sát thương trung bình của kỹ năng đánh trước khi thấy bàn (skill_damage): 3 kiếm cộng khoảng một kiếm bị phá, cộng K.</summary>
        public static double SkillDamage(SkillEffect e, double sword) =>
            e.Kind == SkillKind.Damage ? sword * AiActions.SkillGuessSwords + Math.Max(0, e.Damage) * AiActions.KeepK : 0;

        /// <summary>skill_worth: sát thương trên mỗi nội lực tốt nhất trong các kỹ năng đánh, là (sát thương, giá); (0, 0) khi không có.</summary>
        public static (double damage, double cost) SkillWorth(double sword, IReadOnlyList<SkillEffect> skills)
        {
            (double damage, double cost) best = (0, 0);
            foreach (SkillEffect e in skills)
                if (e.Kind == SkillKind.Damage && e.Cost > 0 && (best.cost <= 0 || SkillDamage(e, sword) / e.Cost > best.damage / best.cost))
                    best = (SkillDamage(e, sword), e.Cost);
            return best;
        }

        /// <summary>mob_threat: nhiều nhất nước sau của quái lấy được, bốn kiếm (gấp đôi khi đầy sức mạnh) hay kỹ năng khi đủ nội lực. Trận tính
        /// giờ đã thấy quái đánh (<see cref="AiSide.Blow"/>): đòn nặng nhất có thể của nó.</summary>
        public static double MobThreat(in AiSide mob)
        {
            if (mob.Blow > 0) return mob.Blow * AutoAiSpec.TimedWorstBlow;
            double swords = 4 * mob.Sword * (mob.Full ? AutoAiSpec.FullFactor : 1);
            double skill = mob.SkillCost > 0 && mob.Mana >= mob.SkillCost ? mob.SkillDamage : 0;
            return Math.Max(swords, skill);
        }

        /// <summary>Máu, nội lực một bình cho (luật dùng của server: Hoàn Linh Dược ⌊25% HP tối đa⌋, bình máu khác +50, bình nội lực +25).</summary>
        public static AiPotion Potion(BattleItem it, double hpMax)
        {
            var p = new AiPotion { Item = it, Hp = it.Potion };
            if (it.Potion) p.HpGain = it.ItemId == AiActions.PercentPotion ? Math.Floor(AiActions.PercentPotionShare * hpMax) : AiActions.FlatPotionHp;
            else p.ManaGain = AiActions.ManaPotion;
            return p;
        }

        /// <summary>
        /// best_action của battle_actions.rs: nước đổi chỗ tốt nhất, mỗi kỹ năng đủ nội lực, mỗi bình; tốt nhất trước (sắp ổn định: bằng
        /// điểm thì nước đổi chỗ, rồi kỹ năng theo thứ tự, rồi bình). <paramref name="buffs"/>: số nước còn lại (như máy chủ đếm) của các kỹ năng
        /// tăng chỉ số đã dùng (theo <see cref="BuffStat"/>), chưa hết thì không dùng lại.
        /// </summary>
        public static List<ScoredAction> Best(Board b, in AiSide me, in AiSide mob, AiStrategy s, IReadOnlyList<SkillEffect> skills,
            IReadOnlyList<AiPotion> potions, int[]? buffs = null, int[]? rank = null)
        {
            var all = new List<ScoredAction>();
            AiPick? pick = AutoAi.BestMove(b, me, mob, s, rank);
            double perMana = me.SkillCost > 0 ? me.SkillDamage / me.SkillCost : 0;
            if (pick != null) all.Add(new ScoredAction { Kind = AutoChoiceKind.Swap, Move = pick.Move, Score = pick.Score, EatFirst = pick.EatFirst, First = pick.First,
                OnlyMana = s.Trial == null && pick.Outcome!.Count(Piece.YinYang) > 0 && pick.Outcome.Count(Piece.Sword) == 0 });
            var castable = new List<SkillEffect>();
            if (skills != null)
                foreach (SkillEffect e in skills)
                    if (e.Kind != SkillKind.Unknown && me.Mana >= e.Cost &&
                        (e.Buff == BuffStat.None || buffs == null || buffs[(int)e.Buff] <= 0))
                        castable.Add(e);
            // Nội lực tiêu bị tính giá (Spend), trừ khi thanh đã quá đầy để kỹ năng rẻ nhất dùng sau mà không mất phần nhận thêm, khi nước
            // sau của quái có thể hết trận (nội lực còn lại lúc hết trận mất), hay khi còn bình nội lực để nạp lại.
            double cheapest = double.PositiveInfinity;
            foreach (SkillEffect e in castable) cheapest = Math.Min(cheapest, e.Cost);
            bool refill = false;
            if (potions != null)
                foreach (AiPotion p in potions)
                    if (p.ManaGain > 0) refill = true;
            bool charged = s.Reply != 0 && me.Mana + cheapest <= me.ManaMax && me.Hp > MobThreat(mob) && !refill;
            double swapScore = pick?.Score ?? 0;
            foreach (SkillEffect e in castable)
            {
                double price = charged ? perMana * AiActions.Spend : 0;
                double v = SkillScore(b, e, me, mob, s, price, perMana, swapScore);
                all.Add(new ScoredAction { Kind = AutoChoiceKind.Skill, SkillId = e.Id, Score = v, Strikes = e.Kind == SkillKind.Damage, Fires = e.Kind == SkillKind.Fire, FreeScore = v + price * e.Cost });
            }
            if ((s.Reply != 0 || s.Timed) && potions != null)
                foreach (AiPotion p in potions)
                {
                    double hp = p.HpGain > 0 ? Math.Min(Math.Max(0, me.HpMax - me.Hp), p.HpGain) : 0;
                    double mana = p.ManaGain > 0 ? Math.Min(Math.Max(0, me.ManaMax - me.Mana), p.ManaGain) : 0;
                    if (hp <= 0 && mana <= 0) continue;
                    double gain = hp + mana * perMana;
                    double share = p.Hp ? AiActions.HpPotionShare : AiActions.MpPotionShare;
                    double cost = Math.Min(share * me.HpMax, gain + AiActions.PotionMargin);
                    AiSide after = me;
                    after.Hp = me.Hp + hp;
                    after.Mana = me.Mana + mana;
                    double answer = s.Reply == 0 ? 0 : s.Reply * AutoAi.AnswerValue(b, mob, after, s), score = gain - cost - answer;
                    // Phần thêm của bản làm lại (thử Online 04/12): nước đáp chỉ thấy các ô đã biết, viên mới rơi xuống thì không. Máu không
                    // chịu nổi đòn mạnh nhất quái có thể đánh ở lượt sau (mob_threat) thì bình máu đứng trên mọi việc trừ việc hạ được quái.
                    if (p.Hp && me.Hp <= MobThreat(mob) && after.Hp > me.Hp) score = Math.Max(score, AiActions.DangerPotion);
                    double worth = (p.Hp ? AiActions.HpPotionWorth : AiActions.ManaPotionWorth) * gain - answer;
                    all.Add(new ScoredAction { Kind = AutoChoiceKind.Item, Item = p.Item, HpPotion = p.Hp, Score = score, Worth = worth });
                }
            // Sắp ổn định (List.Sort không ổn định).
            var order = new List<(ScoredAction a, int i)>(all.Count);
            for (int i = 0; i < all.Count; i++) order.Add((all[i], i));
            order.Sort((x, y) => x.a.Score != y.a.Score ? y.a.Score.CompareTo(x.a.Score) : x.i.CompareTo(y.i));
            for (int i = 0; i < order.Count; i++) all[i] = order[i].a;
            return all;
        }

        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        /// <summary>
        /// Việc làm của lượt từ danh sách đã chấm của <see cref="Best"/>. Nước được thêm lượt đi trước cả bình máu lúc nguy (đi xong vẫn là lượt
        /// mình), chỉ sau việc gần như chắc hạ được quái (<see cref="AutoAiSpec.Actions.SureKill"/>). Việc đầu danh sách có điểm từ <see cref="AutoAiSpec.Actions.Urgent"/>
        /// (hạ được quái, bình máu lúc nguy) hay là bình máu thì đi trước. Nước nổ kiếm lửa đi trước chưởng và bình còn lại. Rồi tới các bình được phép (danh sách chỉ có bình khi ô bật, thanh
        /// dưới ngưỡng và chưa uống đủ tối đa): trên bàn còn nước ăn kiếm, hàng 4 âm dương (trận tính giờ) hay được thêm lượt (<see cref="ScoredAction.EatFirst"/>) thì chưa
        /// uống, để quái khỏi ăn mất; không còn thì uống bình máu, bình mana khi chưa đủ số bình tối thiểu (<paramref name="hpDue"/>,
        /// <paramref name="manaDue"/>), hay khi bình lợi hơn việc khác (<see cref="ScoredAction.Worth"/>). Còn lại theo điểm, đủ nội lực tung chưởng đánh thì không đi ăn thêm âm dương (kỹ năng nào trong
        /// danh sách là việc của <see cref="AutoAi.Usable"/>). <paramref name="danger"/> (máu không chịu nổi đòn mạnh nhất quái có thể đánh
        /// lượt sau, <see cref="MobThreat"/>): theo điểm, không uống bình mana. <paramref name="timed"/> (trận tính giờ): hết hàng 4 kiếm và kiếm lửa thì đủ nội
        /// lực là tung chưởng đánh (không có chưởng đánh thì Hỏa Kiếm Thuật), trước mọi nước khác. <paramref name="pump"/>: đang bơm để tung chưởng, trên bàn
        /// hết nước nên ăn trước (<see cref="EatRank"/>) thì uống bình mana.
        /// </summary>
        public static ScoredAction Choose(IReadOnlyList<ScoredAction> all, bool danger = false, bool hpDue = false, bool manaDue = false, bool timed = false,
            bool pump = false)
        {
            ScoredAction top = all[0];
            ScoredAction? swap = null;
            foreach (ScoredAction a in all)
                if (a.Kind == AutoChoiceKind.Swap) { swap = a; break; }
            EatRank first = swap?.First ?? EatRank.None;
            if (first >= EatRank.ExtraTurn && top.Score < AiActions.SureKill) return swap!;
            if (danger || top.Score >= AiActions.Urgent || top.Kind == AutoChoiceKind.Item && top.HpPotion) return top;
            if (first == EatRank.FireSword) return swap!;
            if (timed && Strike(all) is ScoredAction strike) return strike;
            if (timed && FireSkill(all) is ScoredAction fire) return fire;
            ScoredAction? hp = null, mana = null, other = null;
            bool eatFirst = false;
            foreach (ScoredAction a in all)
            {
                if (a.Kind != AutoChoiceKind.Item) other ??= a;
                else if (a.HpPotion) hp ??= a;
                else mana ??= a;
                eatFirst |= a.EatFirst;
            }
            if (other == null) return top;
            if (pump && mana != null && first == EatRank.None) return hp != null && hpDue ? hp : mana;
            if (eatFirst) return Spent(other, all);
            if (hp != null && (hpDue || hp.Worth > other.Score)) return hp;
            if (mana != null && (manaDue || mana.Worth > other.Score)) return mana;
            return Spent(other, all);
        }

        // docs/app/auto-fight-levels.md#đủ-mana-thì-tung-chưởng
        /// <summary>Việc tốt nhất chỉ là ăn thêm âm dương mà đã đủ nội lực tung chưởng đánh: tung chưởng.</summary>
        static ScoredAction Spent(ScoredAction best, IReadOnlyList<ScoredAction> all)
        {
            if (!best.OnlyMana || best.First > EatRank.FourMana) return best;
            return Strike(all) ?? best;
        }

        /// <summary>Chưởng đánh đủ nội lực có điểm cao nhất khi không tính giá nội lực; null khi không có.</summary>
        static ScoredAction? Strike(IReadOnlyList<ScoredAction> all)
        {
            ScoredAction? strike = null;
            foreach (ScoredAction a in all)
                if (a.Strikes && (strike == null || a.FreeScore > strike.FreeScore)) strike = a;
            return strike;
        }

        static ScoredAction? FireSkill(IReadOnlyList<ScoredAction> all)
        {
            foreach (ScoredAction a in all)
                if (a.Fires) return a;
            return null;
        }

        /// <summary>
        /// Trung bình theo các mẫu phá của giá trị kỹ năng lúc này (skill_score): sát thương (Kill × khả năng hạ quái), máu và nội lực
        /// của các viên bị phá, trừ giá nội lực và nước đáp của quái trên bàn còn lại. Kỹ năng giữ lượt thì cộng nước sau nó.
        /// </summary>
        public static double SkillScore(Board b, SkillEffect e, in AiSide me, in AiSide mob, AiStrategy s, double costPerMana, double perMana,
            double swapScore)
        {
            bool full = me.Full;
            double charge = e.Cost * costPerMana;
            AiStrategy flat = s.Flat();
            // Hiệu lực đếm nước của cả hai bên; trận tính giờ chỉ có mình đi nên được trọn số nước.
            int moving = s.Timed ? 1 : AutoAiSpec.SidesMoving;
            if (e.Kind == SkillKind.Buff || e.Kind == SkillKind.Sap)
            {
                // Nội lực của chưởng phụ trợ lấy từ phần đang để dành cho chưởng đánh (ManaPlan): luôn tính đủ giá, kể cả khi chưởng khác
                // được miễn (trận tính giờ, còn bình nội lực), không thì nó cứ ăn mất và chưởng đánh không bao giờ đủ.
                charge = e.Cost * perMana;
                double turns = (double)e.BuffTurns / moving, swordsOff = (e.BuffPercent ? e.BuffAmount * AutoAiSpec.PercentBuffPoints : e.BuffAmount) / 3.0, v = 0;
                if (e.Buff == BuffStat.Attack) v = swordsOff * AiActions.OwnSwords * turns * (full ? AutoAiSpec.FullFactor : 1);
                else if (e.Buff == BuffStat.Defense) v = swordsOff * AiActions.MobSwords * turns;
                // Triệt tiêu X% là trừ X% nội lực TỐI ĐA (không dưới 0): game gốc cấp 1 trừ đúng 23 ở cả 32 lần, server làm theo
                // (game-server/docs/rules/battle.md). Rust tính X% nội lực đang có: ở đây theo luật đo được.
                double sapped = e.Sap > 0 ? Math.Min(mob.Mana, e.Sap * mob.ManaMax) : 0;
                if (e.Sap > 0) v = sapped * (mob.SkillCost > 0 ? mob.SkillDamage / mob.SkillCost : 0);
                AiSide mobAfter = mob;
                mobAfter.Mana = mob.Mana - sapped;
                AiSide meAfter = me;
                meAfter.Mana = me.Mana - e.Cost;
                double keep = s.Keeps ? 1 : e.KeepTurn;
                return v - charge + keep * swapScore - (keep >= 1 ? 0 : (1 - keep) * s.Reply * AutoAi.AnswerValue(b, mobAfter, meAfter, s));
            }
            var rnd = new Mulberry32((uint)(BoardHash(b) ^ e.Id));
            List<List<int>> samples = DestroyPatterns(e, rnd, s.Samples, b.Size);
            double total = 0;
            foreach (List<int> removed in samples)
            {
                Board t = b.Clone();
                if (e.Fire)
                {
                    total += FireValue(t, removed, e, me, mob, s) - charge;
                    continue;
                }
                Outcome o = removed.Count == 0 ? new Outcome() : Rules.Settle(t, null, removed);
                TrialPlan.Drown(o, s.Trial);
                double damage = 0, kill = 0;
                if (e.Kind == SkillKind.Damage)
                {
                    double least = me.Sword * (AutoAiSpec.LeastSkillSwords + o.Count(Piece.Sword)) * (full ? AutoAiSpec.FullFactor : 1);
                    double k = Math.Max(0, e.Damage);
                    damage = least + k * AiActions.KeepK;
                    kill = least >= mob.Hp ? 1 : least + k >= mob.Hp ? AiActions.KeepK : 0;
                }
                double missing = me.HpMax - me.Hp;
                if (double.IsNaN(missing) || missing < 0) missing = 0;
                double healed = Math.Min(missing,
                    o.Count(Piece.Heart) * me.Heart + Math.Floor(e.Heal * me.HpMax) + e.DrainChance * e.DrainHp);
                if (double.IsNaN(healed)) healed = 0;
                double mana = Math.Min(Math.Max(0, me.ManaMax - (me.Mana - e.Cost)), o.Count(Piece.YinYang) * me.YinYang);
                double power = full ? 0 : Math.Min(Math.Max(0, me.PowerMax - me.Power), o.Count(Piece.Peach) * me.Peach);
                double v = damage + healed + mana * perMana + (me.PowerMax > 0 ? power / me.PowerMax * AutoAiSpec.PowerSwords * me.Sword : 0) - charge;
                v += TrialPlan.Worth(o, me, s.Trial);
                if (e.WeakenChance > 0) v += e.WeakenChance * e.WeakenAmount / 3.0 * AiActions.OwnSwords * e.WeakenTurns / moving;
                AiSide meAfter = me;
                meAfter.Hp = me.Hp + healed;
                meAfter.Mana = me.Mana - e.Cost + mana;
                meAfter.Power = full ? 0 : me.Power + power;
                AiSide mobAfter = mob;
                mobAfter.Hp = mob.Hp - damage;
                int extra = o.ExtraTurns + (e.KeepTurn >= 1 ? 1 : 0);
                if (extra > 0 && s.Lookahead == 0) v += s.ExtraTurn * me.Sword;
                v += AutoAi.Rest(t, extra, meAfter, mobAfter, s, flat);
                total += kill * AutoAiSpec.Kill + (1 - kill) * v;
            }
            return total / samples.Count;
        }

        /// <summary>Hỏa Kiếm Thuật (fire_value): các ô chọn thành Kiếm lửa, chuỗi rơi như sau một nước đổi chỗ; giữ lượt theo khả năng ghi.</summary>
        static double FireValue(Board t, List<int> cells, SkillEffect e, in AiSide me, in AiSide mob, AiStrategy s)
        {
            foreach (int i in cells) t[i] = Piece.FireSword;
            AiStrategy flat = s.Flat();
            Outcome o = Rules.Settle(t, null);
            TrialPlan.Drown(o, s.Trial);
            double v = AutoAi.MoveValue(o, me, mob, flat);
            if (v >= AutoAiSpec.Kill) return v;
            double keep = o.ExtraTurn || s.Keeps ? 1 : e.KeepTurn;
            double hit = o.Count(Piece.Sword) * me.Sword * (me.Full ? AutoAiSpec.FullFactor : 1);
            AiSide meAfter = me;
            meAfter.Mana = me.Mana - e.Cost;
            AiSide mobAfter = mob;
            mobAfter.Hp = mob.Hp - hit;
            double next = s.Timed && s.Lookahead > 0 ? s.Lookahead * AutoAi.BestNextTwo(t, meAfter, mobAfter, flat)
                : s.Timed ? 0 : AutoAi.BestNext(t, meAfter, mobAfter, flat);
            // Đi tiếp được thì quái vẫn đáp sau nước kế (như AutoAi.Rest).
            return v + keep * next - (s.Keeps ? 0 : s.Reply * AutoAi.AnswerValue(t, mobAfter, meAfter, s));
        }

        /// <summary>
        /// Các bộ ô kỹ năng có thể phá (destroy_patterns): <paramref name="n"/> lần đặt ngẫu nhiên vùng, ô, hàng hay cột của nó; một bộ
        /// rỗng với kỹ năng không phá gì. Các vùng có thể chồng nhau.
        /// </summary>
        public static List<List<int>> DestroyPatterns(SkillEffect e, Mulberry32 rnd, int n, int size)
        {
            var list = new List<List<int>>();
            if (!e.Areas && !e.Random && e.Rows <= 0 && e.Cols <= 0 && !e.Fire)
            {
                list.Add(new List<int>());
                return list;
            }
            int cells = size * size;
            for (int k = 0; k < Math.Max(1, n); k++) list.Add(One());
            return list;

            int Between(int min, int max) => min + (int)Math.Floor(rnd.Next() * (max - min + 1));

            List<int> Pick(int count, int of)
            {
                var all = new List<int>(of);
                for (int i = 0; i < of; i++) all.Add(i);
                count = Math.Max(0, Math.Min(count, of));
                for (int i = 0; i < count; i++)
                {
                    int j = i + (int)Math.Floor(rnd.Next() * (of - i));
                    (all[i], all[j]) = (all[j], all[i]);
                }
                all.RemoveRange(count, all.Count - count);
                return all;
            }

            List<int> One()
            {
                var r = new List<int>();
                if (e.Areas)
                {
                    var seen = new bool[cells];
                    for (int k = Between(e.AreaMin, e.AreaMax); k > 0; k--)
                    {
                        int r0 = (int)Math.Floor(rnd.Next() * (size - e.AreaH + 1));
                        int c0 = (int)Math.Floor(rnd.Next() * (size - e.AreaW + 1));
                        for (int dr = 0; dr < e.AreaH; dr++)
                            for (int dc = 0; dc < e.AreaW; dc++)
                            {
                                int i = (r0 + dr) * size + c0 + dc;
                                if (i >= 0 && i < cells && !seen[i]) { seen[i] = true; r.Add(i); }
                            }
                    }
                    return r;
                }
                if (e.Random) return Pick(Math.Min(Between(e.RandomMin, e.RandomMax), cells), cells);
                if (e.Rows > 0)
                {
                    foreach (int row in Pick(Math.Min(e.Rows, size), size))
                        for (int c = 0; c < size; c++) r.Add(row * size + c);
                    return r;
                }
                if (e.Cols > 0)
                {
                    foreach (int col in Pick(Math.Min(e.Cols, size), size))
                        for (int row = 0; row < size; row++) r.Add(row * size + col);
                    return r;
                }
                if (e.Fire) return Pick(Between(e.FireMin, e.FireMax), cells);
                return r;
            }
        }

        /// <summary>Hạt giống các mẫu phá (board_hash): FNV-1a trên giá trị ô + 3.</summary>
        public static int BoardHash(Board b)
        {
            uint h = 0x811c9dc5;
            foreach (short v in b.Cells) h = unchecked((h ^ (uint)(v + 3)) * 0x01000193);
            return unchecked((int)h);
        }
    }

    /// <summary>mulberry32 (bộ sinh số của battle-actions.ts): cùng hạt giống cho cùng dãy số trong [0, 1).</summary>
    public sealed class Mulberry32
    {
        uint _state;

        public Mulberry32(uint seed) { _state = seed; }

        public double Next()
        {
            unchecked
            {
                _state += 0x6d2b79f5;
                uint t = _state;
                t = (t ^ (t >> 15)) * (t | 1);
                t ^= t + (t ^ (t >> 7)) * (t | 61);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }
    }
}
