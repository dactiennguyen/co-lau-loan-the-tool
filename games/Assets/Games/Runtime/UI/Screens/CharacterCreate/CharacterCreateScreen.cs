using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.CharacterCreateSpec;
using Portrait = Games.UI.Specs.CharacterCreateSpec.Portrait;

namespace Games.UI.Screens
{
    public sealed class CharacterCreateScreen : UiScreen
    {
        static readonly Color LabelInk = Color.black;
        static readonly Color ValueInk = Color.black;
        static readonly Color Ink = UiColor.Of(Palette.Navy);
        static readonly Color Hint = UiColor.Of(Palette.Gdx.DarkGray);

        readonly Appearance _look = new Appearance();
        readonly Text[] _values = new Text[CharacterOptionSet.Rows];
        readonly Image[] _prevArrows = new Image[CharacterOptionSet.Rows], _nextArrows = new Image[CharacterOptionSet.Rows];
        CharacterPreview _preview;
        CharacterRig _artworkPreview;
        InputField _nameInput;
        Button _enterButton;
        CharacterCreateArt _art;
        bool _busy;

        CharacterOptionSet Options => App.CharacterOptions;
        int Gender => CharacterOptionSet.GenderOf(_look);

        protected override void Build(RectTransform root)
        {
            _art = GameContent.Load<CharacterCreateArt>(Spec.ArtResource);
            if (_art != null && _art.background != null)
            {
                Image background = UiKit.Image("Background", root, Color.white, _art.background);
                if (StageMode.Portrait) AuthArtwork.Cover(background);
                else UiKit.Stretch(background.rectTransform);
                background.raycastTarget = false;
            }
            if (_art != null && _art.ageBanner != null)
            {
                Image age = UiKit.Image("Age", root, Color.white, _art.ageBanner);
                UiKit.Corner(age.rectTransform, new Vector2(0, 1), Spec.AgeBannerSize, Vector2.zero);
                age.raycastTarget = false;
            }
            if (_art != null && _art.stone != null)
            {
                Image stone = UiKit.Image("Stone", root, Color.white, _art.stone);
                if (StageMode.Portrait) UiKit.Corner(stone.rectTransform, new Vector2(0.5f, 0), Spec.StoneSize, PortraitStone(Spec.StoneSize.x / 2, 0));
                else UiKit.Center(stone.rectTransform, Spec.StoneSize, Spec.StoneOffset);
                stone.raycastTarget = false;
            }

            if (_art != null && _art.clothing != null && _art.clothingFrames != null && _art.hair != null && _art.hairFrames != null &&
                _art.faces != null && _art.faceFrames != null)
            {
                RectTransform stage = StageMode.Portrait
                    ? UiKit.Corner(UiKit.Node("Stage", root), new Vector2(0.5f, 0), Vector2.zero,
                        PortraitStone(Portrait.FeetFromStone.x * HudStageSpec.Scale, Spec.StoneSize.y - Portrait.FeetFromStone.y * HudStageSpec.Scale))
                    : UiKit.Center(UiKit.Node("Stage", root), Vector2.zero, Spec.FeetOffset);
                _artworkPreview = new CharacterRig(stage, CharacterSheets.Load(), Spec.CharacterZoom) { FacingRight = Spec.CharacterMirrored };
            }
            else
                _preview = new CharacterPreview(UiKit.Center(UiKit.Node("Stage", root), Spec.FallbackPreviewSize, Spec.StoneOffset + Spec.FallbackPreviewLift));

            RectTransform form = BuildPanel(root);
            for (int i = 0; i < CharacterOptionSet.DisplayOrder.Count; i++)
            {
                int row = CharacterOptionSet.DisplayOrder[i];
                Rect r = Spec.FirstRow;
                r.y += i * r.height;
                _values[row] = Selector(form, row, r);
            }

            RectTransform buttons = UiKit.Stretch(UiKit.Node("Buttons", root));
            Button exit = BottomButton(buttons, "Exit", L.T("common.button.quit"), App.Logout);
            _enterButton = BottomButton(buttons, "Enter", L.T("character.create.enter"), Create);
            if (StageMode.Portrait)
            {
                // sqbp.layout: "Vào game" bên trái, "Thoát" bên phải, cách giữa màn 12 mỗi bên.
                float side = Portrait.ButtonGap * HudStageSpec.Scale + Spec.ButtonSize.x / 2;
                UiKit.Corner((RectTransform)_enterButton.transform, new Vector2(0.5f, 0), Spec.ButtonSize, new Vector2(-side, Spec.ButtonBottom));
                UiKit.Corner((RectTransform)exit.transform, new Vector2(0.5f, 0), Spec.ButtonSize, new Vector2(side, Spec.ButtonBottom));
            }
            else
            {
                UiKit.Corner((RectTransform)exit.transform, Vector2.zero, Spec.ButtonSize, new Vector2(Spec.ExitLeft, Spec.ButtonBottom));
                UiKit.Corner((RectTransform)_enterButton.transform, new Vector2(0.5f, 0), Spec.ButtonSize, new Vector2(0, Spec.ButtonBottom));
            }
            Keyboard(Create, _nameInput);
        }

        RectTransform BuildPanel(RectTransform root)
        {
            Sprite panelSprite = _art != null && _art.panel != null ? _art.panel : UiKit.Rounded;
            Image panel = UiKit.Image("Form", root, _art != null && _art.panel != null ? Color.white : Theme.panel, panelSprite);
            panel.pixelsPerUnitMultiplier = Spec.PanelSlice;
            RectTransform form = StageMode.Portrait
                ? UiKit.Corner(panel.rectTransform, new Vector2(0.5f, 0), Spec.PanelSize, new Vector2(0, Portrait.FormBottom * HudStageSpec.Scale))
                : UiKit.Center(panel.rectTransform, Spec.PanelSize, Spec.PanelOffset);

            Text title = Label(form, "Title", L.T("character.create.title"), HeadingFont, Spec.TitleFont, Color.white, TextAnchor.MiddleCenter, false);
            UiKit.Place(title.rectTransform, Spec.Title);
            Outline(title, Spec.TitleOutline);

            Image close = UiKit.Image("Close", form, _art != null && _art.close != null ? Color.white : Theme.danger,
                _art != null && _art.close != null ? _art.close : UiKit.Circle);
            UiKit.Place(close.rectTransform, Spec.Close);
            close.gameObject.AddComponent<Button>().onClick.AddListener(App.Logout);

            var style = InputStyle.Default();
            if (_art != null && _art.input != null)
                style = new InputStyle
                {
                    Sprite = _art.input,
                    PixelsPerUnitMultiplier = Spec.NameSlice,
                    Font = HeadingFont,
                    FontSize = Spec.InputFont,
                    Text = Ink,
                    Placeholder = Hint,
                    Padding = Spec.NamePadding,
                    Caret = Ink,
                };
            style.Height = 0;
            _nameInput = UiKit.Input("Name", form, L.T("character.create.name_hint"), InputKind.Text, AccountSpec.CharacterMax, style);
            // Chỉ chữ không dấu và số (game-server/docs/rules/characters.md): bàn phím ASCII, ký tự khác (tiếng Việt, dấu cách) bị bỏ khi gõ.
            _nameInput.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _nameInput.onValidateInput = (_, _, c) => AccountRules.IsCharacterNameChar(c) ? c : '\0';
            if (_art != null && _art.input != null) ((Text)_nameInput.placeholder).font = BodyFont;
            UiKit.Place((RectTransform)_nameInput.transform, Spec.Name);
            return form;
        }

        /// <summary>Điểm (x, y) tính từ mép trái-dưới của bệ đá khi dọc → vị trí neo giữa-đáy màn (Unity units).</summary>
        static Vector2 PortraitStone(float x, float y)
        {
            float w = StageSize.Current().w;
            return new Vector2((Portrait.StoneLeft(w) - w / 2) * HudStageSpec.Scale + x, Portrait.StoneBottom * HudStageSpec.Scale + y);
        }

        Text Selector(RectTransform form, int row, Rect rect)
        {
            RectTransform node = UiKit.Place(UiKit.Node(CharacterOptionSpec.Titles[row], form), rect);
            Text label = Label(node, "Label", CharacterOptionSpec.Titles[row], HeadingFont, Spec.LabelFont, LabelInk, TextAnchor.MiddleLeft, false);
            UiKit.Place(label.rectTransform, new Rect(0, 0, Spec.LabelWidth, rect.height));
            Text value = Label(node, "Value", "", BodyFont, Spec.LabelFont, ValueInk, TextAnchor.MiddleCenter, false);
            UiKit.Place(value.rectTransform, new Rect(Spec.LabelWidth, 0, rect.width - Spec.LabelWidth, rect.height));

            _prevArrows[row] = Arrow(node, "Prev", rect, Spec.LabelWidth + Spec.ArrowCenter, true, () => Step(row, -1));
            _nextArrows[row] = Arrow(node, "Next", rect, rect.width - Spec.ArrowCenter, false, () => Step(row, 1));
            return value;
        }

        Image Arrow(RectTransform node, string name, Rect rect, float centerX, bool mirrored, System.Action click)
        {
            Image arrow = _art != null && _art.arrow != null
                ? UiKit.Frames(name, node, _art.arrow, Spec.ArrowFrameSeconds)
                : UiKit.Image(name, node, Theme.primary);
            UiKit.Place(arrow.rectTransform, new Rect(centerX - Spec.Arrow.x / 2, (rect.height - Spec.Arrow.y) / 2, Spec.Arrow.x, Spec.Arrow.y));
            if (mirrored)
            {
                arrow.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                arrow.rectTransform.anchoredPosition = new Vector2(centerX, -rect.height / 2);
                arrow.rectTransform.localScale = new Vector3(-1, 1, 1);
            }
            Button button = arrow.gameObject.AddComponent<Button>();
            button.targetGraphic = arrow;
            button.onClick.AddListener(() => click());
            return arrow;
        }

        Button BottomButton(Transform parent, string name, string text, System.Action onClick)
        {
            Button b = UiKit.Button(name, parent, text, onClick, true, Spec.ButtonSize.y);
            UiKit.Free(b);
            var image = (Image)b.targetGraphic;
            if (_art != null && _art.button != null)
            {
                image.sprite = _art.button;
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

        Font HeadingFont => _art != null && _art.buttonFont != null ? _art.buttonFont : UiKit.Font;
        Font BodyFont => _art != null && _art.bodyFont != null ? _art.bodyFont : UiKit.Font;

        static Text Label(Transform parent, string name, string text, Font font, int size, Color color, TextAnchor align, bool outline)
        {
            Text t = UiKit.Label(name, parent, text, TextStyle.Body(size, color, align));
            t.font = font;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (outline) Outline(t);
            return t;
        }

        static void Outline(Text t, float width = 1)
        {
            Outline stroke = t.gameObject.AddComponent<Outline>();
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
            int next = Get(_look, row) + delta;
            if (next < 0 || next >= count) return;
            Set(_look, row, next);
            if (row == CharacterOptionSet.Gender)
            {
                _look.face = 0;
                _look.hair = 0;
            }
            Refresh();
        }

        public override void OnShow()
        {
            for (int row = 0; row < CharacterOptionSet.Rows; row++) Set(_look, row, 0);
            _nameInput.text = "";
            Refresh();
            Focus(_nameInput);
        }

        void Refresh()
        {
            for (int row = 0; row < CharacterOptionSet.Rows; row++)
            {
                _values[row].text = Options.Get(row, Get(_look, row), Gender).name;
                int i = Get(_look, row), count = Options.Count(row, Gender);
                Show(_prevArrows[row], i >= 1);
                Show(_nextArrows[row], i < count - 1);
            }
            if (_artworkPreview != null) _artworkPreview.Show(_look, Options);
            else _preview.Show(_look, Options);
        }

        static void Show(Image arrow, bool on)
        {
            if (arrow == null) return;
            arrow.enabled = on;
            arrow.raycastTarget = on;
        }

        async void Create()
        {
            if (_busy) return;
            string invalid = App.skipValidation ? null : Options.Check(_look);
            if (invalid != null)
            {
                Toast(invalid);
                return;
            }
            _busy = true;
            _enterButton.interactable = false;
            var c = new CharacterRecord
            {
                name = _nameInput.text,
                serverId = App.Server.id,
                element = CharacterOptionSpec.ElementIds[Mathf.Clamp(_look.element, 0, CharacterOptionSpec.ElementIds.Count - 1)],
                appearance = _look.Clone(),
            };
            try
            {
                string error = await App.Auth.CreateCharacter(App.Session, c);
                if (error != null)
                {
                    Toast(error);
                    return;
                }
                // Vào game qua Auth như lúc đăng nhập: Online cần gửi EnterGame để server đưa nhân vật vào bản đồ. Có thể
                // phải chờ ảnh bản đồ nạp nền xong: hiện hộp chờ như màn Đăng nhập.
                UiWait.Show(Root, L.T("app.entering"));
                await App.EnterGame();
            }
            finally
            {
                UiWait.Hide();
                _busy = false;
                _enterButton.interactable = true;
            }
        }
    }
}
