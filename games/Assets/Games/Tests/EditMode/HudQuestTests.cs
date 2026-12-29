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

        /// <summary>Ô <paramref name="name"/> theo đơn vị khung thiết kế (x, y xuống, rộng, cao).</summary>
        static Rect Box(GameObject root, string name)
        {
            var rt = (RectTransform)Find(root, name);
            Vector2 p = rt.anchoredPosition / HudStageSpec.Scale, size = rt.sizeDelta / HudStageSpec.Scale;
            return new Rect(p.x, -p.y, size.x, size.y);
        }

        static void Same(Rect want, Rect got, string why)
        {
            Assert.AreEqual(want.x, got.x, 0.01f, why);
            Assert.AreEqual(want.y, got.y, 0.01f, why);
            Assert.AreEqual(want.width, got.width, 0.01f, why);
            Assert.AreEqual(want.height, got.height, 0.01f, why);
        }

        [Test]
        public void Long_quest_text_stays_inside_the_grey_backing()
        {
            Rect backing = HudQuestSpec.Backing;
            foreach (Rect r in new[] { HudQuestSpec.Title, HudQuestSpec.Goal, HudQuestSpec.Hint })
                Assert.LessOrEqual(r.xMax, backing.xMax, "ô chữ không vượt mép phải nền");
            Vector2Int? screen = StageSize.ScreenOverride;
            StageSize.ScreenOverride = new Vector2Int(2376, 1080); // màn ngang: so với ô ngang của spec
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var quest = new HudQuest((RectTransform)go.transform);
                var s = new HudState();
                s.Quest.Title = "Người Đứng Đầu Lam Lĩnh";
                s.Quest.Goal = "Tiêu diệt Mầm Yêu (0/10)";
                quest.Show(s);
                Same(HudQuestSpec.Goal, Box(go, "Goal"), "mục tiêu ngắn: một dòng như cũ");
                Same(HudQuestSpec.Hint, Box(go, "Hint"), "gợi ý ở chỗ cũ");

                s.Quest.Goal = "Gặp Tướng Quân Lê Viễn (đường đi: Vân Sơn - Rìa Hồng Giang)";
                s.Quest.Title = "Một Tên Nhiệm Vụ Rất Dài Không Vừa Một Dòng Của Bảng";
                quest.Show(s);
                Rect goal = Box(go, "Goal"), hint = Box(go, "Hint");
                Assert.AreEqual(HudQuestSpec.Goal.height + HudQuestSpec.GoalLine, goal.height, 0.01f, "mục tiêu dài: hai dòng");
                Assert.AreEqual(HudQuestSpec.Hint.y + HudQuestSpec.GoalLine, hint.y, 0.01f, "dòng gợi ý dời xuống một dòng");
                Assert.LessOrEqual(hint.yMax, backing.yMax, "gợi ý vẫn trong nền");
                var title = Find(go, "Title").GetComponent<UnityEngine.UI.Text>();
                Assert.Less(title.fontSize, Mathf.RoundToInt(HudQuestSpec.TitleSize * HudStageSpec.Scale), "tên dài thu chữ");
                Assert.GreaterOrEqual(title.fontSize, Mathf.RoundToInt(HudQuestSpec.TitleMinSize * HudStageSpec.Scale));
            }
            finally
            {
                StageSize.ScreenOverride = screen;
                Object.DestroyImmediate(go);
            }
        }
    }
}
