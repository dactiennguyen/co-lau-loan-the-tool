using System;
using System.Collections.Generic;
using System.Reflection;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Games.Tests
{
    /// <summary>
    /// Cửa sổ Nâng cấp với Tự chọn đá và đặt lại đá (chủ game 29/12, game-server/docs/rules/smith.md#tự-chọn-đá): nguồn trừ túi trước khi báo
    /// kết quả (Offline) vẫn được đặt lại đá; câu trả lời Tự chọn đá chỉ áp cho đúng bàn và món đã hỏi.
    /// </summary>
    public class AutoStonesWindowTests
    {
        const int Sword = 246, Stone1 = 411; // Đao Đại Hiệp (vũ khí cấp 1), Đá cấp 1 của danh mục thật

        GameObject _canvas;
        WorldHud _hud;
        FakeSmith _smith;

        /// <summary>Pháp sư giả trừ túi rồi mới báo kết quả, như <c>MockSmith</c> của Offline (không có gói túi nào tới sau).</summary>
        sealed class FakeSmith : ISmithService
        {
            public List<ItemStack> Bag;
            public int AutoAsks;
            /// <summary>Trả lời ngay trong lúc gửi, như <c>MockSmith</c> của Offline; null: trả lời sau (Online).</summary>
            public SmithAutoPick Instant;
            public IReadOnlyDictionary<int, int> CharmLimits => null;

            public bool Send(SmithRequest q)
            {
                if (!q.Start) return true;
                foreach ((int slot, int qty) in q.Stones) Bag[slot].Quantity -= qty;
                var r = new SmithResult { Job = SmithJob.Upgrade, Success = false, Text = "|1|Nâng cấp thất bại!" };
                r.Items.Add(new ItemRow { Slot = q.Item, ItemId = (uint)Bag[q.Item].ItemId, Quantity = 1, Plus = Bag[q.Item].Plus });
                Finished?.Invoke(r);
                return true;
            }

            public event Action<SmithQuote> Quoted { add { } remove { } }
            public event Action<SmithResult> Finished;
            public event Action<SmithPreview> Previewed { add { } remove { } }
            public event Action<string> Refused { add { } remove { } }
            public bool RefusalShown => true;
            public int RefusedOpcode => -1;
            public int Pending { get; set; }
            public void Tick(float dt) { }
            public bool CanAutoStones => true;
            public bool TakesWorn { get; set; }
            public bool TakesWornGear => false;
            public bool AutoStones(int item, bool careful)
            {
                AutoAsks++;
                if (Instant != null) AutoPicked?.Invoke(Instant);
                return true;
            }
            public event Action<SmithAutoPick> AutoPicked;
            public void Pick(SmithAutoPick p) => AutoPicked?.Invoke(p);
        }

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt, Destroy trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 60 }, null);
            List<ItemStack> bag = _hud.State.Items.Bag;
            bag.Clear();
            bag.Add(new ItemStack { ItemId = Sword, Quantity = 1, Plus = 2 });
            bag.Add(new ItemStack { ItemId = Stone1, Quantity = 10 });
            _hud.State.Items.BagOpen = bag.Count;
            _smith = new FakeSmith { Bag = bag };
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        SmithWindow Window => (SmithWindow)typeof(HudWindows).GetField("_smith", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_hud._windows);

        void Call(string method) => typeof(SmithWindow).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, null);

        SmithBench Open(SmithMode mode)
        {
            _hud._windows.Smith(mode, _smith);
            SmithBench b = _hud.SmithBench;
            Assert.AreEqual(SmithError.None, b.Put(0, _hud.State.Items.Bag[0], 1));
            return b;
        }

        [Test]
        public void Stones_are_placed_again_when_the_bag_is_trimmed_before_the_result()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            SmithBench b = Open(SmithMode.Upgrade);
            Assert.AreEqual(SmithError.None, b.Put(1, _hud.State.Items.Bag[1], 3));
            b.Quote(new SmithQuote { Job = SmithJob.Upgrade, Ready = true, Text = "Tỉ lệ thành công: 30%" });
            Call("SmithBegin");
            Assert.AreEqual(7, _hud.State.Items.Bag[1].Quantity, "nguồn giả đã trừ 3 viên");
            CollectionAssert.AreEqual(new[] { (1, 3) }, b.Request(false).Stones, "đặt lại 3 viên ngay khi có kết quả, không chờ gói túi");
            Assert.AreEqual(0, b.Request(false).Item, "món vẫn ở ô trái");

            _hud.ServerUpdated(); // gói túi (Online) tới sau: không đặt thêm lần nữa
            CollectionAssert.AreEqual(new[] { (1, 3) }, b.Request(false).Stones);
        }

        [Test]
        public void The_upgrade_kind_switches_only_when_no_quote_is_on_the_way()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _hud._windows.Smith(SmithMode.Upgrade, _smith, true);
            Assert.AreEqual(SmithError.None, _hud.SmithBench.Put(0, _hud.State.Items.Bag[0], 1));
            _smith.Pending = 1;
            Window.SetCareful(true);
            Assert.AreEqual(SmithMode.Upgrade, _hud.SmithBench.Mode, "báo giá của Thường còn trên đường: chưa đổi");
            Assert.IsTrue(Array.Exists(_canvas.GetComponentsInChildren<Games.UI.UiToast>(true), x => x.Text == SmithSpec.Window.ModeWait),
                "báo đang chờ báo giá, không im lặng");
            _smith.Pending = 0;
            Window.SetCareful(true);
            Assert.AreEqual(SmithMode.Careful, _hud.SmithBench.Mode);
            Assert.IsFalse(_hud.SmithBench.Ready, "nút Bắt đầu chờ báo giá của Cẩn thận");
            Assert.AreEqual(0, _hud.SmithBench.Request(false).Item, "món vẫn ở ô trái");
        }

        [Test]
        public void Auto_answer_applies_only_to_the_bench_that_asked()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            var pick = new SmithAutoPick { Item = 0, Rate = 40, Best = true, Picks = { (1, 2) } };
            SmithBench normal = Open(SmithMode.Upgrade);
            _smith.Pick(pick);
            CollectionAssert.IsEmpty(normal.Request(false).Stones, "chưa bấm Tự chọn đá: bỏ qua");

            Call("AutoStonesPressed");
            Assert.AreEqual(1, _smith.AutoAsks);
            SmithBench careful = Open(SmithMode.Careful); // đổi sang Cẩn thận trước khi câu trả lời tới, cùng món ở ô 0
            _smith.Pick(pick);
            CollectionAssert.IsEmpty(careful.Request(false).Stones, "câu trả lời chọn cho Thường: không đặt vào Cẩn thận");

            Call("AutoStonesPressed");
            _smith.Pick(pick);
            CollectionAssert.AreEqual(new[] { (1, 2) }, careful.Request(false).Stones);
            _smith.Pick(pick);
            CollectionAssert.AreEqual(new[] { (1, 2) }, careful.Request(false).Stones, "một lần bấm, một câu trả lời");
        }

        [Test]
        public void Auto_answer_given_while_sending_is_applied()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            SmithBench b = Open(SmithMode.Upgrade);
            _smith.Instant = new SmithAutoPick { Item = 0, Rate = 40, Best = true, Picks = { (1, 4) } };
            Call("AutoStonesPressed");
            CollectionAssert.AreEqual(new[] { (1, 4) }, b.Request(false).Stones, "Offline trả lời trước khi AutoStones trả về");
        }
    }
}
