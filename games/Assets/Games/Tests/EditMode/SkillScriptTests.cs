using System.Collections.Generic;
using System.Linq;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using NUnit.Framework;

namespace Games.Tests
{
    public class SkillScriptTests
    {
        static SkillStage Stage(float scale = 1)
        {
            var s = new SkillStage { BoardX = 366, BoardY = 80, Zoom = 1, ScreenWidth = 1068 };
            s.Boxes[0] = new SkillBox(150, 200, 60, 120, scale, 1);
            s.Boxes[1] = new SkillBox(860, 210, 80, 100, scale, 2);
            return s;
        }

        static readonly int[] None = new int[0];

        static SkillPlan Plan(int code, int side, IReadOnlyList<int> targets, IReadOnlyList<int> cells, int roll = 0, float scale = 1) =>
            SkillScript.Plan(code, side, Stage(scale), targets, cells, n => System.Math.Min(roll, n - 1));

        [Test]
        public void Fireball_flies_45_degrees_onto_the_target_then_onto_each_cell_centre()
        {
            SkillPlan p = Plan(1000, 0, new[] { 10 }, None, roll: 3);
            SkillSpawn first = p.Spawns[0], cell = p.Spawns[1];
            Assert.AreEqual((900 - 180, 260 - 180, 900, 260, 10), (first.X1, first.Y1, first.X2, first.Y2, first.Delay));
            Assert.AreEqual((366 + 21 + 2 * 42 + 21, 80 + 21 + 42 + 21), (cell.X2, cell.Y2));
            Assert.AreEqual(13, cell.Delay);
            Assert.AreEqual((1, 32, 22), (p.Hits[0].Side, p.Hits[0].Count, p.Hits[0].Ticks));
            SkillSpawn mirrored = Plan(1000, 1, None, None).Spawns[0];
            Assert.AreEqual(180 + 180, mirrored.X1);
        }

        [Test]
        public void Meteor_uses_the_ice_arrow_sheet_and_a_wider_random_delay()
        {
            SkillPlan p = Plan(4008, 0, new[] { 0 }, None, roll: 19);
            Assert.IsTrue(p.Spawns.All(s => s.Sheet == 4000));
            Assert.AreEqual(29, p.Spawns[1].Delay);
            Assert.AreEqual(24, Plan(1000, 0, new[] { 0 }, None, roll: 19).Spawns[1].Delay);
        }

        [Test]
        public void Cell_offsets_follow_each_skill_branch()
        {
            int cell = 2 * 8 + 3;
            SkillSpawn column = Plan(1006, 0, new[] { cell }, None).Spawns[1];
            Assert.AreEqual((366 + 21 + 4 * 42, 80 + 21 + 3 * 42), (column.X2, column.Y2));
            SkillSpawn lava = Plan(1007, 0, new[] { cell }, None).Spawns[1];
            Assert.AreEqual((366 + 21 + 4 * 42 + 21, 80 + 21 + 5 * 42 + 21), (lava.X1, lava.Y1));
            SkillSpawn snow = Plan(4006, 0, new[] { cell }, None).Spawns[1];
            Assert.AreEqual((366 + 21 + 4 * 42, 80 + 21 + 3 * 42 - 180), (snow.X1, snow.Y1));
            SkillSpawn ice = Plan(4007, 0, new[] { cell }, None).Spawns[0];
            Assert.AreEqual((366 + 21 + 4 * 42, 80 + 21 + 4 * 42 + 21), (ice.X1, ice.Y1));
            SkillSpawn ring = Plan(1001, 0, None, new[] { cell, cell }).Spawns[1];
            Assert.AreEqual((366 + 21 + 3 * 42, 80 + 21 + 2 * 42, 14), (ring.X1, ring.Y1, ring.Delay));
        }

        [Test]
        public void Phoenix_rises_from_the_bottom_row_one_column_right()
        {
            SkillSpawn s = Plan(1008, 1, new[] { 5, 9 }, None).Spawns.Single();
            Assert.AreEqual((366 + 21 + 6 * 42 + 21, 80 + 21 + 7 * 42 + 21, 0, 10), (s.X1, s.Y1, s.Y2, s.Delay));
            SkillHit hit = Plan(1008, 1, new[] { 5 }, None).Hits.Single();
            Assert.AreEqual((0, 10, 4), (hit.Side, hit.Count, hit.Ticks));
        }

        [Test]
        public void Palm_starts_at_the_caster_centre_and_the_factor_only_applies_when_scaled()
        {
            SkillSpawn s = Plan(1005, 0, None, None).Spawns[0];
            Assert.AreEqual((180, 260, 900, 260, 4), (s.X1, s.Y1, s.X2, s.Y2, s.Delay));
            Assert.AreEqual(SkillStage.Round((180 - 900) / 0.5f + 900), SkillStage.Toward(180, 900, 0.5f));
        }

        [Test]
        public void Chain_lightning_joins_the_broken_cells_then_the_target()
        {
            SkillPlan p = Plan(2000, 1, None, new[] { 0, 63 });
            SkillSpawn c = p.Spawns.Single();
            CollectionAssert.AreEqual(new[] { 366 + 21, 366 + 7 * 42 + 21, 180 }, c.Xs, "tâm ô sqmx.b(A) (0x13e939c)");
            CollectionAssert.AreEqual(new[] { 80 + 21, 80 + 7 * 42 + 21, 260 }, c.Ys);
            Assert.AreEqual(30, c.Delay);
            Assert.AreEqual((0, 30, 24), (p.Hits[0].Side, p.Hits[0].Count, p.Hits[0].Ticks));
        }

        [Test]
        public void Chain_segments_step_28_and_draw_from_the_top_left_end()
        {
            var pieces = new List<ChainPiece>();
            SkillChain.Walk(0, 0, 60, 0, pieces);
            CollectionAssert.AreEqual(new[] { 0, 28, 56 }, pieces.Select(p => p.X).ToArray());
            Assert.IsTrue(pieces.All(p => !p.Diagonal && p.Anchor == 6));
            pieces.Clear();
            SkillChain.Walk(0, 60, 0, 0, pieces);
            CollectionAssert.AreEqual(new[] { 32, 4, 0 }, pieces.Select(p => p.Y).ToArray());
            Assert.IsTrue(pieces.All(p => p.Transform == 5 && p.Anchor == 17));
            pieces.Clear();
            SkillChain.Walk(56, 0, 0, 56, pieces);
            Assert.AreEqual((true, 2, 28, 0), (pieces[0].Diagonal, pieces[0].Transform, pieces[0].X, pieces[0].Y));
        }

        [Test]
        public void Chain_clock_shows_a_point_every_six_ticks_and_blinks_every_two()
        {
            var c = new ChainClock(3, 25);
            var shown = new List<int>();
            var phase = new List<int>();
            for (int i = 0; i < 25; i++)
            {
                c.Step();
                shown.Add(c.Shown);
                phase.Add(c.Phase);
            }
            Assert.AreEqual(2, shown[5]);
            Assert.AreEqual(1, shown[4]);
            Assert.AreEqual(3, shown[11]);
            CollectionAssert.AreEqual(new[] { 1, 1, 0, 0, 1, 1 }, phase.Take(6).ToArray());
            Assert.IsFalse(c.Running);
        }

        [Test]
        public void Shock_aims_60_in_front_of_the_target_from_the_casters_near_edge()
        {
            SkillSpawn right = Plan(2004, 0, None, None).Spawns[0];
            Assert.AreEqual((210, 266, 960, 266), (right.X1, right.Y1, right.X2, right.Y2));
            SkillSpawn left = Plan(2004, 1, None, None).Spawns[0];
            Assert.AreEqual((860, 266, 120, 266), (left.X1, left.Y1, left.X2, left.Y2));
        }

        [Test]
        public void Bolts_cross_each_row_with_alternate_offsets()
        {
            SkillPlan p = Plan(2006, 0, new[] { 8, 16 }, None, roll: 7);
            SkillSpawn first = p.Spawns[0], row0 = p.Spawns[1], row1 = p.Spawns[2];
            Assert.AreEqual((366 - 68 - 7, 264, 900), (first.X1, first.Y1, first.X2));
            Assert.AreEqual((298, 80 + 42 + 21, 298 + 336 + 124), (row0.X1, row0.Y1, row0.X2), "y = sqmx.c(viên(r, 0).B) = tâm hàng (0x148a7d8)");
            Assert.AreEqual(298 - 40, row1.X1);
            Assert.AreEqual(1 + 2 + 3, p.Spawns.Count);
            Assert.AreEqual(264 - 40 + 40, p.Spawns[5].Y1);
            SkillPlan q = Plan(2006, 1, new[] { 8, 16 }, None);
            Assert.AreEqual((366 + 336 + 12, 366 - 112), (q.Spawns[1].X1, q.Spawns[1].X2));
            Assert.AreEqual(366 + 336 + 12 + 40, q.Spawns[2].X1);
        }

        [Test]
        public void Pillars_wait_two_more_ticks_per_cell()
        {
            SkillPlan p = Plan(2007, 0, new[] { 0, 1, 2 }, None, roll: 1);
            CollectionAssert.AreEqual(new[] { 16, 18, 20, 16 - 15 }, p.Spawns.Select(s => s.Delay).ToArray(), "M = max(10, 15 + rand(10)), không cộng 2i (a74 0x1472a24, 0x147bba0)");
            Assert.AreEqual((366 + 42 + 21, 80 + 42 + 21 - 21), (p.Spawns[0].X1, p.Spawns[0].Y1), "(tâm cột c + 1, tâm hàng h + 1 − ½) 0x1472b90");
        }

        [Test]
        public void Thunder_2007_also_strikes_the_target_body_and_reacts_at_the_largest_random_wait()
        {
            SkillPlan p = Plan(2007, 0, new[] { 0, 1, 2 }, None, roll: 1);
            SkillSpawn body = p.Spawns.Last();
            Assert.AreEqual((SkillFx.Pillar, 900, 310 - 10, 900, 0), (body.Fx, body.X1, body.Y1, body.X2, body.Y2), "a75(2007, Tx, e(t, T.y + T.h − 10), Tx, a79(0, …, sT)) 0x147bba0");
            Assert.AreEqual((900, 300, 1f), (body.PivotX, body.PivotY, body.Scale), "a76(sT) 0x147edc8");
            SkillHit hit = p.Hits.Single();
            Assert.AreEqual((1, 16, 10, 0), (hit.Side, hit.Count, hit.Ticks, hit.Delay), "c(t, M, M − 6) 0x1483964, M = 15 + rand");
            SkillPlan none = Plan(2007, 0, None, None);
            Assert.AreEqual(-5, none.Spawns.Single().Delay, "không có k: trễ −5");
            Assert.AreEqual((10, 4), (none.Hits.Single().Count, none.Hits.Single().Ticks), "không có k: (10, 4)");
            Assert.AreEqual(SkillStage.Round(310 + (300 - 310) * 0.5f), Plan(2007, 0, None, None, scale: 0.5f).Spawns[0].Y1, "e(t, …) co theo tỉ lệ");
        }

        [Test]
        public void Orbs_2008_and_ice_swords_4007_make_the_target_react()
        {
            SkillHit orb = Plan(2008, 0, None, new[] { 3, 9 }).Hits.Single();
            Assert.AreEqual((1, 32, 22, false), (orb.Side, orb.Count, orb.Ticks, orb.Rush), "sqmx.a(t, 32, 22, false) 0x1488ea8");
            SkillHit ice = Plan(4007, 1, new[] { 9, 20 }, None, roll: 7).Hits.Single();
            Assert.AreEqual((0, 17, 11), (ice.Side, ice.Count, ice.Ticks), "c(t, M, M − 6), M = 10 + rand(15) 0x14732f0");
            SkillHit empty = Plan(4007, 1, None, None).Hits.Single();
            Assert.AreEqual((10, 4), (empty.Count, empty.Ticks));
        }

        [Test]
        public void Sword_skills_send_the_caster_lunging_and_burst_by_the_casters_element()
        {
            SkillHit hit = Plan(1003, 0, None, None).Hits.Single();
            Assert.AreEqual((1, 34, 24, 10, true), (hit.Side, hit.Count, hit.Ticks, hit.Delay, hit.Rush), "sqmx.a(1 − bên, 34, 24, true) 0xb8ffac");
            SkillStage s = Stage();
            s.Boxes[0].Element = 4;
            SkillPlan p = SkillScript.Plan(1003, 0, s, None, None, n => 0);
            Assert.AreEqual(2, p.Sword.Burst, "v = sqcc.h / 2 của bên dùng (k72 0x1464d64)");
            s.Boxes[0].Element = -1;
            Assert.AreEqual(0, SkillScript.Plan(4004, 0, s, None, None, n => 0).Sword.Burst, "không có hệ: h / 2 như k72, không theo mã");
        }

        [Test]
        public void Casting_plays_the_fire_lightning_or_ice_sound_by_code_group()
        {
            Assert.AreEqual("skill_cast_fire", SkillScript.CastSound(1000));
            Assert.AreEqual("skill_cast_fire", SkillScript.CastSound(1008));
            Assert.AreEqual("skill_cast_lightning", SkillScript.CastSound(2005));
            Assert.AreEqual("skill_cast_ice", SkillScript.CastSound(4004));
            Assert.IsNull(SkillScript.CastSound(3000), "sqfp.c 0xc7bdf4: mã khác → null");
            Assert.IsNull(SkillScript.CastSound(999));
            foreach (string key in SkillScriptSpec.CastSounds)
                Assert.IsTrue(System.IO.File.Exists(System.IO.Path.Combine(UnityEngine.Application.dataPath, "GameAssets/audio/sfx/sfx_" + key + "_01.wav")), key);
        }

        [Test]
        public void Buffs_go_on_the_caster_and_debuffs_on_the_target()
        {
            SkillIcon up = Plan(1002, 0, None, None).Icons.Single();
            Assert.AreEqual((0, 1, true), (up.Side, up.Type, up.Up));
            Assert.AreEqual(0, Plan(2001, 1, None, None).Icons.Single().Type);
            Assert.AreEqual(2, Plan(2002, 1, None, None).Icons.Single().Type);
            SkillIcon down = Plan(4002, 0, None, None).Icons.Single();
            Assert.AreEqual((1, false), (down.Side, down.Up));
        }

        [Test]
        public void Swords_burst_on_the_target_and_slash_at_the_casters_feet()
        {
            SkillPlan p = Plan(2005, 1, None, None);
            Assert.AreEqual((1, 1, 180, 260, 900, 310), (p.Sword.Side, p.Sword.Burst, p.Sword.X, p.Sword.Y, p.Sword.SlashX, p.Sword.SlashY));
            Assert.AreEqual((0, 34, 24, 10), (p.Hits[0].Side, p.Hits[0].Count, p.Hits[0].Ticks, p.Hits[0].Delay));
            Assert.AreEqual(0, Plan(1003, 0, None, None).Sword.Burst);
        }

        [Test]
        public void Body_coordinates_shrink_around_the_feet()
        {
            SkillStage s = Stage(0.5f);
            Assert.AreEqual(SkillStage.Round(180 + (100 - 180) * 0.5f), s.ScaledX(0, 100));
            Assert.AreEqual(SkillStage.Round(320 + (200 - 320) * 0.5f), s.ScaledY(0, 200));
        }

        [Test]
        public void Buff_icons_appear_after_8_ticks_bob_on_a_29_tick_cycle_and_never_stack()
        {
            var row = new BuffRow();
            Assert.IsTrue(row.Add(1, true));
            Assert.IsFalse(row.Add(1, true));
            Assert.IsTrue(row.Add(1, false));
            Assert.AreEqual(SkillFxSpec.Icons.Down, row.Icons[1].Action);
            for (int i = 0; i < 8; i++) row.Step();
            Assert.IsTrue(row.Icons[0].Visible);
            int start = row.Icons[0].Bob;
            for (int i = 0; i < 29; i++) row.Step();
            Assert.AreEqual(start, row.Icons[0].Bob);
            Assert.AreEqual((150 + (60 - 34) / 2 + 30 - 20 + 15, 200 - 15 + 1), BuffRow.Place(0, 1, 2, 150, 200, 60, 3));
            Assert.AreEqual((150 + (60 - 17) / 2 + 20 - 30, 185), BuffRow.Place(1, 0, 1, 150, 200, 60, 0));
            Assert.IsTrue(row.Remove(1, true));
        }

        [Test]
        public void Orbs_gather_for_five_ticks_then_fly_and_pop()
        {
            var swarm = new OrbSwarm(new[] { 0, 100 }, new[] { 0, 0 }, 500, 300, tick => tick >= 4);
            swarm.Step(n => 0, () => 0);
            Assert.AreEqual(1, swarm.Stage);
            for (int i = 0; i < 5; i++) swarm.Step(n => 0, () => 0);
            Assert.AreEqual(2, swarm.Stage);
            int ticks = 0;
            while (swarm.Running && ticks++ < 200) swarm.Step(n => 0, () => 0);
            Assert.IsFalse(swarm.Running);
            Assert.Less(ticks, 20);
        }

        public class CastWaits
        {
            static SkillStage Stage()
            {
                var s = new SkillStage { BoardX = 342, BoardY = 93, Zoom = 1, ScreenWidth = 1068 };
                s.Boxes[0] = new SkillBox(232, 339, 84, 81, 1, 1);
                s.Boxes[1] = new SkillBox(759, 339, 84, 81, 1, 2);
                return s;
            }

            static int A74(int code, IReadOnlyList<int> targets, IReadOnlyList<int> cells, params int[] rolls)
            {
                var queue = new Queue<int>(rolls);
                return SkillScript.Plan(code, 0, Stage(), targets, cells, n => queue.Count > 0 ? queue.Dequeue() : 0).Wait;
            }

            static readonly int[] None = new int[0];

            static readonly int[] Two = { 5, 37 }, Three = { 9, 36, 50 }, One = { 29 }, Six = { 12, 61, 24, 8, 57, 39 };

            [Test]
            public void A74_returns_the_emulated_value_for_every_fixed_code()
            {
                var table = new Dictionary<int, int>
                {
                    { 1002, 7 }, { 2001, 7 }, { 2002, 7 }, { 1004, 7 }, { 1005, 7 }, { 1008, 7 }, { 2004, 7 }, { 4005, 7 },
                    { 1003, 37 }, { 2005, 37 }, { 4004, 37 }, { 2003, 11 }, { 4001, 11 }, { 4002, 12 }, { 4003, 10 }, { 2006, 2 }, { 2008, -3 },
                };
                foreach (KeyValuePair<int, int> kv in table)
                    Assert.AreEqual(kv.Value, A74(kv.Key, Three, Six, 3, 8, 1, 12, 5, 9), "a74 của " + kv.Key);
            }

            [Test]
            public void A74_of_the_delay_skills_is_the_largest_delay_with_its_floor_minus_three()
            {
                Assert.AreEqual(15, A74(1000, Two, None, 8, 1), "1000: max(15, 18, 11) − 3");
                Assert.AreEqual(12, A74(1000, Two, None, 0, 0), "1000: sàn 15");
                Assert.AreEqual(15, A74(4000, Two, None, 8, 1));
                Assert.AreEqual(19, A74(4008, Three, None, 8, 1, 12), "4008 như 1000/4000 (giả lập: 22 − 3)");
                Assert.AreEqual(12, A74(4008, Three, None, 0, 0, 0));
                Assert.AreEqual(27, A74(1001, None, Six), "1001: 10 + 4(n − 1) − 3, n = 6");
                Assert.AreEqual(7, A74(1006, One, None, 3), "1006: max(10, 4 + 3) − 3");
                Assert.AreEqual(13, A74(1007, Two, None, 3, 6), "1007: max(10, 13, 16) − 3");
                Assert.AreEqual(10, A74(4006, One, None, 3), "4006: max(10, 13) − 3");
                Assert.AreEqual(7, A74(4006, One, None, 0));
                Assert.AreEqual(15, A74(4007, Two, None, 3, 8), "4007: M − 3, M = 18");
                Assert.AreEqual(7, A74(4007, Two, None, 0, 0));
                Assert.AreEqual(20, A74(2007, Three, None, 3, 8, 1), "2007: M − 3, M = 23 (bước 2i không tính)");
                Assert.AreEqual(12, A74(2007, Three, None, 0, 0, 0));
                Assert.AreEqual(32, A74(2000, None, Six), "2000: gốc 5n + 12 với n = 6 ô + đích = 47; remake n tối đa 4 (chủ game 11/12) → 32");
                Assert.AreEqual(27, A74(2000, None, new[] { 0, 9 }), "2000 ≤ 4 điểm như gốc: n = 2 ô + đích, 5·3 + 12 = 27");
            }

            [Test]
            public void Skill_wait_is_paced_from_steps_with_the_phoenix_floor()
            {
                Assert.AreEqual((0, -3, 1, 2, 2, 7, 17), (StepPacer.Ticks(0), StepPacer.Ticks(-3), StepPacer.Ticks(1), StepPacer.Ticks(2), StepPacer.Ticks(3),
                    StepPacer.Ticks(10), StepPacer.Ticks(25)));
                Assert.AreEqual(18, BattlePacing.CastWait(1008, 7), "1008: max(7, 16) + 10 = 26 → 18");
                Assert.AreEqual(12, BattlePacing.CastWait(1002, 7), "7 + 10 = 17 → 12");
                Assert.AreEqual(7, BattlePacing.CastWait(2008, -3), "max(−3, 0) + 10 = 10 → 7");
                Assert.AreEqual(32, BattlePacing.CastWait(1003, 37), "37 + 10 = 47 → 32");
                Assert.AreEqual(17, BattlePacing.CastWait(1000, 15));
            }
        }
    }
}
