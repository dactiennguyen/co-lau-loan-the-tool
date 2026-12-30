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
        public void Jobs_that_can_fail_strike_and_the_sure_ones_only_flash()
        {
            var strikes = new[] { SmithJob.Upgrade, SmithJob.RingMerge, SmithJob.CharmMerge, SmithJob.GemFuse };
            CollectionAssert.AreEquivalent(strikes, Enum.GetValues(typeof(SmithJob)).Cast<SmithJob>().Where(SmithFxTimeline.Strikes).ToArray());
            Assert.AreEqual(SmithFxKind.Success, SmithFxTimeline.Result(SmithJob.RingMerge, true).Kind);
            Assert.AreEqual(SmithFxKind.Fail, SmithFxTimeline.Result(SmithJob.RingMerge, false).Kind);
            Assert.AreEqual(SmithFxKind.None, SmithFxTimeline.Result(SmithJob.Fuse, true).Kind, "Luyện đá không có hiệu ứng");
            Assert.AreEqual(SmithFxKind.None, SmithFxTimeline.Result(SmithJob.Fuse, false).Kind);
            Assert.AreEqual(SmithFxKind.Done, SmithFxTimeline.Result(SmithJob.StarUp, true).Kind, "Nâng sao luôn thành công");
            Assert.AreEqual(SmithFxKind.Done, SmithFxTimeline.Result(SmithJob.GearWash, true).Kind);
            Assert.AreEqual(SmithFxSpec.DoneSeconds, SmithFxTimeline.Length(SmithFxKind.Done));
            CollectionAssert.AreEqual(new[] { (0f, SmithFxSound.Success) }, SmithFxTimeline.Sounds(SmithFxKind.Done).ToArray());
        }

        [Test]
        public void Merged_item_grade_follows_its_place_in_its_chain()
        {
            int Of(int id, int plus = 0) => SmithFxTimeline.ItemGrade(new ItemStack { ItemId = id, Quantity = 1, Plus = plus });
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 7 }, SmithSpec.RingTiers.Select(id => Of(id)).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 2, 4, 5, 7 }, new[] { 35, 36, 37, 38, SmithSpec.CharmTop }.Select(id => Of(id)).ToArray());
            CollectionAssert.AreEqual(new[] { 1, 3, 5, 7 }, new[] { 616, 617, 618, SmithSpec.TransmuterTop }.Select(id => Of(id)).ToArray());
            Assert.AreEqual(1, Of(GemSpec.ItemOf(GemKind.Attack), 1));
            Assert.AreEqual(7, Of(GemSpec.ItemOf(GemKind.Attack), GemSpec.Rules.MaxLevel));
            Assert.AreEqual(1, Of(Sword), "món lạ: hạng thấp nhất");
        }

        [Test]
        public void Item_banner_shows_the_merged_item_instead_of_a_plus_number()
        {
            LogAssert.ignoreFailingMessages = true;
            GameClock.Freeze(50);
            var item = new ItemStack { ItemId = SmithSpec.CharmTop, Quantity = 9 };
            SmithFxBanner banner = SmithFxBanner.Show((RectTransform)_canvas.transform, item, 50);
            Assert.IsNotNull(banner.transform.Find("Content/Number/Item"));
            Assert.IsNull(banner.transform.Find("Content/Number/Digits"));
            Assert.AreEqual(SmithSpec.Fx.Grade(7), Word(banner));
            Assert.AreEqual(9, item.Quantity, "không sửa món gốc");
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
            /// <summary>Món trả về của việc khác Nâng cấp.</summary>
            public ItemRow Received;
            /// <summary>Chồng nguyên liệu còn dư: server trả mọi ô túi đã đổi, theo thứ tự ô.</summary>
            public ItemRow Leftover;
            public IReadOnlyDictionary<int, int> CharmLimits => null;

            public bool Send(SmithRequest q)
            {
                if (!q.Start) return true;
                if (q.Job != SmithJob.Upgrade)
                {
                    var other = new SmithResult { Job = q.Job, Success = Success };
                    if (Leftover != null) other.Items.Add(Leftover);
                    other.Items.Add(Received);
                    Finished?.Invoke(other);
                    return true;
                }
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

        void Press(SmithMode mode, bool hold, params (int slot, int qty)[] put)
        {
            _hud._windows.Smith(mode, _service);
            SmithBench b = _hud.SmithBench;
            foreach ((int slot, int qty) in put) Assert.AreEqual(SmithError.None, b.Put(slot, _hud.State.Items.Bag[slot], qty));
            b.Quote(new SmithQuote { Job = b.Job, Ready = true, Text = "" });
            Window.HoldResultWhenFrozen = hold;
            typeof(SmithWindow).GetMethod("SmithBegin", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(Window, null);
        }

        SmithFxBanner Banner => (SmithFxBanner)typeof(SmithWindow).GetField("_banner", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Window);

        [Test]
        public void Ring_merging_strikes_then_shows_the_ring_it_made()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _service.Success = true;
            List<ItemStack> bag = _hud.State.Items.Bag;
            for (int i = 0; i < 2; i++) bag.Add(new ItemStack { ItemId = SmithSpec.RingTiers[0], Quantity = 1, Durability = 60, MaxDurability = 60 });
            _hud.State.Items.BagOpen = bag.Count;
            _service.Received = new ItemRow { Slot = 2, ItemId = (uint)SmithSpec.RingTiers[1], Quantity = 1 };
            Press(SmithMode.RingMerge, true, (2, 1), (3, 1));
            Assert.AreEqual(SmithFxKind.Strike, Shot.Kind, "đang đập");
            Assert.IsFalse(_hud.SmithBench.Grid.Any(p => p.Role == SmithRole.Received), "kết quả còn giữ");

            GameClock.Freeze(100 + SmithFxSpec.StrikeSeconds + 0.01f);
            Window.FxAdvance();
            Assert.AreEqual(SmithFxKind.Success, Shot.Kind);
            Assert.AreEqual(SmithRole.Received, _hud.SmithBench.Grid[_hud.SmithBench.ResultCell].Role, "hiệu ứng ở nhẫn vừa nhận");
            Assert.IsNotNull(Banner.transform.Find("Content/Number/Item"), "băng hiện nhẫn vừa ghép");

            typeof(SmithWindow).GetMethod("SmithTakeOutAll", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(Window, new object[] { new List<SmithPlaced>() });
            Assert.AreEqual(SmithFxKind.None, Shot.Kind, "đổi món trong lưới thì thôi hiệu ứng");
        }

        [Test]
        public void Charm_banner_shows_the_new_charm_even_when_leftovers_come_first()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            List<ItemStack> bag = _hud.State.Items.Bag;
            bag.Add(new ItemStack { ItemId = SmithSpec.CharmFirst, Quantity = 8 });
            _hud.State.Items.BagOpen = bag.Count;
            _service.Success = true;
            _service.Leftover = new ItemRow { Slot = 2, ItemId = SmithSpec.CharmFirst, Quantity = 4 };
            _service.Received = new ItemRow { Slot = 3, ItemId = SmithSpec.CharmFirst + 1, Quantity = 1 };
            Press(SmithMode.CharmMerge, false, (2, 4));
            Assert.AreEqual(SmithFxKind.Success, Shot.Kind);
            var made = (ItemStack)typeof(SmithWindow).GetField("_fxItem", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Window);
            Assert.AreEqual(SmithSpec.CharmFirst + 1, made.ItemId);
        }

        [Test]
        public void Result_effect_lands_on_the_gear_before_the_leftover_material()
        {
            _hud._windows.Smith(SmithMode.Reelement, _service);
            SmithBench b = _hud.SmithBench;
            var r = new SmithResult { Job = SmithJob.Reelement, Success = true };
            r.Items.Add(new ItemRow { Slot = 0, ItemId = 19, Quantity = 3 });
            r.Items.Add(new ItemRow { Slot = 1, ItemId = Sword, Quantity = 1 });
            b.Result(r, row => new ItemStack { ItemId = (int)row.ItemId, Quantity = row.Quantity });
            Assert.AreEqual(Sword, b.Grid[b.ResultCell].Item.ItemId);
        }

        [Test]
        public void Stone_fusing_shows_its_result_at_once_without_any_effect()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _service.Success = true;
            _service.Received = new ItemRow { Slot = 1, ItemId = Stone1 + 1, Quantity = 1 };
            Press(SmithMode.Fuse, true, (1, 4));
            Assert.AreEqual(SmithFxKind.None, Shot.Kind);
            Assert.IsTrue(_hud.SmithBench.Grid.Any(p => p.Role == SmithRole.Received), "kết quả hiện ngay");
            Assert.IsNull(Banner);
        }

        [Test]
        public void A_job_that_never_fails_flashes_at_once_without_a_banner()
        {
            LogAssert.ignoreFailingMessages = true; // Destroy trong EditMode báo lỗi (cửa sổ dùng Destroy như lúc chơi)
            _service.Success = true;
            _service.Received = new ItemRow { Slot = 1, ItemId = Stone1, Quantity = 12 };
            Press(SmithMode.Split, true, (0, 1));
            Assert.AreEqual(SmithFxKind.Done, Shot.Kind, "không đập, không giữ kết quả");
            Assert.IsNull(Banner);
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
