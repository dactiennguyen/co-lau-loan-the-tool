using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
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
    /// <summary>
    /// Cửa sổ Danh hiệu với sổ nhiều dòng (game-server/docs/rules/arena.md#danh-hiệu, giao thức 14): mỗi danh hiệu đã có một dòng,
    /// nút Đeo / Tháo theo dòng đang chọn, sổ đổi (gói của server) thì vẽ lại tại chỗ, giữ tab và dòng đang chọn.
    /// </summary>
    public class TitlesWindowTests
    {
        const long Day = 86_400_000;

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
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 40 }, null);
            TitleState t = _hud.State.Titles;
            t.Entries.Clear();
            t.Entries.Add(Row(723, 7 * Day));
            t.Entries.Add(Row(726, 30 * Day));
            t.Worn = 726;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            Object.DestroyImmediate(_canvas);
        }

        static TitleState.TitleEntry Row(int id, long left) => new TitleState.TitleEntry
        {
            ItemId = id, Group = TitleState.ArenaGroup, Owned = true, ExpiresMs = left, Name = "DH " + id, Desc = "mo ta", Icon = 1, Graphic = 1,
            Source = "nguon",
        };

        [Test]
        public void Every_owned_title_has_a_row_and_the_selected_one_can_be_worn_or_removed()
        {
            _hud.Windows.Titles();
            Transform win = Find(_root, "Titles");
            Transform rows = Find(win, "Rows"), right = Find(win, "Right");
            Assert.AreEqual("DH 723", Text(Find(rows, "Row 0"), "Name"));
            Assert.AreEqual("DH 726", Text(Find(rows, "Row 1"), "Name"));
            Assert.AreEqual(TitlesWindow.ExpiryText(7 * Day), Text(Find(rows, "Row 0"), "State"));
            Assert.AreEqual(L.F("titles.state.worn", ("left", TitlesWindow.ExpiryText(30 * Day))), Text(Find(rows, "Row 1"), "State"));

            // Mở ra chọn sẵn danh hiệu đang đeo: nút Tháo.
            Assert.AreEqual("DH 726", Text(right, "Name"));
            Assert.IsNull(Find(right, L.T("titles.button.wear")));
            Press(Find(right, L.T("titles.button.remove")));
            Assert.AreEqual(-1, _hud.State.Titles.Worn, "Tháo: sổ giữ đủ hai dòng");
            Assert.AreEqual(2, _hud.State.Titles.Entries.Count);
            Assert.AreEqual(TitlesWindow.ExpiryText(30 * Day), Text(Find(rows, "Row 1"), "State"));

            // Chọn dòng khác rồi Đeo.
            Press(Find(rows, "Row 0"));
            Assert.AreEqual("DH 723", Text(right, "Name"));
            Press(Find(right, L.T("titles.button.wear")));
            Assert.AreEqual(723, _hud.State.Titles.Worn);
            Assert.IsNotNull(Find(right, L.T("titles.button.remove")));
        }

        [Test]
        public void A_changed_book_redraws_the_open_window_in_place_and_keeps_the_selected_row()
        {
            _hud.Windows.Titles();
            Transform win = Find(_root, "Titles");
            Transform rows = Find(win, "Rows"), right = Find(win, "Right");
            Press(Find(rows, "Row 0"));
            Assert.AreEqual("DH 723", Text(right, "Name"));

            // Server: danh hiệu đang đeo 726 hết hạn (gói Titles mới không còn dòng đó), 723 còn 6 ngày.
            TitleState t = _hud.State.Titles;
            t.Entries.Clear();
            t.Entries.Add(Row(723, 6 * Day));
            t.Worn = -1;
            _hud.ServerUpdated();

            Assert.AreSame(win, Find(_root, "Titles"), "không dựng lại cửa sổ");
            Assert.IsNull(Find(rows, "Row 1"), "dòng hết hạn không còn");
            Assert.AreEqual(TitlesWindow.ExpiryText(6 * Day), Text(Find(rows, "Row 0"), "State"), "hạn còn lại theo gói mới");
            Assert.AreEqual("DH 723", Text(right, "Name"), "giữ dòng đang chọn");
            Assert.IsNotNull(Find(right, L.T("titles.button.wear")));

            // Server: dùng thẻ mới, 726 vào sổ và được đeo; dòng đang chọn vẫn là 723.
            t.Entries.Add(Row(726, 30 * Day));
            t.Worn = 726;
            _hud.ServerUpdated();
            Assert.AreEqual(L.F("titles.state.worn", ("left", TitlesWindow.ExpiryText(30 * Day))), Text(Find(rows, "Row 1"), "State"));
            Assert.AreEqual("DH 723", Text(right, "Name"));

            // Sổ rỗng: chữ danh sách trống, không còn nút.
            t.Entries.Clear();
            t.Worn = -1;
            _hud.ServerUpdated();
            Assert.IsNull(Find(rows, "Row 0"));
            Assert.AreEqual(L.T("titles.list.empty"), Text(rows, "Empty"));
            Assert.IsNull(Find(right, L.T("titles.button.wear")));
        }

        [Test]
        public void A_changed_book_does_nothing_when_the_window_is_closed()
        {
            _hud.Windows.Titles();
            _hud.CloseAll();
            _hud.State.Titles.Entries.Clear();
            _hud.ServerUpdated();
            Assert.IsNull(Find(_root, "Titles"));
        }

        /// <summary>Hình trong sổ là tấm .fx của danh hiệu đang chọn: 0,66 × nửa cỡ tấm, giữa ô hình, chân cách đáy ô 2, đỉnh
        /// không chui xuống dưới hàng tab.</summary>
        [Test]
        public void The_picture_plays_the_sheet_of_the_selected_title([ValueSource(nameof(TitleIds))] int item)
        {
            TitleState t = _hud.State.Titles;
            t.Entries.Clear();
            TitleState.TitleEntry row = Row(item, Day);
            row.Graphic = -1; // lấy ở bảng vật phẩm, như khi Online
            t.Entries.Add(row);
            t.Worn = item;
            _hud.Windows.Titles();

            var art = (RectTransform)Find(Find(_root, "Titles"), "Art");
            Assert.IsNotNull(art, "không có hình");
            Assert.GreaterOrEqual(art.GetComponent<TitlePicture>().Step, 0);
            FxAction action = CharacterExtraArt.Load().Fx(ItemArt.Catalog.Get(item).graphic, out _).Action(0);
            float unit = HudStageSpec.Scale;
            Assert.AreEqual(HudTitlesSpec.Art.center.x, art.anchoredPosition.x / unit + action.Width * 0.66f / 4, 0.01f, "giữa ô");
            Assert.AreEqual(156, -art.anchoredPosition.y / unit + action.Height * 0.66f / 2, 0.01f, "chân: đáy ô 158 − 2");
        }

        /// <summary>Trên đầu: 0,85 × nửa cỡ tấm, giữa ngang thân, chân vẫn ở trên tên 2 điểm như game gốc.</summary>
        [Test]
        public void The_title_above_the_head_shrinks_and_keeps_its_foot()
        {
            var go = new GameObject("Label", typeof(RectTransform));
            try
            {
                const float unit = 2, center = 7, top = 11;
                var label = new CharacterLabel((RectTransform)go.transform, CharacterFxArt.Load(), unit);
                label.ShowTitle(723, 0);
                label.Place(center, top);
                Assert.AreEqual(723, label.Title);
                FxAction action = CharacterExtraArt.Load().Fx(ItemArt.Catalog.Get(723).graphic, out _).Action(0);
                Vector2 at = ((RectTransform)Find(go.transform, "Title")).anchoredPosition / unit;
                int nameTop = CharacterLabelLayout.NameTop(0, LabelSpec.NameLineHeight);
                Assert.AreEqual(center, at.x + action.Width * 0.85f / 4, 0.01f, "giữa thân");
                Assert.AreEqual(top - nameTop + 2, at.y - action.Height * 0.85f / 2, 0.01f, "chân trên tên 2 điểm");
            }
            finally { Object.DestroyImmediate(go); }
        }

        static readonly int[] TitleIds = Games.Dev.MockPlayers.TitleIds;

        /// <summary>Bảng vật phẩm chỉ còn 16 danh hiệu của bản làm lại (docs/remake/title-art.md#8-gắn-vào-game) và thẻ 7 ngày 737: không cái
        /// nào dùng lại hình, icon của game gốc.</summary>
        [Test]
        public void The_catalog_has_only_the_sixteen_remake_titles()
        {
            var ids = new System.Collections.Generic.List<int>();
            for (int id = 0; id < 1000; id++)
                if (ItemArt.Catalog.Get(id) is Games.Core.Items.ItemDef d && d.type == 7) ids.Add(id);
            CollectionAssert.AreEquivalent(System.Linq.Enumerable.Append(TitleIds, 737), ids);
            Assert.AreEqual(ItemArt.Catalog.Get(726).graphic, ItemArt.Catalog.Get(737).graphic, "thẻ 7 ngày của cùng danh hiệu");
            Assert.AreEqual(16, System.Linq.Enumerable.Count(System.Linq.Enumerable.Distinct(System.Linq.Enumerable.Select(TitleIds, i => ItemArt.Catalog.Get(i).graphic))));
        }

        /// <summary>Mỗi danh hiệu có tấm, icon riêng, và mọi bước của vòng lặp đều vẽ được.</summary>
        [Test]
        public void Every_title_has_its_sheet_and_icon([ValueSource(nameof(TitleIds))] int item)
        {
            Games.Core.Items.ItemDef d = ItemArt.Catalog.Get(item);
            Assert.AreEqual(d.graphic - 9400, d.icon - 416, "icon theo thứ tự tấm");
            FxSheet sheet = CharacterExtraArt.Load().Fx(d.graphic, out Texture2D image);
            Assert.IsNotNull(image);
            Assert.IsNotNull(ItemArt.Icon(d.icon));
            FxAction action = sheet.Action(0);
            Assert.AreEqual(1, action.Hold, "40 ms một nhịp");
            for (int tick = 0; tick < action.Ticks.Length; tick++)
                Assert.GreaterOrEqual(CharacterLabelLayout.TitleStep(action, tick, 0), 0);
            foreach (FxFrame f in sheet.Frames)
                Assert.IsTrue(f.X + f.Width <= image.width && f.Y + f.Height <= image.height, "mảnh nằm trong tấm");
        }

        static string Text(Transform parent, string name)
        {
            Transform t = Find(parent, name);
            Assert.IsNotNull(t, "không thấy " + name);
            return t.GetComponent<Text>().text;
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
