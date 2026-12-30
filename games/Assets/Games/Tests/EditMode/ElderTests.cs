using System.Collections.Generic;
using Games.Core.Daily;
using Games.Core.GiftCode;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Welfare;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Games.Tests
{
    /// <summary>
    /// Hương Lão Trần Bá (docs/app/events/14-npc.md#hương-lão). Offline (<see cref="MockElder"/>, <see cref="WorldElder.AttachElder"/>):
    /// Đổi Kim, Nhiệm vụ hàng ngày và Điểm năng động là menu con trong hộp thoại NPC như <c>s2c/57</c> của game gốc, Mã quà tặng mở
    /// tab Giftcode như <c>s2c/1224</c>. Online: GiftCodeOpen mở tab Giftcode, DailyQuest vào tab Phụ của khung nhiệm vụ; menu con
    /// server làm (game-server/docs/rules/npc-menu.md, NetElderTests).
    /// </summary>
    public class ElderTests
    {
        [SetUp]
        public void Fresh()
        {
            MockElder.Points = 0;
            MockElder.DailyTaken = 0;
            UiWait.Hide();
        }

        [Test]
        public void Mock_exchanges_kim_and_reads_the_activity_points()
        {
            var s = new HudState { Money = { Kim = 120, Xu = 0 } };
            ElderReply r = MockElder.Pick(s, 79, "Đổi Kim");
            Assert.AreEqual("Con muốn đổi gì.", r.Text);
            CollectionAssert.AreEqual(new[] { "50 Kim nhận 50.000 Xu" }, r.Rows, "Đổi Kim chỉ có một dòng: nhận Xu");
            Assert.AreEqual("Bạn vừa nhận được 50.000 Xu", MockElder.Pick(s, 79, "50 Kim nhận 50.000 Xu").Toast);
            Assert.AreEqual("Bạn vừa nhận được 50.000 Xu", MockElder.Pick(s, 79, "50 Kim nhận 50.000 Xu").Toast);
            Assert.AreEqual("Không đủ Kim để thực hiện", MockElder.Pick(s, 79, "50 Kim nhận 50.000 Xu").Toast);
            Assert.AreEqual((20L, 100_000L), (s.Money.Kim, s.Money.Xu));

            r = MockElder.Pick(s, 79, "Điểm năng động");
            Assert.AreEqual("Điểm năng động tuần này: 0/100\nHết tuần lúc 00:00 thứ Hai.", r.Text);
            CollectionAssert.AreEqual(new[] { "Cách tính điểm", "Đóng" }, r.Rows, "không còn nút Đổi Xu");
            Assert.IsNull(MockElder.Pick(s, 79, "Đổi Xu"), "Đổi Xu đã bỏ: không phải nút của Hương Lão");
            r = MockElder.Pick(s, 79, "Cách tính điểm");
            CollectionAssert.AreEqual(new[] { "OK" }, r.Rows);
            Assert.AreEqual(MockElder.Help, r.Text.Replace('\n', ' '));
            foreach (string line in r.Text.Split('\n')) Assert.LessOrEqual(line.Length, MockElder.LineMax, line);
            r = MockElder.Pick(s, 79, "Đóng");
            Assert.IsNull(r.Rows);
            Assert.IsNull(r.Toast);

            MockElder.Points = 100;
            Assert.AreEqual("Điểm năng động tuần này: 100/100\nHết tuần lúc 00:00 thứ Hai.", MockElder.Pick(s, 79, "Điểm năng động").Text);

            r = MockElder.Pick(s, 79, "Mã quà tặng");
            Assert.AreEqual(WorldElder.GiftTab, r.Open, "Mã quà tặng mở tab Giftcode");
            Assert.IsNull(r.Rows);
        }

        [Test]
        public void Offline_dialog_shows_the_submenus_in_the_same_box()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, map, null, null, null);
                MapEntityLayer e = view.Entities;
                MapEntityLayer.NpcView elder = null;
                foreach (MapEntityLayer.NpcView n in e.Npcs)
                    if (n.Place.id == WorldElder.ElderNpc) elder = n;
                Assume.That(elder != null && elder.Look != null, "M1 Offline có Hương Lão");

                var s = new HudState { Money = { Kim = 100, Xu = 0 } };
                var toasts = new List<string>();
                var others = new List<string>();
                e.PickOverride = (npc, label) =>
                {
                    others.Add(label);
                    return null;
                };
                var opened = new List<string>();
                WorldElder.AttachElder(e, label => MockElder.Pick(s, 31, label), toasts.Add, opened.Add);

                e.Talk(elder);
                NpcDialog dialog = e.Dialog;
                CollectionAssert.AreEqual(new[] { "Nhiệm vụ hàng ngày", "Điểm năng động", "Đổi Kim", "Mã quà tặng" }, dialog.Options);
                dialog.SetFocus(1);
                dialog.SetFocus(2);
                var ring = dialog.Root.GetComponentInChildren<SelfWindow.SkillFocus>();
                Assert.AreEqual("Option 2", ring.transform.parent.name, "một dấu chọn, dời theo ô");
                Assert.AreEqual(72, ring.Box.width, "ô hai dòng tên: 110 − 34 − 4");
                Click(dialog, 2);
                Assert.IsTrue(dialog.Open, "menu con trong cùng hộp thoại");
                Assert.AreSame(dialog, e.Dialog);
                CollectionAssert.AreEqual(MockElder.ExchangeRows, dialog.Options);
                Click(dialog, 0);
                Assert.IsFalse(dialog.Open);
                Assert.IsNull(UiWait.Current, "Offline không chờ server");
                CollectionAssert.AreEqual(new[] { "Bạn vừa nhận được 50.000 Xu" }, toasts);
                Assert.AreEqual((50L, 50_000L), (s.Money.Kim, s.Money.Xu));

                e.Talk(elder);
                Click(dialog, 1);
                CollectionAssert.AreEqual(MockElder.ActivityRows, dialog.Options);
                Assert.AreEqual("Điểm năng động", dialog.Title);
                Click(dialog, 0);
                CollectionAssert.AreEqual(new[] { "OK" }, dialog.Options, "Cách tính điểm có nút OK");
                Click(dialog, 0);
                Assert.IsFalse(dialog.Open);
                CollectionAssert.AreEqual(new[] { "OK" }, others, "OK đi tiếp xuống hàm cũ");

                e.Talk(elder);
                Assert.IsFalse(dialog.CanGoBack, "bắt chuyện lại là menu gốc");
                Click(dialog, 3);
                Assert.IsFalse(dialog.Open);
                CollectionAssert.AreEqual(new[] { WorldElder.GiftTab }, opened, "Mã quà tặng mở tab Giftcode");
                CollectionAssert.AreEqual(new[] { "OK" }, others);
                Assert.AreEqual(1, toasts.Count);

                // Nhiệm vụ hàng ngày: menu con trong cùng hộp thoại, Nhận thì tab Phụ có nhiệm vụ.
                e.Talk(elder);
                Click(dialog, 0);
                Assert.IsTrue(dialog.Open);
                CollectionAssert.AreEqual(new[] { "Nhận nhiệm vụ" }, dialog.Options);
                Click(dialog, 0);
                Assert.IsFalse(dialog.Open);
                Assert.AreEqual("Nhận nhiệm vụ hàng ngày thành công.", toasts[1]);
                Assert.AreEqual((MockElder.DailyQuestName, MockElder.DailyQuestGoal), (s.Quest.SideTitle, s.Quest.SideGoal));
                e.Talk(elder);
                Click(dialog, 0);
                CollectionAssert.AreEqual(new[] { "Hủy nhiệm vụ hiện tại" }, dialog.Options);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Mock_daily_menu_accepts_cancels_and_counts_the_cancelled_turn()
        {
            var s = new HudState();
            ElderReply r = MockElder.Pick(s, 31, "Nhiệm vụ hàng ngày");
            Assert.AreEqual("Hôm nay con đã nhận 0/3 nhiệm vụ hàng ngày.", r.Text);
            CollectionAssert.AreEqual(new[] { "Nhận nhiệm vụ" }, r.Rows);
            Assert.AreEqual("Nhận nhiệm vụ hàng ngày thành công.", MockElder.Pick(s, 31, "Nhận nhiệm vụ").Toast);
            Assert.AreEqual(("Sử dụng vật phẩm", "Sử dụng 0/3 vật phẩm trong trận đấu"), (s.Quest.SideTitle, s.Quest.SideGoal));
            r = MockElder.Pick(s, 31, "Nhiệm vụ hàng ngày");
            Assert.AreEqual("Hôm nay con đã nhận 1/3 nhiệm vụ hàng ngày.", r.Text);
            CollectionAssert.AreEqual(new[] { "Hủy nhiệm vụ hiện tại" }, r.Rows);
            Assert.AreEqual("Con đang làm một nhiệm vụ hàng ngày rồi.", MockElder.Pick(s, 31, "Nhận nhiệm vụ").Toast);
            Assert.AreEqual("Hủy nhiệm vụ thành công", MockElder.Pick(s, 31, "Hủy nhiệm vụ hiện tại").Toast);
            Assert.AreEqual("", s.Quest.SideTitle);
            Assert.AreEqual("Hôm nay con đã nhận 1/3 nhiệm vụ hàng ngày.", MockElder.Pick(s, 31, "Nhiệm vụ hàng ngày").Text, "hủy vẫn tính lượt");
            MockElder.Pick(s, 31, "Nhận nhiệm vụ");
            MockElder.Pick(s, 31, "Hủy nhiệm vụ hiện tại");
            MockElder.Pick(s, 31, "Nhận nhiệm vụ");
            MockElder.Pick(s, 31, "Hủy nhiệm vụ hiện tại");
            Assert.AreEqual("Hôm nay con đã nhận đủ 3/3 nhiệm vụ hàng ngày.", MockElder.Pick(s, 31, "Nhận nhiệm vụ").Toast);
            Assert.AreEqual("", s.Quest.SideTitle);
        }

        /// <summary>Online: GiftCodeOpen (như s2c/1224) báo qua RemoteWelfare; DailyQuest giữ nhiệm vụ đang làm, cộng tiến độ, trả thì
        /// báo phần thưởng và bỏ nhiệm vụ.</summary>
        [Test]
        public void Remote_gift_code_open_and_daily_quest_news()
        {
            var router = new PacketRouter();
            var welfare = new RemoteWelfare(router, (op, b) => true);
            var world = new RemoteWorld(router, (op, b) => true);
            var daily = new RemoteDaily(router);
            daily.Completed += world.AnnounceCompleted;
            int opened = 0;
            welfare.GiftCodeOpened += () => opened++;
            var said = new List<string>();
            world.Announced += said.Add;
            var news = new List<int>();
            daily.Changed += n => news.Add(n.Kind);

            router.Dispatch(new Frame(Opcodes.S2C.GiftCodeOpen, GiftMessages.GiftCodeOpen()));
            Assert.AreEqual(1, opened);

            router.Dispatch(new Frame(Opcodes.S2C.DailyQuest, DailyMessages.Quest(new DailyNews
            {
                Kind = DailyNews.KindQuest, Id = 116, Name = "Sử dụng vật phẩm", Text = "Sử dụng %d vật phẩm trong trận đấu", Target = 3,
            })));
            var s = new HudState();
            WorldElder.ApplyDaily(s, daily.Quest);
            Assert.AreEqual(("Sử dụng vật phẩm", "Sử dụng 0/3 vật phẩm trong trận đấu"), (s.Quest.SideTitle, s.Quest.SideGoal));
            router.Dispatch(new Frame(Opcodes.S2C.DailyQuest, DailyMessages.Quest(new DailyNews { Kind = DailyNews.KindProgress, Progress = 2, Target = 3 })));
            WorldElder.ApplyDaily(s, daily.Quest);
            Assert.AreEqual("Sử dụng 2/3 vật phẩm trong trận đấu", s.Quest.SideGoal);
            router.Dispatch(new Frame(Opcodes.S2C.DailyQuest, DailyMessages.Quest(new DailyNews
            {
                Kind = DailyNews.KindDone, Name = "Sử dụng vật phẩm", Rewards = new[] { "727 kinh nghiệm", "590 xu" },
            })));
            Assert.IsNull(daily.Quest);
            WorldElder.ApplyDaily(s, daily.Quest);
            Assert.AreEqual(("", ""), (s.Quest.SideTitle, s.Quest.SideGoal));
            CollectionAssert.AreEqual(new[] { "Hoàn thành Sử dụng vật phẩm: 727 kinh nghiệm, 590 xu" }, said);
            CollectionAssert.AreEqual(new[] { DailyNews.KindQuest, DailyNews.KindProgress, DailyNews.KindDone }, news);
            router.Dispatch(new Frame(Opcodes.S2C.DailyQuest, DailyMessages.Quest(new DailyNews { Kind = DailyNews.KindProgress, Progress = 1, Target = 3 })));
            Assert.IsNull(daily.Quest, "tiến độ khi không giữ nhiệm vụ: bỏ qua");
        }

        /// <summary>Online: GiftCodeOpen đóng hộp thoại NPC và hộp chờ, mở cửa sổ Phúc lợi ở tab Giftcode trên một HUD thật.</summary>
        [Test]
        public void Gift_code_open_shows_the_giftcode_tab()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            try
            {
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var go = new GameObject("Viewport", typeof(RectTransform));
                go.transform.SetParent(canvas.transform, false);
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, MapPacket.Read(offline.bytes), null, null, null);
                MapEntityLayer e = view.Entities;
                e.ChooseOverride = (npc, row) => true; // như Online: đã gửi NpcChoose thì hiện hộp chờ
                e.ShowSay(WorldElder.ElderNpc, "Hương Lão Trần Bá", "Chào mừng con đến với Thanh Khê", new[] { new NpcRow(0, "Mã quà tặng") });
                NpcDialog dialog = e.Dialog;
                Click(dialog, 0);
                Assert.IsNotNull(UiWait.Current, "chờ server");

                WorldElder.OpenGiftTab(e, hud.Open);
                Assert.IsNull(UiWait.Current, "GiftCodeOpen tắt hộp chờ");
                Assert.IsFalse(dialog.Open);
                Assert.IsTrue(hud.WindowOpen);
                Transform page = FindDeep(root.transform, "Page");
                Assert.IsNotNull(page, "cửa sổ Phúc lợi");
                Transform prompt = FindDeep(page, "Prompt");
                Assert.IsNotNull(prompt, "tab Giftcode: dòng Nhập mã quà tặng");
                Assert.AreEqual("Nhập mã quà tặng của bạn:", prompt.GetComponent<UnityEngine.UI.Text>().text);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                UiWait.Hide();
                Object.DestroyImmediate(canvas);
            }
        }

        static Transform FindDeep(Transform t, string name)
        {
            foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
                if (c.name == name) return c;
            return null;
        }

        static void Click(NpcDialog dialog, int i)
        {
            foreach (Transform t in dialog.Root.GetComponentsInChildren<Transform>(true))
                if (t.name == "Option " + i && t.gameObject.activeInHierarchy)
                {
                    t.GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                    return;
                }
            Assert.Fail("không thấy Option " + i);
        }
    }
}
