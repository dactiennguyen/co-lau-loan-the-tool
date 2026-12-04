using System.Linq;
using Games.Core.Art;
using Games.Core.Players;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    public class StaticReaMapTests
    {
        [Test]
        public void Other_player_leaving_a_ladder_shows_ladder_frame_0_for_one_tick_then_stands()
        {
            Assert.AreEqual(MotionSpec.LadderMotion, PlayerTrack.Motion(PlayerTrackSpec.LeaveLadder));
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, PlayerTrack.Steps(PlayerTrackSpec.LeaveLadder));
            int ticks = 0, last = PlayerTrackSpec.LadderMove;
            int[] shown = new int[4];
            int[] sampled = { PlayerTrackSpec.LeaveLadder, PlayerTrackSpec.LeaveLadder, PlayerTrackSpec.LeaveLadder, PlayerTrackSpec.Run };
            for (int t = 0; t < 4; t++)
            {
                shown[t] = PlayerTrack.Shown(sampled[t], ref ticks, last);
                last = sampled[t];
            }
            CollectionAssert.AreEqual(new[] { PlayerTrackSpec.LeaveLadder, PlayerTrackSpec.Stand, PlayerTrackSpec.Stand, PlayerTrackSpec.Run }, shown);
        }

        [Test]
        public void Other_player_entering_view_in_state_3_gets_no_extra_ladder_tick()
        {
            int ticks = 0, last = -1;
            int[] shown = new int[3];
            for (int t = 0; t < 3; t++)
            {
                shown[t] = PlayerTrack.Shown(PlayerTrackSpec.LeaveLadder, ref ticks, last);
                last = PlayerTrackSpec.LeaveLadder;
            }
            CollectionAssert.AreEqual(new[] { PlayerTrackSpec.LeaveLadder, PlayerTrackSpec.Stand, PlayerTrackSpec.Stand }, shown);
        }

        [Test]
        public void Waiting_label_row_is_the_libgdx_label_height_of_chelthm18()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                HudWindows.SkillWait.Open(root.transform, () => "", r => { });
                RectTransform[] all = root.GetComponentsInChildren<RectTransform>(true);
                RectTransform label = all.First(t => t.name == "Label");
                RectTransform spinner = all.First(t => t.name == "Spinner");
                RectTransform box = all.First(t => t.name == "Box");
                float unit = spinner.rect.height / HudSkillTabSpec.Wait.Spinner;
                Assert.AreEqual(20f, label.rect.height / unit, 0.01f);
                Assert.AreEqual(10 + 6 + 45 + 12 + 20 + 6 + 10, box.rect.height / unit, 0.01f);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
