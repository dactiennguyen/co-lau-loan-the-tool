using System;
using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Games.Core.Specs;
using Games.UI.Specs;
using Layout = Games.UI.Specs.RegisterSpec;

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
            art = Resources.Load<RegisterArt>(Layout.ArtResource);
            UiKit.Stretch(UiKit.Image("Dim", root, UiColor.Of(Palette.Black, Layout.DimAlpha)).rectTransform);
            var panelImage = UiKit.Image("RegisterPanel", root, Color.white, art.panel);
            panelImage.pixelsPerUnitMultiplier = Layout.PanelSlice;
            var panel = UiKit.Center(panelImage.rectTransform, Layout.PanelSize, Layout.PanelOffset);
            Corner(panel, art.topLeft, 0, 1);
            Corner(panel, art.topRight, 1, 1);
            Corner(panel, art.bottomLeft, 0, 0);
            Corner(panel, art.bottomRight, 1, 0);
            var title = Picture(panel, "TitlePlate", art.title, Layout.Title);
            title.pixelsPerUnitMultiplier = Layout.PanelSlice;
            var heading = AuthArtwork.ArtText("Title", title.transform, "Đăng ký", art.bold, AuthArtSpec.Size18, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(heading.rectTransform);
            close = Button(panel, "Back", art.close, Layout.Close, () => App.Show<LoginScreen>());
            username = Field(panel, "Username", "Tên đăng nhập", InputKind.Text, AccountRules.UsernameMax, Layout.Username);
            fullName = Field(panel, "FullName", "Họ và tên", InputKind.Text, AccountRules.FullNameMax, Layout.FullName);
            password = Field(panel, "Password", "Mật khẩu", InputKind.Password, AccountRules.PasswordMax, Layout.Password);
            confirm = Field(panel, "Confirm", "Nhập lại mật khẩu", InputKind.Password, AccountRules.PasswordMax, Layout.Confirm);
            BuildBirthDate(panel);
            phone = Field(panel, "Phone", "Số điện thoại VD: 0385123456", InputKind.Digits, AccountRules.PhoneMax, Layout.Phone);

            var row = UiKit.Place(UiKit.Node("Agree", panel), Layout.Agreement);
            var box = Picture(row, "Box", art.checkOff, Layout.AgreeBox);
            var tick = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(tick.rectTransform);
            tick.raycastTarget = false;
            var terms = AuthArtwork.ArtText("Label", row, "", art.regular, AuthArtSpec.Size14, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(terms.rectTransform, new Rect(Layout.AgreeTextX, 0, Layout.Agreement.width - Layout.AgreeTextX, Layout.Agreement.height));
            terms.raycastTarget = true;
            AuthArtwork.Runs(row, art.regular, art.bold, Layout.AgreeTextX, 0, Layout.Agreement.height,
                "Tôi đã đọc và đồng ý với ", "Điều khoản", " và ", "Chính sách bảo mật.");
            agree = row.gameObject.AddComponent<Toggle>();
            agree.targetGraphic = box;
            agree.graphic = tick;
            agree.toggleTransition = Toggle.ToggleTransition.None;
            submitButton = Button(panel, "Register", art.submit, Layout.RegisterButton, Submit);
            ((Image)submitButton.targetGraphic).pixelsPerUnitMultiplier = Layout.PanelSlice;
            UiKit.Stretch(AuthArtwork.ArtText("Label", submitButton.transform, "Đăng ký ngay", art.bold, Layout.SubmitFont,
                Color.white, TextAnchor.MiddleCenter).rectTransform);
            message = AuthArtwork.ArtText("Message", panel, "", art.bold, Layout.MessageFont, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Place(message.rectTransform, Layout.Message);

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
            UiKit.Corner(image.rectTransform, new Vector2(x, y), Layout.CornerSize, Vector2.zero);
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
                pixelsPerUnitMultiplier = Layout.FieldSlice,
                font = art.bold,
                fontSize = Layout.InputFont,
                text = AuthArtwork.Ink,
                placeholder = AuthArtwork.Hint,
                padding = Layout.FieldPadding,
                selection = UiColor.Of(Layout.SelectionBlue, Layout.SelectionAlpha),
                transition = Selectable.Transition.None,
            });
            UiKit.Place((RectTransform)field.transform, r);
            ((Text)field.placeholder).font = art.regular;
            return field;
        }

        void BuildBirthDate(RectTransform panel)
        {
            var label = AuthArtwork.ArtText("BirthLabel", panel, "Ngày sinh", art.bold, Layout.InputFont, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(label.rectTransform, Layout.BirthLabel);
            thisYear = DateTime.Now.Year;
            day = Choice(panel, "BirthDay", Layout.BirthDay);
            month = Choice(panel, "BirthMonth", Layout.BirthMonth);
            year = Choice(panel, "BirthYear", Layout.BirthYear);
            month.AddOptions(Numbers(12));
            var years = new List<string>();
            for (int y = thisYear; y > thisYear - AccountRules.BirthYears; y--) years.Add(y.ToString());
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
            ((Image)dropdown.targetGraphic).pixelsPerUnitMultiplier = Layout.FieldSlice;
            dropdown.ClearOptions();
            dropdown.transition = Selectable.Transition.None;
            var arrow = (RectTransform)go.transform.Find("Arrow");
            UiKit.Corner(arrow, new Vector2(1, .5f), Layout.ChoiceArrowSize, Layout.ChoiceArrowMargin);
            dropdown.captionText.font = dropdown.itemText.font = art.regular;
            dropdown.captionText.color = dropdown.itemText.color = Color.black;
            dropdown.captionText.fontSize = dropdown.itemText.fontSize = Layout.InputFont;
            dropdown.captionText.rectTransform.offsetMin = new Vector2(Layout.ChoiceCaptionLeft, 0);
            dropdown.captionText.rectTransform.offsetMax = new Vector2(-Layout.ChoiceCaptionRight, 0);

            var template = dropdown.template;
            template.anchorMin = new Vector2(0, 1);
            template.anchorMax = new Vector2(1, 1);
            template.pivot = new Vector2(.5f, 0);
            template.anchoredPosition = Vector2.zero;
            template.sizeDelta = new Vector2(0, Layout.ChoiceListHeight);
            var scroll = template.GetComponent<ScrollRect>();
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport.offsetMin = Layout.ChoiceViewportMin;
            scroll.viewport.offsetMax = Layout.ChoiceViewportMax;
            var item = (RectTransform)dropdown.itemText.transform.parent;
            item.sizeDelta = new Vector2(0, Layout.ChoiceItemHeight);
            scroll.content.sizeDelta = new Vector2(0, Layout.ChoiceItemHeight);
            item.Find("Item Background").GetComponent<Image>().color = Color.clear;
            var highlight = (Image)item.GetComponent<Toggle>().graphic;
            UiKit.Stretch(highlight.rectTransform);
            highlight.type = Image.Type.Sliced;
            dropdown.itemText.rectTransform.offsetMin = new Vector2(Layout.ChoiceItemTextLeft, 0);
            var bar = scroll.verticalScrollbar;
            UiKit.Corner((RectTransform)bar.transform, new Vector2(1, .5f), Layout.ChoiceScrollbarSize, Layout.ChoiceScrollbarMargin);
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
            year.SetValueWithoutNotify(Mathf.Min(Layout.DefaultYearIndex, AccountRules.BirthYears - 1));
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
            GameApp.Prefs.LastUser = r.Session.Username;
            await App.EnterGame();
        }
    }
}
