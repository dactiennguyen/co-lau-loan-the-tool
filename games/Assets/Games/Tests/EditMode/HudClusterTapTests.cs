using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudClusterSpec;

namespace Games.Tests
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudclustercs: com.g.t.sqfr.touchDown 0x390d584 (1.1.2)
    public class HudClusterTapTests
    {
        // sqfr chỉ có touchDown, không ghi trạng thái nhấn nào (chỉ SetStaticIntField sqin.t); draw/a13/a14 không đọc input → không có màu nhấn
        [Test]
        public void Every_cluster_tap_fires_on_touch_down_without_a_release_button()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var hits = new System.Collections.Generic.List<string>();
                var a = new HudCluster.Actions
                {
                    Mail = () => hits.Add("mail"), Topup = () => hits.Add("topup"), Menu = () => hits.Add("menu"), Map = () => hits.Add("map"),
                    Zone = () => hits.Add("zone"), Events = () => hits.Add("events"), Welfare = () => hits.Add("welfare"),
                    BaoDien = () => hits.Add("baodien"), BachHo = () => hits.Add("bachho"), Auto = () => hits.Add("auto"),
                };
                var cluster = new HudCluster((RectTransform)host.transform, a);
                Transform root = host.transform.Find("Cluster");
                Assert.Greater(root.Find("MapTap").GetSiblingIndex(), root.Find("MapName").GetSiblingIndex(), "the hit area lies over the map name text");

                (string path, string action)[] taps =
                {
                    ("Mail", "mail"), ("Topup", "topup"), ("Menu", "menu"), ("Map", "map"),
                    ("MapTap", "map"),   // x.contains → com.g.sqa.a(false) → sqkm, như nút z
                    ("Zone/Tap", "zone"), // y.contains → sqfq.c() → f() 0x3918710 (đổi khu)
                    ("QuickRow/Sự kiện", "events"), ("QuickRow/Phúc lợi", "welfare"), ("QuickRow/Bảo điển", "baodien"),
                    ("QuickRow/Bạch Hổ", "bachho"), ("QuickRow/Tự động", "auto"),
                };
                foreach (var (path, action) in taps)
                {
                    Transform t = root.Find(path);
                    Assert.NotNull(t, path);
                    Assert.IsNull(t.GetComponent<Button>(), path + ": no release-to-fire Button");
                    Assert.IsTrue(t.GetComponent<Image>().raycastTarget, path);
                    hits.Clear();
                    Press(t);
                    CollectionAssert.AreEqual(new[] { action }, hits, path);
                }

                Transform toggle = root.Find("QuickRow/Toggle");
                Assert.IsNull(toggle.GetComponent<Button>());
                bool open = cluster.Open;
                Press(toggle);
                Assert.AreEqual(!open, cluster.Open, "h.contains → sqfq.a(!sqfd.a()) on touch-down");
                Press(toggle);
                Assert.AreEqual(open, cluster.Open);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        static void Press(Transform t) => ExecuteEvents.Execute(t.gameObject, new PointerEventData(null), ExecuteEvents.pointerDownHandler);

        [Test]
        public void Map_tap_is_the_name_backing_rect_x()
        {
            Assert.AreEqual(new Rect(918, 22, 150, 28), Spec.MapTap);
            Assert.AreEqual(Spec.NameBacking, Spec.MapTap);
            Assert.AreEqual(new Rect(388, 55, 112, 28), Spec.Portrait.MapTap);
            Assert.AreEqual(new Rect(0, 0, 150, 26), Spec.Zone.Tap);
            Assert.AreEqual(Spec.Zone.Box.yMin - 2, Spec.MapTap.yMax, "x (150, 110, 150, 28) and y (150, 82, 150, 26): 2-unit gap, no overlap");
            Assert.AreEqual(Spec.Portrait.Zone.Box.yMin - 2, Spec.Portrait.MapTap.yMax);
        }
    }
}
