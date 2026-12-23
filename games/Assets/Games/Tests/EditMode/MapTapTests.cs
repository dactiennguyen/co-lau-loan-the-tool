using System.Collections.Generic;
using System.Reflection;
using Games.Core.Map;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Games.Tests
{
    // docs/app/player-menu-ui.md#chạm-bản-đồ: chạm/click ở đâu trên bản đồ cũng tới người chơi, NPC, đồ rơi, quái.
    public class MapTapTests
    {
        static MapData OfflineMap()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            return MapPacket.Read(offline.bytes);
        }

        static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            Assert.Fail("không thấy " + name);
            return null;
        }

        static PointerEventData Click(Vector2 at, Vector2 pressedAt, PointerEventData.InputButton button = PointerEventData.InputButton.Left) =>
            new PointerEventData(null) { position = at, pressPosition = pressedAt, button = button };

        [Test]
        public void The_map_background_takes_a_click_anywhere_and_reports_the_stage_point()
        {
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, OfflineMap(), null, null, new List<MobInfo>());
                var taps = new List<Vector2>();
                view.Tapped += taps.Add;
                Transform clear = Find(rt, "Clear");
                Assert.IsTrue(clear.GetComponent<Image>().raycastTarget, "nền bản đồ nhận chạm (trước chỉ vùng joystick góc dưới trái)");
                Assert.AreEqual(0, clear.GetSiblingIndex(), "nền nằm dưới cùng: NPC, đồ rơi ở trên nhận trước");

                Vector2 topRight = rt.TransformPoint(new Vector2(rt.rect.xMax - 10 * HudStageSpec.Scale, rt.rect.yMax - 20 * HudStageSpec.Scale));
                ExecuteEvents.Execute(clear.gameObject, Click(topRight, topRight), ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, taps.Count, "click góc trên phải (ngoài vùng joystick) cũng tới bản đồ");
                Assert.AreEqual(1058, taps[0].x, 0.01f);
                Assert.AreEqual(20, taps[0].y, 0.01f, "toạ độ stage, y xuống");

                ExecuteEvents.Execute(clear.gameObject, Click(topRight, topRight - new Vector2(200, 0)), ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, taps.Count, "kéo rồi nhả: không phải chạm");
                ExecuteEvents.Execute(clear.gameObject, Click(topRight, topRight, PointerEventData.InputButton.Right), ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, taps.Count, "chuột phải không chọn");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        /// <summary>Raycaster của test: chạy batch -nographics canvas không vẽ nên GraphicRaycaster bỏ hết (depth -1).
        /// Lấy mọi Graphic nhận chạm chứa điểm, trên cùng trước theo thứ tự vẽ của một canvas (duyệt cây, con sau vẽ sau).</summary>
        sealed class DrawOrderRaycaster : BaseRaycaster
        {
            public override Camera eventCamera => null;

            public override void Raycast(PointerEventData e, List<RaycastResult> results)
            {
                Graphic[] all = GetComponentsInChildren<Graphic>();
                for (int i = all.Length - 1; i >= 0; i--)
                {
                    Graphic g = all[i];
                    if (!g.raycastTarget || !g.isActiveAndEnabled) continue;
                    if (!RectTransformUtility.RectangleContainsScreenPoint(g.rectTransform, e.position, null)) continue;
                    results.Add(new RaycastResult { gameObject = g.gameObject, module = this, depth = i, index = results.Count, screenPosition = e.position });
                }
            }
        }

        static void Call(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);

        [Test]
        public void A_quick_tap_on_the_joystick_zone_reaches_the_npc_or_the_map_beneath()
        {
            var canvasGo = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
            var esGo = new GameObject("EventSystem", typeof(EventSystem));
            DrawOrderRaycaster raycaster = canvasGo.AddComponent<DrawOrderRaycaster>();
            EventSystem es = esGo.GetComponent<EventSystem>();
            try
            {
                canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                // chế độ Edit không gọi OnEnable: đăng ký EventSystem và raycaster như lúc chạy
                if (EventSystem.current != es) Call(es, "OnEnable");
                Call(raycaster, "OnEnable");
                Assume.That(EventSystem.current, Is.SameAs(es));

                RectTransform viewport = UiKit.Stretch(UiKit.Node("Viewport", canvasGo.transform));
                var view = new MapView(UiKit.Stretch(UiKit.Node("Map", viewport)), OfflineMap(), null, null, new List<MobInfo>());
                var taps = new List<Vector2>();
                view.Tapped += taps.Add;
                view.Tapped += view.TapAt; // như WorldScreen.OnMapTapped
                Image zone = UiKit.Image("Joystick", canvasGo.transform, new Color(0, 0, 0, 0));
                UiKit.Stretch(zone.rectTransform);
                // camera ban đầu ở góc bản đồ: nhìn vào NPC đầu tiên để nó nằm trong màn
                Assume.That(view.Entities.Npcs.Count, Is.GreaterThan(0));
                MapEntityLayer.NpcView first = view.Entities.Npcs[0];
                view.Look(new Vector2(first.CenterX, first.Top + first.Height / 2f));
                Canvas.ForceUpdateCanvases();

                var screen = new Rect(0, 0, Screen.width, Screen.height);
                Transform world = Find(viewport, "World");
                MapEntityLayer.NpcView npc = null;
                Vector2 at = default;
                foreach (MapEntityLayer.NpcView n in view.Entities.Npcs)
                {
                    if (n.Place.type != MapPlace.Npc) continue;
                    (int l, int t, int w, int h) = PortalPlacement.Record(n.Place);
                    Vector2 p = world.TransformPoint(new Vector2(l + w / 2f, -(t + h / 2f)) * HudStageSpec.Scale);
                    if (!screen.Contains(p)) continue;
                    npc = n;
                    at = p;
                    break;
                }
                Assume.That(npc, Is.Not.Null, "không NPC nào trong màn " + screen);
                var probe = new List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = at }, probe);
                Assume.That(probe.Count, Is.GreaterThan(0), "môi trường test không raycast được");
                Assert.AreSame(zone.gameObject, probe[0].gameObject, "vùng joystick nằm trên NPC");
                Assert.AreEqual(2, probe.Count, "NPC, đồ rơi không nhận raycast: chỉ nền bản đồ ở dưới");
                Assert.AreEqual("Clear", probe[1].gameObject.name);

                Assert.IsTrue(UiKit.ClickBeneath(zone.gameObject, at));
                Assert.AreEqual(1, taps.Count, "chạm nhanh trên joystick tới nền bản đồ");
                Assert.IsTrue(npc.Selected, "sqis.g: điểm chạm trong hộp bản ghi NPC chọn NPC đó");
                Assert.AreSame(npc, view.TargetNpc);

                Vector2 empty = screen.center;
                bool onSomething = true;
                for (int i = 0; i < 20 && onSomething; i++)
                {
                    empty = new Vector2(screen.width * (i + 1) / 22f, screen.height / 2);
                    probe.Clear();
                    EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = empty }, probe);
                    onSomething = probe.Count < 2 || probe[1].gameObject.name != "Clear";
                }
                Assume.That(onSomething, Is.False, "không tìm được chỗ trống");
                Assert.IsTrue(UiKit.ClickBeneath(zone.gameObject, empty));
                Assert.AreEqual(2, taps.Count, "chỗ trống: tới nền bản đồ");
                Assert.IsFalse(UiKit.ClickBeneath(null, empty));
            }
            finally
            {
                Call(raycaster, "OnDisable");
                Call(es, "OnDisable");
                Object.DestroyImmediate(esGo);
                Object.DestroyImmediate(canvasGo);
            }
        }
    }
}
