using System;
using System.IO;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Ô mã xác nhận giả của màn Đăng ký hay Đăng nhập: mở màn là có ngay một ảnh, mỗi lần đổi mã lại gửi ảnh đó với mã mới.</summary>
        sealed class MockCaptcha : ICaptchaField
        {
            readonly byte[] _png;
            readonly int _length;
            uint _next = 1;

            public MockCaptcha(byte[] png, int length = 5)
            {
                _png = png;
                _length = length;
            }

            public CaptchaImage Current { get; private set; }

            public event Action<CaptchaImage> Changed;

            public void Open() => Refresh();

            public void Close() => Current = null;

            public bool Waiting => false;

            public Task Settled() => Task.CompletedTask;

            public bool Refresh()
            {
                Current = new CaptchaImage { Id = _next++, Length = _length, Png = _png };
                Changed?.Invoke(Current);
                return true;
            }

            /// <summary>Server báo lúc này không cần nhập mã (ảnh mã 0): ẩn ô mã.</summary>
            public void Hide()
            {
                Current = null;
                Changed?.Invoke(null);
            }
        }

        /// <summary>
        /// Màn Đăng nhập lúc server đòi mã xác nhận: <c>login-captcha</c> hàng mã vừa hiện; <c>-error</c> sai mã (đã gõ, ảnh mới, câu của
        /// server); <c>-long</c> mã 8 ký tự (ảnh rộng nhất); <c>-relogin</c> tự nối lại bị chặn vì mã, về màn Đăng nhập kèm hộp báo;
        /// <c>-gone</c> hàng mã hiện rồi server báo không cần nữa (phải giống hệt <c>login</c>); <c>login-plain-captcha</c> bản không ảnh,
        /// sai mã; <c>login-plain-captcha-gone</c> như <c>-gone</c> cho bản không ảnh. Ảnh: CLLT_MOCK_CAPTCHA hay ảnh vẽ tạm.
        /// </summary>
        static void LoginCaptchaAt(GameApp app, string name)
        {
            const string wrong = "Mã xác nhận không đúng.";
            bool longCode = name == "login-captcha-long";
            ICaptchaField before = app.Services.LoginCaptcha;
            MockCaptcha captcha = longCode ? new MockCaptcha(PlaceholderCaptcha("K7XPM7KX"), 8) : new MockCaptcha(MockCaptchaPng());
            app.Services.LoginCaptcha = captcha;
            AfterShot.Add(() => app.Services.LoginCaptcha = before);
            app.Session = null;
            LoginScreen login = name.StartsWith("login-plain") ? PlainLogin(app) : app.Show<LoginScreen>();
            switch (name)
            {
                case "login-captcha-gone":
                case "login-plain-captcha-gone":
                    captcha.Hide();
                    break;
                case "login-captcha-error":
                    FindDeep(login.Root, "Code").GetComponent<InputField>().text = "U29Q";
                    UiKit.Toast(login.Root, wrong);
                    // Dòng báo nổi sống vài giây: bỏ sau khi chụp để không lọt vào màn sau.
                    AfterShot.Add(() =>
                    {
                        foreach (UiToast toast in UnityEngine.Object.FindObjectsOfType<UiToast>()) UnityEngine.Object.Destroy(toast.gameObject);
                    });
                    break;
                case "login-captcha-long":
                    FindDeep(login.Root, "Code").GetComponent<InputField>().text = "K7XPM7KX";
                    break;
                case "login-captcha-relogin":
                    UiKit.Notice(login.Root, L.F("login.captcha.relogin", ("reason", L.T("register.error.captcha_empty"))));
                    break;
                case "login-plain-captcha":
                    FindDeep(login.Root, "Code").GetComponent<InputField>().text = "U29Q";
                    FindDeep(login.Root, "Message").GetComponent<Text>().text = wrong;
                    break;
            }
        }

        /// <summary>Màn Đăng nhập bản không ảnh (<see cref="AuthChrome"/>, dùng khi thiếu asset GameLogin): dựng một màn riêng đè lên màn
        /// thật, chụp xong thì bỏ.</summary>
        static LoginScreen PlainLogin(GameApp app)
        {
            app.Session = null;
            LoginScreen shown = app.Show<LoginScreen>();
            var plain = new LoginScreen { Plain = true };
            plain.Create(app, shown.Root.parent);
            shown.Root.gameObject.SetActive(false);
            plain.Root.gameObject.SetActive(true);
            plain.OnShow();
            AfterShot.Add(() =>
            {
                plain.OnHide();
                UnityEngine.Object.Destroy(plain.Root.gameObject);
            });
            return plain;
        }

        /// <summary>Ảnh của server (CLLT_MOCK_CAPTCHA = đường dẫn PNG, 168 × 60 cho 5 ký tự); không có thì vẽ một ảnh tạm cùng cỡ.</summary>
        static byte[] MockCaptchaPng()
        {
            string path = Environment.GetEnvironmentVariable("CLLT_MOCK_CAPTCHA");
            if (!string.IsNullOrEmpty(path) && File.Exists(path)) return File.ReadAllBytes(path);
            return PlaceholderCaptcha("K7XPM");
        }

        /// <summary>Chữ 5 × 7 điểm của ảnh tạm (mỗi hàng 5 bit, bit cao bên trái).</summary>
        static readonly (char letter, byte[] rows)[] CaptchaGlyphs =
        {
            ('K', new byte[] { 0x11, 0x12, 0x14, 0x18, 0x14, 0x12, 0x11 }),
            ('7', new byte[] { 0x1F, 0x01, 0x02, 0x04, 0x08, 0x08, 0x08 }),
            ('X', new byte[] { 0x11, 0x11, 0x0A, 0x04, 0x0A, 0x11, 0x11 }),
            ('P', new byte[] { 0x1E, 0x11, 0x11, 0x1E, 0x10, 0x10, 0x10 }),
            ('M', new byte[] { 0x11, 0x1B, 0x15, 0x15, 0x11, 0x11, 0x11 }),
        };

        static byte[] PlaceholderCaptcha(string text)
        {
            const int cell = 28, height = 60, dot = 4;
            int width = cell + cell * text.Length;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var random = new System.Random(7);
            var pixels = new Color32[width * height];
            for (int i = 0; i < pixels.Length; i++)
            {
                byte v = (byte)(236 + random.Next(16));
                pixels[i] = new Color32(v, v, (byte)Math.Min(255, v + 6), 255);
            }
            Color32[] inks = { new Color32(40, 70, 150, 255), new Color32(150, 50, 60, 255), new Color32(30, 110, 80, 255) };
            for (int k = 0; k < text.Length; k++)
            {
                byte[] rows = Array.Find(CaptchaGlyphs, g => g.letter == text[k]).rows;
                if (rows == null) continue;
                Color32 ink = inks[k % inks.Length];
                int left = cell / 2 + k * cell + 2, top = 8 + random.Next(10);
                for (int r = 0; r < rows.Length; r++)
                    for (int c = 0; c < 5; c++)
                    {
                        if ((rows[r] & (0x10 >> c)) == 0) continue;
                        for (int dy = 0; dy < dot; dy++)
                            for (int dx = 0; dx < dot; dx++)
                            {
                                int x = left + c * dot + dx, y = height - 1 - (top + r * 6 + dy);
                                if (x >= 0 && x < width && y >= 0 && y < height) pixels[y * width + x] = ink;
                            }
                    }
            }
            for (int x = 0; x < width; x++)
            {
                int y = (int)(height / 2 + 12 * Math.Sin(x / 17.0));
                if (y >= 0 && y < height) pixels[y * width + x] = inks[1];
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            byte[] png = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            return png;
        }
    }
}
