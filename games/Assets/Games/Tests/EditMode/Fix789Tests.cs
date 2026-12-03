using System;
using System.Linq;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using S = Games.Core.Specs.BattleResultSpec;

namespace Games.Tests
{
    public class Fix789Tests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        [Test]
        public void Gate_box_is_the_place_record_and_overlap_is_strict_like_sqno_b()
        {
            var p = new MapPlace { type = MapPlace.Portal, id = 1013, name = "Lạc Cốc", x = 1183, y = 704 };
            Assert.AreEqual((1727, 984, 48, 48), PortalPlacement.Record(p), "bản ghi 32 × 32: d = ceil(3x/2) − f/2 (Frida 1167 → 1727), f = g = 48");
            Assert.AreEqual((NpcPlacement.RecordLeft(p.x), NpcPlacement.RecordTop(p.y)), (PortalPlacement.Record(p).left, PortalPlacement.Record(p).top));
            // MT1 (03/12, Frida game 1.2.0 + s2c/11 cùng phiên): biển "Bản đồ" M1 x 0, y 656, w 64, h 32 → (−48, 960, 96, 48); chân = (16, 688).
            var map = new MapPlace { type = MapPlace.Portal, id = 0, name = "Bản đồ", x = 16, y = 688, w = 64, h = 32 };
            Assert.AreEqual((-48, 960, 96, 48), PortalPlacement.Record(map), "bản ghi rộng 64: d = ceil(1,5·x) − f/2, không lệch theo w");
            var gate = new MapPlace { type = MapPlace.Portal, id = 1010, name = "Cổ Phong", x = 34 + 16, y = 336 + 32 };
            Assert.AreEqual((27, 480, 48, 48), PortalPlacement.Record(gate), "Frida MT1: Cổ Phong x 34, y 336 → d 27, e 480");
            var r = (left: 125, top: 200, width: 48, height: 48);
            Assert.IsFalse(PortalPlacement.Touches(r, 100, 200), "nob.py: m (100,200,25,48) vs (125,200,48,48) → 0");
            Assert.IsTrue(PortalPlacement.Touches((124, 200, 48, 48), 100, 200));
            Assert.IsFalse(PortalPlacement.Touches((52, 200, 48, 48), 100, 200));
            Assert.IsTrue(PortalPlacement.Touches((53, 200, 48, 48), 100, 200));
            Assert.IsFalse(PortalPlacement.Touches((100, 248, 48, 48), 100, 200));
            Assert.IsTrue(PortalPlacement.Touches((100, 247, 48, 48), 100, 200));
            Assert.IsFalse(PortalPlacement.Touches((100, 152, 48, 48), 100, 200));
            Assert.IsTrue(PortalPlacement.Touches((100, 153, 48, 48), 100, 200));
        }

        [Test]
        public void Gates_have_no_tap_trigger_and_carry_the_record_box()
        {
            Assert.IsNull(typeof(MapEntityLayer).GetEvent("GateTapped", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance));
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            map.places.Clear();
            map.places.Add(new MapPlace { type = MapPlace.Portal, id = 1010, name = "CongC", x = 50, y = 368 });
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var layer = new MapEntityLayer((RectTransform)go.transform, null, map, 1);
                MapEntityLayer.GateView g = layer.Gates.Single();
                Assert.AreEqual(PortalPlacement.Record(g.Place), g.Record);
                Assert.IsEmpty(go.GetComponentsInChildren<Button>(true), "không còn nút chạm biển");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [TestCase("M12", 2047, 79, 507)]
        [TestCase("M12", 2074, 67, 480)]
        [TestCase("M12", 2089, 67, 465)]
        [TestCase("M12", 3295, 55, 415)]
        [TestCase("M12", 3313, 67, 433)]
        [TestCase("M12", 3337, 67, 457)]
        [TestCase("M1", 2767, 7, 219)]
        [TestCase("M1", 2803, 7, 192)]
        [TestCase("M1", 4207, 31, 288)]
        [TestCase("M1", 4243, 31, 307)]
        [TestCase("M7", 200, 115, 624)]
        public void Chest_rests_on_slopes_on_the_native_tick(string code, int a, int tick, int bottom)
        {
            MapLayout map = Map(code);
            var d = new GroundDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 600, X = a, Y = 200 }, 0, 1);
            int rest = -1;
            for (int t = 1; t < 400 && rest < 0; t++)
            {
                d.Tick(map, 0);
                if (d.Phase == DropSpec.PhaseRest) rest = t;
            }
            Assert.AreEqual((tick, bottom), (rest, d.B + d.D), "droptick.py / dropslope.py (sqhg.a3 0xdb3b9c)");
        }

        [Test]
        public void Chest_and_marks_use_the_tier_2_drawn_sizes()
        {
            Assert.AreEqual((38, 27), (DropSpec.Width, DropSpec.Height), "itemchest 76 × 55 / 2 (sqj.e2 0x1e060dc)");
            Assert.AreEqual(new Vector2(32, 23), AttackViewSpec.FocusSize, "iconfocus 65 × 47 / 2");
            Assert.AreEqual((21, 29), (MapEntitySpec.Npc.QuestWidth, MapEntitySpec.Npc.QuestHeight), "quest 43 × 59 / 2");
            Assert.AreEqual((35, 38), (MapEntitySpec.Npc.SelectHitWidth, MapEntitySpec.Npc.SelectHitHeight), "i-npc-action-normal 70 × 76 / 2");
            Assert.AreEqual(100 - 39, NpcPlacement.BubbleBottom(100, true, MapEntitySpec.Npc.QuestHeight), "B − 10 − sqj.d(quest)");
        }

        [Test]
        public void Chat_bubble_sits_on_the_frame_top_without_name_rows()
        {
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var rig = new CharacterRig((RectTransform)go.transform, null, 1);
                Assert.AreEqual(rig.FrameTopAbove, ChatBubbleView.AnchorAbove(rig), "sqlp.a_(sql,II) 0x1237ff4: bóng ở (x + C/2, y) như thân");
                Assert.AreEqual(PhysicsSpec.Height, ChatBubbleView.AnchorAbove(null));
            }
            finally { Object.DestroyImmediate(go); }
        }

        static BattleReward Reward(int exp, int money, long beforeExp, long points, long pointsMax) => new BattleReward
        {
            Won = true, Exp = exp, Money = money,
            From = new[] { 150, 300, 500, 750 }, To = new[] { 300, 500, 750, 1050 },
            Before = new ResultStats { Level = 3, Exp = beforeExp, Points = points },
            Now = new ResultStats { Level = 6, Hp = 130, HpMax = 150, PointsMax = pointsMax },
        };

        [Test]
        public void Level_sparkles_and_sound_start_only_on_the_first_crossing()
        {
            var m = new ResultDialogModel(Reward(700, 0, 296, 0, 0), ResultLayout.At(1068, 500), S.TitleLine);
            var heard = new System.Collections.Generic.List<string>();
            m.Sound = heard.Add;
            ResultSparkle exp = null;
            for (int i = 0; i < 60; i++)
            {
                m.Step();
                if (exp == null && m.ExpSpark != null) exp = m.ExpSpark;
                if (exp != null) Assert.AreSame(exp, m.ExpSpark, "a6chk.py: ah có rồi thì không dựng lại");
            }
            Assert.AreEqual(3, m.LevelUps, "vượt 3 mốc");
            CollectionAssert.AreEqual(new[] { "ui_level_up" }, heard, "sqkc.b() một lần (kcb.py)");
        }

        [Test]
        public void Points_sparkle_starts_on_the_first_wrap_only()
        {
            var m = new ResultDialogModel(Reward(0, 250, 176, 40, 100), ResultLayout.At(1068, 500), S.TitleLine);
            ResultSparkle first = null;
            for (int i = 0; i < 80; i++)
            {
                m.Step();
                first ??= m.PointsSpark;
                if (first != null) Assert.AreSame(first, m.PointsSpark, "b7chk.py: ag có rồi thì không dựng lại");
            }
            Assert.Greater(m.Wraps, 1);
            Assert.IsFalse(m.PointsSpark.Visible, "chạy 32 tick rồi dừng, các lần quấn sau không bắt đầu lại");
            Assert.AreEqual(90L, m.PointsValue, "vẫn chia dư");
        }

        [Test]
        public void Hp_bar_width_wraps_in_32_bits_like_sqdn_b()
        {
            Assert.AreEqual(175, ResultBars.Width32(130, 150));
            Assert.AreEqual(unchecked(202 * 20_000_000) / 30_000_000, ResultBars.Width32(20_000_000, 30_000_000), "mul w 0xa82d84 rồi sdiv 0xa830a8");
            Assert.AreEqual(0, ResultBars.Width32(5, 0));
        }

        [Test]
        public void Rule_segments_are_one_screen_pixel_thick()
        {
            Assert.AreEqual((17f, 0f, 100f, 0.5f), ResultRule.Rect(new[] { 0, 117, 0, 17, 0 }, 0.5f), "line(FFFF) 0x257e538, không glLineWidth");
            Assert.AreEqual((117f, -4f, 0.5f, 4f), ResultRule.Rect(new[] { 0, 117, 0, 117, -4 }, 0.5f));
        }

        [Test]
        public void Points_below_1000_print_plain_even_when_negative()
        {
            Assert.AreEqual("999", HudWindows.Dots(999));
            Assert.AreEqual("-5", HudWindows.Dots(-5));
            Assert.AreEqual("-1000", HudWindows.Dots(-1000), "t_dots.py: sqaa.a(J) 0x2618420");
            Assert.AreEqual("1.000", HudWindows.Dots(1000));
        }

        [Test]
        public void Skill_focus_crops_12_of_28()
        {
            Assert.AreEqual(12f, HudSkillTabSpec.FocusSrc, "t_bv2.py: 24 × 24 px của tệp 56 px");
        }

        [Test]
        public void Waiting_spinner_walks_nine_slots_every_0_04_s_with_a_four_star_trail()
        {
            var s = new WaitSpinner();
            for (int i = 0; i < 3; i++) s.Advance(0.01f);
            Assert.AreEqual(0, s.Index);
            s.Advance(0.01f);
            Assert.AreEqual(1, s.Index, "sqdf.a(delta, 0.04): đủ 0,04 thì bước (sqdf.py)");
            s.Advance(0.1f);
            Assert.AreEqual(2, s.Index, "một lần mỗi lượt; còn ≥ 0,04 sau khi trừ thì về 0");
            var fresh = new WaitSpinner();
            Assert.AreEqual((-13, 7, 0), fresh.Piece(0), "a13full.out: d 0 → (5, 25) trong ô 45");
            Assert.AreEqual((-15, -3, 0), fresh.Piece(1));
            Assert.AreEqual((-10, -12, 1), fresh.Piece(2));
            Assert.AreEqual((0, -15, 2), fresh.Piece(3));
            for (int i = 0; i < 8; i++) fresh.Advance(0.04f);
            Assert.AreEqual(8, fresh.Index);
            Assert.AreEqual((-6, 14, 0), fresh.Piece(0));
            Assert.AreEqual((-13, 7, 0), fresh.Piece(1), "vòng 9 ô");
            fresh.Advance(0.04f);
            Assert.AreEqual(0, fresh.Index);
        }

        [Test]
        public void Waiting_box_draws_four_9212_stars()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                HudWindows.SkillWait w = HudWindows.SkillWait.Open(root.transform, () => "", r => { });
                Assume.That(Bu.Art != null && Bu.Art.Fx(WaitSpinnerSpec.Sheet) != null);
                Transform spinner = root.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Spinner");
                Assert.AreEqual(4, spinner.Cast<Transform>().Count(t => t.name.StartsWith("Star ")));
                Assert.AreEqual(0, w.Spinner.Index);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
