using System.Reflection;
using Games.Core.Common;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Hướng dẫn tân thủ: chọn bước như <c>sqe.a</c> 1.2.0 và chỗ đặt hộp như ảnh t01, t02, t04 (docs/app/newbie-guide.md).</summary>
    public class NewbieGuideTests
    {
        static GuideFacts Quest1(int step) => new GuideFacts { Enabled = true, Quest = 1, Step = step, HudVisible = true, Tab = -1 };

        [Test]
        public void Step_0_walks_welcome_three_intros_menu_then_guide_tile()
        {
            GuideFacts f = Quest1(0);
            Assert.AreEqual(GuideStep.Welcome, NewbieGuide.Pick(f));
            f.Welcomed = true;
            Assert.AreEqual(GuideStep.IntroControls, NewbieGuide.Pick(f));
            f.Intro = 1;
            Assert.AreEqual(GuideStep.IntroQuest, NewbieGuide.Pick(f));
            f.Intro = 2;
            Assert.AreEqual(GuideStep.IntroMenu, NewbieGuide.Pick(f));
            f.Intro = 3;
            Assert.AreEqual(GuideStep.FunctionButton, NewbieGuide.Pick(f));
            f.Intro = 7;
            Assert.AreEqual(GuideStep.FunctionButton, NewbieGuide.Pick(f), "x ≥ 3 nào cũng là nút Menu");
            f.MenuOpen = true;
            Assert.AreEqual(GuideStep.GuideTile, NewbieGuide.Pick(f));
            f.GuideOpen = true;
            Assert.AreEqual(GuideStep.Complete, NewbieGuide.Pick(f));
        }

        [Test]
        public void Steps_1_to_3_point_at_the_portrait_then_the_tabs()
        {
            GuideFacts f = Quest1(1);
            Assert.AreEqual(GuideStep.HudGauge, NewbieGuide.Pick(f));
            f.SelfOpen = true;
            f.Tab = 0;
            Assert.AreEqual(GuideStep.Complete, NewbieGuide.Pick(f));

            f = Quest1(2);
            Assert.AreEqual(GuideStep.HudGauge, NewbieGuide.Pick(f));
            f.SelfOpen = true;
            f.Tab = 0;
            Assert.AreEqual(GuideStep.TabStats, NewbieGuide.Pick(f));
            f.Tab = 2;
            Assert.AreEqual(GuideStep.TabStats, NewbieGuide.Pick(f));
            f.Tab = 1;
            Assert.AreEqual(GuideStep.Complete, NewbieGuide.Pick(f));

            f = Quest1(3);
            f.SelfOpen = true;
            f.Tab = 1;
            Assert.AreEqual(GuideStep.TabSkills, NewbieGuide.Pick(f));
            f.Tab = 2;
            Assert.AreEqual(GuideStep.Complete, NewbieGuide.Pick(f));
        }

        [Test]
        public void Nothing_shows_off_quest_1_after_a_reported_step_or_with_the_hud_hidden()
        {
            GuideFacts f = Quest1(1);
            f.Reported = 1 << 1;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f));
            f = Quest1(1);
            f.Reported = 1 << 0;
            Assert.AreEqual(GuideStep.HudGauge, NewbieGuide.Pick(f), "bit của bước khác không chặn");
            f = Quest1(4);
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f));
            f = Quest1(0);
            f.Quest = 2;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f));
            f = Quest1(0);
            f.Enabled = false;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f));
            f = Quest1(0);
            f.HudVisible = false;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f));
        }

        [Test]
        public void Intro_screens_have_the_continue_button_and_tap_steps_have_the_hand()
        {
            Assert.AreEqual(1, NewbieGuide.Mode(GuideStep.IntroControls));
            Assert.AreEqual(1, NewbieGuide.Mode(GuideStep.IntroMenu));
            Assert.AreEqual(0, NewbieGuide.Mode(GuideStep.FunctionButton));
            Assert.AreEqual(0, NewbieGuide.Mode(GuideStep.TabSkills));
            Assert.AreEqual("Chạm vào nút \"Menu\"", NewbieGuide.Text(GuideStep.FunctionButton));
        }

        [Test]
        public void Box_sizes_and_places_like_the_phone()
        {
            Assert.AreEqual(300, NewbieGuide.BoxWidth(1068));
            Assert.AreEqual(112, NewbieGuide.BoxHeight(1, 2));
            Assert.AreEqual(40, NewbieGuide.BoxHeight(0, 1));
            // t01: vùng điều khiển (0, 350, 1068, 150) → hộp trên, đỉnh 218 (ảnh 219,5).
            Assert.AreEqual((384f, 218f), NewbieGuide.PlaceBox(0, 350, 1068, 150, 300, 112, 1068, 500));
            // t04: nút Menu (818, 15, 43, 43) → hộp dưới, đỉnh 78 (ảnh 77,8).
            Assert.AreEqual((689.5f, 78f), NewbieGuide.PlaceBox(818, 15, 43, 43, 300, 40, 1068, 500));
            // t02: bảng nhiệm vụ (0, 179, 260, 106) → hộp dưới dù trên còn chỗ, kẹp lề trái 10 (ảnh x 10, đỉnh 305,6).
            Assert.AreEqual((10f, 305f), NewbieGuide.PlaceBox(0, 179, 260, 106, 300, 112, 1068, 500));
        }

        // Hệ Hỏa: chỉ số chính 0 (Cường Lực).
        static GuideFacts Quest3(int step) => new GuideFacts
        {
            Enabled = true, Quest = 3, Step = step, HudVisible = true, Tab = -1, Potential = 5, MainStat = 0, AddPointStat = -1,
            FirstSkillReady = true, SkillPick = -1,
        };

        [Test]
        public void Quest_3_step_2_leads_to_the_main_stat_plus_then_add_one()
        {
            GuideFacts f = Quest3(2);
            Assert.AreEqual(GuideStep.HudGauge, NewbieGuide.Pick(f));
            f.SelfOpen = true;
            f.Tab = 0;
            Assert.AreEqual(GuideStep.PotentialTab, NewbieGuide.Pick(f));
            f.Tab = 2;
            Assert.AreEqual(GuideStep.PotentialTab, NewbieGuide.Pick(f));
            f.Tab = 1;
            Assert.AreEqual(GuideStep.PotentialPlus, NewbieGuide.Pick(f));
            f.AddPointOpen = true;
            f.AddPointStat = 2;
            Assert.AreEqual(GuideStep.PotentialWrongStat, NewbieGuide.Pick(f));
            f.AddPointStat = 0;
            Assert.AreEqual(GuideStep.PotentialAddOne, NewbieGuide.Pick(f));
            f.Potential = 0;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f), "hết điểm tiềm năng: hướng dẫn tắt");
            f.Potential = 5;
            f.MainStat = -1;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f), "không có chỉ số chính");
        }

        [Test]
        public void Quest_3_step_3_closes_the_add_point_pane_then_leads_to_the_first_skill_and_upgrade()
        {
            GuideFacts f = Quest3(3);
            f.SelfOpen = true;
            f.Tab = 1;
            f.AddPointOpen = true;
            f.AddPointStat = 0;
            Assert.AreEqual(GuideStep.PotentialClose, NewbieGuide.Pick(f));
            f.AddPointOpen = false;
            Assert.AreEqual(GuideStep.SkillTab, NewbieGuide.Pick(f));
            f.Tab = 2;
            Assert.AreEqual(GuideStep.SkillFirst, NewbieGuide.Pick(f));
            f.SkillPick = 3;
            Assert.AreEqual(GuideStep.SkillFirst, NewbieGuide.Pick(f));
            f.SkillPick = 0;
            Assert.AreEqual(GuideStep.SkillUpgrade, NewbieGuide.Pick(f));
            f.FirstSkillReady = false;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f), "kỹ năng đầu hết nâng được: hướng dẫn tắt");
            f = Quest3(3);
            Assert.AreEqual(GuideStep.HudGauge, NewbieGuide.Pick(f));
        }

        [Test]
        public void Quest_3_ignores_quest_1_reports_never_completes_and_skips_other_steps()
        {
            GuideFacts f = Quest3(2);
            f.Reported = 0b1111;
            Assert.AreEqual(GuideStep.HudGauge, NewbieGuide.Pick(f), "bit đã xong của nhiệm vụ 1 không chặn nhiệm vụ 3");
            f.SelfOpen = true;
            f.Tab = 1;
            Assert.AreNotEqual(GuideStep.Complete, NewbieGuide.Pick(f));
            foreach (int step in new[] { 0, 1, 4, 5 })
                Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(Quest3(step)), "bước " + step);
            f = Quest3(2);
            f.HudVisible = false;
            Assert.AreEqual(GuideStep.None, NewbieGuide.Pick(f));
        }

        [Test]
        public void Quest_3_texts_name_the_main_stat_and_upgrade_box_goes_above()
        {
            Assert.AreEqual("Bấm \"+\" để cộng điểm vào\nCường Lực, chỉ số chính của hệ", NewbieGuide.Text(GuideStep.PotentialPlus, 0));
            Assert.AreEqual("Bấm \"Cộng +1\" để cộng 1 điểm\nvào Nội Lực", NewbieGuide.Text(GuideStep.PotentialAddOne, 1));
            Assert.AreEqual("Đóng bảng này để cộng vào\nThân Pháp, chỉ số chính của hệ", NewbieGuide.Text(GuideStep.PotentialWrongStat, 2));
            Assert.AreEqual("Chọn \"Chỉ số\" để cộng\nđiểm tiềm năng", NewbieGuide.Text(GuideStep.PotentialTab));
            Assert.AreEqual("Bấm \"Nâng cấp\" để cộng\n1 điểm kỹ năng", NewbieGuide.Text(GuideStep.SkillUpgrade));
            Assert.AreEqual(0, NewbieGuide.Mode(GuideStep.SkillUpgrade));
            Assert.AreEqual(1, NewbieGuide.Side(GuideStep.SkillUpgrade));
            Assert.AreEqual(0, NewbieGuide.Side(GuideStep.SkillFirst));
            // Side 1: trên đích trước (nút ở (706, 426, 140, 42) → đỉnh hộp 426 − 20 − 40 = 366); sát mép trên thì xuống dưới.
            Assert.AreEqual((626f, 366f), NewbieGuide.PlaceBox(706, 426, 140, 42, 300, 40, 1068, 500, 1));
            Assert.AreEqual((10f, 75f), NewbieGuide.PlaceBox(0, 15, 40, 40, 300, 40, 1068, 500, 1));
        }

        /// <summary>
        /// Đăng xuất rồi vào lại: game gốc gọi <c>com.f.sqa.v()</c> 0x25c1884 → <c>com.g.u.sqa.reset()</c> 0x3747ca8 (u, v, w, x về 0) nên
        /// nhiệm vụ 1 còn bước 0 thì lời chào và ba màn giới thiệu hiện lại. Remake: mỗi lần vào game là một <see cref="CharacterRecord"/>
        /// mới, <see cref="WorldHud.Show"/> đặt lại hướng dẫn; đổi bản đồ (cùng nhân vật) thì không. docs/app/newbie-guide.md#còn-mở
        /// </summary>
        [Test]
        public void Relogin_replays_welcome_and_intros_but_map_change_does_not()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.State.Quest.Id = 1;
                hud.State.Quest.StepIndex = 0;
                hud.Show(new CharacterRecord { name = "A" }, null);
                CharacterRecord first = hud.Character;

                hud.TickGuide();
                Assert.AreEqual(GuideStep.Welcome, hud.GuideStep);
                Assert.IsTrue(CloseWelcome(canvas.transform), "lời chào \"Thông báo\" hiện lần đầu");
                hud.TickGuide();
                Assert.AreEqual(GuideStep.IntroControls, hud.GuideStep);
                Assert.IsTrue(hud.GuideOverlay.Visible);
                Continue(hud);
                hud.TickGuide();
                Assert.AreEqual(GuideStep.IntroQuest, hud.GuideStep, "Tiếp tục: x = 1");

                hud.Show(first, null); // qua cổng sang bản đồ khác: cùng nhân vật, hướng dẫn chạy tiếp
                hud.TickGuide();
                Assert.AreEqual(GuideStep.IntroQuest, hud.GuideStep);
                Assert.IsFalse(CloseWelcome(canvas.transform), "không chào lại khi đổi bản đồ");

                hud.Show(new CharacterRecord { name = "A" }, null); // đăng xuất, đăng nhập lại cùng nhân vật
                hud.TickGuide();
                Assert.AreEqual(GuideStep.Welcome, hud.GuideStep, "vào lại: w = false, chào lại");
                Assert.IsTrue(CloseWelcome(canvas.transform));
                hud.TickGuide();
                Assert.AreEqual(GuideStep.IntroControls, hud.GuideStep, "vào lại: x = 0, giới thiệu từ màn đầu");

                hud.State.Quest.StepIndex = 1; // đã mở Cẩm nang rồi mới đăng xuất: game gốc cũng không chào lại (lời chào chỉ ở bước 0)
                hud.Show(new CharacterRecord { name = "A" }, null);
                hud.TickGuide();
                Assert.AreEqual(GuideStep.HudGauge, hud.GuideStep);
                Assert.IsFalse(CloseWelcome(canvas.transform));
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Bấm "Đóng" của hộp lời chào nếu đang có; trả true khi có hộp.</summary>
        static bool CloseWelcome(Transform canvas)
        {
            foreach (Text t in canvas.GetComponentsInChildren<Text>(false))
            {
                if (t.text != NewbieGuideSpec.Welcome) continue;
                Object.DestroyImmediate(t.GetComponentInParent<UiModal>().gameObject);
                return true;
            }
            return false;
        }

        static void Continue(WorldHud hud)
        {
            var overlay = (RectTransform)typeof(HudGuideOverlay).GetField("_root", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hud.GuideOverlay);
            foreach (Button b in overlay.GetComponentsInChildren<Button>(false))
                if (b.name == "Continue") b.onClick.Invoke();
        }

        [Test]
        public void Hand_loops_six_frames_at_a_tenth_of_a_second()
        {
            Assert.AreEqual(0, NewbieGuide.HandFrame(0));
            Assert.AreEqual(0, NewbieGuide.HandFrame(0.05f));
            Assert.AreEqual(2, NewbieGuide.HandFrame(0.25f));
            Assert.AreEqual(5, NewbieGuide.HandFrame(0.55f));
            Assert.AreEqual(0, NewbieGuide.HandFrame(0.65f));
        }
    }
}
