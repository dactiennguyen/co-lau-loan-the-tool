using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Security;
using Games.Core.Text;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Cửa sổ Bảo mật (docs/app/hud-windows.md#bảo-mật) và mục của nó trong menu.</summary>
    public class SecurityWindowTests
    {
        sealed class Handler : ISecurityHandler
        {
            public readonly List<string> Sent = new List<string>();
            public TaskCompletionSource<SecurityInfo> Answer = new TaskCompletionSource<SecurityInfo>();

            public Task<SecurityInfo> Do(SecurityOp op, params string[] texts)
            {
                Sent.Add($"{op} {string.Join(" ", texts)}".TrimEnd());
                return Answer.Task;
            }
        }

        GameObject _canvas;
        WorldHud _hud;
        Handler _handler;

        void Build(bool portrait = false)
        {
            StageSize.ScreenOverride = portrait ? new Vector2Int(1080, 2307) : new Vector2Int(2307, 1080);
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _handler = new Handler();
            _hud = new WorldHud((RectTransform)root.transform, null) { SecurityHandler = _handler };
        }

        [SetUp]
        public void SetUp() => LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode

        [TearDown]
        public void TearDown()
        {
            StageSize.ScreenOverride = null;
            LogAssert.ignoreFailingMessages = false;
            Object.DestroyImmediate(_canvas);
        }

        static SecurityState Gmail(bool verified = false, bool open = true, string email = "ng•••@gmail.com") =>
            new SecurityState { Email = email, Verified = verified, VerifyOpen = open };

        Transform Find(string name) => _canvas.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
        string TextOf(string name) => Find(name).GetComponent<Text>().text;
        void Press(string name) => Find(name).GetComponent<Button>().onClick.Invoke();

        [Test]
        public void The_menu_has_the_entry_next_to_logout_only_with_a_server_that_has_it()
        {
            Build();
            _hud.Open("menu");
            Assert.IsNull(Find(L.T("menu.item.security")));
            float alone = X("menu.item.logout");
            _hud.State.Security = Gmail();
            _hud.Open("menu");
            Assert.Less(X("menu.item.settings"), X("menu.item.security"));
            Assert.AreEqual(alone, X("menu.item.security"), 0.01f);
            Assert.AreEqual(X("menu.item.security") + Step, X("menu.item.logout"), 0.01f);
            Press(L.T("menu.item.security"));
            Assert.AreEqual("Security", _hud.Windows.Current);
        }

        static float Step => HudFrameSpec.Menu.ColumnStep * HudStageSpec.Scale;

        float X(string key) => Find(L.T(key)).GetComponent<RectTransform>().anchoredPosition.x;

        [Test]
        public void The_gmail_part_follows_the_state()
        {
            Build();
            foreach ((SecurityState s, string status, bool verify) in new[]
            {
                (Gmail(), L.T("security.gmail.unverified"), true), (Gmail(open: false), L.T("security.gmail.off"), false),
                (Gmail(verified: true), L.T("security.gmail.verified"), false), (Gmail(email: ""), "", false),
            })
            {
                _hud.State.Security = s;
                _hud.Open("security");
                Assert.AreEqual(status, TextOf("Status"));
                Assert.AreEqual(s.Email.Length == 0 ? L.T("security.gmail.none") : s.Email, TextOf("Address"));
                Assert.AreEqual(verify, Find(L.T("security.gmail.verify")).gameObject.activeSelf);
            }
            int opened = 0;
            _hud.OpenAccountPage = () => opened++;
            Press(L.T("security.gmail.change"));
            Assert.AreEqual(1, opened);
            _hud.State.Security = null;
            _hud.SecurityUpdated();
            Assert.AreEqual("Security", _hud.Windows.Current, "đang nối lại thì cửa sổ ở lại");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void A_wrong_password_keeps_what_was_typed(bool portrait)
        {
            Build(portrait);
            _hud.State.Security = Gmail();
            _hud.Open("security");
            string[] rows = { "current", "new", "confirm" }, typed = { "matkhau1", "matkhau2", "matkhau2" };
            InputField Field(string row) => Find(row).GetComponent<InputField>();
            for (int i = 0; i < rows.Length; i++)
            {
                Assert.AreEqual(InputField.ContentType.Password, Field(rows[i]).contentType);
                Field(rows[i]).text = typed[i];
            }
            string save = L.T("security.password.save");

            _handler.Answer.SetResult(new SecurityInfo { Op = SecurityOp.Password, Text = "Mật khẩu hiện tại không đúng" });
            Press(save);
            Assert.AreEqual("Mật khẩu hiện tại không đúng", TextOf("Message"));
            Assert.AreEqual(typed, rows.Select(r => Field(r).text));

            _handler.Answer = new TaskCompletionSource<SecurityInfo>();
            Press(save);
            Assert.IsFalse(Find(save).GetComponent<Button>().interactable);
            Press(save);
            CollectionAssert.AreEqual(new[] { "Password matkhau1 matkhau2 matkhau2", "Password matkhau1 matkhau2 matkhau2" }, _handler.Sent, "đang chờ thì không gửi thêm");
        }

        [Test]
        public void A_saved_password_clears_the_fields()
        {
            Build();
            _hud.State.Security = Gmail();
            _hud.Open("security");
            Find("new").GetComponent<InputField>().text = "matkhau2";
            _handler.Answer.SetResult(new SecurityInfo { Op = SecurityOp.Password, Ok = true, Text = "Đã đổi mật khẩu" });
            Press(L.T("security.password.save"));
            Assert.AreEqual("Đã đổi mật khẩu", TextOf("Message"));
            Assert.AreEqual("", Find("new").GetComponent<InputField>().text);
        }

        [Test]
        public void Verifying_opens_one_box_that_sends_the_code()
        {
            Build();
            _hud.State.Security = Gmail();
            _hud.Open("security");
            Press(L.T("security.gmail.verify"));
            EmailVerifyDialog box = _hud.Windows.SecurityView.VerifyDialog;
            Assert.IsNotNull(box);
            Assert.IsNull(Find("Later"));
            Press(L.T("security.gmail.verify")); // hộp che nút, nhưng bấm hai lần cùng khung hình cũng chỉ một hộp
            Assert.AreSame(box, _hud.Windows.SecurityView.VerifyDialog);
            _handler.Answer.SetResult(new SecurityInfo { Op = SecurityOp.SendCode, Ok = true, Text = "Đã gửi mã", Wait = 60 });
            box.GetComponentsInChildren<Button>().Single(b => b.name == "Send").onClick.Invoke(); // khung chat cũng có nút tên Send
            CollectionAssert.AreEqual(new[] { "SendCode" }, _handler.Sent);
            Assert.AreEqual("Đã gửi mã", box.GetComponentsInChildren<Text>().Single(t => t.name == "Message").text);
        }

        [Test]
        public void The_parts_fit_the_window_and_the_portrait_stage()
        {
            Assert.LessOrEqual(HudSecuritySpec.W, HudStageSpec.Height, "bề ngang sân khấu dọc bằng bề cao sân khấu ngang");
            Rect gmail = HudSecuritySpec.Gmail.Card, password = HudSecuritySpec.Password.Card;
            Assert.LessOrEqual(gmail.yMax, password.yMin);
            Assert.LessOrEqual(password.yMax, HudSecuritySpec.H - 10);
            Assert.Less(HudSecuritySpec.Gmail.Address.xMax, HudSecuritySpec.Gmail.Verify.xMin);
            Assert.LessOrEqual(HudSecuritySpec.Gmail.Verify.yMax, HudSecuritySpec.Gmail.Change.yMin);
            Assert.LessOrEqual(HudSecuritySpec.Gmail.Change.yMax, gmail.height);
            Assert.LessOrEqual(HudSecuritySpec.Password.Field(2).yMax, HudSecuritySpec.Password.Message.yMin + 0.01f);
            Assert.LessOrEqual(HudSecuritySpec.Password.Message.yMax, HudSecuritySpec.Password.Save.yMin);
            Assert.LessOrEqual(HudSecuritySpec.Password.Save.yMax, password.height);
        }

        [Test]
        public void The_remembered_password_changes_only_for_the_same_account()
        {
            (bool on, string user, string password) old = (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword);
            try
            {
                (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword) = (true, "tester_01", "matkhau1");
                RemoteSecurityHandler.Remember("tester_02", "matkhau2");
                Assert.AreEqual("matkhau1", AppPrefs.LastPassword);
                RemoteSecurityHandler.Remember("tester_01", "matkhau2");
                Assert.AreEqual("matkhau2", AppPrefs.LastPassword);
                AppPrefs.LastPassword = "";
                RemoteSecurityHandler.Remember("tester_01", "matkhau3");
                Assert.AreEqual("", AppPrefs.LastPassword, "máy không ghi nhớ thì không tự ghi");
            }
            finally
            {
                (AppPrefs.Remember, AppPrefs.LastUser, AppPrefs.LastPassword) = old;
            }
        }
    }
}
