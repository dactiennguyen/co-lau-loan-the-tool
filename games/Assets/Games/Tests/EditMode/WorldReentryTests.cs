using Games.Controls;
using Games.Core.AutoFarm;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Net;
using Games.Core.Text;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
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

        // Lỗi 16/12: đăng xuất rồi vào nhân vật khác thì mất nút Tự động. Màn bản đồ dùng lại, HUD mới (WorldHud.NewState) chỉ được dựng lúc
        // bản đồ tới, sau khi các phần của màn đã gắn, nên xoá mất thứ chúng vừa đặt lên HUD.
        [Test]
        public void Another_character_after_logout_keeps_what_the_screen_put_on_the_hud()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            LogAssert.ignoreFailingMessages = true; // dựng bản đồ lần hai gọi Destroy, EditMode báo lỗi
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                // EditMode không chạy Awake: gắn tay phần của phiên mà màn bản đồ đọc.
                GameApp app = host.AddComponent<GameApp>();
                var services = new Services(null) { WorldData = new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, data) => true), null) };
                typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, services);
                typeof(GameApp).GetProperty(nameof(GameApp.AutoFarm)).SetValue(app, new AutoFarmController(new NoTransport()));
                var world = new WorldScreen();
                world.Create(app, host.transform);
                world.Root.gameObject.SetActive(true);
                Transform row = world.Hud.Root.Find("Cluster/QuickRow");
                GameObject auto = row.Find(L.T("hud.cluster.auto")).gameObject;

                app.Services.Character = new CharacterRecord { name = "NickMot", level = 10, element = 1 };
                world.OnShow();
                world.Enter(offline.bytes);
                Assert.IsTrue(auto.activeSelf, "lần vào đầu có nút Tự động");
                world.Hud.Hear(ChatState.ChatPrivate, "Người A", "của nick một");
                Transform lines = world.Hud.Root.Find("Chat/Outside/Panel/Messages/Content");
                Assert.AreEqual(1, lines.childCount);

                world.OnHide(); // đăng xuất
                app.Services.Character = new CharacterRecord { name = "NickHai", level = 10, element = 1 };
                world.OnShow();
                // Các gói tới giữa lúc màn hiện và lúc có bản đồ.
                world.Hud.State.DonateButton = true;
                world.Hud.Hear(ChatState.ChatNear, "Người B", "của nick hai");
                world.Enter(offline.bytes);

                Assert.IsTrue(auto.activeSelf, "vào nhân vật khác vẫn có nút Tự động");
                Assert.IsTrue(world.Hud.State.DonateButton, "thứ đặt lên HUD trước khi có bản đồ còn nguyên");
                Assert.IsEmpty(world.Hud.State.Chat.Lines.FindAll(l => l.Text == "của nick một"), "chat của nhân vật trước đã bỏ");
                Assert.AreEqual(1, lines.childCount, "khung chat trên màn chơi chỉ còn tin của nhân vật này");
                world.OnHide();
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        sealed class NoTransport : IAutoTransport
        {
            public bool Send(byte[] payload) => false;
            public void Toast(string text) { }
            public void KeyUp(int key) { }
            public bool PathWalking => false;
            public void StopPathWalk() { }
        }
    }
}
