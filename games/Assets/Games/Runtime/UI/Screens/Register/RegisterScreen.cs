using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Spec = Games.UI.Specs.RegisterSpec;
using Narrow = Games.UI.Specs.RegisterSpec.Portrait;

namespace Games.UI.Screens
{
    public sealed class RegisterScreen : UiScreen
    {
        RegisterArt _art;
        CanvasGroup _loginBehind;
        InputField _username, _password, _confirm, _fullName, _email;
        Dropdown _day, _month, _year;
        Toggle _agree;
        Button _submitButton, _close;
        bool _busy;
        int _thisYear;
        RectTransform _panel, _agreeRow, _submitRect;
        CaptchaRowView _captchaRow;
        ICaptchaField _captcha;
        /// <summary>Ô nhập từ Tên đăng nhập tới chữ nhắc Gmail, kèm chỗ gốc: bản ngang có mã thì nhích lên <see cref="Spec.WithCaptcha.Lift"/>.</summary>
        readonly List<(RectTransform node, Rect rect)> _fieldBlock = new List<(RectTransform, Rect)>();

        protected override void Build(RectTransform root)
        {
            _art = Resources.Load<RegisterArt>(Spec.ArtResource);
            UiKit.Stretch(UiKit.Image("Dim", root, UiColor.Of(Palette.Black, Spec.DimAlpha)).rectTransform);
            Image panelImage = UiKit.Image("RegisterPanel", root, Color.white, _art.panel);
            panelImage.pixelsPerUnitMultiplier = Spec.PanelSlice;
            RectTransform panel = _panel = UiKit.Center(panelImage.rectTransform, Pick(Spec.PanelSize, Narrow.PanelSize), Spec.PanelOffset);
            Corner(panel, _art.topLeft, 0, 1);
            Corner(panel, _art.topRight, 1, 1);
            Corner(panel, _art.bottomLeft, 0, 0);
            Corner(panel, _art.bottomRight, 1, 0);
            Image title = Picture(panel, "TitlePlate", _art.title, Pick(Spec.Title, Narrow.Title));
            title.pixelsPerUnitMultiplier = Spec.PanelSlice;
            Text heading = AuthArtwork.ArtText("Title", title.transform, L.T("register.title"), _art.bold, AuthArtSpec.Size18, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(heading.rectTransform);
            _close = Button(panel, "Back", _art.close, Pick(Spec.Close, Narrow.Close), () => App.Show<LoginScreen>());
            _username = Field(panel, "Username", L.T("register.field.username"), InputKind.Text, AccountSpec.UsernameMax, Pick(Spec.Username, Narrow.Username));
            _fullName = Field(panel, "FullName", L.T("register.field.full_name"), InputKind.Text, AccountSpec.FullNameMax, Pick(Spec.FullName, Narrow.FullName));
            _password = Field(panel, "Password", L.T("auth.field.password"), InputKind.Password, AccountSpec.PasswordMax, Pick(Spec.Password, Narrow.Password));
            _confirm = Field(panel, "Confirm", L.T("register.field.confirm"), InputKind.Password, AccountSpec.PasswordMax, Pick(Spec.Confirm, Narrow.Confirm));
            BuildBirthDate(panel);
            _email = Field(panel, "Email", L.T("register.field.email"), InputKind.Email, AccountSpec.EmailMax, Pick(Spec.Email, Narrow.Email));
            Text emailNote = AuthArtwork.ArtText("EmailNote", panel, L.T("register.note.email"), _art.regular, Spec.NoteFont,
                AuthArtwork.ErrorColor, TextAnchor.MiddleLeft);
            UiKit.Place(emailNote.rectTransform, Pick(Spec.EmailNote, Narrow.EmailNote));
            emailNote.raycastTarget = false;
            KeepPlace(_username, Spec.Username);
            KeepPlace(_fullName, Spec.FullName);
            KeepPlace(_password, Spec.Password);
            KeepPlace(_confirm, Spec.Confirm);
            KeepPlace(_email, Spec.Email);
            _fieldBlock.Add((emailNote.rectTransform, Spec.EmailNote));
            BuildCaptcha(panel);

            Rect agreement = Pick(Spec.Agreement, Narrow.Agreement);
            RectTransform row = _agreeRow = UiKit.Place(UiKit.Node("Agree", panel), agreement);
            Image box = Picture(row, "Box", _art.checkOff, Spec.AgreeBox);
            Image tick = UiKit.Image("Check", box.transform, Color.white, _art.checkOn);
            UiKit.Stretch(tick.rectTransform);
            tick.raycastTarget = false;
            Text terms = AuthArtwork.ArtText("Label", row, "", _art.regular, AuthArtSpec.Size14, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(terms.rectTransform, new Rect(Spec.AgreeTextX, 0, agreement.width - Spec.AgreeTextX, agreement.height));
            terms.raycastTarget = true;
            if (StageMode.Portrait)
            {
                // sqfx.a(true): hàng 1 [ô tích][h][i], hàng 2 [ô trống][j k] colspan 2 lùi theo cột chữ.
                AuthArtwork.Runs(row, _art.regular, _art.bold, Spec.AgreeTextX, 0, Spec.Agreement.height, L.T("auth.agreement.read"), L.T("auth.agreement.terms"));
                AuthArtwork.Runs(row, _art.regular, _art.bold, Spec.AgreeTextX, Narrow.AgreeLine2, Spec.Agreement.height, L.T("auth.agreement.and"), L.T("auth.agreement.privacy"));
            }
            else
                AuthArtwork.Runs(row, _art.regular, _art.bold, Spec.AgreeTextX, 0, Spec.Agreement.height,
                    L.T("auth.agreement.read"), L.T("auth.agreement.terms"), L.T("auth.agreement.and"), L.T("auth.agreement.privacy"));
            _agree = row.gameObject.AddComponent<Toggle>();
            _agree.targetGraphic = box;
            _agree.graphic = tick;
            _agree.toggleTransition = Toggle.ToggleTransition.None;
            _submitButton = Button(panel, "Register", _art.submit, Pick(Spec.RegisterButton, Narrow.RegisterButton), Submit);
            ((Image)_submitButton.targetGraphic).pixelsPerUnitMultiplier = Spec.PanelSlice;
            _submitRect = (RectTransform)_submitButton.transform;
            UiKit.Stretch(AuthArtwork.ArtText("Label", _submitButton.transform, L.T("register.button.submit"), _art.bold, Spec.SubmitFont,
                Color.white, TextAnchor.MiddleCenter).rectTransform);

            ShowCaptcha(null);
        }

        /// <summary>Dọc: bố cục hẹp của <c>sqfx.a(true)</c> (<see cref="Narrow"/>); ngang giữ bố cục cũ.</summary>
        static T Pick<T>(T landscape, T portrait) => StageMode.Portrait ? portrait : landscape;

        static Image Picture(Transform parent, string name, Sprite sprite, Rect rect)
        {
            Image image = UiKit.Image(name, parent, Color.white, sprite);
            UiKit.Place(image.rectTransform, rect);
            return image;
        }

        static void Corner(Transform parent, Sprite sprite, int x, int y)
        {
            Image image = UiKit.Image(sprite.name, parent, Color.white, sprite);
            UiKit.Corner(image.rectTransform, new Vector2(x, y), Spec.CornerSize, Vector2.zero);
            image.raycastTarget = false;
        }

        static Button Button(Transform panel, string name, Sprite sprite, Rect rect, UnityEngine.Events.UnityAction click)
        {
            Image image = Picture(panel, name, sprite, rect);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            return button;
        }

        InputField Field(RectTransform panel, string name, string placeholder, InputKind kind, int max, Rect r)
        {
            InputField field = UiKit.Input(name, panel, placeholder, kind, max, new InputStyle
            {
                Sprite = _art.input,
                PixelsPerUnitMultiplier = AuthArtSpec.FieldSlice,
                Font = _art.bold,
                FontSize = Spec.InputFont,
                Text = AuthArtwork.Ink,
                Placeholder = AuthArtwork.Hint,
                Padding = Spec.FieldPadding,
                Selection = UiColor.Of(Spec.SelectionBlue, Spec.SelectionAlpha),
                Transition = Selectable.Transition.None,
            });
            UiKit.Place((RectTransform)field.transform, r);
            ((Text)field.placeholder).font = _art.regular;
            return field;
        }

        /// <summary>Hàng mã xác nhận (<see cref="Spec.CaptchaRow"/>): ô nhập, ảnh trong khung ô nhập, nút đổi mã; ẩn tới khi server gửi ảnh.</summary>
        void BuildCaptcha(RectTransform panel)
        {
            Rect row = Pick(Spec.CaptchaRow, Narrow.CaptchaRow);
            RectTransform node = UiKit.Place(UiKit.Node("Captcha", panel), row);
            InputField input = Field(node, "Code", L.T("register.field.captcha"), InputKind.Text, 0, Rect.zero);
            Image frame = Picture(node, "Picture", _art.input, Rect.zero);
            frame.pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice;
            Button refresh = Button(node, "Refresh", _art.submit, Rect.zero, RefreshCaptcha);
            ((Image)refresh.targetGraphic).pixelsPerUnitMultiplier = Spec.PanelSlice;
            UiKit.Stretch(AuthArtwork.ArtText("Label", refresh.transform, L.T("register.button.captcha_refresh"), _art.bold, Spec.CaptchaRefreshFont,
                Color.white, TextAnchor.MiddleCenter).rectTransform);
            _captchaRow = new CaptchaRowView(node, input, frame, refresh,
                new CaptchaRowGeo(row.size, Spec.CaptchaPictureHeight, Spec.CaptchaFramePad, Spec.CaptchaGap, Spec.CaptchaRefreshWidth), nameof(RegisterScreen));
        }

        void OnCaptcha(CaptchaImage image) => ShowCaptcha(image);

        /// <summary>Ảnh mới thì thay ảnh và xoá ô nhập; null (hay mã 0) thì ẩn hàng và kéo dòng đồng ý, nút, khung về chỗ cũ.</summary>
        void ShowCaptcha(CaptchaImage image)
        {
            _captchaRow.Show(image);
            bool shown = _captchaRow.Shown;
            if (StageMode.Portrait) LayNarrow(shown);
            else LayWide(shown);
            if (shown) Keyboard(Submit, _username, _fullName, _password, _confirm, _email, _captchaRow.Input);
            else Keyboard(Submit, _username, _fullName, _password, _confirm, _email);
        }

        static Rect Below(Rect r, float shift) => new Rect(r.x, r.y + shift, r.width, r.height);

        void KeepPlace(Selectable field, Rect landscape) => _fieldBlock.Add(((RectTransform)field.transform, landscape));

        /// <summary>Dọc: khung còn chỗ, cao thêm <see cref="Spec.CaptchaShift"/> và đẩy dòng đồng ý và nút xuống.</summary>
        void LayNarrow(bool shown)
        {
            float shift = shown ? Spec.CaptchaShift : 0;
            _panel.sizeDelta = new Vector2(Narrow.PanelSize.x, Narrow.PanelSize.y + shift);
            UiKit.Place(_agreeRow, Below(Narrow.Agreement, shift));
            UiKit.Place(_submitRect, Below(Narrow.RegisterButton, shift));
        }

        /// <summary>Ngang: có mã thì bố cục <see cref="Spec.WithCaptcha"/> (đỉnh khung giữ chỗ, không đè chữ 18+), không có mã thì như cũ.</summary>
        void LayWide(bool shown)
        {
            float lift = shown ? Spec.WithCaptcha.Lift : 0;
            foreach ((RectTransform node, Rect rect) in _fieldBlock) UiKit.Place(node, Below(rect, -lift));
            _panel.sizeDelta = shown ? Spec.WithCaptcha.PanelSize : Spec.PanelSize;
            _panel.anchoredPosition = shown ? Spec.WithCaptcha.PanelOffset : Spec.PanelOffset;
            UiKit.Place(_captchaRow.Row, shown ? Spec.WithCaptcha.Row : Spec.CaptchaRow);
            UiKit.Place(_agreeRow, shown ? Spec.WithCaptcha.Agreement : Spec.Agreement);
            UiKit.Place(_submitRect, shown ? Spec.WithCaptcha.RegisterButton : Spec.RegisterButton);
        }

        void RefreshCaptcha() => _captcha?.Refresh();

        void BuildBirthDate(RectTransform panel)
        {
            Text label = AuthArtwork.ArtText("BirthLabel", panel, L.T("register.field.birth_date"), _art.bold, Spec.InputFont, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(label.rectTransform, Pick(Spec.BirthLabel, Narrow.BirthLabel));
            _fieldBlock.Add((label.rectTransform, Spec.BirthLabel));
            _thisYear = GameClock.LocalNow.Year;
            _day = Choice(panel, "BirthDay", Pick(Spec.BirthDay, Narrow.BirthDay));
            _month = Choice(panel, "BirthMonth", Pick(Spec.BirthMonth, Narrow.BirthMonth));
            _year = Choice(panel, "BirthYear", Pick(Spec.BirthYear, Narrow.BirthYear));
            _month.AddOptions(Numbers(12));
            var years = new List<string>();
            for (int y = _thisYear; y > _thisYear - AccountSpec.BirthYears; y--) years.Add(y.ToString());
            _year.AddOptions(years);
            KeepPlace(_day, Spec.BirthDay);
            KeepPlace(_month, Spec.BirthMonth);
            KeepPlace(_year, Spec.BirthYear);
            _month.onValueChanged.AddListener(_ => RefreshDays());
            _year.onValueChanged.AddListener(_ => RefreshDays());
        }

        Dropdown Choice(Transform panel, string name, Rect bounds)
        {
            var visuals = new DefaultControls.Resources
            {
                standard = _art.input,
                background = _art.list,
                dropdown = _art.arrow,
                mask = UiKit.Rounded,
                checkmark = _art.selected
            };
            GameObject go = DefaultControls.CreateDropdown(visuals);
            go.name = name;
            go.transform.SetParent(panel, false);
            UiKit.Place((RectTransform)go.transform, bounds);
            Dropdown dropdown = go.GetComponent<Dropdown>();
            ((Image)dropdown.targetGraphic).pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice;
            dropdown.ClearOptions();
            dropdown.transition = Selectable.Transition.None;
            RectTransform arrow = UiKit.DropdownArrow(dropdown);
            UiKit.Corner(arrow, new Vector2(1, .5f), Spec.ChoiceArrowSize, Spec.ChoiceArrowMargin);
            dropdown.captionText.font = dropdown.itemText.font = _art.regular;
            dropdown.captionText.color = dropdown.itemText.color = Color.black;
            dropdown.captionText.fontSize = dropdown.itemText.fontSize = Spec.InputFont;
            dropdown.captionText.rectTransform.offsetMin = new Vector2(Spec.ChoiceCaptionLeft, 0);
            dropdown.captionText.rectTransform.offsetMax = new Vector2(-Spec.ChoiceCaptionRight, 0);

            RectTransform template = dropdown.template;
            template.anchorMin = new Vector2(0, 1);
            template.anchorMax = new Vector2(1, 1);
            template.pivot = new Vector2(.5f, 0);
            template.anchoredPosition = Vector2.zero;
            template.sizeDelta = new Vector2(0, Spec.ChoiceListHeight);
            ScrollRect scroll = template.GetComponent<ScrollRect>();
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport.offsetMin = Spec.ChoiceViewportMin;
            scroll.viewport.offsetMax = Spec.ChoiceViewportMax;
            var item = (RectTransform)dropdown.itemText.transform.parent;
            item.sizeDelta = new Vector2(0, Spec.ChoiceItemHeight);
            scroll.content.sizeDelta = new Vector2(0, Spec.ChoiceItemHeight);
            Toggle row = item.GetComponent<Toggle>();
            ((Image)row.targetGraphic).color = Color.clear;
            var highlight = (Image)row.graphic;
            UiKit.Stretch(highlight.rectTransform);
            highlight.type = Image.Type.Sliced;
            dropdown.itemText.rectTransform.offsetMin = new Vector2(Spec.ChoiceItemTextLeft, 0);
            Scrollbar bar = scroll.verticalScrollbar;
            UiKit.Corner((RectTransform)bar.transform, new Vector2(1, .5f), Spec.ChoiceScrollbarSize, Spec.ChoiceScrollbarMargin);
            bar.GetComponent<Image>().sprite = _art.scrollTrack;
            ((Image)bar.targetGraphic).sprite = _art.scrollKnob;
            return dropdown;
        }

        static List<string> Numbers(int max)
        {
            var values = new List<string>(max);
            for (int i = 1; i <= max; i++) values.Add(i.ToString());
            return values;
        }

        int SelectedYear => _thisYear - _year.value;
        int SelectedMonth => _month.value + 1;

        void RefreshDays()
        {
            int keep = _day.options.Count > 0 ? _day.value : 0;
            int days = DateTime.DaysInMonth(SelectedYear, SelectedMonth);
            _day.ClearOptions();
            _day.AddOptions(Numbers(days));
            _day.SetValueWithoutNotify(Mathf.Min(keep, days - 1));
            _day.RefreshShownValue();
        }

        DateTime BirthDate => new DateTime(SelectedYear, SelectedMonth, _day.value + 1);

        public override void OnShow()
        {
            _username.text = _password.text = _confirm.text = _fullName.text = _email.text = "";
            _year.SetValueWithoutNotify(Mathf.Min(Spec.DefaultYearIndex, AccountSpec.BirthYears - 1));
            _month.SetValueWithoutNotify(0);
            _year.RefreshShownValue();
            _month.RefreshShownValue();
            _day.ClearOptions();
            RefreshDays();
            _day.SetValueWithoutNotify(0);
            _day.RefreshShownValue();
            _agree.isOn = true;
            _captcha = App.Services.RegisterCaptcha;
            ShowCaptcha(null);
            if (_captcha != null)
            {
                _captcha.Changed += OnCaptcha;
                _captcha.Open();
            }
            RectTransform login = App.Get<LoginScreen>().Root;
            _loginBehind = login.GetComponent<CanvasGroup>();
            if (_loginBehind == null) _loginBehind = login.gameObject.AddComponent<CanvasGroup>();
            _loginBehind.interactable = _loginBehind.blocksRaycasts = false;
            login.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            EventSystem.current.SetSelectedGameObject(null);
        }

        public override void OnHide()
        {
            if (_captcha != null)
            {
                _captcha.Changed -= OnCaptcha;
                _captcha.Close();
                _captcha = null;
            }
            ShowCaptcha(null);
            if (_loginBehind == null) return;
            _loginBehind.gameObject.SetActive(false);
            _loginBehind.interactable = _loginBehind.blocksRaycasts = true;
        }

        /// <summary>
        /// Câu báo hiện bằng dải chữ giữa màn (<see cref="UiKit.Toast"/>), như màn Đăng nhập. Khác game gốc: gốc ghi một dòng chữ trắng
        /// dưới đáy khung, nằm trên tranh nền nên khó thấy, màn ngang còn sát mép dưới màn.
        /// </summary>
        internal void Tell(string text)
        {
            if (!string.IsNullOrEmpty(text)) Toast(text);
        }

        /// <summary>Câu báo khi chưa gửi được: chưa đồng ý điều khoản, ô sai luật, có ô mã mà chưa nhập; null khi gửi được.</summary>
        string Refusal(RegisterForm form)
        {
            if (App.skipValidation) return null;
            if (!_agree.isOn) return L.T("auth.agreement.required");
            // Kiểm ô trên máy trước khi gửi: server từ chối thì mã xác nhận vừa nhập cũng mất, phải gõ mã mới.
            string invalid = AccountErrorText.Of(AccountRules.CheckRegister(form, DateTime.Now));
            if (!string.IsNullOrEmpty(invalid)) return invalid;
            if (_captchaRow.Shown && form.Captcha.Length == 0) return L.T("register.error.captcha_empty");
            return null;
        }

        async void Submit()
        {
            if (_busy) return;
            var form = new RegisterForm
            {
                Username = _username.text,
                Password = _password.text,
                Confirm = _confirm.text,
                FullName = _fullName.text,
                BirthDate = BirthDate,
                Email = _email.text,
                CaptchaId = _captchaRow.Id,
                Captcha = _captchaRow.Answer,
            };
            bool hadCode = _captchaRow.Shown;
            string refusal = Refusal(form);
            if (refusal != null)
            {
                Tell(refusal);
                return;
            }
            _busy = true;
            _close.interactable = _submitButton.interactable = false;
            UiWait.Show(Root, L.T("register.busy")); // tới khi server trả lời, như màn Đăng nhập
            string error = null;
            try
            {
                AuthResult r;
                try
                {
                    r = await App.Auth.Register(form);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    error = L.T("register.error.failed");
                    return;
                }
                if (!r.Ok)
                {
                    // Server đã gửi ảnh mã mới trước câu báo (mã vừa dùng đã bỏ): ô mã đã đổi ảnh và xoá chữ cũ.
                    error = r.Error;
                    // Gửi không có ô mã mà giờ đang chờ ảnh: server vừa bật mã sau khi kết nối này mở (gửi RegisterGuard ngay trước câu báo),
                    // câu của server là cho bản game chưa có ô mã ("cập nhật bản mới"). Chờ ảnh tới rồi nhắc nhập mã.
                    if (!hadCode && _captcha != null && (_captcha.Waiting || _captcha.Current != null))
                    {
                        await _captcha.Settled();
                        if (_captcha.Current != null) error = L.T("register.error.captcha_empty");
                    }
                    return;
                }
                // Đăng ký xong không vào game ngay: về màn Đăng nhập, đăng nhập rồi mới tạo nhân vật.
                App.Show<LoginScreen>().Registered(r.Session.Username);
            }
            finally
            {
                _busy = false;
                _close.interactable = _submitButton.interactable = true;
                UiWait.Hide();
                Tell(error);
            }
        }
    }
}
