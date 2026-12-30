using System;
using System.Collections.Generic;
using System.Linq;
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
    /// Hiệu ứng nâng cấp (game-server/docs/rules/smith.md#hiệu-ứng-nâng-cấp-app): loại hiệu ứng theo kết quả, tiếng theo thời điểm, và cửa sổ giữ
    /// kết quả tới khi búa đập đủ hai nhát.
    /// </summary>
    public class SmithFxTests
    {
        const int Sword = 246, Stone1 = 411; // Đao Đại Hiệp (vũ khí cấp 1), Đá cấp 1 của danh mục thật

        [Test]
        public void Grade_climbs_with_the_plus_level_up_to_the_gold_blaze()
        {
            int[] grades = Enumerable.Range(0, 21).Select(SmithFxTimeline.Grade).ToArray();
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7 }, grades,
                "theo bậc viền ô; viền lửa +17, lửa vàng +19");
            Assert.AreEqual(SmithFxSpec.Grades, grades.Max());
        }

        [Test]
        public void Center_banner_grows_and_changes_its_word_with_the_grade()
        {
            GameClock.Freeze(50);
            var stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
            try
            {
                SmithFxBanner low = SmithFxBanner.Show(stage, 2, 50);
                SmithFxBanner high = SmithFxBanner.Show(stage, 19, 50);
                Assert.AreEqual(Vector2.one * 0.5f, low.GetComponent<RectTransform>().anchorMin, "giữa màn");
                Assert.AreEqual(SmithSpec.Fx.Grade(1), Word(low));
                Assert.AreEqual(SmithSpec.Fx.Grade(7), Word(high));
                Assert.Greater(high.transform.Find("Content/Number").localScale.x, low.transform.Find("Content/Number").localScale.x);
                Assert.IsNull(low.transform.Find("Rays 2"), "hạng thấp: một lớp tia");
                Assert.IsNotNull(high.transform.Find("Rays 2"), "hạng cao: thêm lớp tia quay ngược");
                Assert.IsNull(SmithFxBanner.Show(stage, 5, 50 - SmithFxBanner.Length(2)), "hết giờ thì không dựng");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(stage.gameObject);
                GameClock.Unfreeze();
            }
        }

        static string Word(SmithFxBanner banner) => banner.transform.Find("Content/Word").GetComponent<UnityEngine.UI.Text>().text;

        [Test]
        public void Outcome_follows_the_result_and_the_frame_tier()
        {
            Assert.AreEqual(SmithFxKind.Success, SmithFxTimeline.Outcome(true, 1, 2).Kind);
            Assert.AreEqual(SmithFxKind.TierUp, SmithFxTimeline.Outcome(true, 4, 5).Kind, "+5 đổi kiểu viền");
            Assert.AreEqual(SmithFxKind.TierUp, SmithFxTimeline.Outcome(true, 16, 17).Kind, "+17 có viền lửa riêng");
            Assert.AreEqual(SmithFxKind.Success, SmithFxTimeline.Outcome(true, -1, -1).Kind, "không biết cấp: vẫn là thành công");
            SmithFxShot fail = SmithFxTimeline.Outcome(false, 3, 3);
            Assert.AreEqual(SmithFxKind.Fail, fail.Kind);
            Assert.IsFalse(fail.Dropped);
            SmithFxShot drop = SmithFxTimeline.Outcome(false, 7, 4);
            Assert.IsTrue(drop.Dropped);
            Assert.AreEqual(4, drop.To);
        }

        [Test]
        public void Strike_sounds_land_on_the_hammer_hits_and_the_player_plays_each_once()
        {
            CollectionAssert.AreEqual(SmithFxSpec.Hits, SmithFxTimeline.Sounds(SmithFxKind.Strike).Select(s => s.at).ToArray());
            Assert.Less(SmithFxSpec.Hits[SmithFxSpec.Hits.Count - 1] + SmithFxSpec.HitSeconds, SmithFxSpec.StrikeSeconds, "nhát cuối xong trước khi hiện kết quả");
            var player = new SmithFxPlayer();
            var played = new List<SmithFxSound>();
            player.Play(new SmithFxShot(SmithFxKind.TierUp, 4, 5), 10);
            player.Tick(10, played.Add);
            CollectionAssert.AreEqual(new[] { SmithFxSound.Success }, played);
            player.Tick(10 + SmithFxSpec.TierUpSoundAt, played.Add);
            player.Tick(11, played.Add);
            CollectionAssert.AreEqual(new[] { SmithFxSound.Success, SmithFxSound.TierUp }, played);
            Assert.IsFalse(player.Running(10 + SmithFxSpec.TierUpSeconds + 0.01f));
        }

        [Test]
        public void Hit_bump_and_fail_shake_settle()
        {
            Assert.AreEqual(0, SmithFxTimeline.HitBump(0.1f));
            Assert.Greater(SmithFxTimeline.HitBump(SmithFxSpec.Hits[0] + 0.03f), 0.8f);
            Assert.AreEqual(0, SmithFxTimeline.HitBump(SmithFxSpec.StrikeSeconds));
            Assert.AreEqual(0, SmithFxTimeline.FailShake(SmithFxSpec.ShakeSeconds));
            Assert.LessOrEqual(Math.Abs(SmithFxTimeline.FailShake(0.02f)), SmithFxSpec.ShakeAmplitude);
        }

        GameObject _canvas;
        WorldHud _hud;
        FakeSmith _service;

        /// <summary>Pháp sư giả trả kết quả ngay trong lúc gửi (như Offline): thành công thì món lên 1 cấp.</summary>
        sealed class FakeSmith : ISmithService
        {
            public List<ItemStack> Bag;
            public bool Success;
            public IReadOnlyDictionary<int, int> CharmLimits => null;

            public bool Send(SmithRequest q)
            {
                if (!q.Start) return true;
                foreach ((int slot, int qty) in q.Stones) Bag[slot].Quantity -= qty;
                if (Success) Bag[q.Item].Plus++;
                var r = new SmithResult { Job = SmithJob.Upgrade, Success = Success };
                r.Items.Add(new ItemRow { Slot = q.Item, ItemId = (uint)Bag[q.Item].ItemId, Quantity = 1, Plus = Bag[q.Item].Plus });
                Finished?.Invoke(r);
                return true;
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
            bag.Add(new ItemStack { ItemId = Sword, Quantity = 1, Plus = 4 });
            bag.Add(new ItemStack { ItemId = Stone1, Quantity = 10 });
            _hud.State.Items.BagOpen = bag.Count;
            _service = new FakeSmith { Bag = bag };
            GameClock.Freeze(100);
        }

        [TearDown]
        public void TearDown()
        {
            GameClock.Unfreeze();
            LogAssert.ignoreFailingMessages = false;
            UnityEngine.Object.DestroyImmediate(_canvas);
        }

        SmithWindow Window => (SmithWindow)typeof(HudWindows).GetField("_smith", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_hud._windows);

        SmithFxShot Shot => ((SmithFxPlayer)typeof(SmithWindow).GetField("_fx", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Window)).Shot;

        SmithBench Begin(bool hold)
        {
            _hud._windows.Smith(SmithMode.Upgrade, _service);
            SmithBench b = _hud.SmithBench;
            Assert.AreEqual(SmithError.None, b.Put(0, _hud.State.Items.Bag[0], 1));
            Assert.AreEqual(SmithError.None, b.Put(1, _hud.State.Items.Bag[1], 3));
            b.Quote(new SmithQuote { Job = SmithJob.Upgrade, Ready = true, Text = "Tỉ lệ thành công: 30%" });
            Window.HoldResultWhenFrozen = hold;
            typeof(SmithWindow).GetMethod("SmithBegin", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, null);
            return b;
        }

        [Test]
        public void Result_waits_for_both_hammer_hits_then_plays_its_effect()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _service.Success = true;
            SmithBench b = Begin(hold: true);
            Assert.AreEqual(SmithFxKind.Strike, Shot.Kind, "đang đập");
            Assert.AreEqual(4, b.Main.Item.Plus, "kết quả chưa áp vào ô");

            GameClock.Freeze(100 + SmithFxSpec.StrikeSeconds - 0.05f);
            Window.FxAdvance();
            Assert.AreEqual(SmithFxKind.Strike, Shot.Kind, "chưa hết lúc đập");

            GameClock.Freeze(100 + SmithFxSpec.StrikeSeconds + 0.01f);
            Window.FxAdvance();
            Assert.AreEqual(5, b.Main.Item.Plus);
            Assert.AreEqual(SmithFxKind.TierUp, Shot.Kind, "+4 → +5 đổi kiểu viền");
            Assert.AreEqual((4, 5), (Shot.From, Shot.To));
        }

        [Test]
        public void Without_a_running_game_the_result_shows_at_once()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            SmithBench b = Begin(hold: false);
            Assert.AreEqual(SmithFxKind.Fail, Shot.Kind, "mock và test không có khung hình để nhả kết quả giữ");
            Assert.AreEqual(SmithSpec.UpgradeFail, b.Text);
            Assert.IsFalse(Shot.Dropped, "Offline giả không tụt cấp");
        }
    }
}
