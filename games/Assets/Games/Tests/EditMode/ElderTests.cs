using System.Collections.Generic;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Hương Lão Trần Bá ở chế độ Offline (<see cref="MockElder"/>, <see cref="WorldScreen.AttachElder"/>): Đổi lượng và Điểm năng
    /// động là menu con trong hộp thoại NPC như <c>s2c/57</c> của game gốc (docs/app/events/14-npc.md#hương-lão), không còn
    /// "chưa mở". Online server làm (game-server/docs/rules/activity.md, NetElderTests).
    /// </summary>
    public class ElderTests
    {
        [SetUp]
        public void Fresh()
        {
            MockElder.Points = 0;
            MockElder.Exchanged = false;
            UiWait.Hide();
        }

        [Test]
        public void Mock_exchanges_luong_and_reads_the_activity_points()
        {
            var s = new HudState { Luong = 120, Xu = 0, XuLock = 10_000 };
            ElderReply r = MockElder.Pick(s, 79, "Đổi lượng");
            Assert.AreEqual("Con muốn đổi gì.", r.Text);
            CollectionAssert.AreEqual(new[] { "50 lượng nhận 50.000 Xu", "50 lượng nhận 55.000 Xu khóa" }, r.Rows);
            Assert.AreEqual("Bạn vừa nhận được 50.000 Xu", MockElder.Pick(s, 79, "50 lượng nhận 50.000 Xu").Toast);
            Assert.AreEqual("Bạn vừa nhận được 55.000 Xu khóa", MockElder.Pick(s, 79, "50 lượng nhận 55.000 Xu khóa").Toast);
            Assert.AreEqual("Không đủ Lượng để thực hiện", MockElder.Pick(s, 79, "50 lượng nhận 50.000 Xu").Toast);
            Assert.AreEqual((20L, 50_000L, 65_000L), (s.Luong, s.Xu, s.XuLock));

            r = MockElder.Pick(s, 79, "Điểm năng động");
            Assert.AreEqual("Điểm năng động tuần này: 0/100\nHạn mức đổi (cấp 79): 7.000 Xu, cần 7.700 Xu khóa\n" +
                "Tuần này còn 500/500 suất. Hết tuần lúc 00:00 thứ Hai.", r.Text);
            CollectionAssert.AreEqual(new[] { "Đổi Xu", "Cách tính điểm", "Đóng" }, r.Rows);
            Assert.AreEqual("Chưa đủ 100 điểm năng động (đang có 0).", MockElder.Pick(s, 79, "Đổi Xu").Toast);
            r = MockElder.Pick(s, 79, "Cách tính điểm");
            CollectionAssert.AreEqual(new[] { "OK" }, r.Rows);
            Assert.AreEqual(MockElder.Help, r.Text.Replace('\n', ' '));
            foreach (string line in r.Text.Split('\n')) Assert.LessOrEqual(line.Length, MockElder.LineMax, line);
            r = MockElder.Pick(s, 79, "Đóng");
            Assert.IsNull(r.Rows);
            Assert.IsNull(r.Toast);

            MockElder.Points = 100;
            Assert.AreEqual("Bạn vừa nhận được 7.000 Xu", MockElder.Pick(s, 79, "Đổi Xu").Toast);
            Assert.AreEqual((57_000L, 57_300L), (s.Xu, s.XuLock));
            Assert.AreEqual("Tuần này con đã đổi rồi.", MockElder.Pick(s, 79, "Đổi Xu").Toast);

            Assert.IsNull(MockElder.Pick(s, 79, "Mã quà tặng"), "Mã quà tặng, Nhiệm vụ hàng ngày giữ như cũ");
            Assert.IsNull(MockElder.Pick(s, 79, "Nhiệm vụ hàng ngày"));
            Assert.AreEqual((3000L, 3300L), MockElder.Limit(31));
            Assert.AreEqual((10_000L, 11_000L), MockElder.Limit(105));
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
                    if (n.Place.id == WorldScreen.ElderNpc) elder = n;
                Assume.That(elder != null && elder.Look != null, "M1 Offline có Hương Lão");

                var s = new HudState { Luong = 100, Xu = 0 };
                var toasts = new List<string>();
                var others = new List<string>();
                e.PickOverride = (npc, label) =>
                {
                    others.Add(label);
                    return null;
                };
                WorldScreen.AttachElder(e, label => MockElder.Pick(s, 31, label), toasts.Add);

                e.Talk(elder);
                NpcDialog dialog = e.Dialog;
                CollectionAssert.AreEqual(new[] { "Mã quà tặng", "Đổi lượng", "Nhiệm vụ hàng ngày", "Điểm năng động" }, dialog.Options);
                Click(dialog, 1);
                Assert.IsTrue(dialog.Open, "menu con trong cùng hộp thoại");
                Assert.AreSame(dialog, e.Dialog);
                CollectionAssert.AreEqual(MockElder.ExchangeRows, dialog.Options);
                Click(dialog, 0);
                Assert.IsFalse(dialog.Open);
                Assert.IsNull(UiWait.Current, "Offline không chờ server");
                CollectionAssert.AreEqual(new[] { "Bạn vừa nhận được 50.000 Xu" }, toasts);
                Assert.AreEqual((50L, 50_000L), (s.Luong, s.Xu));

                e.Talk(elder);
                Click(dialog, 3);
                CollectionAssert.AreEqual(MockElder.ActivityRows, dialog.Options);
                Click(dialog, 1);
                CollectionAssert.AreEqual(new[] { "OK" }, dialog.Options, "Cách tính điểm có nút OK");
                Click(dialog, 0);
                Assert.IsFalse(dialog.Open);
                CollectionAssert.AreEqual(new[] { "OK" }, others, "OK đi tiếp xuống hàm cũ");

                e.Talk(elder);
                Click(dialog, 0);
                Assert.IsFalse(dialog.Open);
                CollectionAssert.AreEqual(new[] { "OK", "Mã quà tặng" }, others, "Mã quà tặng giữ như cũ");
                Assert.AreEqual(1, toasts.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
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
