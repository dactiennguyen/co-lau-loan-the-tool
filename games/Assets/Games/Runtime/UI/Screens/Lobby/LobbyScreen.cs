using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.LobbySpec;

namespace Games.UI.Screens
{
    public sealed class LobbyScreen : UiScreen
    {
        Text _who, _info;
        CharacterPreview _preview;

        protected override void Build(RectTransform root)
        {
            Image bar = UiKit.Image("TopBar", root, Theme.panel);
            bar.rectTransform.anchorMin = new Vector2(0, 1);
            bar.rectTransform.anchorMax = new Vector2(1, 1);
            bar.rectTransform.pivot = new Vector2(0.5f, 1);
            bar.rectTransform.sizeDelta = new Vector2(0, Spec.TopBarHeight);
            _who = UiKit.Label("Who", bar.transform, "", Spec.WhoFont, Theme.text, TextAnchor.MiddleLeft, FontStyle.Bold);
            UiKit.Stretch(_who.rectTransform).offsetMin = new Vector2(Spec.WhoInset, 0);

            Image stage = UiKit.Image("Stage", root, Theme.panel, UiKit.Rounded);
            UiKit.Center(stage.rectTransform, Spec.StageSize, Spec.StageOffset);
            _preview = new CharacterPreview(stage.rectTransform);

            RectTransform card = UiKit.Panel("Menu", root, Spec.MenuSize, Spec.MenuPadding, Spec.MenuSpacing);
            card.anchoredPosition = Spec.MenuPosition;
            _info = UiKit.Label("Info", card, "", Spec.InfoFont, Theme.muted, TextAnchor.UpperLeft);
            UiKit.Size(_info.gameObject, height: Spec.InfoHeight);
            UiKit.Button("Map", card, "Vào bản đồ", EnterMap);
            UiKit.Button("Battle", card, "Đánh thử (sắp có)", null).interactable = false;
            RectTransform row = UiKit.Row("Row", card, Spec.RowSpacing, Spec.RowHeight);
            UiKit.Button("Logout", row, "Đăng xuất", () => App.Logout(), false);
        }

        /// <summary>Chờ các bộ ảnh bản đồ nạp nền xong (có hộp chờ) rồi mới mở bản đồ, khỏi đứng hình.</summary>
        async void EnterMap()
        {
            UiWait.Show(Root, "");
            try
            {
                await GameContent.WhenBackgroundLoaded();
            }
            finally
            {
                UiWait.Hide();
            }
            App.Show<WorldScreen>();
        }

        public override void OnShow()
        {
            CharacterRecord c = App.Character;
            string element = CharacterOptionSet.ElementName(c.element);
            _who.text = $"{c.name}   ·   Cấp {c.level}" + (element.Length > 0 ? $"   ·   Hệ {element}" : "") + $"   ·   {App.Server.name}";
            string owner = string.IsNullOrEmpty(App.Session.FullName) ? "" : $" ({App.Session.FullName})";
            _info.text = $"Tài khoản: {App.Session.Username}{owner}\nMáy chủ: {App.Server.name}\nNhân vật: {c.name}, cấp {c.level}\n\n" +
                        "Đây là sảnh chờ. Vào bản đồ để xem Làng Thanh Khê (chưa nối server); trận đấu nối vào ở bước sau.";
            _preview.Show(c.appearance, App.CharacterOptions);
        }
    }
}
