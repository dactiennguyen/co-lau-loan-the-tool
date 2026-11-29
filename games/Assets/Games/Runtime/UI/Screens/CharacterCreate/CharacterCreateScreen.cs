using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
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
}
