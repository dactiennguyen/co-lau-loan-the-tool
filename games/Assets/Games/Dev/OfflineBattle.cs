using System;
using System.Collections.Generic;
using Games.Core.Ai;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.Specs;
using OfflineDestroy = Games.Dev.OfflineBattleSpec.Destroy;

namespace Games.Dev
{
    public sealed class OfflineBattle
    {
        public static bool BuffPlayer = OfflineBattleSpec.TestBuff.On;

        sealed class Recorder : IRefill
        {
            readonly IRefill _inner;
            public readonly List<short> Drawn = new List<short>();
            public Recorder(IRefill inner) { _inner = inner; }

            public short Next()
            {
                short v = _inner.Next();
                Drawn.Add(v);
                return v;
            }
        }

        readonly Random _rng;
        readonly RandomRefill _refill;
        readonly MobAiWeights _mobWeights;
        readonly SkillTree _tree;
        int _seq, _bonus;

        public OfflineBattle(Random rng, MobAiWeights mobWeights = null, SkillTree tree = null)
        {
            _rng = rng ?? new Random();
            _refill = new RandomRefill(_rng);
            _mobWeights = mobWeights ?? new MobAiWeights();
            _tree = tree ?? Games.UI.SkillTreeData.Tree;
        }

        public BattleStart Start { get; private set; }
        public Board Board { get; private set; }
        public int Side { get; private set; }
        public bool Over { get; private set; }

        public BattleStart Open(string playerName, int playerLevel, BattleTarget target, int playerElement = 1, IReadOnlyList<OwnedSkill> learned = null)
        {
            Board = Rules.NewBoard(_refill);
            (int[] skills, int[] levels) = PlayerSkills(playerElement, learned);
            int mobElement = MobElement(target.Element);
            Start = new BattleStart
            {
                Uuid = OfflineBattleSpec.Uuid,
                Player = new Fighter
                {
                    Id = playerName, Name = playerName, Level = playerLevel,
                    Hp = OfflineBattleSpec.PlayerHp, HpMax = OfflineBattleSpec.PlayerHp,
                    ManaMax = OfflineBattleSpec.ManaMax, PowerMax = OfflineBattleSpec.PowerMax,
                    Mana = BuffPlayer ? OfflineBattleSpec.ManaMax : 0,
                    Element = playerElement,
                    Skills = skills, SkillLevels = levels,
                },
                Opponent = new Fighter
                {
                    Id = target.MobId, Name = target.Name, Level = target.Level, IsMob = true, Sprite = target.Sprite,
                    Element = target.Element, Iq = target.Iq, Skills = TreeIds(mobElement), SkillLevels = MobLevels(),
                    Hp = OfflineBattleSpec.MobHp, HpMax = OfflineBattleSpec.MobHp,
                    ManaMax = OfflineBattleSpec.ManaMax, PowerMax = OfflineBattleSpec.PowerMax,
                },
                Board = (short[])Board.Cells.Clone(),
                TurnSeconds = BattleFlowSpec.DefaultTurnSeconds,
                PlayerFirst = target.Button,
            };
            for (int i = 0; i < OfflineBattleSpec.Items.Slots.Length; i++)
                Start.Items.Add(new BattleItem
                {
                    Slot = OfflineBattleSpec.Items.Slots[i], ItemId = OfflineBattleSpec.Items.Ids[i], Quantity = OfflineBattleSpec.Items.Counts[i],
                    Potion = OfflineBattleSpec.Items.Ids[i] == OfflineBattleSpec.Items.Heal,
                });
            Side = target.Button ? 0 : 1;
            _bonus = 0;
            return Start;
        }

        public MoveResult PlayerMove(Move m)
        {
            if (Over || Side != 0 || !Rules.IsLegal(Board, m)) return null;
            return Apply(0, m);
        }

        public static int MobElement(int element) => element == 2 ? 2 : element == 4 ? 4 : 1;

        static int[] TreeIds(int element)
        {
            var ids = new int[SkillTreeSpec.Slots];
            for (int i = 0; i < ids.Length; i++) ids[i] = element * BattleSkillSpec.Stride + i;
            return ids;
        }

        static int[] MobLevels()
        {
            var levels = new int[SkillTreeSpec.Slots];
            for (int i = 0; i < levels.Length; i++) levels[i] = OfflineBattleSpec.MobSkills.Level;
            return levels;
        }

        static (int[] skills, int[] levels) PlayerSkills(int element, IReadOnlyList<OwnedSkill> learned)
        {
            if (BuffPlayer)
            {
                var all = (int[])BattleSkillSpec.Ids.Clone();
                var lv = new int[all.Length];
                for (int i = 0; i < all.Length; i++) lv[i] = Math.Max(1, SkillRules.Level(learned, all[i]));
                return (all, lv);
            }
            var ids = new int[SkillTreeSpec.Slots];
            var levels = new int[SkillTreeSpec.Slots];
            for (int i = 0; i < ids.Length; i++)
            {
                int id = element * BattleSkillSpec.Stride + i;
                int level = learned != null ? SkillRules.Level(learned, id) : i == 0 ? OfflineBattleSpec.Learned.Fallback : 0;
                ids[i] = level >= 1 ? id : -1;
                levels[i] = level;
            }
            return (ids, levels);
        }

        public MoveResult PlayerSkill(int skill)
        {
            Fighter p = Start.Player;
            if (Over || Side != 0 || skill < 0 || Array.IndexOf(p.Skills, skill) < 0 || p.Mana < BattleSkillSpec.Cost(skill)) return null;
            return Cast(0, skill);
        }

        public MoveResult PlayerItem(int slot)
        {
            if (Over || Side != 0) return null;
            BattleItem it = Start.Items.Find(x => x.Slot == slot);
            if (it == null || it.Quantity <= 0) return null;
            Fighter p = Start.Player;
            if (it.ItemId == OfflineBattleSpec.Items.Heal) p.Hp = Math.Min(p.HpMax, p.Hp + p.HpMax * OfflineBattleSpec.Items.HealPercent / 100);
            else if (it.ItemId == OfflineBattleSpec.Items.Mana) p.Mana = Math.Min(p.ManaMax, p.Mana + OfflineBattleSpec.Items.ManaGain);
            else return null;
            var r = new MoveResult { Seq = ++_seq, Side = 0, Item = slot };
            r.Units.Add(new UnitChange(p.Id, OfflineBattleSpec.Items.NoDamage, p.Hp, p.Mana, p.Power));
            // Bình tốn một lượt: còn lượt thêm thì bớt một và đi tiếp (game-server/docs/rules/battle.md#thêm-lượt).
            Finish(r, 0);
            return r;
        }

        public MoveResult MobMove()
        {
            if (Over || Side != 1) return null;
            Fighter mob = Start.Opponent;
            if (mob.Skills.Length > 0 && MobAi.WantsSkill(mob.Mana, BattleSkillSpec.Cost(mob.Skills[0]), _mobWeights, _rng) && PickMobSkill(mob) is int skill)
                return Cast(1, skill);
            Move? m = MobAi.Choose(Board, _mobWeights, _rng);
            return m.HasValue ? Apply(1, m.Value) : null;
        }

        public void PassTurn()
        {
            if (Over) return;
            _bonus = 0;
            Side = 1 - Side;
        }

        int? PickMobSkill(Fighter mob)
        {
            int total = 0;
            int[] w = OfflineBattleSpec.MobSkills.Weights;
            foreach (int id in mob.Skills)
                if (id >= 0 && mob.Mana >= BattleSkillSpec.Cost(id)) total += w[BattleSkillSpec.Index(id) % w.Length];
            if (total <= 0) return null;
            int x = _rng.Next(total);
            foreach (int id in mob.Skills)
            {
                if (id < 0 || mob.Mana < BattleSkillSpec.Cost(id)) continue;
                x -= w[BattleSkillSpec.Index(id) % w.Length];
                if (x < 0) return id;
            }
            return null;
        }

        void Destroy(MoveResult r, int skill, string description)
        {
            int n = Board.Size;
            (int kind, int h, int w) p = OfflineDestroy.Pattern.TryGetValue(skill, out var found) ? found : (OfflineDestroy.None, 0, 0);
            (int min, int max) = OfflineSkillEffects.Count(description);
            int count = max >= min && max > 0 ? _rng.Next(min, max + 1) : 0;
            void Add(int cell)
            {
                if (!r.Cells.Contains(cell)) r.Cells.Add(cell);
            }
            switch (p.kind)
            {
                case OfflineDestroy.Fire:
                case OfflineDestroy.Random:
                    count = Math.Min(count, n * n);
                    while (r.Cells.Count < count) Add(_rng.Next(n * n));
                    r.Fire = p.kind == OfflineDestroy.Fire;
                    if (r.Fire) foreach (int cell in r.Cells) Board[cell] = Piece.FireSword;
                    break;
                case OfflineDestroy.Block:
                    count = Math.Min(count, (n - p.h + 1) * (n - p.w + 1));
                    while (r.Targets.Count < count)
                    {
                        int r0 = _rng.Next(n - p.h + 1), c0 = _rng.Next(n - p.w + 1);
                        if (r.Targets.Contains(r0 * n + c0)) continue;
                        r.Targets.Add(r0 * n + c0);
                        for (int dr = 0; dr < p.h; dr++)
                            for (int dc = 0; dc < p.w; dc++) Add((r0 + dr) * n + c0 + dc);
                    }
                    break;
                case OfflineDestroy.Row:
                case OfflineDestroy.Column:
                    var lines = new List<int>();
                    count = Math.Min(count, n);
                    while (lines.Count < count)
                    {
                        int line = _rng.Next(n);
                        if (!lines.Contains(line)) lines.Add(line);
                    }
                    foreach (int line in lines)
                    {
                        r.Targets.Add(p.kind == OfflineDestroy.Row ? line * n : line);
                        for (int i = 0; i < n; i++) Add(p.kind == OfflineDestroy.Row ? line * n + i : i * n + line);
                    }
                    break;
            }
        }

        // docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3
        MoveResult Cast(int side, int skill)
        {
            var r = new MoveResult { Seq = ++_seq, Side = side, Skill = skill, SkillArg = OfflineBattleSpec.SkillArg };
            Fighter actor = Start.Side(side), target = Start.Side(1 - side);
            string description = OfflineSkillEffects.Description(_tree, skill, actor.SkillLevel(skill));
            Destroy(r, skill, description);
            var rec = new Recorder(_refill);
            Outcome o = Rules.Settle(Board, rec, r.Fire ? null : r.Cells);
            r.Refill = rec.Drawn.ToArray();
            if (Rules.LegalMoves(Board).Count == 0)
            {
                Rules.Reshuffle(Board, _rng);
                r.Reshuffle = (short[])Board.Cells.Clone();
            }
            bool full = actor.PowerFull;
            actor.Mana = Math.Max(0, actor.Mana - BattleSkillSpec.Cost(skill));
            Credit(side, actor, o);
            int damage = UnitChange.Same;
            if (OfflineSkillEffects.Damages(description))
            {
                damage = SkillHit(side == 0 ? OfflineBattleSpec.PlayerSword : OfflineBattleSpec.MobSword, o.SkillCount(Piece.Sword), full,
                    OfflineSkillEffects.FlatDamage(description));
                if (full) actor.Power = 0;
                target.Hp = Math.Max(0, target.Hp - damage);
            }
            int heal = OfflineSkillEffects.HealPercent(description);
            if (heal > 0) actor.Hp = Math.Min(actor.HpMax, actor.Hp + actor.HpMax * heal / OfflineBattleSpec.Percent);
            int chance = OfflineSkillEffects.ExtraChance(description);
            r.ExtraTurns = o.ExtraTurns + (chance > 0 && _rng.Next(OfflineBattleSpec.Percent) < chance ? 1 : 0);
            r.Units.Add(new UnitChange(actor.Id, damage, actor.Hp, actor.Mana, actor.Power));
            r.Units.Add(new UnitChange(target.Id, UnitChange.Same, target.Hp, UnitChange.Same, UnitChange.Same));
            Finish(r, side);
            return r;
        }

        public static int SkillHit(int perSword, int swordsDestroyed, bool full, int flat) =>
            perSword * (OfflineBattleSpec.SkillDamage.BaseSwords + swordsDestroyed) * (full ? OfflineBattleSpec.SkillDamage.FullFactor : 1) + flat;

        public static double RunUnits(int length)
        {
            if (length >= OfflineBattleSpec.Mana.LongRun) return OfflineBattleSpec.Mana.LongRunFactor;
            if (length == OfflineBattleSpec.Mana.Pieces + 1) return OfflineBattleSpec.Mana.FourRunNum / (double)OfflineBattleSpec.Mana.Pieces;
            return 1;
        }

        public static double Units(Outcome o, short piece)
        {
            int loose = o.Count(piece) - o.RunCount(piece) - o.SkillCount(piece);
            double units = o.SkillCount(piece) + loose / (double)OfflineBattleSpec.Mana.Pieces;
            foreach ((short kind, int length) run in o.Runs)
                if (Piece.Kind(run.kind) == Piece.Kind(piece)) units += RunUnits(run.length);
            return units;
        }

        static int Scaled(double perRun, double units) => (int)Math.Round(perRun * units, MidpointRounding.AwayFromZero);

        public static (int mana, int heal, int power) Gains(Outcome o, double perRun) =>
            (Scaled(perRun, Units(o, Piece.YinYang)),
             Scaled(OfflineBattleSpec.Mana.Pieces * OfflineBattleSpec.HeartHeal, Units(o, Piece.Heart)),
             Scaled(OfflineBattleSpec.Mana.Pieces * OfflineBattleSpec.PeachPower, Units(o, Piece.Peach)));

        void Credit(int side, Fighter actor, Outcome o)
        {
            bool buff = side == 0 && BuffPlayer;
            double perRun = side == 0 ? OfflineBattleSpec.Mana.Player : OfflineBattleSpec.Mana.Mob;
            (int gainMana, int heal, int gainPower) = Gains(o, perRun);
            int mana = gainMana * (buff ? OfflineBattleSpec.TestBuff.ManaFactor : 1);
            int power = gainPower * (buff ? OfflineBattleSpec.TestBuff.PowerFactor : 1);
            actor.Hp = Math.Min(actor.HpMax, actor.Hp + heal);
            actor.Mana = Math.Min(actor.ManaMax, actor.Mana + mana);
            actor.Power = Math.Min(actor.PowerMax, actor.Power + power);
        }

        // docs/app/events/07-auto-battle.md#thêm-lượt
        void Finish(MoveResult r, int side)
        {
            Fighter target = Start.Side(1 - side);
            if (target.Hp <= 0)
            {
                Over = true;
                r.End = true;
                r.Won = side == 0;
                r.Reward = OfflineReward.For(r.Won);
                r.ExtraTurns = 0;
                return;
            }
            _bonus += r.ExtraTurns;
            if (_bonus > 0) _bonus--;
            else Side = 1 - side;
        }

        MoveResult Apply(int side, Move m)
        {
            var rec = new Recorder(_refill);
            Board.Swap(m);
            Outcome o = Rules.Settle(Board, rec);
            var r = new MoveResult { Seq = ++_seq, Side = side, Move = m, Refill = rec.Drawn.ToArray(), ExtraTurns = o.ExtraTurns };
            if (Rules.LegalMoves(Board).Count == 0)
            {
                Rules.Reshuffle(Board, _rng);
                r.Reshuffle = (short[])Board.Cells.Clone();
            }
            Fighter actor = Start.Side(side), target = Start.Side(1 - side);
            int perSword = side == 0 ? OfflineBattleSpec.PlayerSword : OfflineBattleSpec.MobSword;
            int damage = o.Count(Piece.Sword) * perSword;
            if (damage > 0 && actor.PowerFull)
            {
                damage *= OfflineBattleSpec.PowerMultiplier;
                actor.Power = 0;
            }
            Credit(side, actor, o);
            target.Hp = Math.Max(0, target.Hp - damage);
            r.Units.Add(new UnitChange(actor.Id, damage, actor.Hp, actor.Mana, actor.Power));
            r.Units.Add(new UnitChange(target.Id, UnitChange.Same, target.Hp, UnitChange.Same, UnitChange.Same));
            Finish(r, side);
            return r;
        }
    }
}
