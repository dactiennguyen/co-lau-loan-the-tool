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
    /// nút đang trên cùng; Enter ở form và hộp thoại NPC (#phím-enter-ở-form-và-hộp-thoại-npc).</summary>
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

        // docs/app/hud-windows.md#phím-enter-ở-pháp-sư
        [Test]
        public void A_window_can_hold_back_enter_and_the_smith_takes_only_the_main_enter_key()
        {
            UiEnterPress enter = _root.AddComponent<UiEnterPress>();
            Assert.IsTrue(enter.Allowed, "không đặt điều kiện thì được");
            bool popup = true;
            enter.When = () => !popup;
            Assert.IsFalse(enter.Allowed, "bảng chi tiết đang mở thì Enter là của bảng");
            popup = false;
            Assert.IsTrue(enter.Allowed);
            Assert.AreEqual(new[] { KeyCode.Return }, Games.UI.Specs.GameInputSpec.SmithStart, "sqjj.keyDown: chỉ mã 66");
        }

        // docs/app/hud-windows.md#phím-enter-ở-form-và-hộp-thoại-npc
        [Test]
        public void Enter_in_a_form_presses_only_a_shown_enabled_button()
        {
            int pressed = 0;
            Image bg = UiKit.Image("Send", _root.transform, Color.white);
            Button send = UiKit.Click(bg, () => pressed++);
            Assert.IsTrue(UiKit.Submit(send), "nút hiện và bật thì bấm");
            Assert.AreEqual(1, pressed);
            send.interactable = false;
            Assert.IsFalse(UiKit.Submit(send), "nút tắt thì không bấm");
            send.interactable = true;
            bg.gameObject.SetActive(false);
            Assert.IsFalse(UiKit.Submit(send), "nút ẩn thì không bấm");
            Assert.IsFalse(UiKit.Submit(null));
            Assert.AreEqual(1, pressed);
        }

        [Test]
        public void Npc_dialog_arrows_stop_at_both_ends()
        {
            Assert.AreEqual(1, NpcDialog.FocusStep(0, 3, 1));
            Assert.AreEqual(2, NpcDialog.FocusStep(2, 3, 1), "nút cuối thì đứng yên");
            Assert.AreEqual(0, NpcDialog.FocusStep(0, 3, -1), "nút đầu thì đứng yên");
            Assert.AreEqual(0, NpcDialog.FocusStep(0, 0, 1), "không có nút");
        }
    }
}
