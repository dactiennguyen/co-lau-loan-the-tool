using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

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

        // docs/app/character-sprites.md#hình-khi-có-cánh
        [Test]
        public void Rig_with_wings_draws_the_jump_frame_standing_and_still_legs_running()
        {
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                long tick = 0;
                var rig = new CharacterRig((RectTransform)go.transform, null, 1) { TickSource = () => tick };
                rig.Show(new CharacterLook { Winged = true }, null, null);
                Assert.AreEqual((MotionSpec.JumpMotion, 1), (rig.DrawnMotion, rig.DrawnStep), "cửa sổ chưa Play: đứng có cánh = động tác 3 bước 1");
                rig.Play(CharacterRigSpec.Run, MotionSpec.RunSteps);
                Assert.AreEqual((MotionSpec.RunMotion, 0), (rig.DrawnMotion, rig.DrawnStep));
                rig.Pose(CharacterRigSpec.Run, 4);
                Assert.AreEqual((MotionSpec.RunMotion, 0), (rig.DrawnMotion, rig.DrawnStep), "lao trong trận cũng giữ bước 0");
                rig.Hold(MotionSpec.SlashMotion, 2);
                Assert.AreEqual((MotionSpec.SlashMotion, 2), (rig.DrawnMotion, rig.DrawnStep), "chém không đổi");
                rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
                Assert.AreEqual((MotionSpec.JumpMotion, 1), (rig.DrawnMotion, rig.DrawnStep));
                rig.Show(new CharacterLook(), null, null);
                Assert.AreEqual((MotionSpec.StandMotion, 0), (rig.DrawnMotion, rig.DrawnStep), "tháo cánh: về đứng thường");
                rig.Pose(MotionSpec.StandMotion, 1);
                rig.Show(new CharacterLook { Winged = true }, null, null);
                Assert.AreEqual((MotionSpec.JumpMotion, 1), (rig.DrawnMotion, rig.DrawnStep), "chân dung HUD: Pose rồi mới Show");
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Profile_rig_with_wings_stands_like_without_wings()
        {
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var rig = new CharacterRig((RectTransform)go.transform, null, 1) { WingPoseEnabled = false };
                rig.Show(new CharacterLook { Winged = true }, null, null);
                Assert.AreEqual((MotionSpec.StandMotion, 0), (rig.DrawnMotion, rig.DrawnStep), "hồ sơ: có cánh vẫn đứng thường");
                rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
                rig.Show(new CharacterLook { Winged = true }, null, null);
                Assert.AreEqual((MotionSpec.StandMotion, 0), (rig.DrawnMotion, rig.DrawnStep), "đổi đồ vẽ lại vẫn đứng thường");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
