using System.Collections.Generic;
using Games.Core.Art;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Hình thân khi đeo cánh (docs/app/character-sprites.md#hình-khi-có-cánh). Số lấy từ giả lập game gốc 1.1.2 (unicorn, hàm thật):
    /// <c>sqbr.a18</c> 0x842b10 với <c>sqcc.ak</c> = 1 cho G = 3, m = <c>sqhq.g</c> {{0,0,0},{1}}, l = 1 (bước 1 giữ mãi);
    /// <c>sqbr.b19</c> 0x846948 cho G = 1, l = 1 = hàng {0} (bước 0 giữ mãi); <c>sqlp.f</c> 0x124b1e0 không đặt lại hàng.
    /// </summary>
    public class WingPoseTests
    {
        static readonly int[][] NativeWingTable = { new[] { 0, 0, 0 }, new[] { 1 } };
        static readonly int[][] NativeRunTable = { new[] { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5 }, new[] { 0 } };

        [Test]
        public void Winged_stand_holds_step_1_of_the_jump_motion()
        {
            Assert.AreEqual(MotionSpec.JumpMotion, WingPose.Motion(MotionSpec.StandMotion, true), "a18 có cánh: G = 3");
            Assert.AreEqual(new List<int> { NativeWingTable[1][0] }, new List<int>(WingPose.Steps(MotionSpec.StandMotion, MotionSpec.Stand, true)),
                "b_(1): hàng 1 = {1}, không bao giờ về hàng 0");
            Assert.AreEqual(MotionSpec.StandMotion, WingPose.Motion(MotionSpec.StandMotion, false));
            Assert.AreSame(MotionSpec.Stand, WingPose.Steps(MotionSpec.StandMotion, MotionSpec.Stand, false));
        }

        [Test]
        public void Winged_run_keeps_the_run_motion_but_holds_step_0()
        {
            Assert.AreEqual(MotionSpec.RunMotion, WingPose.Motion(MotionSpec.RunMotion, true), "b19 có cánh vẫn G = 1");
            Assert.AreEqual(new List<int> { NativeRunTable[1][0] }, new List<int>(WingPose.Steps(MotionSpec.RunMotion, MotionSpec.RunSteps, true)));
            Assert.AreSame(MotionSpec.RunSteps, WingPose.Steps(MotionSpec.RunMotion, MotionSpec.RunSteps, false));
        }

        [Test]
        public void Other_motions_do_not_change_with_wings()
        {
            foreach (int motion in new[] { MotionSpec.SlashMotion, MotionSpec.JumpMotion, MotionSpec.FallMotion, MotionSpec.LadderMotion })
            {
                Assert.AreEqual(motion, WingPose.Motion(motion, true));
                Assert.AreSame(MotionSpec.AttackSteps, WingPose.Steps(motion, MotionSpec.AttackSteps, true));
            }
        }

        [Test]
        public void Vs_copy_runs_the_wing_table_from_row_0()
        {
            var flat = new List<int>(NativeWingTable[0]) { NativeWingTable[1][0] };
            Assert.AreEqual(flat, new List<int>(WingSpec.CopySteps), "sqci.g() chép G và m, hàng về 0: {0,0,0} rồi giữ 1");
            Assert.AreEqual(MotionSpec.JumpMotion, WingSpec.StandMotion);
        }
    }
}
