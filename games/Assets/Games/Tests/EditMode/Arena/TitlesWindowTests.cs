using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Screens;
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
