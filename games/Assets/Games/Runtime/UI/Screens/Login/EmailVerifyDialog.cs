using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.EmailVerifySpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hộp xác minh Gmail (docs/app/hud-windows.md#hộp-xác-minh-gmail; luật: game-server/docs/rules/verify.md): Gmail lúc đăng ký đã che (server
    /// không gửi bản đầy đủ) và không đổi được ở đây, Gửi mã có đếm ngược, sáu ô số, Xác minh. Sai Gmail thì nhờ quản trị viên đổi. Server kiểm
    /// mọi thứ, hộp chỉ hiện câu báo server trả.
    /// </summary>
    public sealed class EmailVerifyDialog : MonoBehaviour
    {
        Func<Task<EmailVerifyAnswer>> _send;
        Func<string, Task<EmailVerifyAnswer>> _confirm;
        TaskCompletionSource<bool> _done;
        EmailVerifyAsk _ask;
        RegisterArt _art;
        InputField _code;
        Button _sendButton, _submitButton;
        Text _intro, _sendLabel, _message;
        Image[] _boxes;
        Text[] _digits;
        /// <summary>Giờ máy (ms) gửi lại được; không dùng giờ của Unity vì nó đứng khi sang app Gmail.</summary>
        long _sendAt;
        int _shownWait = -1;
        bool _sent, _busy;

        /// <param name="send">Gửi mã tới Gmail lúc đăng ký.</param>
        /// <param name="confirm">Nhập mã.</param>
        /// <param name="help">Dòng dưới cùng; null: nhờ quản trị viên đổi Gmail.</param>
        /// <returns>Hộp; chờ kết quả bằng <see cref="Result"/>.</returns>
        public static EmailVerifyDialog Open(Transform parent, EmailVerifyAsk ask, Func<Task<EmailVerifyAnswer>> send,
            Func<string, Task<EmailVerifyAnswer>> confirm, string help = null)
        {
            Image dim = UiKit.Image("EmailVerify", UiKit.Overlay(parent), UiColor.Of(Palette.Black, RegisterSpec.DimAlpha));
            UiKit.Stretch(dim.rectTransform);
            dim.gameObject.AddComponent<UiModal>();
            var dialog = dim.gameObject.AddComponent<EmailVerifyDialog>();
            dialog._send = send;
            dialog._confirm = confirm;
            dialog._ask = ask;
            dialog._done = new TaskCompletionSource<bool>();
            dialog.Build(dim.transform, help ?? L.T("login.verify.help"));
            return dialog;
        }

        /// <summary>true: vừa xác minh xong; false: đóng hộp, Để sau, hay màn bị huỷ.</summary>
        public Task<bool> Result => _done.Task;

        void Build(Transform root, string help)
        {
            _art = Resources.Load<RegisterArt>(RegisterSpec.ArtResource);
            LoginArt login = LoginArt.Load();
            Image frame = UiKit.Image("Box", root, Color.white, _art.panel);
            frame.pixelsPerUnitMultiplier = RegisterSpec.PanelSlice;
            RectTransform panel = UiKit.Center(frame.rectTransform, Spec.PanelSize, RegisterSpec.PanelOffset);
            Corner(panel, _art.topLeft, 0, 1);
            Corner(panel, _art.topRight, 1, 1);
            Corner(panel, _art.bottomLeft, 0, 0);
            Corner(panel, _art.bottomRight, 1, 0);
            Image plate = UiKit.Image("TitlePlate", panel, Color.white, _art.title);
            plate.pixelsPerUnitMultiplier = RegisterSpec.PanelSlice;
            UiKit.Place(plate.rectTransform, Spec.Title);
            UiKit.Stretch(AuthArtwork.ArtText("Title", plate.transform, L.T("login.verify.title"), _art.bold, AuthArtSpec.Size18, Color.white, TextAnchor.MiddleCenter, true).rectTransform);
            Image close = UiKit.Image("Close", panel, Color.white, _art.close);
            UiKit.Place(close.rectTransform, Spec.Close);
            UiKit.Click(close, () => Finish(false));

            _intro = Line(panel, "Intro", "", _art.regular, Spec.IntroFont, Color.black, Spec.Intro);
            Line(panel, "Gmail", _ask.Email, _art.bold, Spec.GmailFont, AuthArtwork.Ink, Spec.Gmail);
            BuildCode(panel, _ask.Digits > 0 ? _ask.Digits : Spec.Digits);
            _message = Line(panel, "Message", "", _art.regular, Spec.MessageFont, Color.black, Spec.Message);
            _message.horizontalOverflow = HorizontalWrapMode.Wrap;

            _sendButton = AuthArtwork.ArtButton(panel, "Send", "", login.green, login, SendCode);
            UiKit.Place((RectTransform)_sendButton.transform, Spec.Send);
            _sendLabel = _sendButton.GetComponentInChildren<Text>();
            _submitButton = AuthArtwork.ArtButton(panel, "Submit", L.T("login.verify.button.submit"), login.orange, login, Submit);
            UiKit.Place((RectTransform)_submitButton.transform, Spec.Submit);

            Line(panel, "Help", help, _art.regular, Spec.HelpFont, AuthArtwork.Hint, Spec.Help);
            if (!_ask.Required) Link(panel, "Later", L.T("login.verify.button.later"), Spec.Later, () => Finish(false));

            _sent = _ask.HasCode;
            Guide();
            if (_ask.HasCode) Say(L.T("login.verify.has_code"), true);
            Count(_ask.Wait);
        }

        static void Corner(Transform panel, Sprite sprite, int x, int y)
        {
            Image image = UiKit.Image(sprite.name, panel, Color.white, sprite);
            UiKit.Corner(image.rectTransform, new Vector2(x, y), RegisterSpec.CornerSize, Vector2.zero);
            image.raycastTarget = false;
        }

        static Text Line(Transform panel, string name, string text, Font font, int size, Color color, Rect rect)
        {
            Text t = AuthArtwork.ArtText(name, panel, text, font, size, color, TextAnchor.MiddleCenter);
            UiKit.Place(t.rectTransform, rect);
            t.raycastTarget = false;
            return t;
        }

        void Link(Transform panel, string name, string text, Rect rect, Action click)
        {
            Text t = Line(panel, name, text, _art.bold, Spec.LinkFont, AuthArtwork.Link, rect);
            t.raycastTarget = true;
            UiKit.Click(t, click).transition = Selectable.Transition.None;
        }

        /// <summary>Sáu ô số, trên chúng là một ô nhập trong suốt nhận phím và dán; gõ đủ số thì tự gửi.</summary>
        void BuildCode(Transform panel, int digits)
        {
            _boxes = new Image[digits];
            _digits = new Text[digits];
            Rect row = Spec.Boxes(digits);
            for (int i = 0; i < digits; i++)
            {
                _boxes[i] = UiKit.Image("Digit" + i, panel, Color.white, _art.input);
                _boxes[i].pixelsPerUnitMultiplier = AuthArtSpec.FieldSlice;
                UiKit.Place(_boxes[i].rectTransform, new Rect(row.x + i * (Spec.Box.x + Spec.BoxGap), row.y, Spec.Box.x, Spec.Box.y));
                _digits[i] = AuthArtwork.ArtText("Text", _boxes[i].transform, "", _art.bold, Spec.DigitFont, AuthArtwork.Ink, TextAnchor.MiddleCenter);
                UiKit.Stretch(_digits[i].rectTransform);
            }
            _code = UiKit.Input("Code", panel, "", InputKind.Text, digits, new InputStyle
            {
                Font = _art.bold, FontSize = RegisterSpec.InputFont, Text = Color.clear, Placeholder = Color.clear,
                Transition = Selectable.Transition.None,
            });
            UiKit.Place((RectTransform)_code.transform, row);
            _code.targetGraphic.color = Color.clear;
            _code.customCaretColor = true;
            _code.caretColor = _code.selectionColor = Color.clear;
            _code.onValidateInput = (text, index, c) => c >= '0' && c <= '9' ? c : '\0'; // IntegerNumber nhận cả dấu trừ
            _code.keyboardType = TouchScreenKeyboardType.NumberPad;
            _code.onValueChanged.AddListener(Typed);
        }

        void Typed(string code)
        {
            ShowDigits();
            if (code.Length == _digits.Length && !_busy) Submit();
        }

        void ShowDigits()
        {
            string code = _code.text;
            for (int i = 0; i < _digits.Length; i++)
            {
                _digits[i].text = i < code.Length ? code[i].ToString() : "";
                _boxes[i].color = _code.isFocused && i == code.Length ? Spec.ActiveBox : Color.white;
            }
        }

        void Update()
        {
            Tick();
            ShowDigits();
        }

        void OnDestroy() => _done?.TrySetResult(false);

        /// <summary>Dòng hướng dẫn: trước và sau khi gửi mã.</summary>
        void Guide() => _intro.text = L.T(_sent ? "login.verify.intro_sent" : "login.verify.intro");

        void Count(int seconds)
        {
            _sendAt = GameClock.UtcNowMs + seconds * 1000L;
            _shownWait = -1;
            Tick();
        }

        /// <summary>Nhãn và khoá của nút Gửi mã theo số giây còn phải chờ.</summary>
        void Tick()
        {
            int wait = (int)Math.Max(0, (_sendAt - GameClock.UtcNowMs + 999) / 1000);
            _sendButton.interactable = !_busy && wait == 0;
            if (wait == _shownWait) return;
            _shownWait = wait;
            _sendLabel.text = wait > 0 ? L.F("login.verify.button.wait", ("seconds", wait)) : L.T(_sent ? "login.verify.button.resend" : "login.verify.button.send");
        }

        void Say(string text, bool ok)
        {
            _message.text = text ?? "";
            _message.color = ok ? UiColor.Of(Palette.DarkGreen) : AuthArtwork.ErrorColor;
        }

        async void SendCode()
        {
            EmailVerifyAnswer a = await Run(_send);
            if (a == null || Verified(a) || Offline(a)) return;
            if (a.Ok)
            {
                _sent = true;
                Guide();
                _code.text = "";
                _code.ActivateInputField();
            }
            Say(a.Text, a.Ok);
            Count(a.Wait);
        }

        async void Submit()
        {
            string code = _code.text;
            if (code.Length < _digits.Length) { Say(L.F("login.verify.error.code_short", ("digits", _digits.Length)), false); return; }
            EmailVerifyAnswer a = await Run(() => _confirm(code));
            if (a == null || Verified(a) || Offline(a)) return;
            _code.text = ""; // sai thì gõ lại từ đầu
            Say(a.Text, false);
            Count(a.Wait);
        }

        /// <summary>Mất mạng: giữ mã đã gõ và đồng hồ gửi lại, bấm Xác minh để thử lại.</summary>
        bool Offline(EmailVerifyAnswer a)
        {
            if (a.Step != 0) return false;
            Say(a.Text, false);
            return true;
        }

        bool Verified(EmailVerifyAnswer a)
        {
            if (!a.Ok || a.Step != EmailVerifyAnswer.Code) return false;
            Finish(true);
            return true;
        }

        /// <summary>Một lệnh một lúc; trả null khi đang bận hay hộp đã đóng trong lúc chờ.</summary>
        async Task<EmailVerifyAnswer> Run(Func<Task<EmailVerifyAnswer>> call)
        {
            if (_busy) return null;
            Busy(true);
            EmailVerifyAnswer a;
            try
            {
                a = await call();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                a = EmailVerifyAnswer.Fail(RemoteAuthService.UnreachableText);
            }
            if (this == null) return null;
            Busy(false);
            return a;
        }

        void Busy(bool on)
        {
            _busy = on;
            _submitButton.interactable = _code.interactable = !on;
            Tick();
            if (on) Say(L.T("login.verify.busy"), true);
        }

        void Finish(bool verified)
        {
            _done.TrySetResult(verified);
            Destroy(gameObject);
        }
    }
}
