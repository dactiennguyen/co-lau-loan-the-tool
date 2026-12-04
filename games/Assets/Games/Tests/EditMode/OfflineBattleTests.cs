using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.Core.World;
using Games.Dev;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace Games.Tests
{
    public class OfflineBattleTests
    {
        static SkillTree _tree;

        static SkillTree Tree => _tree ??= SkillTree.Parse(File.ReadAllText("Assets/Games/Resources/SkillTree.txt"));

        bool _buff;

        GameObject _host;

        static Outcome Runs(params int[] lengths)
        {
            var o = new Outcome();
            int k = Piece.KindIndex(Piece.YinYang);
            foreach (int n in lengths)
            {
                o.Runs.Add((Piece.YinYang, n));
                o.Cleared[k] += n;
                o.InRuns[k] += n;
            }
            return o;
        }

        static Board Pattern()
        {
            var cells = new short[64];
            short[] kinds = { Piece.Sword, Piece.Heart, Piece.YinYang, Piece.Peach };
            for (int r = 0; r < 8; r++)
                for (int c = 0; c < 8; c++) cells[r * 8 + c] = kinds[(r + 2 * c) % 4];
            return new Board(cells);
        }

        [SetUp]
        public void Begin()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
        }

        [TearDown]
        public void End()
        {
            OfflineBattle.BuffPlayer = _buff;
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
        }

        [Test]
        public void Without_learned_skills_the_player_still_sends_nine_slots()
        {
            var battle = new OfflineBattle(new Random(1), null, Tree);
            BattleStart start = battle.Open("hero", 10, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 4, Button = true }, 4, null);
            Assert.AreEqual(9, start.Player.Skills.Length);
            Assert.AreEqual(4000, start.Player.Skills[0]);
            for (int i = 1; i < 9; i++) Assert.AreEqual(-1, start.Player.Skills[i]);
        }

        [Test]
        public void Mana_is_credited_per_run()
        {
            Assert.AreEqual(8, OfflineBattle.Gains(Runs(3), 8).mana);
            Assert.AreEqual(13, OfflineBattle.Gains(Runs(4), 8).mana, "≈ 5X/3");
            Assert.AreEqual(24, OfflineBattle.Gains(Runs(5), 8).mana, "3X");
            Assert.AreEqual(6, OfflineBattle.Gains(Runs(3), 6).mana);
            Assert.AreEqual(10, OfflineBattle.Gains(Runs(4), 6).mana);
            Assert.AreEqual(18, OfflineBattle.Gains(Runs(5), 6).mana);
            Assert.AreEqual(16, OfflineBattle.Gains(Runs(3, 3), 8).mana);
        }

        [Test]
        public void Settle_records_runs_and_skill_destroyed_pieces()
        {
            Board b = Pattern();
            Assert.IsFalse(Rules.HasRun(b));
            for (int c = 0; c < 4; c++) b[c] = Piece.YinYang;
            Outcome o = Rules.Settle(b, new ListRefill(new[] { Piece.Sword, Piece.Heart, Piece.Sword, Piece.Heart }));
            CollectionAssert.AreEqual(new[] { (Piece.YinYang, 4) }, o.Runs);
            Assert.AreEqual(4, o.RunCount(Piece.YinYang));
            Assert.AreEqual(13, OfflineBattle.Gains(o, 8).mana);

            b = Pattern();
            Assert.AreEqual(Piece.YinYang, b[1]);
            Assert.AreEqual(Piece.Heart, b[8 + 0]);
            o = Rules.Settle(b, new ListRefill(new[] { Piece.Heart, Piece.Sword }), new[] { 1, 8 });
            Assert.AreEqual(1, o.SkillCount(Piece.YinYang));
            Assert.AreEqual(1, o.SkillCount(Piece.Heart));
            (int mana, int heal, int power) g = OfflineBattle.Gains(o, 8);
            Assert.AreEqual(8, g.mana, "một viên âm dương bị kỹ năng phá = một chuỗi 3");
            Assert.AreEqual(3 * OfflineBattleSpec.HeartHeal, g.heal, "một tim bị phá = ba tim");
            Assert.AreEqual(0, g.power);
        }

        [Test]
        public void Skill_damage_and_full_power_follow_the_logs()
        {
            Assert.AreEqual(3, OfflineBattleSpec.SkillDamage.BaseSwords);
            Assert.AreEqual(2, OfflineBattleSpec.SkillDamage.FullFactor);
            CollectionAssert.AreEqual(new[] { 1, 1, 0, 1, 0, 0, 1, 0, 0 }, OfflineBattleSpec.MobSkills.Weights);
        }

        [Test]
        public void Block_targets_never_repeat()
        {
            for (int seed = 0; seed < 200; seed++)
                foreach (int skill in new[] { 1000, 1006 })
                {
                    var battle = new OfflineBattle(new Random(seed), null, Tree);
                    battle.Open("hero", 120, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = true }, 1,
                        MockSkills.Build(1, new[] { 20, 20, 20, 20, 20, 20, 20, 20, 20 }, Tree));
                    battle.Start.Player.Mana = 100;
                    MoveResult r = battle.PlayerSkill(skill);
                    Assert.AreEqual(new HashSet<int>(r.Targets).Count, r.Targets.Count, $"seed {seed} skill {skill}");
                }
        }

        [Test]
        public void The_mob_picks_evenly_among_affordable_slots()
        {
            var counts = new Dictionary<int, int>();
            for (int seed = 0; seed < 400; seed++)
            {
                var battle = new OfflineBattle(new Random(seed), null, Tree);
                battle.Open("hero", 120, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = true }, 1, null);
                var pick = typeof(OfflineBattle).GetMethod("PickMobSkill", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Fighter mob = battle.Start.Opponent;
                mob.Mana = 60;
                int id = (int)pick.Invoke(battle, new object[] { mob });
                counts[id % 1000] = counts.TryGetValue(id % 1000, out int n) ? n + 1 : 1;
            }
            CollectionAssert.AreEquivalent(new[] { 0, 1, 3, 6 }, counts.Keys);
            foreach (int n in counts.Values) Assert.That(n, Is.InRange(60, 140), "đều trong bốn ô đủ nội lực");
        }

        public class ManaAndSkillHits
        {
            AutoPlayConfig _auto;

            bool _buff;

            static Outcome Runs(short piece, params int[] lengths)
            {
                var o = new Outcome();
                int k = Piece.KindIndex(piece);
                foreach (int n in lengths)
                {
                    o.Runs.Add((piece, n));
                    o.Cleared[k] += n;
                    o.InRuns[k] += n;
                }
                return o;
            }

            [SetUp]
            public void Begin()
            {
                _auto = AutoPlay.Settings;
                AutoPlay.Settings = new AutoPlayConfig();
                _buff = OfflineBattle.BuffPlayer;
                OfflineBattle.BuffPlayer = false;
                MapAttack.ResetFrame();
                MapAutoFarm.Stop(0);
            }

            [TearDown]
            public void End()
            {
                AutoPlay.Settings = _auto;
                OfflineBattle.BuffPlayer = _buff;
                MapAttack.ResetFrame();
                MapAutoFarm.Stop(0);
            }

            [Test]
            public void Mana_uses_a_real_base_rounded_once_per_move()
            {
                double x = OfflineBattleSpec.Mana.Player;
                Assert.AreEqual(8, OfflineBattle.Gains(Runs(Piece.YinYang, 3), x).mana);
                Assert.AreEqual(13, OfflineBattle.Gains(Runs(Piece.YinYang, 4), x).mana);
                Assert.AreEqual(15, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 3), x).mana, "một lần làm tròn: 15,4 → 15");
                Assert.AreEqual(23, OfflineBattle.Gains(Runs(Piece.YinYang, 5), x).mana);
                Assert.AreEqual(23, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 3, 3), x).mana);
                Assert.AreEqual(21, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 4), x).mana);
                int k = Piece.KindIndex(Piece.YinYang);
                int[] want = { 3, 5, 8, 10 };
                for (int n = 1; n <= 4; n++)
                {
                    var o = new Outcome();
                    o.Cleared[k] = n;
                    Assert.AreEqual(want[n - 1], OfflineBattle.Gains(o, x).mana, "viên rời " + n);
                }
                double m = OfflineBattleSpec.Mana.Mob;
                Assert.AreEqual(6, OfflineBattle.Gains(Runs(Piece.YinYang, 3), m).mana);
                Assert.AreEqual(11, OfflineBattle.Gains(Runs(Piece.YinYang, 4), m).mana);
                Assert.AreEqual(13, OfflineBattle.Gains(Runs(Piece.YinYang, 3, 3), m).mana);
            }

            [Test]
            public void Hearts_and_peaches_scale_by_run_like_mana()
            {
                int heart = 3 * OfflineBattleSpec.HeartHeal, peach = 3 * OfflineBattleSpec.PeachPower;
                Assert.AreEqual(heart, OfflineBattle.Gains(Runs(Piece.Heart, 3), 8).heal);
                Assert.AreEqual((int)Math.Round(heart * 5 / 3.0, MidpointRounding.AwayFromZero), OfflineBattle.Gains(Runs(Piece.Heart, 4), 8).heal);
                Assert.AreEqual(heart * 3, OfflineBattle.Gains(Runs(Piece.Heart, 5), 8).heal);
                Assert.AreEqual(25, OfflineBattle.Gains(Runs(Piece.Peach, 4), 8).power, "đào chuỗi 4 = 25 khi cơ số 15");
                Assert.AreEqual(peach * 3, OfflineBattle.Gains(Runs(Piece.Peach, 5), 8).power);
            }

            [Test]
            public void Skill_hit_is_sword_damage_times_three_plus_destroyed_swords_doubled_when_full_plus_flat()
            {
                Assert.AreEqual(207, OfflineBattle.SkillHit(39, 1, false, 51), "trận 78: 207 = 117 + 39 + 51");
                Assert.AreEqual(285, OfflineBattle.SkillHit(39, 0, true, 51), "trận 78 đầy: 2·117 + 51");
                Assert.AreEqual(11, OfflineSkillEffects.FlatDamage("Tấn công và gây 11 sát thương cho đối phương, đồng thời phá hủy từ 1 đến 2 vùng 2x2 các quân cờ."));
                Assert.AreEqual(0, OfflineSkillEffects.FlatDamage("Phục hồi 10% sinh lực"));
            }
        }
    }
}
