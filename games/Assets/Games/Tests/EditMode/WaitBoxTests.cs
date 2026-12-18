using System.Linq;
using Games.Core.Art;
using Games.UI.Screens;
using Games.UI;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>Hộp chờ <see cref="UiWait"/> (<c>com.g.e.sqjk</c>) và vòng quay <c>com.g.t.sqbt</c>: docs/app/loading-screen.md#vòng-quay.</summary>
    public class WaitBoxTests
    {
        [Test]
        public void Spinner_head_starts_at_the_top_and_walks_clockwise_every_0_04_s()
        {
            var s = new WaitSpinner();
            // sqbt.draw: sao i ở ô floorMod(d + i − 3, 9), bước hình h[i] = {0, 0, 1, 2}; d = 0 thì sao đầu (to nhất) ở đỉnh.
            Assert.AreEqual((0, -15, 2), s.Piece(3));
            Assert.AreEqual((-10, -12, 1), s.Piece(2));
            Assert.AreEqual((-15, -3, 0), s.Piece(1));
            Assert.AreEqual((-13, 7, 0), s.Piece(0));
            s.Advance(0.03f);
            Assert.AreEqual(0, s.Index);
            s.Advance(0.01f);
            Assert.AreEqual(1, s.Index, "act: d = (d + 1) % 9 mỗi 0,04 s");
            Assert.AreEqual((9, -12, 2), s.Piece(3), "theo chiều kim đồng hồ trên màn");
        }

        [Test]
        public void Wait_box_has_four_9212_stars_and_keeps_one_dialog()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                UiWait w = UiWait.Show(root.transform, "Đang kết nối máy chủ...");
                Assert.AreSame(w, UiWait.Show(root.transform, "Vui lòng chờ..."), "một hộp dùng chung như sqjk.m");
                Assert.AreEqual("Vui lòng chờ...", w.Message);
                Assume.That(BattleArt.Load() != null && BattleArt.Load().Fx(WaitSpinnerSpec.Sheet) != null, "thiếu tấm 9212");
                Assert.AreEqual(4, w.Spinner.Cast<Transform>().Count(t => t.name.StartsWith("Star ")));
            }
            finally
            {
                UiWait.Hide();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void An_own_box_outlives_the_shared_one_and_takes_one_button()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                UiWait own = UiWait.Own(root.transform, "Mất kết nối, đang kết nối lại...");
                UiWait.Show(root.transform);
                UiWait.Hide(); // màn bản đồ dựng lại, hộp NPC có trả lời...
                Assert.IsTrue(own != null);
                int clicks = 0;
                own.AddButton("Về đăng nhập", () => clicks++);
                own.AddButton("Về đăng nhập", () => clicks++);
                UnityEngine.UI.Button button = own.GetComponentsInChildren<UnityEngine.UI.Button>().Single();
                button.onClick.Invoke();
                Assert.AreEqual(1, clicks);
            }
            finally
            {
                UiWait.Hide();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void Waiting_box_draws_four_9212_stars()
        {
            var root = new GameObject("root", typeof(RectTransform));
            try
            {
                SelfWindow.SkillWait w = SelfWindow.SkillWait.Open(root.transform, () => "", r => { });
                Assume.That(BattleArt.Load() != null && BattleArt.Load().Fx(WaitSpinnerSpec.Sheet) != null);
                Transform spinner = root.GetComponentsInChildren<RectTransform>(true).First(t => t.name == "Spinner");
                Assert.AreEqual(4, spinner.Cast<Transform>().Count(t => t.name.StartsWith("Star ")));
                Assert.AreEqual(0, w.Spinner.Index);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
