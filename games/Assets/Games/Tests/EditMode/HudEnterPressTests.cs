using System;
using System.Collections.Generic;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>Enter ở bảng chi tiết (docs/app/hud-windows.md#phím-enter-ở-bảng-chi-tiết): bấm nút đầu của hàng nút, không bấm khi không chắc
    /// nút đang trên cùng.</summary>
    public class HudEnterPressTests
    {
        GameObject _root;

        [SetUp]
        public void Begin() => _root = new GameObject("Root", typeof(RectTransform));

        [TearDown]
        public void End() => Object.DestroyImmediate(_root);

        [Test]
        public void Only_the_first_button_of_a_detail_row_takes_enter()
        {
            var f = (RectTransform)_root.transform;
            List<Image> made = HudChrome.ButtonRow(f, 300, 0, new List<(string label, Action act)> { ("Dùng", () => { }), ("Vứt", () => { }) });
            Assert.IsNotNull(made[0].GetComponent<UiEnterPress>(), "nút đầu nhận Enter");
            Assert.IsNull(made[1].GetComponent<UiEnterPress>(), "nút sau (Vứt) không nhận Enter");
            Assert.AreEqual(1, f.GetComponentsInChildren<UiEnterPress>().Length);
        }

        [Test]
        public void An_empty_row_has_no_enter_key()
        {
            var f = (RectTransform)_root.transform;
            HudChrome.ButtonRow(f, 300, 0, new List<(string label, Action act)>());
            Assert.AreEqual(0, f.GetComponentsInChildren<UiEnterPress>().Length);
        }

        [Test]
        public void Enter_does_nothing_when_it_cannot_tell_the_button_is_on_top()
        {
            var f = (RectTransform)_root.transform;
            int pressed = 0;
            List<Image> made = HudChrome.ButtonRow(f, 300, 0, new List<(string label, Action act)> { ("Chọn", () => pressed++) });
            Assert.IsFalse(made[0].GetComponent<UiEnterPress>().TryPress(), "không có canvas / EventSystem thì không bấm");
            Assert.AreEqual(0, pressed);
        }
    }
}
