using Games.Core.Controls;
using Games.Core.World;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HudControlsTests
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
        public void Joystick_ring_floats_past_94_5_and_clamps_87_5()
        {
            Assert.AreEqual(94.5f, HudControlsSpec.Stick.FloatBeyond, 1e-4);
            Assert.AreEqual(87.5f, HudControlsSpec.Stick.FloatHalf, 1e-4);
            Assert.AreEqual(122, HudControlsSpec.Stick.RestUp);
            Assert.AreEqual((299f, 122f), Stick.Float(199, 122, 299, 122, 94.5f, 87.5f, 1068, 500));
            Assert.AreEqual((87.5f, 87.5f), Stick.Float(199, 122, 50, 30, 94.5f, 87.5f, 1068, 500));
            Assert.AreEqual((980.5f, 412.5f), Stick.Float(199, 122, 1060, 495, 94.5f, 87.5f, 1068, 500));
            Assert.AreEqual((199f, 122f), Stick.Float(199, 122, 287, 122, 94.5f, 87.5f, 1068, 500), "dx 88: giữ tâm");
            Assert.AreEqual((199f, 122f), Stick.Float(199, 122, 293.5f, 122, 94.5f, 87.5f, 1068, 500), "≤ 94,5 là trong");
            Assert.AreEqual(270, HudControlsSpec.Stick.AreaHeight(540), "vùng chạm cao H/2");
        }

        [Test]
        public void Joystick_release_is_a_map_tap_only_when_short_and_not_dragged()
        {
            Assert.IsTrue(Stick.IsTap(false, 250, HudControlsSpec.Stick.TapMs));
            Assert.IsFalse(Stick.IsTap(false, 251, HudControlsSpec.Stick.TapMs));
            Assert.IsFalse(Stick.IsTap(true, 100, HudControlsSpec.Stick.TapMs));
            float slop = HudControlsSpec.Stick.DeadZone;
            Assert.AreEqual(10.5f, slop, 1e-4);
            Assert.IsFalse(Stick.Dragged(10.5f, 0, slop), "10,5 chưa ra khỏi vùng chết");
            Assert.IsTrue(Stick.Dragged(10.6f, 0, slop));
        }
    }
}
