using System.Collections.Generic;
using System.Linq;
using Games.Core.Items;
using Games.Core.PinLock;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Khoá đồ (docs/app/hud-windows.md#khoá-đồ): nút ở Hành trang và Kho đồ, hộp nhập mã, hỏi mã khi server chặn một việc.</summary>
    public class PinLockTests
    {
        sealed class Handler : IPinLockHandler, IStashHandler
        {
            public readonly List<string> Sent = new List<string>();
            public bool Waiting => false;
            public string Do(PinLockOp op, params string[] texts) => Add($"{op} {string.Join(" ", texts)}".TrimEnd());
            public string Deposit(ItemStack it, int bagSlot, int quantity) => Add($"deposit {it.ItemId} {bagSlot} {quantity}");
            public string Withdraw(ItemStack it, int stashSlot, int quantity) => Add($"withdraw {it.ItemId} {stashSlot} {quantity}");
            public string Sort() => Add("sort");

            string Add(string what)
            {
                Sent.Add(what);
                return "";
            }
        }

        static void Type(Transform win, string text) => Find(win, "PinLock").GetComponent<PinLockBox>().Typed(text);

        static string Shown(Transform win) => Find(win, "PinLock").GetComponent<PinLockBox>().Shown;

        static PinLockState Lock(PinLockKind kind, string email = "te•••@gmail.com") => new PinLockState
            { Kind = kind, Email = email, OpenUntil = kind == PinLockKind.Open ? GameClock.UtcNowMs + 3_600_000 : 0 };

        [TestCase("self", true)]
        [TestCase("self", false)]
        [TestCase("stash", true)]
        [TestCase("stash", false)]
        public void The_lock_button_sits_before_sort_and_only_with_a_server_that_has_the_lock(string window, bool portrait)
        {
            Run(window, portrait, (hud, win, sent) =>
            {
                PinLockRow row = win.GetComponentInChildren<PinLockRow>();
                Transform line = Find(win, "PinLockRow");
                Assert.IsFalse(line.gameObject.activeSelf);
                foreach ((PinLockKind kind, string label) in new[] { (PinLockKind.Unset, "set"), (PinLockKind.Locked, "unlock"), (PinLockKind.Open, "set") })
                {
                    hud.State.PinLock = Lock(kind);
                    row.Update();
                    Assert.IsTrue(line.gameObject.activeSelf);
                    Assert.AreEqual(L.T("pinlock.button." + label), Find(line, "PinLockButton").GetComponentInChildren<Text>().text);
                }
                hud.State.PinLock.OpenUntil = GameClock.UtcNowMs - 1;
                row.Update();
                Assert.AreEqual(L.T("pinlock.button.unlock"), Find(line, "PinLockButton").GetComponentInChildren<Text>().text, "hết giờ thì tự khoá dù server chưa báo");
            });
        }

        [Test]
        public void The_button_keeps_clear_of_the_money_boxes_and_the_sort_button()
        {
            foreach (Rect sort in new[]
                { HudSelfSpec.Bag.SortButton, HudSelfSpec.Portrait.Bag.SortButton, HudStashSpec.Layout.Landscape.Sort, HudStashSpec.Layout.Portrait.Sort })
            {
                Rect button = HudPinLockSpec.Row.Button(sort);
                Assert.AreEqual((sort.y, sort.height), (button.y, button.height));
                Assert.Less(button.xMax, sort.x);
            }
            Assert.Greater(HudPinLockSpec.Row.Button(HudSelfSpec.Bag.SortButton).x, HudSelfSpec.Money.X + HudSelfSpec.Money.Step * 2 + HudSelfSpec.Money.W);
        }

        [Test]
        public void The_box_fits_the_portrait_stage_and_its_parts_fit_the_box()
        {
            Assert.LessOrEqual(HudPinLockSpec.W, HudStageSpec.Height, "bề ngang sân khấu dọc bằng bề cao sân khấu ngang");
            var content = new Rect(0, 0, HudPinLockSpec.ContentW, HudPinLockSpec.ContentH);
            foreach (Rect r in new[]
            {
                HudPinLockSpec.Manage.Row(2), HudPinLockSpec.Auto.Panel, HudPinLockSpec.Bottom, HudPinLockSpec.Pad.Panel,
                HudPinLockSpec.Cell(0, PinRules.CodeDigits), HudPinLockSpec.Cell(PinRules.CodeDigits - 1, PinRules.CodeDigits),
            })
                Assert.IsTrue(content.xMin <= r.xMin && r.xMax <= content.xMax && content.yMin <= r.yMin && r.yMax <= content.yMax, r.ToString());
            Assert.Less(HudPinLockSpec.Cell(PinRules.CodeDigits - 1, PinRules.CodeDigits).xMax, HudPinLockSpec.Pad.Panel.x);
            foreach ((Rect last, Rect panel) in new[]
                { (HudPinLockSpec.Auto.Choice(PinRules.AutoChoices.Length - 1), HudPinLockSpec.Auto.Panel), (HudPinLockSpec.Pad.Key(HudPinLockSpec.Pad.EraseCell), HudPinLockSpec.Pad.Panel) })
                Assert.IsTrue(last.xMax < panel.width && last.yMax < panel.height, last.ToString());
        }

        [Test]
        public void The_keys_of_the_box_type_and_erase()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked);
                Press(Find(win, "PinLockButton"));
                Press(Find(win, "Erase"));
                foreach (int n in new[] { 2, 5, 9 }) Press(Find(win, "Key " + n));
                Press(Find(win, "Erase"));
                Assert.AreEqual("25", Shown(win));
                Press(Find(win, "Key 8"));
                Press(Find(win, "Key 0"));
                CollectionAssert.AreEqual(new[] { "Unlock 2580" }, sent);
                Press(Find(win, "Key 1"));
                Assert.AreEqual("2580", Shown(win), "đang chờ server thì không gõ thêm");
            });
        }

        [Test]
        public void Back_returns_to_the_first_step()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Open);
                Press(Find(win, "PinLockButton"));
                Assert.IsFalse(Find(win, "Back").gameObject.activeSelf);
                for (int round = 0; round < 2; round++)
                {
                    Press(Find(win, L.T("pinlock.button.auto")));
                    Assert.AreEqual(PinRules.AutoChoices.Length, Find(win, "AutoChoices").childCount);
                    Press(Find(win, "Back"));
                    Assert.IsTrue(Find(win, "Choices").gameObject.activeSelf);
                }
                Find(win, "PinLock").GetComponent<PinLockBox>().Close();

                hud.State.PinLock = Lock(PinLockKind.Locked);
                Press(Find(win, "PinLockButton"));
                Press(Find(win, "PinLockBottom"));
                Press(Find(win, "Back"));
                Assert.AreEqual(L.T("pinlock.prompt.unlock"), TextOf(win, "Prompt"));
                Assert.IsFalse(Find(win, "Back").gameObject.activeSelf);
                CollectionAssert.IsEmpty(sent);
            });
        }

        [Test]
        public void A_late_answer_to_an_abandoned_step_leaves_the_new_one_alone()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Open);
                Press(Find(win, "PinLockButton"));
                Press(Find(win, L.T("pinlock.button.change")));
                foreach (string pin in new[] { "2581", "7391", "7391" }) Type(win, pin);
                Find(win, "PinLock").GetComponent<PinLockBox>().Failed("quá giờ");
                Press(Find(win, "Back"));
                Press(Find(win, L.T("pinlock.button.change")));
                Press(Find(win, "PinLockBottom"));
                Type(win, "73");
                hud.PinLockAnswered(PinLockOp.Change, false, "Sai mã");
                Assert.AreEqual((L.T("pinlock.prompt.new"), "73"), (TextOf(win, "Prompt"), Shown(win)));
                foreach (string pin in new[] { "7391", "7391", "123456" }) Type(win, pin);
                CollectionAssert.AreEqual(new[] { "Change 2581 7391", "Reset 123456 7391" }, sent);
            });
        }

        [Test]
        public void The_box_asks_for_the_pin_once_the_time_runs_out()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Open);
                Press(Find(win, "PinLockButton"));
                hud.State.PinLock.OpenUntil = GameClock.UtcNowMs - 1;
                Find(win, "PinLock").GetComponent<PinLockBox>().Update();
                Assert.IsFalse(Find(win, "Choices").gameObject.activeSelf);
                Assert.AreEqual(L.T("pinlock.prompt.unlock"), TextOf(win, "Prompt"));
            });
        }

        [Test]
        public void Anything_the_server_refuses_opens_the_pin_box_once()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked);
                hud.PinLockRefused();
                Transform box = Find(win, "PinLock");
                Assert.IsNotNull(box);
                Type(win, "25");
                hud.PinLockRefused();
                Assert.AreSame(box, Find(win, "PinLock"), "đang gõ dở thì không dựng lại hộp");
                Type(win, "2580");
                CollectionAssert.AreEqual(new[] { "Unlock 2580" }, sent);
                hud.State.PinLock = Lock(PinLockKind.Open);
                hud.PinLockAnswered(PinLockOp.Unlock, true, "Đã mở");
                Assert.IsNull(Find(win, "PinLock"));
            });
        }

        [Test]
        public void An_admin_removing_the_pin_closes_the_box_that_asks_for_it()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked);
                hud.PinLockRefused();
                hud.State.PinLock = Lock(PinLockKind.Unset);
                hud.PinLockUpdated();
                Assert.IsNull(Find(win, "PinLock"));
                Press(Find(win, "PinLockButton"));
                hud.PinLockUpdated();
                Assert.IsNotNull(Find(win, "PinLock"), "đang đặt mã thì giữ");
            });
        }

        [Test]
        public void Losing_the_session_closes_the_box()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked);
                hud.PinLockRefused();
                hud.State.PinLock = null;
                hud.PinLockUpdated();
                Assert.IsNull(Find(win, "PinLock"));
            });
        }

        [Test]
        public void Taking_out_of_the_stash_asks_for_the_pin_then_goes_on()
        {
            Run("stash", false, (hud, win, sent) =>
            {
                void TakeSword()
                {
                    Press(Find(Find(win, "StashGrid"), "Item 29"));
                    Press(Find(win, L.T("stash.button.withdraw")));
                }
                hud.State.PinLock = Lock(PinLockKind.Locked);
                TakeSword();
                CollectionAssert.IsEmpty(sent, "chưa nhập mã thì chưa gửi lệnh lấy");
                Type(win, "258");
                CollectionAssert.IsEmpty(sent);
                Type(win, "2580");
                CollectionAssert.AreEqual(new[] { "Unlock 2580" }, sent, "đủ bốn số thì tự gửi");

                hud.State.PinLock.Tries = 4;
                hud.PinLockAnswered(PinLockOp.Unlock, false, "Sai mã");
                Assert.AreEqual(("Sai mã", ""), (TextOf(win, "Message"), Shown(win)), "sai: báo, nhập lại từ đầu");

                Type(win, "2581");
                hud.State.PinLock = Lock(PinLockKind.Open);
                hud.PinLockAnswered(PinLockOp.Unlock, true, "Đã mở");
                Assert.IsNull(Find(win, "PinLock"), "đúng: đóng hộp");
                Assert.AreEqual("withdraw 301 29 1", sent.Last(), "lấy tiếp món đang chọn");

                TakeSword();
                Assert.AreEqual(4, sent.Count, "đã mở thì không hỏi nữa");
                hud.State.PinLock.OpenUntil = GameClock.UtcNowMs - 1;
                TakeSword();
                Assert.AreEqual(4, sent.Count);
                Assert.IsNotNull(Find(win, "PinLock"), "hết giờ mở thì hỏi lại");
            });
        }

        [Test]
        public void Putting_in_and_sorting_need_no_pin()
        {
            Run("stash", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked);
                Press(Find(Find(win, "BagGrid"), "Item 3"));
                Press(Find(win, L.T("stash.button.deposit")));
                Press(Find(win, L.T("self.bag.sort")));
                CollectionAssert.AreEqual(new[] { "deposit 301 3 1", "sort" }, sent);
            });
        }

        [Test]
        public void Setting_a_pin_asks_twice_and_refuses_easy_ones()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Unset);
                Press(Find(win, "PinLockButton"));
                Type(win, "1234");
                Assert.AreEqual(L.T("pinlock.weak"), TextOf(win, "Message"));
                Type(win, "2580");
                Assert.AreEqual(L.T("pinlock.prompt.again"), TextOf(win, "Prompt"));
                Type(win, "2581");
                Assert.AreEqual((L.T("pinlock.mismatch"), L.T("pinlock.prompt.new")), (TextOf(win, "Message"), TextOf(win, "Prompt")));
                CollectionAssert.IsEmpty(sent);
                Type(win, "2580");
                Type(win, "2580");
                CollectionAssert.AreEqual(new[] { "Set 2580" }, sent);
            });
        }

        [Test]
        public void An_open_lock_can_be_locked_changed_or_freed()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Open);
                Press(Find(win, "PinLockButton"));
                Press(Find(win, L.T("pinlock.button.close")));
                hud.State.PinLock = Lock(PinLockKind.Locked);
                hud.PinLockAnswered(PinLockOp.Close, true, "Đã khoá");

                hud.State.PinLock = Lock(PinLockKind.Open);
                Press(Find(win, "PinLockButton"));
                Press(Find(win, L.T("pinlock.button.change")));
                Type(win, "2580");
                Type(win, "7391");
                Type(win, "7391");
                hud.PinLockAnswered(PinLockOp.Change, false, "Sai mã");
                Assert.AreEqual(L.T("pinlock.prompt.change"), TextOf(win, "Prompt"), "mã cũ sai: hỏi lại từ mã cũ");
                Find(win, "PinLock").GetComponent<PinLockBox>().Close();

                Press(Find(win, "PinLockButton"));
                Press(Find(win, L.T("pinlock.button.remove")));
                Type(win, "2580");
                CollectionAssert.AreEqual(new[] { "Close", "Change 2580 7391", "Remove 2580" }, sent);
            });
        }

        [Test]
        public void The_auto_lock_time_is_chosen_then_confirmed_with_the_pin()
        {
            Run("self", true, (hud, win, sent) =>
            {
                void Choose(int minutes)
                {
                    Press(Find(win, "PinLockButton"));
                    Press(Find(win, L.T("pinlock.button.auto")));
                    Assert.AreEqual(PinRules.AutoChoices.Length, Find(win, "AutoChoices").childCount);
                    Press(Find(win, PinLockBox.AutoText(minutes)));
                }
                hud.State.PinLock = Lock(PinLockKind.Open);
                Choose(15);
                CollectionAssert.IsEmpty(sent, "chưa có mã thì chưa gửi");
                StringAssert.Contains(PinLockBox.AutoText(15), TextOf(win, "Prompt"));
                Type(win, "2581");
                hud.PinLockAnswered(PinLockOp.Auto, false, "Sai mã");
                Type(win, "2580");
                hud.PinLockAnswered(PinLockOp.Auto, true, "Đã đặt");
                Assert.IsNull(Find(win, "PinLock"));
                Choose(0);
                Assert.AreEqual(L.T("pinlock.prompt.auto_off"), TextOf(win, "Prompt"));
                Type(win, "2580");
                CollectionAssert.AreEqual(new[] { "Auto 2581 15", "Auto 2580 15", "Auto 2580 0" }, sent);
            });
        }

        [Test]
        public void With_auto_lock_off_the_box_counts_nothing_down()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Open);
                hud.State.PinLock.OpenUntil = long.MaxValue;
                Press(Find(win, "PinLockButton"));
                Assert.AreEqual(L.T("pinlock.status.kept"), TextOf(win, "StatusLeft"));
            });
        }

        [Test]
        public void A_forgotten_pin_is_reset_with_the_code_sent_to_gmail()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked, email: "");
                Press(Find(win, "PinLockButton"));
                Press(Find(win, "PinLockBottom"));
                hud.PinLockAnswered(PinLockOp.SendCode, false, "Chưa xác minh Gmail");
                Assert.AreEqual("Chưa xác minh Gmail", TextOf(win, "Message"));

                hud.State.PinLock = Lock(PinLockKind.Locked);
                Press(Find(win, "PinLockBottom"));
                Type(win, "7391");
                Type(win, "7391");
                StringAssert.Contains("te•••@gmail.com", TextOf(win, "Prompt"));
                Press(Find(win, "PinLockBottom"));
                hud.State.PinLock.ResendAt = GameClock.UtcNowMs + 60_000;
                hud.PinLockAnswered(PinLockOp.SendCode, true, "Đã gửi mã");
                Assert.IsFalse(Find(win, "PinLockBottom").GetComponent<Button>().interactable, "đợi hết giờ mới gửi lại");
                Type(win, "482913");
                hud.PinLockAnswered(PinLockOp.Reset, false, "Mã không đúng");
                Type(win, "482914");
                CollectionAssert.AreEqual(new[] { "SendCode", "SendCode", "Reset 482913 7391", "Reset 482914 7391" }, sent, "sai mã thư thì không phải đặt lại mã đồ");
            });
        }

        [Test]
        public void Too_many_wrong_pins_stop_the_typing()
        {
            Run("self", true, (hud, win, sent) =>
            {
                hud.State.PinLock = Lock(PinLockKind.Locked);
                hud.State.PinLock.BlockedUntil = GameClock.UtcNowMs + 15 * 60_000;
                Press(Find(win, "PinLockButton"));
                StringAssert.IsMatch("1[45]:", TextOf(win, "Message"));
                Type(win, "2580");
                CollectionAssert.IsEmpty(sent);
                Press(Find(win, "Key 2"));
                Assert.AreEqual("", Shown(win));
            });
        }

        [TestCase(1_000, "00:01")]
        [TestCase(900_000, "15:00")]
        [TestCase(86_400_000, "24:00:00")]
        public void Countdown_texts(long ms, string text) => Assert.AreEqual(text, PinLockBox.Countdown(ms));

        /// <param name="body">nhận HUD, canvas (cửa sổ và hộp nhập mã đều nằm trong đó) và các lệnh đã gửi.</param>
        static void Run(string window, bool portrait, System.Action<WorldHud, Transform, List<string>> body)
        {
            Vector2Int? old = StageSize.ScreenOverride;
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var handler = new Handler();
                var hud = new WorldHud((RectTransform)root.transform, null) { StashHandler = handler, PinLockHandler = handler };
                HudState s = hud.State;
                s.Items.BagOpen = 42;
                s.Items.Bag = new List<ItemStack> { null, null, null, new ItemStack { ItemId = 301, Quantity = 1, Plus = 8, Locked = true } };
                s.Stash.Slots = new ItemStack[30];
                s.Stash.Slots[29] = new ItemStack { ItemId = 301, Quantity = 1 };
                Assert.IsTrue(hud.Open(window));
                body(hud, canvas.transform, handler.Sent);
            }
            finally
            {
                StageSize.ScreenOverride = old;
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        static string TextOf(Transform win, string name) => Find(win, name).GetComponent<Text>().text;

        static void Press(Transform t)
        {
            Assert.IsNotNull(t, "không thấy nút");
            t.GetComponent<Button>().onClick.Invoke();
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
    }
}
