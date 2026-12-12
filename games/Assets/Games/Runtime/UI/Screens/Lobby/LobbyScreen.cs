using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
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
            _who = UiKit.Label("Who", bar.transform, "", TextStyle.Heading(Spec.WhoFont, Theme.text, TextAnchor.MiddleLeft));
            UiKit.Stretch(_who.rectTransform).offsetMin = new Vector2(Spec.WhoInset, 0);

            Image stage = UiKit.Image("Stage", root, Theme.panel, UiKit.Rounded);
            UiKit.Center(stage.rectTransform, Spec.StageSize, Spec.StageOffset);
            _preview = new CharacterPreview(stage.rectTransform);

            RectTransform card = UiKit.Panel("Menu", root, Spec.MenuSize, Spec.MenuPadding, Spec.MenuSpacing);
            card.anchoredPosition = Spec.MenuPosition;
            _info = UiKit.Label("Info", card, "", TextStyle.Body(Spec.InfoFont, Theme.muted, TextAnchor.UpperLeft));
            UiKit.Size(_info.gameObject, height: Spec.InfoHeight);
            UiKit.Button("Map", card, L.T("lobby.button.enter_map"), EnterMap);
            UiKit.Button("Battle", card, L.T("lobby.button.battle_soon"), null).interactable = false;
            RectTransform row = UiKit.Row("Row", card, Spec.RowSpacing, Spec.RowHeight);
            UiKit.Button("Logout", row, L.T("common.button.logout"), () => App.Logout(), false);
        }

        /// <summary>Chờ các bộ ảnh bản đồ nạp nền xong (có hộp chờ) rồi mới mở bản đồ, khỏi đứng hình.</summary>
        async void EnterMap()
        {
            UiWait.Show(Root, L.T("app.entering"));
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
            _who.text = L.F("lobby.who.name_level", ("name", c.name), ("level", c.level)) +
                        (element.Length > 0 ? L.F("lobby.who.element", ("element", element)) : "") + $"   ·   {App.Server.name}";
            string owner = string.IsNullOrEmpty(App.Session.FullName) ? "" : $" ({App.Session.FullName})";
            _info.text = L.F("lobby.info.account", ("username", App.Session.Username), ("owner", owner), ("server", App.Server.name), ("name", c.name),
                             ("level", c.level)) +
                         L.T("lobby.info.intro");
            _preview.Show(c.appearance, App.CharacterOptions);
        }
    }
}
