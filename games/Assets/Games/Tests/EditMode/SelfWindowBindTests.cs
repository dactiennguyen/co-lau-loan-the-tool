using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.Core.Text;
using Games.Core.Skills;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Bản thân cập nhật tại chỗ khi gói server tới (<c>SelfWindow.Bind</c>, docs/remake/unity-refactor.md#h-tách-hudwindows): node,
    /// thẻ, chỗ cuộn túi, bảng Cộng điểm và bảng Chi tiết món giữ nguyên, chỉ ô có món đổi dựng lại; đổi khung thì dựng lại như trước.
    /// Cửa sổ có đăng ký dịch vụ gỡ đăng ký khi đóng và khi HUD bị huỷ.
    /// </summary>
    public class SelfWindowBindTests
    {
        GameObject _canvas;
        WorldHud _hud;
        Transform _root;

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _root = root.transform;
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 10 }, null);
            HudState s = _hud.State;
            s.Money.Xu = 100;
            s.Character.Potential = 3;
            s.Items.Bag.Clear();
            s.Items.Bag.Add(new ItemStack { ItemId = 130, Uid = "a" });
            s.Items.Bag.Add(new ItemStack { ItemId = 286, Uid = "b" });
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        [Test]
        public void Id_line_is_empty_until_the_server_sends_the_id_then_updates_in_place()
        {
            _hud.State.Character.Id = 0;
            _hud.OpenSelf(0);
            Text id = Find(Find(_root, "Self"), "Id").GetComponent<Text>();
            Assert.AreEqual("ID: ", id.text, "server cũ không gửi SelfId: không hiện số 0");
            _hud.State.Character.Id = 100_005_131; // gói SelfId tới sau khi đã mở Bản thân
            _hud.ServerUpdated();
            Assert.AreEqual("ID: 100005131", Find(Find(_root, "Self"), "Id").GetComponent<Text>().text);
        }

        [Test]
        public void Stats_toggle_shows_once_the_server_sends_the_flag()
        {
            _hud.OpenSelf(1);
            GameObject box = Find(Find(_root, "Self"), "HideStats").gameObject;
            Assert.IsFalse(box.activeSelf, "server cũ: không có ô Ẩn Chỉ Số");
            _hud.State.Character.StatsToggle = true;
            _hud.ServerUpdated();
            Assert.IsTrue(box.activeInHierarchy);
            Assert.AreEqual("Ẩn Chỉ Số", Find(Find(_root, "Self"), "HideStatsLabel").GetComponent<Text>().text);
        }

        [Test]
        public void Costume_popup_goes_stale_when_the_server_ends_the_term()
        {
            ItemState items = _hud.State.Items;
            ItemStack Costume(CostumeTermKind kind) => new ItemStack { ItemId = 799, Term = new CostumeTerm(kind, kind == CostumeTermKind.Until ? long.MaxValue : 0) };
            items.Equipped[2] = Costume(CostumeTermKind.Until);
            items.Bag[0] = Costume(CostumeTermKind.Until);
            Assert.IsTrue(ItemInfoWindow.StillCounting(items, 2, -1), "đang mặc");
            Assert.IsTrue(ItemInfoWindow.StillCounting(items, -1, 0), "trong túi");
            Assert.IsTrue(ItemInfoWindow.StillCounting(items, -1, -1), "bảng không gắn ô nào");
            items.Equipped[2] = null; // hết hạn: server cất món về túi
            items.Bag[0] = Costume(CostumeTermKind.Ended);
            Assert.IsFalse(ItemInfoWindow.StillCounting(items, 2, -1));
            Assert.IsFalse(ItemInfoWindow.StillCounting(items, -1, 0));
            Assert.IsFalse(ItemInfoWindow.StillCounting(items, -1, 99), "ô ngoài túi");
            StashState stash = _hud.State.Stash;
            stash.Slots = new[] { Costume(CostumeTermKind.Until), Costume(CostumeTermKind.Ended) };
            Assert.IsTrue(ItemInfoWindow.StillCounting(items, -1, -1, stash, 0), "trong Kho đồ");
            Assert.IsFalse(ItemInfoWindow.StillCounting(items, -1, -1, stash, 1));
            Assert.IsFalse(ItemInfoWindow.StillCounting(items, -1, -1, stash, 99), "ô ngoài kho");
        }

        [Test]
        public void Server_update_keeps_nodes_tab_scroll_and_add_point_box()
        {
            _hud.OpenSelf(0);
            Transform win = Find(_root, "Self");
            GameObject close = Find(win, "Close").gameObject;
            GameObject item0 = Find(win, "Item 0").gameObject, item1 = Find(win, "Item 1").gameObject;
            ScrollRect grid = Find(win, "BagGrid").GetComponent<ScrollRect>();
            grid.content.anchoredPosition = new Vector2(0, 40);

            Press(Find(win, L.T("self.tab.stats")));
            Assert.AreEqual(1, _hud._windows.SelfTab);
            Press(Find(win, AttributeSpec.Names[0] + " Plus"));
            Assert.AreEqual(0, _hud._windows.AddPointStat, "bảng Cộng điểm mở");
            GameObject addPoint = Find(win, "AddPoint").gameObject;

            HudState s = _hud.State;
            s.Money.Xu = 12345;
            s.Character.Potential = 7;
            s.Character.Attributes[0] = 42;
            s.Items.Bag[1] = new ItemStack { ItemId = 286, Uid = "b", Quantity = 1, Plus = 3 };
            s.Items.Bag.Add(new ItemStack { ItemId = 130, Uid = "c" });
            _hud.ServerUpdated();

            Assert.AreSame(win, Find(_root, "Self"), "không dựng lại cửa sổ");
            Assert.IsTrue(close != null && close.transform.IsChildOf(win), "nút đóng giữ nguyên");
            Assert.AreEqual(1, _hud._windows.SelfTab, "giữ thẻ Chỉ số");
            Assert.IsTrue(addPoint != null && addPoint.transform.IsChildOf(win), "giữ bảng Cộng điểm");
            Assert.AreEqual(AttributeSpec.PointsLine + 7, Find(addPoint.transform, "Points").GetComponent<Text>().text, "chữ của bảng Cộng điểm cập nhật");
            Assert.AreEqual("12.345", Find(win, "Xu Value").GetComponent<Text>().text);
            Assert.AreEqual("7", Find(win, "Potential").GetComponent<Text>().text);
            Assert.AreEqual("42", Find(win, AttributeSpec.Names[0] + " Value").GetComponent<Text>().text);
            Assert.IsTrue(item0 != null, "ô túi không đổi giữ node");
            Assert.IsTrue(item1 == null, "ô có món đổi dựng lại");
            Transform newItem1 = Find(win, "Item 1");
            Assert.IsNotNull(newItem1);
            Assert.AreEqual(newItem1.parent.GetChild(item0.transform.GetSiblingIndex() + 2), newItem1, "ô mới ở đúng chỗ cũ (sau Cell 1)");
            Assert.AreEqual("Cell 1", newItem1.parent.GetChild(newItem1.GetSiblingIndex() - 1).name);
            Assert.IsNotNull(Find(win, "Item 2"), "ô trống có món mới");
            Assert.AreSame(grid, Find(win, "BagGrid").GetComponent<ScrollRect>());
            Assert.AreEqual(40, grid.content.anchoredPosition.y, 1e-3f, "giữ chỗ cuộn túi");
        }

        [Test]
        public void Add_many_all_button_fills_the_points_left_without_sending()
        {
            _hud.OpenSelf(0);
            Transform win = Find(_root, "Self");
            Press(Find(win, L.T("self.tab.stats")));
            Press(Find(win, AttributeSpec.Names[0] + " Plus"));
            Press(Find(win, AttributeSpec.AddMany));
            Transform box = Find(_canvas.transform, "Chat Dialog");
            InputField field = Find(box, "Input").GetComponent<InputField>();
            RectTransform input = (RectTransform)field.transform, all = (RectTransform)Find(box, AttributeSpec.AddAll);
            Assert.AreEqual(input.anchoredPosition.y, all.anchoredPosition.y, 1e-3f, "cùng hàng với ô nhập");
            Assert.Greater(all.anchoredPosition.x, input.anchoredPosition.x, "bên phải ô nhập");

            field.text = "1";
            _hud.State.Character.Potential = 7; // điểm đổi khi hộp đang mở
            Press(all);
            Assert.AreEqual("7", field.text, "điền số điểm còn lại, thay số đã gõ");
            Assert.AreEqual(7, _hud.State.Character.Potential, "chưa cộng tới khi bấm OK");
            Assert.IsTrue(box != null, "hộp vẫn mở");
        }

        [Test]
        public void Item_info_box_stays_open_through_an_update()
        {
            _hud.OpenSelf(0);
            Transform win = Find(_root, "Self");
            Press(Find(win, "Item 0"));
            GameObject info = Find(win, ItemInfoWindow.PopupName).gameObject;

            _hud.State.Money.Xu = 5;
            _hud.ServerUpdated();
            Assert.IsTrue(info != null && info.transform.IsChildOf(win), "bảng Chi tiết món không bị huỷ");
            Assert.AreEqual("5", Find(win, "Xu Value").GetComponent<Text>().text, "không chờ bảng đóng mới cập nhật");
        }

        [Test]
        public void Online_items_without_uid_keep_their_cells_when_rebuilt_as_new_objects()
        {
            // Gói Online dựng ItemStack mới mỗi lần, không có Uid (RemoteWorldSource.Stack).
            HudState s = _hud.State;
            s.Items.Bag.Clear();
            s.Items.Bag.Add(new ItemStack { ItemId = 130, Quantity = 2 });
            s.Items.Bag.Add(new ItemStack { ItemId = 286, Quantity = 1, Plus = 9 });
            _hud.OpenSelf(0);
            Transform win = Find(_root, "Self");
            GameObject item0 = Find(win, "Item 0").gameObject, item1 = Find(win, "Item 1").gameObject;

            s.Items.Bag.Clear();
            s.Items.Bag.Add(new ItemStack { ItemId = 130, Quantity = 2 });
            s.Items.Bag.Add(new ItemStack { ItemId = 286, Quantity = 1, Plus = 9 });
            s.Money.Xu = 77;
            _hud.ServerUpdated();

            Assert.IsTrue(item0 != null && item1 != null, "cùng món, đối tượng mới: ô giữ nguyên");
            Assert.AreEqual("77", Find(win, "Xu Value").GetComponent<Text>().text);
        }

        [Test]
        public void Shape_change_rebuilds_after_the_item_box_closes()
        {
            _hud.OpenSelf(0);
            Transform win = Find(_root, "Self");
            Press(Find(win, "Item 0"));
            GameObject info = Find(win, ItemInfoWindow.PopupName).gameObject;

            _hud.State.Items.BagOpen += 8; // thêm ô túi: khung lưới đổi
            _hud.ServerUpdated();
            Assert.AreSame(win, Find(_root, "Self"), "đang xem món: chưa dựng lại");
            UnityEngine.Object.DestroyImmediate(info);
            _hud.RetryWindows();
            Transform rebuilt = Find(_root, "Self");
            Assert.IsNotNull(rebuilt);
            Assert.AreNotSame(win, rebuilt, "bảng đóng: dựng lại theo khung mới");
            Assert.AreEqual(0, _hud._windows.SelfTab);
        }

        [Test]
        public void Newbie_guide_targets_come_from_the_kept_nodes()
        {
            HudWindows w = _hud._windows;
            Assert.IsNull(w.SelfTabButton(SelfWindow.StatsTab), "Bản thân đóng");
            _hud.OpenSelf(0);
            Assert.AreEqual(L.T("self.tab.stats"), w.SelfTabButton(SelfWindow.StatsTab).name);
            Assert.AreEqual(L.T("self.tab.skills"), w.SelfTabButton(SelfWindow.SkillsTab).name);
            Assert.IsNull(w.SelfStatPlus(0), "thẻ Chỉ số chưa hiện");
            Press(w.SelfTabButton(SelfWindow.StatsTab));
            Assert.AreEqual(AttributeSpec.Names[2] + " Plus", w.SelfStatPlus(2).name);
            Press(w.SelfTabButton(SelfWindow.SkillsTab));
            Assert.IsNull(w.SelfStatPlus(2));
            Assert.IsNull(w.SelfUpgrade, "chưa chọn kỹ năng: nút Nâng cấp ẩn");
            List<SkillDef> tree = SkillTreeData.Tree?.Tree((int)Element.Fire);
            if (tree == null || tree.Count == 0) return; // bảng kỹ năng không có trong project
            RectTransform cell = w.SelfSkillCell(tree[0].Id);
            Assert.AreEqual("Icon " + tree[0].Id, cell.name);
            _hud.State.Character.SkillPoints = 9;
            _hud.ServerUpdated();
            Assert.AreSame(cell, w.SelfSkillCell(tree[0].Id), "cây kỹ năng giữ node khi cập nhật");
        }

        sealed class FakeSmith : ISmithService
        {
            public IReadOnlyDictionary<int, int> CharmLimits => null;
            public int Listeners => (Quoted?.GetInvocationList().Length ?? 0) + (Finished?.GetInvocationList().Length ?? 0)
                + (Previewed?.GetInvocationList().Length ?? 0) + (Refused?.GetInvocationList().Length ?? 0)
                + (AutoPicked?.GetInvocationList().Length ?? 0);
            public bool Send(SmithRequest request) => true;
            public event Action<SmithQuote> Quoted;
            public event Action<SmithResult> Finished;
            public event Action<SmithPreview> Previewed;
            public event Action<string> Refused;
            public bool RefusalShown => true;
            public int RefusedOpcode => -1;
            public int Pending => 0;
            public void Tick(float dt) { }
            public bool CanAutoStones => false;
            public bool TakesWorn => false;
            public bool TakesWornGear => false;
            public bool AutoStones(int item, bool careful) => false;
            public event Action<SmithAutoPick> AutoPicked;
        }

        [Test]
        public void Smith_unsubscribes_on_close_and_on_hud_teardown()
        {
            var smith = new FakeSmith();
            _hud._windows.Smith(SmithMode.Upgrade, smith);
            Assert.AreEqual(5, smith.Listeners);
            _hud._windows.Close();
            Assert.AreEqual(0, smith.Listeners, "đóng: OnHide gỡ nghe");

            _hud._windows.Smith(SmithMode.Upgrade, smith);
            _hud._windows.Smith(SmithMode.Upgrade, smith);
            Assert.AreEqual(5, smith.Listeners, "mở lại: cửa sổ cũ gỡ trước khi cửa sổ mới nghe");
            _hud._windows.Teardown();
            Assert.AreEqual(0, smith.Listeners, "HUD huỷ mà không đóng: Teardown gỡ nghe");
            Assert.IsNull(_hud._windows.Current);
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
    }
}
