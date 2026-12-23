using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>Hộp xác minh Gmail lúc đăng nhập (docs/app/hud-windows.md#hộp-xác-minh-gmail).</summary>
    public class EmailVerifyDialogTests
    {
        GameObject _root;
        EmailVerifyDialog _dialog;
        Task<bool> _result;
        readonly List<string> _calls = new List<string>();
        EmailVerifyAnswer _answer;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("Root", typeof(RectTransform), typeof(Canvas));
            _calls.Clear();
            _answer = null;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_root);

        void Open(bool required = true, bool hasCode = false, int wait = 0)
        {
            _dialog = EmailVerifyDialog.Open(_root.transform,
                new EmailVerifyAsk { Required = required, Email = "ng•••@gmail.com", HasCode = hasCode, Wait = wait },
                () => { _calls.Add("send"); return Task.FromResult(_answer); },
                code => { _calls.Add("code " + code); return Task.FromResult(_answer); });
            _result = _dialog.Result;
        }

        Button Button(string name) => _root.GetComponentsInChildren<Button>(true).Single(b => b.name == name);
        InputField Field(string name) => _root.GetComponentsInChildren<InputField>(true).Single(f => f.name == name);
        string Message => _root.GetComponentsInChildren<Text>(true).Single(t => t.name == "Message").text;
        Text Label(string name) => _root.GetComponentsInChildren<Text>(true).Single(t => t.name == name);
        string SendLabel => Button("Send").GetComponentInChildren<Text>().text;

        [Test]
        public void The_registered_gmail_stays_masked_and_needs_no_typing()
        {
            Open();
            Assert.AreEqual("ng•••@gmail.com", Label("Gmail").text);
            Assert.AreEqual(1, _root.GetComponentsInChildren<InputField>(true).Length, "chỉ có ô mã, không có ô Gmail");
            Assert.AreEqual("GỬI MÃ", SendLabel);
            _answer = new EmailVerifyAnswer { Step = EmailVerifyAnswer.Send, Ok = true, Text = "Đã gửi", Wait = 60 };
            Button("Send").onClick.Invoke();
            CollectionAssert.AreEqual(new[] { "send" }, _calls);
            Assert.AreEqual("Đã gửi", Message);
            Assert.IsFalse(Button("Send").interactable);
            StringAssert.StartsWith("GỬI LẠI (", SendLabel);
            Assert.IsFalse(_result.IsCompleted);
        }

        [Test]
        public void Six_digits_submit_by_themselves_and_a_wrong_code_is_cleared()
        {
            Open(hasCode: true, wait: 30);
            Assert.IsFalse(Button("Send").interactable, "còn phải chờ từ lần gửi trước");
            Field("Code").text = "1234";
            Button("Submit").onClick.Invoke();
            CollectionAssert.IsEmpty(_calls, "chưa đủ số thì không gửi");
            _answer = new EmailVerifyAnswer { Step = EmailVerifyAnswer.Code, Text = "Mã không đúng" };
            Field("Code").text = "111111";
            CollectionAssert.AreEqual(new[] { "code 111111" }, _calls);
            Assert.AreEqual("Mã không đúng", Message);
            Assert.AreEqual("", Field("Code").text);
            Assert.IsFalse(_result.IsCompleted);
            _answer = new EmailVerifyAnswer { Step = EmailVerifyAnswer.Code, Ok = true };
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true; // Destroy ngoài Play mode
            Field("Code").text = "012345";
            Assert.IsTrue(_result.Result);
        }

        [Test]
        public void Losing_the_network_keeps_the_typed_code_and_the_countdown()
        {
            Open(hasCode: true, wait: 30);
            _answer = EmailVerifyAnswer.Fail("Mất kết nối");
            Field("Code").text = "123456";
            Assert.AreEqual("Mất kết nối", Message);
            Assert.AreEqual("123456", Field("Code").text);
            Assert.IsFalse(Button("Send").interactable, "đồng hồ gửi lại vẫn chạy");
        }

        [Test]
        public void Closing_gives_up_and_a_reminder_offers_later()
        {
            Open(required: false);
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            Button("Later").onClick.Invoke();
            Assert.IsFalse(_result.Result);
        }
    }
}
