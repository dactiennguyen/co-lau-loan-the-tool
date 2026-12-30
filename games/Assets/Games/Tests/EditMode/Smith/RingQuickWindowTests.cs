using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;
using Games.UI;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Games.Tests
{
    /// <summary>
    /// Cửa sổ Ghép nhanh nối với cửa sổ Pháp sư (<see cref="RingQuickWindow"/>, game-server/docs/rules/smith.md#ghép-nhanh-nhẫn-luyện-ngục-client):
    /// tỉ lệ lấy từ báo giá thật của server, lần cuối còn chờ lúc Đóng không thành "tự ghép" ở cửa sổ bên dưới, bấm Dừng lần hai
    /// không làm tóm tắt đếm thiếu.
    /// </summary>
    public class RingQuickWindowTests
    {
        GameObject _canvas;
        WorldHud _hud;
        FakeSmith _smith;

        sealed class FakeSmith : ISmithService
        {
            public IReadOnlyDictionary<int, int> CharmLimits => null;
            public int Sent;
            public bool Send(SmithRequest request)
            {
                Sent++;
                return true;
            }

            public event Action<SmithQuote> Quoted;
            public event Action<SmithResult> Finished;
            public event Action<SmithPreview> Previewed;
            public event Action<string> Refused;
            public bool RefusalShown => true;
            public int RefusedOpcode { get; set; } = -1;
            public int Pending => 0;
            public void Tick(float dt) { }
            public bool CanAutoStones => false;
            public bool TakesWorn => false;
            public bool TakesWornGear => false;
            public bool AutoStones(int item, bool careful) => false;
            public event Action<SmithAutoPick> AutoPicked { add { } remove { } }
            public void Quote(int rate) => Quoted?.Invoke(new SmithQuote { Job = SmithJob.RingMerge, Rate = rate });
            public void Result(SmithResult r) => Finished?.Invoke(r);
            public void Refuse(string text) => Refused?.Invoke(text);
            public void Preview() => Previewed?.Invoke(new SmithPreview());
        }

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 10 }, null);
            _hud.State.Items.Bag.Clear();
            _smith = new FakeSmith();
            _hud._windows.Smith(SmithMode.RingMerge, _smith);
            _smith.Sent = 0;
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        void Rings(int tier, int count)
        {
            for (int i = 0; i < count; i++)
                _hud.State.Items.Bag.Add(new ItemStack { ItemId = RingBatch.ItemOf(tier), Quantity = 1, Uid = "r" + tier + "-" + i });
        }

        RingQuickWindow Quick => _hud._windows.RingQuickWindow;

        SmithBench Bench => (SmithBench)typeof(SmithWindow).GetField("_smith", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            .GetValue(typeof(HudWindows).GetField("_smith", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(_hud._windows));

        [Test]
        public void Rate_ignores_a_zero_quote_and_takes_the_server_rate()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            Rings(1, 2);
            _hud._windows.RingQuick(_smith);
            Assert.AreEqual(1, _smith.Sent, "mở có cặp: hỏi giá một cặp");
            _smith.Quote(0); // báo giá cũ (lấy nhẫn khỏi ô trước khi mở) hay lời từ chối
            Assert.AreEqual(SmithSpec.RingQuick.DefaultRate, Quick.Rate);
            _smith.Quote(70);
            Assert.AreEqual(70, Quick.Rate, "báo giá thật tới sau vẫn được nhận");
            _smith.Quote(40);
            Assert.AreEqual(70, Quick.Rate, "đã có tỉ lệ: không lấy báo giá khác");
        }

        [Test]
        public void Rate_is_asked_when_a_pair_turns_up_after_opening()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _hud._windows.RingQuick(_smith);
            Assert.AreEqual(0, _smith.Sent, "không có cặp: chưa hỏi được");
            Rings(1, 2);
            _hud.ServerUpdated();
            Assert.AreEqual(1, _smith.Sent, "túi có cặp: hỏi giá");
            _smith.Quote(70);
            Assert.AreEqual(70, Quick.Rate);
            _hud.ServerUpdated();
            Assert.AreEqual(1, _smith.Sent, "đã có tỉ lệ: không hỏi lại");
        }

        [Test]
        public void Closing_while_a_step_is_pending_does_not_feed_the_ring_to_the_smith_window()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            Rings(1, 2);
            _hud._windows.RingQuick(_smith);
            _smith.Quote(70);
            Quick.StartRun();
            Assert.IsNotNull(Quick.Batch?.Pending, "lần đầu đã gửi, chờ server");
            Quick.PressClose();
            Assert.IsFalse(_hud._windows.RingQuickOpen);
            var r = new SmithResult { Job = SmithJob.RingMerge, Success = true };
            r.Items.Add(new ItemRow { Slot = 0, ItemId = (uint)RingBatch.ItemOf(2), Quantity = 1 });
            _smith.Result(r);
            Assert.AreEqual(0, Bench.Grid.Count, "kết quả của Ghép nhanh không vào ô Ghép Nhẫn như tự ghép");
            Assert.IsFalse(Quick.TakeOrphan(), "chỉ bỏ qua một kết quả");

            _smith.Result(r);
            Assert.AreEqual(1, Bench.Grid.Count, "kết quả sau đó là của cửa sổ Pháp sư");
        }

        void CloseWithPendingStep()
        {
            Rings(1, 2);
            _hud._windows.RingQuick(_smith);
            _smith.Quote(70);
            Quick.StartRun();
            Assert.IsNotNull(Quick.Batch?.Pending, "lần đầu đã gửi, chờ server");
            Quick.PressClose();
        }

        [Test]
        public void The_left_over_quick_step_never_eats_a_gem_answer()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            CloseWithPendingStep();
            _smith.Result(new SmithResult { Job = SmithJob.Inlay, Success = true });
            _smith.RefusedOpcode = Opcodes.C2S.SmithGem;
            _smith.Refuse("x");
            Assert.IsTrue(Quick.TakeOrphan(), "kết quả và lời từ chối của việc bảo thạch không lấy cờ của Ghép nhanh");
        }

        [Test]
        public void Closing_the_smith_window_or_losing_the_connection_forgets_the_quick_step()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            CloseWithPendingStep();
            _hud._windows.Close();
            _hud._windows.Smith(SmithMode.RingMerge, _smith);
            Assert.IsFalse(Quick.TakeOrphan(), "đóng Pháp sư: kết quả tới lúc không ai nghe, cờ không sống sang lần mở sau");

            _hud.State.Items.Bag.Clear();
            CloseWithPendingStep();
            _smith.RefusedOpcode = 0;
            _smith.Refuse("mất kết nối");
            Assert.IsFalse(Quick.TakeOrphan(), "mất kết nối: không còn yêu cầu nào chờ");
        }

        [Test]
        public void No_reply_after_a_lost_connection_ends_the_run_instead_of_hanging()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            Rings(1, 4);
            _hud._windows.RingQuick(_smith);
            _smith.Quote(70);
            Quick.StartRun();
            RingBatch b = Quick.Batch;
            Assert.IsNotNull(b?.Pending, "lần đầu đã gửi, chờ server");
            Quick.Advance(SmithSpec.RingQuick.ReplyTimeoutSeconds - 1);
            Assert.AreSame(b, Quick.Batch, "chưa quá hạn: còn chờ");
            Quick.Advance(1);
            Assert.IsNull(Quick.Batch, "quá hạn: hết đợt");
            Assert.AreEqual(RingStopReason.Refused, b.Reason);
            Assert.IsTrue(Quick.GoEnabled, "nút Ghép bấm lại được");

            var r = new SmithResult { Job = SmithJob.RingMerge, Success = true };
            r.Items.Add(new ItemRow { Slot = 0, ItemId = (uint)RingBatch.ItemOf(2), Quantity = 1 });
            _smith.Result(r);
            Assert.AreEqual(0, Bench.Grid.Count, "kết quả tới muộn của đợt không vào ô Ghép Nhẫn");
        }

        [Test]
        public void Second_stop_keeps_the_pending_step_in_the_summary()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            Rings(1, 4);
            _hud._windows.RingQuick(_smith);
            _smith.Quote(70);
            Quick.StartRun();
            Assert.IsTrue(Quick.GoEnabled, "đang chạy: nút Dừng bấm được");
            Quick.PressGo();
            Assert.IsTrue(Quick.Batch.Stopped);
            Assert.IsFalse(Quick.GoEnabled, "đã bấm Dừng: khoá nút tới khi lần cuối xong");
            Quick.PressGo();
            Assert.IsNotNull(Quick.Batch?.Pending, "bấm lần hai không bỏ lần đang chờ");

            RingBatch b = Quick.Batch;
            _smith.Result(new SmithResult { Job = SmithJob.RingMerge, Success = true });
            Assert.AreEqual(1, b.Steps, "lần cuối vẫn được đếm");
            // gói túi của server: hai nhẫn tầng 1 thành một nhẫn tầng 2
            _hud.State.Items.Bag.RemoveRange(0, 2);
            Rings(2, 1);
            _hud.ServerUpdated();
            Assert.IsNull(Quick.Batch, "xong lần cuối: hết đợt");
            Assert.AreEqual(1, b.Successes);
        }
    }
}
