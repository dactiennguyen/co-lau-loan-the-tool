using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HudQuestTests
    {
        static Transform Find(GameObject root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            Assert.Fail("không thấy " + name);
            return null;
        }

        static void Click(GameObject root, string name) => Find(root, name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

        static void Down(GameObject root, string name) => Find(root, name).GetComponent<UiDown>().down();

        [Test]
        public void Quest_tap_covers_the_strip_under_the_arrow_and_the_arrow_only_toggles()
        {
            Assert.AreEqual(new Rect(0, 29, 260, 106), HudQuestSpec.Tap, "sqec trên nhóm k cỡ sqeb 260 × 106");
            Assert.AreEqual(new Rect(0, 29, 40, 40), HudQuestSpec.ToggleZone, "sqed.touchDown: 0 ≤ x ≤ m.h, y ≥ 106 − m.h");
            Assert.AreEqual(new Rect(26, 29, 14, 40), HudQuestSpec.ToggleEdge);
            Assert.IsTrue(HudQuestSpec.Tap.Contains(new Vector2(10, 100)));
            Assert.IsFalse(HudQuestSpec.ArrowRect.Contains(new Vector2(10, 100)));
            bool saved = HudPrefs.QuestPanelOpen;
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                HudPrefs.QuestPanelOpen = true;
                var quest = new HudQuest((RectTransform)go.transform);
                int paths = 0;
                quest.PathFind += () => paths++;
                Transform body = Find(go, "Body"), arrow = Find(go, "Toggle"), edge = Find(go, "ToggleEdge");
                Assert.Greater(arrow.GetSiblingIndex(), body.GetSiblingIndex(), "m.toFront(): mũi tên nằm trên k");
                Assert.Greater(edge.GetSiblingIndex(), body.GetSiblingIndex());

                Click(go, "Tap");
                Assert.AreEqual(1, paths);
                Assert.IsTrue(HudPrefs.QuestPanelOpen);
                Down(go, "Toggle");
                Assert.IsFalse(HudPrefs.QuestPanelOpen, "sqed.touchDown 0x384cbf0: thu/mở lúc chạm xuống");
                Assert.AreEqual(1, paths, "chạm mũi tên: đích là m, không tới sqec của k");
                Down(go, "ToggleEdge");
                Click(go, "ToggleEdge");
                Assert.AreEqual(1, paths, "bảng đang thu: k không ở dưới ngón tay");
                Assert.IsTrue(HudPrefs.QuestPanelOpen);
                Down(go, "ToggleEdge");
                Assert.IsFalse(HudPrefs.QuestPanelOpen, "thu ngay lúc chạm xuống");
                Assert.AreEqual(1, paths, "tìm đường chỉ khi nhả (sqec.clicked)");
                Click(go, "ToggleEdge");
                Assert.AreEqual(2, paths, "x 26–40 của dải mũi tên: sqed thu bảng và sqec tìm đường");
                Down(go, "Toggle");
                Click(go, "Phụ");
                Click(go, "Tap");
                Down(go, "ToggleEdge");
                Click(go, "ToggleEdge");
                Assert.AreEqual(2, paths, "tab Phụ: sqec không tìm đường");
            }
            finally
            {
                HudPrefs.QuestPanelOpen = saved;
                Object.DestroyImmediate(go);
            }
        }
    }
}
