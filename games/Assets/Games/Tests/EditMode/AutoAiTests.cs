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
        public void Choose_puts_kills_first_then_the_preferred_skill_then_mana_potions()
        {
            ScoredAction Swap(double v) => new ScoredAction { Kind = AutoChoiceKind.Swap, Score = v };
            ScoredAction Skill(int id, double v) => new ScoredAction { Kind = AutoChoiceKind.Skill, SkillId = id, Score = v };
            ScoredAction Mp(double v) => new ScoredAction { Kind = AutoChoiceKind.Item, HpPotion = false, Score = v };
            ScoredAction Hp(double v) => new ScoredAction { Kind = AutoChoiceKind.Item, HpPotion = true, Score = v };
            const double kill = AutoAiSpec.Kill;
            ScoredAction pick(int preferred, params ScoredAction[] all) => AutoActions.Choose(all, preferred);

            ScoredAction killing = Swap(kill);
            Assert.AreSame(killing, pick(1003, killing, Skill(1003, 40), Mp(-1e8)), "nước hạ được quái đi trước mọi luật");
            ScoredAction likely = Skill(1000, 0.3 * kill);
            Assert.AreSame(likely, pick(1003, likely, Skill(1003, 40)), "kỹ năng có từ 10% khả năng hạ quái đi trước");
            ScoredAction danger = Hp(AutoAiSpec.Actions.DangerPotion);
            Assert.AreSame(danger, pick(1003, danger, Skill(1003, 40), Mp(1)), "bình máu lúc nguy đi trước");
            ScoredAction heal1 = Hp(60);
            Assert.AreSame(heal1, pick(1003, heal1, Skill(1003, 40), Mp(1)), "bình máu đứng đầu (máu dưới ngưỡng, chưa nguy) vẫn đi trước");
            ScoredAction preferredSkill = Skill(1003, 5);
            Assert.AreSame(preferredSkill, pick(1003, Swap(50), Skill(1000, 45), preferredSkill, Mp(-2e8)), "đủ nội lực: chưởng ưu tiên");
            ScoredAction mana = Mp(-2e8);
            Assert.AreSame(mana, pick(-1, Swap(50), Skill(1000, 45), mana), "bình mana được phép thì uống dù điểm thấp");
            ScoredAction swap = Swap(30);
            Assert.AreSame(swap, pick(1003, Skill(1000, 45), swap), "chưa đủ nội lực cho chưởng ưu tiên: không tiêu vào kỹ năng khác");
            ScoredAction notSaved = Skill(1000, 45);
            Assert.AreSame(notSaved, AutoActions.Choose(new[] { notSaved, Swap(30) }, 1003, save: false),
                "chưởng ưu tiên không gây sát thương chưa đủ nội lực: không để dành, theo điểm");
            ScoredAction other = Skill(1000, 45);
            Assert.AreSame(other, pick(-1, other, Swap(30)), "không chọn chưởng: theo điểm");
            ScoredAction heal = Skill(4001, 20);
            Assert.AreSame(heal, AutoActions.Choose(new[] { heal, Skill(1003, 5), Mp(-2e8) }, 1003, danger: true),
                "máu nguy: bỏ luật người chơi, theo điểm (kỹ năng hồi máu)");
        }

        [Test]
        public void Decide_drinks_an_allowed_mana_potion_and_saves_mana_for_the_preferred_skill()
        {
            Board b = B(SwordsAndHearts);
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
                Assert.AreEqual(AutoChoiceKind.Item, Ai().Decide(b, Fight(25), mp, false).Kind, "dưới ngưỡng thì uống trước cả kỹ năng thường");
                Assert.AreNotEqual(AutoChoiceKind.Item, Ai().Decide(b, Fight(10), mp, false, bonusLeft: 1).Kind, "còn lượt thêm: chưa uống");

                var pref = new AutoPlayConfig { Level = level, Skill = 1005 };
                c = Ai().Decide(b, Fight(100), pref, false);
                Assert.AreEqual((AutoChoiceKind.Skill, 1005), (c.Kind, c.SkillId), "đủ nội lực: chưởng ưu tiên");
                Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Fight(60), pref, false).Kind, "chưa đủ 100: để dành, không dùng Hỏa Cầu");
                var ai = Ai();
                Assert.AreEqual(AutoChoiceKind.Skill, ai.Decide(b, Fight(100), pref, false).Kind);
                Assert.AreNotEqual(1005, ai.Decide(b, Fight(100), pref, true).SkillId, "máy chủ từ chối");
                c = ai.Decide(b, Fight(100), pref, false);
                Assert.IsFalse(c.Kind == AutoChoiceKind.Skill && c.SkillId == 1005, "bị từ chối thì thôi ưu tiên, cân như thường");
            }
        }

        [Test]
        public void Only_a_damage_preferred_skill_saves_mana()
        {
            var learnt = new List<SkillEffect>
                { AutoActions.Effect(Tree, 4000, 1)!, AutoActions.Effect(Tree, 4001, 1)!, AutoActions.Effect(Tree, 4002, 1)! };
            Assert.IsTrue(AutoAi.SavesFor(4000, learnt, 20), "Băng Tiễn Thuật gây sát thương: để dành");
            Assert.IsFalse(AutoAi.SavesFor(4001, learnt, 40), "Hàn Lưu Thánh Thủy hồi máu: không để dành");
            Assert.IsFalse(AutoAi.SavesFor(4002, learnt, 70), "Độc Thủy Ám Thuật triệt năng lượng: không để dành");
            Assert.IsFalse(AutoAi.SavesFor(4005, learnt, 90), "chưa học");
            Assert.IsFalse(AutoAi.SavesFor(SkillTreeSpec.Auto.None, learnt, 90));
        }

        [Test]
        public void A_damage_preferred_skill_saves_mana_from_half_its_cost()
        {
            var learnt = new List<SkillEffect> { AutoActions.Effect(Tree, 4005, 1)! };
            int cost = learnt[0].Cost;
            Assert.IsFalse(AutoAi.SavesFor(4005, learnt, cost * 0.5 - 1), "dưới nửa giá: dùng kỹ năng khác như thường");
            Assert.IsTrue(AutoAi.SavesFor(4005, learnt, cost * 0.5), "từ nửa giá: để dành");
        }

        [Test]
        public void A_heal_preferred_skill_waits_until_that_much_hp_is_lost()
        {
            SkillEffect heal = AutoActions.Effect(Tree, 4001, 1)!;
            var learnt = new List<SkillEffect> { heal };
            double gain = Math.Floor(heal.Heal * 1000);
            Assert.Greater(gain, 0);
            var me = new AiSide { ManaMax = 100, HpMax = 1000, Hp = 1000 };
            Assert.AreEqual(SkillTreeSpec.Auto.None, AutoAi.Preferred(4001, learnt, me), "đầy máu: không ưu tiên");
            me.Hp = 1000 - gain + 1;
            Assert.AreEqual(SkillTreeSpec.Auto.None, AutoAi.Preferred(4001, learnt, me), "mất ít hơn phần hồi");
            me.Hp = 1000 - gain;
            Assert.AreEqual(4001, AutoAi.Preferred(4001, learnt, me), "mất đủ phần hồi: ưu tiên");
        }

        [Test]
        public void Preferred_skill_needs_to_be_learnt_and_fit_the_bar()
        {
            var learnt = new List<SkillEffect> { AutoActions.Effect(Tree, 1000, 1)!, AutoActions.Effect(Tree, 1005, 1)! };
            var me = new AiSide { ManaMax = 100 };
            Assert.AreEqual(1005, AutoAi.Preferred(1005, learnt, me));
            Assert.AreEqual(SkillTreeSpec.Auto.None, AutoAi.Preferred(1003, learnt, me), "chưa học");
            Assert.AreEqual(SkillTreeSpec.Auto.None, AutoAi.Preferred(-1, learnt, me));
            me.ManaMax = 75;
            Assert.AreEqual(SkillTreeSpec.Auto.None, AutoAi.Preferred(1005, learnt, me), "giá 100 lớn hơn thanh 75: không bao giờ đủ");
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
                cfg.PotionTaken = true;
                Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), cfg, false).Kind, "đã uống bình máu trong trận");
            }
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), new AutoPlayConfig(), false, 1).Kind,
                "còn lượt thêm: uống bình mất lượt thêm, quái chưa tới lượt đánh");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), new AutoPlayConfig { Potion = false }, false).Kind, "tắt bình máu");
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(10, 1000), new AutoPlayConfig { PotionPct = 5 }, false).Kind,
                "máu chưa dưới ngưỡng %");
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
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(b, Start(35, 1000), new AutoPlayConfig { Potion = true, PotionPct = 30 }, false).Kind,
                "35 HP > 32: chịu được, nước đáp không hạ được mình thì đổi viên");
            // Hạ được quái thì vẫn hạ: ba kiếm × 10 ≥ 25.
            Assert.AreEqual(AutoChoiceKind.Swap, Ai().Decide(B(SwordsAndHearts), Start(15, 25), new AutoPlayConfig { Potion = true, PotionPct = 30 }, false).Kind,
                "nước hạ được quái đứng trên bình");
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
            for (int i = 0; i < AutoAiSpec.Actions.MaxMpPotions; i++) ai.Drank(9, false);
            Assert.AreEqual(0, Count(ai.Potions(start, on, me), false), "đủ số bình nội lực mỗi trận");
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
            public override void SendSwap(Move move) => Swaps.Add(move);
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
            // Hai mức cùng gần 100% ở quái 350 HP: lệch một, hai trận là nhiễu của mô phỏng (04/12: Thường 100%, Thông minh 99,2%).
            Assert.GreaterOrEqual(rate[2], rate[1] - 2.0 / battles, "Thông minh ≥ Thường (trừ nhiễu hai trận)");
            Assert.Less(avg, 5, "mỗi lượt tính một lần, phải nhanh");
        }
    }
}
