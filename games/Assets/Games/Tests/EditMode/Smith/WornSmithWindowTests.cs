using System;
using System.Collections.Generic;
using System.Reflection;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Pháp sư nhận đồ đang mặc (game-server/docs/rules/smith.md#đồ-đang-mặc): chỉ khi server có cờ; vũ khí, áo... chỉ khi server có thêm cờ
    /// FeatureWornGear. Không cửa sổ nào có tab Hành trang: món chọn ở bảng mở từ dấu "+" của từng ô trống (Nâng cấp: trang bị với đồ đang
    /// mặc đứng đầu, đá, bùa; Tẩy cánh / cải trang: đồ đang mặc đứng đầu, có dấu đang mặc).
    /// </summary>
    public class WornSmithWindowTests
    {
        const int Sword = 246, Stone1 = 411, Wing = 396, Costume = 799; // mã của danh mục thật: Đao Đại Hiệp, Đá cấp 1, Cánh Quỷ, cải trang
        const int WeaponType = 2; // loại món vũ khí (ItemSpec.EquipSlots)

        GameObject _canvas;
        WorldHud _hud;
        FakeSmith _smith;

        sealed class FakeSmith : ISmithService
        {
            public readonly List<SmithRequest> Sent = new List<SmithRequest>();
            public IReadOnlyDictionary<int, int> CharmLimits => null;
            public bool Send(SmithRequest q)
            {
                Sent.Add(q);
                return true;
            }
            public event Action<SmithQuote> Quoted { add { } remove { } }
            public event Action<SmithResult> Finished { add { } remove { } }
            public event Action<SmithPreview> Previewed { add { } remove { } }
            public event Action<string> Refused { add { } remove { } }
            public bool RefusalShown => true;
            public int RefusedOpcode => -1;
            public int Pending => 0;
            public void Tick(float dt) { }
            public bool CanAutoStones => false;
            public bool AutoStones(int item, bool careful) => false;
            public event Action<SmithAutoPick> AutoPicked { add { } remove { } }
            public bool TakesWorn { get; set; } = true;
            public bool TakesWornGear { get; set; }
        }

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt, Destroy trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 151 }, null);
            ItemState items = _hud.State.Items;
            items.Bag.Clear();
            items.Bag.Add(new ItemStack { ItemId = Sword, Quantity = 1, Plus = 2 });
            items.Bag.Add(new ItemStack { ItemId = Stone1, Quantity = 10 });
            items.BagOpen = items.Bag.Count;
            Array.Clear(items.Equipped, 0, items.Equipped.Length);
            items.Equipped[ItemSpec.EquipSlots[SmithSpec.WingType]] = new ItemStack { ItemId = Wing, Quantity = 1, Plus = 3, Locked = true };
            items.Equipped[ItemSpec.EquipSlots[SmithSpec.CostumeType]] = new ItemStack { ItemId = Costume, Quantity = 1, Locked = true };
            items.Equipped[ItemSpec.EquipSlots[WeaponType]] = new ItemStack { ItemId = Sword, Quantity = 1, Locked = true };
            _smith = new FakeSmith();
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        SmithWindow Window => (SmithWindow)typeof(HudWindows).GetField("_smith", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_hud._windows);

        void Put(int slot, ItemStack raw) =>
            typeof(SmithWindow).GetMethod("SmithPut", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, new object[] { slot, raw, 1 });

        void Open(SmithMode mode)
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _hud._windows.Smith(mode, _smith);
        }

        ItemStack WornWing => _hud.State.Items.Equipped[ItemSpec.EquipSlots[SmithSpec.WingType]];

        int WornCount()
        {
            int n = 0;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Pick worn ", StringComparison.Ordinal)) n++;
            return n;
        }

        Transform Node(string name)
        {
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        Transform LastNode(string name)
        {
            Transform last = null;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == name) last = t;
            return last;
        }

        int Count(string prefix)
        {
            int n = 0;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith(prefix, StringComparison.Ordinal)) n++;
            return n;
        }

        /// <summary>Ô <paramref name="name"/> của khung Pháp sư (HUD có node khác cũng tên "Left").</summary>
        Transform Slot(string name)
        {
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == name && t.parent != null && t.parent.name == "Stack") return t;
            return null;
        }

        Transform Cell(int i)
        {
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == "Cell " + i && t.parent != null && t.parent.name == "Grid") return t;
            return null;
        }

        /// <summary>Hộp "Chọn nhiều" (lớp chặn tên "Quantity"; ô món cũng có chữ số lượng cùng tên).</summary>
        Transform QuantityBox()
        {
            foreach (UiModal m in _canvas.GetComponentsInChildren<UiModal>(true))
                if (m.name == "Quantity") return m.transform;
            return null;
        }

        static Button ButtonWithText(Transform root, string label)
        {
            foreach (Button b in root.GetComponentsInChildren<Button>(true))
                if (b.GetComponentInChildren<Text>()?.text == label) return b;
            return null;
        }

        [Test]
        public void Gear_wash_lists_the_worn_wing_and_costume_first()
        {
            Open(SmithMode.GearWash);
            Cell(0).GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(Window.PickerOpen, "dấu + của ô trống đầu tiên mở bảng chọn");
            Transform wing = Node("Pick worn 207"), costume = Node("Pick worn 208");
            Assert.IsNotNull(wing, "cánh đang mặc");
            Assert.IsNotNull(costume, "cải trang đang mặc");
            Assert.AreEqual(2, WornCount());
            Assert.IsNotNull(wing.Find("Worn")?.GetComponent<Image>(), "icon đang mặc ở góc dưới trái");
            Assert.Less(wing.GetSiblingIndex(), costume.GetSiblingIndex(), "cánh trước");
            Assert.AreEqual(0, Count("Pick bag "), "kiếm, đá trong túi không tẩy được");
            Transform empty = Node("Pick empty 2");
            Assert.IsNotNull(empty);
            Assert.Less(costume.GetSiblingIndex(), empty.GetSiblingIndex(), "món đang mặc đứng trước, ô trống lấp kín khung");
        }

        [TestCase(SmithMode.Upgrade)]
        [TestCase(SmithMode.Careful)]
        public void Upgrade_has_no_tabs_and_a_plus_on_the_gear_stone_and_charm_slots(SmithMode mode)
        {
            Open(mode);
            Assert.IsNull(Node("Hành trang"), "không có tab Hành trang");
            Assert.IsNull(Node("Nâng cấp"), "không có tab Nâng cấp");
            Assert.IsNotNull(Slot("Left").Find("Plus"), "ô trang bị");
            Assert.IsNotNull(Slot("Charm").Find("Plus"), "ô bùa");
            Assert.IsNotNull(Cell(0).Find("Plus"), "ô đá đầu tiên");
            Assert.IsNull(Cell(1).Find("Plus"), "chỉ ô trống đầu tiên có +");
            Assert.IsNotNull(Slot("Left Label"), "chữ Chọn đồ trên ô trang bị");
            Assert.IsNotNull(Slot("Charm Label"), "chữ Chọn bùa trên ô bùa");
            Assert.IsNotNull(Slot("Grid").Find("Legend"), "chữ Chọn đá trên viền lưới");
        }

        [Test]
        public void No_window_has_the_bag_tab()
        {
            foreach (SmithMode mode in (SmithMode[])Enum.GetValues(typeof(SmithMode)))
            {
                Open(mode);
                Assert.IsNull(Node("Hành trang"), mode.ToString());
            }
        }

        [Test]
        public void Gear_wash_has_a_plus_on_its_first_free_cell_and_no_charm_slot()
        {
            Open(SmithMode.GearWash);
            Assert.IsNotNull(Cell(0).Find("Plus"));
            Assert.IsNull(Cell(1).Find("Plus"), "chỉ ô trống đầu tiên có +");
            Assert.IsNotNull(Slot("Grid").Find("Legend"), "chữ trên viền lưới");
            Assert.IsNull(Slot("Charm"));
        }

        [Test]
        public void Transmute_has_a_plus_on_the_source_the_target_and_the_item_grid()
        {
            Open(SmithMode.Transmute);
            Assert.IsNotNull(Slot("Left").Find("Plus"), "đồ nguồn");
            Assert.IsNotNull(Slot("Left Label"));
            Assert.IsNotNull(Slot("Right").Find("Plus"), "đồ đích");
            Assert.IsNotNull(Slot("Right Label"));
            Assert.IsNotNull(Cell(0).Find("Plus"), "vật phẩm chuyển hoá");

            Slot("Left").GetComponent<Button>().onClick.Invoke();
            Assert.IsNotNull(Node("Pick bag 0"), "bảng trang bị: kiếm");
            Assert.IsNull(Node("Pick bag 1"), "không có đá");
            Window.ClosePicker();
            Cell(0).GetComponent<Button>().onClick.Invoke();
            Assert.IsNull(Node("Pick bag 0"), "lưới cạnh ô trang bị: không có trang bị");
        }

        [Test]
        public void Fuse_picks_stones_from_the_grid_plus_and_asks_how_many()
        {
            Open(SmithMode.Fuse);
            Cell(0).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, Count("Pick bag "), "chỉ đá");
            Node("Pick bag 1").GetComponent<Button>().onClick.Invoke();
            Transform box = QuantityBox();
            Assert.IsNotNull(box, "hộp số lượng");
            Assert.AreEqual("10", box.GetComponentInChildren<InputField>().text, "mặc định: hết số đá");
            ButtonWithText(box, SmithSpec.Place).onClick.Invoke();
            Assert.AreEqual(10, _hud.SmithBench.GridUnits);
            Assert.IsNotNull(Cell(10).Find("Plus"));
        }

        [TestCase(SmithMode.Upgrade, false, 2)]
        [TestCase(SmithMode.Careful, false, 2)]
        [TestCase(SmithMode.Upgrade, true, 3)]
        [TestCase(SmithMode.Careful, true, 3)]
        public void The_gear_board_lists_worn_gear_first(SmithMode mode, bool gearFlag, int worn)
        {
            _smith.TakesWornGear = gearFlag;
            Open(mode);
            Window.OpenPicker(SmithPick.Gear);
            Assert.AreEqual(worn, Count("Pick worn "), gearFlag ? "vũ khí, cánh, cải trang" : "server chỉ có FeatureWorn: chỉ cánh và cải trang");
            Assert.AreEqual(1, Count("Pick bag "), "kiếm trong túi, không có đá");
            Transform wing = Node("Pick worn 207"), bag = Node("Pick bag 0");
            Assert.IsNotNull(wing.Find("Worn")?.GetComponent<Image>(), "icon đang mặc");
            Assert.Less(wing.GetSiblingIndex(), bag.GetSiblingIndex(), "đồ đang mặc đứng trước đồ trong túi");
            Assert.IsNotNull(Node("Pick empty " + (worn + 1)), "ô trống lấp kín khung");
            if (gearFlag) Assert.Less(Node("Pick worn 200").GetSiblingIndex(), wing.GetSiblingIndex(), "theo thứ tự ô trang bị: vũ khí trước cánh");
        }

        [Test]
        public void The_board_puts_worn_and_bag_items_under_their_own_titles()
        {
            _smith.TakesWornGear = true;
            Open(SmithMode.Upgrade);
            Window.OpenPicker(SmithPick.Gear);
            Transform worn = Node("Section " + SmithSpec.Picker.SectionWorn), bag = Node("Section " + SmithSpec.Picker.SectionBag);
            Assert.IsNotNull(worn, "tiêu đề Đang mặc");
            Assert.IsNotNull(bag, "tiêu đề Hành trang");
            float Y(Transform t) => -((RectTransform)t).anchoredPosition.y;
            Assert.Less(Y(worn), Y(Node("Pick worn 200")), "tiêu đề trên hàng đồ đang mặc");
            Assert.Less(Y(Node("Pick worn 200")), Y(bag), "đồ đang mặc trên tiêu đề Hành trang");
            Assert.Less(Y(bag), Y(Node("Pick bag 0")), "tiêu đề trên đồ trong túi");
            Window.OpenPicker(SmithPick.Stone);
            Assert.IsNull(Node("Section " + SmithSpec.Picker.SectionWorn), "bảng đá không có món đang mặc: không chia phần");
        }

        [Test]
        public void Charm_merge_shows_one_row_per_charm_and_lock_with_the_total()
        {
            ItemState items = _hud.State.Items;
            int first = items.Bag.Count;
            items.Bag.Add(new ItemStack { ItemId = SmithSpec.CharmFirst, Quantity = 1 });
            items.Bag.Add(new ItemStack { ItemId = SmithSpec.CharmFirst, Quantity = 2 });
            items.Bag.Add(new ItemStack { ItemId = SmithSpec.CharmFirst, Quantity = 1, Locked = true });
            items.BagOpen = items.Bag.Count;
            Open(SmithMode.CharmMerge);
            MethodInfo put = typeof(SmithWindow).GetMethod("SmithPut", BindingFlags.Instance | BindingFlags.NonPublic);
            for (int i = first; i < items.Bag.Count; i++) put.Invoke(Window, new object[] { i, items.Bag[i], items.Bag[i].Quantity });
            Assert.IsNotNull(Node("Charm 0"));
            Assert.IsNotNull(Node("Charm 1"), "bùa khoá là dòng riêng");
            Assert.IsNull(Node("Charm 2"), "hai chồng không khoá chung một dòng");
            // Destroy không chạy trong EditMode nên dòng của lần vẽ trước còn đó: đọc dòng vẽ sau cùng.
            Assert.AreEqual("x3", LastNode("Charm 0").Find("Quantity").GetComponent<Text>().text, "tổng hai chồng");
        }

        [Test]
        public void Inlay_without_gear_shows_a_hint_instead_of_six_shut_holes()
        {
            Open(SmithMode.Inlay);
            Assert.IsNotNull(Node("NoGear"));
            Assert.IsNull(Node("Socket 0"), "chưa có trang bị: không vẽ lỗ \"Chưa đục\"");
            ItemStack sword = _hud.State.Items.Bag[0];
            sword.Holes = 2; // Khảm chỉ nhận món còn lỗ trống
            Put(0, sword);
            Assert.IsNotNull(Node("Socket 0"), "có trang bị: hàng 6 lỗ của món");
        }

        void Quote(SmithQuote q) =>
            typeof(SmithWindow).GetMethod("OnSmithQuote", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, new object[] { q });

        /// <summary>Đặt vũ khí <paramref name="holes"/> lỗ, <paramref name="stars"/> sao rồi <paramref name="qty"/> vật phẩm <paramref name="material"/>.</summary>
        void OpenStep(SmithMode mode, int holes, int stars, int material = 0, int qty = 0)
        {
            ItemState items = _hud.State.Items;
            (items.Bag[0].Holes, items.Bag[0].Stars) = (holes, stars);
            if (material != 0) items.Bag[1] = new ItemStack { ItemId = material, Quantity = 20 };
            Open(mode);
            Put(0, items.Bag[0]);
            if (qty > 0) typeof(SmithWindow).GetMethod("SmithPut", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, new object[] { 1, items.Bag[1], qty });
        }

        [Test]
        public void Drilling_shows_the_hole_count_before_and_after()
        {
            OpenStep(SmithMode.Socket, 3, 0);
            var counts = new List<string>();
            foreach (Text t in _canvas.GetComponentsInChildren<Text>(true))
                if (t.name == "HoleCount") counts.Add(t.text);
            CollectionAssert.AreEquivalent(new[] { "3", "4" }, counts);
            Assert.AreEqual(6, Count("Hole "));
            Assert.AreEqual(SmithSpec.GearStepRow, Count("Cell "), "một hàng ô búa");
        }

        [TestCase(4, 1)]
        [TestCase(10, 0)]
        public void Star_board_marks_the_next_star_until_all_ten_are_on(int stars, int next)
        {
            OpenStep(SmithMode.StarUp, 0, stars);
            Assert.AreEqual(next, Count("Next Star"));
        }

        [Test]
        public void Slot_star_changes_colour_every_two_stars()
        {
            var seen = new List<string>();
            for (int n = 1; n <= GemSpec.MaxStars; n++)
                if (seen.Count == 0 || seen[seen.Count - 1] != HudGemSpec.Badge(n)) seen.Add(HudGemSpec.Badge(n));
            Assert.AreEqual(5, seen.Count);
            Assert.AreEqual(HudGemSpec.Badge(1), HudGemSpec.Badge(2));
            Assert.AreNotEqual(HudGemSpec.Badge(2), HudGemSpec.Badge(3));
        }

        [Test]
        public void A_full_material_row_opens_the_second_row()
        {
            OpenStep(SmithMode.StarUp, 0, 9, GemSpec.StarStone, 5);
            Assert.AreEqual(6, Count("Cell "));
            Open(SmithMode.StarUp);
            OpenStep(SmithMode.StarUp, 0, 9, GemSpec.StarStone, 8);
            Assert.AreEqual(12, Count("Cell "));
        }

        [Test]
        public void Split_shows_the_stones_it_will_give_back()
        {
            Open(SmithMode.Split);
            Put(0, _hud.State.Items.Bag[0]);
            Assert.AreEqual(0, Count("Cell "));
            var q = new SmithQuote { Job = SmithJob.Split, Ready = true, Text = "x" };
            q.Preview.Add(new ItemRow { ItemId = Stone1, Quantity = 3, Locked = true });
            q.Preview.Add(new ItemRow { ItemId = Stone1 + 2, Quantity = 1, Locked = true });
            Quote(q);
            Assert.AreEqual(2, Count("Cell "));
        }

        [Test]
        public void The_gear_board_leaves_out_title_cards()
        {
            const int Title = 723; // Đấu Trường Vô Song, loại 7: server không coi là trang bị
            ItemState items = _hud.State.Items;
            items.Bag.Add(new ItemStack { ItemId = Title, Quantity = 1 });
            items.BagOpen = items.Bag.Count;
            Open(SmithMode.Upgrade);
            Window.OpenPicker(SmithPick.Gear);
            Assert.AreEqual(1, Count("Pick bag "), "chỉ kiếm trong túi, không có thẻ danh hiệu");
            Assert.IsNull(Node("Pick bag " + (items.Bag.Count - 1)));
        }

        [Test]
        public void Tapping_the_gear_plus_opens_the_board_and_a_pick_places_the_gear()
        {
            _smith.TakesWornGear = true;
            Open(SmithMode.Upgrade);
            Slot("Left").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(Window.PickerOpen);

            Node("Pick worn 200").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(Window.PickerOpen, "chọn xong thì đóng bảng");
            Assert.IsNull(Node("Pick worn 200"));
            Assert.AreEqual(SmithWorn.Base, _hud.SmithBench.Request(false).Item, "hỏi giá với mã vũ khí đang mặc");
            Assert.IsNull(Slot("Left").Find("Plus"), "đã đặt: không còn dấu +");
            Assert.IsNull(Slot("Left Label"), "đã đặt: không còn chữ Chọn đồ");

            Window.OpenPicker(SmithPick.Gear);
            Assert.IsNull(Node("Pick worn 200"), "món đã đặt không hiện lại");
            Node("Pick bag 0").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(0, _hud.SmithBench.Request(false).Item, "đổi sang kiếm trong túi");
        }

        [Test]
        public void A_stone_pick_asks_how_many_and_fills_the_free_cells_by_default()
        {
            Open(SmithMode.Upgrade);
            Cell(0).GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, Count("Pick bag "), "chỉ đá");
            Node("Pick bag 1").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(Window.PickerOpen);
            Transform box = QuantityBox();
            Assert.IsNotNull(box, "hộp số lượng");
            Assert.AreEqual("10", box.GetComponentInChildren<InputField>().text, "mặc định: hết số đá (18 ô trống)");
            ButtonWithText(box, SmithSpec.Place).onClick.Invoke();
            Assert.AreEqual(10, _hud.SmithBench.GridUnits);
            Assert.IsNotNull(Cell(10).Find("Plus"), "dấu + dời tới ô trống kế tiếp");
        }

        [Test]
        public void The_charm_goes_to_its_own_slot_not_the_stone_grid()
        {
            ItemState items = _hud.State.Items;
            items.Bag.Add(new ItemStack { ItemId = SmithSpec.CharmFirst, Quantity = 2 });
            items.BagOpen = items.Bag.Count;
            Open(SmithMode.Upgrade);
            Slot("Charm").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(1, Count("Pick bag "), "chỉ bùa");
            Node("Pick bag 2").GetComponent<Button>().onClick.Invoke();
            Assert.IsNull(Slot("Charm").Find("Plus"));
            Assert.IsNotNull(Slot("Charm").Find("Item"), "bùa ở ô bùa");
            Assert.IsNotNull(Cell(0).Find("Plus"), "lưới đá vẫn trống");
            Assert.IsNull(Cell(0).Find("Item"));
        }

        [Test]
        public void The_board_says_so_when_there_is_nothing_to_pick()
        {
            _hud.State.Items.Bag[0] = null;
            Array.Clear(_hud.State.Items.Equipped, 0, _hud.State.Items.Equipped.Length);
            Open(SmithMode.Upgrade);
            Window.OpenPicker(SmithPick.Gear);
            Assert.IsNotNull(Node("Empty"), "lời không có trang bị");
            Assert.AreEqual(0, Count("Pick "));
            Window.OpenPicker(SmithPick.Charm);
            Assert.IsNotNull(Node("Empty"), "lời không có bùa");
        }

        [Test]
        public void Old_server_and_other_windows_show_only_the_bag()
        {
            _smith.TakesWorn = false;
            Open(SmithMode.Upgrade);
            Window.OpenPicker(SmithPick.Gear);
            Assert.AreEqual(0, Count("Pick worn "), "server cũ");
            Assert.IsNotNull(Node("Pick bag 0"));

            _smith.TakesWorn = true;
            foreach (SmithMode mode in new[] { SmithMode.Transmute, SmithMode.Split, SmithMode.Reelement })
            {
                Open(mode);
                Window.OpenPicker(SmithPick.Any);
                Assert.AreEqual(0, WornCount(), mode.ToString());
            }
        }

        [Test]
        public void Picking_the_worn_wing_sends_its_code_and_the_board_leaves_it_out()
        {
            Open(SmithMode.GearWash);
            Window.OpenPicker(SmithPick.Any);
            Node("Pick worn 207").GetComponent<Button>().onClick.Invoke();
            SmithBench b = _hud.SmithBench;
            CollectionAssert.Contains(b.Request(false).Slots, 207);
            CollectionAssert.Contains(_smith.Sent[_smith.Sent.Count - 1].Slots, 207, "hỏi giá với mã của món đang mặc");
            Assert.IsNotNull(Cell(0).Find("Item"), "cánh ở ô đầu");
            Window.OpenPicker(SmithPick.Any);
            Assert.IsNull(Node("Pick worn 207"), "món đã đặt không hiện lại");
            Assert.IsNotNull(Node("Pick worn 208"));
        }

        [Test]
        public void Gear_wash_follows_the_worn_wing_through_the_equipment_packet()
        {
            Open(SmithMode.GearWash);
            Put(207, WornWing);
            SmithBench b = _hud.SmithBench;
            CollectionAssert.Contains(b.Request(false).Slots, 207);

            // Gói Equipment sau lần tẩy: cùng món, bản mới.
            _hud.State.Items.Equipped[ItemSpec.EquipSlots[SmithSpec.WingType]] = new ItemStack { ItemId = Wing, Quantity = 1, Plus = 3, Locked = true };
            _hud.ServerUpdated();
            CollectionAssert.Contains(b.Request(false).Slots, 207, "vẫn là cánh đang mặc");

            // Cởi cánh ra: món không còn ở ô đó, bỏ khỏi cửa sổ.
            _hud.State.Items.Equipped[ItemSpec.EquipSlots[SmithSpec.WingType]] = null;
            _hud.ServerUpdated();
            CollectionAssert.DoesNotContain(b.Request(false).Slots, 207);
        }
    }
}
