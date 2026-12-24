using System.Collections.Generic;
using Games.Core.Lucky;
using Games.Core.Referral;
using Games.Core.Spend;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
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

        static SpendInfo SpendEvent(params int[] status) => SpendEventFrom(1, status);

        static SpendInfo SpendEventFrom(uint firstId, params int[] status)
        {
            var rows = new List<SpendMilestone>();
            for (int i = 0; i < status.Length; i++)
                rows.Add(new SpendMilestone(firstId + (uint)i, (uint)(100 * (i + 1)), status[i], new[] { new LuckyCard(40, "Xu", 1_000, true) }));
            return new SpendInfo(SpendEventState.Running, 1_796_180_400_000, 1_796_785_200_000, 250, "Ghi chú của đợt", rows);
        }

        // docs/app/hud-windows.md#tab-mốc-tiêu
        [TestCase(false)]
        [TestCase(true)]
        public void Spend_tab_shows_only_while_the_server_has_an_event(bool portrait)
        {
            Run(portrait, (hud, _) =>
            {
                string name = L.T("welfare.tab.spend");
                Assert.IsFalse(Find(hud.Windows.CurrentRoot, name).gameObject.activeSelf, "chưa có đợt");

                hud.State.Spend.Set(SpendEvent(2, 1, 0));
                hud.WelfareUpdated();
                Transform win = hud.Windows.CurrentRoot;
                Assert.IsTrue(Find(win, name).gameObject.activeSelf);
                Assert.IsTrue(Find(win, "Spend Dot").gameObject.activeSelf, "có mốc nhận được");
                Assert.IsNotNull(Find(win, "Summary"), "vẫn ở tab Điểm danh");

                Press(Find(win, name));
                Assert.IsNotNull(Find(Find(win, "SpendCards"), "Card 2"));
                hud.State.Spend.Set(SpendEvent(2, 2, 0));
                hud.WelfareUpdated();
                Assert.IsFalse(Find(win, "Spend Dot").gameObject.activeSelf, "đã nhận hết");
                Assert.IsNotNull(Find(win, "SpendNote"), "vẫn ở tab Mốc tiêu");

                hud.State.Spend.Set(SpendInfo.Off);
                hud.WelfareUpdated();
                win = hud.Windows.CurrentRoot;
                Assert.IsFalse(Find(win, name).gameObject.activeSelf, "hết đợt");
                Assert.IsNotNull(Find(win, "Summary"), "về tab Điểm danh");
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Each_milestone_has_its_own_button_and_the_top_one_claims_all(bool portrait)
        {
            Run(portrait, (hud, _) =>
            {
                var sent = new List<uint>();
                hud.SpendHandler = id => { sent.Add(id); return ""; };
                hud.State.Spend.Set(SpendEvent(1, 1, 0));
                hud.WelfareUpdated();
                Transform win = hud.Windows.CurrentRoot;
                Press(Find(win, L.T("welfare.tab.spend")));
                RectTransform row = (RectTransform)Find(win, "SpendCards").GetChild(0);
                row.anchoredPosition = new Vector2(-12, 0);
                Transform Claim(int card) => Find(Find(win, "Card " + card), L.T("spend.text.claim"));
                Assert.IsNull(Claim(2), "chưa đủ Kim: không có nút");
                Press(Claim(1));
                Press(Claim(0));
                CollectionAssert.AreEqual(new[] { 2u }, sent, "đang chờ trả lời thì không gửi nữa");

                hud.State.Welfare.Box.Answered(WelfareBox.SpendPart);
                hud.State.Spend.Set(SpendEvent(1, 2, 0));
                hud.WelfareUpdated();
                Assert.AreSame(row, Find(win, "SpendCards").GetChild(0));
                Assert.AreEqual(-12, row.anchoredPosition.x, 1e-3f, "giữ chỗ cuộn ngang");
                Assert.IsNull(Claim(1), "đã nhận");
                Assert.IsNotNull(Claim(0));

                hud.State.Spend.Set(SpendEvent(1, 1, 1));
                hud.WelfareUpdated();
                Press(Find(win, L.T("welfare.button.claim_all")));
                CollectionAssert.AreEqual(new[] { 2u, SpendMessages.All }, sent);

                // Đợt mới cùng số Kim, cùng quà, khác mã mốc: nút của thẻ gửi mã mới.
                hud.State.Welfare.Box.Answered(WelfareBox.SpendPart);
                hud.State.Spend.Set(SpendEventFrom(11, 1, 1, 1));
                hud.WelfareUpdated();
                Press(Claim(0));
                CollectionAssert.AreEqual(new[] { 2u, SpendMessages.All, 11u }, sent);

                Press(Find(Find(win, "Card 2"), "Reward Hit 0"));
                Assert.IsNotNull(Find(win, ItemInfoWindow.PopupName), "chạm ô quà xem chi tiết món");
            });
        }

        static SpendInfo TopupEvent(params int[] status)
        {
            var rows = new List<SpendMilestone>();
            for (int i = 0; i < status.Length; i++)
                rows.Add(new SpendMilestone((uint)i + 1, (uint)(100_000 * (i + 1)), status[i], new[] { new LuckyCard(42, "Kim", 10, true) }));
            return new SpendInfo(SpendEventState.Running, 1_796_180_400_000, 1_796_785_200_000, 250_000, "Ghi chú đợt nạp", rows);
        }

        // docs/app/hud-windows.md#tab-mốc-nạp
        [TestCase(false)]
        [TestCase(true)]
        public void Topup_tab_shows_before_spend_only_while_the_server_has_an_event(bool portrait)
        {
            Run(portrait, (hud, _) =>
            {
                string name = L.T("welfare.tab.topup");
                Assert.IsFalse(Find(hud.Windows.CurrentRoot, name).gameObject.activeSelf, "chưa có đợt");
                hud.State.Welfare.Dots = 0;
                Assert.IsFalse(hud.State.WelfareButtonDot, "đã điểm danh, chưa có đợt");

                hud.State.Spend.Set(SpendEvent(2, 2, 0));
                hud.State.Topup.Set(TopupEvent(2, 1, 0));
                hud.WelfareUpdated();
                Transform win = hud.Windows.CurrentRoot;
                Assert.IsTrue(Find(win, name).gameObject.activeSelf);
                Vector2 topupAt = ((RectTransform)Find(win, name)).anchoredPosition, spendAt = ((RectTransform)Find(win, L.T("welfare.tab.spend"))).anchoredPosition;
                Assert.IsTrue(topupAt.y > spendAt.y + 1 || Mathf.Abs(topupAt.y - spendAt.y) < 1 && topupAt.x < spendAt.x, "Mốc nạp đứng ngay trước Mốc tiêu");
                Assert.AreEqual((true, false), (Find(win, "Topup Dot").gameObject.activeSelf, Find(win, "Spend Dot").gameObject.activeSelf), "chấm riêng từng tab");
                Assert.IsTrue(hud.State.WelfareButtonDot, "Mốc nạp có quà: nút Phúc lợi có chấm");
                Assert.IsNotNull(Find(win, "Summary"), "vẫn ở tab Điểm danh");

                Press(Find(win, name));
                Assert.AreEqual(L.T("welfare.title.topup"), Find(win, "Title").GetComponent<Text>().text);
                Assert.IsNotNull(Find(Find(win, "TopupCards"), "Card 2"));
                Assert.IsNull(Find(win, "SpendCards"));
                foreach (string text in new[] { "Mốc nạp:", "Đã nạp 250.000 đ", "200.000 đ", "Còn 50.000 đ tới mốc 300.000 đ", "Ghi chú đợt nạp" })
                    Assert.IsTrue(HasText(win, text), "thiếu chữ " + text);
                hud.State.Topup.Set(TopupEvent(2, 2, 0));
                hud.WelfareUpdated();
                Assert.IsFalse(Find(win, "Topup Dot").gameObject.activeSelf, "đã nhận hết");
                Assert.IsFalse(hud.State.WelfareButtonDot);
                Assert.IsNotNull(Find(win, "TopupNote"), "vẫn ở tab Mốc nạp");

                hud.State.Topup.Set(SpendInfo.Off);
                hud.WelfareUpdated();
                win = hud.Windows.CurrentRoot;
                Assert.IsFalse(Find(win, name).gameObject.activeSelf, "hết đợt");
                Assert.IsTrue(Find(win, L.T("welfare.tab.spend")).gameObject.activeSelf, "Mốc tiêu còn");
                Assert.IsNotNull(Find(win, "Summary"), "về tab Điểm danh");
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Topup_claims_go_to_the_topup_handler_once(bool portrait)
        {
            Run(portrait, (hud, _) =>
            {
                var topup = new List<uint>();
                var spend = new List<uint>();
                hud.TopupHandler = id => { topup.Add(id); return ""; };
                hud.SpendHandler = id => { spend.Add(id); return ""; };
                hud.State.Topup.Set(TopupEvent(1, 1, 0));
                hud.State.Spend.Set(SpendEvent(1, 0));
                hud.WelfareUpdated();
                Transform win = hud.Windows.CurrentRoot;
                Press(Find(win, L.T("welfare.tab.topup")));
                RectTransform row = (RectTransform)Find(win, "TopupCards").GetChild(0);
                row.anchoredPosition = new Vector2(-12, 0);
                Transform Claim(int card) => Find(Find(win, "Card " + card), L.T("spend.text.claim"));
                Assert.IsNull(Claim(2), "chưa đủ tiền: không có nút");
                Press(Claim(1));
                Press(Claim(0));
                CollectionAssert.AreEqual(new[] { 2u }, topup, "đang chờ trả lời thì không gửi nữa");

                // Mốc tiêu chờ riêng: Mốc nạp đang chờ không chặn nút của Mốc tiêu.
                Press(Find(win, L.T("welfare.tab.spend")));
                Press(Find(Find(win, "Card 0"), L.T("spend.text.claim")));
                CollectionAssert.AreEqual(new[] { 1u }, spend);

                Press(Find(win, L.T("welfare.tab.topup")));
                hud.State.Welfare.Box.Answered(WelfareBox.TopupPart);
                hud.State.Topup.Set(TopupEvent(1, 1, 1));
                hud.WelfareUpdated();
                Press(Find(win, L.T("welfare.button.claim_all")));
                CollectionAssert.AreEqual(new[] { 2u, SpendMessages.All }, topup);
                Assert.AreEqual(1, spend.Count);

                hud.State.Welfare.Box.Answered(WelfareBox.TopupPart);
                row = (RectTransform)Find(win, "TopupCards").GetChild(0);
                row.anchoredPosition = new Vector2(-12, 0);
                hud.State.Topup.Set(TopupEvent(2, 2, 1));
                hud.WelfareUpdated();
                Assert.AreSame(row, Find(win, "TopupCards").GetChild(0), "cập nhật tại chỗ");
                Assert.AreEqual(-12, row.anchoredPosition.x, 1e-3f, "giữ chỗ cuộn ngang");
                Assert.IsNull(Claim(1), "đã nhận");
                Assert.IsNotNull(Claim(2));
            });
        }

        static bool HasText(Transform t, string text)
        {
            foreach (Text x in t.GetComponentsInChildren<Text>(true))
                if (x.text == text) return true;
            return false;
        }

        // docs/app/hud-windows.md#tab-giới-thiệu
        [TestCase(false)]
        [TestCase(true)]
        public void Referral_tab_asks_enters_a_code_and_lists_friends(bool portrait)
        {
            Run(portrait, (hud, _) =>
            {
                var sent = new List<string>();
                hud.ReferralHandler = code => { sent.Add(code ?? "?"); return ""; };
                string name = L.T("welfare.tab.referral");
                Assert.IsFalse(Find(hud.Windows.CurrentRoot, name).gameObject.activeSelf, "server chưa mở");

                hud.State.Referral.Set(true, null);
                hud.WelfareUpdated();
                Transform win = hud.Windows.CurrentRoot;
                Press(Find(win, name));
                CollectionAssert.AreEqual(new[] { "?" }, sent);
                hud.State.Referral.Set(true, new ReferralInfo { Percent = 10, Code = "KTRMQB" });
                hud.WelfareUpdated();
                Assert.IsNotNull(Find(win, "Empty"));

                InputField input = Find(win, "Code Input").GetComponent<InputField>();
                string typed = "";
                foreach (char c in " h1nk-jmbz")
                    if (input.onValidateInput(typed, typed.Length, c) is var ok && ok != '\0') typed += ok;
                Assert.AreEqual("HNKJMB", typed, "chỉ nhận chữ cái, đổi thành in hoa, đủ 6 thì thôi");
                input.text = "hnkjmb";
                hud.State.Welfare.Dots = 0;
                hud.WelfareUpdated();
                Press(Find(win, L.T("common.button.confirm")));
                Press(Find(win, L.T("common.button.confirm")));
                CollectionAssert.AreEqual(new[] { "?", "HNKJMB" }, sent, "bấm hai lần chỉ gửi một");
                hud.State.Referral.Set(true, new ReferralInfo { Percent = 10, Code = "KTRMQB" });
                hud.WelfareUpdated();
                Assert.AreEqual("HNKJMB", Find(win, "Code Input").GetComponent<InputField>().text, "mã sai: chữ đã gõ còn để sửa");

                hud.State.Referral.Set(true, new ReferralInfo
                {
                    Percent = 10, Code = "KTRMQB", Inviter = "Lữ Bố", Invited = 1, Kim = 20, Friends = new[] { new ReferralFriend("abc", 3, 20) },
                });
                hud.WelfareUpdated();
                Assert.IsNull(Find(win, "Code Input"), "đã nhập");
                Assert.AreEqual("Lữ Bố", Find(win, "Inviter").GetComponent<Text>().text);
                foreach ((uint left, string text) in new[] { (3u, "3 ngày"), (0u, "hết thời hạn") })
                {
                    hud.State.Referral.Set(true, new ReferralInfo
                    {
                        Percent = 10, InviteePercent = 5, Days = 30, DaysLeft = left, Inviter = "Lữ Bố", Friends = new[] { new ReferralFriend("abc", 3, 20) },
                    });
                    hud.WelfareUpdated();
                    StringAssert.Contains(text, Find(win, "Bonus").GetComponent<Text>().text);
                }
                Assert.AreEqual("abc", Find(Find(win, "Friend 0"), "Name").GetComponent<Text>().text);

                sent.Clear();
                hud.State.Referral.Set(true, null);
                hud.WelfareUpdated();
                CollectionAssert.AreEqual(new[] { "?" }, sent, "nối lại khi tab đang mở: hỏi lại");

                hud.State.Referral.Set(false, null);
                hud.WelfareUpdated();
                win = hud.Windows.CurrentRoot;
                Assert.IsFalse(Find(win, name).gameObject.activeSelf);
                Assert.IsNotNull(Find(win, "Summary"), "về tab Điểm danh");
            });
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Each_tab_has_the_dot_of_its_own_gifts(bool portrait)
        {
            Run(portrait, (hud, win) =>
            {
                (bool online, bool checkIn) Dots() => (Find(win, "Online Dot").gameObject.activeSelf, Find(win, "Dot").gameObject.activeSelf);
                Assert.AreEqual((false, true), Dots());
                hud.State.Welfare.Dots = WelfareMessages.DotLevel;
                hud.WelfareUpdated();
                Assert.AreEqual((true, false), Dots(), "điểm danh rồi, còn quà thăng cấp");
                hud.State.Welfare.Dots = 0;
                hud.WelfareUpdated();
                Assert.AreEqual((false, false), Dots());
            });
        }

        [Test]
        public void Dots_blink_between_full_and_faint()
        {
            const float period = HudWelfareSpec.DotBlink.Period;
            Assert.AreEqual(1, WelfareWindow.DotAlpha(0), 1e-3f);
            Assert.AreEqual(HudWelfareSpec.DotBlink.MinAlpha, WelfareWindow.DotAlpha(period / 2), 1e-3f);
            Assert.AreEqual(1, WelfareWindow.DotAlpha(period), 1e-3f);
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
