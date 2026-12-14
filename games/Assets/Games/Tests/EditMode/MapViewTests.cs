using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class MapViewTests
    {
        [Test]
        public void Map_anchor_puts_the_frame_71_above_the_feet_and_shifts_on_ladders()
        {
            Assert.AreEqual(new Vector2(89, 142), MapViewSpec.Anchor.Left, "fix789c hero_y.out: sqjl.a cộng sqjp.a(7) = 10 vì x() = 10, khung ở chân − 71");
            Assert.AreEqual(new Vector2(97, 142), MapViewSpec.Anchor.Right);
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var rig = new CharacterRig((RectTransform)go.transform, null, 1);
                MapView.AnchorRig(rig, (int)MoveState.Stand);
                rig.FacingRight = false;
                Assert.AreEqual((-2.5f, 71f), (rig.FrameCenterX, rig.FrameTopAbove));
                rig.FacingRight = true;
                Assert.AreEqual((6.5f, 71f), (rig.FrameCenterX, rig.FrameTopAbove));
                foreach (MoveState s in new[] { MoveState.Ladder, MoveState.LeaveLadder, MoveState.GrabLadder })
                {
                    MapView.AnchorRig(rig, (int)s);
                    rig.FacingRight = false;
                    Assert.AreEqual(0.5f, rig.FrameCenterX, "sqlp.u() am = −2 ở trạng thái 2/3/8 (am.out)");
                    rig.FacingRight = true;
                    Assert.AreEqual(0.5f, rig.FrameCenterX);
                    Assert.AreEqual(71f, rig.FrameTopAbove);
                }
                Assert.AreEqual(rig.FrameTopAbove, ChatBubbleView.AnchorAbove(rig));
            }
            finally { Object.DestroyImmediate(go); }
        }

        // docs/app/character-sprites.md#hình-leo-thang-dời-vào-giữa
        [TestCase(MoveState.GrabLadder, false, -36f)]
        [TestCase(MoveState.Ladder, false, -36f)]
        [TestCase(MoveState.LeaveLadder, false, -29f)]
        [TestCase(MoveState.Stand, false, -32f)]
        [TestCase(MoveState.GrabLadder, true, -21f)]
        [TestCase(MoveState.Ladder, true, -21f)]
        [TestCase(MoveState.LeaveLadder, true, -14f)]
        [TestCase(MoveState.Stand, true, -23f)]
        public void Climbing_frame_is_drawn_where_the_original_draws_it(MoveState state, bool right, float fromHitboxLeft)
        {
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var rig = new CharacterRig((RectTransform)go.transform, null, 1) { FacingRight = !right };
                MapView.AnchorRig(rig, (int)(state == MoveState.Stand ? MoveState.Ladder : MoveState.Stand));
                rig.FacingRight = right;
                MapView.AnchorRig(rig, (int)state);
                var canvas = (RectTransform)rig.Root.Find("Canvas");
                float x = canvas.anchoredPosition.x, left = right ? -x - SpriteSpec.CanvasWidth : x;
                Assert.AreEqual(fromHitboxLeft, left / CharacterRigSpec.SheetScale + PhysicsSpec.Width / 2f, 0.001f, "mép trái khung so với m.a");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Opening_a_map_does_not_step_its_mobs_and_npcs_ahead()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var layer = new MapEntityLayer((RectTransform)go.transform, null, map, 1);
                Assert.AreEqual(0, layer.Ticks);
                layer.Update(123456);
                Assert.AreEqual(0, layer.Ticks, "tick đầu chỉ ghi mốc, không đuổi theo từ 0");
                layer.Update(123457);
                Assert.AreEqual(1, layer.Ticks);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Ambient_particles_only_on_maps_with_a_spec_between_the_near_backdrop_and_the_world()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            foreach (int id in new[] { 1, 17, 30, 31 })
            {
                MapData map = MapPacket.Read(offline.bytes);
                map.id = id;
                var go = new GameObject("Viewport", typeof(RectTransform));
                try
                {
                    var rt = (RectTransform)go.transform;
                    rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                    var view = new MapView(rt, map, null, null);
                    view.Layout();
                    Transform ambient = rt.Find("Ambient");
                    if (AmbientSpec.For(id) == null)
                    {
                        Assert.IsNull(ambient, $"bản đồ {id} không có hạt bay");
                        continue;
                    }
                    Assert.IsNotNull(ambient, $"bản đồ {id} có hạt bay");
                    Assert.Greater(ambient.GetSiblingIndex(), rt.Find("Near").GetSiblingIndex(), "hạt trước nền gần");
                    Assert.Less(ambient.GetSiblingIndex(), rt.Find("World").GetSiblingIndex(), "hạt sau đất, quái, nhân vật");
                }
                finally { Object.DestroyImmediate(go); }
            }
            Assert.IsNull(AmbientSpec.For(1));
            Assert.IsNotNull(AmbientSpec.For(30));
            Assert.IsNotNull(AmbientSpec.For(31));
        }

        [Test]
        public void Ambient_particles_depend_only_on_time_and_camera_and_stay_inside_the_wrapped_view()
        {
            var view = new Vector2(1068, 500);
            foreach (int id in new[] { 30, 31 })
            {
                IReadOnlyList<AmbientSpec.Group> groups = AmbientSpec.For(id);
                for (int g = 0; g < groups.Count; g++)
                {
                    int n = AmbientLayer.Count(groups[g], view);
                    Assert.That(n, Is.InRange(1, AmbientSpec.MaxPerGroup));
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 a = AmbientLayer.Position(groups[g], g, i, view, new Vector2(1200, 300), 1234.5);
                        Assert.AreEqual(a, AmbientLayer.Position(groups[g], g, i, view, new Vector2(1200, 300), 1234.5));
                        Assert.That(a.x, Is.InRange(-AmbientSpec.Margin, view.x + AmbientSpec.Margin));
                        Assert.That(a.y, Is.InRange(-AmbientSpec.Margin, view.y + AmbientSpec.Margin));
                    }
                }
            }
        }

        static T WithView<T>(System.Func<MapView, T> body)
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                return body(new MapView(rt, map, null, null));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Within_a_tick_mobs_move_after_saving_old_positions_then_the_hero_then_the_hit_test()
        {
            WithView(view =>
            {
                PlatformBody b = view.Body;
                Assume.That(b != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                int guard = 0;
                float start = b.X;
                while (b.X == start && guard++ < 6) b.Step(1, false);
                Assume.That(b.X != start, "tick bắt đầu chạy / quay không đi (fix789c): bước tới khi đang đi");
                MobWalker w = view.Entities.Mobs[0].Walker;
                w.Speed = 6;
                w.SpeedScale = 1;
                var order = new List<string>();
                float heroAtMobs = float.NaN;
                System.Action before = b.BeforeStep, after = b.AfterStep;
                b.BeforeStep = () => { order.Add("save"); before(); order.Add("mobs"); heroAtMobs = b.X; };
                b.AfterStep = () => { order.Add("hit"); Assert.AreEqual(w.PrevX + w.HitShift, MapAttack.MobBox(w).left, "hộp quái của tick này = A cũ + 9"); after(); };
                float x0 = b.X;
                int a0 = w.X;
                b.Step(1, false);
                CollectionAssert.AreEqual(new[] { "save", "mobs", "hit" }, order);
                Assert.AreEqual(x0, heroAtMobs, "quái đi trước vật lý nhân vật");
                Assert.AreNotEqual(x0, b.X);
                Assert.AreEqual(a0, w.PrevX);
                return 0;
            });
        }

        [Test]
        public void A_mob_whose_box_reaches_the_attack_box_only_after_its_step_is_hit_one_tick_later()
        {
            WithView(view =>
            {
                PlatformBody b = view.Body;
                Assume.That(b != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                int guard = 0;
                while (b.State != MoveState.Stand && guard++ < 50) b.Step(0, false);
                b.FacingRight = true;
                (float left, float top, float width, float height) box = MapAttack.Box(b.X, b.Y, true);
                MobWalker w = view.Entities.Mobs[0].Walker;
                for (int i = 1; i < view.Entities.Mobs.Count; i++) view.Entities.Mobs[i].Walker.Speed = 0;
                w.SpeedScale = 1;
                w.Speed = 6;
                w.Dir = MobSpec.Walker.DirLeft;
                w.Y = (int)(box.top + box.height) - w.Height;
                w.X = (int)(box.left + box.width) - w.HitShift + 3;
                int fought = -1;
                view.FightStarted += i => fought = i;
                Assert.IsTrue(view.Attack());
                b.Step(0, false);
                Assert.AreEqual(-1, fought, "tick này thử bằng A cũ: hộp quái còn ở ngoài");
                b.Step(0, false);
                Assert.AreEqual(0, fought, "tick sau: A cũ đã vào hộp");
                return 0;
            });
        }

        [Test]
        public void Focus_mark_bottom_is_B_plus_J_minus_15()
        {
            (float x, float bottom) = MapView.FocusBottom(1000, 400, 82);
            Assert.AreEqual(1041f, x);
            Assert.AreEqual(400 + MobSpec.Label.LabelOffset - 15f, bottom);
            Assert.AreEqual(-8, MobSpec.Label.LabelOffset, "J = K − (3 + O/2) = −8");
        }

        [Test]
        public void Map_hit_test_runs_on_the_next_tick_not_on_the_press()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, map, null, null);
                Assume.That(view.Body != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                PlatformBody b = view.Body;
                int guard = 0;
                while (b.State != MoveState.Stand && guard++ < 50) b.Step(0, false);
                b.FacingRight = true;
                (float left, float top, float width, float height) box = MapAttack.Box(b.X, b.Y, true);
                MobWalker w = view.Entities.Mobs[0].Walker;
                w.Speed = 0;
                w.Dir = MobSpec.Walker.DirRight;
                w.X = (int)box.left - w.HitShift + 2;
                w.Y = (int)(box.top + box.height) - w.Height;
                int fought = -1;
                view.FightStarted += i => fought = i;
                Assert.IsTrue(view.Attack());
                Assert.AreEqual((-1, -1), (fought, view.Fighting), "bấm chém: chưa thử trúng");
                b.Step(0, false);
                Assert.AreEqual(0, fought, "tick sau: sqir.e_ thử hộp đánh");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Tile_uv_inset_is_a_quarter_pixel()
        {
            Assert.AreEqual(0.25f, MapViewSpec.TileUvInset, "sqz.a: (edge + 0.25)/size 0x2611068, (edge + size − 0.25)/size 0x2611108");
        }
    }
}
