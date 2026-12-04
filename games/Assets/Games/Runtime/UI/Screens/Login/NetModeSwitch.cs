using Games.Core.Net;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Nút chữ góc dưới bên trái màn Đăng nhập: "Chế độ: Offline" → bấm đổi lần lượt Offline, server ghi trong bản build,
    /// server Dev, server Local (URI khác đặt bằng menu Games › Mạng trong Editor). Chỉ có trong Editor và bản dev (<see cref="NetConfig.CanOverride"/>);
    /// bản production không có nút (games/README.md mục "Kết nối server"). Không có trong game gốc.
    /// </summary>
    public static class NetModeSwitch
    {
        static readonly Vector2 Size = new Vector2(560, 28);
        const int FontSize = 16;

        /// <param name="busy">màn đang đăng nhập: không đổi chế độ giữa chừng.</param>
        /// <returns>chữ của nút (để <see cref="Refresh"/>), null khi bản này không có nút.</returns>
        public static Text Build(RectTransform root, GameApp app, System.Func<bool> busy)
        {
            if (!NetConfig.CanOverride) return null;
            Text label = UiKit.Label("NetMode", root, Describe(app.Services.Net), TextStyle.Body(FontSize, Color.white, TextAnchor.LowerLeft));
            label.raycastTarget = true;
            var shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.8f);
            Button button = label.gameObject.AddComponent<Button>();
            button.targetGraphic = label;
            button.onClick.AddListener(() =>
            {
                if (busy()) return;
                (NetMode mode, string uri) = Next(app.Services.Net);
                app.SwitchNet(mode, uri);
                label.text = Describe(app.Services.Net);
            });
            UiKit.Corner(label.rectTransform, Vector2.zero, Size, new Vector2(UiSpec.Chrome.SideMargin, UiSpec.Chrome.BottomMargin));
            return label;
        }

        /// <summary>Cập nhật chữ khi màn hiện lại (đổi bằng menu Games › Mạng trong lúc chạy).</summary>
        public static void Refresh(Text label, GameApp app)
        {
            if (label == null) return;
            label.gameObject.SetActive(!app.HideNetModeSwitch);
            label.text = Describe(app.Services.Net);
        }

        static string Name(string uri) =>
            uri == ServerUri.Local ? "Local" : uri == NetConfig.DevUri ? "Dev" : uri == NetConfig.ProductionUri ? "Production" : "";

        static string Describe(NetConfig net)
        {
            if (net.Mode == NetMode.Offline) return L.T("login.net_mode.offline");
            string name = Name(net.serverUri);
            return L.F("login.net_mode.online", ("name", name.Length > 0 ? name + " " : ""), ("host", net.Uri.Host), ("port", net.Uri.Port));
        }

        /// <summary>
        /// Thứ tự: Offline → server ghi trong bản build (<c>-serverUri</c> của CiBuild; Editor: Local) → Dev → Local →
        /// Offline, bỏ mục trùng.
        /// </summary>
        static (NetMode, string) Next(NetConfig net)
        {
            var cycle = new System.Collections.Generic.List<string>();
            foreach (string u in new[] { NetConfig.BuiltIn().serverUri, NetConfig.DevUri, ServerUri.Local })
                if (!cycle.Contains(u)) cycle.Add(u);
            if (net.Mode == NetMode.Offline) return (NetMode.Online, cycle[0]);
            int i = cycle.IndexOf(net.serverUri);
            return i >= 0 && i + 1 < cycle.Count ? (NetMode.Online, cycle[i + 1]) : (NetMode.Offline, (string)null);
        }
    }
}
