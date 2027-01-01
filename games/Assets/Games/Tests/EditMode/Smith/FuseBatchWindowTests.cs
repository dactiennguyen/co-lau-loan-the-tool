using System;
using System.Collections.Generic;
using System.Reflection;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Games.Tests
{
    /// <summary>
    /// Ghép nhiều ở cửa sổ Luyện đá khi server trả lời tức thì: không được gửi quá mức gói mỗi giây của server
    /// (game-server/docs/rules/limits.md#tần-suất-gói), vượt là bị đóng kết nối.
    /// </summary>
    public class FuseBatchWindowTests
    {
        const int Stone1 = ItemSpec.StoneFirst, FramesPerSecond = 120, ServerPacketsPerSecond = 30;

        GameObject _canvas;
        WorldHud _hud;
        FakeSmith _service;

        /// <summary>
        /// Pháp sư giả: mặc định luyện đá và trả kết quả ngay trong lúc gửi (như Offline); <see cref="Online"/> thì giữ lại để test tự cho
        /// kết quả (<see cref="Reply"/>) rồi túi (<see cref="Fuse"/>) tới sau, đúng thứ tự của server.
        /// </summary>
        sealed class FakeSmith : ISmithService
        {
            public List<ItemStack> Bag;
            public int Sent;
            public bool Online;
            SmithRequest _pending;
            public IReadOnlyDictionary<int, int> CharmLimits => null;

            public bool Send(SmithRequest q)
            {
                if (!q.Start) return true;
                Sent++;
                _pending = q;
                if (Online) return true;
                Fuse();
                Reply();
                return true;
            }

            public void Reply() => Finished?.Invoke(new SmithResult { Job = SmithJob.Fuse, Success = true });

            public void Fuse()
            {
                long value = 0;
                foreach ((int slot, int qty) in _pending.Stones)
                {
                    value += qty * FuseBatch.StoneValue(FuseBatch.StoneLevel(Bag[slot].ItemId));
                    Bag[slot].Quantity -= qty;
                }
                int level = 1;
                while (FuseBatch.StoneValue(level) < value) level++;
                Bag[level - 1].Quantity++;
            }

            public event Action<SmithQuote> Quoted { add { } remove { } }
            public event Action<SmithResult> Finished;
            public event Action<SmithPreview> Previewed { add { } remove { } }
            public event Action<string> Refused { add { } remove { } }
            public bool RefusalShown => true;
            public int RefusedOpcode => -1;
            public int Pending => 0;
            public void Tick(float dt) { }
            public bool CanAutoStones => false;
            public bool TakesWorn => false;
            public bool TakesWornGear => false;
            public bool AutoStones(int item, bool careful) => false;
            public event Action<SmithAutoPick> AutoPicked { add { } remove { } }
        }

        [SetUp]
        public void SetUp()
        {
            LogAssert.ignoreFailingMessages = true; // thiếu hình HudArt, Destroy trong EditMode
            _canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            var root = new GameObject("Hud", typeof(RectTransform));
            root.transform.SetParent(_canvas.transform, false);
            _hud = new WorldHud((RectTransform)root.transform, null);
            _hud.Show(new CharacterRecord { name = "A", element = (int)Element.Fire, level = 60 }, null);
            List<ItemStack> bag = _hud.State.Items.Bag;
            bag.Clear();
            // Mỗi cấp đá một ô: 160 Đá 1 lên Đá 2 là 40 lần.
            for (int level = 1; level <= FuseBatch.MaxLevel; level++)
                bag.Add(new ItemStack { ItemId = Stone1 + level - 1, Quantity = level == 1 ? 160 : 0 });
            _hud.State.Items.BagOpen = bag.Count;
            _service = new FakeSmith { Bag = bag };
            _hud._windows.Smith(SmithMode.Fuse, _service);
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        SmithWindow Window => (SmithWindow)typeof(HudWindows).GetField("_smith", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_hud._windows);

        bool Running => typeof(SmithWindow).GetField("_batch", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Window) != null;

        void Call(string method, params object[] args) =>
            typeof(SmithWindow).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, args);

        [Test]
        public void Instant_replies_still_keep_well_under_the_server_packet_limit_and_finish()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            Call("BatchBegin", 2);
            Assert.AreEqual(1, _service.Sent, "lần đầu gửi ngay khi bấm Ghép");
            for (int f = 0; f < FramesPerSecond; f++) Window.BatchAdvance(1f / FramesPerSecond);
            Assert.Greater(_service.Sent, 8, "vẫn chạy nhanh");
            Assert.LessOrEqual(_service.Sent, ServerPacketsPerSecond / 2 + 1, "chừa chỗ cho gói khác");
            for (int f = 0; f < 10 * FramesPerSecond && Running; f++) Window.BatchAdvance(1f / FramesPerSecond);
            Assert.IsFalse(Running);
            Assert.AreEqual(40, _service.Sent);
            Assert.AreEqual(0, _service.Bag[0].Quantity);
            Assert.AreEqual(40, _service.Bag[1].Quantity);
        }

        [Test]
        public void Online_the_next_fuse_waits_for_the_bag_that_follows_the_result()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _service.Online = true;
            Call("BatchBegin", 2);
            _service.Reply();
            Window.BatchAdvance(SmithSpec.Batch.StepSeconds * 2);
            Assert.AreEqual(1, _service.Sent, "có kết quả nhưng túi chưa tới");
            _service.Fuse();
            Window.ServerUpdated();
            Assert.AreEqual(1, _service.Sent, "gói túi không tự gửi lần kế");
            Window.BatchAdvance(1f / FramesPerSecond);
            Assert.AreEqual(2, _service.Sent);
        }

        [Test]
        public void Stop_between_two_sends_ends_the_run_at_once()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            Call("BatchBegin", 2);
            Call("BatchPressed");
            Assert.IsFalse(Running);
            for (int f = 0; f < FramesPerSecond; f++) Window.BatchAdvance(1f / FramesPerSecond);
            Assert.AreEqual(1, _service.Sent);
        }
    }
}
