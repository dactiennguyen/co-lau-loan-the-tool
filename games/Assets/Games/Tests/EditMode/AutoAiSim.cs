using System;
using Games.Core.Ai;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Dev;

namespace Games.Tests
{
    /// <summary>
    /// Đánh trận Offline (Dev/OfflineBattle) không giao diện để so các mức tự đánh: mỗi lượt của mình gọi đúng AutoAi.Decide mà
    /// BattleFlow.PlayAuto gọi, rồi cho AutoAi học từ kết quả như BattleFlow. Quái chọn nước theo mob_ai (quái thật), dùng kỹ năng
    /// nửa số lần khi đủ nội lực. Chính sách "Random" là tự chơi cũ: kỹ năng, bình, rồi MobAi trọng số 0 (ngẫu nhiên đều).
    /// </summary>
    public static class AutoAiSim
    {
        public const int Random = -1;
        public const int MaxActions = 400;

        public sealed class Result
        {
            public bool Won;
            public int Actions, Decisions;
            public double DecideMs, MaxDecideMs;
            /// <summary>Giá trị AutoAi học được cuối trận: kiếm, tim, âm dương, đào của mình; kiếm của quái.</summary>
            public double Sword, Heart, YinYang, Peach, MobSword;
        }

        public static Result Fight(int seed, int policy, int mobHp, SkillTree tree, int playerLevel = 20)
        {
            bool buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
            SkillTree aiTree = AutoAi.Tree;
            AutoAi.Tree = tree;
            try
            {
                var battle = new OfflineBattle(new System.Random(seed), AutoAi.MobWeights, tree);
                BattleStart start = battle.Open("hero", playerLevel,
                    new BattleTarget { MobId = "mob", Name = "Heo Mọi", Level = playerLevel, Element = 1, Button = seed % 2 == 0 }, 1);
                start.Opponent.Hp = start.Opponent.HpMax = mobHp;
                var cfg = new AutoPlayConfig { Skill = 1000, Potion = true, PotionPct = 30, MpPotion = true, MpPotionPct = 30, Level = policy < 0 ? 0 : policy };
                var ai = new AutoAi();
                var rng = new System.Random(seed * 7919 + 13);
                var res = new Result();
                var watch = new System.Diagnostics.Stopwatch();
                while (!battle.Over && res.Actions < MaxActions)
                {
                    int side = battle.Side;
                    Fighter before = start.Side(side).Clone();
                    Board board = battle.Board.Clone();
                    MoveResult r;
                    if (side == 1) r = battle.MobMove();
                    else
                    {
                        AutoChoice c;
                        if (policy == Random) c = OldPolicy(board, start, cfg, rng);
                        else
                        {
                            watch.Restart();
                            c = ai.Decide(board, start, cfg, false);
                            watch.Stop();
                            double ms = watch.Elapsed.TotalMilliseconds;
                            res.DecideMs += ms;
                            res.MaxDecideMs = Math.Max(res.MaxDecideMs, ms);
                            res.Decisions++;
                        }
                        switch (c.Kind)
                        {
                            case AutoChoice.Skill: r = battle.PlayerSkill(c.SkillId); break;
                            case AutoChoice.Item: if (c.HpPotion || policy == Random) cfg.PotionTaken = true; r = battle.PlayerItem(c.Slot); break;
                            case AutoChoice.Swap: r = battle.PlayerMove(c.Move); break;
                            default: r = null; break;
                        }
                    }
                    res.Actions++;
                    if (r == null)
                    {
                        battle.PassTurn();
                        continue;
                    }
                    Outcome o = null;
                    if (r.Skill <= 0 && r.Item < 0)
                    {
                        board.Swap(r.Move);
                        o = Rules.Settle(board, new ListRefill(r.Refill));
                    }
                    ai.Observe(r, o, before, side);
                }
                res.Won = battle.Over && start.Opponent.Hp <= 0;
                (res.Sword, res.Heart, res.YinYang, res.Peach, res.MobSword) = (ai.Value(0, 0), ai.Value(0, 1), ai.Value(0, 2), ai.Value(0, 3), ai.Value(1, 0));
                return res;
            }
            finally
            {
                OfflineBattle.BuffPlayer = buff;
                AutoAi.Tree = aiTree;
            }
        }

        /// <summary>Tự chơi trước khi có AutoAi (BattleFlow.PlayAuto cũ): kỹ năng khi đủ nội lực, bình, rồi một nước ngẫu nhiên.</summary>
        public static AutoChoice OldPolicy(Board board, BattleStart start, AutoPlayConfig cfg, System.Random rng)
        {
            Fighter me = start.Player;
            int skill = AutoPlay.SkillToUse(me, cfg.Skill);
            if (skill >= 0) return new AutoChoice { Kind = AutoChoice.Skill, SkillId = skill };
            if (AutoPlay.WantsPotion(cfg.Potion, me.Hp, me.HpMax, cfg.PotionPct, cfg.PotionTaken))
            {
                int slot = AutoPlay.PotionSlot(start.Items);
                if (slot >= 0) return new AutoChoice { Kind = AutoChoice.Item, Slot = slot };
            }
            Move? m = MobAi.Choose(board, new MobAiWeights(), rng);
            return m.HasValue ? new AutoChoice { Kind = AutoChoice.Swap, Move = m.Value } : new AutoChoice();
        }
    }
}
