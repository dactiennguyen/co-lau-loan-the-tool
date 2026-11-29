using System;
using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Layout = Games.UI.UiSpec.Register;

namespace Games.UI.Screens
{
    /// <summary>
    /// Đăng ký với đúng các ô của form trong game: tên đăng nhập, mật khẩu, nhập lại, họ và tên,
    /// ngày sinh (ba ô chọn ngày/tháng/năm), số điện thoại (chỉ gõ được chữ số), đồng ý điều khoản.
    /// </summary>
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
            art = Resources.Load<RegisterArt>("GameRegister");
            UiKit.Stretch(UiKit.Image("Dim", root, new Color(0, 0, 0, 0.4f)).rectTransform);
            var panelImage = UiKit.Image("RegisterPanel", root, Color.white, art.panel);
            panelImage.pixelsPerUnitMultiplier = 1f / 1.2f;
            var panel = UiKit.Center(panelImage.rectTransform, Layout.PanelSize, new Vector2(0, 3));
            Corner(panel, art.topLeft, 0, 1);
            Corner(panel, art.topRight, 1, 1);
            Corner(panel, art.bottomLeft, 0, 0);
            Corner(panel, art.bottomRight, 1, 0);
            var title = Picture(panel, "TitlePlate", art.title, Layout.Title);
            title.pixelsPerUnitMultiplier = 1f / 1.2f;
            var heading = AuthArtwork.ArtText("Title", title.transform, "Đăng ký", art.bold, 21, Color.white, TextAnchor.MiddleCenter, true);
            UiKit.Stretch(heading.rectTransform);
            close = Button(panel, "Back", art.close, Layout.Close, () => App.Show<LoginScreen>());
            username = Field(panel, "Username", "Tên đăng nhập", false, AccountRules.UsernameMax, Layout.Username);
            fullName = Field(panel, "FullName", "Họ và tên", false, AccountRules.FullNameMax, Layout.FullName);
            password = Field(panel, "Password", "Mật khẩu", true, AccountRules.PasswordMax, Layout.Password);
            confirm = Field(panel, "Confirm", "Nhập lại mật khẩu", true, AccountRules.PasswordMax, Layout.Confirm);
            BuildBirthDate(panel);
            phone = Field(panel, "Phone", "Số điện thoại VD: 0385123456", false, AccountRules.PhoneMax, Layout.Phone);
            phone.keyboardType = TouchScreenKeyboardType.NumberPad;
            phone.onValidateInput = (text, index, ch) => ch >= '0' && ch <= '9' ? ch : '\0';

            var row = UiKit.Place(UiKit.Node("Agree", panel), Layout.Agreement);
            var box = Picture(row, "Box", art.checkOff, new Rect(0, 4, 27, 27));
            var tick = UiKit.Image("Check", box.transform, Color.white, art.checkOn);
            UiKit.Stretch(tick.rectTransform);
            tick.raycastTarget = false;
            var terms = AuthArtwork.ArtText("Label", row,
                "Tôi đã đọc và đồng ý với <color=#0000FF><b>Điều khoản</b></color> và <color=#0000FF><b>Chính sách bảo mật</b></color>.",
                art.regular, 17, Color.black, TextAnchor.MiddleLeft);
            UiKit.Place(terms.rectTransform, new Rect(31, 0, Layout.Agreement.width - 31, Layout.Agreement.height));
            terms.raycastTarget = true;
            agree = row.gameObject.AddComponent<Toggle>();
            agree.targetGraphic = box;
            agree.graphic = tick;
            agree.toggleTransition = Toggle.ToggleTransition.None;
            submitButton = Button(panel, "Register", art.submit, Layout.RegisterButton, Submit);
            ((Image)submitButton.targetGraphic).pixelsPerUnitMultiplier = 1f / 1.2f;
            UiKit.Stretch(AuthArtwork.ArtText("Label", submitButton.transform, "Đăng ký ngay", art.bold, 19,
                Color.white, TextAnchor.MiddleCenter).rectTransform);
            message = AuthArtwork.ArtText("Message", panel, "", art.bold, 18, Color.white, TextAnchor.MiddleCenter, true);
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
            UiKit.Corner(image.rectTransform, new Vector2(x, y), new Vector2(42, 42), Vector2.zero);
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

        InputField Field(RectTransform panel, string name, string placeholder, bool secret, int max, Rect r)
        {
            var image = Picture(panel, name, art.input, r);
            image.pixelsPerUnitMultiplier = 1f / .48f;
            var field = image.gameObject.AddComponent<InputField>();
            field.targetGraphic = image;
            field.characterLimit = max;
            field.textComponent = FieldLabel(image.transform, "Text", "", Color.black);
            field.placeholder = FieldLabel(image.transform, "Placeholder", placeholder, new Color32(64, 64, 64, 255));
            field.contentType = secret ? InputField.ContentType.Password : InputField.ContentType.Standard;
            field.transition = Selectable.Transition.None;
            return field;
        }

        Text FieldLabel(Transform parent, string name, string value, Color color)
        {
            var label = AuthArtwork.ArtText(name, parent, value, art.regular, Layout.InputFont, color, TextAnchor.MiddleLeft);
            UiKit.Stretch(label.rectTransform);
            label.rectTransform.offsetMin = new Vector2(11, 0);
            label.rectTransform.offsetMax = new Vector2(-11, 0);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.supportRichText = false;
            return label;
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
            ((Image)dropdown.targetGraphic).pixelsPerUnitMultiplier = 1f / .48f;
            dropdown.ClearOptions();
            dropdown.transition = Selectable.Transition.None;
            var arrow = (RectTransform)go.transform.Find("Arrow");
            UiKit.Corner(arrow, new Vector2(1, .5f), new Vector2(45, 30), new Vector2(13, 0));
            dropdown.captionText.font = dropdown.itemText.font = art.regular;
            dropdown.captionText.color = dropdown.itemText.color = Color.black;
            dropdown.captionText.fontSize = dropdown.itemText.fontSize = Layout.InputFont;
            dropdown.captionText.rectTransform.offsetMin = new Vector2(10, 0);
            dropdown.captionText.rectTransform.offsetMax = new Vector2(-52, 0);

            var template = dropdown.template;
            template.anchorMin = new Vector2(0, 1);
            template.anchorMax = new Vector2(1, 1);
            template.pivot = new Vector2(.5f, 0);
            template.anchoredPosition = Vector2.zero;
            template.sizeDelta = new Vector2(0, 285);
            var scroll = template.GetComponent<ScrollRect>();
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.viewport.offsetMin = new Vector2(14, 12);
            scroll.viewport.offsetMax = new Vector2(-30, -12);
            var item = (RectTransform)dropdown.itemText.transform.parent;
            item.sizeDelta = new Vector2(0, 44);
            scroll.content.sizeDelta = new Vector2(0, 44);
            item.Find("Item Background").GetComponent<Image>().color = Color.clear;
            var highlight = (Image)item.GetComponent<Toggle>().graphic;
            UiKit.Stretch(highlight.rectTransform);
            highlight.type = Image.Type.Sliced;
            dropdown.itemText.rectTransform.offsetMin = new Vector2(10, 0);
            var bar = scroll.verticalScrollbar;
            UiKit.Corner((RectTransform)bar.transform, new Vector2(1, .5f), new Vector2(15, 251), new Vector2(18, 0));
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

        /// <summary>Số ngày theo tháng và năm đang chọn (tháng 2 năm nhuận có 29 ngày); giữ ngày đã chọn nếu còn hợp lệ.</summary>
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
            year.SetValueWithoutNotify(Mathf.Min(30, AccountRules.BirthYears - 1));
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

        /// <summary>Báo lỗi của ô vừa sửa ngay khi gõ, chỉ khi ô đó đã có chữ.</summary>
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
