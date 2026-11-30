using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using Games.Core.Specs;
using Games.UI.Specs;
using Spec = Games.UI.Specs.CharacterCreateSpec;

namespace Games.UI.Screens
{
    public sealed class CharacterCreateScreen : UiScreen
    {
        static readonly Color LabelInk = Color.black;
        static readonly Color ValueInk = Color.black;
        static readonly Color Ink = UiColor.Of(Palette.Navy);
        static readonly Color Hint = UiColor.Of(Palette.Gdx.DarkGray);

        readonly Appearance look = new Appearance();
        readonly Text[] values = new Text[CharacterOptionSet.Rows];
        readonly Image[] prevArrows = new Image[CharacterOptionSet.Rows], nextArrows = new Image[CharacterOptionSet.Rows];
        CharacterPreview preview;
        CharacterRig artworkPreview;
        InputField nameInput;
        Button enterButton;
        CharacterCreateArt art;
        bool busy;

        CharacterOptionSet Options => App.CharacterOptions;
        int Gender => CharacterOptionSet.GenderOf(look);

        protected override void Build(RectTransform root)
        {
            art = Resources.Load<CharacterCreateArt>(Spec.ArtResource);
            if (art != null && art.background != null)
            {
                Image background = UiKit.Image("Background", root, Color.white, art.background);
                UiKit.Stretch(background.rectTransform);
                background.raycastTarget = false;
            }
            if (art != null && art.ageBanner != null)
            {
                Image age = UiKit.Image("Age", root, Color.white, art.ageBanner);
                UiKit.Corner(age.rectTransform, new Vector2(0, 1), Spec.AgeBannerSize, Vector2.zero);
                age.raycastTarget = false;
            }
            if (art != null && art.stone != null)
            {
                Image stone = UiKit.Image("Stone", root, Color.white, art.stone);
                UiKit.Center(stone.rectTransform, Spec.StoneSize, Spec.StoneOffset);
                stone.raycastTarget = false;
            }

            if (art != null && art.clothing != null && art.clothingFrames != null && art.hair != null && art.hairFrames != null &&
                art.faces != null && art.faceFrames != null)
            {
                RectTransform stage = UiKit.Center(UiKit.Node("Stage", root), Vector2.zero, Spec.FeetOffset);
                artworkPreview = new CharacterRig(stage, CharacterSheets.Load(), Spec.CharacterZoom) { FacingRight = Spec.CharacterMirrored };
            }
            else
                preview = new CharacterPreview(UiKit.Center(UiKit.Node("Stage", root), Spec.FallbackPreviewSize, Spec.StoneOffset + Spec.FallbackPreviewLift));

            RectTransform form = BuildPanel(root);
            for (int i = 0; i < CharacterOptionSet.DisplayOrder.Length; i++)
            {
                int row = CharacterOptionSet.DisplayOrder[i];
                Rect r = Spec.FirstRow;
                r.y += i * r.height;
                values[row] = Selector(form, row, r);
            }

            RectTransform buttons = UiKit.Stretch(UiKit.Node("Buttons", root));
            Button exit = BottomButton(buttons, "Exit", "Thoát", () => App.Show<ServerSelectScreen>());
            UiKit.Corner((RectTransform)exit.transform, Vector2.zero, Spec.ButtonSize, new Vector2(Spec.ExitLeft, Spec.ButtonBottom));
            enterButton = BottomButton(buttons, "Enter", "Vào game", Create);
            UiKit.Corner((RectTransform)enterButton.transform, new Vector2(0.5f, 0), Spec.ButtonSize, new Vector2(0, Spec.ButtonBottom));
            Keyboard(Create, nameInput);
        }

        RectTransform BuildPanel(RectTransform root)
        {
            Sprite panelSprite = art != null && art.panel != null ? art.panel : UiKit.Rounded;
            Image panel = UiKit.Image("Form", root, art != null && art.panel != null ? Color.white : Theme.panel, panelSprite);
            panel.pixelsPerUnitMultiplier = Spec.PanelSlice;
            RectTransform form = UiKit.Center(panel.rectTransform, Spec.PanelSize, Spec.PanelOffset);

            Text title = Label(form, "Title", "Tạo Nhân Vật", HeadingFont, Spec.TitleFont, Color.white, TextAnchor.MiddleCenter, false);
            UiKit.Place(title.rectTransform, Spec.Title);
            Outline(title, Spec.TitleOutline);

            Image close = UiKit.Image("Close", form, art != null && art.close != null ? Color.white : Theme.danger,
                art != null && art.close != null ? art.close : UiKit.Circle);
            UiKit.Place(close.rectTransform, Spec.Close);
            close.gameObject.AddComponent<Button>().onClick.AddListener(() => App.Show<ServerSelectScreen>());

            InputStyle style = InputStyle.Default();
            if (art != null && art.input != null)
                style = new InputStyle
                {
                    sprite = art.input,
                    pixelsPerUnitMultiplier = Spec.NameSlice,
                    font = HeadingFont,
                    fontSize = Spec.InputFont,
                    text = Ink,
                    placeholder = Hint,
                    padding = Spec.NamePadding,
                    caret = Ink,
                };
            style.height = 0;
            nameInput = UiKit.Input("Name", form, "Nhập tên nhân vật", InputKind.Text, AccountSpec.CharacterMax, style);
            if (art != null && art.input != null) ((Text)nameInput.placeholder).font = BodyFont;
            UiKit.Place((RectTransform)nameInput.transform, Spec.Name);
            return form;
        }

        Text Selector(RectTransform form, int row, Rect rect)
        {
            RectTransform node = UiKit.Place(UiKit.Node(CharacterOptionSpec.Titles[row], form), rect);
            Text label = Label(node, "Label", CharacterOptionSpec.Titles[row], HeadingFont, Spec.LabelFont, LabelInk, TextAnchor.MiddleLeft, false);
            UiKit.Place(label.rectTransform, new Rect(0, 0, Spec.LabelWidth, rect.height));
            Text value = Label(node, "Value", "", BodyFont, Spec.LabelFont, ValueInk, TextAnchor.MiddleCenter, false);
            UiKit.Place(value.rectTransform, new Rect(Spec.LabelWidth, 0, rect.width - Spec.LabelWidth, rect.height));

            prevArrows[row] = Arrow(node, "Prev", rect, Spec.LabelWidth + Spec.ArrowCenter, true, () => Step(row, -1));
            nextArrows[row] = Arrow(node, "Next", rect, rect.width - Spec.ArrowCenter, false, () => Step(row, 1));
            return value;
        }

        Image Arrow(RectTransform node, string name, Rect rect, float centerX, bool mirrored, System.Action click)
        {
            Image arrow = art != null && art.arrow != null
                ? UiKit.Frames(name, node, art.arrow, Spec.ArrowFrameSeconds)
                : UiKit.Image(name, node, Theme.primary);
            UiKit.Place(arrow.rectTransform, new Rect(centerX - Spec.Arrow.x / 2, (rect.height - Spec.Arrow.y) / 2, Spec.Arrow.x, Spec.Arrow.y));
            if (mirrored)
            {
                arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                arrow.rectTransform.anchoredPosition = new Vector2(centerX, -rect.height / 2);
                arrow.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
            var button = arrow.gameObject.AddComponent<Button>();
            button.targetGraphic = arrow;
            button.onClick.AddListener(() => click());
            return arrow;
        }

        Button BottomButton(Transform parent, string name, string text, System.Action onClick)
        {
            Button b = UiKit.Button(name, parent, text, onClick, true, Spec.ButtonSize.y);
            UiKit.Free(b);
            var image = (Image)b.targetGraphic;
            if (art != null && art.button != null)
            {
                image.sprite = art.button;
                image.type = Image.Type.Sliced;
                image.color = Color.white;
                image.pixelsPerUnitMultiplier = Spec.ButtonSlice;
            }
            Text label = b.GetComponentInChildren<Text>();
            label.color = Color.white;
            label.fontSize = Spec.ButtonFont;
            if (HeadingFont != null) label.font = HeadingFont;
            return b;
        }

        Font HeadingFont => art != null && art.buttonFont != null ? art.buttonFont : UiKit.Font;
        Font BodyFont => art != null && art.bodyFont != null ? art.bodyFont : UiKit.Font;

        static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, bool outline)
        {
            Text t = UiKit.Label(name, parent, text, size, color, align);
            t.font = font;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (outline) Outline(t);
            return t;
        }

        static void Outline(Text t, float width = 1)
        {
            var stroke = t.gameObject.AddComponent<Outline>();
            stroke.effectColor = Color.black;
            stroke.effectDistance = new Vector2(width, -width);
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
            int count = Options.Count(row, Gender);
            if (count == 0) return;
            int next = Get(look, row) + delta;
            if (next < 0 || next >= count) return;
            Set(look, row, next);
            if (row == CharacterOptionSet.Gender)
            {
                look.face = 0;
                look.hair = 0;
            }
            Refresh();
        }

        public override void OnShow()
        {
            for (int row = 0; row < CharacterOptionSet.Rows; row++) Set(look, row, 0);
            nameInput.text = "";
            Refresh();
            Focus(nameInput);
        }

        void Refresh()
        {
            for (int row = 0; row < CharacterOptionSet.Rows; row++)
            {
                values[row].text = Options.Get(row, Get(look, row), Gender).name;
                int i = Get(look, row), count = Options.Count(row, Gender);
                Show(prevArrows[row], i >= 1);
                Show(nextArrows[row], i < count - 1);
            }
            if (artworkPreview != null) artworkPreview.Show(look, Options);
            else preview.Show(look, Options);
        }

        static void Show(Image arrow, bool on)
        {
            if (arrow == null) return;
            arrow.enabled = on;
            arrow.raycastTarget = on;
        }

        async void Create()
        {
            if (busy) return;
            string invalid = App.skipValidation ? null : Options.Check(look);
            if (invalid != null)
            {
                Toast(invalid);
                return;
            }
            busy = true;
            enterButton.interactable = false;
            var c = new CharacterRecord
            {
                name = nameInput.text,
                serverId = App.Server.id,
                element = CharacterOptionSpec.ElementIds[Mathf.Clamp(look.element, 0, CharacterOptionSpec.ElementIds.Length - 1)],
                appearance = look.Clone(),
            };
            string error = await App.Auth.CreateCharacter(App.Session, c);
            busy = false;
            enterButton.interactable = true;
            if (error != null)
            {
                Toast(error);
                return;
            }
            App.Character = c;
            App.Show<WorldScreen>();
        }
    }
}
