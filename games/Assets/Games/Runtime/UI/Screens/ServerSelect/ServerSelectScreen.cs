using Games.Core.Specs;
using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.ServerSelectSpec;

namespace Games.UI.Screens
{
    public sealed class ServerSelectScreen : UiScreen
    {
        static readonly string[] LoadNames = { "Bảo trì", "Vắng", "Đông", "Đầy" };
        readonly List<(ServerInfo info, Image bg, Text sub)> rows = new List<(ServerInfo, Image, Text)>();
        List<CharacterRecord> characters = new List<CharacterRecord>();
        Text hello, message;
        Button enter;
        bool busy;

        protected override void Build(RectTransform root)
        {
            RectTransform card = Card(root, "Chọn máy chủ", null, Spec.CardWidth, Spec.CardHeight);
            hello = UiKit.Label("Hello", card, "", Spec.HelloFont, Theme.muted, TextAnchor.MiddleCenter);
            UiKit.Size(hello.gameObject, height: Spec.HelloHeight);
            foreach (ServerInfo s in App.Servers)
            {
                ServerInfo server = s;
                Button b = UiKit.Button("Server " + s.id, card, "", () => Select(server), false, Spec.RowHeight);
                Text label = b.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(Spec.RowTextInset, 0);
                label.text = s.name + (s.isNew ? $"  <color={Hex(Palette.Kit.Success)}>MỚI</color>" : "");
                label.supportRichText = true;
                Text sub = UiKit.Label("Status", b.transform, "", Spec.StatusFont, Theme.muted, TextAnchor.MiddleRight);
                UiKit.Stretch(sub.rectTransform);
                sub.rectTransform.offsetMax = new Vector2(-Spec.RowTextInset, 0);
                rows.Add((s, (Image)b.targetGraphic, sub));
            }
            message = Message(card);
            RectTransform buttons = UiKit.Row("Buttons", card, Spec.ButtonSpacing, Spec.ButtonRowHeight);
            UiKit.Button("Logout", buttons, "Đăng xuất", () => App.Logout(), false);
            enter = UiKit.Button("Enter", buttons, "Vào game", Enter);
            Keyboard(Enter);
        }

        public override async void OnShow()
        {
            Say(message, "");
            hello.text = $"Xin chào, {App.Session.Username}";
            ServerInfo last = App.Servers.Find(s => s.id == GameApp.Prefs.LastServer);
            Select(last != null && last.load > 0 ? last : App.Servers.Find(s => s.load > 0));
            characters = await App.Auth.Characters(App.Session);
            Refresh();
        }

        void Select(ServerInfo s)
        {
            App.Server = s;
            Refresh();
        }

        void Refresh()
        {
            foreach (var (info, bg, sub) in rows)
            {
                bool selected = App.Server == info;
                bg.color = selected ? Color.Lerp(Theme.secondary, Theme.primary, Spec.SelectedTint) : Theme.secondary;
                CharacterRecord c = characters.Find(x => x.serverId == info.id);
                string load = LoadNames[Mathf.Clamp(info.load, 0, 3)];
                string color = Hex(info.load == 0 ? Palette.Kit.Danger : info.load >= 2 ? Palette.Kit.Primary : Palette.Kit.Success);
                sub.supportRichText = true;
                sub.text = (c != null ? $"{c.name} · cấp {c.level}   " : "") + $"<color={color}>●</color> {load}";
            }
        }

        static string Hex(uint rgb) => "#" + rgb.ToString("X6");

        async void Enter()
        {
            if (busy || App.Server == null) return;
            if (App.Server.load == 0)
            {
                Say(message, "Máy chủ đang bảo trì, hãy chọn máy chủ khác");
                return;
            }
            busy = true;
            enter.interactable = false;
            await App.EnterGame(App.Server);
            busy = false;
            enter.interactable = true;
        }
    }
}
