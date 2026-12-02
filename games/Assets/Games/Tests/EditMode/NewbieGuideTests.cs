using Games.UI.Screens;
using NUnit.Framework;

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
