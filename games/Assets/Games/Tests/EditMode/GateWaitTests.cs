using Games.Core.Map;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Qua cổng ở chế độ Online (docs/app/events/06-map-mobs.md#chờ-qua-cổng): gửi một lần (<c>sqir.q</c>), hộp chờ
    /// <c>sqjk(sqjp.a(10))</c>, tắt khi có bản đồ (<c>sqlf.a</c> → <c>com.f.sqa.x</c>), khi bị từ chối (<c>s2c/1256</c> →
    /// <c>sqlf.q</c> → <c>sqir.A</c> → <c>z()</c>, rồi <c>sqjk.a()</c>) và hết 10 s (<c>sqjk.g</c> → <c>sqiz.run</c> → <c>z()</c>).
    /// </summary>
    public class GateWaitTests
    {
        GameObject _root;
        GateWait _gate;
        bool _onGate;
        int _sends, _restores;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("root", typeof(RectTransform));
            _onGate = true;
            _sends = _restores = 0;
            _gate = new GateWait { OnGate = () => _onGate, Restored = () => _restores++ };
        }

        [TearDown]
        public void TearDown()
        {
            UiTimedWait.Hide();
            Object.DestroyImmediate(_root);
        }

        bool Send()
        {
            _sends++;
            return true;
        }

        [Test]
        public void Gate_sends_once_and_shows_the_timed_wait_box()
        {
            Assert.IsTrue(_gate.Enter(_root.transform, Send));
            Assert.AreEqual(1, _sends);
            Assert.IsTrue(_gate.Sent, "q = 1 sau khi mở hộp (0xf789e4)");
            Assert.IsTrue(_gate.Waiting, "M(): aa = 1 (0xf7d050)");
            Assert.IsNotNull(_gate.Box);
            Assert.AreSame(_gate.Box, UiTimedWait.Current, "hộp sqjk(sqjp): một hộp một lúc");
            Assert.AreEqual(TimedWaitSpec.Text, _gate.Box.Label.text, "Vui lòng chờ...");
            Assert.AreEqual(10f, TimedWaitSpec.Seconds, "sqjp.a(10) (0xf7d5b4)");

            Assert.IsFalse(_gate.Enter(_root.transform, Send), "q = 1: phím cổng không gửi nữa (giả lập gate_q2)");
            Assert.AreEqual(1, _sends);

            _gate.Left();
            Assert.IsFalse(_gate.Sent, "rời hộp cổng: e_ bỏ N rồi ghi q = 0 (0xf46a38, 0xf46be0)");
            Assert.IsTrue(_gate.Waiting, "aa không đổi khi rời cổng");
            Assert.IsTrue(_gate.Enter(_root.transform, Send), "aa không chặn đường phím (giả lập gate_q2): quay lại cổng thì gửi lại");
            Assert.AreEqual(2, _sends);
        }

        [Test]
        public void Nothing_happens_when_the_packet_cannot_be_sent()
        {
            Assert.IsFalse(_gate.Enter(_root.transform, () => false));
            Assert.IsFalse(_gate.Sent);
            Assert.IsFalse(_gate.Waiting);
            Assert.IsNull(UiTimedWait.Current);
        }

        [Test]
        public void New_map_closes_the_box_without_restoring()
        {
            _gate.Enter(_root.transform, Send);
            _gate.Arrived();
            Assert.IsNull(UiTimedWait.Current, "sqlf.a 0x114efb0 → com.f.sqa.w → sqm.run → x() → sqjk.a()");
            Assert.AreEqual(0, _restores, "cảnh mới thay cảnh cũ, không gọi z()");
            Assert.IsFalse(_gate.Sent);
            Assert.IsFalse(_gate.Waiting, "sqir mới: aa = q = 0");
        }

        [Test]
        public void Refusal_notice_restores_then_closes_the_box()
        {
            _gate.Enter(_root.transform, Send);
            _onGate = false;
            _gate.Noticed();
            Assert.AreEqual(1, _restores, "sqv.run 0x249d60c → sqlf.q → sqir.A: aa thì z()");
            Assert.IsNull(UiTimedWait.Current, "com.f.sqa.i(String) 0x251c760: sqjk.a()");
            Assert.IsFalse(_gate.Waiting, "z(): aa = 0");
            Assert.IsFalse(_gate.Sent, "z(): q = (N ≠ null), đã rời cổng");

            _gate.Noticed();
            Assert.AreEqual(1, _restores, "aa = 0: sqir.A không gọi z()");
        }

        [Test]
        public void Timeout_after_10_s_restores_once_and_keeps_q_while_on_the_gate()
        {
            _gate.Enter(_root.transform, Send);
            UiTimedWait box = _gate.Box;
            box.Tick(9.9f);
            Assert.AreEqual(0, _restores);
            Assert.IsNotNull(UiTimedWait.Current);
            box.Tick(0.1f);
            Assert.AreEqual(1, _restores, "sqjk.act h ≥ 10 → g(): ẩn hộp rồi sqiz.run 0xec9c10 → z()");
            Assert.IsNull(UiTimedWait.Current);
            Assert.IsFalse(_gate.Waiting);
            Assert.IsTrue(_gate.Sent, "còn đứng ở cổng: z() ghi q = 1, phải bước ra rồi vào lại");
            Assert.IsFalse(_gate.Enter(_root.transform, Send));
            _gate.Left();
            Assert.IsTrue(_gate.Enter(_root.transform, Send));
        }

        [Test]
        public void Vao_button_sends_again_after_a_refusal_or_timeout_while_still_on_the_gate()
        {
            _gate.Enter(_root.transform, Send);
            _gate.Noticed();
            Assert.IsTrue(_gate.Sent, "bị từ chối mà còn ở cổng: z() ghi q = 1");
            Assert.IsFalse(_gate.Enter(_root.transform, Send), "phím vẫn bị q chặn");
            Assert.IsTrue(_gate.Press(_root.transform, Send), "lệnh 101 (sqir.d nhánh 0xf5f708) không xét q");
            Assert.AreEqual(2, _sends);
            Assert.IsTrue(_gate.Waiting, "M(): aa = 1");
            Assert.IsNotNull(_gate.Box);
            Assert.IsTrue(_gate.Sent, "101 không đổi q");

            Assert.IsFalse(_gate.Press(_root.transform, Send), "hộp chờ mở: sqir.g() không ra lệnh 101");
            Assert.AreEqual(2, _sends);

            _gate.Box.Tick(TimedWaitSpec.Seconds);
            Assert.IsFalse(_gate.Waiting);
            Assert.IsTrue(_gate.Press(_root.transform, Send), "hết giờ rồi bấm lại cũng gửi");
            Assert.AreEqual(3, _sends);
        }

        [Test]
        public void Vao_button_keeps_q_as_it_was()
        {
            Assert.IsTrue(_gate.Press(_root.transform, Send));
            Assert.IsFalse(_gate.Sent, "giả lập q = 0 → sau 101 vẫn 0");
            Assert.IsTrue(_gate.Waiting);
            Assert.IsFalse(_gate.Press(_root.transform, () => false), "đang chờ thì nút ẩn");
            Assert.AreEqual(1, _sends);
        }

        [Test]
        public void Vao_button_does_nothing_when_the_packet_cannot_be_sent()
        {
            Assert.IsFalse(_gate.Press(_root.transform, () => false));
            Assert.IsFalse(_gate.Waiting);
            Assert.IsNull(UiTimedWait.Current);
        }

        [Test]
        public void A_second_timed_wait_replaces_the_gate_box_without_its_timeout_like_sqjn()
        {
            _gate.Enter(_root.transform, Send);
            int other = 0;
            UiTimedWait next = UiTimedWait.Show(_root.transform, null, () => other++);
            Assert.IsNull(_gate.Box, "sqjn.run 0x2dab084: sqjk.a.hide(Action), không chạy Runnable (chỉ g() 0x2db381c chạy)");
            Assert.AreEqual(0, _restores, "sqiz.run không chạy");
            Assert.IsTrue(_gate.Waiting, "aa vẫn 1 như sqir");
            Assert.IsTrue(_gate.Sent, "q vẫn 1 như sqir");
            next.Tick(TimedWaitSpec.Seconds);
            Assert.AreEqual(1, other);
            Assert.AreEqual(0, _restores, "hết giờ của hộp thay thế không gọi z() của cổng");
            Assert.IsTrue(_gate.Waiting);

            UiTimedWait third = UiTimedWait.Show(_root.transform, null, null);
            _onGate = false;
            _gate.Noticed();
            Assert.AreEqual(1, _restores, "s2c/1256 → sqir.A: aa thì z()");
            Assert.IsNull(UiTimedWait.Current, "rồi sqjk.a() → sqjo.run: ẩn hộp đang hiện e() = sqjk.m, cả hộp thay thế");
            Assert.IsFalse(_gate.Waiting);
            Assert.IsFalse(_gate.Sent);
            Assert.IsTrue(_gate.Enter(_root.transform, Send), "không kẹt: gửi lại được");
            Assert.IsTrue(third == null);
        }

        [Test]
        public void New_map_after_a_replaced_box_clears_the_gate()
        {
            _gate.Enter(_root.transform, Send);
            UiTimedWait.Show(_root.transform, null, null);
            _gate.Arrived();
            Assert.IsNull(UiTimedWait.Current, "com.f.sqa.x → sqjk.a(): ẩn hộp đang hiện");
            Assert.IsFalse(_gate.Waiting);
            Assert.IsFalse(_gate.Sent);
        }

        [Test]
        public void Restore_clears_the_key_flags_and_stands_like_z()
        {
            const int rows = 8, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            var layout = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            var body = new PlatformBody(layout, 100, 6 * 48);
            body.KeyDown(AttackSpec.Key.Right);
            body.Step();
            body.Step();
            Assume.That(body.State, Is.EqualTo(MoveState.Run));
            body.DropKeyFlags();
            body.Stand();
            Assert.IsFalse(body.KeyFlag(AttackSpec.Key.Right), "sqcf.b(): xoá cờ phím");
            Assert.AreEqual(MoveState.Stand, body.State, "sqlp.f(0)");
            float x = body.X;
            body.Step();
            Assert.AreEqual((MoveState.Stand, x), (body.State, body.X), "không còn phím: đứng yên");
        }
    }
}
