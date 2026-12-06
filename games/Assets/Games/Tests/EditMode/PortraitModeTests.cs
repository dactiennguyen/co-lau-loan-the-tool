using Games.UI;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using ControlsPortrait = Games.UI.Specs.HudControlsSpec.Portrait;

namespace Games.Tests
{
    // docs/remake/portrait-mode.md
    public class PortraitModeTests
    {
        [Test]
        public void Portrait_stage_matches_the_phone()
        {
            // Máy 1080×2307 (vùng game của màn 1080×2400): Frida đọc stage 500×1068 (03/12).
            Assert.AreEqual((500, 1068), StageSize.Of(1080, 2307, true));
            // 16:9 đúng tối thiểu dọc 500×889; máy bè hơn thì cao giữ 889, rộng tăng.
            Assert.AreEqual((500, 889), StageSize.Of(1080, 1920, true));
            Assert.AreEqual((666, 889), StageSize.Of(1536, 2048, true));
            // Ngang không đổi.
            Assert.AreEqual((1068, 500), StageSize.Of(2307, 1080, false));
        }

        [Test]
        public void Portrait_buttons_match_frida_boxes()
        {
            (Rect attack, Rect jump, Rect target) = ControlsPortrait.Buttons(HudStageSpec.PortraitWidth, HudStageSpec.PortraitHeight, 1068);
            Assert.AreEqual(new Rect(368, 896, 100, 100), attack);
            Assert.AreEqual(new Rect(288, 910, 72, 72), jump);
            Assert.AreEqual(new Rect(424, 844, 44, 44), target);
            Assert.AreEqual(12, ControlsPortrait.Lift(1068));
            Assert.AreEqual(272, ControlsPortrait.AreaHeight(1068));
            Assert.AreEqual(148, ControlsPortrait.CenterUp(1068));
            Assert.AreEqual(280, jump.x - ControlsPortrait.AreaGap);
        }

        [Test]
        public void Lift_is_zero_at_the_minimum_height()
        {
            Assert.AreEqual(0, ControlsPortrait.Lift(889));
            (Rect attack, _, _) = ControlsPortrait.Buttons(HudStageSpec.PortraitWidth, HudStageSpec.PortraitHeight, 889);
            Assert.AreEqual(HudStageSpec.PortraitHeight - 60 - 100, attack.y);
        }

        [Test]
        public void Notch_insets_only_in_portrait()
        {
            // iPhone 16 Pro dọc 1206×2622: Dynamic Island 186 điểm ảnh trên, thanh home 102 dưới (Screen.safeArea gốc dưới-trái).
            var screen = new Vector2Int(1206, 2622);
            var safe = new Rect(0, 102, 1206, 2622 - 186 - 102);
            Assert.AreEqual(((float, float)?)(186f, 102f), StageSize.PortraitInsets(screen, safe, true));
            Assert.IsNull(StageSize.PortraitInsets(screen, new Rect(0, 0, 1206, 2622), true), "không tai thỏ");
            Assert.IsNull(StageSize.PortraitInsets(screen, safe, false), "chơi ngang");
            Assert.IsNull(StageSize.PortraitInsets(new Vector2Int(2622, 1206), new Rect(186, 0, 2622 - 372, 1206), true), "màn chưa xoay xong");
            Assert.AreEqual((500, 967), StageSize.Of(1206, 2622 - 186 - 102, true));
        }

        [Test]
        public void Notch_insets_on_canvas_scale_with_the_canvas()
        {
            // Canvas cao 967 × 1,2 × 2622 / 2334 (StageSize.CanvasHeight): phần chừa đổi theo cùng tỉ lệ, SafeAreaBleed bù đúng chừng ấy.
            float canvas = 967 * HudStageSpec.Scale * 2622f / 2334f;
            (float top, float bottom) = StageSize.OnCanvas((186f, 102f), canvas, 2622);
            Assert.AreEqual(186 * canvas / 2622, top, 1e-3);
            Assert.AreEqual(102 * canvas / 2622, bottom, 1e-3);
            Assert.AreEqual(967 * HudStageSpec.Scale, canvas - top - bottom, 1e-3, "vùng game cao đúng stage × Scale");
            Assert.AreEqual((0f, 0f), StageSize.OnCanvas(null, canvas, 2622));
        }

        // docs/app/events/06-map-mobs.md#nền-gần: số đọc trong giả lập sqt.a() 0x71db58, squ.b() 0x73d8ec, squ.a(sql, …) 0x73fd68 (M1: 10019, 10020).
        [TestCase(500, 1f, -134, 110, -28)]
        [TestCase(1068, 1.78f, -60, 374, 128)]
        [TestCase(967, 1.6116667f, -55, 338, 116)]
        public void Backdrops_scale_together_with_the_stage_height(int stageHeight, float scale, int farTop, int farBottom, int nearTop)
        {
            const float farHeight = 244, nearHeight = 528, nearFirstOpaqueRow = 132.5f; // 10020: hàng 265 của ảnh ×2 là hàng đầu kín
            Assert.AreEqual(scale, Games.UI.Screens.MapView.FarScale(stageHeight), 1e-5);
            float top = Games.UI.Screens.MapView.FarTop(stageHeight, farHeight, scale);
            Assert.AreEqual(farTop, top);
            Assert.AreEqual(farBottom, top + Games.UI.Screens.MapView.Scaled(farHeight, scale));
            Assert.AreEqual(nearTop, Games.UI.Screens.MapView.NearTop(stageHeight, nearHeight, scale));
            // Phần kín của nền gần bắt đầu trên đáy nền xa: không hở dải đen giữa hai nền.
            Assert.LessOrEqual(nearTop + nearFirstOpaqueRow * scale, farBottom);
        }
    }
}
