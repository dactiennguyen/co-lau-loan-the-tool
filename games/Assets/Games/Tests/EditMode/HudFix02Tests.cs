using System.Collections.Generic;
using Games.Core.Controls;
using Games.Core.World;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HudFix02Tests
    {
        static int Sector(float dx, float dy)
        {
            (float x, float y) = Stick.Value(dx, dy, HudControlsSpec.Stick.KnobTravel);
            return StickSectors.Sector(x, y, -1, WorldScreenSpec.StickDead);
        }

        [Test]
        public void Joystick_knob_travel_52_5_and_dead_zone_10_5()
        {
            Assert.AreEqual(52.5f, HudControlsSpec.Stick.KnobTravel, 1e-4f);
            Assert.AreEqual(10.5f, HudControlsSpec.Stick.DeadZone, 1e-4f);
            (float kx, float ky) = Stick.Clamp(100, 0, HudControlsSpec.Stick.KnobTravel);
            Assert.AreEqual(52.5f, kx, 1e-4f);
            Assert.AreEqual(0, ky, 1e-4f);
            (kx, ky) = Stick.Clamp(30, 40, HudControlsSpec.Stick.KnobTravel);
            Assert.AreEqual(30, kx, 1e-4f, "inside the ring the knob follows the finger");
            Assert.AreEqual(-1, Sector(10, 0), "sqct.f: offset 10 gives no direction");
            Assert.AreEqual(-1, Sector(0, -10));
            Assert.AreNotEqual(-1, Sector(11, 0), "sqct.f: offset 11 gives a direction");
            Assert.AreNotEqual(-1, Sector(-8, 8));
        }

        [Test]
        public void Joystick_touch_area_is_half_stage_minus_85()
        {
            Assert.AreEqual(449, HudControlsSpec.Stick.AreaWidth(1068), 1e-4f);
            Assert.AreEqual(406.5f, HudControlsSpec.Stick.AreaWidth(983), 1e-4f);
            Assert.AreEqual(199, HudControlsSpec.Stick.CenterX);
            Assert.AreEqual(378, HudControlsSpec.Stick.CenterY);
        }

        [Test]
        public void Four_button_cells_from_sqag_a_plus_8()
        {
            Assert.AreEqual(new Vector2(133, 444), HudControlsSpec.Pad.LeftCenter);
            Assert.AreEqual(new Vector2(265, 444), HudControlsSpec.Pad.RightCenter);
            Assert.AreEqual(new Vector2(199, 444), HudControlsSpec.Pad.DownCenter);
            Assert.AreEqual(new Rect(105, 350, 66, 66), HudControlsSpec.Pad.UpLeft);
            Assert.AreEqual(new Rect(227, 350, 66, 66), HudControlsSpec.Pad.UpRight);
        }

        [Test]
        public void Hp_trail_holds_12_updates_then_drops_3_per_update()
        {
            var lag = new HudHpLag();
            lag.Set(150);
            Assert.AreEqual(0, lag.Shown);
            lag.Set(75);
            var seen = new List<int>();
            for (int i = 0; i < 40; i++)
            {
                lag.Step();
                seen.Add(lag.Shown);
            }
            for (int i = 0; i < 12; i++) Assert.AreEqual(150, seen[i], "hold " + i);
            Assert.AreEqual(147, seen[12]);
            Assert.AreEqual(144, seen[13]);
            Assert.AreEqual(78, seen[35]);
            Assert.AreEqual(0, seen[36], "78 - 3 reaches the live width, the trail is cleared");
        }

        [Test]
        public void Hp_trail_second_hit_restarts_the_hold_and_keeps_the_old_width()
        {
            var lag = new HudHpLag();
            lag.Set(150);
            lag.Set(75);
            for (int i = 0; i < 5; i++) lag.Step();
            lag.Set(45);
            Assert.AreEqual(150, lag.Shown);
            for (int i = 0; i < 12; i++) lag.Step();
            Assert.AreEqual(150, lag.Shown);
            lag.Step();
            Assert.AreEqual(147, lag.Shown);
            lag.Set(60);
            Assert.AreEqual(147, lag.Shown, "a heal below the trail keeps it");
            lag.Set(150);
            Assert.AreEqual(0, lag.Shown);
        }

        static float Mono(string s) => s.Length * 10;

        [Test]
        public void Map_name_ellipsis_at_142()
        {
            Assert.AreEqual("Làng Thanh Khê", HudLogic.Ellipsize("Làng Thanh Khê", Mono, 142, "..."));
            Assert.AreEqual("ABCDEFGHIJK...", HudLogic.Ellipsize("ABCDEFGHIJKLMNOPQRST", Mono, 142, "..."));
            Assert.AreEqual("ABCDEFGHIJKLMN", HudLogic.Ellipsize("ABCDEFGHIJKLMN", Mono, 142, "..."));
            Assert.AreEqual("", HudLogic.Ellipsize(null, Mono, 142, "..."));
            Assert.AreEqual(142, HudClusterSpec.MapName.width);
        }

        [Test]
        public void Collapse_easing_is_one_minus_square_both_ways()
        {
            Assert.AreEqual(0, HudLogic.Ease(0), 1e-6f);
            Assert.AreEqual(0.4375f, HudLogic.Ease(0.25f), 1e-6f);
            Assert.AreEqual(0.75f, HudLogic.Ease(0.5f), 1e-6f);
            Assert.AreEqual(0.9375f, HudLogic.Ease(0.75f), 1e-6f);
            Assert.AreEqual(1, HudLogic.Ease(1), 1e-6f);

            var go = new GameObject("slide", typeof(RectTransform));
            try
            {
                HudSlide slide = go.AddComponent<HudSlide>();
                slide.seconds = HudStageSpec.SlideSeconds;
                slide.open = Vector2.zero;
                slide.closed = new Vector2(280, 0);
                slide.Go(true, true);
                slide.Go(false, false);
                slide.Advance(0.0625f);
                Assert.AreEqual(280 * (1 - 0.9375f), ((RectTransform)go.transform).anchoredPosition.x, 1e-3f, "closing starts slowly");
                slide.Advance(0.125f);
                Assert.AreEqual(280 * (1 - 0.4375f), ((RectTransform)go.transform).anchoredPosition.x, 1e-3f);
                slide.Advance(1);
                Assert.AreEqual(280, ((RectTransform)go.transform).anchoredPosition.x, 1e-3f);
                slide.Go(true, false);
                slide.Advance(0.0625f);
                Assert.AreEqual(280 * (1 - 0.4375f), ((RectTransform)go.transform).anchoredPosition.x, 1e-3f, "opening starts fast");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
            Assert.AreEqual(260, HudQuestSpec.CollapseShift);
            Assert.AreEqual(280, HudClusterSpec.Row.Width(5));
            Assert.AreEqual(226, HudClusterSpec.Row.Width(4), "G.width = 54n + 10");
        }

        [Test]
        public void Info_touch_area_is_stepped()
        {
            var hits = new (float x, float y, bool hit)[]
            {
                (6, 4, true), (253, 4, true), (254, 4, false), (6, 89, true), (6, 103, true), (6, 104, false),
                (79, 79, true), (80, 79, true), (79, 80, true), (80, 80, false), (200, 85, false), (150, 90, false), (40, 95, true),
                (5, 10, false), (10, 3, false),
            };
            foreach ((float x, float y, bool hit) in hits) Assert.AreEqual(hit, HudLogic.InfoTapHits(x, y), $"({x}, {y})");
        }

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

        static Transform Find(GameObject root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            Assert.Fail("không thấy " + name);
            return null;
        }

        static void Click(GameObject root, string name) => Find(root, name).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();

        static void Down(GameObject root, string name) => Find(root, name).GetComponent<HudDown>().down();

        [Test]
        public void Selected_portrait_x_from_sqi_a()
        {
            Assert.AreEqual(410, HudLogic.SelectedX(1068));
            Assert.AreEqual(367, HudLogic.SelectedX(983));
            Assert.AreEqual(368, HudLogic.SelectedX(985));
            Assert.AreEqual(256, HudLogic.SelectedX(700));
            Assert.AreEqual(626, HudLogic.SelectedX(1500));
        }

        [Test]
        public void Quest_target_is_the_current_step_place()
        {
            var s = new HudState();
            s.QuestSteps = new List<HudState.QuestStep>
            {
                new HudState.QuestStep { Place = 100 }, new HudState.QuestStep { Place = 101 }, new HudState.QuestStep(),
            };
            s.QuestStepIndex = 1;
            Assert.AreEqual(101, s.QuestTarget);
            s.QuestStepIndex = 2;
            Assert.AreEqual(-1, s.QuestTarget);
            s.QuestStepIndex = 3;
            Assert.AreEqual(-1, s.QuestTarget, "sqmj.a() is -1 past the last step");
            s.QuestSteps.Clear();
            s.QuestStepIndex = 0;
            Assert.AreEqual(-1, s.QuestTarget);
        }

        [Test]
        public void Hud_cluster_numbers()
        {
            Assert.AreEqual(new Rect(750, 12, 14, 14), HudClusterSpec.Round.MailDot);
            Assert.AreEqual(new Rect(918, 52, 150, 26), HudClusterSpec.Zone.Box);
            Assert.AreEqual(986, HudClusterSpec.Zone.Box.x + HudClusterSpec.Zone.Text.center.x, 1e-4f);
            Assert.AreEqual(10, HudClusterSpec.Zone.ArrowRect.height);
            Assert.AreEqual(new Rect(788, 82, 280, 64), HudClusterSpec.Row.Backing(5));
            Assert.AreEqual(86, HudClusterSpec.Row.WelfareDotY);
            // Dải 18+ (x 254) đã bỏ khỏi màn bản đồ theo yêu cầu 03/12; chữ phiên bản ở góc dưới-phải đối xứng dòng FPS.
            Assert.AreEqual(HudStageSpec.Width - WorldHudSpec.Fps.x, WorldHudSpec.Version.xMax, 1e-4f);
            Assert.AreEqual(305, HudChatSpec.ButtonRect.x);
            Assert.AreEqual(new Rect(0, 29, 26, 40), HudQuestSpec.ArrowRect);
            Assert.AreEqual(new Rect(2, 137, 18, 13), WorldHudSpec.Card.Focus);
            Assert.AreEqual(22, WorldHudSpec.Card.TextX);
            Assert.AreEqual(132, WorldHudSpec.Card.TextY);
        }
    }
}
