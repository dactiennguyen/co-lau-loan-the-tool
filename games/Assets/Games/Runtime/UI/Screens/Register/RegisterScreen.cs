using System;
using System.Collections.Generic;
using Games.Core.Auth;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Đăng ký với đúng các ô của form trong game: tên đăng nhập, mật khẩu, nhập lại, họ và tên,
    /// ngày sinh (ba ô chọn ngày/tháng/năm), số điện thoại (chỉ gõ được chữ số), đồng ý điều khoản.
    /// </summary>
    public sealed class RegisterScreen : UiScreen
    {
        const int DefaultBirthYear = 2000;
        InputField username, password, confirm, fullName, phone;
        Dropdown day, month, year;
        Toggle agree;
        Button submitButton;
        Text message, fps;
        bool busy;
        int thisYear;

        protected override void Build(RectTransform root)
        {
            fps = AuthChrome.Build(root, App);
            RectTransform panel = AuthChrome.Panel(root, "ĐĂNG KÝ", UiSpec.Register.PanelSize, UiSpec.Register.PanelOffset, UiSpec.Register.Title);
            username = Field(panel, "Username", "Tên đăng nhập", false, AccountRules.UsernameMax, UiSpec.Register.Username);
            password = Field(panel, "Password", "Mật khẩu", true, AccountRules.PasswordMax, UiSpec.Register.Password);
            confirm = Field(panel, "Confirm", "Nhập lại mật khẩu", true, AccountRules.PasswordMax, UiSpec.Register.Confirm);
            fullName = Field(panel, "FullName", "Họ và tên", false, AccountRules.FullNameMax, UiSpec.Register.FullName);
            BuildBirthDate(panel);
            phone = Field(panel, "Phone", "Số điện thoại VD: 0385123456", false, AccountRules.PhoneMax, UiSpec.Register.Phone);
            // Như game (DigitsOnlyFilter): ô số điện thoại bỏ mọi ký tự không phải chữ số.
            phone.onValidateInput = (text, index, ch) => ch >= '0' && ch <= '9' ? ch : '\0';

            message = Message(panel);
            UiKit.Place(message.rectTransform, UiSpec.Register.Message);
            submitButton = AuthChrome.Button(panel, "Register", "ĐĂNG KÝ", Submit, AuthChrome.Green, UiSpec.Register.RegisterButton);
            AuthChrome.Button(panel, "Back", "QUAY LẠI", () => App.Show<LoginScreen>(), AuthChrome.Blue, UiSpec.Register.BackButton);
            agree = AuthChrome.Agree(panel, UiSpec.Register.AgreeBox, UiSpec.Register.AgreeText, true);
            Keyboard(Submit, username, password, confirm, fullName, phone);

            username.onValueChanged.AddListener(_ => Validate(username));
            confirm.onValueChanged.AddListener(_ => Validate(confirm));
            fullName.onEndEdit.AddListener(_ => Validate(fullName));
        }

        InputField Field(RectTransform panel, string name, string placeholder, bool secret, int max, UnityEngine.Rect r)
        {
            InputField f = AuthChrome.Input(panel, name, placeholder, secret, max, r);
            f.textComponent.fontSize = UiSpec.Register.InputFont;
            ((Text)f.placeholder).fontSize = UiSpec.Register.InputFont;
            return f;
        }

        void BuildBirthDate(RectTransform panel)
        {
            Text label = UiKit.Label("BirthLabel", panel, "Ngày sinh", UiSpec.Register.InputFont, UiKit.Theme.text);
            UiKit.Place(label.rectTransform, UiSpec.Register.BirthLabel);

            thisYear = DateTime.Now.Year;
            day = Choice(panel, "BirthDay", UiSpec.Register.BirthDay);
            month = Choice(panel, "BirthMonth", UiSpec.Register.BirthMonth);
            year = Choice(panel, "BirthYear", UiSpec.Register.BirthYear);
            month.AddOptions(Numbers(1, 12, 2));
            // Như game: năm liệt kê từ năm nay lùi về trước.
            var years = new List<string>();
            for (int y = thisYear; y > thisYear - AccountRules.BirthYears; y--) years.Add(y.ToString());
            year.AddOptions(years);
            month.onValueChanged.AddListener(_ => RefreshDays());
            year.onValueChanged.AddListener(_ => RefreshDays());
        }

        static Dropdown Choice(RectTransform panel, string name, UnityEngine.Rect r)
        {
            Dropdown d = UiKit.Dropdown(name, panel, UiSpec.Register.BirthFont);
            d.ClearOptions();
            UiKit.Place((RectTransform)d.transform, r);
            return d;
        }

        static List<string> Numbers(int from, int to, int width)
        {
            var list = new List<string>();
            for (int i = from; i <= to; i++) list.Add(i.ToString().PadLeft(width, '0'));
            return list;
        }

        int SelectedYear => thisYear - year.value;
        int SelectedMonth => month.value + 1;

        /// <summary>Số ngày theo tháng và năm đang chọn (tháng 2 năm nhuận có 29 ngày); giữ ngày đã chọn nếu còn hợp lệ.</summary>
        void RefreshDays()
        {
            int keep = day.options.Count > 0 ? day.value : 0;
            int days = DateTime.DaysInMonth(SelectedYear, SelectedMonth);
            day.ClearOptions();
            day.AddOptions(Numbers(1, days, 2));
            day.SetValueWithoutNotify(Mathf.Min(keep, days - 1));
            day.RefreshShownValue();
        }

        DateTime BirthDate => new DateTime(SelectedYear, SelectedMonth, day.value + 1);

        public override void OnShow()
        {
            username.text = password.text = confirm.text = fullName.text = phone.text = "";
            year.SetValueWithoutNotify(Mathf.Clamp(thisYear - DefaultBirthYear, 0, AccountRules.BirthYears - 1));
            month.SetValueWithoutNotify(0);
            year.RefreshShownValue();
            month.RefreshShownValue();
            day.ClearOptions();
            RefreshDays();
            day.SetValueWithoutNotify(0);
            day.RefreshShownValue();
            Say(message, "");
            Focus(username);
        }

        protected override void Update()
        {
            fps.text = $"FPS: {Mathf.RoundToInt(1f / Mathf.Max(Time.smoothDeltaTime, 0.0001f))}";
        }

        /// <summary>Báo lỗi của ô vừa sửa ngay khi gõ, chỉ khi ô đó đã có chữ.</summary>
        void Validate(InputField changed)
        {
            string e = null;
            if (changed == username && username.text.Length > 0) e = AccountRules.CheckUsername(username.text);
            else if (changed == confirm && confirm.text.Length > 0) e = AccountRules.CheckConfirm(password.text, confirm.text);
            else if (changed == fullName && fullName.text.Length > 0) e = AccountRules.CheckFullName(fullName.text);
            Say(message, e);
        }

        async void Submit()
        {
            if (busy) return;
            if (!agree.isOn)
            {
                Say(message, "Hãy đồng ý với Điều khoản và Chính sách bảo mật");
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
            submitButton.interactable = false;
            submitButton.GetComponentInChildren<Text>().text = "ĐANG TẠO…";
            AuthResult r = await App.Auth.Register(form);
            busy = false;
            submitButton.interactable = true;
            submitButton.GetComponentInChildren<Text>().text = "ĐĂNG KÝ";
            if (!r.Ok)
            {
                Say(message, r.Error);
                return;
            }
            App.Session = r.Session;
            GameApp.Prefs.LastUser = r.Session.Username;
            App.Show<ServerSelectScreen>();
        }
    }
}
