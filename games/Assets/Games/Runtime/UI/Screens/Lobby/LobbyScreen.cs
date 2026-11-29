using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Sảnh sau khi vào game. Bản đồ, trận đấu, túi đồ… sẽ nối vào đây.</summary>
    public sealed class LobbyScreen : UiScreen
    {
        Text who, info;
        CharacterPreview preview;

        protected override void Build(RectTransform root)
        {
            Image bar = UiKit.Image("TopBar", root, Theme.panel);
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bar.rectTransform.sizeDelta = new Vector2(0, 72);
            who = UiKit.Label("Who", bar.transform, "", 24, Theme.text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Stretch(who.rectTransform).offsetMin = new Vector2(24, 0);

            Image stage = UiKit.Image("Stage", root, Theme.panel, UiKit.Rounded);
            UiKit.Center(stage.rectTransform, new Vector2(340, 420), new Vector2(-280, -30));
            preview = new CharacterPreview(stage.rectTransform);

            RectTransform card = UiKit.Panel("Menu", root, new Vector2(460, 420), 28, 14);
            card.anchoredPosition = new Vector2(220, -30);
            info = UiKit.Label("Info", card, "", 18, Theme.muted, TextAnchor.UpperLeft);
            UiKit.Size(info.gameObject, height: 150);
            UiKit.Button("Map", card, "Vào bản đồ", () => App.Show<WorldScreen>());
            UiKit.Button("Battle", card, "Đánh thử (sắp có)", null).interactable = false;
            RectTransform row = UiKit.Row("Row", card, 12, 52);
            UiKit.Button("Servers", row, "Đổi máy chủ", () => App.Show<ServerSelectScreen>(), false);
            UiKit.Button("Logout", row, "Đăng xuất", () => App.Logout(), false);
        }

        public override void OnShow()
        {
            CharacterRecord c = App.Character;
            string element = CharacterOptionSet.ElementName(c.element);
            who.text = $"{c.name}   ·   Cấp {c.level}" + (element.Length > 0 ? $"   ·   Hệ {element}" : "") + $"   ·   {App.Server?.name}";
            string owner = string.IsNullOrEmpty(App.Session.FullName) ? "" : $" ({App.Session.FullName})";
            info.text = $"Tài khoản: {App.Session.Username}{owner}\nMáy chủ: {App.Server?.name}\nNhân vật: {c.name}, cấp {c.level}\n\n" +
                        "Đây là sảnh chờ. Vào bản đồ để xem Làng Thanh Khê (chưa nối server); trận đấu nối vào ở bước sau.";
            preview.Show(c.appearance, App.CharacterOptions);
        }
    }
}
