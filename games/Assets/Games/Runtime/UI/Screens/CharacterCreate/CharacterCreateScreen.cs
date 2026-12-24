using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Common;
using Games.Core.Profile;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using LookSpec = Games.UI.Specs.HudProfileSpec.Look;
using ProfileSpec = Games.UI.Specs.HudProfileSpec;
using Spec = Games.UI.Specs.CharacterCreateSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Tạo nhân vật, dựng như cửa sổ Ngoại hình: khung xanh giữa màn, hình nhân vật to trên bệ đá, ô tên kèm luật đặt tên, và đủ sáu
    /// hàng lựa chọn, hàng nào cũng có hai mũi tên sang lựa chọn bên cạnh. Giới tính, Hệ, Kiểu tóc, Khuôn mặt ghi tên lựa chọn giữa
    /// hai mũi tên (Hệ kèm icon hệ bên trái tên); Màu tóc và Màu da là một dòng ô màu cuộn ngang giữa hai mũi tên (kéo để xem, chạm ô để chọn). Hình đổi ngay khi
    /// chọn. Khung dựng lại mỗi lần mở màn, theo bộ lựa chọn và chiều màn lúc đó.
    /// </summary>
    public sealed class CharacterCreateScreen : UiScreen
    {
        readonly Dictionary<int, LookRows.ArrowRow> _arrows = new Dictionary<int, LookRows.ArrowRow>();
        readonly Dictionary<int, LookRows.SwatchRow> _swatches = new Dictionary<int, LookRows.SwatchRow>();
        CharacterDraft _draft;
        RectTransform _form;
        CharacterRig _rig;
        InputField _nameInput;
        Button _enterButton;
        Image _elementIcon;
        float _elementRowWidth;
        bool _busy;

        internal CharacterDraft Draft => _draft;
        internal InputField NameInput => _nameInput;

        /// <summary>Hàng ô màu của <paramref name="row"/>; null khi hàng không phải hàng màu.</summary>
        internal LookRows.SwatchRow Swatches(int row) => _swatches.TryGetValue(row, out LookRows.SwatchRow view) ? view : null;

        protected override void Build(RectTransform root)
        {
            CharacterCreateArt art = GameContent.Load<CharacterCreateArt>(Spec.ArtResource);
            if (art != null && art.background != null)
            {
                Image background = UiKit.Image("Background", root, Color.white, art.background);
                AuthArtwork.Cover(background);
                background.raycastTarget = false;
            }
            if (art != null && art.ageBanner != null)
            {
                Image age = UiKit.Image("Age", root, Color.white, art.ageBanner);
                UiKit.Corner(age.rectTransform, new Vector2(0, 1), Spec.AgeBannerSize, Vector2.zero);
                age.raycastTarget = false;
            }
            _form = UiKit.Fill(root, "Form");
        }

        public override void OnShow()
        {
            _draft = new CharacterDraft(App.CharacterOptions);
            BuildForm();
            Bind();
            Focus(_nameInput);
        }

        void BuildForm()
        {
            _form.ClearChildren(detach: true, immediateOutsidePlay: true);
            _arrows.Clear();
            _swatches.Clear();
            bool portrait = StageMode.Portrait;
            (int w, int h) stage = StageSize.Current();
            var plan = new Spec.Plan(portrait);
            Rect box = Spec.Box(plan, stage, portrait);
            RectTransform dialog = UiKit.Node(_form, "Dialog", portrait ? FromStage(box) : box, Edge.C);
            DialogChrome chrome = DialogFrame(dialog, new Rect(0, 0, plan.W, plan.H), L.T("character.create.title"), App.Logout);
            // Rời màn bằng nút Thoát ở đáy khung; không để hai nút cùng một việc.
            chrome.Close.gameObject.SetActive(false);
            RectTransform f = chrome.Frame.rectTransform;

            _nameInput = TextField(f, "Name", L.T("character.create.name_hint"), AccountSpec.CharacterMax, plan.Name);
            // Chỉ chữ không dấu và số (game-server/docs/rules/characters.md): bàn phím ASCII, ký tự khác bị bỏ khi gõ.
            _nameInput.keyboardType = TouchScreenKeyboardType.ASCIICapable;
            _nameInput.onValidateInput = (_, _, c) => AccountRules.IsCharacterNameChar(c) ? c : '\0';
            UiKit.Txt(f, "Rule", L.F("character.create.name_rule", ("min", AccountSpec.CharacterMin), ("max", AccountSpec.CharacterMax)),
                TextStyle.Body(Spec.RuleSize, ProfileParts.NoteInk, TextAnchor.MiddleLeft), plan.Rule);

            BuildPreview(f, plan.Preview);
            _arrows[CharacterOptionSet.Gender] = Arrows(f, CharacterOptionSet.Gender, plan.Gender);
            _arrows[CharacterOptionSet.Element] = Arrows(f, CharacterOptionSet.Element, plan.Element);
            _elementIcon = UiKit.SpriteImg(_arrows[CharacterOptionSet.Element].Value.transform.parent, "Element", null, 0, 0, Spec.ElementIcon, Spec.ElementIcon);
            _elementRowWidth = plan.Element.width;
            _arrows[CharacterOptionSet.Hair] = Arrows(f, CharacterOptionSet.Hair, plan.Hair);
            _swatches[CharacterOptionSet.HairColor] = Colors(f, CharacterOptionSet.HairColor, plan.HairColor);
            _arrows[CharacterOptionSet.Face] = Arrows(f, CharacterOptionSet.Face, plan.Face);
            _swatches[CharacterOptionSet.Skin] = Colors(f, CharacterOptionSet.Skin, plan.Skin);

            Button exit = ColorBtn(f, L.T("common.button.quit"), CommonSpec.Button.Gray, ProfileSpec.LeftButton(plan.W, plan.ButtonY), App.Logout, ProfileSpec.ButtonSize);
            exit.name = "Exit";
            _enterButton = ColorBtn(f, L.T("character.create.enter"), CommonSpec.Button.Yellow, ProfileSpec.RightButton(plan.W, plan.ButtonY), Create, ProfileSpec.ButtonSize);
            _enterButton.name = "Enter";
            _enterButton.interactable = !_busy;
            Keyboard(Create, _nameInput);
        }

        void BuildPreview(RectTransform f, Rect preview)
        {
            Panel(f, "Preview", preview);
            // Vũ khí dài hơn ô hình thì bị cắt ở trong viền tấm nền.
            const float inset = LookSpec.ClipInset;
            RectTransform clip = UiKit.Node(f, "PreviewClip", new Rect(preview.x + inset, preview.y + inset, preview.width - 2 * inset, preview.height - 2 * inset));
            clip.gameObject.AddComponent<RectMask2D>();
            var inside = new Rect(-inset, -inset, preview.width, preview.height);
            UiKit.Img(clip, "Pedestal", LookSpec.Pedestal, Spec.PedestalIn(inside));
            Vector2 feet = Spec.FeetIn(inside);
            RectTransform stand = UiKit.Node(clip, "Character", new Rect(feet.x, feet.y, 0, 0));
            CharacterSheets sheets = CharacterSheets.Load();
            _rig = sheets != null ? new CharacterRig(stand, sheets, Spec.CharacterScale * HudStageSpec.Scale) { FacingRight = true, WingPoseEnabled = false } : null;
            _rig?.AddFootShadow();
        }

        static string RowName(int row) => "Row " + row;

        // Hàng lựa chọn của màn này không có ô nền: chỉ mũi tên và tên lựa chọn (hay ô màu) trên nền trắng của khung.
        LookRows.ArrowRow Arrows(RectTransform f, int row, Rect r) =>
            LookRows.Arrows(f, RowName(row), CharacterOptionSpec.Titles[row], r, delta => Step(row, delta), false);

        LookRows.SwatchRow Colors(RectTransform f, int row, Rect r)
        {
            bool hair = row == CharacterOptionSet.HairColor;
            var fills = new List<Color>();
            for (int i = 0; i < _draft.Count(row); i++) fills.Add(UiColor.Of(LookSwatch.Fill(_draft.Choice(row, i).palette, hair)));
            return LookRows.Strip(f, RowName(row), CharacterOptionSpec.Titles[row], r, fills, index => Pick(row, index), delta => Step(row, delta));
        }

        /// <summary>Icon hệ của lựa chọn Hệ thứ <paramref name="index"/> (ô của <c>elementsicon</c>); null khi không có.</summary>
        static Sprite ElementSprite(int index)
        {
            if (index < 0 || index >= CharacterOptionSpec.ElementIds.Count || HudArt.Current == null) return null;
            int cell = SideNameLayout.ElementIcon((Element)CharacterOptionSpec.ElementIds[index]);
            return cell >= 0 && cell < CommonSpec.ElementCells ? HudArt.Current.Cell(CommonSpec.Elements, CommonSpec.ElementCells, cell) : null;
        }

        /// <summary>Icon của hệ đang chọn, đặt sát bên trái tên hệ (tên vẫn nằm giữa hai mũi tên); hệ không có icon thì ẩn.</summary>
        void BindElementIcon()
        {
            Sprite icon = ElementSprite(_draft.Index(CharacterOptionSet.Element));
            _elementIcon.enabled = icon != null;
            if (icon == null) return;
            _elementIcon.sprite = icon;
            _elementIcon.color = Color.white;
            UiKit.Put(_elementIcon.rectTransform, Spec.ElementIconIn(_elementRowWidth, UiKit.TextWidth(_arrows[CharacterOptionSet.Element].Value)));
        }

        void Step(int row, int delta)
        {
            if (_draft.Step(row, delta)) Bind();
        }

        /// <summary>Chọn thẳng lựa chọn <paramref name="index"/> của hàng (chạm ô màu); false khi không đổi gì.</summary>
        internal bool Pick(int row, int index)
        {
            if (!_draft.Pick(row, index)) return false;
            Bind();
            return true;
        }

        /// <summary>Vẽ lại tên lựa chọn, mũi tên, ô màu đang chọn và hình nhân vật.</summary>
        void Bind()
        {
            foreach (KeyValuePair<int, LookRows.ArrowRow> pair in _arrows)
                pair.Value.Bind(_draft.Value(pair.Key), _draft.CanStep(pair.Key, -1), _draft.CanStep(pair.Key, 1));
            foreach (KeyValuePair<int, LookRows.SwatchRow> pair in _swatches) pair.Value.Bind(_draft.Value(pair.Key), _draft.Index(pair.Key));
            BindElementIcon();
            _rig?.Show(_draft.Look, App.CharacterOptions);
        }

        async void Create()
        {
            if (_busy) return;
            string invalid = App.skipValidation ? null : _draft.Check();
            if (invalid != null)
            {
                Toast(invalid);
                return;
            }
            _busy = true;
            _enterButton.interactable = false;
            Appearance look = _draft.Look.Clone();
            var c = new CharacterRecord
            {
                name = _nameInput.text,
                serverId = App.Server.id,
                element = CharacterOptionSpec.ElementIds[Mathf.Clamp(look.element, 0, CharacterOptionSpec.ElementIds.Count - 1)],
                appearance = look,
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
                // Màn có thể đã mở lại (khung dựng lại) trong lúc chờ: nút cũ không còn.
                if (_enterButton != null) _enterButton.interactable = true;
            }
        }
    }
}
