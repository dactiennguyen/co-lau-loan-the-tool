using System.Collections.Generic;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests.EditMode
{
    public class ChallengeRangeTests
    {
        const string Far = "Hãy lại gần Kẻ Gây Rối để thách đấu";

        static (UiKit.ToastJoin, int) Join(string text, params (string text, bool closing, float sinceChange)[] live) =>
            UiKit.JoinToast(live, text);

        [Test]
        public void Toast_join_matches_sqy_c()
        {
            Assert.AreEqual((UiKit.ToastJoin.New, -1), Join(Far));
            Assert.AreEqual((UiKit.ToastJoin.Skip, -1), Join("   "), "chỉ khoảng trắng: bỏ");
            Assert.AreEqual((UiKit.ToastJoin.Repeat, 0), Join(Far, (Far, false, 1f)), "cùng lời: đếm thêm, không thêm toast");
            Assert.AreEqual((UiKit.ToastJoin.Append, 0), Join(Far, (Far, false, 0f)), "cùng lời trong 0,05 s: nối trước (sqz.a xét trước equals)");
            Assert.AreEqual((UiKit.ToastJoin.Append, 0), Join(Far, (Far, false, 0.03f)));
            Assert.AreEqual((UiKit.ToastJoin.Append, 1), Join(Far, (Far, false, 1f), ("Khác", false, 0f)), "toast mới nhất vừa hiện: nối vào nó, không đếm con cũ cùng lời");
            Assert.AreEqual((UiKit.ToastJoin.Repeat, 0), Join(Far, (Far, false, 1f), ("1\n2\n3\n4\n5\n6", false, 0f)), "mới nhất đã đủ 6 dòng: đếm con cũ cùng lời");
            Assert.AreEqual((UiKit.ToastJoin.Repeat, 0), Join(Far, (Far, false, 0f), ("Khác", false, 1f)), "chỉ nối vào con mới nhất");
            Assert.AreEqual((UiKit.ToastJoin.Repeat, 0), Join(Far, (Far, false, 1f), ("Khác", false, 1f)), "cùng lời với toast cũ hơn");
            Assert.AreEqual((UiKit.ToastJoin.New, -1), Join(Far, (Far, true, 1f)), "toast cùng lời đang tắt: toast mới");
            Assert.AreEqual((UiKit.ToastJoin.New, -1), Join(" " + Far, (Far, false, 1f)), "so nguyên chuỗi, không cắt khoảng trắng");
            Assert.AreEqual((UiKit.ToastJoin.Append, 0), Join(Far, ("Khác", false, 0f)), "lời khác trong 0,05 s: nối");
            Assert.AreEqual((UiKit.ToastJoin.Append, 0), Join(Far, ("Khác", false, 0.0499f)));
            Assert.AreEqual((UiKit.ToastJoin.New, -1), Join(Far, ("Khác", false, 0.05f)));
            Assert.AreEqual((UiKit.ToastJoin.New, -1), Join("C", ("A", false, 0f), ("B", false, 1f)), "chỉ xét toast mới nhất");
            Assert.AreEqual((UiKit.ToastJoin.Append, 1), Join("C", ("A", false, 1f), ("B", false, 0f)));
            Assert.AreEqual((UiKit.ToastJoin.Append, 0), Join("B", ("1\n2\n3\n4\n5", false, 0f)), "5 + 1 dòng ≤ 6");
            Assert.AreEqual((UiKit.ToastJoin.New, -1), Join("B\nC\nD", ("1\n2\n3\n4", false, 0f)), "4 + 3 dòng > 6");
            Assert.AreEqual((UiKit.ToastJoin.Append, 0), Join("1\n2\n3\n4\n5", ("1", false, 0f)));
        }

        [Test]
        public void Three_identical_notices_make_one_toast()
        {
            var go = new GameObject("Root", typeof(RectTransform));
            try
            {
                UiToast first = UiKit.Toast(go.transform, Far);
                UiToast second = UiKit.Toast(go.transform, Far);
                UiToast third = UiKit.Toast(go.transform, Far);
                Assert.AreSame(first, second);
                Assert.AreSame(first, third);
                Assert.AreEqual(1, go.GetComponentsInChildren<UiToast>().Length);
                Assert.AreEqual((1, Far + "\n" + Far + "\n" + Far), (first.Count, first.Text), "cùng khung: nối thành ba dòng như sqy.c");
                Assert.IsNull(UiKit.Toast(go.transform, " "));
                Assert.AreEqual(1, go.GetComponentsInChildren<UiToast>().Length);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void A_notice_repeated_later_counts_on_the_same_toast()
        {
            var go = new GameObject("Root", typeof(RectTransform));
            try
            {
                UiToast first = UiKit.Toast(go.transform, Far);
                first.Advance(1f);
                UiToast again = UiKit.Toast(go.transform, Far);
                Assert.AreSame(first, again);
                Assert.AreEqual((2, Far), (again.Count, again.Text));
                Assert.AreEqual(ToastSpec.Fade, again.Age, 1e-5, "đếm lại giờ: min(tuổi, mờ vào)");
                again.Advance(1f);
                UiKit.Toast(go.transform, "Khác");
                Assert.AreEqual(2, go.GetComponentsInChildren<UiToast>().Length, "lời khác sau 0,05 s: toast mới");
                UiToast third = UiKit.Toast(go.transform, Far);
                Assert.AreEqual(2, go.GetComponentsInChildren<UiToast>().Length);
                Assert.AreEqual("Khác\n" + Far, third.Text, "toast mới nhất vừa hiện: nối vào đó, con cũ cùng lời không đếm");
                Assert.AreEqual(2, first.Count);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Explicit_seconds_survive_an_append()
        {
            var go = new GameObject("Root", typeof(RectTransform));
            try
            {
                UiToast a = UiKit.Toast(go.transform, "A", 9f);
                UiKit.Toast(go.transform, "B");
                Assert.AreEqual(("A\nB", 9f), (a.Text, a.seconds));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Different_notices_in_one_burst_share_a_toast()
        {
            var go = new GameObject("Root", typeof(RectTransform));
            try
            {
                UiToast a = UiKit.Toast(go.transform, "Nhận được 30.000 Xu khóa");
                float h = a.H;
                UiToast b = UiKit.Toast(go.transform, Far);
                Assert.AreSame(a, b);
                Assert.AreEqual("Nhận được 30.000 Xu khóa\n" + Far, a.Text);
                Assert.AreEqual(UiKit.Duration(a.Text), a.seconds, 1e-4);
                Assert.Greater(a.H, h, "hai dòng cao hơn");
                Assert.AreEqual(1, go.GetComponentsInChildren<UiToast>().Length);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void A_refused_challenge_does_not_rearm_the_same_swing()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            var go = new GameObject("Viewport", typeof(RectTransform));
            try
            {
                var rt = (RectTransform)go.transform;
                rt.sizeDelta = new Vector2(1068, 500) * HudStageSpec.Scale;
                var view = new MapView(rt, map, null, null);
                Assume.That(view.Body != null && view.Entities != null && view.Entities.Mobs.Count > 0);
                PlatformBody b = view.Body;
                view.Teleport(new Vector2(90, 672) * MapSpec.ClientPerServer);
                int guard = 0;
                while ((guard < 10 || b.State != MoveState.Stand) && guard++ < 200) b.Step(0, false);
                Assert.AreEqual(MoveState.Stand, b.State, "đứng trên nền hàng 21 của M1");
                b.FacingRight = true;
                MobWalker w = view.Entities.Mobs[0].Walker;
                void PlaceMob()
                {
                    (float left, float top, float width, float height) box = MapAttack.Box(b.X, b.Y, b.FacingRight);
                    w.Speed = 0;
                    w.Dir = MobSpec.Walker.DirRight;
                    w.X = (int)box.left - w.HitShift + 2;
                    w.Y = (int)(box.top + box.height) - w.Height;
                }
                PlaceMob();
                var fights = new List<int>();
                view.FightStarted += i => fights.Add(i);
                Assert.IsTrue(view.Attack());
                b.Step(0, false);
                Assert.AreEqual(new[] { 0 }, fights.ToArray(), "tick sau: trúng, thách đấu");
                view.EndFight();
                PlaceMob();
                int ticks = 0;
                while (b.State == MoveState.Attack && ticks++ < 20) b.Step(0, false);
                Assert.Greater(ticks, 1, "server từ chối giữa nhát chém");
                Assert.AreEqual(new[] { 0 }, fights.ToArray(), "cùng nhát chém: không thách đấu lại (trước đây 3 lần mỗi nhát trên PC)");
                Assert.AreEqual(-1, view.Fighting);
                guard = 0;
                while (b.State != MoveState.Stand && guard++ < 400) b.Step(0, false);
                Assert.IsTrue(view.Attack(), "trạng thái " + b.State);
                PlaceMob();
                b.Step(0, false);
                Assert.AreEqual(new[] { 0, 0 }, fights.ToArray(), "nhát chém mới: thách đấu lại");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
