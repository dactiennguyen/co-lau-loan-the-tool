using System.Collections.Generic;
using Games.Core.AutoFarm;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    // docs/app/auto-power-saver.md#máy-tính-bấm-x-khi-đang-tự-động
    public sealed class QuitPromptTests
    {
        GameObject _main;
        int _hidden, _quit, _woken;

        [SetUp]
        public void SetUp()
        {
            _main = new GameObject("UI", typeof(RectTransform), typeof(Canvas));
            _hidden = _quit = _woken = 0;
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_main);

        static AutoFarmController Running()
        {
            var farm = new AutoFarmController(new FakeAutoTransport());
            farm.Begin(new AutoSettings { Mobs = new List<int> { 7 } }, 5, 0);
            farm.OnStatus(new AutoStatus { Kind = AutoMessages.Start, Running = true, LeftMs = 3_723_000, Level = 10 }, 0);
            Assert.IsTrue(farm.Active);
            return farm;
        }

        QuitPrompt Prompt(AutoFarmController farm, bool desktop = true) =>
            new QuitPrompt(farm, _main.transform, desktop, () => _hidden++, () => _quit++, () => _woken++);

        [Test]
        public void X_while_auto_runs_asks_hide_or_quit()
        {
            QuitPrompt p = Prompt(Running());
            Assert.IsFalse(p.OnWantsToQuit(), "chặn thoát");
            Assert.IsNotNull(p.Dialog);
            Assert.AreEqual(1, _woken, "tắt màn treo máy để thấy hộp");
            var texts = new List<string>();
            foreach (Text t in p.Dialog.GetComponentsInChildren<Text>(true)) texts.Add(t.text);
            CollectionAssert.Contains(texts, "Tự động đang chạy. Ẩn game để tự động đánh tiếp, hay tắt hẳn game?");
            CollectionAssert.Contains(texts, "Ẩn");
            CollectionAssert.Contains(texts, "Tắt hẳn");

            GameObject first = p.Dialog;
            Assert.IsFalse(p.OnWantsToQuit(), "bấm X lần nữa");
            Assert.AreSame(first, p.Dialog, "không mở hộp thứ hai");

            Object.DestroyImmediate(first);
            p.ChooseHide();
            Assert.AreEqual(1, _hidden);
            Assert.AreEqual(0, _quit);

            Assert.IsFalse(p.OnWantsToQuit(), "ẩn rồi bấm X lại thì hỏi lại");
            Object.DestroyImmediate(p.Dialog);
            p.ChooseQuit();
            Assert.AreEqual(1, _quit);
            Assert.IsTrue(p.OnWantsToQuit(), "đã chọn Tắt hẳn: cho thoát");
        }

        [Test]
        public void Removed_box_asks_again()
        {
            QuitPrompt p = Prompt(Running());
            p.OnWantsToQuit();
            Object.DestroyImmediate(p.Dialog);
            Assert.IsFalse(p.OnWantsToQuit());
            Assert.IsNotNull(p.Dialog, "hộp bị gỡ mà chưa chọn: hiện lại");
            Object.DestroyImmediate(p.Dialog);
        }

        [Test]
        public void Quits_at_once_without_auto_on_phones_or_from_the_game()
        {
            Assert.IsTrue(Prompt(new AutoFarmController(new FakeAutoTransport())).OnWantsToQuit(), "tự động tắt");
            Assert.IsTrue(Prompt(Running(), desktop: false).OnWantsToQuit(), "điện thoại, Editor");
            QuitPrompt own = Prompt(Running());
            own.QuitNow();
            Assert.AreEqual(1, _quit);
            Assert.IsTrue(own.OnWantsToQuit(), "game tự thoát (đổi màn dọc/ngang)");
        }
    }
}
