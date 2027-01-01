using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Chế được thì xem ngay món vừa chế trên cửa sổ Chế tạo (game-server/docs/rules/craft.md#xem-món-vừa-chế-client).</summary>
    public class CraftWindowTests
    {
        const int Ore = 598, Jade = 610, Ring = 130;

        GameObject _canvas;
        WorldHud _hud;
        Server _server;
        List<ItemStack> _bag;

        /// <summary>Server: nhận lệnh chế; kết quả và túi do test gửi về, kết quả trước.</summary>
        sealed class Server : ICraftService
        {
            public int Sent;
            public IReadOnlyList<CraftRecipe> Recipes => null;
            public bool EnsureRecipes() => true;
            public bool Waiting => false;
            public bool RefusalShown => true;
            public void Tick(float dt) { }
            public event Action RecipesChanged { add { } remove { } }
            public event Action<CraftResultRow> Crafted;
            public event Action<string> Refused { add { } remove { } }
            public event Action<string> Said { add { } remove { } }

            public bool Craft(int id, int times)
            {
                Sent++;
                return true;
            }

            public void Answer(int successes) =>
                Crafted?.Invoke(new CraftResultRow { Id = 10, Times = 1, Successes = successes, Items = successes > 0 ? new List<uint> { Ring } : new List<uint>() });
        }

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 31 }, null);
            _hud.State.Money.Xu = 100000;
            _bag = _hud.State.Items.Bag;
            _bag.Clear();
            _bag.AddRange(new[] { Stack(Ring, 1), Stack(Ore, 50), Stack(Jade, 50), null, null });

            var recipe = new CraftRecipe { Id = 10, Name = "Nhẫn Bậc I", Xu = 2140, Inputs = { new CraftInput(Ore, "Quặng", 24), new CraftInput(Jade, "Linh Thạch", 24) } };
            _server = new Server();
            _hud.CraftServer = _server;
            _hud.OpenCraft(CraftKind.Gear, new[] { recipe });
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        static ItemStack Stack(int id, int quantity) => new ItemStack { ItemId = id, Quantity = quantity };

        Transform Popup => Find(_canvas.transform, "ItemInfo");

        /// <summary>Túi của server sau một lần chế: trừ nguyên liệu, món mới vào ô <paramref name="slot"/>.</summary>
        void BagArrives(int slot, int left)
        {
            _bag[1] = Stack(Ore, left);
            _bag[2] = Stack(Jade, left);
            _bag[slot] = new ItemStack { ItemId = Ring, Quantity = 1, Quality = Quality.Precious, Element = 1 };
            _hud.ServerUpdated();
        }

        [Test]
        public void The_made_item_shows_on_the_window_and_crafts_again_until_materials_run_out()
        {
            LogAssert.ignoreFailingMessages = true; // hộp chờ đóng bằng Destroy, EditMode báo lỗi
            Press(Find(_canvas.transform, "Start"));
            Assert.AreEqual(1, _server.Sent);
            _server.Answer(1);
            Assert.IsNull(Popup, "túi mới chưa tới: không hiện chiếc nhẫn cũ");
            BagArrives(3, 26);
            Assert.IsNotNull(Popup, "hiện ngay món vừa chế");
            Assert.IsNotNull(Find(Popup, "QualityName"), "có phẩm chất");
            Assert.IsNotNull(Popup.GetComponentInChildren<SmithFxView>(true), "loé sáng ở món vừa chế");

            Press(Find(Popup, CraftSpec.Again));
            Assert.AreEqual(2, _server.Sent, "Chế tiếp gửi luôn, không đặt lại nguyên liệu");
            Assert.IsNull(Popup);
            _server.Answer(1);
            BagArrives(4, 2);
            Assert.IsNotNull(Popup);
            Assert.IsNull(Find(Popup, CraftSpec.Again), "còn 2/24: không chế tiếp được");

            Press(Find(Popup, CraftSpec.CloseMade));
            Assert.IsNull(Popup);
            Assert.IsNotNull(_hud.CraftBench, "vẫn ở cửa sổ Chế tạo");
            Assert.AreEqual(2, _hud.CraftBench.Grid.Count, "nguyên liệu còn dư giữ trong lưới");
            _hud.ServerUpdated();
            Assert.IsNull(Popup, "túi đổi vì việc khác không mở lại bảng");
        }

        [Test]
        public void Opening_fills_the_grid_with_the_amounts_of_one_craft()
        {
            Assert.AreEqual(2, _hud.CraftBench.Grid.Count);
            Assert.IsTrue(_hud.CraftBench.StartLit, "mở ra bấm Chế tạo được ngay");
            foreach (string name in new[] { "Cell 0", "Cell 1" })
                Assert.AreEqual("24", Find(Find(_canvas.transform, name), "Qty").GetComponent<Text>().text);
            string text = Find(Find(Find(_canvas.transform, "Stack"), "Text"), "Body").GetComponent<Text>().text;
            StringAssert.Contains("chế 2 lần", text.Split('\n')[^1]);
        }

        [Test]
        public void A_stack_can_go_back_after_the_grid_was_wider_than_the_window()
        {
            LogAssert.ignoreFailingMessages = true; // vẽ lại cửa sổ bằng Destroy, EditMode báo lỗi
            _bag[1] = Stack(Ore, 10);
            _bag[3] = Stack(Ore, 12);
            _bag[2] = Stack(Jade, 24);
            _bag[4] = Stack(Ore, 5);
            _hud.ServerUpdated();
            Assert.AreEqual(4, _hud.CraftBench.Grid.Count);
            Assert.IsNull(Find(_canvas.transform, "Cell 4"), "đủ rồi: không có ô thừa");

            Press(Find(_canvas.transform, "Cell 0"));
            Assert.IsNotNull(Popup);
            _hud.ServerUpdated(); // gói của server tới lúc bảng của chồng đang mở
            Press(Find(Popup, SmithSpec.TakeOut));
            Assert.AreEqual(3, _hud.CraftBench.Grid.Count, "Bỏ ra vẫn bỏ được");
            Assert.IsNotNull(Find(_canvas.transform, "Cell 3"), "còn ô \"+\" để đặt lại");
        }

        [TestCase(Quality.Rare, false)]
        [TestCase(Quality.Precious, true)]
        [TestCase(Quality.Epic, true)]
        public void Only_a_good_quality_item_gets_the_banner(Quality quality, bool banner)
        {
            LogAssert.ignoreFailingMessages = true; // hộp chờ đóng bằng Destroy, EditMode báo lỗi
            Press(Find(_canvas.transform, "Start"));
            _server.Answer(1);
            _bag[3] = new ItemStack { ItemId = Ring, Quantity = 1, Quality = quality, Element = 1 };
            _hud.ServerUpdated();
            Transform shown = Find(_canvas.transform, "SmithBanner");
            Assert.AreEqual(banner, shown != null);
            if (!banner) return;
            Assert.AreEqual(CraftSpec.QualityCheer(quality), Find(shown, "Word").GetComponent<Text>().text);
            Assert.Greater(shown.GetSiblingIndex(), Popup.GetSiblingIndex(), "nằm trên bảng món vừa chế");
        }

        [Test]
        public void A_failed_craft_shows_no_item()
        {
            LogAssert.ignoreFailingMessages = true; // hộp chờ đóng bằng Destroy, EditMode báo lỗi
            Press(Find(_canvas.transform, "Start"));
            _server.Answer(0);
            _bag[3] = Stack(Ring, 1);
            _hud.ServerUpdated();
            Assert.IsNull(Popup);
            StringAssert.StartsWith(CraftSpec.Fail + "\nNhẫn Bậc I\n", _hud.CraftBench.Text);
            Assert.IsNotNull(_canvas.GetComponentInChildren<SmithFxView>(true), "hiệu ứng thất bại ở lưới nguyên liệu");
        }

        [Test]
        public void The_free_cell_plus_opens_the_material_board_without_a_bag_tab()
        {
            LogAssert.ignoreFailingMessages = true; // bảng chọn đóng bằng Destroy, EditMode báo lỗi
            Assert.IsNull(Find(_canvas.transform, "Hành trang"), "không có tab Hành trang");
            CraftBench b = _hud.CraftBench;
            b.TakeOut(b.Grid[1], i => _bag[i], _ => 50, 100000);
            _hud.ServerUpdated();
            Transform grid = Find(Find(_canvas.transform, "Stack"), "Grid");
            Transform cell = Find(grid, "Cell 1");
            Assert.IsNotNull(Find(cell, "Plus"), "ô trống đầu tiên có +");
            Assert.IsNotNull(Find(grid, "Legend"), "chữ Chọn nguyên liệu trên viền");

            Press(cell);
            Assert.IsNotNull(Find(_canvas.transform, "Pick bag 2"), "Linh Thạch chưa đặt");
            Assert.IsNull(Find(_canvas.transform, "Pick bag 1"), "Quặng đã đặt không hiện lại");
            Assert.IsNull(Find(_canvas.transform, "Pick bag 0"), "nhẫn không phải nguyên liệu");
            Press(Find(_canvas.transform, "Pick bag 2"));
            Assert.IsNull(Find(_canvas.transform, "Pick bag 2"), "chọn xong thì đóng bảng");
            Assert.AreEqual(2, b.Grid.Count, "đặt cả chồng");
        }

        /// <summary>Bảng chọn giữ món lúc dựng: chồng trong túi đổi trước khi chạm thì không đặt (món đã đổi).</summary>
        [Test]
        public void The_material_board_refuses_a_stack_that_changed_after_it_opened()
        {
            LogAssert.ignoreFailingMessages = true; // bảng chọn đóng bằng Destroy, EditMode báo lỗi
            CraftBench b = _hud.CraftBench;
            b.TakeOut(b.Grid[1], i => _bag[i], _ => 50, 100000);
            _hud.ServerUpdated();
            Press(Find(Find(Find(_canvas.transform, "Stack"), "Grid"), "Cell 1"));
            Assert.IsNotNull(Find(_canvas.transform, "Pick bag 2"));
            _bag[2] = Stack(Jade, 50); // túi mới của server tới, bảng chưa vẽ lại
            Press(Find(_canvas.transform, "Pick bag 2"));
            Assert.AreEqual(1, b.Grid.Count, "món đã đổi: không đặt");
        }

        static void Press(Transform t) => t.GetComponent<Button>().onClick.Invoke();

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
