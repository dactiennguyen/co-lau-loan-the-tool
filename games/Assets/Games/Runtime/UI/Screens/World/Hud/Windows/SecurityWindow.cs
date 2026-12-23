using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Security;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudSecuritySpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ Bảo mật (docs/app/hud-windows.md#bảo-mật): Gmail của tài khoản (xác minh bằng <see cref="EmailVerifyDialog"/>, đổi thì sang web) và
    /// đổi mật khẩu. Server kiểm mọi ô, cửa sổ chỉ hiện câu báo server trả.
    /// </summary>
    sealed class SecurityWindow : HudWindowBase
    {
        public const string Name = "Security";
        static readonly (string name, string label)[] Rows =
            { ("current", "security.password.current"), ("new", "security.password.new"), ("confirm", "security.password.confirm") };

        readonly InputField[] _fields = new InputField[Rows.Length];
        Text _address, _status, _message;
        GameObject _verify;
        Button _save;
        EmailVerifyDialog _dialog;
        bool _busy;

        public SecurityWindow(HudWindows host) : base(host) { }

        bool IsOpen => Current == Name;

        internal EmailVerifyDialog VerifyDialog => _dialog;

        public void Open()
        {
            Rect box = Spec.Box(StageSize.Current(), StageMode.Portrait);
            RectTransform f = Dialog(Name, L.T("security.title"), StageMode.Portrait ? FromStage(box) : box);

            Transform gmail = Panel(f, "Gmail", Spec.Gmail.Card).transform;
            Heading(gmail, L.T("security.gmail.title"));
            _address = Line(gmail, "Address", "", Spec.TextSize, Spec.Gmail.Address);
            _status = Line(gmail, "Status", "", Spec.NoteSize, Spec.Gmail.Status);
            _verify = ColorBtn(gmail, L.T("security.gmail.verify"), CommonSpec.Button.Blue, Spec.Gmail.Verify, Verify, Spec.ButtonSize).gameObject;
            ColorBtn(gmail, L.T("security.gmail.change"), CommonSpec.Button.Gray, Spec.Gmail.Change, () => Hud.OpenAccountPage(), Spec.ButtonSize);

            Transform password = Panel(f, "Password", Spec.Password.Card).transform;
            Heading(password, L.T("security.password.title"));
            for (int i = 0; i < Rows.Length; i++)
            {
                Line(password, "Label " + Rows[i].name, L.T(Rows[i].label), Spec.TextSize, Spec.Password.Label(i));
                _fields[i] = TextField(password, Rows[i].name, "", AccountSpec.PasswordMax, Spec.Password.Field(i));
                _fields[i].contentType = InputField.ContentType.Password;
            }
            _message = Line(password, "Message", "", Spec.NoteSize, Spec.Password.Message, TextAnchor.MiddleCenter);
            _save = ColorBtn(password, L.T("security.password.save"), CommonSpec.Button.Blue, Spec.Password.Save, Save);
            Busy(_busy); // mở lại lúc lệnh trước chưa được trả lời
            Updated();
        }

        static void Heading(Transform parent, string text) =>
            UiKit.Txt(parent, "Heading", text, TextStyle.Heading(Spec.HeadSize, GroupInk, TextAnchor.MiddleLeft), Spec.Head);

        static Text Line(Transform parent, string name, string text, float size, Rect r, TextAnchor align = TextAnchor.MiddleLeft) =>
            UiKit.Txt(parent, name, text, TextStyle.Body(size, Ink, align), r);

        /// <summary>Phần Gmail theo trạng thái mới; mất kết nối thì giữ cái đang hiện.</summary>
        public void Updated()
        {
            SecurityState s = Hud.State.Security;
            if (!IsOpen || s == null) return;
            _address.text = s.Email.Length > 0 ? s.Email : L.T("security.gmail.none");
            _status.text = s.Email.Length == 0 ? "" : L.T(s.Verified ? "security.gmail.verified" : s.VerifyOpen ? "security.gmail.unverified" : "security.gmail.off");
            _status.color = s.Verified ? OwnedInk : UiColor.Of(AuthArtSpec.ErrorRed);
            _verify.SetActive(s.CanVerify);
        }

        Task<SecurityInfo> Do(SecurityOp op, params string[] texts) =>
            Hud.SecurityHandler != null ? Hud.SecurityHandler.Do(op, texts) : Task.FromResult(SecurityInfo.Fail(WorldHud.NotConnected));

        async void Save()
        {
            if (_busy) return;
            Busy(true);
            Say(L.T("security.busy"), true);
            SecurityInfo done;
            try
            {
                done = await Do(SecurityOp.Password, _fields[0].text, _fields[1].text, _fields[2].text);
            }
            finally
            {
                Busy(false);
            }
            if (!IsOpen)
            {
                if (Hud.SecurityHandler != null) HudToast(done.Text); // đóng cửa sổ lúc đang chờ
                return;
            }
            Say(done.Text, done.Ok);
            if (!done.Ok) return;
            foreach (InputField field in _fields) field.text = "";
        }

        void Busy(bool on)
        {
            _busy = on;
            if (_save != null) _save.interactable = !on;
        }

        void Say(string text, bool ok)
        {
            _message.text = text;
            _message.color = ok ? OwnedInk : UiColor.Of(AuthArtSpec.ErrorRed);
        }

        async void Verify()
        {
            SecurityState s = Hud.State.Security;
            if (s == null || !s.CanVerify || _dialog != null) return;
            string text = "";
            async Task<EmailVerifyAnswer> Ask(SecurityOp op, params string[] texts)
            {
                SecurityInfo i = await Do(op, texts);
                text = i.Text;
                int step = i.Op == SecurityOp.SendCode ? EmailVerifyAnswer.Send : i.Op == SecurityOp.Code ? EmailVerifyAnswer.Code : 0;
                return new EmailVerifyAnswer { Step = step, Ok = i.Ok, Text = i.Text, Wait = i.Wait };
            }
            var ask = new EmailVerifyAsk
            {
                Required = true, // không có Để sau: đóng hộp là quay về cửa sổ này
                Email = s.Email, Digits = s.Digits, HasCode = s.HasCode, Wait = (int)Math.Max(0, (s.ResendAt - GameClock.UtcNowMs + 999) / 1000),
            };
            _dialog = EmailVerifyDialog.Open(Host.HudRoot, ask, () => Ask(SecurityOp.SendCode), code => Ask(SecurityOp.Code, code), L.T("security.gmail.help"));
            bool verified = await _dialog.Result;
            _dialog = null;
            if (verified) HudToast(text);
        }

        public void CloseVerify()
        {
            if (_dialog != null) UnityEngine.Object.Destroy(_dialog.gameObject);
        }
    }
}
