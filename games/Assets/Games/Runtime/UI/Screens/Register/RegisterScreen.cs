using System;
using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Games.Core.Specs;
using Games.UI.Specs;
using Spec = Games.UI.Specs.RegisterSpec;

namespace Games.UI.Screens
{
    public sealed class RegisterScreen : UiScreen
    {
        RegisterArt art;
        CanvasGroup loginBehind;
        InputField username, password, confirm, fullName, phone;
        Dropdown day, month, year;
        Toggle agree;
        Button submitButton, close;
        Text message;
        bool busy;
        int thisYear;

        protected override void Build(RectTransform root)
        {
            art = Resources.Load<RegisterArt>(Spec.ArtResource);
            UiKit.Stretch(UiKit.Image("Dim", root, UiColor.Of(Palette.Black, Spec.DimAlpha)).rectTransform);
            var panelImage = UiKit.Image("RegisterPanel", root, Color.white, art.panel);
            panelImage.pixelsPerUnitMultiplier = Spec.PanelSlice;
            var panel = UiKit.Center(panelImage.rectTransform, Spec.PanelSize, Spec.PanelOffset);
            Corner(panel, art.topLeft, 0, 1);
            Corner(panel, art.topRight, 1, 1);
            Corner(panel, art.bottomLeft, 0, 0);
            Corner(panel, art.bottomRight, 1, 0);
            var title = Picture(panel, "TitlePlate", art.title, Spec.Title);
            title.pixelsPerUnitMultiplier = Spec.PanelSlice;
            var heading = AuthArtwork.ArtText("Title", title.transform, "Đăng ký", art.bold, AuthArtSpec.Size18, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(heading.rectTransform);
            close = Button(panel, "Back", art.close, Spec.Close, () => App.Show<LoginScreen>());
            username = Field(panel, "Username", "Tên đăng nhập", InputKind.Text, AccountSpec.UsernameMax, Spec.Username);
            fullName = Field(panel, "FullName", "Họ và tên", InputKind.Text, AccountSpec.FullNameMax, Spec.FullName);
            password = Field(panel, "Password", "Mật khẩu", InputKind.Password, AccountSpec.PasswordMax, Spec.Password);
            confirm = Field(panel, "Confirm", "Nhập lại mật khẩu", InputKind.Password, AccountSpec.PasswordMax, Spec.Confirm);
            BuildBirthDate(panel);
            phone = Field(panel, "Phone", "Số điện thoại VD: 0385123456", InputKind.Digits, AccountSpec.PhoneMax, Spec.Phone);

            var row = UiKit.Place(UiKit.Node("Agree", panel), Spec.Agreement);
            var box = Picture(row, "Box", art.checkOff, Spec.AgreeBox);
            var tick = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(tick.rectTransform);
            tick.raycastTarget = false;
            var terms = AuthArtwork.ArtText("Label", row, "", art.regular, AuthArtSpec.Size14, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(terms.rectTransform, new Rect(Spec.AgreeTextX, 0, Spec.Agreement.width - Spec.AgreeTextX, Spec.Agreement.height));
            terms.raycastTarget = true;
            AuthArtwork.Runs(row, art.regular, art.bold, Spec.AgreeTextX, 0, Spec.Agreement.height,
                "Tôi đã đọc và đồng ý với ", "Điều khoản", " và ", "Chính sách bảo mật.");
            agree = row.gameObject.AddComponent<Toggle>();
            agree.targetGraphic = box;
            agree.graphic = tick;
            agree.toggleTransition = Toggle.ToggleTransition.None;
            submitButton = Button(panel, "Register", art.submit, Spec.RegisterButton, Submit);
            ((Image)submitButton.targetGraphic).pixelsPerUnitMultiplier = Spec.PanelSlice;
            UiKit.Stretch(AuthArtwork.ArtText("Label", submitButton.transform, "Đăng ký ngay", art.bold, Spec.SubmitFont,
                Color.white, TextAnchor.MiddleCenter).rectTransform);
            message = AuthArtwork.ArtText("Message", panel, "", art.bold, Spec.MessageFont, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place(message.rectTransform, Spec.Message);

            Keyboard(Submit, username, fullName, password, confirm, phone);
            username.onValueChanged.AddListener(_ => Validate(username));
            password.onValueChanged.AddListener(_ => Validate(confirm));
            confirm.onValueChanged.AddListener(_ => Validate(confirm));
            fullName.onEndEdit.AddListener(_ => Validate(fullName));
        }

        static Image Picture(Transform parent, string name, Sprite sprite, Rect rect)
        {
            var image = UiKit.Image(name, parent, Color.white, sprite);
            UiKit.Place(image.rectTransform, rect);
            return image;
        }

        static void Corner(Transform parent, Sprite sprite, int x, int y)
        {
            var image = UiKit.Image(sprite.name, parent, Color.white, sprite);
            UiKit.Corner(image.rectTransform, new Vector2(x, y), Spec.CornerSize, Vector2.zero);
            image.raycastTarget = false;
        }

        static Button Button(Transform panel, string name, Sprite sprite, Rect rect, UnityEngine.Events.UnityAction click)
        {
            var image = Picture(panel, name, sprite, rect);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(click);
            return button;
        }

        InputField Field(RectTransform panel, string name, string placeholder, InputKind kind, int max, Rect r)
        {
            var field = UiKit.Input(name, panel, placeholder, kind, max, new InputStyle
            {
                sprite = art.input,
                pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice,
                font = art.bold,
                fontSize = Spec.InputFont,
                text = AuthArtwork.Ink,
                placeholder = AuthArtwork.Hint,
                padding = Spec.FieldPadding,
                selection = UiColor.Of(Spec.SelectionBlue, Spec.SelectionAlpha),
                transition = Selectable.Transition.None,
            });
            UiKit.Place((RectTransform)field.transform, r);
            ((Text)field.placeholder).font = art.regular;
            return field;
        }

        void BuildBirthDate(RectTransform panel)
        {
            var label = AuthArtwork.ArtText("BirthLabel", panel, "Ngày sinh", art.bold, Spec.InputFont, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(label.rectTransform, Spec.BirthLabel);
            thisYear = GameClock.LocalNow.Year;
            day = Choice(panel, "BirthDay", Spec.BirthDay);
            month = Choice(panel, "BirthMonth", Spec.BirthMonth);
            year = Choice(panel, "BirthYear", Spec.BirthYear);
            month.AddOptions(Numbers(12));
            var years = new List<string>();
            for (int y = thisYear; y > thisYear - AccountSpec.BirthYears; y--) years.Add(y.ToString());
            year.AddOptions(years);
            month.onValueChanged.AddListener(_ => RefreshDays());
            year.onValueChanged.AddListener(_ => RefreshDays());
        }

        Dropdown Choice(Transform panel, string name, Rect bounds)
        {
            var visuals = new DefaultControls.Resources { standard = art.input, background = art.list,
                dropdown = art.arrow, mask = UiKit.Rounded, checkmark = art.selected };
            var go = DefaultControls.CreateDropdown(visuals);
            go.name = name;
            go.transform.SetParent(panel, false);
            UiKit.Place((RectTransform)go.transform, bounds);
            var dropdown = go.GetComponent<Dropdown>();
            ((Image)dropdown.targetGraphic).pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice;
            dropdown.ClearOptions();
            dropdown.transition = Selectable.Transition.None;
            var arrow = (RectTransform)go.transform.Find("Arrow");
            UiKit.Corner(arrow, new Vector2(1, .5f), Spec.ChoiceArrowSize, Spec.ChoiceArrowMargin);
            dropdown.captionText.font = dropdown.itemText.font = art.regular;
            dropdown.captionText.color = dropdown.itemText.color = Color.black;
            dropdown.captionText.fontSize = dropdown.itemText.fontSize = Spec.InputFont;
            dropdown.captionText.rectTransform.offsetMin = new Vector2(Spec.ChoiceCaptionLeft, 0);
            dropdown.captionText.rectTransform.offsetMax = new Vector2(-Spec.ChoiceCaptionRight, 0);

            var template = dropdown.template;
            template.anchorMin = new Vector2(0, 1);
            template.anchorMax = new Vector2(1, 1);
            template.pivot = new Vector2(.5f, 0);
            template.anchoredPosition = Vector2.zero;
            template.sizeDelta = new Vector2(0, Spec.ChoiceListHeight);
            var scroll = template.GetComponent<ScrollRect>();
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport.offsetMin = Spec.ChoiceViewportMin;
            scroll.viewport.offsetMax = Spec.ChoiceViewportMax;
            var item = (RectTransform)dropdown.itemText.transform.parent;
            item.sizeDelta = new Vector2(0, Spec.ChoiceItemHeight);
            scroll.content.sizeDelta = new Vector2(0, Spec.ChoiceItemHeight);
            item.Find("Item Background").GetComponent<Image>().color = Color.clear;
            var highlight = (Image)item.GetComponent<Toggle>().graphic;
            UiKit.Stretch(highlight.rectTransform);
            highlight.type = Image.Type.Sliced;
            dropdown.itemText.rectTransform.offsetMin = new Vector2(Spec.ChoiceItemTextLeft, 0);
            var bar = scroll.verticalScrollbar;
            UiKit.Corner((RectTransform)bar.transform, new Vector2(1, .5f), Spec.ChoiceScrollbarSize, Spec.ChoiceScrollbarMargin);
            bar.GetComponent<Image>().sprite = art.scrollTrack;
            ((Image)bar.targetGraphic).sprite = art.scrollKnob;
            return dropdown;
        }

        static List<string> Numbers(int max)
        {
            var values = new List<string>(max);
            for (int i = 1; i <= max; i++) values.Add(i.ToString());
            return values;
        }

        int SelectedYear => thisYear - year.value;
        int SelectedMonth => month.value + 1;

        void RefreshDays()
        {
            int keep = day.options.Count > 0 ? day.value : 0;
            int days = DateTime.DaysInMonth(SelectedYear, SelectedMonth);
            day.ClearOptions();
            day.AddOptions(Numbers(days));
            day.SetValueWithoutNotify(Mathf.Min(keep, days - 1));
            day.RefreshShownValue();
        }

        DateTime BirthDate => new DateTime(SelectedYear, SelectedMonth, day.value + 1);

        public override void OnShow()
        {
            username.text = password.text = confirm.text = fullName.text = phone.text = "";
            year.SetValueWithoutNotify(Mathf.Min(Spec.DefaultYearIndex, AccountSpec.BirthYears - 1));
            month.SetValueWithoutNotify(0);
            year.RefreshShownValue();
            month.RefreshShownValue();
            day.ClearOptions();
            RefreshDays();
            day.SetValueWithoutNotify(0);
            day.RefreshShownValue();
            agree.isOn = true;
            message.text = "";
            var login = App.Get<LoginScreen>().Root;
            loginBehind = login.GetComponent<CanvasGroup>();
            if (loginBehind == null) loginBehind = login.gameObject.AddComponent<CanvasGroup>();
            loginBehind.interactable = loginBehind.blocksRaycasts = false;
            login.gameObject.SetActive(true);
            Root.SetAsLastSibling();
            EventSystem.current.SetSelectedGameObject(null);
        }

        public override void OnHide()
        {
            if (loginBehind == null) return;
            loginBehind.gameObject.SetActive(false);
            loginBehind.interactable = loginBehind.blocksRaycasts = true;
        }

        void Validate(InputField changed)
        {
            if (App.skipValidation) return;
            string e = null;
            if (changed == username && username.text.Length > 0) e = AccountRules.CheckUsername(username.text);
            else if (changed == confirm && confirm.text.Length > 0) e = AccountRules.CheckConfirm(password.text, confirm.text);
            else if (changed == fullName && fullName.text.Length > 0) e = AccountRules.CheckFullName(fullName.text);
            message.text = e ?? "";
        }

        async void Submit()
        {
            if (busy) return;
            if (!agree.isOn && !App.skipValidation)
            {
                message.text = "Hãy đồng ý với Điều khoản và Chính sách bảo mật";
                return;
            }
            var form = new RegisterForm
            {
                username = username.text,
                password = password.text,
                confirm = confirm.text,
                fullName = fullName.text,
                birthDate = BirthDate,
                phone = phone.text,
            };
            busy = true;
            close.interactable = submitButton.interactable = false;
            submitButton.GetComponentInChildren<Text>().text = "Đang tạo…";
            AuthResult r;
            try
            {
                r = await App.Auth.Register(form);
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                message.text = "Chưa thể tạo tài khoản. Vui lòng thử lại.";
                return;
            }
            finally
            {
                busy = false;
                close.interactable = submitButton.interactable = true;
                submitButton.GetComponentInChildren<Text>().text = "Đăng ký ngay";
            }
            if (!r.Ok)
            {
                message.text = r.Error;
                return;
            }
            App.Session = r.Session;
            AppPrefs.LastUser = r.Session.Username;
            await App.EnterGame();
        }
    }
}
