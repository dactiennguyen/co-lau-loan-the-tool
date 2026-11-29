using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Tạo nhân vật theo các mục của màn trong game (lớp com.g.r.sqbp, bản 1.1.1): sáu hàng chọn bằng ‹ › hiện tên
    /// lựa chọn (Giới Tính, Khuôn Mặt, Kiểu Tóc, Màu Da, Màu Tóc, Hệ), ô "Nhập tên nhân vật" 5–15 ký tự,
    /// nút "Thoát" và "Vào game". Danh sách lựa chọn lấy từ <see cref="GameApp.CharacterOptions"/>.
    /// Hình xem trước ghép khung đứng từ atlas; phần da, màu sắc và bố cục vẫn đang đối chiếu.
    /// </summary>
    public sealed class CharacterCreateScreen : UiScreen
    {
        readonly Appearance look = new Appearance();
        readonly Text[] values = new Text[CharacterOptionSet.Rows];
        CharacterPreview preview;
        CharacterCreatePreview artworkPreview;
        InputField nameInput;
        Text message;
        Button enterButton;
        bool busy;

        CharacterOptionSet Options => App.CharacterOptions;

        protected override void Build(RectTransform root)
        {
            var art = Resources.Load<CharacterCreateArt>("CharacterCreateArt");
            if (art != null && art.background != null)
            {
                Image background = UiKit.Image("Background", root, Color.white, art.background);
                UiKit.Stretch(background.rectTransform);
                var fit = background.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.background.rect.width / art.background.rect.height;
                background.raycastTarget = false;
            }
            Text title = UiKit.Label("Title", root, "Tạo Nhân Vật", 34, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.anchorMin = new Vector2(0, 1);
            title.rectTransform.anchorMax = new Vector2(1, 1);
            title.rectTransform.pivot = new Vector2(0.5f, 1);
            title.rectTransform.sizeDelta = new Vector2(0, 60);
            title.rectTransform.anchoredPosition = new Vector2(0, -20);

            Image stage = UiKit.Image("Stage", root, Theme.panel, UiKit.Rounded);
            UiKit.Center(stage.rectTransform, new Vector2(380, 484), new Vector2(-250, -32));
            if (art != null && art.clothing != null && art.clothingFrames != null &&
                art.hair != null && art.hairFrames != null && art.hair.Length > 0 && art.hair.Length == art.hairFrames.Length &&
                art.faces != null && art.faceFrames != null && art.faces.Length > 0 && art.faces.Length == art.faceFrames.Length)
                artworkPreview = new CharacterCreatePreview(stage.rectTransform, art);
            else
                preview = new CharacterPreview(stage.rectTransform);

            RectTransform form = UiKit.Panel("Form", root, new Vector2(500, 484), 22, 8);
            form.anchoredPosition = new Vector2(220, -32);

            for (int row = 0; row < CharacterOptionSet.Rows; row++)
            {
                int r = row;
                values[r] = Stepper(form, CharacterOptionSet.Titles[r], () => Step(r, -1), () => Step(r, 1));
            }

            UiKit.Spacer(form, 2);
            nameInput = UiKit.Input("Name", form, "Nhập tên nhân vật", false, AccountRules.CharacterMax);
            UiKit.Size(nameInput.gameObject, height: 48);
            message = Message(form);
            RectTransform buttons = UiKit.Row("Buttons", form, 12, 50);
            Button exitButton = UiKit.Button("Exit", buttons, "Thoát", () => App.Show<ServerSelectScreen>(), false);
            enterButton = UiKit.Button("Enter", buttons, "Vào game", Create);
            if (art != null && art.button != null)
            {
                StyleButton(exitButton, art);
                StyleButton(enterButton, art);
            }
            Keyboard(Create, nameInput);
        }

        static void StyleButton(Button button, CharacterCreateArt art)
        {
            var image = (Image)button.targetGraphic;
            image.sprite = art.button;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.pixelsPerUnitMultiplier = 1f / 1.2f;
            Text label = button.GetComponentInChildren<Text>();
            label.color = Color.white;
            if (art.buttonFont != null) label.font = art.buttonFont;
        }

        Text Stepper(Transform parent, string label, System.Action prev, System.Action next)
        {
            RectTransform row = UiKit.Row(label, parent, 10, 40);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
            Text l = UiKit.Label("Label", row, label, 19, Theme.muted);
            UiKit.Size(l.gameObject, width: 130);
            UiKit.Size(UiKit.Button("Prev", row, "‹", prev, false, 40).gameObject, width: 48);
            Text v = UiKit.Label("Value", row, "", 19, Theme.text, TextAnchor.MiddleCenter, FontStyle.Bold);
            UiKit.Size(v.gameObject, flex: 1);
            UiKit.Size(UiKit.Button("Next", row, "›", next, false, 40).gameObject, width: 48);
            return v;
        }

        static int Get(Appearance a, int row) =>
            row switch
            {
                CharacterOptionSet.Gender => a.gender,
                CharacterOptionSet.Face => a.face,
                CharacterOptionSet.Hair => a.hair,
                CharacterOptionSet.Skin => a.skin,
                CharacterOptionSet.HairColor => a.hairTint,
                _ => a.element,
            };

        static void Set(Appearance a, int row, int value)
        {
            switch (row)
            {
                case CharacterOptionSet.Gender: a.gender = value; break;
                case CharacterOptionSet.Face: a.face = value; break;
                case CharacterOptionSet.Hair: a.hair = value; break;
                case CharacterOptionSet.Skin: a.skin = value; break;
                case CharacterOptionSet.HairColor: a.hairTint = value; break;
                default: a.element = value; break;
            }
        }

        void Step(int row, int delta)
        {
            int count = Options.Count(row);
            if (count == 0) return;
            Set(look, row, (Get(look, row) + delta + count) % count);
            Refresh();
        }

        public override void OnShow()
        {
            for (int row = 0; row < CharacterOptionSet.Rows; row++) Set(look, row, 0);
            nameInput.text = "";
            Say(message, $"Máy chủ: {App.Server?.name}", true);
            Refresh();
            Focus(nameInput);
        }

        void Refresh()
        {
            for (int row = 0; row < CharacterOptionSet.Rows; row++)
                values[row].text = Options.Get(row, Get(look, row)).name;
            if (artworkPreview != null) artworkPreview.Show(look, Options);
            else preview.Show(look, Options);
        }

        async void Create()
        {
            if (busy) return;
            string invalid = App.skipValidation ? null : Options.Check(look);
            if (invalid != null)
            {
                Say(message, invalid);
                return;
            }
            busy = true;
            enterButton.interactable = false;
            var c = new CharacterRecord
            {
                name = nameInput.text,
                serverId = App.Server.id,
                element = CharacterOptionSet.ElementIds[Mathf.Clamp(look.element, 0, CharacterOptionSet.ElementIds.Length - 1)],
                appearance = look.Clone(),
            };
            string error = await App.Auth.CreateCharacter(App.Session, c);
            busy = false;
            enterButton.interactable = true;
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
