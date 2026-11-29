using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>Chọn máy chủ. Vào game: có nhân vật ở máy chủ đó thì tới sảnh, chưa có thì tạo nhân vật.</summary>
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
            RectTransform card = Card(root, "Chọn máy chủ", null, 560, 580);
            hello = UiKit.Label("Hello", card, "", 18, Theme.muted, TextAnchor.MiddleCenter);
            UiKit.Size(hello.gameObject, height: 26);
            foreach (ServerInfo s in App.Servers)
            {
                ServerInfo server = s;
                Button b = UiKit.Button("Server " + s.id, card, "", () => Select(server), false, 56);
                Text label = b.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                label.rectTransform.offsetMin = new Vector2(20, 0);
                label.text = s.name + (s.isNew ? "  <color=#6BD38B>MỚI</color>" : "");
                label.supportRichText = true;
                Text sub = UiKit.Label("Status", b.transform, "", 16, Theme.muted, TextAnchor.MiddleRight);
                UiKit.Stretch(sub.rectTransform);
                sub.rectTransform.offsetMax = new Vector2(-20, 0);
                rows.Add((s, (Image)b.targetGraphic, sub));
            }
            message = Message(card);
            RectTransform buttons = UiKit.Row("Buttons", card, 12, 52);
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
                bg.color = selected ? Color.Lerp(Theme.secondary, Theme.primary, 0.35f) : Theme.secondary;
                CharacterRecord c = characters.Find(x => x.serverId == info.id);
                string load = LoadNames[Mathf.Clamp(info.load, 0, 3)];
                string color = info.load == 0 ? "#F06A6A" : info.load >= 2 ? "#D98E2B" : "#6BD38B";
                sub.supportRichText = true;
                sub.text = (c != null ? $"{c.name} · cấp {c.level}   " : "") + $"<color={color}>●</color> {load}";
            }
        }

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
            characters = await App.Auth.Characters(App.Session);
            busy = false;
            enter.interactable = true;
            GameApp.Prefs.LastServer = App.Server.id;
            App.Character = characters.Find(c => c.serverId == App.Server.id);
            if (App.Character != null) App.Show<LobbyScreen>();
            else App.Show<CharacterCreateScreen>();
        }
    }
}
