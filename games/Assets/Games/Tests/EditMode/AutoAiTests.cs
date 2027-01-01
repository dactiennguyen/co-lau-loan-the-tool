using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Ai;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Skills;
using NUnit.Framework;

namespace Games.Tests
{
    // docs/app/auto-fight-levels.md
    public class AutoAiTests
    {
        static SkillTree _tree;
        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        /// <summary>Tự đánh đọc hiệu ứng kỹ năng từ bảng thật.</summary>
        static AutoAi Ai() => new AutoAi { Tree = Tree };

        /// <summary>Bàn 8×8 theo chữ: S kiếm, F kiếm lửa, H tim, Y âm dương, P đào, '.' ô lấp (giọt nước, ngôi sao, thỏi vàng xếp chéo, không tạo hàng).</summary>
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
                        'F' => Piece.FireSword,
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

        static readonly string[] OnlyHearts =
        {
            "........",
            "........",
            "........",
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

        // Hai bộ ba kiếm: mình ăn một thì quái vẫn còn bộ kia.
        static readonly string[] TwoSwordTriples =
        {
            ".......S",
            ".......S",
            "......S.",
            "........",
            "........",
            "S.......",
            "S.......",
            ".S......",
        };

        static readonly Move SwordMove = new Move(2, 6, 2, 7), HeartMove = new Move(7, 0, 7, 1);

        [Test]
        public void Auto_play_always_looks_ahead_and_weighs_the_mob_answer()
        {
            AiStrategy s = AiStrategy.For();
            Assert.AreEqual((1.0, 1.0, 16), (s.Reply, s.Lookahead, s.Samples), "như Strategy::win, 16 mẫu phá cho mỗi kỹ năng");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(SwordsAndHearts), Start(130, 1000), new AutoPlayConfig(), false).Kind);
        }

        [Test]
        public void The_killing_move_wins()
        {
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 10, 30), mob = Side(25, 25, 8);
            AiPick pick = AutoAi.BestMove(b, me, mob, AiStrategy.For(), AutoAi.Ranks(null));
            Assert.AreEqual(SwordMove, pick.Move, "ba kiếm × 10 hạ được quái 25 HP, hơn ba tim hồi 90");
            Assert.AreEqual(AutoAiSpec.Kill, pick.Score);
        }

        [Test]
        public void The_killing_move_is_not_put_off_while_turns_are_left()
        {
            // Còn lượt thêm: ăn tim rồi mới hạ cũng hạ được, nhưng hạ ngay thì không tốn lượt, viên mới rơi không làm mất nước đó.
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 10, 30), mob = Side(25, 25, 8);
            for (int left = 1; left <= 3; left++)
            {
                AiPick pick = AutoAi.BestMove(b, me, mob, AiStrategy.For(false, left), AutoAi.Ranks(null));
                Assert.AreEqual(SwordMove, pick.Move, $"còn {left} lượt thêm");
                Assert.AreEqual(EatRank.Kill, pick.First);
            }
            Assert.AreEqual(AutoAiSpec.KillNext, AutoAi.BestNext(b, me, mob, AiStrategy.For().Flat()), "nước kế mới hạ được thì kém hạ ngay");
        }

        [Test]
        public void Auto_play_avoids_a_move_that_hands_the_mob_a_kill()
        {
            // Mình: 10/100 HP, kiếm 1, tim 10. Quái: kiếm 20. Ba tim (hồi 30) hơn ba kiếm (3 sát thương) ở một nước, nhưng để nguyên ba
            // kiếm cho quái (60 ≥ 40 HP sau khi hồi); ăn ba kiếm thì quái hết kiếm để đánh.
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 1, 10), mob = Side(1000, 1000, 20);
            Assert.AreEqual(SwordMove, AutoAi.BestMove(b, me, mob, AiStrategy.For()).Move, "nước đáp trung bình của quái");
            Board after = b.Clone();
            after.Swap(HeartMove);
            Rules.Settle(after, null);
            // Nước đáp tính trung bình theo cách quái thật chọn: sau ba tim, quá nửa số lần quái chọn đúng ba kiếm hạ được mình.
            Assert.Greater(AutoAi.AnswerValue(after, mob, me, AiStrategy.For()), 0.5 * AutoAiSpec.Kill, "sau ba tim quái thường hạ được mình");
        }

        [Test]
        public void Auto_play_avoids_handing_the_mob_an_extra_turn()
        {
            // Bốn kiếm của quái sẵn ở cột 7 nếu mình không phá: (0,7), (1,7), (3,7) và (2,6) — quái đổi (2,6)↔(2,7) được bốn kiếm, đi tiếp.
            Board b = B(FourSwords);
            AiSide me = Side(90, 100, 1, 10), mob = Side(1000, 1000, 20);
            Assert.AreEqual(SwordMove, AutoAi.BestMove(b, me, mob, AiStrategy.For()).Move, "lấy bốn kiếm trước quái");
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
            // Một nước (không trừ nước đáp): hai nước bằng điểm hẳn.
            AiSide me = Side(100, 100, 10, 2, 0, 100), mob = Side(1000, 1000, 8);
            var s = new AiStrategy();
            Assert.AreEqual(new Move(2, 2, 2, 3), AutoAi.BestMove(b, me, mob, s, AutoAi.Ranks(new[] { 0, 1, 2, 3, 4, 5, 6 })).Move, "mặc định: tim trước");
            Assert.AreEqual(new Move(5, 2, 5, 3), AutoAi.BestMove(b, me, mob, s, AutoAi.Ranks(new[] { 2, 1, 0, 3, 4, 5, 6 })).Move, "âm dương xếp trước");
            // Decide dùng đúng thứ tự trong AutoPlayConfig để phân nước bằng điểm (có nước đáp thì hai nước trên bàn này không còn bằng
            // điểm hẳn, vì viên rơi khác nhau: so với BestMove cùng thứ tự).
            BattleStart start = Start(130, 1000);
            start.Player.Power = start.Player.PowerMax;
            start.Player.Skills = start.Opponent.Skills = new FighterSkill[0];
            int[] yinOrder = { 2, 1, 0, 3, 4, 5, 6 };
            var ai = Ai();
            AiSide mine = ai.Side(start.Player, 0, -1), theirs = ai.Side(start.Opponent, 1, -1);
            foreach (int[] order in new[] { AutoPieces.Default(), yinOrder })
            {
                var cfg = new AutoPlayConfig { Potion = false, PieceOrder = order };
                Assert.AreEqual(AutoAi.BestMove(b, mine, theirs, AiStrategy.For(), AutoAi.Ranks(order)).Move,
                    ai.Decide(b, start, cfg, false).Move, "Decide đọc thứ tự trong AutoPlayConfig");
            }
        }

        static BattleStart Start(int hp, int mobHp, int mana = 0)
        {
            var start = new BattleStart
            {
                Player = new Fighter
                {
                    Id = "hero", Hp = hp, HpMax = 130, Mana = mana, ManaMax = 100, PowerMax = 100,
                    Skills = new[] { new FighterSkill(1000, 1) },
                },
                Opponent = new Fighter { Id = "mob", IsMob = true, Hp = mobHp, HpMax = mobHp, ManaMax = 100, PowerMax = 100, Skills = new[] { new FighterSkill(1000, 1) } },
            };
            start.Items.Add(new BattleItem { Slot = 3, ItemId = 0, Quantity = 4, Potion = true });
            return start;
        }

        [Test]
        public void Reads_skill_effects_from_their_descriptions()
        {
            SkillEffect fireball = AutoActions.Effect(Tree, 1000, 1);
            Assert.AreEqual(SkillKind.Damage, fireball.Kind, "Hỏa Cầu Thuật gây sát thương");
            Assert.AreEqual(11, fireball.Damage);
            Assert.IsTrue(fireball.Areas);
            Assert.AreEqual((1, 2, 2, 2), (fireball.AreaMin, fireball.AreaMax, fireball.AreaH, fireball.AreaW), "phá từ 1 đến 2 vùng 2x2");
            Assert.AreEqual(25, fireball.Cost);
            Assert.AreEqual(SkillKind.Fire, AutoActions.Effect(Tree, 1001, 1).Kind, "Hỏa Kiếm Thuật biến quân thành kiếm lửa");
            Assert.AreEqual(SkillKind.Heal, AutoActions.Effect(Tree, 4001, 1).Kind, "Hàn Lưu Thánh Thủy hồi máu");
            foreach (int id in BattleSkillSpec.Ids)
                for (int level = 1; level <= (Tree.Get(id)?.Levels.Count ?? 0); level++)
                    Assert.AreNotEqual(SkillKind.Unknown, AutoActions.Effect(Tree, id, level).Kind,
                        $"{Tree.Name(id)} cấp {level}: \"{Tree.Description(id, level)}\" đọc được (Rust đọc hết 14 kiểu mô tả)");
        }

        [Test]
        public void Casts_the_skill_that_kills_and_never_retries_a_refused_one()
        {
            // Quái 35 HP: ba kiếm (30) không hạ được; Hỏa Cầu ít nhất 3 kiếm (30) + 11 = 41 hạ được (trừ lần mất K).
            Board b = B(SwordsAndHearts);
            var cfg = new AutoPlayConfig { Potion = false };
            var ai = Ai();
            AutoChoice c = ai.Decide(b, Start(130, 35, 25), cfg, false);
            Assert.AreEqual(AutoChoiceKind.Skill, c.Kind, "kỹ năng hạ được quái");
            Assert.AreEqual(1000, c.SkillId);
            Assert.AreEqual(AutoChoiceKind.Swap, ai.Decide(b, Start(130, 35, 25), cfg, true).Kind, "máy chủ vừa từ chối: lượt này chỉ đổi chỗ");
            Assert.AreEqual(AutoChoiceKind.Swap, ai.Decide(b, Start(130, 35, 25), cfg, false).Kind, "kỹ năng bị từ chối không thử lại trong trận");
            // Chưởng máy tung đã được nhận, rồi người chơi bấm tay một việc bị từ chối trong trận đánh hộ: không phải lỗi của chưởng đó.
            var helped = Ai();
            Assert.AreEqual(AutoChoiceKind.Skill, helped.Decide(b, Start(130, 35, 25), new AutoPlayConfig(), false).Kind);
            helped.Observe(new MoveResult { Side = 0, Skill = 1000 }, null, Start(130, 35, 25).Player, 0);
            helped.Decide(b, Start(130, 35, 25), new AutoPlayConfig(), true);
            Assert.AreEqual(AutoChoiceKind.Skill, helped.Decide(b, Start(130, 35, 25), new AutoPlayConfig(), false).Kind, "chưởng đã được nhận vẫn dùng tiếp");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(130, 35, 24), new AutoPlayConfig(), false).Kind, "thiếu nội lực");
            Assert.AreEqual(AutoChoiceKind.Swap, new AutoAi().Decide(b, Start(130, 35, 25), new AutoPlayConfig(), false).Kind,
                "không có bảng kỹ năng thì chỉ đổi chỗ");
        }

        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        [Test]
        public void Choose_puts_kills_and_heal_potions_first_then_mana_potions_then_the_best_score()
        {
            ScoredAction Swap(double v) => new ScoredAction { Kind = AutoChoiceKind.Swap, Score = v };
            ScoredAction Skill(int id, double v) => new ScoredAction { Kind = AutoChoiceKind.Skill, SkillId = id, Score = v };
            ScoredAction Mp(double v) => new ScoredAction { Kind = AutoChoiceKind.Item, HpPotion = false, Score = v };
            ScoredAction Hp(double v) => new ScoredAction { Kind = AutoChoiceKind.Item, HpPotion = true, Score = v };
            const double kill = AutoAiSpec.Kill;
            ScoredAction pick(params ScoredAction[] all) => AutoActions.Choose(all);

            ScoredAction killing = Swap(kill);
            Assert.AreSame(killing, pick(killing, Skill(1003, 40), Mp(-1e8)), "nước hạ được quái đi trước mọi luật");
            ScoredAction likely = Skill(1000, 0.3 * kill);
            Assert.AreSame(likely, pick(likely, Skill(1003, 40), Mp(-1e8)), "kỹ năng có từ 10% khả năng hạ quái đi trước bình mana");
            ScoredAction danger = Hp(AutoAiSpec.Actions.DangerPotion);
            Assert.AreSame(danger, pick(danger, Skill(1003, 40), Mp(1)), "bình máu lúc nguy đi trước");
            ScoredAction heal1 = Hp(60);
            Assert.AreSame(heal1, pick(heal1, Skill(1003, 40), Mp(1)), "bình máu đứng đầu (máu dưới ngưỡng, chưa nguy) vẫn đi trước");
            ScoredAction mana = Mp(-2e8);
            ScoredAction Due(params ScoredAction[] all) => AutoActions.Choose(all, manaDue: true);
            Assert.AreSame(mana, Due(Swap(50), Skill(1000, 45), mana), "chưa đủ số bình tối thiểu: uống dù điểm thấp");
            ScoredAction swords = Swap(50), skill = Skill(1000, 60);
            swords.EatFirst = true;
            Assert.AreSame(swords, Due(swords, Skill(1000, 45), mana), "còn kiếm hay hàng 4 trên bàn: ăn trước, chưa uống");
            Assert.AreSame(skill, Due(skill, swords, mana), "còn kiếm mà kỹ năng lợi hơn: kỹ năng, vẫn chưa uống");
            ScoredAction weak = Swap(5), good = Mp(-2e8);
            good.Worth = 6;
            Assert.AreSame(good, pick(weak, good), "đủ tối thiểu: uống khi bình lợi hơn việc tốt nhất khác");
            ScoredAction heal2 = Hp(-3e8), mp2 = Mp(-2e8);
            ScoredAction HpDue(params ScoredAction[] all) => AutoActions.Choose(all, hpDue: true, manaDue: true);
            Assert.AreSame(heal2, HpDue(Swap(50), mp2, heal2), "chưa đủ bình máu tối thiểu: uống bình máu trước bình mana, dù điểm thấp");
            Assert.AreSame(swords, HpDue(swords, mp2, heal2), "còn kiếm hay hàng 4, chưa nguy: ăn trước, chưa uống bình nào");
            ScoredAction plain = Swap(50);
            Assert.AreSame(plain, pick(plain, heal2), "đủ bình máu tối thiểu, chưa nguy: không uống");
            good.Worth = 4;
            Assert.AreSame(weak, pick(weak, good), "đủ tối thiểu, bình không lợi hơn: không uống");
            ScoredAction best = Skill(1000, 45);
            Assert.AreSame(best, pick(best, Swap(30)), "còn lại theo điểm");
            ScoredAction heal = Skill(4001, 20);
            Assert.AreSame(heal, AutoActions.Choose(new[] { heal, Skill(1003, 5), Mp(-2e8) }, danger: true, hpDue: true, manaDue: true),
                "máu nguy: theo điểm (kỹ năng hồi máu), không uống bình mana");
        }

        // docs/app/auto-fight-levels.md#trận-thường-cũng-bơm
        [Test]
        public void An_ordinary_fight_pumps_past_the_threshold_until_it_can_cast()
        {
            const int strike = 2006;
            SkillEffect fx = AutoActions.Effect(Tree, strike, 10)!;
            Assert.AreEqual((SkillKind.Damage, 50), (fx.Kind, (int)fx.Cost), "đầu bài: chưởng 2 hệ Lôi giá 50");
            Board hearts = B(OnlyHearts), swords = B(SwordsAndHearts);
            AutoChoice Pick(Board b, int mana, int bottles = 5, int max = 10, int mobHp = 1000, int hp = 130, int bonus = 0, int pct = 30)
            {
                BattleStart start = Start(hp, mobHp, mana);
                start.Player.Skills = new[] { new FighterSkill(strike, 10) };
                start.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = bottles, Potion = false });
                return Ai().Decide(b, start, new AutoPlayConfig { MpPotion = true, MpPotionPct = pct, MpPotionMin = 0, MpPotionMax = max }, false, bonus);
            }
            foreach (int bonus in new[] { 0, 2 })
                foreach (int mobHp in new[] { 1000, 60 })
                    foreach (int mana in new[] { 0, 25, 45 })
                        Assert.AreEqual((AutoChoiceKind.Item, 4), (Pick(hearts, mana, mobHp: mobHp, bonus: bonus).Kind, Pick(hearts, mana, mobHp: mobHp, bonus: bonus).Slot),
                            $"nội lực {mana}, quái {mobHp} máu, lượt thêm {bonus}: hết kiếm thì bơm, kể cả trên ngưỡng 30% và đủ số tối thiểu");
            Assert.AreEqual((AutoChoiceKind.Skill, strike), (Pick(hearts, 50).Kind, Pick(hearts, 50).SkillId), "đủ 50: tung");
            Assert.AreEqual(AutoChoiceKind.Swap, Pick(swords, 0).Kind, "còn kiếm: ăn trước");
            Assert.AreEqual(AutoChoiceKind.Swap, Pick(hearts, 0, bottles: 1, pct: 0).Kind, "túi còn một bình, không đủ 50: không bơm, theo ngưỡng %");
            Assert.AreEqual(AutoChoiceKind.Swap, Pick(hearts, 0, max: 1, pct: 0).Kind, "tối đa một bình mỗi trận: không bơm, theo ngưỡng %");
            Assert.AreNotEqual((AutoChoiceKind.Item, 3), (Pick(hearts, 0, hp: 60, bonus: 1).Kind, Pick(hearts, 0, hp: 60, bonus: 1).Slot), "còn lượt thêm: bình máu để tới lượt cuối");
        }

        // docs/app/auto-fight-levels.md#chưởng-tự-đánh-dùng: tích nhiều chưởng (chủ game 11/12), tự đánh chỉ tự cân giữa các chưởng tích.
        [Test]
        public void Decide_drinks_an_allowed_mana_potion_and_casts_only_the_picked_skills()
        {
            Board b = B(OnlyHearts), swords = B(SwordsAndHearts);
            BattleStart Fight(int mana)
            {
                BattleStart start = Start(130, 1000, mana);
                start.Player.Skills = new[] { new FighterSkill(1000, 1), new FighterSkill(1005, 1) };
                start.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = 5, Potion = false });
                return start;
            }
            var mp = new AutoPlayConfig { MpPotion = true, MpPotionPct = 30 };
            AutoChoice c = Ai().Decide(b, Fight(10), mp, false);
            Assert.AreEqual((AutoChoiceKind.Item, 4, false), (c.Kind, c.Slot, c.HpPotion), "nội lực 10 < 30%: uống");
            Assert.AreNotEqual(AutoChoiceKind.Item, Ai().Decide(b, Fight(25), mp, false).Kind, "dưới ngưỡng nhưng đủ nội lực cho Hỏa Cầu: không uống thêm");
            Assert.AreEqual(AutoChoiceKind.Item, Ai().Decide(b, Fight(10), mp, false, bonusLeft: 1).Kind, "còn lượt thêm mà hết kiếm: bơm luôn");
            Assert.AreNotEqual(AutoChoiceKind.Item, Ai().Decide(swords, Fight(10), mp, false).Kind, "còn ba kiếm trên bàn: ăn trước, chưa uống");
            BattleStart untaught = Fight(10);
            untaught.Player.Skills = new FighterSkill[0];
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, untaught, mp, false).Kind, "chưa học chưởng nào: nội lực vô dụng, không phí bình");

            var only = new AutoPlayConfig { Skills = new List<int> { 1005 } };
            for (int mana = 10; mana <= 100; mana += 10)
            {
                c = Ai().Decide(b, Fight(mana), only, false);
                Assert.IsFalse(c.Kind == AutoChoiceKind.Skill && c.SkillId != 1005, $"nội lực {mana}: chỉ chưởng đã tích, không dùng Hỏa Cầu");
            }
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Fight(60), only, false).Kind, "chưa đủ 100 cho chưởng tích: đổi viên");
            var ai = Ai();
            c = ai.Decide(b, Fight(100), only, false);
            Assert.AreEqual((AutoChoiceKind.Skill, 1005), (c.Kind, c.SkillId), "đủ nội lực: dùng chưởng tích");
            Assert.AreNotEqual(AutoChoiceKind.Skill, ai.Decide(b, Fight(100), only, true).Kind, "máy chủ từ chối: lượt đó chỉ đổi viên");
            c = ai.Decide(b, Fight(100), only, false);
            Assert.AreNotEqual(AutoChoiceKind.Skill, c.Kind, "chưởng tích bị từ chối thì không thay bằng chưởng không tích");
        }

        [Test]
        public void Usable_keeps_the_picked_skills_or_every_learnt_one()
        {
            Fighter me = Start(130, 1000, 100).Player;
            me.Skills = new[] { new FighterSkill(1000, 1), new FighterSkill(1005, 1) };
            List<SkillEffect> Learnt() => new List<SkillEffect> { AutoActions.Effect(Tree, 1000, 1)!, AutoActions.Effect(Tree, 1005, 1)! };
            int[] Ids(List<SkillEffect> l) => l.ConvertAll(e => e.Id).ToArray();
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int>(), me, Tree)), "không tích: mọi chưởng đã học");
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), null, me, Tree)));
            CollectionAssert.AreEqual(new[] { 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int> { 1005 }, me, Tree)));
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int> { 1005, 1000 }, me, Tree)));
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int> { 1003 }, me, Tree)),
                "chưởng tích không còn học (cài đặt cũ sau tẩy điểm): mọi chưởng đã học");
            CollectionAssert.IsEmpty(AutoAi.Usable(new List<SkillEffect> { AutoActions.Effect(Tree, 1000, 1)! }, new List<int> { 1005 }, me, Tree),
                "chưởng tích còn học nhưng máy chủ đã từ chối: không dùng chưởng nào");
            // Chưởng tích đắt hơn cả thanh nội lực thì không bao giờ dùng được: coi như không tích.
            int c0 = AutoActions.Effect(Tree, 1000, 1)!.Cost, c5 = AutoActions.Effect(Tree, 1005, 1)!.Cost;
            Assert.AreNotEqual(c0, c5, "đầu bài: hai chưởng khác giá");
            int dear = c5 > c0 ? 1005 : 1000, cheap = c5 > c0 ? 1000 : 1005;
            me.ManaMax = Math.Max(c0, c5) - 1;
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int> { dear }, me, Tree)),
                "chưởng tích không vừa thanh nội lực: mọi chưởng đã học");
            CollectionAssert.AreEqual(new[] { cheap }, Ids(AutoAi.Usable(Learnt(), new List<int> { 1000, 1005 }, me, Tree)),
                "tích cả hai: bỏ chưởng không vừa thanh");
            // Vượt Tháp: thẻ Tiết Khí bớt giá, chưởng chỉ vừa thanh nhờ được bớt vẫn là chưởng tích.
            var thrift = new Games.Core.Trials.TrialCharge { Thrift = 50 };
            Assert.LessOrEqual(Games.Core.Trials.TrialCharge.Cost(Math.Max(c0, c5), thrift), me.ManaMax, "đầu bài: bớt 50% thì vừa thanh");
            CollectionAssert.AreEqual(new[] { dear }, Ids(AutoAi.Usable(Learnt(), new List<int> { dear }, me, Tree, thrift)),
                "Tiết Khí: giá sau khi bớt vừa thanh, giữ chưởng tích");
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int> { 1000, 1005 }, me, Tree, thrift)));
            CollectionAssert.AreEqual(new[] { 1000, 1005 }, Ids(AutoAi.Usable(Learnt(), new List<int> { dear }, me, Tree, new Games.Core.Trials.TrialCharge())),
                "trận ải không có Tiết Khí: như trận thường");
        }

        [Test]
        public void A_heal_potion_is_drunk_when_every_swap_leaves_the_mob_a_kill()
        {
            // 10/130 HP; quái kiếm 8 (giá trị ban đầu): ăn bộ ba kiếm nào thì quái vẫn còn bộ kia, 24 ≥ 10. Hoàn Linh Dược +32 → 42.
            Board b = B(TwoSwordTriples);
            var cfg = new AutoPlayConfig { Potion = true, PotionPct = 30 };
            AutoChoice c = Ai().Decide(b, Start(10, 1000), cfg, false);
            Assert.AreEqual(AutoChoiceKind.Item, c.Kind);
            Assert.AreEqual(3, c.Slot);
            Assert.IsTrue(c.HpPotion);
            cfg.PotionsTaken = 2;
            Assert.AreEqual(AutoChoiceKind.Item, Ai().Decide(b, Start(10, 1000), cfg, false).Kind, "mặc định tối đa 3: đã uống 2, còn nguy thì uống tiếp");
            cfg.PotionsTaken = 3;
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), cfg, false).Kind, "đã uống đủ bình máu tối đa trong trận");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), new AutoPlayConfig(), false, 1).Kind,
                "còn lượt thêm: uống bình mất lượt thêm, quái chưa tới lượt đánh");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), new AutoPlayConfig { Potion = false }, false).Kind, "tắt bình máu");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), new AutoPlayConfig { PotionPct = 5 }, false).Kind,
                "máu chưa dưới ngưỡng %");
            Board hearts = B(OnlyHearts);
            var once = new AutoPlayConfig { PotionPct = 60 };
            Assert.IsTrue(Ai().Decide(hearts, Start(70, 1000), once, false).HpPotion, "chưa nguy, chưa đủ tối thiểu, bàn không có kiếm: uống");
            once.PotionsTaken = 1;
            Assert.IsTrue(Ai().Decide(hearts, Start(70, 1000), once, false).HpPotion, "đủ tối thiểu: ba tim hồi 6 thua bình hồi 32, uống tiếp");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(SwordsAndHearts), Start(70, 1000), once, false).Kind, "chưa nguy, bàn còn kiếm: ăn kiếm trước");
            // 40 HP (dưới 40%) chịu được đòn mạnh nhất của quái (4 kiếm × 8 = 32): chỉ uống khi nước đáp hạ được mình.
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(SwordsAndHearts), Start(40, 1000), new AutoPlayConfig { PotionPct = 40 }, false).Kind,
                "ăn ba kiếm thì quái hết kiếm: không cần uống");
        }

        [Test]
        public void A_heal_potion_is_drunk_when_one_mob_hit_may_kill_even_if_no_run_is_on_the_board()
        {
            // Không có kiếm nào trên bàn cho quái, nhưng 15 HP < bốn kiếm của quái (4 × 8): viên rơi xuống có thể đủ. Bình máu.
            Board b = B(
                "........",
                "........",
                "HH.H....",
                "........",
                "........",
                "........",
                "........",
                "........");
            BattleStart start = Start(15, 1000);
            AutoChoice c = Ai().Decide(b, start, new AutoPlayConfig { Potion = true, PotionPct = 30 }, false);
            Assert.AreEqual(AutoChoiceKind.Item, c.Kind, "15 HP ≤ đòn mạnh nhất của quái");
            Assert.IsTrue(c.HpPotion);
            var safe = new AutoPlayConfig { Potion = true, PotionPct = 30 };
            Assert.IsTrue(Ai().Decide(b, Start(35, 1000), safe, false).HpPotion, "35 HP chưa nguy nhưng dưới ngưỡng, chưa đủ tối thiểu: uống");
            safe.PotionsTaken = safe.PotionMax;
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(35, 1000), safe, false).Kind, "đã uống đủ tối đa: đổi viên");
            // Hạ được quái thì vẫn hạ: ba kiếm × 10 ≥ 25.
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(SwordsAndHearts), Start(15, 25), new AutoPlayConfig { Potion = true, PotionPct = 30 }, false).Kind,
                "nước hạ được quái đứng trên bình");
        }

        // docs/app/auto-fight-levels.md#hàng-4-và-kiếm-lửa
        [Test]
        public void Runs_of_four_and_fire_swords_are_eaten_before_anything_else()
        {
            // Hai bộ ba kiếm như TwoSwordTriples, bộ dưới có một kiếm lửa.
            Board fire = B(
                ".......S",
                ".......S",
                "......S.",
                "........",
                "........",
                "S.......",
                "F.......",
                ".S......");
            AiSide me = Side(1000, 1000, 10, 10), mob = Side(5000, 5000, 8);
            foreach (bool timed in new[] { false, true })
            {
                AiPick pick = AutoAi.BestMove(fire, me, mob, AiStrategy.For(timed));
                Assert.AreEqual(HeartMove, pick.Move, $"tính giờ {timed}: ăn bộ có kiếm lửa, không ăn bộ kiếm thường");
                Assert.AreEqual(EatRank.FireSword, pick.First);
            }

            // Hàng 4 đào ít điểm hơn ba kiếm, vẫn ăn trước vì đi xong còn lượt.
            Board four = B(SwordsAndHearts);
            four[4, 2] = four[4, 3] = four[4, 5] = four[3, 4] = Piece.Peach;
            Assert.IsFalse(Rules.HasRun(four));
            AiPick extra = AutoAi.BestMove(four, me, mob, AiStrategy.For());
            Assert.AreEqual(EatRank.ExtraTurn, extra.First);
            Assert.AreEqual(new Move(3, 4, 4, 4), extra.Move);
            Assert.AreNotEqual(EatRank.ExtraTurn, AutoAi.BestMove(four, me, mob, AiStrategy.For(true)).First, "trận tính giờ không có lượt thêm");

            // Máu không chịu nổi đòn mạnh nhất của quái: kiếm lửa không được ưu tiên, theo điểm.
            Assert.AreEqual(EatRank.None, AutoAi.BestMove(fire, Side(30, 1000, 10, 10), mob, AiStrategy.For()).First);
        }

        [Test]
        public void A_timed_fight_eats_four_swords_before_a_smaller_fire_sword_or_anything_else()
        {
            // Cột 7 bốn kiếm (SwordMove), cột 0 ba kiếm có một kiếm lửa (HeartMove).
            Board fire = B(
                ".......S",
                ".......S",
                "......S.",
                ".......S",
                "........",
                "S.......",
                "F.......",
                ".S......");
            AiSide mob = Side(5000, 5000, 8);
            AiStrategy timed = AiStrategy.For(true);
            AiPick pick = AutoAi.BestMove(fire, Side(1000, 1000, 10, 10), mob, timed);
            Assert.AreEqual(SwordMove, pick.Move, "bốn kiếm hơn kiếm lửa chỉ ăn ba kiếm");
            Assert.IsTrue(pick.FourSwords);
            Assert.AreEqual(EatRank.FireSword, pick.First);

            // Ba tim (hồi 900) nhiều điểm hơn bốn kiếm: vẫn ăn bốn kiếm, không để dành cho nước sau.
            Assert.AreEqual(SwordMove, AutoAi.BestMove(B(FourSwords), Side(100, 1000, 10, 300), mob, timed).Move);
            // Máu không chịu nổi đòn mạnh nhất của quái: theo điểm, hồi máu trước.
            Assert.AreEqual(HeartMove, AutoAi.BestMove(B(FourSwords), Side(30, 1000, 10, 300), mob, timed).Move, "nguy");
        }

        [Test]
        public void Choose_takes_an_extra_turn_or_a_fire_sword_before_skills_and_potions()
        {
            ScoredAction Swap(double v, EatRank first) => new ScoredAction { Kind = AutoChoiceKind.Swap, Score = v, First = first, EatFirst = true };
            ScoredAction Skill(double v) => new ScoredAction { Kind = AutoChoiceKind.Skill, SkillId = 1000, Score = v };
            ScoredAction Hp(double v) => new ScoredAction { Kind = AutoChoiceKind.Item, HpPotion = true, Score = v };
            const double kill = AutoAiSpec.Kill;
            ScoredAction four = Swap(20, EatRank.ExtraTurn), fire = Swap(20, EatRank.FireSword);
            Assert.AreSame(four, AutoActions.Choose(new[] { Skill(60), four }), "hàng 4 trước chưởng: chưởng để lượt sau, hàng 4 thì quái ăn mất");
            Assert.AreSame(fire, AutoActions.Choose(new[] { Skill(60), fire }), "kiếm lửa trước chưởng");
            ScoredAction potion = Hp(AutoAiSpec.Actions.DangerPotion);
            Assert.AreSame(four, AutoActions.Choose(new[] { potion, four }, danger: true), "nguy: ăn hàng 4 xong vẫn là lượt mình, rồi mới uống");
            Assert.AreSame(potion, AutoActions.Choose(new[] { potion, fire }, danger: true), "nguy: uống trước kiếm lửa");
            ScoredAction sure = Skill(AutoAiSpec.Actions.KeepK * kill), maybe = Skill(0.3 * kill);
            Assert.AreSame(sure, AutoActions.Choose(new[] { sure, four }), "chưởng gần như chắc hạ được quái thì tung luôn");
            Assert.AreSame(four, AutoActions.Choose(new[] { maybe, four }), "chưởng còn may rủi: ăn hàng 4 trước, lượt sau tung");
        }

        // docs/app/auto-fight-levels.md#hàng-4-và-kiếm-lửa
        [Test]
        public void A_timed_fight_eats_four_mana_before_three_swords_hearts_or_a_mana_potion()
        {
            // Cột 7 ba kiếm (SwordMove), cột 0 bốn âm dương.
            string[] rows =
            {
                ".......S",
                ".......S",
                "......S.",
                "........",
                "Y.......",
                "Y.......",
                ".Y......",
                "Y.......",
            };
            Board b = B(rows);
            var manaMove = new Move(6, 0, 6, 1);
            AiSide mob = Side(5000, 5000, 8), me = Side(1000, 1000, 10, skillCost: 50);
            AiStrategy timed = AiStrategy.For(true);
            AiPick pick = AutoAi.BestMove(b, me, mob, timed);
            Assert.AreEqual((manaMove, EatRank.FourMana, true), (pick.Move, pick.First, pick.EatFirst));

            // Bốn kiếm, hay không cần nội lực (không chưởng, thanh gần đầy): ăn kiếm.
            rows[3] = ".......S";
            Assert.AreEqual(SwordMove, AutoAi.BestMove(B(rows), me, mob, timed).Move, "bốn kiếm đi trước bốn âm dương");
            Assert.AreEqual(SwordMove, AutoAi.BestMove(b, Side(1000, 1000, 10), mob, timed).Move, "không có chưởng để tung");
            Assert.AreEqual(SwordMove, AutoAi.BestMove(b, Side(1000, 1000, 10, mana: 95, skillCost: 50), mob, timed).Move, "thanh nội lực gần đầy");
            Assert.AreEqual(EatRank.None, AutoAi.BestMove(b, Side(30, 1000, 10, skillCost: 50), mob, timed).First, "máu nguy: theo điểm");

            AutoChoice Turn(int mana)
            {
                BattleStart fight = Start(130, 5000, mana);
                fight.Kind = BattleFlowSpec.TimedKind;
                fight.Player.Skills = new[] { new FighterSkill(1003, 1) }; // 50 nội lực
                fight.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = 5, Potion = false });
                return Ai().Decide(b, fight, new AutoPlayConfig { MpPotion = true, MpPotionPct = 60 }, false);
            }
            Assert.AreEqual((AutoChoiceKind.Swap, manaMove), (Turn(0).Kind, Turn(0).Move), "ăn bốn âm dương trước, chưa uống bình mana");
            Assert.AreEqual((AutoChoiceKind.Skill, 1003), (Turn(50).Kind, Turn(50).SkillId), "đủ nội lực: tung chưởng, không ăn thêm");
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Fast_farm_drinks_mana_for_the_skill_when_no_swords_are_left()
        {
            const int strike = 1003; // 50 nội lực, hai bình
            // Bàn chỉ ăn được ba tim, không có kiếm.
            Board hearts = B(
                "........",
                "........",
                "........",
                "........",
                "........",
                "H.......",
                "H.......",
                ".H......");
            BattleStart Fight(int mana = 25, int bottles = 5, int kind = BattleFlowSpec.TimedKind, int mobHp = 5000)
            {
                BattleStart fight = Start(130, mobHp, mana);
                fight.Kind = kind;
                fight.Player.Skills = new[] { new FighterSkill(strike, 1) };
                fight.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = bottles, Potion = false });
                return fight;
            }
            AutoPlayConfig Config(bool fast = true, int max = 3) =>
                new AutoPlayConfig { MpPotion = true, MpPotionPct = 10, MpPotionMin = 0, FastFarm = fast, MpPotionMax = max };
            AutoAi ai = Ai();
            BattleStart start = Fight(0);
            AutoPlayConfig on = Config();
            AutoChoice Turn(Board b) => ai.Decide(b, start, on, false);
            Assert.AreEqual((AutoChoiceKind.Swap, SwordMove), (Turn(B(FourSwords)).Kind, Turn(B(FourSwords)).Move), "còn kiếm thì ăn kiếm trước");
            AutoChoice drink = Turn(hearts);
            Assert.AreEqual((AutoChoiceKind.Item, 4), (drink.Kind, drink.Slot), "hết kiếm: bơm, không đi ăn tim");
            start.Player.Mana = 25;
            Assert.AreEqual(AutoChoiceKind.Item, Turn(hearts).Kind, "25 nội lực trên ngưỡng 10% vẫn bơm tiếp cho đủ 50");
            start.Player.Mana = 50;
            AutoChoice cast = Turn(hearts);
            Assert.AreEqual((AutoChoiceKind.Skill, strike), (cast.Kind, cast.SkillId), "đủ thì tung");
            Assert.AreEqual(2, ai.ManaPotions);
            start.Player.Mana = 0;
            on.MpPotionPct = 0;
            Assert.AreEqual(AutoChoiceKind.Swap, Turn(hearts).Kind, "còn một bình không đủ 50: không uống phí");

            AutoChoiceKind First(BattleStart fight, AutoPlayConfig cfg) => Ai().Decide(hearts, fight, cfg, false).Kind;
            Assert.AreEqual(AutoChoiceKind.Item, First(Fight(), Config()));
            Assert.AreEqual(AutoChoiceKind.Item, First(Fight(), Config(false)), "Thông minh: bàn hết kiếm, âm dương cũng bơm");
            Assert.AreEqual(AutoChoiceKind.Swap, First(Fight(0, 1), new AutoPlayConfig { MpPotion = true, MpPotionPct = 0, MpPotionMin = 0, FastFarm = true }), "túi chỉ còn một bình");
            foreach (bool fast in new[] { true, false })
                Assert.AreEqual(AutoChoiceKind.Item, First(Fight(kind: 0), Config(fast)), $"nhanh {fast}: đánh quái thường hết kiếm cũng bơm");
            foreach (bool fast in new[] { true, false })
                Assert.AreEqual(AutoChoiceKind.Item, First(Fight(mobHp: 90), Config(fast)), $"nhanh {fast}: quái còn ít kiếm máu mà bàn hết kiếm vẫn bơm rồi tung");
            Assert.AreEqual(AutoChoiceKind.Swap, First(Fight(0, 1, mobHp: 90), Config()), "quái còn ít máu, không đủ bình để tung: không uống phí");
            AutoPlayConfig off = Config();
            off.MpPotion = false;
            Assert.AreEqual(AutoChoiceKind.Swap, First(Fight(), off), "bỏ tích ô bình mana thì không uống");

            // Máu dưới ngưỡng, chưa đủ số bình máu tối thiểu: uống bình máu trước khi bơm mana.
            BattleStart hurt = Fight();
            hurt.Player.Hp = 60;
            AutoChoice heal = Ai().Decide(hearts, hurt, Config(), false);
            Assert.AreEqual((AutoChoiceKind.Item, 3), (heal.Kind, heal.Slot), "máu trước, mana sau");
        }

        static BattleStart Timed(int skill, int mana, int hp = 130, int bottles = 5)
        {
            BattleStart fight = Start(hp, 5000, mana);
            fight.Kind = BattleFlowSpec.TimedKind;
            fight.Player.Skills = new[] { new FighterSkill(skill, 1) };
            fight.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = bottles, Potion = false });
            return fight;
        }

        static AutoPlayConfig Farm(bool fast = true) => new AutoPlayConfig { MpPotion = true, MpPotionPct = 10, MpPotionMin = 0, MpPotionMax = 10, FastFarm = fast };

        static readonly string[] FireSwords =
        {
            ".......S",
            ".......F",
            "......S.",
            "........",
            "........",
            "H.......",
            "H.......",
            ".H......",
        };

        static readonly string[] FourYins =
        {
            ".......S",
            ".......S",
            "......S.",
            "........",
            "Y.......",
            "Y.......",
            ".Y......",
            "Y.......",
        };

        static readonly string[] YinsAndHearts =
        {
            "........",
            "........",
            "........",
            "H.......",
            "H......Y",
            ".H.....Y",
            "......Y.",
            "........",
        };

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void A_timed_fight_eats_first_then_pumps_and_casts_as_soon_as_it_can()
        {
            const int strike = 1003; // 50 nội lực
            foreach (bool fast in new[] { true, false })
            {
                AutoChoice Pick(string[] rows, int mana) => Ai().Decide(B(rows), Timed(strike, mana), Farm(fast), false);
                string at = $"nhanh {fast}: ";
                Assert.AreEqual(SwordMove, Pick(SwordsAndHearts, 0).Move, at + "thiếu mana, có ba kiếm: ăn kiếm");
                Assert.AreEqual(AutoChoiceKind.Swap, Pick(SwordsAndHearts, 0).Kind, at + "thiếu mana, có ba kiếm: chưa bơm");
                Assert.AreEqual(AutoChoiceKind.Skill, Pick(SwordsAndHearts, 50).Kind, at + "đủ mana, chỉ có ba kiếm: tung chưởng");
                foreach (string[] rows in new[] { FourSwords, FireSwords })
                    foreach (int mana in new[] { 0, 50 })
                        Assert.AreEqual(AutoChoiceKind.Swap, Pick(rows, mana).Kind, at + $"{mana} mana: bốn kiếm, kiếm lửa đi trước cả bình lẫn chưởng");
                Assert.AreEqual(AutoChoiceKind.Item, Pick(OnlyHearts, 0).Kind, at + "hết kiếm, hết âm dương: bơm, không ăn tim");
                Assert.AreEqual(AutoChoiceKind.Item, Pick(OnlyHearts, 25).Kind, at + "trên ngưỡng 10% vẫn bơm tiếp cho đủ");
                Assert.AreEqual(AutoChoiceKind.Skill, Pick(YinsAndHearts, 50).Kind, at + "đủ mana: tung, không ăn thêm âm dương");
            }
            AutoChoice quick = Ai().Decide(B(YinsAndHearts), Timed(strike, 0), Farm(), false), smart = Ai().Decide(B(YinsAndHearts), Timed(strike, 0), Farm(false), false);
            Assert.AreEqual(AutoChoiceKind.Item, quick.Kind, "Farm nhanh: bơm, không ăn ba âm dương");
            Assert.AreEqual((AutoChoiceKind.Swap, new Move(6, 6, 6, 7)), (smart.Kind, smart.Move), "Thông minh: ăn âm dương trước khi bơm");
            Assert.AreEqual(SwordMove, Ai().Decide(B(FourYins), Timed(strike, 0), Farm(), false).Move, "Farm nhanh: ba kiếm trước bốn âm dương");
            Assert.AreEqual(new Move(6, 0, 6, 1), Ai().Decide(B(FourYins), Timed(strike, 0), Farm(false), false).Move, "Thông minh: bốn âm dương trước ba kiếm");
            AutoPlayConfig none = Farm();
            none.MpPotionMax = 0;
            Assert.AreEqual(new Move(6, 0, 6, 1), Ai().Decide(B(FourYins), Timed(strike, 0), none, false).Move, "Farm nhanh hết bình: bốn âm dương lại đáng ăn");
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void A_timed_fight_casts_again_while_the_mana_lasts()
        {
            const int strike = 1003; // 50 nội lực
            foreach (bool fast in new[] { true, false })
            {
                AutoAi ai = Ai();
                BattleStart fight = Timed(strike, 100);
                for (int cast = 1; cast <= 2; cast++)
                {
                    AutoChoice c = ai.Decide(B(SwordsAndHearts), fight, Farm(fast), false);
                    Assert.AreEqual((AutoChoiceKind.Skill, strike), (c.Kind, c.SkillId), $"nhanh {fast}: lần tung {cast}, còn {fight.Player.Mana} nội lực");
                    fight.Player.Mana -= 50;
                }
                Assert.AreEqual(AutoChoiceKind.Item, ai.Decide(B(OnlyHearts), fight, Farm(fast), false).Kind, $"nhanh {fast}: cạn thì bơm lại");
            }
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Fast_farm_pumps_for_the_fire_sword_skill_when_no_strike_is_ticked()
        {
            const int fire = 1001;
            SkillEffect fx = AutoActions.Effect(Tree, fire, 1);
            Assert.AreEqual(SkillKind.Fire, fx.Kind);
            AutoChoice Pick(string[] rows, int mana) => Ai().Decide(B(rows), Timed(fire, mana), Farm(), false);
            Assert.AreEqual(AutoChoiceKind.Item, Pick(OnlyHearts, 0).Kind, "bơm cho Hỏa Kiếm Thuật");
            Assert.AreEqual((AutoChoiceKind.Skill, fire), (Pick(OnlyHearts, fx.Cost).Kind, Pick(OnlyHearts, fx.Cost).SkillId), "đủ mana: không uống thêm");
            Assert.AreEqual((AutoChoiceKind.Swap, SwordMove), (Pick(FourSwords, fx.Cost).Kind, Pick(FourSwords, fx.Cost).Move), "bốn kiếm trên bàn: ăn rồi mới tạo kiếm lửa");
            Assert.IsFalse(ManaPlan.Pumps(AutoActions.Effect(Tree, 2001, 1)), "chưởng tăng chỉ số không được bơm");
        }

        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        [Test]
        public void A_timed_fight_learns_the_real_blow_and_ignores_hearts_until_it_could_kill()
        {
            // Cột 0 ba tim (HeartMove), cột 7 ba đào: không có kiếm, âm dương.
            Board b = B(
                ".......P",
                ".......P",
                "......P.",
                "........",
                "........",
                "H.......",
                "H.......",
                ".H......");
            AutoChoice Pick(AutoAi ai, int hp)
            {
                BattleStart fight = Timed(1003, 0, hp);
                return ai.Decide(b, fight, new AutoPlayConfig { Potion = false }, false);
            }
            Assert.AreNotEqual(HeartMove, Pick(Ai(), 100).Move, "chưa thấy đòn nào, còn hơn nửa máu: không ăn tim");
            Assert.AreEqual(HeartMove, Pick(Ai(), 60).Move, "dưới nửa máu: tim lại đáng ăn");

            AutoAi hit = Ai();
            var mob = new Fighter { Id = "mob", IsMob = true, Hp = 5000, HpMax = 5000 };
            void Blow(int damage)
            {
                var r = new MoveResult { Side = 1, Blow = true };
                r.Units.Add(new UnitChange("mob", damage, 5000, 0, 0));
                hit.Observe(r, null, mob, 1);
            }
            Blow(0);
            Assert.AreEqual(0, hit.Observed, "đòn hụt không nói lên đòn mạnh cỡ nào");
            Blow(30);
            Assert.AreEqual(30 * AutoAiSpec.TimedWorstBlow, AutoActions.MobThreat(new AiSide { Sword = 1000, Blow = 30 }), 1e-9, "thấy đòn rồi thì không đoán theo kiếm nữa");
            Assert.AreNotEqual(HeartMove, Pick(hit, 60).Move, "đòn 30, nặng nhất 48: 60 máu vẫn an toàn");
            Assert.AreEqual(HeartMove, Pick(hit, 45).Move, "45 máu có thể chết ở đòn kế");
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Fast_farm_pumps_exactly_enough_for_the_ticked_skill()
        {
            foreach (int element in new[] { 1, 2, 4 })
                for (int k = 0; k <= 8; k++)
                {
                    int id = element * BattleSkillSpec.Stride + k;
                    SkillEffect fx = AutoActions.Effect(Tree, id, 1);
                    if (fx == null || fx.Kind != SkillKind.Damage) continue;
                    BattleStart fight = Timed(id, 0, bottles: 20);
                    // Học thêm chưởng rẻ nhất của hệ mà không tích: không được tung nó thay.
                    int cheap = element * BattleSkillSpec.Stride;
                    if (id != cheap) fight.Player.Skills = new[] { new FighterSkill(cheap, 1), new FighterSkill(id, 1) };
                    AutoPlayConfig cfg = Farm();
                    cfg.Skills.Add(id);
                    AutoAi ai = Ai();
                    int drinks = 0;
                    AutoChoice c = ai.Decide(B(OnlyHearts), fight, cfg, false);
                    for (; c.Kind == AutoChoiceKind.Item && drinks < 20; c = ai.Decide(B(OnlyHearts), fight, cfg, false))
                    {
                        Assert.AreEqual(4, c.Slot, $"{id}: bình mana");
                        fight.Player.Mana += (int)AutoAiSpec.Actions.ManaPotion;
                        drinks++;
                    }
                    Assert.AreEqual((AutoChoiceKind.Skill, id), (c.Kind, c.SkillId), $"{id}: đủ mana là tung đúng chưởng đã tích");
                    Assert.AreEqual((int)Math.Ceiling(fx.Cost / AutoAiSpec.Actions.ManaPotion), drinks, $"{id}: giá {fx.Cost}, không thiếu không thừa bình");
                }
        }

        // docs/app/auto-fight-levels.md#học-giá-trị-quân
        [Test]
        public void The_first_cast_teaches_sword_damage_so_the_stronger_ticked_skill_is_chosen()
        {
            const int weak = 4000, strong = 4006; // 25 và 50 nội lực
            var me = new Fighter { Id = "hero", Hp = 130, HpMax = 130, ManaMax = 100, PowerMax = 100, Skills = new[] { new FighterSkill(weak, 10), new FighterSkill(strong, 10) } };
            AutoAi ai = Ai();
            (int, int) Pump()
            {
                BattleStart fight = Timed(weak, 0, bottles: 20);
                fight.Opponent.Hp = fight.Opponent.HpMax = 18000;
                fight.Player.Skills = me.Skills;
                AutoPlayConfig cfg = Farm();
                cfg.Skills.AddRange(new[] { weak, strong });
                for (int drinks = 0; ; drinks++)
                {
                    AutoChoice c = ai.Decide(B(OnlyHearts), fight, cfg, false);
                    if (c.Kind != AutoChoiceKind.Item) return (drinks, c.SkillId);
                    fight.Player.Mana += (int)AutoAiSpec.Actions.ManaPotion;
                }
            }
            Assert.AreEqual((1, weak), Pump(), "chưa biết mình mạnh cỡ nào: tưởng K là chính, chọn chưởng rẻ");
            // Chưởng đầu: khoảng 200 sát thương mỗi kiếm.
            SkillEffect fx = AutoActions.Effect(Tree, weak, 10);
            var hit = new MoveResult { Side = 0, Skill = weak };
            hit.Units.Add(new UnitChange("hero", (int)(200 * ManaPlan.Swords(fx) + fx.Damage), 130, 0, 0));
            ai.Observe(hit, null, me, 0);
            Assert.AreEqual(200, ai.Sword(0), 40);
            Assert.AreEqual((2, strong), Pump(), "biết rồi: bơm hai bình cho chưởng mạnh");
            double learnt = ai.Sword(0);
            ai.Observe(hit, null, me, 0);
            Assert.AreEqual(learnt, ai.Sword(0), 1e-9, "đã có số thì chỉ nước đổi viên mới sửa nó");
            AutoAi turns = Ai();
            BattleStart normal = Timed(weak, 0);
            normal.Kind = 0;
            turns.Decide(B(OnlyHearts), normal, Farm(), false);
            double prior = turns.Sword(0);
            turns.Observe(hit, null, me, 0);
            Assert.AreEqual(prior, turns.Sword(0), 1e-9, "trận theo lượt không đoán từ chưởng");
        }

        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        [Test]
        public void A_timed_fight_keeps_health_potions_until_the_next_blow_could_kill()
        {
            AutoAi ai = Ai();
            var blow = new MoveResult { Side = 1, Blow = true };
            blow.Units.Add(new UnitChange("mob", 15, 5000, 0, 0));
            ai.Observe(blow, null, new Fighter { Id = "mob", IsMob = true, Hp = 5000, HpMax = 5000 }, 1);
            AutoChoice Pick(int hp, bool fast, int kind = BattleFlowSpec.TimedKind)
            {
                BattleStart fight = Timed(1003, 0, hp);
                fight.Kind = kind;
                AutoPlayConfig cfg = Farm(fast);
                cfg.Potion = true;
                cfg.PotionPct = 50;
                return ai.Decide(B(OnlyHearts), fight, cfg, false);
            }
            foreach (bool fast in new[] { true, false })
            {
                Assert.IsFalse(Pick(40, fast).HpPotion, $"nhanh {fast}: 40 máu dưới ngưỡng 50% nhưng đòn nặng nhất chỉ 24: chưa uống");
                Assert.IsTrue(Pick(20, fast).HpPotion, $"nhanh {fast}: 20 máu có thể chết ở đòn kế: uống");
            }
            Assert.IsTrue(Pick(40, false, 0).HpPotion, "đánh quái thường: vẫn theo ngưỡng %");
        }

        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        [Test]
        public void A_timed_fight_drinks_early_the_best_potion_and_only_when_it_can_save()
        {
            AutoChoice Pick(int hp, int blow, int pct = 30, int max = 3, int kind = BattleFlowSpec.TimedKind)
            {
                AutoAi ai = Ai();
                var hit = new MoveResult { Side = 1, Blow = true };
                hit.Units.Add(new UnitChange("mob", blow, 5000, 0, 0));
                ai.Observe(hit, null, new Fighter { Id = "mob", IsMob = true, Hp = 5000, HpMax = 5000 }, 1);
                BattleStart fight = Timed(1003, 0, hp);
                fight.Kind = kind;
                fight.Player.HpMax = 1000;
                fight.Items.Clear();
                fight.Items.Add(new BattleItem { Slot = 1, ItemId = 999, Quantity = 9, Potion = true });
                fight.Items.Add(new BattleItem { Slot = 2, ItemId = AutoAiSpec.Actions.PercentPotion, Quantity = 9, Potion = true });
                return ai.Decide(B(OnlyHearts), fight, new AutoPlayConfig { Potion = true, PotionPct = pct, PotionMax = max, FastFarm = true, MpPotion = true }, false);
            }
            Assert.AreEqual((true, 2), (Pick(600, 400).HpPotion, Pick(600, 400).Slot), "60% máu, đòn 400 có thể chí mạng 640: uống dù ngưỡng đặt 30%, bình hồi nhiều trước");
            Assert.IsFalse(Pick(750, 600).HpPotion, "trên 70% máu: chưa uống");
            Assert.IsTrue(Pick(750, 600, 90).HpPotion, "người chơi đặt ngưỡng cao hơn thì theo người chơi");
            Assert.IsFalse(Pick(600, 300).HpPotion, "đòn nặng nhất 480: an toàn");
            Assert.IsFalse(Pick(100, 700, max: 2).HpPotion, "hai bình chỉ lên 600, vẫn chết: không phí lượt");
            Assert.IsTrue(Pick(100, 700).HpPotion, "ba bình lên 850: cứu được");
            Assert.IsFalse(Pick(100, 1200).HpPotion, "đầy máu cũng chết");
            Assert.IsFalse(Pick(600, 400, kind: 0).HpPotion, "đánh quái thường: theo ngưỡng 30%");
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Fast_farm_drinks_health_first_when_the_next_blow_could_kill()
        {
            AutoPlayConfig cfg = Farm();
            cfg.Potion = true;
            cfg.PotionPct = 30;
            AutoChoice low = Ai().Decide(B(SwordsAndHearts), Timed(1003, 50, 20), cfg, false);
            Assert.AreEqual((AutoChoiceKind.Item, 3), (low.Kind, low.Slot), "nguy: bình máu trước chưởng");
            cfg.Potion = false;
            Assert.AreEqual(AutoChoiceKind.Skill, Ai().Decide(B(SwordsAndHearts), Timed(1003, 50, 20), cfg, false).Kind, "không dùng bình máu: vẫn tung chưởng, không đi ăn tim");
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Fast_farm_still_eats_swords_first_when_the_next_blow_could_kill()
        {
            AutoPlayConfig cfg = Farm();
            cfg.Potion = false;
            foreach (int mana in new[] { 0, 50 })
            {
                Assert.AreEqual((AutoChoiceKind.Swap, SwordMove), Pick(FourSwords, mana), $"{mana} mana: bốn kiếm");
                Assert.AreEqual(AutoChoiceKind.Swap, Pick(FireSwords, mana).Item1, $"{mana} mana: kiếm lửa");
            }
            Assert.AreEqual((AutoChoiceKind.Swap, SwordMove), Pick(SwordsAndHearts, 0), "ba kiếm trước khi bơm");
            Assert.AreEqual(AutoChoiceKind.Item, Pick(OnlyHearts, 0).Item1, "hết kiếm: bơm, không ăn tim");

            (AutoChoiceKind, Move) Pick(string[] rows, int mana)
            {
                AutoChoice c = Ai().Decide(B(rows), Timed(1003, mana, 20), cfg, false);
                return (c.Kind, c.Move);
            }
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        [Test]
        public void Smart_eats_mana_before_pumping_for_the_fire_sword_skill_too()
        {
            AutoChoice Pick(string[] rows, bool fast) => Ai().Decide(B(rows), Timed(1001, 0), Farm(fast), false);
            Assert.AreEqual((AutoChoiceKind.Swap, new Move(6, 6, 6, 7)), (Pick(YinsAndHearts, false).Kind, Pick(YinsAndHearts, false).Move));
            Assert.AreEqual(new Move(6, 0, 6, 1), Pick(FourYins, false).Move, "bốn âm dương trước ba kiếm");
            Assert.AreEqual(AutoChoiceKind.Item, Pick(YinsAndHearts, true).Kind, "Farm nhanh: bơm luôn");
        }

        // docs/app/auto-fight-levels.md#hàng-4-và-kiếm-lửa
        [Test]
        public void Swords_are_eaten_before_other_pieces_unless_in_danger()
        {
            // Ba tim hồi 900, nhiều điểm hơn ba kiếm: khi không nguy vẫn ăn kiếm.
            Board b = B(SwordsAndHearts);
            AiSide mob = Side(5000, 5000, 8);
            foreach (bool timed in new[] { false, true })
            {
                AiPick pick = AutoAi.BestMove(b, Side(100, 1000, 10, 300), mob, AiStrategy.For(timed));
                Assert.AreEqual((SwordMove, EatRank.Sword), (pick.Move, pick.First), $"tính giờ {timed}");
                Assert.AreEqual(HeartMove, AutoAi.BestMove(b, Side(30, 1000, 10, 300), mob, AiStrategy.For(timed)).Move, $"tính giờ {timed}, nguy: hồi máu");
            }
        }

        // docs/app/auto-fight-levels.md#đủ-mana-thì-tung-chưởng
        [Test]
        public void Enough_mana_is_spent_on_a_skill_not_on_more_mana()
        {
            // Bàn chỉ ăn được ba âm dương, không có kiếm.
            Board yins = B(
                "........",
                "........",
                "........",
                "........",
                "........",
                "Y.......",
                "Y.......",
                ".Y......");
            AutoChoice Pick(int mobHp, int mana, int pct = 30)
            {
                BattleStart start = Start(130, mobHp, mana);
                start.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = 5, Potion = false });
                return Ai().Decide(yins, start, new AutoPlayConfig { MpPotion = true, MpPotionPct = pct }, false);
            }
            Assert.AreEqual((AutoChoiceKind.Item, 4), (Pick(1000, 10).Kind, Pick(1000, 10).Slot), "10 nội lực chưa đủ chưởng 25: uống");
            Assert.AreEqual((AutoChoiceKind.Skill, 1000), (Pick(1000, 25).Kind, Pick(1000, 25).SkillId), "một vạch đủ chưởng dù dưới ngưỡng 30%: tung, không uống");
            Assert.AreEqual(AutoChoiceKind.Skill, Pick(1000, 50, 70).Kind, "ngưỡng đặt cao cũng vậy");
            Assert.AreEqual(AutoChoiceKind.Skill, Pick(1000, 60).Kind, "không để dành nội lực mà đi ăn thêm âm dương");
            Assert.AreEqual(AutoChoiceKind.Item, Pick(90, 10).Kind, "quái còn 9 kiếm máu mà bàn hết kiếm: bơm cho đủ Hỏa Cầu");
        }

        [Test]
        public void A_bonus_turn_left_means_the_mob_does_not_answer()
        {
            // 24 HP, quái kiếm 8: ăn tim thì bộ ba kiếm còn lại của quái hạ được mình, nên phải ăn kiếm; còn lượt thêm thì chưa tới lượt quái.
            Board b = B(SwordsAndHearts);
            AiSide me = Side(24, 130, 10), mob = Side(1000, 1000, 8);
            Board afterHearts = b.Clone();
            afterHearts.Swap(HeartMove);
            Outcome hearts = Rules.Settle(afterHearts, null);
            Assert.IsFalse(hearts.ExtraTurn, "đầu bài: ba tim không được thêm lượt");
            AiStrategy last = AiStrategy.For(), left = AiStrategy.For(false, 1);
            Assert.Less(AutoAi.Rest(afterHearts, 0, me, mob, last, last.Flat()), 0, "lượt cuối: trừ nước đáp");
            Assert.GreaterOrEqual(AutoAi.Rest(afterHearts, 0, me, mob, left, left.Flat()), 0, "còn lượt thêm: nước kế của mình");
            Assert.IsTrue(left.Keeps);
            Assert.IsFalse(last.Keeps);
            AiStrategy one = AiStrategy.For(), two = AiStrategy.For(false, 1);
            double next = AutoAi.BestNext(b, me, mob, one.Flat());
            Assert.AreEqual(next + AutoAiSpec.BankedTurnSwords * me.Sword, AutoAi.Rest(b, 1, me, mob, two, two.Flat()), 1e-9, "còn thêm một lượt để dành");
            Assert.AreEqual(next - AutoAi.AnswerValue(b, mob, me, one), AutoAi.Rest(b, 1, me, mob, one, one.Flat()), 1e-3,
                "chỉ được thêm một lượt: sau nước kế quái vẫn đáp");
        }

        [Test]
        public void A_timed_battle_is_played_without_the_mob_answer()
        {
            AiStrategy s = AiStrategy.For(true, 3);
            Assert.AreEqual((0.0, 0.0, 0, true), (s.Reply, s.ExtraTurn, s.BonusLeft, s.Keeps), "quái không đi viên, lượt thêm không có nghĩa");
            Assert.AreEqual(AutoAiSpec.TimedFollow, s.Lookahead);
            Board b = B(SwordsAndHearts);
            AiSide me = Side(24, 130, 10), mob = Side(1000, 1000, 8);
            Assert.AreEqual(AutoAiSpec.TimedFollow * AutoAi.BestNextTwo(b, me, mob, s.Flat()), AutoAi.Rest(b, 0, me, mob, s, s.Flat()), 1e-9,
                "nước kế luôn của mình");
            // Ba kiếm xong còn ba tim (hay ngược lại): nhìn hai nước thấy cả hai, nhìn một nước chỉ thấy ba kiếm = 30.
            Assert.AreEqual(30, AutoAi.BestNext(b, me, mob, s.Flat()), 1e-9);
            Assert.Greater(AutoAi.BestNextTwo(b, me, mob, s.Flat()), 30);
            AiSide dying = Side(30, 1000, 8);
            Assert.AreEqual(AutoAiSpec.Kill, AutoAi.BestNextTwo(b, me, dying, s.Flat()), "ba kiếm hạ được quái: không cần nhìn tiếp");
            // Vẫn uống bình: bàn chỉ có tim, 20/130 HP.
            BattleStart start = Start(20, 1000);
            start.Kind = BattleFlowSpec.TimedKind;
            var cfg = new AutoPlayConfig { PotionsTaken = 1 };
            Assert.IsTrue(Ai().Decide(B(OnlyHearts), start, cfg, false).HpPotion);
            cfg.PotionsTaken = cfg.PotionMax;
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(OnlyHearts), start, cfg, false).Kind, "đủ tối đa");
            Board four = B(
                "........",
                "........",
                "HH.H....",
                "..H.....",
                "........",
                "........",
                "........",
                "........");
            Assert.IsTrue(AutoAi.BestMove(four, me, mob, AiStrategy.For()).EatFirst, "trận theo lượt: hàng 4 được thêm lượt, ăn trước khi uống");
            Assert.IsFalse(AutoAi.BestMove(four, me, mob, s).EatFirst, "trận tính giờ: hàng 4 không được thêm lượt");
        }

        [Test]
        public void Mana_potions_follow_their_box_threshold_and_cap()
        {
            BattleStart start = Start(130, 1000, 10);
            start.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = 5, Potion = false });
            var on = new AutoPlayConfig { MpPotion = true, MpPotionPct = 30 };
            var ai = Ai();
            AiSide me = ai.Side(start.Player, 0, -1);
            Assert.AreEqual(1, Count(ai.Potions(start, on, me), false), "bật, nội lực 10 < 30%: được uống");
            Assert.AreEqual(0, Count(ai.Potions(start, new AutoPlayConfig { MpPotion = false }, me), false), "tắt");
            Assert.AreEqual(0, Count(ai.Potions(start, new AutoPlayConfig { MpPotion = true, MpPotionPct = 10 }, me), false), "chưa dưới ngưỡng");
            Assert.AreEqual(0, Count(ai.Potions(start, on, me), true), "máu đầy: bình máu chưa dưới ngưỡng");
            AiPotion mp = ai.Potions(start, on, me).Find(p => !p.Hp);
            Assert.AreEqual(25, mp.ManaGain, "bình nội lực +25");
            BattleStart low = Start(20, 1000);
            Assert.AreEqual(32, ai.Potions(low, on, ai.Side(low.Player, 0, -1)).Find(p => p.Hp).HpGain, "Hoàn Linh Dược ⌊25% × 130⌋");
            Assert.AreEqual((1, 10), (on.MpPotionMin, on.MpPotionMax), "mặc định tối thiểu 1, tối đa 10");
            for (int i = 0; i < on.MpPotionMax; i++)
            {
                Assert.AreEqual(1, Count(ai.Potions(start, on, me), false), $"đã uống {i} bình: còn được uống");
                ai.Drank(9, false);
            }
            Assert.AreEqual(0, Count(ai.Potions(start, on, me), false), "đủ số bình tối đa mỗi trận");
        }

        [Test]
        public void A_percent_buff_is_read_as_a_share_of_the_base_stat()
        {
            // Kim Cang Hộ Thể từ 30/12 (game-server/docs/rules/battle.md#hiệu-ứng-nhiều-lượt): "Tăng 25% lực phòng thủ…".
            SkillEffect top = AutoActions.Effect(Tree, 2001, 20), low = AutoActions.Effect(Tree, 2001, 1);
            Assert.AreEqual((BuffStat.Defense, 25, true, 6), (top.Buff, top.BuffAmount, top.BuffPercent, top.BuffTurns));
            Assert.AreEqual((5, true), (low.BuffAmount, low.BuffPercent));
            SkillEffect flat = AutoActions.Parse(1002, 1, "Tăng 7 lực tấn công trong 3 lượt.", 50);
            Assert.AreEqual((BuffStat.Attack, 7, false, 3), (flat.Buff, flat.BuffAmount, flat.BuffPercent, flat.BuffTurns));
        }

        [Test]
        public void A_buff_is_remembered_once_a_turn_even_without_an_own_unit_row()
        {
            // Kim Cang Hộ Thể (2001) cấp 1: tăng P.Thủ trong N nước, máy chủ đếm nước của cả hai bên.
            SkillEffect fx = AutoActions.Effect(Tree, 2001, 1);
            Assert.AreEqual(BuffStat.Defense, fx.Buff);
            Assert.Greater(fx.BuffTurns, 2);
            var me = new Fighter { Id = "hero", Hp = 130, HpMax = 130, ManaMax = 100, PowerMax = 100, Skills = new[] { new FighterSkill(2001, 1) } };
            Board b = B(SwordsAndHearts);
            foreach (bool timed in new[] { false, true })
            {
                var ai = Ai();
                ai.Observe(new MoveResult { Side = 0, Skill = 2001 }, null, me, 0);
                Assert.AreEqual(fx.BuffTurns, ai.BuffTurns(BuffStat.Defense), "gói không có dòng của mình vẫn nhớ");
                BattleStart start = Start(130, 1000);
                if (timed) start.Kind = BattleFlowSpec.TimedKind;
                int left = fx.BuffTurns - (timed ? 1 : 2);
                ai.Decide(b, start, new AutoPlayConfig(), false);
                Assert.AreEqual(left, ai.BuffTurns(BuffStat.Defense), timed ? "trận tính giờ chỉ mình đi: hết một nước" : "một lượt của mình, một của quái");
                ai.Decide(b, start, new AutoPlayConfig(), true);
                Assert.AreEqual(left, ai.BuffTurns(BuffStat.Defense), "chọn lại sau khi bị từ chối vẫn là lượt đó");
            }
        }

        [Test]
        public void A_buff_is_worth_twice_as_much_when_only_the_player_moves()
        {
            SkillEffect buff = AutoActions.Effect(Tree, 1002, 1);
            Assert.AreEqual(BuffStat.Attack, buff.Buff, "đầu bài: kỹ năng tăng tấn công");
            Board b = B(SwordsAndHearts);
            AiSide me = Side(130, 130, 10, 2, 100), mob = Side(1000, 1000, 8);
            double byTurns = AutoActions.SkillScore(b, buff, me, mob, new AiStrategy(), 0, 0, 0);
            double timed = AutoActions.SkillScore(b, buff, me, mob, new AiStrategy { Timed = true }, 0, 0, 0);
            Assert.Greater(byTurns, 0);
            Assert.AreEqual(2 * byTurns, timed, 1e-9);
        }

        static SkillEffect Strike(int id, int cost, int damage, int areas) =>
            new SkillEffect { Id = id, Cost = cost, Kind = SkillKind.Damage, Damage = damage, Areas = areas > 0, AreaMin = areas, AreaMax = areas, AreaH = 3, AreaW = 3 };

        [Test]
        public void The_plan_saves_for_the_skill_that_kills_in_the_fewest_turns()
        {
            SkillEffect cheap = Strike(1, 25, 10, 0), strong = Strike(2, 100, 400, 4);
            var both = new List<SkillEffect> { cheap, strong };
            AiSide me = Side(130, 130, 10), big = Side(3000, 3000, 8), small = Side(40, 1000, 8);
            foreach (bool timed in new[] { false, true })
            {
                Assert.AreSame(strong, ManaPlan.Pick(both, me, big, timed), "quái nhiều máu: để dành cho chưởng mạnh");
                Assert.IsNull(ManaPlan.Pick(new List<SkillEffect>(), me, big, timed), "chưa học chưởng nào");
            }
            me.Mana = 25;
            Assert.AreSame(cheap, ManaPlan.Pick(both, me, small, false), "quái sắp chết: chưởng đang đủ nội lực hạ được luôn");
            me.ManaMax = 50;
            Assert.AreSame(cheap, ManaPlan.Pick(both, me, big, false), "chưởng mạnh không vừa thanh nội lực");
            AiSide unknown = Side(double.PositiveInfinity, double.PositiveInfinity, 8);
            Assert.IsFalse(double.IsInfinity(ManaPlan.Turns(cheap, me, unknown, true)), "máy chủ không gửi máu quái: vẫn ước được");
        }

        // docs/app/auto-fight-levels.md#trận-thường-cũng-bơm
        [Test]
        public void The_plan_counts_the_mana_potions_left_in_every_fight()
        {
            SkillEffect cheap = Strike(1, 25, 10, 0), strong = Strike(2, 50, 60, 0);
            var both = new List<SkillEffect> { cheap, strong };
            AiSide me = Side(130, 130, 10, mana: 25), mob = Side(400, 400, 8);
            me.YinYang = 0; // đổi viên gần như không thêm nội lực: lên được 50 hay không là do bình
            foreach (bool timed in new[] { false, true })
            {
                Assert.AreSame(cheap, ManaPlan.Pick(both, me, mob, timed), $"tính giờ {timed}, không còn bình: tung chưởng đang đủ");
                Assert.AreSame(strong, ManaPlan.Pick(both, me, mob, timed, 10), $"tính giờ {timed}, còn mười bình: bơm cho chưởng mạnh");
            }
            Assert.AreEqual(ManaPlan.Turns(strong, me, mob, false, 10) - ManaPlan.Turns(strong, me, mob, false, 9), 0, 1e-9, "bình dư không tính");

            BattleStart Fight()
            {
                BattleStart start = Start(130, 600, 25);
                start.Player.Skills = new[] { new FighterSkill(2000, 1), new FighterSkill(2006, 10) };
                start.Items.Add(new BattleItem { Slot = 4, ItemId = 1, Quantity = 10, Potion = false });
                return start;
            }
            AutoChoice c = Ai().Decide(B(OnlyHearts), Fight(), new AutoPlayConfig { MpPotion = true }, false);
            Assert.AreEqual((AutoChoiceKind.Item, 4), (c.Kind, c.Slot), "đủ Xích Lôi Công nhưng bơm thêm một bình là tung được Bách Lôi Uy Vũ");
        }

        [Test]
        public void Decide_saves_mana_for_the_planned_skill_but_finishes_a_dying_mob_with_any()
        {
            Board b = B(OnlyHearts); // đầy máu: đổi viên không được gì, để thấy rõ việc chờ là do để dành nội lực
            BattleStart Fight(int mobHp, int mana)
            {
                BattleStart start = Start(130, mobHp, mana);
                start.Player.Skills = new[] { new FighterSkill(1000, 1), new FighterSkill(1006, 20) };
                return start;
            }
            SkillEffect strong = AutoActions.Effect(Tree, 1006, 20), cheap = AutoActions.Effect(Tree, 1000, 1);
            Assert.Greater(strong.Cost, cheap.Cost, "đầu bài");
            foreach (bool timed in new[] { false, true })
            {
                AutoChoice Choose(int mobHp, int mana, params int[] picked)
                {
                    BattleStart start = Fight(mobHp, mana);
                    if (timed) start.Kind = BattleFlowSpec.TimedKind;
                    return Ai().Decide(b, start, new AutoPlayConfig { Skills = new List<int>(picked) }, false);
                }
                string at = $"tính giờ {timed}: ";
                Assert.AreEqual(AutoChoiceKind.Swap, Choose(3000, cheap.Cost).Kind, at + "đủ cho Hỏa Cầu nhưng để dành cho chưởng mạnh");
                AutoChoice c = Choose(3000, strong.Cost);
                Assert.AreEqual((AutoChoiceKind.Skill, 1006), (c.Kind, c.SkillId), at + "đủ nội lực: tung chưởng mạnh");
                c = Choose(35, cheap.Cost);
                Assert.AreEqual((AutoChoiceKind.Skill, 1000), (c.Kind, c.SkillId), at + "quái sắp chết: Hỏa Cầu hạ luôn, không chờ");
                c = Choose(3000, 100, 1000);
                Assert.AreEqual((AutoChoiceKind.Skill, 1000), (c.Kind, c.SkillId), at + "chỉ tích Hỏa Cầu: không để dành cho chưởng không tích");
            }
        }

        [Test]
        public void Sap_takes_a_share_of_the_mob_max_mana()
        {
            // Độc Thủy Ám Thuật (4002): trừ X% nội lực tối đa (X điểm), không dưới 0; quái 10 nội lực thì chỉ mất 10.
            SkillEffect sap = AutoActions.Effect(Tree, 4002, 1);
            Assert.AreEqual(SkillKind.Sap, sap.Kind);
            Board b = B(SwordsAndHearts);
            AiSide me = Side(130, 130, 10, 2, 100), mob = Side(1000, 1000, 8, 2, 80, 0, 25);
            AiSide low = mob;
            low.Mana = 10;
            var noReply = new AiStrategy();
            double full = AutoActions.SkillScore(b, sap, me, mob, noReply, 0, 0, 0);
            double little = AutoActions.SkillScore(b, sap, me, low, noReply, 0, 0, 0);
            double worth = mob.SkillDamage / mob.SkillCost;
            Assert.AreEqual(Math.Min(80, sap.Sap * 100) * worth, full, 1e-6);
            Assert.AreEqual(Math.Min(10, sap.Sap * 100) * worth, little, 1e-6);
        }

        [Test]
        public void What_a_battle_learnt_carries_over_to_the_next_battle_with_the_same_mob()
        {
            var memory = new AiMemory();
            var me = new Fighter { Id = "hero", Name = "Hiệp", Hp = 130, HpMax = 130, ManaMax = 100, PowerMax = 100 };
            var mob = new Fighter { Id = "mob", Name = "Kẻ Quấy Phá", Hp = 526, HpMax = 526, ManaMax = 100, PowerMax = 100 };
            Board b = B(SwordsAndHearts);
            b.Swap(SwordMove);
            Outcome o = Rules.Settle(b, null);
            var hit = new MoveResult { Side = 1, Move = SwordMove };
            hit.Units.Add(new UnitChange("mob", 36, 526, 0, 0));
            var first = Ai();
            first.Meet(me, mob, memory);
            first.Observe(hit, o, mob, 1);
            double learnt = first.Sword(1);
            Assert.Greater(learnt, AutoAiSpec.Prior.MobSword, "36 / 3 kiếm = 12 > 8");
            var next = Ai();
            next.Meet(me, mob, memory);
            Assert.AreEqual(learnt, next.Sword(1), 1e-9, "trận sau cùng loại quái bắt đầu từ giá trị đã học");
            var other = Ai();
            other.Meet(me, new Fighter { Id = "mob", Name = "Gà Điên" }, memory);
            Assert.AreEqual(AutoAiSpec.Prior.MobSword, other.Sword(1), "loại quái khác: giá trị ban đầu");
            Assert.AreEqual(AutoAiSpec.Prior.MobSword, Ai().Sword(1), "không gắn (test, mô phỏng): không nhớ");
        }

        [Test]
        public void A_support_skill_does_not_eat_the_mana_saved_for_the_strike()
        {
            // Kim Cang Hộ Thể (2001, tăng thủ) rẻ hơn Liên Hoàn Lôi Cầu (2008): không được tung nó mỗi khi vừa đủ giá rồi không bao giờ tới giá 2008.
            SkillEffect buff = AutoActions.Effect(Tree, 2001, 10), strike = AutoActions.Effect(Tree, 2008, 20);
            Assert.Less(buff.Cost, strike.Cost, "đầu bài");
            Board b = B(OnlyHearts);
            foreach (bool timed in new[] { false, true })
            {
                BattleStart start = Start(130, 3000, buff.Cost);
                if (timed) start.Kind = BattleFlowSpec.TimedKind;
                start.Player.Skills = new[] { new FighterSkill(2001, 10), new FighterSkill(2008, 20) };
                Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, start, new AutoPlayConfig(), false).Kind, $"tính giờ {timed}: để dành");
                AutoChoice c = Ai().Decide(b, start, new AutoPlayConfig { Skills = new List<int> { 2001 } }, false);
                Assert.AreEqual((AutoChoiceKind.Skill, 2001), (c.Kind, c.SkillId), $"tính giờ {timed}: chỉ tích chưởng tăng thủ thì vẫn dùng");
            }
        }

        [Test]
        public void New_gear_is_learnt_within_two_battles()
        {
            var memory = new AiMemory();
            var me = new Fighter { Id = "hero", Name = "Hiệp", Hp = 130, HpMax = 130, ManaMax = 100, PowerMax = 100 };
            var mob = new Fighter { Id = "mob", Name = "Kẻ Quấy Phá", Hp = 526, HpMax = 526, ManaMax = 100, PowerMax = 100 };
            Board b = B(SwordsAndHearts);
            b.Swap(SwordMove);
            Outcome o = Rules.Settle(b, null);
            double Battle(int damage)
            {
                var ai = Ai();
                ai.Meet(me, mob, memory);
                var hit = new MoveResult { Side = 0, Move = SwordMove };
                hit.Units.Add(new UnitChange("hero", damage, 130, 0, 0));
                for (int i = 0; i < 20; i++) ai.Observe(hit, o, me, 0);
                return ai.Sword(0);
            }
            for (int i = 0; i < 30; i++) Battle(30);
            Assert.AreEqual(10, Battle(30), 0.1, "cả buổi đánh 10 mỗi kiếm");
            Battle(90);
            Assert.Greater(Battle(90), 26, "thay đồ thành 30 mỗi kiếm: trận thứ hai đã gần đúng");
        }

        static int Count(List<AiPotion> list, bool hp) => list.FindAll(p => p.Hp == hp).Count;

        [Test]
        public void Learns_damage_per_sword_and_heal_per_heart_from_results()
        {
            var ai = Ai();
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

        sealed class Stage : FakeStage
        {
            public readonly List<Move> Swaps = new List<Move>();
            public override bool SendSwap(Move move)
            {
                Swaps.Add(move);
                return true;
            }
        }

        [Test]
        public void Battle_flow_plays_the_session_config_and_learns_from_its_result()
        {
            // Mình đầy máu: ba kiếm (30) hơn ba tim (không hồi được gì). Cài đặt tự chơi của phiên dùng chung cho Offline lẫn Online.
            var cfg = new AutoPlayConfig { Potion = false };
            BattleStart start = Start(130, 1000);
            start.Board = (short[])B(SwordsAndHearts).Cells.Clone();
            var stage = new Stage();
            var ai = new AutoAi();
            var flow = new BattleFlow(stage, start, ai, new Random(1), autoPlay: cfg);
            ai.Tree = Tree;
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
            for (int i = 0; i < 400 && ai.Observed == 0; i++) flow.Tick();
            Assert.AreEqual((AutoAiSpec.Prior.OwnSword * AutoAiSpec.Weight.OwnSword + 45) / (AutoAiSpec.Weight.OwnSword + 3), ai.Sword(0), 1e-9,
                "BattleFlow cho AutoAi học sát thương mỗi kiếm từ nước của mình");
        }

        // Mô phỏng: cùng một bộ hạt giống, quái chọn nước như quái thật (mob_ai). "Heo vừa" 350 HP: tự chơi cũ còn thắng được một phần;
        // "Heo dai" 1000 HP: tự chơi cũ gần như không thắng.
        [TestCase(350, 120)]
        [TestCase(1000, 200)]
        public void Simulated_win_rate_is_far_above_random_play(int mobHp, int battles)
        {
            var rate = new double[2];
            double decideMs = 0, maxMs = 0;
            int decisions = 0;
            for (int p = 0; p < rate.Length; p++)
            {
                int won = 0;
                for (int seed = 1; seed <= battles; seed++)
                {
                    AutoAiSim.Result r = AutoAiSim.Fight(seed, p == 0, mobHp, Tree);
                    if (r.Won) won++;
                    decideMs += r.DecideMs;
                    decisions += r.Decisions;
                    maxMs = Math.Max(maxMs, r.MaxDecideMs);
                }
                rate[p] = won / (double)battles;
            }
            double avg = decisions > 0 ? decideMs / decisions : 0;
            string line = $"[AutoAi] quái {mobHp} HP, {battles} trận: ngẫu nhiên (cũ) {rate[0]:P1}, tự đánh {rate[1]:P1}; " +
                $"tính nước trung bình {avg:F2} ms, lâu nhất {maxMs:F1} ms";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log(line);
            const double margin = 0.3;
            Assert.Greater(rate[1], rate[0] + margin, "hơn hẳn tự chơi cũ");
            Assert.Less(avg, 5, "mỗi lượt tính một lần, phải nhanh");
        }
    }
}
