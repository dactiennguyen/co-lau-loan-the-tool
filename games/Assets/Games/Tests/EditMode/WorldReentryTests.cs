using Games.Controls;
using Games.Core.AutoFarm;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Players;
using Games.Core.Profile;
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

        // Đổi tên giữa phiên không phải "nhân vật khác vừa vào": lần mở bản đồ sau (qua cổng) giữ nguyên HudState, không thì mất chat và
        // những thứ chỉ đặt lên HUD một lần lúc gắn (nút Donate, mục Bảo mật, trạng thái Khoá đồ).
        [Test]
        public void A_rename_keeps_the_hud_state_at_the_next_map()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                GameApp app = host.AddComponent<GameApp>();
                var services = new Services(null) { WorldData = new RemoteWorldSource(new RemoteCharacter(new PacketRouter(), (op, data) => true), null) };
                typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, services);
                typeof(GameApp).GetProperty(nameof(GameApp.AutoFarm)).SetValue(app, new AutoFarmController(new NoTransport()));
                var world = new WorldScreen();
                world.Create(app, host.transform);
                world.Root.gameObject.SetActive(true);
                app.Services.Character = new CharacterRecord { name = "TenCu001", level = 10, element = 1 };
                world.OnShow();
                world.Enter(offline.bytes);
                var router = new PacketRouter();
                world.AttachProfile(new RemoteProfile(router, (op, data) => true));
                var state = world.Hud.State;
                state.DonateButton = true;
                world.Hud.Hear(ChatState.ChatPrivate, "Người A", "trước khi đổi tên");

                // ProfileDone: việc 1, tên "TenMoi01", khối lựa chọn.
                router.Dispatch(new Frame(Opcodes.S2C.ProfileDone, new PacketWriter().U8(1).Str("TenMoi01").U8(0).U8(2).U8(1).U8(3).U8(5).U8(1).ToArray()));
                Assert.AreEqual("TenMoi01", app.Character.name);
                world.Enter(offline.bytes); // qua cổng sang bản đồ khác

                Assert.AreSame(state, world.Hud.State, "đổi tên không dựng HudState mới");
                Assert.IsTrue(world.Hud.State.DonateButton);
                Assert.IsNotEmpty(world.Hud.State.Chat.Lines.FindAll(l => l.Text == "trước khi đổi tên"), "chat còn nguyên");
                world.AttachProfile(null);
                world.OnHide();
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // games/README.md#kết-nối-lại: server gửi Map trước; khu, túi, độ bền về sau. Chạy lại tự động ngay khi có bản đồ thì khu về sau làm nó tưởng
        // vừa rời chỗ, và nhẫn hỏng chưa kịp đổi nên server từ chối.
        [Test]
        public void Auto_comes_back_only_after_the_zone_and_the_gear_arrived()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                GameApp app = host.AddComponent<GameApp>();
                var router = new PacketRouter();
                typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, new Services(null));
                var farm = new AutoFarmController(new NoTransport());
                typeof(GameApp).GetProperty(nameof(GameApp.AutoFarm)).SetValue(app, farm);
                var world = new WorldScreen();
                world.Create(app, host.transform);
                world.Root.gameObject.SetActive(true);
                world.Enter(offline.bytes);
                world._players = new RemotePlayers(router, (op, data) => true);
                world._character = new RemoteCharacter(router, (op, data) => true);
                int map = world.View.Map.id;
                Private("_autoResume").SetValue(app, new AutoResume(new AutoSettings { Mobs = { 7 } }, map));
                Private("_rejoined").SetValue(app, true);
                Assert.IsTrue(app.AutoReturning);

                world.TickAuto();
                Assert.AreEqual(AutoFarmPhase.Off, farm.Phase, "mới có bản đồ");
                world.Hud.State.Zone.Current = 3;
                router.Dispatch(new Frame(Opcodes.S2C.Zone, ZoneMessages.Zone(map, 3, 10)));
                world.TickAuto();
                Assert.AreEqual(AutoFarmPhase.Off, farm.Phase, "chưa có túi, độ bền");
                router.Dispatch(new Frame(Opcodes.S2C.Durability, CharacterMessages.Durability(new System.Collections.Generic.List<DurabilityRow>())));
                world.TickAuto();
                Assert.AreEqual((AutoFarmPhase.Waiting, 3), (farm.Phase, farm.Zone), "gửi gói bắt đầu với khu đang đứng");
                Assert.IsFalse(app.AutoReturning);
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        // games/README.md#kết-nối-lại: màn bản đồ còn hiện lúc nối lại; gói trong game tới trước gói đăng nhập thì server đóng kết nối.
        [Test]
        public void The_old_map_sends_nothing_until_the_server_sends_the_map_again()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            LogAssert.ignoreFailingMessages = true;
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                GameApp app = host.AddComponent<GameApp>();
                typeof(GameApp).GetProperty(nameof(GameApp.Services)).SetValue(app, new Services(null));
                typeof(GameApp).GetProperty(nameof(GameApp.AutoFarm)).SetValue(app, new AutoFarmController(new NoTransport()));
                app.Services.Character = new CharacterRecord { name = "NoiLai01", level = 10, element = 1 };
                var world = new WorldScreen();
                world.Create(app, host.transform);
                world.Root.gameObject.SetActive(true);
                const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var router = new PacketRouter();
                var sent = new System.Collections.Generic.List<int>();
                var remote = new RemoteWorld(router, (op, data) => { sent.Add(op); return true; });
                typeof(WorldScreen).GetField("_remote", Hidden).SetValue(world, remote);
                System.Reflection.MethodInfo step = typeof(WorldScreen).GetMethod("StepHero", Hidden);
                void Ticks()
                {
                    for (int i = 0; i < 10; i++) step.Invoke(world, null);
                }

                router.Dispatch(new Frame(Opcodes.S2C.Map, offline.bytes));
                world.Enter(offline.bytes);
                Assert.IsNotNull(world.View?.Body);
                Ticks();
                CollectionAssert.Contains(sent, Opcodes.C2S.Move, "trên bản đồ: báo chỗ đứng");

                sent.Clear();
                remote.Reset(); // GameApp.Reconnect
                Ticks();
                CollectionAssert.IsEmpty(sent, "đang nối lại");

                router.Dispatch(new Frame(Opcodes.S2C.Map, offline.bytes));
                Ticks();
                CollectionAssert.Contains(sent, Opcodes.C2S.Move, "vào lại rồi");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        static System.Reflection.FieldInfo Private(string name) =>
            typeof(GameApp).GetField(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        [Test]
        public void A_watched_fight_cut_by_a_lost_connection_is_forgotten()
        {
            var attack = new WorldAttack(new WorldScreen());
            System.Reflection.FieldInfo watching = typeof(WorldAttack).GetField("_watching", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            watching.SetValue(attack, true);
            attack.Shown();
            Assert.AreEqual(false, watching.GetValue(attack), "trận sau là trận của mình: tự động đánh");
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
