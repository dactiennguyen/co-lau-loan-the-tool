using System;
using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Gốc của một cửa sổ HUD tách khỏi <see cref="HudWindows"/>: giữ state của riêng cửa sổ, dựng khung qua host
    /// (<see cref="Begin"/>, <see cref="Dialog(string, string, Rect, Vector4)"/>, <see cref="Win(string, string, Rect, float)"/>) để
    /// host biết cửa sổ nào đang mở và gọi <see cref="OnHide"/> khi đóng. Hàm dựng không trạng thái lấy từ <see cref="HudChrome"/>
    /// (<c>using static</c>). Gọi sang cửa sổ khác luôn qua <see cref="Host"/> (<c>Host.ItemInfo(…)</c>), không giữ đối tượng cửa sổ khác.
    /// Nằm cạnh <see cref="HudWindows"/> (không ở <c>UI/Framework</c>) vì cần <see cref="WorldHud"/> và <see cref="HudState"/> của Screens.
    /// </summary>
    abstract class HudWindowBase
    {
        protected HudWindowBase(HudWindows host) => Host = host;

        protected HudWindows Host { get; }

        protected WorldHud Hud => Host.Hud;


        /// <summary>Tên cửa sổ đang mở (của bất kỳ cửa sổ nào), null khi không mở gì.</summary>
        protected string Current => Host.Current;

        protected Transform CurrentRoot => Host.CurrentRoot;

        /// <summary>Đóng cửa sổ đang mở rồi dựng gốc mới (lớp chặn chạm phủ cả HUD), ghi cửa sổ này là chủ.</summary>
        protected RectTransform Begin(string name, bool outsideCloses)
        {
            RectTransform root = Host.Begin(name, outsideCloses);
            Host.Own(this);
            return root;
        }

        protected RectTransform Dialog(string name, string title, float x, float y, float w, float h,
            float growL = 0, float growT = 0, float growR = 0, float growB = 0)
        {
            RectTransform content = Host.Dialog(name, title, x, y, w, h, growL, growT, growR, growB);
            Host.Own(this);
            return content;
        }

        protected RectTransform Dialog(string name, string title, Rect box, Vector4 grow = default)
        {
            RectTransform content = Host.Dialog(name, title, box, grow);
            Host.Own(this);
            return content;
        }

        protected RectTransform Win(string name, string title, float left, float top, float w, float h, float scale = 1)
        {
            RectTransform content = Host.Win(name, title, left, top, w, h, scale);
            Host.Own(this);
            return content;
        }

        protected RectTransform Win(string name, string title, Rect box, float scale = 1)
        {
            RectTransform content = Host.Win(name, title, box, scale);
            Host.Own(this);
            return content;
        }

        protected void Close() => Host.Close();

        /// <summary>
        /// Nút đóng (góc phải trên) của khung <see cref="Dialog(string, string, Rect, Vector4)"/> vừa dựng: đóng rồi chạy <paramref name="then"/>.
        /// Chỉ nút đóng: cửa sổ bị thay bởi cửa sổ khác thì không chạy.
        /// </summary>
        protected static void AfterCloseButton(RectTransform content, System.Action then)
        {
            Transform close = content.parent != null ? content.parent.Find("Close") : null;
            if (close != null && close.TryGetComponent(out UnityEngine.UI.Button b)) b.onClick.AddListener(() => then());
        }

        /// <summary>Bấm nút theo đường dẫn tên trong cửa sổ đang mở (UiMock, <c>OpenByName</c>).</summary>
        protected bool Press(string path) => Host.Press(path);

        protected void HudToast(string text) => Host.HudToast(text);

        /// <summary>
        /// Host gọi khi đóng gốc do cửa sổ này dựng (nút đóng, bấm ra ngoài, mở cửa sổ khác, dựng lại chính nó) và khi HUD bị huỷ mà
        /// cửa sổ còn mở (<see cref="HudWindows.Teardown"/>). Gỡ đúng những gì <c>Open</c> đã đăng ký với dịch vụ sống lâu (đăng ký sau
        /// khi dựng khung, vì <c>Begin</c> gọi <c>OnHide</c> của chủ cũ).
        /// </summary>
        protected internal virtual void OnHide() { }

        /// <summary>
        /// Dữ liệu của <see cref="HudState"/> vừa đổi khi cửa sổ đang mở: cập nhật tại chỗ (giữ node, thẻ, chỗ cuộn, bảng nổi) thay vì
        /// huỷ và dựng lại. Mặc định không làm gì.
        /// </summary>
        protected internal virtual void Bind() { }
    }

    /// <summary>
    /// Một nhóm node liền nhau do <c>build</c> dựng vào <c>parent</c> (ô đồ, ô quà, nút, lịch…), dựng lại đúng chỗ cũ (cùng thứ tự
    /// trong cha) chỉ khi khoá của thứ nó vẽ đổi (<see cref="Refresh"/>); khoá không đổi thì giữ nguyên node (không mất lượt bấm đang
    /// dở, không mất chỗ cuộn). Lần dựng đầu chỉ ghi lại các node mới, cây node như khi gọi <c>build</c> thẳng.
    /// </summary>
    sealed class HudRun
    {
        readonly Transform _parent;
        readonly Func<object> _key;
        readonly Action _build;
        readonly List<GameObject> _nodes = new List<GameObject>();
        object _shown;
        Transform _before;

        /// <param name="key">khoá của thứ đang vẽ, so bằng <c>Equals</c> (giá trị, tuple, chuỗi; null cũng được).</param>
        public HudRun(Transform parent, Func<object> key, Action build)
        {
            _parent = parent;
            _key = key;
            _build = build;
            Draw(_key(), _parent.childCount);
        }

        /// <summary>Node đứng ngay sau nhóm (không thuộc nhóm nào): chỗ dựng lại khi nhóm đang rỗng. Không đặt thì nhóm rỗng dựng ở cuối cha.</summary>
        public HudRun Before(Transform next)
        {
            _before = next;
            return this;
        }

        /// <summary>Các node đang có của nhóm, theo thứ tự dựng.</summary>
        public IReadOnlyList<GameObject> Nodes => _nodes;

        /// <summary>Dựng lại nhóm ở chỗ cũ nếu khoá đổi; trả true khi đã dựng lại.</summary>
        public bool Refresh()
        {
            object key = _key();
            if (Equals(key, _shown)) return false;
            int at = _nodes.Count > 0 && _nodes[0] != null ? _nodes[0].transform.GetSiblingIndex()
                : _before != null ? _before.GetSiblingIndex() : _parent.childCount;
            foreach (GameObject node in _nodes)
            {
                if (node == null) continue;
                if (Application.isPlaying)
                {
                    node.transform.SetParent(null, false); // ra khỏi cha ngay: chỗ của node mới tính đúng, Destroy chạy cuối khung
                    UnityEngine.Object.Destroy(node);
                }
                else UnityEngine.Object.DestroyImmediate(node); // test EditMode, UiMock
            }
            _nodes.Clear();
            Draw(key, at);
            return true;
        }

        void Draw(object key, int at)
        {
            _shown = key;
            int from = _parent.childCount;
            _build();
            int made = _parent.childCount - from;
            for (int j = 0; j < made; j++) _nodes.Add(_parent.GetChild(from + j).gameObject);
            if (at >= from) return;
            for (int j = 0; j < _nodes.Count; j++) _nodes[j].transform.SetSiblingIndex(at + j);
        }
    }

    /// <summary>
    /// Một bảng nổi dựng thẳng trong gốc cửa sổ đang mở (Chi tiết món, hộp số lượng, hộp mua…): giữ tham chiếu thay cho tra theo
    /// tên. Bảng chỉ tính là đang mở khi còn sống và còn là con của gốc đang mở: gốc dựng lại hay cửa sổ khác mở thì bảng cũ không
    /// tính nữa (như <c>root.Find(tên)</c> trước đây).
    /// </summary>
    sealed class HudPopup
    {
        GameObject _popup;

        /// <summary>Bảng vừa dựng (thay bảng trước).</summary>
        public void Track(GameObject popup) => _popup = popup;

        /// <summary>Bảng còn sống, là con trực tiếp của <paramref name="root"/>.</summary>
        public bool OpenIn(Transform root) => _popup != null && root != null && _popup.transform.parent == root;

        /// <summary>Huỷ bảng nếu nó đang mở trong <paramref name="root"/>.</summary>
        public void CloseIn(Transform root)
        {
            if (!OpenIn(root)) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(_popup);
            else UnityEngine.Object.DestroyImmediate(_popup); // test EditMode
        }
    }
}
