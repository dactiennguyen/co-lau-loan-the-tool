using System.Collections.Generic;
using System.Linq;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Net;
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
    /// <summary>Cửa sổ Kho đồ (docs/app/hud-windows.md#kho-đồ): chỗ các khung, Cất vào / Lấy ra / Sắp xếp, cập nhật tại chỗ.</summary>
    public class StashWindowTests
    {
        const int Stone = 417, Sword = 301;

        sealed class Handler : IStashHandler
        {
            public readonly List<string> Sent = new List<string>();
            public bool Waiting => false;
            public string Deposit(ItemStack it, int bagSlot, int quantity) => Add($"deposit {it.ItemId} {bagSlot} {quantity}");
            public string Withdraw(ItemStack it, int stashSlot, int quantity) => Add($"withdraw {it.ItemId} {stashSlot} {quantity}");
            public string Sort() => Add("sort");

            string Add(string what)
            {
                Sent.Add(what);
                return "";
            }
        }

        [Test]
        public void Same_item_compares_stars_and_gems()
        {
            var a = new ItemStack { ItemId = 286, Holes = 3, Stars = 2 };
            a.Gems.Add(new GemSocket(GemKind.Power, 2));
            var more = new ItemStack { ItemId = 286, Holes = 3, Stars = 7 };
            more.Gems.Add(new GemSocket(GemKind.Crit, 1));
            Assert.IsFalse(StashWindow.SameItem(a, more), "cùng mã, khác sao và đá");
            Assert.IsTrue(StashWindow.SameItem(a, a.Clone()));
        }

        [Test]
        public void Layout_follows_the_original_window()
        {
            HudStashSpec.Layout p = HudStashSpec.Layout.Portrait, l = HudStashSpec.Layout.Landscape;
            Assert.AreEqual((500f, 612f), (p.W, p.H));
            Assert.AreEqual((new Rect(36, 72, 428, 214), 8, 1f), (p.Stash.Panel, p.Stash.Cols, p.Stash.CellX));
            Assert.AreEqual(new Rect(36, 318, 428, 214), p.Bag.Panel);
            Assert.AreEqual(new Rect(344, 540, 120, 40), p.Sort);
            Assert.AreEqual((790f, 422f), (l.W, l.H));
            Assert.AreEqual((new Rect(36, 72, 328, 270), 6), (l.Stash.Panel, l.Stash.Cols));
            Assert.AreEqual((new Rect(376, 72, 378, 270), 7), (l.Bag.Panel, l.Bag.Cols));
            Assert.AreEqual(new Rect(634, 350, 120, 40), l.Sort);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Deposit_and_withdraw_send_the_touched_slot(bool portrait)
        {
            Run(portrait, (hud, win, sent) =>
            {
                Assert.AreEqual("2 / 30", TextOf(win, "StashCount"));
                Assert.AreEqual("2 / 42", TextOf(win, "BagCount"));
                Press(Find(Find(win, "BagGrid"), "Item 3"));
                Press(Find(win, L.T("stash.button.deposit")));
                CollectionAssert.AreEqual(new[] { "deposit 301 3 1" }, sent, "món khoá, đã cường hoá cũng cất được; một món thì không hỏi số lượng");

                Press(Find(Find(win, "StashGrid"), "Item 7"));
                Press(Find(win, L.T("stash.button.withdraw")));
                Transform box = Find(win, "QuantityDialog");
                Assert.IsNotNull(box, "chồng trên 1 hỏi số lượng");
                Assert.AreEqual(1, sent.Count);
                InputField count = box.GetComponentInChildren<InputField>();
                Assert.AreEqual("20", count.text);
                count.text = "6";
                Press(Find(box, "Content").Find(L.T("stash.button.withdraw")));
                Assert.AreEqual("withdraw 417 7 6", sent.Last());
            });
        }

        [Test]
        public void Gear_in_the_stash_asks_the_server_for_its_set_bonus()
        {
            var asked = new List<byte[]>();
            var source = new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, p) =>
            {
                if (op == Opcodes.C2S.ItemDetail) asked.Add(p);
                return true;
            }), null);
            Run(true, (hud, win, sent) =>
            {
                Press(Find(Find(win, "StashGrid"), "Item 29"));
                Press(Find(Find(win, "BagGrid"), "Item 3"));
                Press(Find(Find(win, "StashGrid"), "Item 7"));
                CollectionAssert.AreEqual(new[] { new byte[] { 2, 29 }, new byte[] { 1, 3 } }, asked, "kho là nơi 2, túi là nơi 1; đá thì không hỏi");
            }, source);
        }

        [Test]
        public void A_slot_that_became_another_item_is_not_sent()
        {
            Run(true, (hud, win, sent) =>
            {
                Press(Find(Find(win, "BagGrid"), "Item 3"));
                hud.State.Items.Bag[3] = new ItemStack { ItemId = Sword, Quantity = 1, Plus = 0 };
                Press(Find(win, L.T("stash.button.deposit")));
                CollectionAssert.IsEmpty(sent, "kiếm +8 khoá đã thành kiếm +0");
            });
        }

        [Test]
        public void Server_update_changes_only_the_cells_that_differ()
        {
            Run(false, (hud, win, sent) =>
            {
                Transform stash = Find(win, "StashGrid"), bag = Find(win, "BagGrid");
                GameObject stone = Find(stash, "Item 7").gameObject;
                RectTransform content = bag.GetComponent<ScrollRect>().content;
                content.anchoredPosition = new Vector2(0, 40);
                hud.State.Stash.Slots[0] = hud.State.Items.Bag[3];
                hud.State.Items.Bag[3] = null;
                hud.StashUpdated();
                Assert.IsTrue(stone != null, "ô không đổi giữ nguyên");
                Assert.IsNotNull(Find(stash, "Item 0"));
                Assert.IsNull(Find(bag, "Item 3"));
                Assert.AreEqual(40, content.anchoredPosition.y, 1e-3f, "giữ chỗ cuộn");
                Assert.AreEqual(("3 / 30", "1 / 42"), (TextOf(win, "StashCount"), TextOf(win, "BagCount")));
            });
        }

        [Test]
        public void Sort_is_not_sent_for_an_empty_stash()
        {
            Run(true, (hud, win, sent) =>
            {
                Press(win.Find("Frame/Content/" + L.T("self.bag.sort")));
                CollectionAssert.AreEqual(new[] { "sort" }, sent);
                hud.State.Stash.Slots = new ItemStack[30];
                hud.StashUpdated();
                Press(win.Find("Frame/Content/" + L.T("self.bag.sort")));
                Assert.AreEqual(1, sent.Count, "kho trống: chỉ báo");
            });
        }

        static void Run(bool portrait, System.Action<WorldHud, Transform, List<string>> body, IWorldDataSource source = null)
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
                GameApp app = null;
                if (source != null)
                {
                    // EditMode không chạy Awake: gắn tay nguồn dữ liệu mà HUD đọc.
                    app = canvas.AddComponent<GameApp>();
                    typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, new Services(null) { WorldData = source });
                }
                var hud = new WorldHud((RectTransform)root.transform, app) { StashHandler = handler };
                HudState s = hud.State;
                s.Items.BagOpen = 42;
                s.Items.Bag = new List<ItemStack>
                {
                    new ItemStack { ItemId = Stone, Quantity = 5 }, null, null, new ItemStack { ItemId = Sword, Quantity = 1, Plus = 8, Locked = true },
                };
                s.Stash.Slots = new ItemStack[30];
                s.Stash.Slots[7] = new ItemStack { ItemId = Stone, Quantity = 20 };
                s.Stash.Slots[29] = new ItemStack { ItemId = Sword, Quantity = 1 };
                Assert.IsTrue(hud.Open("stash"));
                body(hud, Find(root.transform, StashWindow.Name), handler.Sent);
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
