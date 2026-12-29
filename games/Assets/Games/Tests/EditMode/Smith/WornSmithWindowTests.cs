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
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Tab Hành trang của Pháp sư hiện cánh, cải trang đang mặc ở đầu, có dấu "Đang mặc" (chủ game 29/12,
    /// game-server/docs/rules/smith.md#đồ-đang-mặc): chỉ khi server có cờ và cửa sổ là Nâng cấp hay Tẩy cánh / cải trang.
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

        /// <summary>Mở cửa sổ ở tab Hành trang (tab 1), như cảnh mock <c>smith-bag</c>.</summary>
        void Open(SmithMode mode)
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _hud._windows.Smith(mode, _smith);
            typeof(SmithWindow).GetMethod("SmithTab", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, new object[] { 1 });
        }

        ItemStack WornWing => _hud.State.Items.Equipped[ItemSpec.EquipSlots[SmithSpec.WingType]];

        int WornCount()
        {
            int n = 0;
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("Worn ", StringComparison.Ordinal)) n++;
            return n;
        }

        Transform Node(string name)
        {
            foreach (Transform t in _canvas.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        [TestCase(SmithMode.Upgrade)]
        [TestCase(SmithMode.Careful)]
        [TestCase(SmithMode.GearWash)]
        public void Worn_wing_and_costume_head_the_bag_tab(SmithMode mode)
        {
            Open(mode);
            Transform wing = Node("Worn 207"), costume = Node("Worn 208");
            Assert.IsNotNull(wing, "cánh đang mặc");
            Assert.IsNotNull(costume, "cải trang đang mặc");
            Assert.AreEqual(2, WornCount(), "vũ khí đang mặc vẫn phải cởi ra: chỉ cánh và cải trang");
            Assert.IsNotNull(wing.Find("Worn")?.GetComponent<Image>(), "icon đang mặc ở góc dưới trái");
            Assert.Less(wing.GetSiblingIndex(), costume.GetSiblingIndex(), "cánh trước");
            Transform bag = Node(mode == SmithMode.GearWash ? "Empty 2" : "Bag 0");
            Assert.IsNotNull(bag);
            Assert.Less(costume.GetSiblingIndex(), bag.GetSiblingIndex(), "món đang mặc đứng trước món trong túi");
        }

        [Test]
        public void Old_server_and_other_windows_show_only_the_bag()
        {
            _smith.TakesWorn = false;
            Open(SmithMode.Upgrade);
            Assert.IsNull(Node("Worn 207"), "server cũ");
            Assert.IsNotNull(Node("Bag 0"));

            _smith.TakesWorn = true;
            foreach (SmithMode mode in new[] { SmithMode.Transmute, SmithMode.Split, SmithMode.Reelement })
            {
                Open(mode);
                Assert.IsNull(Node("Worn 207"), mode.ToString());
            }
        }

        [Test]
        public void Picking_the_worn_wing_sends_its_code_and_leaves_a_placeholder()
        {
            Open(SmithMode.Upgrade);
            Put(207, WornWing);
            SmithBench b = _hud.SmithBench;
            Assert.AreEqual(207, b.Request(false).Item);
            Assert.AreEqual(207, _smith.Sent[_smith.Sent.Count - 1].Item, "hỏi giá với mã của món đang mặc");
            Transform wing = Node("Worn 207");
            Assert.IsNotNull(wing, "giữ chỗ");
            Assert.IsNull(wing.Find("Worn"), "đã đặt: ô trống, không còn icon");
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
