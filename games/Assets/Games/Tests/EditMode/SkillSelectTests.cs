using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.Core.Ai;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.Dev;
using Games.UI.Screens;
using NUnit.Framework;
using C = Games.Core.Specs.SkillTreeSpec.Check;

namespace Games.Tests
{
    public class SkillSelectTests
    {
        const int AutoBound = 200;
        static SkillTree _tree;
        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        bool _buff;
        AutoPlayConfig _auto;
        List<OwnedSkill> _current;

        [SetUp]
        public void Begin()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
            _auto = AutoPlay.Settings;
            AutoPlay.Settings = new AutoPlayConfig();
            _current = MockSkills.Current;
        }

        [TearDown]
        public void End()
        {
            OfflineBattle.BuffPlayer = _buff;
            AutoPlay.Settings = _auto;
            MockSkills.Current = _current;
        }

        static List<OwnedSkill> Owned(int element, params int[] levels) => MockSkills.Build(element, levels, Tree);

        [Test]
        public void The_requirement_table_follows_the_suffix_of_the_id_in_all_three_trees()
        {
            Assert.AreEqual(27, Tree.Count);
            int[] first = { 2, 10, 32, 10, 32, 60, 10, 32, 60 }, last = { 97, 105, 127, 155 }, points = { 1, 2, 3, 2, 3, 4, 2, 3, 4 };
            int[] mana = { 25, 50, 75, 50, 75, 100, 50, 75, 100 }, pre = { -1, 0, 1, 0, 3, 4, 0, 6, 7 };
            foreach (int e in BattleSkillSpec.Elements)
            {
                List<SkillDef> t = Tree.Tree(e);
                Assert.AreEqual(9, t.Count);
                for (int i = 0; i < 9; i++)
                {
                    SkillDef d = t[i];
                    Assert.AreEqual(e * 1000 + i, d.Id);
                    Assert.AreEqual(pre[i] < 0 ? -1 : e * 1000 + pre[i], d.Prerequisite, "học trước " + d.Id);
                    Assert.AreEqual(20, d.Levels.Count);
                    Assert.AreEqual(first[i], d.At(1).CharLevel, "cấp NV cấp 1 " + d.Id);
                    Assert.AreEqual(first[i] + 5 * 19, d.At(20).CharLevel);
                    Assert.AreEqual(points[i], d.At(10).Points);
                    Assert.AreEqual(points[i] + 1, d.At(11).Points, "+1 từ cấp 11");
                    Assert.AreEqual(points[i] + 1, d.At(20).Points);
                    Assert.IsTrue(d.Levels.All(l => l.Mana == mana[i]));
                }
            }
            CollectionAssert.AreEqual(last, new[] { Tree.Get(1000).At(20).CharLevel, Tree.Get(1001).At(20).CharLevel, Tree.Get(1002).At(20).CharLevel, Tree.Get(1005).At(20).CharLevel });
        }

        [Test]
        public void Upgrade_checks_slot_then_prerequisite_only_when_unlearned_then_max_then_level_then_points()
        {
            List<SkillDef> t = Tree.Tree(1);
            int[] L(params int[] v) { var a = new int[9]; Array.Copy(v, a, v.Length); return a; }
            Assert.AreEqual(C.NeedPrerequisite, SkillRules.Check(t, L(0, 0), 1, 0, 0), "chưa học + học trước chưa học + 0 cấp → 2");
            Assert.AreEqual(C.Ok, SkillRules.Check(t, L(0, 1), 1, 99, 99), "đã học thì không xét học trước");
            Assert.AreEqual(C.Maxed, SkillRules.Check(t, L(20), 0, 0, 0), "tối đa trước cấp và điểm");
            Assert.AreEqual(C.NeedLevel, SkillRules.Check(t, L(1, 0, 0, 0), 3, 9, 0), "thiếu cấp trước thiếu điểm");
            Assert.AreEqual(C.NeedPoints, SkillRules.Check(t, L(1, 0, 0, 0), 3, 10, 1));
            Assert.AreEqual(C.Ok, SkillRules.Check(t, L(1, 0, 0, 0), 3, 10, 2));
            Assert.AreEqual(C.BadSlot, SkillRules.Check(t, L(), 9, 99, 99), "ô ngoài mảng");
            Assert.AreEqual(C.BadSlot, SkillRules.Check(t, L(), -1, 99, 99));
            Assert.AreEqual(C.Ok, SkillRules.Check(t, L(), 0, 2, 1), "học trước −1 bỏ qua");
            var orphan = new List<SkillDef>(t) { [1] = new SkillDef { Id = 1001, Prerequisite = 1999 } };
            orphan[1].Levels.AddRange(t[1].Levels);
            Assert.AreEqual(C.BadSlot, SkillRules.Check(orphan, L(1), 1, 99, 99), "mã học trước không có trong cây → 1");
        }

        [Test]
        public void Upgrade_messages_match_the_binary_strings()
        {
            List<SkillDef> t = Tree.Tree(1);
            var levels = new int[9];
            levels[0] = 20;
            Assert.AreEqual("Kỹ năng đã đạt cấp tối đa!", SkillRules.Message(C.Maxed, t, levels, 0));
            Assert.AreEqual("Cần phải học kỹ năng Phích Lịch Hỏa Sư trước!", SkillRules.Message(C.NeedPrerequisite, t, levels, 5));
            Assert.AreEqual("Yêu cầu nhân vật đạt cấp 60", SkillRules.Message(C.NeedLevel, t, levels, 5));
            Assert.AreEqual("Cần 4 điểm kỹ năng!", SkillRules.Message(C.NeedPoints, t, levels, 5));
            Assert.IsNull(SkillRules.Message(C.BadSlot, t, levels, 0));
            Assert.IsNull(SkillRules.Message(C.Ok, t, levels, 0));
        }

        [Test]
        public void Detail_of_an_unlearned_skill_matches_the_panel_read_from_the_game()
        {
            List<SkillDef> t = Tree.Tree(1);
            CollectionAssert.AreEqual(new[]
            {
                "Phích Lịch Hỏa Sư", "Cấp tối đa: 20", "Chưa học", "Tấn công và gây 73 sát thương cho đối phương.", "- Tiêu hao nội lực: 3 thành nội lực",
                "Điều kiện để học", "+ Nhân vật đạt cấp: 32", "+ Phải học: Liệt Hỏa Chi Kiếm", "+ Tiêu hao: 3 điểm kỹ năng",
            }, SkillRules.Detail(Tree.Get(1004), 0, t));
            List<string> learned = SkillRules.Detail(Tree.Get(1000), 1, t);
            CollectionAssert.AreEqual(new[] { "Cấp hiện tại: 1", Tree.Description(1000, 1), "- Tiêu hao nội lực: 1 thành nội lực", "Cấp kế tiếp: 2" }, learned.Skip(2).Take(4));
            Assert.IsFalse(learned.Any(l => l.StartsWith("+ Phải học")), "gốc không có học trước");
            List<string> maxed = SkillRules.Detail(Tree.Get(1000), 20, t);
            Assert.AreEqual("Đã đạt cấp tối đa", maxed[2], "sqm.a2: thay dòng Cấp hiện tại");
            Assert.IsFalse(maxed.Contains("Điều kiện để học"));
        }

        [Test]
        public void Auto_list_holds_learned_skills_in_order_and_stores_the_id()
        {
            List<OwnedSkill> owned = Owned(2, 3, 0, 0, 1, 0, 0, 2);
            CollectionAssert.AreEqual(new[] { 2000, 2003, 2006 }, SkillRules.AutoList(owned).Select(o => o.Id));
            Assert.AreEqual(2003, SkillRules.Toggle(-1, 2003));
            Assert.AreEqual(2006, SkillRules.Toggle(2003, 2006));
            Assert.AreEqual(-1, SkillRules.Toggle(2006, 2006), "chạm lại cùng mã thì −1");
            Assert.IsEmpty(SkillRules.AutoList(Owned(2)));
            var s = new HudState { Skills = owned };
            CollectionAssert.AreEqual(new[] { 2000, 2003, 2006 }, s.AutoSkills.Select(o => o.Id));
            s.AutoSkill = 2003;
            Assert.AreEqual(2003, AutoPlay.Settings.Skill, "lưu mã kỹ năng");
        }

        [Test]
        public void Auto_note_names_the_skill_and_its_mana_or_says_not_used()
        {
            List<OwnedSkill> owned = Owned(1, 3);
            Assert.AreEqual("Đã chọn: Hỏa Cầu Thuật, cần 1 thành nội lực.", SkillRules.Note(owned, Tree, 1000));
            Assert.AreEqual("Không dùng kỹ năng (chạm vào một kỹ năng để chọn).", SkillRules.Note(owned, Tree, -1));
            Assert.AreEqual("Không dùng kỹ năng (chạm vào một kỹ năng để chọn).", SkillRules.Note(owned, Tree, 2000), "mã không có trong danh sách");
            var cheap = new List<OwnedSkill> { new OwnedSkill(1000, 3, 10) };
            Assert.AreEqual("Đã chọn: Hỏa Cầu Thuật, cần 0 thành nội lực.", SkillRules.Note(cheap, null, 1000), "giá thô ≥ 1 thì vẫn in đoạn nội lực (sqa.h5)");
            Assert.AreEqual("Đã chọn: Hỏa Cầu Thuật.", SkillRules.Note(new List<OwnedSkill> { new OwnedSkill(1000, 3, 0) }, null, 1000), "giá thô 0 thì bỏ đoạn nội lực");
            Assert.AreEqual("Đã chọn: Hàn Lưu Thánh Thủy, cần 2 thành nội lực.", SkillRules.Note(Owned(4, 1, 1), Tree, 4001));
        }

        [Test]
        public void Potion_rule_uses_the_threshold_and_the_taken_flag()
        {
            Assert.IsTrue(AutoPlay.WantsPotion(true, 29, 100, 30, false));
            Assert.IsFalse(AutoPlay.WantsPotion(true, 30, 100, 30, false));
            Assert.IsFalse(AutoPlay.WantsPotion(false, 1, 100, 30, false));
            Assert.IsFalse(AutoPlay.WantsPotion(true, 0, 0, 30, false));
            Assert.IsFalse(AutoPlay.WantsPotion(true, 29, 100, 30, true), "sqa.j bật thì không uống");
        }

        sealed class Stage : IBattleStage
        {
            public readonly List<string> Sent = new List<string>();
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
            public void SendSwap(Move move) => Sent.Add("swap");
            public void SendSkill(int skill) => Sent.Add("skill" + skill);
            public void SendItem(int slot) => Sent.Add("item" + slot);
            public int CastSkill(MoveResult result) => 0;
            public void RequestMobMove() { }
        }

        static string AutoMove(Action<BattleStart> setup, bool taken = false)
        {
            var battle = new OfflineBattle(new Random(3), null, Tree);
            BattleStart start = battle.Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = true }, 1, Owned(1, 2));
            setup(start);
            var stage = new Stage();
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            Assert.IsFalse(AutoPlay.Settings.PotionTaken, "sqa.a(Z) xoá cờ j khi vào trận");
            if (taken) AutoPlay.Settings.PotionTaken = true;
            flow.OnTurn(true);
            for (int i = 0; i < BattleFlowSpec.FillWait + 3 + BattleFlowSpec.TurnWaitPlayer; i++) flow.Tick();
            Assert.IsTrue(flow.AcceptsInput);
            flow.SetAuto(true);
            for (int i = 0; i < AutoBound && stage.Sent.Count == 0; i++) flow.Tick();
            return stage.Sent.FirstOrDefault();
        }

        // 04/12: luật cũ "kỹ năng → bình → đổi viên" (sqma.q của game gốc) đã thay bằng best_action của bản làm lại
        // (docs/app/auto-fight-levels.md#chọn-hành-động; hành động nào được chọn: AutoAiTests). Ở đây chỉ còn phần BattleFlow giữ:
        // cờ một bình máu mỗi trận, ô tắt bình, kỹ năng chưa học không bao giờ dùng.
        [Test]
        public void Auto_play_keeps_one_heal_potion_a_battle_and_never_casts_an_unlearnt_skill()
        {
            SkillTree tree = AutoAi.Tree;
            AutoAi.Tree = Tree;
            try
            {
                AutoPlay.Settings = new AutoPlayConfig { Potion = true, PotionPct = 30 };
                Assert.AreNotEqual("item3", AutoMove(s => { s.Player.Mana = 0; s.Player.Hp = 10; }, true), "đã tự uống trong trận thì thôi");
                AutoPlay.Settings = new AutoPlayConfig { Potion = false, PotionPct = 30 };
                Assert.AreNotEqual("item3", AutoMove(s => { s.Player.Mana = 0; s.Player.Hp = 10; }), "tắt ô bình máu");
                AutoPlay.Settings = new AutoPlayConfig { Skill = 1001, Potion = false };
                string sent = AutoMove(s => { s.Player.Mana = 100; s.Player.Hp = s.Player.HpMax; });
                Assert.That(sent, Is.EqualTo("swap").Or.EqualTo("skill1000"), "chỉ kỹ năng đã học (1000), không phải 1001 đã chọn ở bản cũ");
            }
            finally
            {
                AutoAi.Tree = tree;
            }
        }

        [Test]
        public void Tapping_the_selected_skill_calls_use_first_then_closes_even_when_use_fails()
        {
            var log = new List<string>();
            SkillDialog.Press(true, true, () => log.Add("select"), () => log.Add("use"), () => log.Add("close"));
            CollectionAssert.AreEqual(new[] { "use", "close" }, log);
            log.Clear();
            SkillDialog.Press(true, false, () => log.Add("select"), () => log.Add("use"), () => log.Add("close"));
            Assert.IsEmpty(log, "thiếu nội lực: thôi");
            SkillDialog.Press(false, true, () => log.Add("select"), () => log.Add("use"), () => log.Add("close"));
            CollectionAssert.AreEqual(new[] { "select" }, log);
        }

        static (OfflineBattle battle, MoveResult r) CastOnce(int skill, int seed, int side = 0, Action<BattleStart> setup = null)
        {
            var battle = new OfflineBattle(new Random(seed), null, Tree);
            int element = skill / 1000;
            battle.Open("hero", 120, new BattleTarget { MobId = "mob1", Name = "Gà", Element = element, Button = side == 0 }, element,
                Owned(element, 1, 1, 1, 1, 1, 1, 1, 1, 1));
            Fighter actor = battle.Start.Side(side);
            actor.Mana = 100;
            setup?.Invoke(battle.Start);
            if (side == 0) return (battle, battle.PlayerSkill(skill));
            var cast = typeof(OfflineBattle).GetMethod("Cast", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            return (battle, (MoveResult)cast.Invoke(battle, new object[] { side, skill }));
        }

        [Test]
        public void Skills_destroy_by_their_pattern_and_level()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                MoveResult r = CastOnce(1000, seed).r;
                Assert.That(r.Targets.Count, Is.InRange(1, 2), "1000 cấp 1: 1–2 mục tiêu");
                var expect = new HashSet<int>();
                foreach (int t in r.Targets)
                    for (int dr = 0; dr < 2; dr++)
                        for (int dc = 0; dc < 2; dc++) expect.Add(t + dr * 8 + dc);
                CollectionAssert.AreEquivalent(expect, r.Cells, "hợp các khối 2×2 từ mục tiêu sang phải, xuống");

                r = CastOnce(2006, seed).r;
                Assert.AreEqual(1, r.Targets.Count);
                Assert.AreEqual(0, r.Targets[0] % 8, "mục tiêu ở cột 0");
                Assert.AreEqual(8, r.Cells.Count, "một hàng đủ 8 ô");

                r = CastOnce(2000, seed).r;
                Assert.IsEmpty(r.Targets);
                Assert.That(r.Cells.Count, Is.InRange(1, 3));

                r = CastOnce(1006, seed).r;
                Assert.AreEqual(9, r.Cells.Count);

                r = CastOnce(1001, seed).r;
                Assert.IsTrue(r.Fire);
                Assert.That(r.Cells.Count, Is.InRange(5, 7));

                foreach (int none in new[] { 1002, 1003, 2003, 4001, 4003 })
                    Assert.IsEmpty(CastOnce(none, seed).r.Cells, none + " không phá ô");
            }
        }

        [Test]
        public void A_skill_credits_the_caster_with_the_pieces_it_destroys()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                var battle = new OfflineBattle(new Random(seed), null, Tree);
                battle.Open("hero", 120, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = true }, 1, Owned(1, 1));
                Fighter p = battle.Start.Player;
                p.Mana = 60;
                p.Hp = 50;
                p.Power = 0;
                Board before = battle.Board.Clone();
                MoveResult r = battle.PlayerSkill(1000);
                Outcome o = Rules.Settle(before, new ListRefill(r.Refill), r.Cells);
                (int mana, int heal, int power) g = OfflineBattle.Gains(o, OfflineBattleSpec.Mana.Player);
                Assert.AreEqual(Math.Min(100, 60 - 25 + g.mana), p.Mana, "âm dương → nội lực");
                Assert.AreEqual(Math.Min(130, 50 + g.heal), p.Hp, "tim → máu");
                Assert.AreEqual(Math.Min(100, g.power), p.Power, "đào → sức mạnh");
            }
        }

        [Test]
        public void A_damaging_skill_hits_sword_damage_times_swords_plus_flat()
        {
            for (int seed = 0; seed < 30; seed++)
            {
                (OfflineBattle b, MoveResult r) = CastOnce(1003, seed);
                Assert.AreEqual(OfflineBattleSpec.PlayerSword * 3 + 45, r.Units[0].Damage, "1003 cấp 1: gây 45, không phá kiếm");
                (b, r) = CastOnce(1003, seed, 0, s => s.Player.Power = 100);
                Assert.AreEqual(0, b.Start.Player.Power, "sức mạnh về 0 sau đòn");
                Assert.AreEqual(OfflineBattleSpec.PlayerSword * 3 * 2 + 45, r.Units[0].Damage, "đầy sức mạnh: chỉ phần kiếm nhân 2");
            }
        }

        [Test]
        public void Mob_4001_heals_itself_and_deals_no_damage()
        {
            (OfflineBattle b, MoveResult r) = CastOnce(4001, 5, 1, s => s.Opponent.Hp = 20);
            Assert.AreEqual(20 + OfflineBattleSpec.MobHp * 11 / 100, b.Start.Opponent.Hp, "hồi 11% ở cấp 1");
            Assert.AreEqual(UnitChange.Same, r.Units[0].Damage, "dmg = −1");
            Assert.AreEqual(OfflineBattleSpec.PlayerHp, b.Start.Player.Hp);
            Assert.AreEqual(50, b.Start.Opponent.Mana, "trừ đúng 50");
        }

        [Test]
        public void Extra_turn_after_a_skill_is_honoured()
        {
            (OfflineBattle b, MoveResult r) = CastOnce(1002, 1);
            Assert.IsTrue(r.ExtraTurn, "1002 được đi tiếp");
            Assert.AreEqual(0, b.Side);
            int extra = 0, plain = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                (b, r) = CastOnce(1001, seed);
                if (r.ExtraTurn) { extra++; Assert.AreEqual(0, b.Side); }
                else { plain++; Assert.AreEqual(1, b.Side); }
            }
            Assert.Greater(extra, 0, "1001 có cơ hội đi tiếp");
            Assert.Greater(plain, 0);
        }

        [Test]
        public void Mobs_own_their_whole_tree_and_use_more_than_the_root()
        {
            var used = new HashSet<int>();
            for (int seed = 0; seed < 400; seed++)
            {
                var b = new OfflineBattle(new Random(seed), null, Tree);
                b.Open("hero", 3, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 4, Button = false });
                CollectionAssert.AreEqual(Enumerable.Range(4000, 9), b.Start.Opponent.Skills);
                b.Start.Opponent.Mana = 100;
                MoveResult r = b.MobMove();
                if (r != null && r.Skill > 0) used.Add(r.Skill);
            }
            Assert.Contains(4000, used.ToList());
            Assert.IsTrue(used.Any(id => id != 4000), "dùng cả mã khác mã gốc");
            Assert.IsFalse(used.Contains(4002) || used.Contains(4004), "chưa thấy trong capture");
        }

        [Test]
        public void Without_the_test_buff_the_player_has_only_learned_skills()
        {
            var b = new OfflineBattle(new Random(1), null, Tree);
            BattleStart s = b.Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1 }, 1, Owned(1, 4, 2, 0, 1));
            CollectionAssert.AreEqual(new[] { 1000, 1001, -1, 1003, -1, -1, -1, -1, -1 }, s.Player.Skills);
            Assert.AreEqual(4, s.Player.SkillLevel(1000));
            Assert.IsNull(b.PlayerSkill(1002), "chưa học thì không dùng được");
            OfflineBattle.BuffPlayer = true;
            s = new OfflineBattle(new Random(1), null, Tree).Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà" }, 1, Owned(1, 4));
            Assert.AreEqual(27, s.Player.Skills.Length, "bùa thử nghiệm mở cả 27");
        }

        [Test]
        public void Mock_upgrade_raises_the_level_and_spends_the_points()
        {
            var s = new HudState { Skills = Owned(1, 4), SkillPoints = 3 };
            MockSkills.Upgrade(s, 1000, Tree);
            Assert.AreEqual(5, s.Skills[0].Level);
            Assert.AreEqual(2, s.SkillPoints);
            MockSkills.Upgrade(s, 1001, Tree);
            Assert.AreEqual(1, s.Skills[1].Level);
            Assert.AreEqual(0, s.SkillPoints);
        }
    }
}
