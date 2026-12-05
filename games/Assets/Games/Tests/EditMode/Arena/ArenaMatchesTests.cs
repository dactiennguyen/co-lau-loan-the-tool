using System;
using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Common;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>
    /// Cửa sổ "Trận đang diễn ra" trên một HUD thật (game-server/docs/rules/arena.md#xem-trận; <c>com.g.m.sqa</c>): chỉ mở khi server
    /// mở, dòng có tên, cấp, số người xem, giờ đã đánh tự đếm, trận mới / trận hết, chữ trống, chạm dòng gửi WatchStart, Làm mới, đóng (cả khi bị huỷ từ ngoài).
    /// </summary>
    public class ArenaMatchesTests
    {
        sealed class FakeWatch : IArenaWatch
        {
            public readonly List<string> Calls = new List<string>();
#pragma warning disable 67
            public event Action<bool, IReadOnlyList<ArenaMatch>> Listed;
            public event Action<ArenaMatch> Changed;
            public event Action<ulong> Removed;
#pragma warning restore 67

            public bool Refresh()
            {
                Calls.Add("refresh");
                return true;
            }

            public bool Close()
            {
                Calls.Add("close");
                return true;
            }

            public bool Watch(ulong id)
            {
                Calls.Add("watch " + id);
                return true;
            }
        }

        static ArenaMatch M(ulong id, uint secs, int viewers) => new ArenaMatch
        {
            Id = id, AId = 1, AName = "akaito", ALevel = 105, BId = 2, BName = "mania4", BLevel = 121, Seconds = secs, Viewers = viewers,
        };

        [Test]
        public void Portrait_width_fits_the_stage_like_sqau()
        {
            Assert.AreEqual(480, HudArenaMatchesSpec.WidthFor(false, 500), "ngang giữ e = 480");
            Assert.AreEqual(460, HudArenaMatchesSpec.WidthFor(true, 500), "dọc: min(480, 500 − 20 − 20)");
            Assert.AreEqual(480, HudArenaMatchesSpec.WidthFor(true, 600), "stage rộng thì không thu");
        }

        [Test]
        public void The_window_lists_live_matches_and_sends_watch_refresh_close()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                hud.Show(new CharacterRecord { name = "Tôi", level = 20 }, null);
                var watch = new FakeWatch();
                hud.ArenaWatch = watch;
                long now = 50_000;
                hud.ArenaMatchesWindow.NowMs = () => now;

                hud.ArenaMatchesListed(false, new[] { M(7, 124, 3) });
                Assert.IsNull(Find(canvas.transform, "Arena Matches"), "trả lời Làm mới không mở cửa sổ");
                hud.ArenaMatchChanged(M(7, 124, 3));
                Assert.IsNull(Find(canvas.transform, "Arena Matches"));

                hud.ArenaMatchesListed(true, new[] { M(7, 124, 3) });
                Transform win = Find(canvas.transform, "Arena Matches");
                Assert.IsNotNull(win);
                Assert.AreEqual("Trận đang diễn ra", Find(win, "Title").GetComponent<Text>().text);
                Assert.AreEqual("Chạm một trận để xem", Find(win, "Hint").GetComponent<Text>().text);
                Transform row = Find(win, "Match 7");
                Assert.IsNotNull(row);
                Assert.AreEqual("akaito", Find(row, "Name A").GetComponent<Text>().text);
                Assert.AreEqual("cấp 121", Find(row, "Level B").GetComponent<Text>().text);
                Assert.AreEqual("3", Find(row, "Viewers").GetComponent<Text>().text);
                Text clock = Find(row, "Clock").GetComponent<Text>();
                Assert.AreEqual("02:04", clock.text);
                Assert.IsNull(Find(row, "No Skills"));

                now += 2_000;
                win.GetComponent<ArenaMatchClock>().Step(1.1f);
                Assert.AreEqual("02:06", clock.text, "giờ đã đánh tự đếm");

                var noSkills = M(9, 0, 0);
                noSkills.NoSkills = true;
                hud.ArenaMatchChanged(noSkills);
                Assert.IsNotNull(Find(win, "Match 9"));
                Assert.IsNotNull(Find(Find(win, "Match 9"), "No Skills"));
                hud.ArenaMatchRemoved(7);
                Assert.IsNull(Find(win, "Match 7"));

                Find(win, "Match 9").GetComponent<Button>().onClick.Invoke();
                Find(win, "Làm mới").GetComponent<Button>().onClick.Invoke();
                CollectionAssert.AreEqual(new[] { "watch 9", "refresh" }, watch.Calls);

                hud.ArenaMatchRemoved(9);
                Assert.AreEqual("Chưa có trận nào đang diễn ra.", Find(win, "Empty").GetComponent<Text>().text);
                Assert.IsNotNull(Find(win, "Empty Art"));

                hud.CloseArenaMatches();
                Assert.IsNull(Find(canvas.transform, "Arena Matches"));
                Assert.AreEqual("close", watch.Calls[watch.Calls.Count - 1]);
                hud.CloseArenaMatches();
                Assert.AreEqual(3, watch.Calls.Count, "đã đóng thì không gửi lại");

                // Cửa sổ bị huỷ từ ngoài (HUD dựng lại): vẫn báo server thôi gửi, mở lại được.
                hud.ArenaMatchesListed(true, new[] { M(7, 124, 3) });
                Object.DestroyImmediate(Find(canvas.transform, "Arena Matches").gameObject);
                Assert.AreEqual(4, watch.Calls.Count);
                Assert.AreEqual("close", watch.Calls[3]);
                Assert.IsFalse(hud.ArenaMatchesWindow.IsOpen);
                hud.ArenaMatchesListed(true, new[] { M(7, 124, 3) });
                Assert.IsNotNull(Find(canvas.transform, "Arena Matches"));
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }
    }
}
