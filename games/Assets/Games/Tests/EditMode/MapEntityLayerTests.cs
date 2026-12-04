using System.Linq;
using Games.Core.World;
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
    }
}
