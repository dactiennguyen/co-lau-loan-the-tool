using Games.Core.Net;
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

        /// <summary>Ẩn khi chụp mock-ui (UiMock đặt), vì game gốc không có dòng này.</summary>
        public static bool Hidden;

        /// <param name="busy">màn đang đăng nhập: không đổi chế độ giữa chừng.</param>
        public static void Build(RectTransform root, GameApp app, System.Func<bool> busy)
        {
            if (!NetConfig.CanOverride) return;
            Text label = UiKit.Label("NetMode", root, Describe(app.Services.Net), FontSize, Color.white, TextAnchor.LowerLeft);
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
        }

        /// <summary>Cập nhật chữ khi màn hiện lại (đổi bằng menu Games › Mạng trong lúc chạy).</summary>
        public static void Refresh(RectTransform root, GameApp app)
        {
            Transform t = root.Find("NetMode");
            if (t == null) return;
            t.gameObject.SetActive(!Hidden);
            t.GetComponent<Text>().text = Describe(app.Services.Net);
        }

        static string Name(string uri) =>
            uri == ServerUri.Local ? "Local" : uri == NetConfig.DevUri ? "Dev" : uri == NetConfig.ProductionUri ? "Production" : "";

        static string Describe(NetConfig net)
        {
            if (net.Mode == NetMode.Offline) return "Chế độ: Offline (không cần server) ▸ bấm để đổi";
            string name = Name(net.serverUri);
            return $"Chế độ: Online · {(name.Length > 0 ? name + " " : "")}({net.Uri.Host}:{net.Uri.Port}) ▸ bấm để đổi";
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
