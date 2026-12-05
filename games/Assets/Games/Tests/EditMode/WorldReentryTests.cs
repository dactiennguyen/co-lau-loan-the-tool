using Games.Controls;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class WorldReentryTests
    {
        // docs/app/battle-transition.md#hết-trận-và-về-bản-đồ: sqir.r() 0xee3530 = sqlf.p.setVisible(true) ở mỗi cảnh bản đồ mới.
        // Lỗi 05/12: tự động đang đánh thì tắt màn hình, server ngắt (60 s không gói), GameApp.BackToLogin bỏ trận dở nên
        // WorldAttack.LeaveBattle không chạy; WorldScreen dùng lại ở lần đăng nhập sau còn nhóm HUD chơi ẩn từ hộp VS, mất cần điều khiển.
        [Test]
        public void New_map_scene_after_an_abandoned_battle_shows_the_controls_again()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                WorldHud hud = world.Hud;
                GameObject controls = hud.Root.Find("Controls").gameObject;
                Assert.IsTrue(controls.activeSelf);

                hud.SetPlayVisible(false); // hộp VS rồi trận (WorldAttack.StartTransition); mất kết nối giữa trận: không có Finished
                Assert.IsFalse(controls.activeSelf);

                world.Root.gameObject.SetActive(true);
                world.Enter(offline.bytes); // vào game lại: bản đồ của lần đăng nhập mới

                Assert.IsTrue(hud.PlayVisible, "nhóm sqlf.p hiện lại");
                Assert.IsTrue(controls.activeInHierarchy, "cần điều khiển, nút nhảy, chém, đổi mục tiêu");
                Transform joystick = controls.transform.Find("Joystick");
                bool dpad = HudPrefs.Dpad;
                Assert.AreEqual(!dpad, joystick.gameObject.activeInHierarchy);
                Assert.AreEqual(dpad, controls.transform.Find("Dpad").gameObject.activeInHierarchy);
                Assert.IsTrue(joystick.GetComponent<VirtualJoystick>().enabled);
                Assert.IsTrue(joystick.GetComponent<Image>().raycastTarget, "vùng cần nhận chạm");
                foreach (string button in new[] { "Jump", "Attack", "Target" })
                    Assert.IsTrue(controls.transform.Find(button).gameObject.activeInHierarchy, button);
                Assert.IsNotNull(world.View, "cảnh bản đồ mới");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }
    }
}
