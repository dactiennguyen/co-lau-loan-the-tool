using System.Collections.Generic;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using MilestoneSpec = Games.UI.Specs.HudCheckinSpec.Milestone;

namespace Games.Tests
{
    /// <summary>
    /// Phúc lợi cập nhật tại chỗ khi bảng của server đổi (<c>WelfareWindow.Bind</c>): tab, chỗ cuộn dọc của trang, chỗ cuộn ngang của
    /// hàng thẻ và mọi node không đổi giữ nguyên; chỉ ô, nút, thẻ có thứ vẽ đổi dựng lại ở đúng chỗ. Cả ngang và dọc.
    /// </summary>
    public class WelfareWindowTests
    {
        sealed class Handler : IWelfareHandler
        {
            public void Opened() { }
            public string CheckIn() => "";
            public string Claim(int part, uint id) => "";
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Check_in_page_updates_in_place(bool portrait)
        {
            Run(portrait, (hud, win) =>
            {
                Transform page = Find(win, "Page");
                ScrollRect scroll = Find(page, "Scroll").GetComponent<ScrollRect>();
                scroll.content.anchoredPosition = new Vector2(0, 30);
                GameObject chest = Find(page, "Chest").gameObject, summary = Find(page, "Summary").gameObject;
                GameObject reward0 = Find(page, "Reward 0").gameObject, button = Find(page, L.T("welfare.checkin.button")).gameObject;
                int buttonAt = button.transform.GetSiblingIndex();

                hud.State.Welfare.Box.Answered();
                WelfareView.Apply(hud.State, NetWelfareTests.Sample(true), 0);
                hud.WelfareUpdated();

                Assert.AreSame(page, Find(win, "Page"));
                Assert.AreSame(scroll, Find(page, "Scroll").GetComponent<ScrollRect>(), "giữ phần cuộn");
                Assert.AreEqual(30, scroll.content.anchoredPosition.y, 1e-3f, "giữ chỗ cuộn dọc");
                Assert.IsTrue(chest != null && summary != null, "node không đổi giữ nguyên");
                Assert.IsTrue(button == null, "nút Điểm danh đổi chữ: dựng lại");
                Transform done = Find(page, L.T("welfare.checkin.done"));
                Assert.IsNotNull(done);
                Assert.AreEqual(buttonAt, done.GetSiblingIndex(), "nút mới ở đúng chỗ nút cũ");
                Assert.IsTrue(reward0 != null, "ô quà cùng quà giữ nguyên (bảng mới, cùng giá trị)");
                Assert.IsFalse(Find(win, "Dot").gameObject.activeSelf, "chấm đỏ theo WelfareDots");
            });
        }

        [Test]
        public void Month_gift_box_wraps_after_seven_cells()
        {
            Assert.AreEqual(new Vector2(156, 20), MilestoneSpec.CellAt(0, 1));
            Assert.AreEqual(new Vector2(131, 20), MilestoneSpec.CellAt(0, 2));
            Assert.AreEqual(122, MilestoneSpec.PaneH(7), "một hàng như game gốc");
            Assert.AreEqual(new Vector2(156, 70), MilestoneSpec.CellAt(7, 8), "ô thứ tám xuống hàng hai, canh giữa");
            for (int i = 0; i < 21; i++)
            {
                Vector2 at = MilestoneSpec.CellAt(i, 21);
                Assert.IsTrue(at.x >= 0 && at.x + MilestoneSpec.Cell <= MilestoneSpec.LabelW && at.y + MilestoneSpec.Cell <= MilestoneSpec.LabelTop(21), "ô " + i);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Tapping_a_month_chest_shows_its_gifts(bool portrait)
        {
            Run(portrait, (hud, win) =>
            {
                Press(Find(win, "Mark Hit 28"));
                Transform box = Find(win, WelfareWindow.MilestoneName);
                Assert.IsNotNull(box, "hộp quà mốc mở trong cửa sổ Phúc lợi");
                Assert.AreEqual("Mốc 28 ngày", Find(box, "Title").GetComponent<Text>().text);
                Assert.AreEqual("Tự nhận khi điểm danh đủ 28 ngày trong tháng", Find(box, "State").GetComponent<Text>().text);
                Assert.IsNotNull(Find(box, "Reward 1"), "mốc 28 ngày có hai món");
                Assert.IsNull(Find(box, "Reward 2"));
                Press(Find(box, "Reward Hit 0"));
                Assert.IsNotNull(Find(win, ItemInfoWindow.PopupName), "chạm ô quà xem chi tiết món");
                Object.DestroyImmediate(box.gameObject);

                Press(Find(win, "Mark Hit 7"));
                box = Find(win, WelfareWindow.MilestoneName);
                Assert.AreEqual("Đã nhận", Find(box, "State").GetComponent<Text>().text);
                Object.DestroyImmediate(box.gameObject);

                WelfareView.Apply(hud.State, null, 0);
                Press(Find(win, "Mark Hit 28"));
                Assert.IsNull(Find(win, WelfareWindow.MilestoneName), "chưa có bảng của server: không mở");
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Online_page_keeps_cards_and_buttons_that_did_not_change(bool portrait)
        {
            Run(portrait, (hud, win) =>
            {
                Press(Find(win, L.T("welfare.tab.online")));
                Transform page = Find(win, "Page");
                Transform levelRow = Find(page, "LevelUpCards");
                RectTransform rowContent = (RectTransform)levelRow.GetChild(0);
                rowContent.anchoredPosition = new Vector2(-12, 0);
                List<Transform> claims = All(page, L.T("welfare.button.claim"));
                Assert.AreEqual(2, claims.Count);
                GameObject card0 = Find(levelRow, "Card 0").gameObject;
                Text progress = Find(page, "Online Progress").GetComponent<Text>();

                WelfareInfo info = NetWelfareTests.Sample(false);
                info.Parts.Find(p => p.Part == WelfareMessages.Online).Progress = 95;
                WelfareView.Apply(hud.State, info, WelfareMessages.DotCheckIn);
                hud.WelfareUpdated();

                Assert.AreSame(progress, Find(page, "Online Progress").GetComponent<Text>(), "chữ tiến độ cập nhật tại chỗ");
                StringAssert.Contains("95", progress.text);
                Assert.IsTrue(card0 != null, "thẻ mốc không đổi giữ nguyên");
                Assert.AreSame(levelRow, Find(page, "LevelUpCards"), "hàng thẻ giữ nguyên");
                Assert.AreEqual(-12, rowContent.anchoredPosition.x, 1e-3f, "giữ chỗ cuộn ngang");
                Assert.IsTrue(claims[0] != null && claims[1] != null, "nút Nhận quà không đổi giữ nguyên");
                Assert.AreEqual(L.T("welfare.title.online"), Find(win, "Title").GetComponent<Text>().text, "giữ tab Online");
            });
        }

        static void Run(bool portrait, System.Action<WorldHud, Transform> body)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null) { WelfareHandler = new Handler() };
                WelfareView.Apply(hud.State, NetWelfareTests.Sample(false), WelfareMessages.DotCheckIn);
                Assert.IsTrue(hud.Open("welfare"));
                body(hud, Find(root.transform, "Welfare"));
            }
            finally
            {
                StageSize.ScreenOverride = old;
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static void Press(Transform t)
        {
            Assert.IsNotNull(t, "không thấy nút");
            Button b = t.GetComponent<Button>();
            Assert.IsNotNull(b, t.name + " không phải nút");
            b.onClick.Invoke();
        }

        static Transform Find(Transform t, string name)
        {
            if (t == null) return null;
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform f)
                    return f;
            return null;
        }

        static List<Transform> All(Transform t, string name, List<Transform> into = null)
        {
            into = into ?? new List<Transform>();
            if (t.name == name) into.Add(t);
            foreach (Transform c in t) All(c, name, into);
            return into;
        }
    }
}
