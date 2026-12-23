using System.Collections.Generic;
using System.Linq;
using Games.Core.Map;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class MapEntityLayerTests
    {
        [Test]
        public void Online_name_colour_follows_the_server_boss_flag()
        {
            int red = Games.Core.Map.MobSpec.NameColor.RedKind, gold = Games.Core.Map.MobSpec.NameColor.GoldKind;
            // Server mới: boss đỏ dù MapEntities.json không có tên đó (Hổ Tinh, Hàn Băng Long…); không phải boss thì bỏ đỏ, giữ vàng.
            Assert.AreEqual(red, MapEntityLayer.KindOnline(true, 0));
            Assert.AreEqual(0, MapEntityLayer.KindOnline(false, red));
            Assert.AreEqual(gold, MapEntityLayer.KindOnline(false, gold));
            // Server cũ (không gửi MobBosses): như trước, theo dữ liệu sẵn có.
            Assert.AreEqual(red, MapEntityLayer.KindOnline(null, red));
            Assert.AreEqual(gold, MapEntityLayer.KindOnline(null, gold));
            Assert.AreEqual(0, MapEntityLayer.KindOnline(null, 0));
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
        public void Quest_mark_blinks_20_on_20_off_and_lifts_the_select_icon()
        {
            WithView(view =>
            {
                MapEntityLayer e = view.Entities;
                Assume.That(e != null && e.Npcs.Count > 0);
                MapEntityLayer.NpcView n = e.Npcs[0];
                e.QuestTarget = n.Place.id;
                for (int i = 1; i <= 19; i++) e.Tick();
                Assert.IsFalse(n.QuestShown, "o = false lúc dựng: 20 tick đầu tắt");
                Assert.AreEqual(n.Top - 15, n.BubbleBottom);
                e.Tick();
                Assert.IsTrue(n.QuestShown);
                Assert.AreEqual(n.Top - 39, n.BubbleBottom, "B − (cao quest bậc 2 = 29 + 10)");
                for (int i = 0; i < 19; i++) e.Tick();
                Assert.IsTrue(n.QuestShown);
                e.Tick();
                Assert.IsFalse(n.QuestShown, "tắt 20 tick");
                for (int i = 0; i < 20; i++) e.Tick();
                Assert.IsTrue(n.QuestShown);
                e.QuestTarget = -1;
                Assert.IsFalse(n.QuestShown, "không phải đích nhiệm vụ: không vẽ dù o đúng");
                return 0;
            });
        }

        [Test]
        public void Type_1_places_draw_the_9206_swirl_with_a_gold_name()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            map.id = 15;
            map.places.Clear();
            map.places.Add(new MapPlace { type = MapPlace.Portal, id = 1000, name = "CongA", x = 241, y = 201 });
            map.places.Add(new MapPlace { type = MapPlace.Vortex, id = 77, name = "CongB", x = 433, y = 201 });
            map.places.Add(new MapPlace { type = MapPlace.Portal, id = 1010, name = "CongC", x = 50, y = 368 });
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var layer = new MapEntityLayer((RectTransform)go.transform, null, map, 1);
                Assert.AreEqual(2, layer.Vortices.Count, "loại 1 trong gói hoặc trong danh sách vortices của MapEntities.json");
                MapEntityLayer.VortexView v = layer.Vortices[0];
                Assert.AreEqual(1000u, v.Place.id);
                (int left, int top) = PortalPlacement.Box(241, 201, v.Width * 2, v.Width * 2);
                Assert.AreEqual((left, top), (v.Left, v.Top));
                Assert.AreEqual(41, v.Width, "82 × 82 ÷ 2 (Frida 41 × 41)");
                Assert.AreEqual((NpcPlacement.RecordLeft(241) + (48 - 41) / 2, NpcPlacement.RecordTop(201) + (48 - 41) / 2), (v.Left, v.Top), "A = (jn.f − W)/2 + jn.d");
            }
            finally { Object.DestroyImmediate(go); }
        }

        /// <summary>Bản đồ offline M1 với một vòng xoáy (loại 1) đúng chỗ nhân vật đứng sau khi rơi xuống.</summary>
        static MapData WithVortexUnderHero(out MapPlace vortex, int type = MapPlace.Vortex, uint id = 100015)
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            map.places.Clear();
            var go = new GameObject("Probe", typeof(RectTransform));
            Vector2 feet;
            try
            {
                var probe = new MapView((RectTransform)go.transform, map, null, null, new List<MobInfo>());
                Assume.That(probe.Body, Is.Not.Null);
                for (int i = 0; i < 200 && probe.Body.State != MoveState.Stand; i++) probe.StepHero();
                feet = probe.Feet;
            }
            finally { Object.DestroyImmediate(go); }
            vortex = new MapPlace
            {
                type = type, id = id, name = "Luyện Ngục 1",
                x = Mathf.RoundToInt(feet.x / MapSpec.ClientPerServer), y = Mathf.RoundToInt(feet.y / MapSpec.ClientPerServer),
            };
            map.places.Add(vortex);
            return map;
        }

        [Test]
        public void Standing_in_a_vortex_finds_the_gate_but_arrow_keys_do_not_enter()
        {
            MapData map = WithVortexUnderHero(out MapPlace vortex);
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var view = new MapView((RectTransform)go.transform, map, null, null, new List<MobInfo>());
                for (int i = 0; i < 200 && view.Body.State != MoveState.Stand; i++) view.StepHero();
                view.StepHero();
                Assert.IsInstanceOf<MapEntityLayer.VortexView>(view.GateNear, "sqir.N là cả sqii, không chỉ biển sqfu");
                Assert.AreEqual(PortalPlacement.Record(vortex), view.GateNear.Record);
                MapPlace entered = null;
                view.GateEntered += p => entered = p;
                Assert.IsFalse(view.GateKey(AttackSpec.Key.Right), "loại 1 không vào bằng phím");
                Assert.IsFalse(view.GateKey(AttackSpec.Key.Left));
                Assert.IsNull(entered);
                Assert.IsTrue(view.EnterGate(), "nút Vào");
                Assert.AreSame(vortex, entered);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void A_listed_vortex_sent_as_a_sign_still_does_not_enter_by_arrow_keys()
        {
            MapData map = WithVortexUnderHero(out MapPlace vortex, MapPlace.Portal, 1000);
            map.id = 15;
            var go = new GameObject("World", typeof(RectTransform));
            try
            {
                var view = new MapView((RectTransform)go.transform, map, null, null, new List<MobInfo>());
                for (int i = 0; i < 200 && view.Body.State != MoveState.Stand; i++) view.StepHero();
                view.StepHero();
                Assume.That(view.GateNear, Is.InstanceOf<MapEntityLayer.VortexView>(), "1000 nằm trong vortices của M15 (MapEntities.json)");
                Assert.AreEqual(MapPlace.Vortex, view.GateNear.Type, "hình vòng xoáy là loại 1 (sqii.a())");
                MapPlace entered = null;
                view.GateEntered += p => entered = p;
                Assert.IsFalse(view.GateKey(AttackSpec.Key.Right));
                Assert.IsFalse(view.GateKey(AttackSpec.Key.Left));
                Assert.IsNull(entered);
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void The_hud_shows_Vao_while_standing_at_a_gate()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var action = new HudActionButton(host.transform);
                var gate = new GateCommand(action);
                int pressed = 0;
                System.Action press = () => pressed++;

                gate.Update(atGate: false, waiting: false, taken: false, press);
                Assert.IsFalse(action.Shown, "không đứng ở cổng: không có lệnh");
                gate.Update(atGate: true, waiting: false, taken: false, press);
                Assert.AreEqual((true, MapEntitySpec.Portal.EnterLabel), (action.Shown, action.Label), "lệnh 101 của sqir khi có N");
                action.Press(true);
                action.Release(true);
                Assert.AreEqual(1, pressed, "bấm Vào thì qua cổng");

                gate.Update(atGate: true, waiting: true, taken: false, press);
                Assert.IsFalse(action.Shown, "hộp chờ mở (aa = 1): nút ẩn (video MT1)");
                gate.Update(atGate: true, waiting: false, taken: false, press);
                Assert.IsTrue(action.Shown, "bị từ chối hay hết giờ: z() trả lệnh của cổng");

                action.Set("Đóng", () => { });
                gate.Update(atGate: true, waiting: false, taken: true, press);
                Assert.AreEqual((true, "Đóng"), (action.Shown, action.Label), "hộp kết quả trận giữ nút");
                action.Clear();
                gate.Update(atGate: true, waiting: false, taken: false, press);
                Assert.AreEqual((true, MapEntitySpec.Portal.EnterLabel), (action.Shown, action.Label), "đóng hộp mà còn ở cổng: Vào lại");

                gate.Update(atGate: false, waiting: false, taken: false, press);
                Assert.IsFalse(action.Shown, "rời cổng thì trả nút");
            }
            finally { Object.DestroyImmediate(host); }
        }
    }
}
