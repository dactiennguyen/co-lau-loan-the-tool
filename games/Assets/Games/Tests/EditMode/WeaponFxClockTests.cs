using Games.Core.Art;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class WeaponFxClockTests
    {
        [Test]
        public void Weapon_fx_frames_follow_the_logic_tick_like_sqfr_c()
        {
            Assert.AreEqual(1, WeaponFx.LoopFrame(3), "af.sqh.a: 3 · 480 / 1000");
            Assert.AreEqual(11, WeaponFx.LoopFrame(24));
            Assert.AreEqual(0, WeaponFx.LoopFrame(25));
            Assert.AreEqual(5, WeaponFx.PulseStep(5));
            Assert.AreEqual(1, WeaponFx.PulseStep(49), "bảng nhịp 48 bước");
            Assert.AreEqual(98.68f, WeaponFx.StarTimeAt(2467), 1e-4);
            Assert.AreEqual(0.04f, WeaponFx.StarTimeAt(WeaponStarSpec.TickWrap + 1), 1e-4, "vòng 900000 tick");
            GameClock.Freeze(1.0);
            Assert.AreEqual(25, GameTicker.LogicTick, "đóng băng: tick = giây / 0,04");
            GameClock.Unfreeze();
        }
    }
}
