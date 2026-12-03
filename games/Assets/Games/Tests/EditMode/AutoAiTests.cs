using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Ai;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.Specs;
using NUnit.Framework;
using L = Games.Core.Specs.AutoAiSpec.Levels;

namespace Games.Tests
{
    // docs/app/auto-fight-levels.md
    public class AutoAiTests
    {
        static SkillTree _tree;
        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        AutoPlayConfig _auto;

        [SetUp]
        public void Begin()
        {
            _auto = AutoPlay.Settings;
            AutoPlay.Settings = new AutoPlayConfig();
        }

        [TearDown]
        public void End() => AutoPlay.Settings = _auto;

        /// <summary>Bàn 8×8 theo chữ: S kiếm, H tim, Y âm dương, P đào, '.' ô lấp (giọt nước, ngôi sao, thỏi vàng xếp chéo, không tạo hàng).</summary>
        static Board B(params string[] rows)
        {
            var b = new Board();
            short[] filler = { Piece.Drop, Piece.Star, Piece.Gold };
            for (int r = 0; r < b.Size; r++)
                for (int c = 0; c < b.Size; c++)
                {
                    char ch = rows[r][c];
                    b[r, c] = ch switch
                    {
                        'S' => Piece.Sword,
                        'H' => Piece.Heart,
                        'Y' => Piece.YinYang,
                        'P' => Piece.Peach,
                        _ => filler[(r + 2 * c) % 3],
                    };
                }
            Assert.IsFalse(Rules.HasRun(b), "bàn thử không được có hàng sẵn:\n" + b);
            return b;
        }

        static AiSide Side(double hp, double max, double sword, double heart = 2, double mana = 0, double power = 0, double skillCost = 0) => new AiSide
        {
            Hp = hp, HpMax = max, Mana = mana, ManaMax = 100, Power = power, PowerMax = 100,
            Sword = sword, Heart = heart, YinYang = 2.5, Peach = 5, SkillCost = skillCost, SkillDamage = sword * 5,
        };

        // Kiếm: (0,7), (1,7) và (2,6); đổi (2,6)↔(2,7) thành cột 7 ba kiếm. Tim: (5,0), (6,0) và (7,1); đổi (7,0)↔(7,1) thành cột 0 ba tim.
        static readonly string[] SwordsAndHearts =
        {
            ".......S",
            ".......S",
            "......S.",
            "........",
            "........",
            "H.......",
            "H.......",
            ".H......",
        };

        static readonly string[] FourSwords =
        {
            ".......S",
            ".......S",
            "......S.",
            ".......S",
            "........",
            "H.......",
            "H.......",
            ".H......",
        };

        static readonly Move SwordMove = new Move(2, 6, 2, 7), HeartMove = new Move(7, 0, 7, 1);

        [Test]
        public void Two_levels_and_the_default_is_Sieu_cap()
        {
            Assert.AreEqual(L.Super, new AutoPlayConfig().Level);
            Assert.AreEqual(L.Super, L.Default);
            CollectionAssert.AreEqual(new[] { "Thường", "Siêu cấp" }, L.Names);
            Assert.AreEqual(L.Normal, L.Clamp(0), "Thường giữ Thường");
            Assert.AreEqual(L.Super, L.Clamp(1), "Khá của bản ba mức (1) thành Siêu cấp");
            Assert.AreEqual(L.Super, L.Clamp(2), "Giỏi của bản ba mức (2) thành Siêu cấp");
            Assert.AreEqual(L.Super, L.Clamp(7), "mức lạ thì dùng mặc định");
            Assert.AreEqual(L.Super, L.Clamp(-1), "mức lạ thì dùng mặc định");
            Assert.AreEqual(AutoChoice.Swap, new AutoAi().Decide(B(SwordsAndHearts), Start(130, 1000), new AutoPlayConfig(), false).Kind);
        }

        [Test]
        public void The_killing_move_wins_at_every_level()
        {
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 10, 30), mob = Side(25, 25, 8);
            for (int level = L.Normal; level <= L.Super; level++)
            {
                AiPick pick = AutoAi.BestMove(b, me, mob, AiStrategy.For(level), AutoAi.Ranks(null));
                Assert.AreEqual(SwordMove, pick.Move, L.Names[level] + ": ba kiếm × 10 hạ được quái 25 HP, hơn ba tim hồi 90");
                Assert.AreEqual(AutoAiSpec.Kill, pick.Score);
            }
        }

        [Test]
        public void Sieu_cap_avoids_a_move_that_hands_the_mob_a_kill()
        {
            // Mình: 10/100 HP, kiếm 1, tim 10. Quái: kiếm 20. Ba tim (hồi 30) hơn ba kiếm (3 sát thương) ở một nước, nhưng để nguyên ba
            // kiếm cho quái (60 ≥ 40 HP sau khi hồi); ăn ba kiếm thì quái hết kiếm để đánh.
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 1, 10), mob = Side(1000, 1000, 20);
            Assert.AreEqual(HeartMove, AutoAi.BestMove(b, me, mob, AiStrategy.For(L.Normal)).Move, "Thường chỉ nhìn một nước");
            Assert.AreEqual(SwordMove, AutoAi.BestMove(b, me, mob, AiStrategy.For(L.Super)).Move, "Siêu cấp: nước đáp trung bình của quái");
            Board after = b.Clone();
            after.Swap(HeartMove);
            Rules.Settle(after, null);
            // Nước đáp tính trung bình theo cách quái thật chọn: sau ba tim, quá nửa số lần quái chọn đúng ba kiếm hạ được mình.
            Assert.Greater(AutoAi.AnswerValue(after, mob, me, AiStrategy.For(L.Super)), 0.5 * AutoAiSpec.Kill, "sau ba tim quái thường hạ được mình");
        }

        [Test]
        public void Sieu_cap_avoids_handing_the_mob_an_extra_turn()
        {
            // Bốn kiếm của quái sẵn ở cột 7 nếu mình không phá: (0,7), (1,7), (3,7) và (2,6) — quái đổi (2,6)↔(2,7) được bốn kiếm, đi tiếp.
            Board b = B(FourSwords);
            AiSide me = Side(90, 100, 1, 10), mob = Side(1000, 1000, 20);
            Assert.AreEqual(HeartMove, AutoAi.BestMove(b, me, mob, AiStrategy.For(L.Normal)).Move);
            Assert.AreEqual(SwordMove, AutoAi.BestMove(b, me, mob, AiStrategy.For(L.Super)).Move, "Siêu cấp lấy bốn kiếm trước quái");
        }

        [Test]
        public void Equal_moves_follow_the_piece_order()
        {
            // Máu đầy, sức mạnh đầy, không kỹ năng: tim và âm dương đều không đáng gì, hai nước bằng điểm.
            Board b = B(
                "........",
                "........",
                "HH.H....",
                "........",
                "........",
                "YY.Y....",
                "........",
                "........");
            AiSide me = Side(100, 100, 10, 2, 0, 100), mob = Side(1000, 1000, 8);
            AiStrategy s = AiStrategy.For(L.Normal);
            Assert.AreEqual(new Move(2, 2, 2, 3), AutoAi.BestMove(b, me, mob, s, AutoAi.Ranks(new[] { 0, 1, 2, 3, 4, 5, 6 })).Move, "mặc định: tim trước");
            Assert.AreEqual(new Move(5, 2, 5, 3), AutoAi.BestMove(b, me, mob, s, AutoAi.Ranks(new[] { 2, 1, 0, 3, 4, 5, 6 })).Move, "âm dương xếp trước");
            var cfg = new AutoPlayConfig { Level = L.Normal, Potion = false, PieceOrder = new[] { 2, 1, 0, 3, 4, 5, 6 } };
            BattleStart start = Start(130, 1000);
            start.Player.Power = start.Player.PowerMax;
            Assert.AreEqual(new Move(5, 2, 5, 3), new AutoAi().Decide(b, start, cfg, false).Move, "Decide đọc thứ tự trong AutoPlayConfig");
        }

        static BattleStart Start(int hp, int mobHp, int mana = 0)
        {
            var start = new BattleStart
            {
                Player = new Fighter
                {
                    Id = "hero", Hp = hp, HpMax = 130, Mana = mana, ManaMax = 100, PowerMax = 100,
                    Skills = new[] { 1000 }, SkillLevels = new[] { 1 },
                },
                Opponent = new Fighter { Id = "mob", IsMob = true, Hp = mobHp, HpMax = mobHp, ManaMax = 100, PowerMax = 100, Skills = new[] { 1000 }, SkillLevels = new[] { 1 } },
            };
            start.Items.Add(new BattleItem { Slot = 3, ItemId = 0, Quantity = 4, Potion = true });
            return start;
        }

        [Test]
        public void Sieu_cap_casts_when_the_skill_kills_and_keeps_mana_when_a_swap_is_worth_more()
        {
            Board b = B(SwordsAndHearts);
            var sieuCap = new AutoPlayConfig { Skill = 1000, Level = L.Super };
            AutoChoice c = new AutoAi().Decide(b, Start(130, 25, 25), sieuCap, false);
            Assert.AreEqual(AutoChoice.Skill, c.Kind, "ba kiếm ít nhất của kỹ năng (30) hạ được quái 25 HP");
            Assert.AreEqual(1000, c.SkillId);
            Board four = B(FourSwords);
            AutoChoice keep = new AutoAi().Decide(four, Start(130, 1000, 25), sieuCap, false);
            Assert.AreEqual(AutoChoice.Swap, keep.Kind, "quái 1000 HP, nội lực chưa gấp đôi giá: bốn kiếm được đi tiếp đáng hơn kỹ năng");
            Assert.AreEqual(SwordMove, keep.Move);
            Assert.AreEqual(AutoChoice.Skill, new AutoAi().Decide(four, Start(130, 1000, 50), sieuCap, false).Kind, "nội lực ≥ 2 × giá thì dùng");
            Assert.AreEqual(AutoChoice.Skill, new AutoAi().Decide(four, Start(130, 1000, 25), new AutoPlayConfig { Skill = 1000, Level = L.Normal }, false).Kind,
                "Thường giữ luật cũ: đủ nội lực là dùng");
            Assert.AreEqual(AutoChoice.Swap, new AutoAi().Decide(b, Start(130, 25, 25), sieuCap, true).Kind, "máy chủ vừa từ chối thì không thử lại kỹ năng");
        }

        [Test]
        public void Potion_rule_is_the_same_at_every_level()
        {
            Board b = B(SwordsAndHearts);
            for (int level = L.Normal; level <= L.Super; level++)
            {
                var cfg = new AutoPlayConfig { Level = level, Potion = true, PotionPct = 30 };
                AutoChoice c = new AutoAi().Decide(b, Start(20, 1000), cfg, false);
                Assert.AreEqual(AutoChoice.Item, c.Kind, L.Names[level]);
                Assert.AreEqual(3, c.Slot);
                cfg.PotionTaken = true;
                Assert.AreEqual(AutoChoice.Swap, new AutoAi().Decide(b, Start(20, 1000), cfg, false).Kind, "đã uống trong trận");
            }
        }

        [Test]
        public void Learns_damage_per_sword_and_heal_per_heart_from_results()
        {
            var ai = new AutoAi();
            Assert.AreEqual(AutoAiSpec.Prior.OwnSword, ai.Sword(0));
            Board b = B(SwordsAndHearts);
            b.Swap(SwordMove);
            Outcome o = Rules.Settle(b, null);
            Assert.AreEqual(3, o.Count(Piece.Sword));
            var before = new Fighter { Id = "hero", Hp = 50, HpMax = 130, ManaMax = 100, PowerMax = 100 };
            var r = new MoveResult { Side = 0, Move = SwordMove };
            r.Units.Add(new UnitChange("hero", 90, 50, 0, 0));
            ai.Observe(r, o, before, 0);
            Assert.AreEqual((AutoAiSpec.Prior.OwnSword * AutoAiSpec.Weight.OwnSword + 90) / (AutoAiSpec.Weight.OwnSword + 3), ai.Sword(0), 1e-9);
            double learnt = ai.Sword(0);
            before.Power = before.PowerMax;
            ai.Observe(r, o, before, 0);
            Assert.AreEqual(learnt, ai.Sword(0), "đòn gấp đôi lúc đầy sức mạnh không tính");

            Board h = B(SwordsAndHearts);
            h.Swap(HeartMove);
            Outcome oh = Rules.Settle(h, null);
            var heal = new MoveResult { Side = 1, Move = HeartMove };
            heal.Units.Add(new UnitChange("mob", 0, 80, UnitChange.Same, UnitChange.Same));
            ai.Observe(heal, oh, new Fighter { Id = "mob", Hp = 50, HpMax = 200 }, 1);
            Assert.AreEqual((AutoAiSpec.Prior.Heart * AutoAiSpec.Weight.Piece + 30) / (AutoAiSpec.Weight.Piece + 3), ai.Value(1, 1), 1e-9, "quái: 30 HP / 3 tim");
            Assert.AreEqual(AutoAiSpec.Prior.Heart, ai.Value(0, 1), "tim của mình chưa thấy");

            var skill = new MoveResult { Side = 0, Skill = 1000 };
            skill.Units.Add(new UnitChange("hero", 77, 50, 0, 0));
            ai.Observe(skill, null, before, 0);
            Assert.AreEqual(77, ai.Value(0, 4), 1e-9, "sát thương kỹ năng lấy trung bình các lần đã thấy");
        }

        sealed class Stage : IBattleStage
        {
            public readonly List<Move> Swaps = new List<Move>();
            public void FillBoard(Board board) { }
            public void ClearBoard(Board board) { }
            public void SwapPieces(Move move) { }
            public void SwapBack(Move move) { }
            public void ClearWave(Wave wave, int index, int side) { }
            public void DropWave(Wave wave) { }
            public void ShowTurn(int side, bool changed) { }
            public void ShowCount(int side, int count) { }
            public void ClockStarted(int startTick, int turnMs) { }
            public void ClockStopped() { }
            public void ShowHint(Move move) { }
            public void HideHint() { }
            public void ApplyUnits(MoveResult result) { }
            public bool FightersSettled => true;
            public void TakeEnd(bool won) { }
            public void ShowEnd(bool won) { }
            public void ShowNoMoves() { }
            public void Leave() { }
            public void MobGlide(Move move) { }
            public void MobCursor(Move move) { }
            public void Waiting(bool on) { }
            public void Sound(string key) { }
            public void SendSwap(Move move) => Swaps.Add(move);
            public void SendSkill(int skill) { }
            public void SendItem(int slot) { }
            public int CastSkill(MoveResult result) => 0;
            public void RequestMobMove() { }
        }

        [Test]
        public void Battle_flow_plays_the_chosen_level_and_learns_from_its_result()
        {
            // Thường, mình đầy máu: ba kiếm (30) hơn ba tim (không hồi được gì). Mức đọc từ AutoPlay.Settings, chung cho Offline lẫn Online.
            AutoPlay.Settings = new AutoPlayConfig { Level = L.Normal, Potion = false };
            BattleStart start = Start(130, 1000);
            start.Board = (short[])B(SwordsAndHearts).Cells.Clone();
            var stage = new Stage();
            var flow = new BattleFlow(stage, start, new Random(1), new Random(2));
            flow.Begin();
            flow.OnTurn(true);
            for (int i = 0; i < 400 && !flow.AcceptsInput; i++) flow.Tick();
            Assert.IsTrue(flow.AcceptsInput);
            flow.SetAuto(true);
            for (int i = 0; i < 400 && stage.Swaps.Count == 0; i++) flow.Tick();
            CollectionAssert.AreEqual(new[] { SwordMove }, stage.Swaps);
            var r = new MoveResult { Seq = 1, Side = 0, Move = SwordMove, NextSide = 1 };
            r.Units.Add(new UnitChange("hero", 45, 130, 0, 0));
            r.Units.Add(new UnitChange("mob", UnitChange.Same, 955, UnitChange.Same, UnitChange.Same));
            flow.OnResult(r);
            for (int i = 0; i < 400 && flow.Ai.Observed == 0; i++) flow.Tick();
            Assert.AreEqual((AutoAiSpec.Prior.OwnSword * AutoAiSpec.Weight.OwnSword + 45) / (AutoAiSpec.Weight.OwnSword + 3), flow.Ai.Sword(0), 1e-9,
                "BattleFlow cho AutoAi học sát thương mỗi kiếm từ nước của mình");
        }

        // Mô phỏng: cùng một bộ hạt giống, quái chọn nước như quái thật (mob_ai). "Heo vừa" 350 HP: tự chơi cũ còn thắng được một phần;
        // "Heo dai" 1000 HP: tách được hai mức.
        [TestCase(350, 120)]
        [TestCase(1000, 200)]
        public void Simulated_win_rates_rise_with_the_level(int mobHp, int battles)
        {
            int[] policies = { AutoAiSim.Random, L.Normal, L.Super };
            var rate = new double[policies.Length];
            double decideMs = 0, maxMs = 0;
            int decisions = 0;
            for (int p = 0; p < policies.Length; p++)
            {
                int won = 0;
                for (int seed = 1; seed <= battles; seed++)
                {
                    AutoAiSim.Result r = AutoAiSim.Fight(seed, policies[p], mobHp, Tree);
                    if (r.Won) won++;
                    decideMs += r.DecideMs;
                    decisions += r.Decisions;
                    maxMs = Math.Max(maxMs, r.MaxDecideMs);
                }
                rate[p] = won / (double)battles;
            }
            double avg = decisions > 0 ? decideMs / decisions : 0;
            string line = $"[AutoAi] quái {mobHp} HP, {battles} trận: ngẫu nhiên (cũ) {rate[0]:P1}, Thường {rate[1]:P1}, " +
                $"Siêu cấp {rate[2]:P1}; tính nước trung bình {avg:F2} ms, lâu nhất {maxMs:F1} ms";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log(line);
            const double margin = 0.3;
            Assert.Greater(rate[1], rate[0] + margin, "Thường hơn hẳn tự chơi cũ");
            Assert.GreaterOrEqual(rate[2], rate[1], "Siêu cấp ≥ Thường");
            Assert.Less(avg, 5, "mỗi lượt tính một lần, phải nhanh");
        }
    }
}
