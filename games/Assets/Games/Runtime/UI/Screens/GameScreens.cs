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

    /// <summary>
    /// Tạo nhân vật: khuôn mặt, kiểu tóc, màu tóc, màu da, tên. Hình xem trước là hình tạm vẽ bằng khối màu;
    /// khi có hình được cấp phép thì thay <see cref="CharacterPreview"/> bằng nhân vật ghép lớp + mặt nạ đổi màu.
    /// </summary>
    public sealed class CharacterCreateScreen : UiScreen
    {
        public const int Faces = 4, Hairs = 5;
        public static readonly uint[] HairColors = { 0xFF2B1B10, 0xFF5A3A22, 0xFF9C6B3C, 0xFFD8C08A, 0xFF8E2F2F, 0xFF3A3F6B, 0xFFB9B9C2 };
        public static readonly uint[] SkinColors = { 0xFFF6D7BC, 0xFFF1C9A5, 0xFFE0AC84, 0xFFC68B62, 0xFF8D5A3B };

        readonly Appearance look = new Appearance();
        CharacterPreview preview;
        InputField nameInput;
        Text message, faceValue, hairValue;
        readonly List<Image> hairSwatches = new List<Image>(), skinSwatches = new List<Image>();
        Button createButton;
        bool busy;

        protected override void Build(RectTransform root)
        {
            Text title = UiKit.Label("Title", root, "Tạo nhân vật", 34, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0, 1);
            title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.pivot = new Vector2(0.5f, 1);
            title.rectTransform.sizeDelta = new Vector2(0, 60);
            title.rectTransform.anchoredPosition = new Vector2(0, -24);

            Image stage = UiKit.Image("Stage", root, Theme.panel, UiKit.Rounded);
            UiKit.Center(stage.rectTransform, new Vector2(400, 440), new Vector2(-250, -40));
            preview = new CharacterPreview(stage.rectTransform);

            RectTransform form = UiKit.Panel("Form", root, new Vector2(500, 440), 24, 10);
            form.anchoredPosition = new Vector2(230, -40);

            faceValue = Stepper(form, "Khuôn mặt", () => Step(ref look.face, -1, Faces), () => Step(ref look.face, 1, Faces));
            hairValue = Stepper(form, "Kiểu tóc", () => Step(ref look.hair, -1, Hairs), () => Step(ref look.hair, 1, Hairs));
            Swatches(form, "Màu tóc", HairColors, hairSwatches, i => { look.hairColor = HairColors[i]; Refresh(); });
            Swatches(form, "Màu da", SkinColors, skinSwatches, i => { look.skinColor = SkinColors[i]; Refresh(); });

            UiKit.Spacer(form, 4);
            nameInput = UiKit.Input("Name", form, "Nhập tên nhân vật", false, AccountRules.CharacterMax);
            message = Message(form);
            RectTransform buttons = UiKit.Row("Buttons", form, 12, 52);
            UiKit.Button("Back", buttons, "Quay lại", () => App.Show<ServerSelectScreen>(), false);
            UiKit.Button("Random", buttons, "Ngẫu nhiên", Randomize, false);
            createButton = UiKit.Button("Create", buttons, "Tạo nhân vật", Create);
            Keyboard(Create, nameInput);
        }

        Text Stepper(Transform parent, string label, System.Action prev, System.Action next)
        {
            RectTransform row = UiKit.Row(label, parent, 10, 44);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Text l = UiKit.Label("Label", row, label, 19, Theme.muted);
            UiKit.Size(l.gameObject, width: 150);
            UiKit.Size(UiKit.Button("Prev", row, "‹", prev, false, 44).gameObject, width: 52);
            Text v = UiKit.Label("Value", row, "", 19, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Size(v.gameObject, flex: 1);
            UiKit.Size(UiKit.Button("Next", row, "›", next, false, 44).gameObject, width: 52);
            return v;
        }

        void Swatches(Transform parent, string label, uint[] colors, List<Image> list, System.Action<int> pick)
        {
            RectTransform row = UiKit.Row(label, parent, 8, 44);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Text l = UiKit.Label("Label", row, label, 19, Theme.muted);
            UiKit.Size(l.gameObject, width: 150);
            for (int i = 0; i < colors.Length; i++)
            {
                int index = i;
                Image sw = UiKit.Image("Swatch" + i, row, UiKit.FromArgb(colors[i]), UiKit.Rounded);
                UiKit.Size(sw.gameObject, height: 38, width: 38);
                var b = sw.gameObject.AddComponent<Button>();
                b.targetGraphic = sw;
                b.onClick.AddListener(() => pick(index));
                sw.gameObject.AddComponent<Outline>().effectDistance = new Vector2(2, -2);
                list.Add(sw);
            }
        }

        void Step(ref int value, int delta, int count)
        {
            value = (value + delta + count) % count;
            Refresh();
        }

        void Randomize()
        {
            look.face = Random.Range(0, Faces);
            look.hair = Random.Range(0, Hairs);
            look.hairColor = HairColors[Random.Range(0, HairColors.Length)];
            look.skinColor = SkinColors[Random.Range(0, SkinColors.Length)];
            Refresh();
        }

        public override void OnShow()
        {
            nameInput.text = "";
            Say(message, $"Máy chủ: {App.Server?.name}", true);
            Refresh();
            Focus(nameInput);
        }

        void Refresh()
        {
            faceValue.text = $"{look.face + 1} / {Faces}";
            hairValue.text = $"{look.hair + 1} / {Hairs}";
            Mark(hairSwatches, HairColors, look.hairColor);
            Mark(skinSwatches, SkinColors, look.skinColor);
            preview.Show(look);
        }

        void Mark(List<Image> swatches, uint[] colors, uint chosen)
        {
            for (int i = 0; i < swatches.Count; i++)
                swatches[i].GetComponent<Outline>().effectColor = colors[i] == chosen ? Theme.primary : new Color(0, 0, 0, 0);
        }

        async void Create()
        {
            if (busy) return;
            busy = true;
            createButton.interactable = false;
            var c = new CharacterRecord
            {
                name = nameInput.text,
                serverId = App.Server.id,
                appearance = new Appearance { face = look.face, hair = look.hair, hairColor = look.hairColor, skinColor = look.skinColor },
            };
            string error = await App.Auth.CreateCharacter(App.Session, c);
            busy = false;
            createButton.interactable = true;
            if (error != null)
            {
                Say(message, error);
                return;
            }
            App.Character = c;
            App.Show<LobbyScreen>();
        }
    }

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
            UiKit.Button("Map", card, "Vào bản đồ (sắp có)", null).interactable = false;
            UiKit.Button("Battle", card, "Đánh thử (sắp có)", null).interactable = false;
            RectTransform row = UiKit.Row("Row", card, 12, 52);
            UiKit.Button("Servers", row, "Đổi máy chủ", () => App.Show<ServerSelectScreen>(), false);
            UiKit.Button("Logout", row, "Đăng xuất", () => App.Logout(), false);
        }

        public override void OnShow()
        {
            CharacterRecord c = App.Character;
            who.text = $"{c.name}   ·   Cấp {c.level}   ·   {App.Server?.name}";
            info.text = $"Tài khoản: {App.Session.Username}\nMáy chủ: {App.Server?.name}\nNhân vật: {c.name}, cấp {c.level}\n\n" +
                        "Đây là sảnh chờ. Bản đồ và trận đấu sẽ nối vào đây ở bước sau.";
            preview.Show(c.appearance);
        }
    }

    /// <summary>Nhân vật xem trước bằng khối màu (hình tạm, không dùng hình của game nào).</summary>
    public sealed class CharacterPreview
    {
        static Sprite circle;
        readonly Image body, head, hairBack, hairTop, eyeL, eyeR, mouth;

        static Sprite Circle
        {
            get
            {
                if (circle != null) return circle;
                const int n = 64;
                var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
                var px = new Color32[n * n];
                for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(n / 2f - d) * 255));
                }
                tex.SetPixels32(px);
                tex.Apply();
                circle = Sprite.Create(tex, new UnityEngine.Rect(0, 0, n, n), new Vector2(0.5f, 0.5f));
                return circle;
            }
        }

        public CharacterPreview(RectTransform stage)
        {
            body = Part("Body", stage, UiKit.Rounded, new Vector2(150, 190), new Vector2(0, -110));
            hairBack = Part("HairBack", stage, Circle, new Vector2(190, 190), new Vector2(0, 70));
            head = Part("Head", stage, Circle, new Vector2(160, 160), new Vector2(0, 60));
            hairTop = Part("HairTop", stage, UiKit.Rounded, new Vector2(170, 60), new Vector2(0, 120));
            eyeL = Part("EyeL", stage, Circle, new Vector2(18, 22), new Vector2(-30, 60));
            eyeR = Part("EyeR", stage, Circle, new Vector2(18, 22), new Vector2(30, 60));
            mouth = Part("Mouth", stage, UiKit.Rounded, new Vector2(34, 8), new Vector2(0, 20));
        }

        static Image Part(string name, RectTransform parent, Sprite sprite, Vector2 size, Vector2 pos)
        {
            Image img = UiKit.Image(name, parent, Color.white, sprite);
            UiKit.Center(img.rectTransform, size, pos);
            return img;
        }

        public void Show(Appearance a)
        {
            Color skin = UiKit.FromArgb(a.skinColor), hair = UiKit.FromArgb(a.hairColor);
            head.color = skin;
            body.color = Color.Lerp(skin, new Color(0.25f, 0.3f, 0.45f), 0.75f);
            hairBack.color = hairTop.color = hair;
            var eye = new Color(0.12f, 0.1f, 0.1f);
            eyeL.color = eyeR.color = eye;
            mouth.color = new Color(0.55f, 0.25f, 0.25f);

            // Khuôn mặt: khoảng cách và cỡ mắt, cỡ miệng.
            float[] spread = { 30, 26, 34, 28 };
            Vector2[] eyeSize = { new Vector2(18, 22), new Vector2(22, 14), new Vector2(16, 26), new Vector2(20, 20) };
            float[] mouthW = { 34, 24, 40, 18 };
            int f = Mathf.Clamp(a.face, 0, spread.Length - 1);
            eyeL.rectTransform.anchoredPosition = new Vector2(-spread[f], 60);
            eyeR.rectTransform.anchoredPosition = new Vector2(spread[f], 60);
            eyeL.rectTransform.sizeDelta = eyeR.rectTransform.sizeDelta = eyeSize[f];
            mouth.rectTransform.sizeDelta = new Vector2(mouthW[f], 8);

            // Kiểu tóc: phần tóc sau (dài/ngắn) và mái trên.
            Vector2[] backSize = { new Vector2(190, 190), new Vector2(176, 176), new Vector2(200, 260), new Vector2(210, 150), new Vector2(0, 0) };
            Vector2[] backPos = { new Vector2(0, 70), new Vector2(0, 66), new Vector2(0, 30), new Vector2(0, 90), Vector2.zero };
            Vector2[] topSize = { new Vector2(170, 60), new Vector2(150, 40), new Vector2(176, 70), new Vector2(120, 90), new Vector2(160, 30) };
            Vector2[] topPos = { new Vector2(0, 120), new Vector2(0, 128), new Vector2(0, 118), new Vector2(0, 140), new Vector2(0, 134) };
            int h = Mathf.Clamp(a.hair, 0, backSize.Length - 1);
            hairBack.rectTransform.sizeDelta = backSize[h];
            hairBack.rectTransform.anchoredPosition = backPos[h];
            hairBack.enabled = backSize[h] != Vector2.zero;
            hairTop.rectTransform.sizeDelta = topSize[h];
            hairTop.rectTransform.anchoredPosition = topPos[h];
        }
    }
}
