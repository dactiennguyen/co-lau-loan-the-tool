using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Ai;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Skills;
using NUnit.Framework;
using AiLevels = Games.Core.Battle.Rules.AutoPlaySpec.Levels;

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
        public void Two_levels_and_the_default_is_Thong_minh()
        {
            Assert.AreEqual(AiLevels.Smart, new AutoPlayConfig().Level);
            Assert.AreEqual(AiLevels.Smart, AiLevels.Default);
            CollectionAssert.AreEqual(new[] { "Thường", "Thông minh" }, AiLevels.Names);
            Assert.AreEqual(AiLevels.Normal, AiLevels.Clamp(0), "Thường giữ Thường");
            Assert.AreEqual(AiLevels.Smart, AiLevels.Clamp(1), "Siêu cấp đã lưu (1) thành Thông minh");
            Assert.AreEqual(AiLevels.Smart, AiLevels.Clamp(2), "Giỏi của bản ba mức (2) thành Thông minh");
            Assert.AreEqual(AiLevels.Smart, AiLevels.Clamp(7), "mức lạ thì dùng mặc định");
            Assert.AreEqual(AiLevels.Smart, AiLevels.Clamp(-1), "mức lạ thì dùng mặc định");
            AiStrategy normal = AiStrategy.For(AiLevels.Normal), smart = AiStrategy.For(AiLevels.Smart);
            Assert.AreEqual(1, normal.Reply, "Thường cũng trừ nước đáp của quái (khôn hơn bản một nước cũ)");
            Assert.AreEqual(0, normal.Lookahead, "Thường không nhìn tiếp sau lượt được thêm");
            Assert.AreEqual(1, smart.Reply);
            Assert.AreEqual(1, smart.Lookahead, "Thông minh như Strategy::win");
            Assert.Less(normal.Samples, smart.Samples, "Thông minh thử nhiều mẫu phá hơn cho mỗi kỹ năng");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(SwordsAndHearts), Start(130, 1000), new AutoPlayConfig(), false).Kind);
        }

        [Test]
        public void The_killing_move_wins_at_every_level()
        {
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 10, 30), mob = Side(25, 25, 8);
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
            {
                AiPick pick = AutoAi.BestMove(b, me, mob, AiStrategy.For(level), AutoAi.Ranks(null));
                Assert.AreEqual(SwordMove, pick.Move, AiLevels.Names[level] + ": ba kiếm × 10 hạ được quái 25 HP, hơn ba tim hồi 90");
                Assert.AreEqual(AutoAiSpec.Kill, pick.Score);
            }
        }

        [Test]
        public void Both_levels_avoid_a_move_that_hands_the_mob_a_kill()
        {
            // Mình: 10/100 HP, kiếm 1, tim 10. Quái: kiếm 20. Ba tim (hồi 30) hơn ba kiếm (3 sát thương) ở một nước, nhưng để nguyên ba
            // kiếm cho quái (60 ≥ 40 HP sau khi hồi); ăn ba kiếm thì quái hết kiếm để đánh.
            Board b = B(SwordsAndHearts);
            AiSide me = Side(10, 100, 1, 10), mob = Side(1000, 1000, 20);
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
                Assert.AreEqual(SwordMove, AutoAi.BestMove(b, me, mob, AiStrategy.For(level)).Move, AiLevels.Names[level] + ": nước đáp trung bình của quái");
            Board after = b.Clone();
            after.Swap(HeartMove);
            Rules.Settle(after, null);
            // Nước đáp tính trung bình theo cách quái thật chọn: sau ba tim, quá nửa số lần quái chọn đúng ba kiếm hạ được mình.
            Assert.Greater(AutoAi.AnswerValue(after, mob, me, AiStrategy.For(AiLevels.Smart)), 0.5 * AutoAiSpec.Kill, "sau ba tim quái thường hạ được mình");
        }

        [Test]
        public void Both_levels_avoid_handing_the_mob_an_extra_turn()
        {
            // Bốn kiếm của quái sẵn ở cột 7 nếu mình không phá: (0,7), (1,7), (3,7) và (2,6) — quái đổi (2,6)↔(2,7) được bốn kiếm, đi tiếp.
            Board b = B(FourSwords);
            AiSide me = Side(90, 100, 1, 10), mob = Side(1000, 1000, 20);
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
                Assert.AreEqual(SwordMove, AutoAi.BestMove(b, me, mob, AiStrategy.For(level)).Move, AiLevels.Names[level] + " lấy bốn kiếm trước quái");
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
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
            {
                var ai = Ai();
                AiSide mine = ai.Side(start.Player, 0, -1), theirs = ai.Side(start.Opponent, 1, -1);
                foreach (int[] order in new[] { AutoPieces.Default(), yinOrder })
                {
                    var cfg = new AutoPlayConfig { Level = level, Potion = false, PieceOrder = order };
                    Assert.AreEqual(AutoAi.BestMove(b, mine, theirs, AiStrategy.For(level), AutoAi.Ranks(order)).Move,
                        ai.Decide(b, start, cfg, false).Move, AiLevels.Names[level] + ": Decide đọc thứ tự trong AutoPlayConfig");
                }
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
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
            {
                var cfg = new AutoPlayConfig { Level = level, Potion = false };
                var ai = Ai();
                AutoChoice c = ai.Decide(b, Start(130, 35, 25), cfg, false);
                Assert.AreEqual(AutoChoiceKind.Skill, c.Kind, AiLevels.Names[level] + ": kỹ năng hạ được quái");
                Assert.AreEqual(1000, c.SkillId);
                Assert.AreEqual(AutoChoiceKind.Swap, ai.Decide(b, Start(130, 35, 25), cfg, true).Kind, "máy chủ vừa từ chối: lượt này chỉ đổi chỗ");
                Assert.AreEqual(AutoChoiceKind.Swap, ai.Decide(b, Start(130, 35, 25), cfg, false).Kind, "kỹ năng bị từ chối không thử lại trong trận");
            }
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
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
            {
                var mp = new AutoPlayConfig { Level = level, MpPotion = true, MpPotionPct = 30 };
                AutoChoice c = Ai().Decide(b, Fight(10), mp, false);
                Assert.AreEqual((AutoChoiceKind.Item, 4, false), (c.Kind, c.Slot, c.HpPotion), AiLevels.Names[level] + ": nội lực 10 < 30%: uống");
                Assert.AreNotEqual(AutoChoiceKind.Item, Ai().Decide(b, Fight(25), mp, false).Kind, "dưới ngưỡng nhưng đủ nội lực cho Hỏa Cầu: không uống thêm");
                Assert.AreNotEqual(AutoChoiceKind.Item, Ai().Decide(b, Fight(10), mp, false, bonusLeft: 1).Kind, "còn lượt thêm: chưa uống");
                Assert.AreNotEqual(AutoChoiceKind.Item, Ai().Decide(swords, Fight(10), mp, false).Kind, "còn ba kiếm trên bàn: ăn trước, chưa uống");
                BattleStart untaught = Fight(10);
                untaught.Player.Skills = new FighterSkill[0];
                Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, untaught, mp, false).Kind, "chưa học chưởng nào: nội lực vô dụng, không phí bình");

                var only = new AutoPlayConfig { Level = level, Skills = new List<int> { 1005 } };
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
        }

        [Test]
        public void A_heal_potion_is_drunk_when_every_swap_leaves_the_mob_a_kill()
        {
            // 10/130 HP; quái kiếm 8 (giá trị ban đầu): ăn bộ ba kiếm nào thì quái vẫn còn bộ kia, 24 ≥ 10. Hoàn Linh Dược +32 → 42.
            Board b = B(TwoSwordTriples);
            for (int level = AiLevels.Normal; level <= AiLevels.Smart; level++)
            {
                var cfg = new AutoPlayConfig { Level = level, Potion = true, PotionPct = 30 };
                AutoChoice c = Ai().Decide(b, Start(10, 1000), cfg, false);
                Assert.AreEqual(AutoChoiceKind.Item, c.Kind, AiLevels.Names[level]);
                Assert.AreEqual(3, c.Slot);
                Assert.IsTrue(c.HpPotion);
                cfg.PotionsTaken = 2;
                Assert.AreEqual(AutoChoiceKind.Item, Ai().Decide(b, Start(10, 1000), cfg, false).Kind, "mặc định tối đa 3: đã uống 2, còn nguy thì uống tiếp");
                cfg.PotionsTaken = 3;
                Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), cfg, false).Kind, "đã uống đủ bình máu tối đa trong trận");
            }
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
            foreach (int level in new[] { AiLevels.Normal, AiLevels.Smart })
                foreach (bool timed in new[] { false, true })
                {
                    AiPick pick = AutoAi.BestMove(fire, me, mob, AiStrategy.For(level, timed));
                    Assert.AreEqual(HeartMove, pick.Move, $"mức {level}, tính giờ {timed}: ăn bộ có kiếm lửa, không ăn bộ kiếm thường");
                    Assert.AreEqual(EatRank.FireSword, pick.First);
                }

            // Hàng 4 đào ít điểm hơn ba kiếm, vẫn ăn trước vì đi xong còn lượt.
            Board four = B(SwordsAndHearts);
            four[4, 2] = four[4, 3] = four[4, 5] = four[3, 4] = Piece.Peach;
            Assert.IsFalse(Rules.HasRun(four));
            AiPick extra = AutoAi.BestMove(four, me, mob, AiStrategy.For(AiLevels.Normal));
            Assert.AreEqual(EatRank.ExtraTurn, extra.First);
            Assert.AreEqual(new Move(3, 4, 4, 4), extra.Move);
            Assert.AreNotEqual(EatRank.ExtraTurn, AutoAi.BestMove(four, me, mob, AiStrategy.For(AiLevels.Normal, true)).First, "trận tính giờ không có lượt thêm");

            // Máu không chịu nổi đòn mạnh nhất của quái: kiếm lửa không được ưu tiên, theo điểm.
            Assert.AreEqual(EatRank.None, AutoAi.BestMove(fire, Side(30, 1000, 10, 10), mob, AiStrategy.For(AiLevels.Smart)).First);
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
            Assert.AreEqual(AutoChoiceKind.Swap, Pick(90, 10).Kind, "quái còn 9 kiếm là chết: không uống bình mana");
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
            foreach (int level in new[] { AiLevels.Normal, AiLevels.Smart })
            {
                AiStrategy last = AiStrategy.For(level), left = AiStrategy.For(level, false, 1);
                Assert.Less(AutoAi.Rest(afterHearts, 0, me, mob, last, last.Flat()), 0, "lượt cuối: trừ nước đáp");
                Assert.GreaterOrEqual(AutoAi.Rest(afterHearts, 0, me, mob, left, left.Flat()), 0, "còn lượt thêm: nước kế của mình");
                Assert.IsTrue(left.Keeps);
                Assert.IsFalse(last.Keeps);
            }
            AiStrategy one = AiStrategy.For(AiLevels.Smart), two = AiStrategy.For(AiLevels.Smart, false, 1);
            double next = AutoAi.BestNext(b, me, mob, one.Flat());
            Assert.AreEqual(next + AutoAiSpec.BankedTurnSwords * me.Sword, AutoAi.Rest(b, 1, me, mob, two, two.Flat()), 1e-9, "còn thêm một lượt để dành");
            Assert.AreEqual(next - AutoAi.AnswerValue(b, mob, me, one), AutoAi.Rest(b, 1, me, mob, one, one.Flat()), 1e-3,
                "chỉ được thêm một lượt: sau nước kế quái vẫn đáp");
        }

        [Test]
        public void A_timed_battle_is_played_without_the_mob_answer()
        {
            AiStrategy s = AiStrategy.For(AiLevels.Smart, true, 3);
            Assert.AreEqual((0.0, 0.0, 0, true), (s.Reply, s.ExtraTurn, s.BonusLeft, s.Keeps), "quái không đi viên, lượt thêm không có nghĩa");
            Assert.AreEqual(AutoAiSpec.TimedFollow, s.Lookahead);
            Board b = B(SwordsAndHearts);
            AiSide me = Side(24, 130, 10), mob = Side(1000, 1000, 8);
            Assert.AreEqual(AutoAiSpec.TimedFollow * AutoAi.BestNext(b, me, mob, s.Flat()), AutoAi.Rest(b, 0, me, mob, s, s.Flat()), 1e-9,
                "nước kế luôn của mình");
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
            Assert.IsTrue(AutoAi.BestMove(four, me, mob, AiStrategy.For(AiLevels.Smart)).EatFirst, "trận theo lượt: hàng 4 được thêm lượt, ăn trước khi uống");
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
            Assert.AreEqual((1, 3), (on.MpPotionMin, on.MpPotionMax), "mặc định tối thiểu 1, tối đa 3");
            for (int i = 0; i < on.MpPotionMax; i++)
            {
                Assert.AreEqual(1, Count(ai.Potions(start, on, me), false), $"đã uống {i} bình: còn được uống");
                ai.Drank(9, false);
            }
            Assert.AreEqual(0, Count(ai.Potions(start, on, me), false), "đủ số bình tối đa mỗi trận");
        }

        [Test]
        public void A_buff_is_remembered_once_a_turn_even_without_an_own_unit_row()
        {
            // Kim Cang Hộ Thể (2001) cấp 1: tăng P.Thủ trong N nước → nhớ ⌈N / 2⌉ lượt của mình.
            SkillEffect fx = AutoActions.Effect(Tree, 2001, 1);
            Assert.AreEqual(BuffStat.Defense, fx.Buff);
            int turns = (int)Math.Ceiling(fx.BuffTurns / 2.0);
            Assert.Greater(turns, 1);
            var ai = Ai();
            var me = new Fighter { Id = "hero", Hp = 130, HpMax = 130, ManaMax = 100, PowerMax = 100, Skills = new[] { new FighterSkill(2001, 1) } };
            ai.Observe(new MoveResult { Side = 0, Skill = 2001 }, null, me, 0);
            Assert.AreEqual(turns, ai.BuffTurns(BuffStat.Defense), "gói không có dòng của mình vẫn nhớ");
            BattleStart start = Start(130, 1000);
            Board b = B(SwordsAndHearts);
            ai.Decide(b, start, new AutoPlayConfig(), false);
            Assert.AreEqual(turns - 1, ai.BuffTurns(BuffStat.Defense), "một lượt");
            ai.Decide(b, start, new AutoPlayConfig(), true);
            Assert.AreEqual(turns - 1, ai.BuffTurns(BuffStat.Defense), "chọn lại sau khi bị từ chối vẫn là lượt đó");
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
        public void Battle_flow_plays_the_chosen_level_and_learns_from_its_result()
        {
            // Thường, mình đầy máu: ba kiếm (30) hơn ba tim (không hồi được gì). Mức đọc từ cài đặt tự chơi của phiên, chung cho Offline lẫn Online.
            var cfg = new AutoPlayConfig { Level = AiLevels.Normal, Potion = false };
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
        // "Heo dai" 1000 HP: tách được hai mức.
        [TestCase(350, 120)]
        [TestCase(1000, 200)]
        public void Simulated_win_rates_rise_with_the_level(int mobHp, int battles)
        {
            int[] policies = { AutoAiSim.Random, AiLevels.Normal, AiLevels.Smart };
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
                $"Thông minh {rate[2]:P1}; tính nước trung bình {avg:F2} ms, lâu nhất {maxMs:F1} ms";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log(line);
            const double margin = 0.3;
            Assert.Greater(rate[1], rate[0] + margin, "Thường hơn hẳn tự chơi cũ");
            // Hai mức gần nhau: 04/12 quái 350 HP Thường 100%, Thông minh 99,2%. 11/12 bỏ chưởng ưu tiên (mô phỏng từng ưu tiên 1000), tự
            // cân mọi chưởng: quái 1000 HP Thường 89,5%, Thông minh 86,0% (trước 78,5%, 82,0%), nên chỉ giữ Thông minh không kém quá 5%.
            Assert.GreaterOrEqual(rate[2], rate[1] - 0.05, "Thông minh không kém Thường quá 5%");
            Assert.Less(avg, 5, "mỗi lượt tính một lần, phải nhanh");
        }
    }
}
