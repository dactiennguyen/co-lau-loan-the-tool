using System;
using System.Collections.Generic;
using Games.Core.Ai;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;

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
        int _seq;

        public OfflineBattle(Random rng, MobAiWeights mobWeights = null)
        {
            _rng = rng ?? new Random();
            _refill = new RandomRefill(_rng);
            _mobWeights = mobWeights ?? new MobAiWeights();
        }

        public BattleStart Start { get; private set; }
        public Board Board { get; private set; }
        public int Side { get; private set; }
        public bool Over { get; private set; }

        public BattleStart Open(string playerName, int playerLevel, BattleTarget target, int playerElement = 1)
        {
            Board = Rules.NewBoard(_refill);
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
                    Skills = BuffPlayer ? (int[])BattleSkillSpec.Ids.Clone() : new[] { playerElement * BattleSkillSpec.Stride },
                },
                Opponent = new Fighter
                {
                    Id = target.MobId, Name = target.Name, Level = target.Level, IsMob = true, Sprite = target.Sprite,
                    Element = target.Element, Iq = target.Iq, Skills = new[] { MobSkill(target.Element) },
                    Hp = OfflineBattleSpec.MobHp, HpMax = OfflineBattleSpec.MobHp,
                    ManaMax = OfflineBattleSpec.ManaMax, PowerMax = OfflineBattleSpec.PowerMax,
                },
                Board = (short[])Board.Cells.Clone(),
                TurnSeconds = BattleFlowSpec.DefaultTurnSeconds,
                PlayerFirst = target.Button,
            };
            for (int i = 0; i < OfflineBattleSpec.Items.Slots.Length; i++)
                Start.Items.Add(new BattleItem { Slot = OfflineBattleSpec.Items.Slots[i], ItemId = OfflineBattleSpec.Items.Ids[i], Quantity = OfflineBattleSpec.Items.Counts[i] });
            Side = target.Button ? 0 : 1;
            return Start;
        }

        public MoveResult PlayerMove(Move m)
        {
            if (Over || Side != 0 || !Rules.IsLegal(Board, m)) return null;
            return Apply(0, m);
        }

        public static int MobSkill(int element) =>
            (element == 2 ? 2 : element == 4 ? 4 : 1) * BattleSkillSpec.Stride;

        public MoveResult PlayerSkill(int skill)
        {
            if (Over || Side != 0 || Array.IndexOf(Start.Player.Skills, skill) < 0 || Start.Player.Mana < BattleSkillSpec.Cost(skill)) return null;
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
            Finish(r, 0, false);
            return r;
        }

        public MoveResult MobMove()
        {
            if (Over || Side != 1) return null;
            Fighter mob = Start.Opponent;
            if (mob.Skills.Length > 0 && MobAi.WantsSkill(mob.Mana, BattleSkillSpec.Cost(mob.Skills[0]), _mobWeights, _rng)) return Cast(1, mob.Skills[0]);
            Move? m = MobAi.Choose(Board, _mobWeights, _rng);
            return m.HasValue ? Apply(1, m.Value) : null;
        }

        public void PassTurn()
        {
            if (!Over) Side = 1 - Side;
        }

        MoveResult Cast(int side, int skill)
        {
            var r = new MoveResult { Seq = ++_seq, Side = side, Skill = skill, SkillArg = OfflineBattleSpec.SkillArg };
            int n = Board.Size;
            if (skill == BattleSkillSpec.FireSkill)
            {
                r.Fire = true;
                int count = _rng.Next(BattleSkillSpec.Offline.FireMin, BattleSkillSpec.Offline.FireMax + 1);
                while (r.Cells.Count < count)
                {
                    int cell = _rng.Next(n * n);
                    if (!r.Cells.Contains(cell)) r.Cells.Add(cell);
                }
                foreach (int cell in r.Cells) Board[cell] = Piece.FireSword;
            }
            else if (BattleSkillSpec.Element(skill) == 2)
            {
                int count = _rng.Next(BattleSkillSpec.Offline.RandomMin, BattleSkillSpec.Offline.RandomMax + 1);
                while (r.Cells.Count < count)
                {
                    int cell = _rng.Next(n * n);
                    if (!r.Cells.Contains(cell)) r.Cells.Add(cell);
                }
            }
            else
            {
                int b = BattleSkillSpec.Offline.Block;
                for (int k = 0; k < BattleSkillSpec.Offline.Blocks; k++)
                {
                    int r0 = _rng.Next(n - b + 1), c0 = _rng.Next(n - b + 1);
                    r.Targets.Add(r0 * n + c0);
                    for (int dr = 0; dr < b; dr++)
                        for (int dc = 0; dc < b; dc++)
                            if (!r.Cells.Contains((r0 + dr) * n + c0 + dc)) r.Cells.Add((r0 + dr) * n + c0 + dc);
                }
            }
            var rec = new Recorder(_refill);
            Rules.Settle(Board, rec, r.Fire ? null : r.Cells);
            r.Refill = rec.Drawn.ToArray();
            if (Rules.LegalMoves(Board).Count == 0)
            {
                Rules.Reshuffle(Board, _rng);
                r.Reshuffle = (short[])Board.Cells.Clone();
            }
            Fighter actor = Start.Side(side), target = Start.Side(1 - side);
            actor.Mana = Math.Max(0, actor.Mana - BattleSkillSpec.Cost(skill));
            int damage = side == 0 ? BattleSkillSpec.Offline.PlayerDamage : BattleSkillSpec.Offline.MobDamage;
            target.Hp = Math.Max(0, target.Hp - damage);
            r.Units.Add(new UnitChange(actor.Id, damage, actor.Hp, actor.Mana, actor.Power));
            r.Units.Add(new UnitChange(target.Id, UnitChange.Same, target.Hp, UnitChange.Same, UnitChange.Same));
            Finish(r, side, false);
            return r;
        }

        void Finish(MoveResult r, int side, bool extra)
        {
            Fighter target = Start.Side(1 - side);
            if (target.Hp <= 0)
            {
                Over = true;
                r.End = true;
                r.Won = side == 0;
                r.ExtraTurn = false;
            }
            else if (!extra) Side = 1 - side;
        }

        MoveResult Apply(int side, Move m)
        {
            var rec = new Recorder(_refill);
            Board.Swap(m);
            Outcome o = Rules.Settle(Board, rec);
            var r = new MoveResult { Seq = ++_seq, Side = side, Move = m, Refill = rec.Drawn.ToArray(), ExtraTurn = o.ExtraTurn };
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
            actor.Hp = Math.Min(actor.HpMax, actor.Hp + o.Count(Piece.Heart) * OfflineBattleSpec.HeartHeal);
            bool buff = side == 0 && BuffPlayer;
            int manaGain = OfflineBattleSpec.YinYangMana * (buff ? OfflineBattleSpec.TestBuff.ManaFactor : 1);
            int powerGain = OfflineBattleSpec.PeachPower * (buff ? OfflineBattleSpec.TestBuff.PowerFactor : 1);
            actor.Mana = Math.Min(actor.ManaMax, actor.Mana + o.Count(Piece.YinYang) * manaGain);
            actor.Power = Math.Min(actor.PowerMax, actor.Power + o.Count(Piece.Peach) * powerGain);
            target.Hp = Math.Max(0, target.Hp - damage);
            r.Units.Add(new UnitChange(actor.Id, damage, actor.Hp, actor.Mana, actor.Power));
            r.Units.Add(new UnitChange(target.Id, UnitChange.Same, target.Hp, UnitChange.Same, UnitChange.Same));
            Finish(r, side, o.ExtraTurn);
            return r;
        }
    }
}
