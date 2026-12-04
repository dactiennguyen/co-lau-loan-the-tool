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

        /// <summary>Bấm nút theo đường dẫn tên trong cửa sổ đang mở (UiMock, <c>OpenByName</c>).</summary>
        protected bool Press(string path) => Host.Press(path);

        protected void HudToast(string text) => Host.HudToast(text);

        /// <summary>Host gọi khi đóng gốc do cửa sổ này dựng (nút đóng, bấm ra ngoài, mở cửa sổ khác). Gỡ đúng những gì lúc mở đã đăng ký.</summary>
        protected internal virtual void OnHide() { }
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
            if (OpenIn(root)) Object.Destroy(_popup);
        }
    }
}
