using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI;
using NUnit.Framework;

namespace Games.Tests
{
    public class CharacterRigTests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Rig_frames_follow_ticks_not_wall_time()
        {
            IReadOnlyList<int> run = MotionSpec.RunSteps;
            Assert.AreEqual(run[2], CharacterRig.StepAtTick(run, 2, true));
            Assert.AreEqual(run[0], CharacterRig.StepAtTick(run, run.Count, true));
            Assert.AreEqual(1, CharacterRig.StepAtTick(MotionSpec.JumpUp, 99, false), "không lặp: giữ bước cuối");
            var body = new PlatformBody(Floor(), 100, 6 * 48);
            for (int frame = 0; frame < 3; frame++) body.Update(1f, 1, 0, false, false);
            Assert.AreEqual(3 * PhysicsSpec.MaxTicksPerFrame, body.Steps, "khung giật chỉ bước tối đa 2 tick");
        }
    }
}
