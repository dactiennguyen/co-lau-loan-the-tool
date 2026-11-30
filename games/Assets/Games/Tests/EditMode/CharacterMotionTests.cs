using Games.Core.Art;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class CharacterMotionTests
    {
        [Test]
        public void Standing_holds_step_0_for_10_ticks_and_step_1_for_8_as_the_game()
        {
            Assert.AreEqual(18, MotionSpec.Stand.Length);
            Assert.AreEqual(0, CharacterMotion.Step(MotionSpec.Stand, 0));
            Assert.AreEqual(0, CharacterMotion.Step(MotionSpec.Stand, 0.39));
            Assert.AreEqual(1, CharacterMotion.Step(MotionSpec.Stand, 0.41));
            Assert.AreEqual(1, CharacterMotion.Step(MotionSpec.Stand, 0.71));
            Assert.AreEqual(0, CharacterMotion.Step(MotionSpec.Stand, 0.73), "18 tick = 0,72 s rồi quay lại");
        }
    }
}
