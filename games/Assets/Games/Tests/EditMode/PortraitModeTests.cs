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
    }
}
