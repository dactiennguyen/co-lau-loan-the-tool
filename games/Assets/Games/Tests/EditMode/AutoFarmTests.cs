using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests.EditMode
{
    // docs/app/auto-fight-original.md#bắt-đầu--dừng
    public sealed class AutoFarmTests
    {
        FakeAutoTransport _io;
        AutoFarmController _farm;

        [SetUp]
        public void SetUp()
        {
            _io = new FakeAutoTransport();
            _farm = new AutoFarmController(_io);
        }

        static AutoSettings Mobs(params int[] ids) => new AutoSettings { Mobs = new List<int>(ids), Skills = new List<int> { 2003 }, Potion = true };

        static AutoStatus St(int kind, bool running, long left = 3_600_000, int code = 0, string text = "") =>
            new AutoStatus { Kind = kind, Code = code, Text = text, Running = running, LeftMs = left, Level = 10 };

        [Test]
        public void Clock_formats_hours_unpadded_and_floors_seconds()
        {
            Assert.AreEqual("1:02:03", AutoClock.Format(3_723_000));
            Assert.AreEqual("0:00:00", AutoClock.Format(999));
            Assert.AreEqual("10:00:00", AutoClock.Format(36_000_000));
            Assert.AreEqual("100:00:00", AutoClock.Format(360_000_000));
            Assert.AreEqual("0:00:00", AutoClock.Format(-5));
        }

        [Test]
        public void Clock_counts_down_from_the_last_status_and_lines_follow_the_binary()
        {
            var c = new AutoClock();
            Assert.AreEqual(("Giờ tự động còn: ...", ""), (c.Line1(0), c.Line2(0)), "chưa nhận s2c/1276");
            c.Set(true, 10_000, 1_000, 3_600_000, 10, 1000);
            Assert.AreEqual(7_000, c.Left(4000));
            Assert.AreEqual(0, c.Left(20_000), "kẹp ở 0, thanh đứng 0:00:00");
            Assert.AreEqual(4_000, c.Used(4000));
            Assert.AreEqual("Giờ tự động còn: 0:00:07", c.Line1(4000));
            Assert.AreEqual("Miễn phí hôm nay: 0:00:04 / 1:00:00 (đặt lại lúc 0:00)", c.Line2(4000));
            c.Set(false, 10_000, 0, 0, 10, 1000);
            Assert.AreEqual(10_000, c.Left(99_000), "không chạy thì không đếm");
            Assert.AreEqual("Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Kim.", c.Line2(0));
        }

        [Test]
        public void Unlimited_time_has_no_clock_and_never_runs_out()
        {
            var st = new AutoStatus { Kind = AutoMessages.Start, Running = true, Unlimited = true, Level = 10 };
            AutoStatus back = AutoMessages.Status(AutoMessages.Status(st));
            Assert.IsTrue(back.Unlimited, "u64 tối đa là không giới hạn");
            Assert.AreEqual(long.MaxValue, back.LeftMs);
            AutoStatus plain = AutoMessages.Status(AutoMessages.Status(St(AutoMessages.Start, true, 5_000)));
            Assert.IsFalse(plain.Unlimited);
            Assert.AreEqual(5_000, plain.LeftMs);

            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(back, 0);
            Assert.IsTrue(_farm.Clock.Unlimited);
            Assert.AreEqual(("Đang tự động", "Dừng"), _farm.BarText(false, 999_999_999), "không có giờ còn lại");
            Assert.IsTrue(_farm.Pause());
            Assert.AreEqual(("Tạm dừng", "Tiếp tục"), _farm.BarText(false, 0));
            _farm.UserStop(0);
            _farm.Clock.Set(false, 0, 0, 0, 10, 0, true);
            Assert.AreEqual(AutoFarmError.None, _farm.StartPressed(Mobs(7), 10, 1, 0, 0), "không giới hạn thì không báo hết giờ");
            foreach (string text in new[] { _farm.BarText(false, 0).left, AutoFarmSpec.Bar.Running, AutoFarmSpec.Bar.PausedOnly })
                StringAssert.DoesNotContain("iễn phí", text, "người dùng: không ghi miễn phí");
        }

        [Test]
        public void Losing_the_set_number_of_battles_stops_the_run()
        {
            AutoSettings s = Mobs(7);
            s.LossLimit = 3;
            _farm.Begin(s, 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            void Fight(bool won)
            {
                _farm.Phase = AutoFarmPhase.Seeking;
                Assert.IsTrue(_farm.EnteredBattle());
                _farm.LeftBattle(!won, 0);
            }
            Fight(false);
            Fight(true);
            Assert.AreEqual(1, _farm.Losses, "đếm tổng trận thua, thắng không đặt lại");
            Fight(false);
            Assert.IsTrue(_farm.Pause());
            _farm.Resume(5, 0, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(2, _farm.Losses, "tạm dừng rồi chạy tiếp vẫn giữ số thua");
            Fight(false);
            Assert.IsFalse(_farm.Active, "thua đủ 3 trận thì dừng");
            Assert.Contains("Đã thua 3 trận, dừng tự động", _io.Toasts);
            var last = _io.Sent[_io.Sent.Count - 1];
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopNotice), (last.kind, last.extra));

            _farm.Begin(s, 5, 0);
            Assert.AreEqual(0, _farm.Losses, "bấm Bắt đầu lại thì đếm lại");
            s.LossLimit = 0;
            _farm.Begin(s, 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int i = 0; i < 20; i++) Fight(false);
            Assert.IsTrue(_farm.Active, "0 là không dừng");
        }

        [Test]
        public void Settings_keep_the_loss_limit_and_old_strings_default_to_ten()
        {
            AutoSettings s = Mobs(7, 8);
            Assert.AreEqual(10, s.LossLimit, "mặc định 10");
            s.LossLimit = 25;
            AutoSettings back = AutoSettings.Parse(s.Write());
            Assert.AreEqual(25, back.LossLimit);
            CollectionAssert.AreEqual(new[] { 7, 8 }, back.Mobs);
            Assert.AreEqual(25, back.Copy().LossLimit);
            AutoSettings old = AutoSettings.Parse("7,8;2003;1;30;1;0,1,2,3,5,4,6");
            Assert.IsNotNull(old, "chuỗi cũ sáu phần vẫn đọc được");
            Assert.AreEqual(10, old.LossLimit);
            AutoSettings bad = AutoSettings.Parse("7;2003;1;30;1;0,1,2,3,5,4,6;99999999999");
            Assert.IsNotNull(bad, "số trận thua hỏng không làm mất cả bộ cài đặt");
            Assert.AreEqual(10, bad.LossLimit);
            CollectionAssert.IsEmpty(bad.Skills, "chuỗi cũ: chưởng ưu tiên không thành chưởng tích");
            CollectionAssert.AreEqual(new[] { 7 }, bad.Mobs);
            CollectionAssert.AreEqual(new[] { 2003 }, back.Skills);
            Assert.AreEqual(10, AutoSettings.ReadLossLimit(""), "rỗng → mặc định");
            Assert.AreEqual(0, AutoSettings.ReadLossLimit("0"));
            Assert.AreEqual(999, AutoSettings.ReadLossLimit("5000"));
        }

        [Test]
        public void Pick_kinds_split_drops_into_items_materials_stones_and_xu()
        {
            Assert.AreEqual(AutoPickKind.Xu, AutoPickKinds.Of(40));
            Assert.AreEqual(AutoPickKind.Xu, AutoPickKinds.Of(42), "Kim tính vào ô Xu");
            Assert.AreEqual(AutoPickKind.Stone, AutoPickKinds.Of(411));
            Assert.AreEqual(AutoPickKind.Stone, AutoPickKinds.Of(422));
            Assert.AreEqual(AutoPickKind.Item, AutoPickKinds.Of(423));
            Assert.AreEqual(AutoPickKind.Item, AutoPickKinds.Of(727));
            foreach (int id in new[] { 592, 601, 615, 9, 10, 13, 14, 18, 19, 20, 21 })
                Assert.AreEqual(AutoPickKind.Material, AutoPickKinds.Of(id), "nguyên liệu " + id);
            foreach (int id in new[] { 0, 5, 8, 35, 39, 432, 591, 616, 717 })
                Assert.AreEqual(AutoPickKind.Item, AutoPickKinds.Of(id), "thuốc, trứng, bùa, vé, túi, chuyển hoá, linh thú vẫn là Đồ: " + id);
            Assert.AreEqual(23, AutoFarmSpec.Window.PickKindsDefault, "mặc định nhặt mọi loại (bit 3 là loại tiền đã bỏ)");
            int noGear = AutoFarmSpec.Window.PickKindsDefault & ~AutoPickKinds.Bit(AutoPickKind.Item);
            Assert.IsTrue(AutoPickKinds.Allows(noGear, 592), "bỏ Đồ vẫn nhặt nguyên liệu");
            Assert.IsFalse(AutoPickKinds.Allows(noGear, 100));
            Assert.AreEqual(31, AutoPickKinds.FromItemWithMaterial(15), "lựa chọn cũ có Đồ: nhặt cả nguyên liệu như trước");
            Assert.AreEqual(14, AutoPickKinds.FromItemWithMaterial(14), "lựa chọn cũ bỏ Đồ: không nhặt nguyên liệu như trước");
            int noStones = AutoFarmSpec.Window.PickKindsDefault & ~AutoPickKinds.Bit(AutoPickKind.Stone);
            Assert.IsFalse(AutoPickKinds.Allows(noStones, 415));
            Assert.IsTrue(AutoPickKinds.Allows(noStones, 40));
            Assert.IsTrue(AutoPickKinds.Allows(8 | AutoPickKinds.Bit(AutoPickKind.Xu), 40), "mặt nạ đã lưu còn bit 3: bỏ qua, các loại khác giữ nguyên");
            Assert.IsFalse(AutoPickKinds.Allows(8, 40), "bit 3 một mình không nhặt gì");
            Assert.IsTrue(AutoPickKinds.Allows(noStones, 100));
        }

        [Test]
        public void Pick_filters_gear_by_quality_and_gender_and_leaves_the_rest_alone()
        {
            ItemDef Def(int type, int gender = ItemSpec.AnyGender) => new ItemDef { id = 1, type = type, gender = gender };
            int epic = AutoPickGear.Bit(Quality.Epic);
            foreach (int type in new[] { 0, 1, 2, 3, 8, 9 })
            {
                foreach (Quality q in AutoPickGear.Order)
                {
                    Assert.IsTrue(AutoPickGear.AllowsQuality(AutoFarmSpec.Window.PickQualitiesDefault, Def(type), q), "mặc định nhặt cả bốn phẩm chất");
                    Assert.AreEqual(q == Quality.Epic, AutoPickGear.AllowsQuality(epic, Def(type), q), type + " " + q);
                }
                Assert.IsTrue(AutoPickGear.AllowsQuality(epic, Def(type), Quality.None), "chưa biết phẩm chất thì nhặt");
            }
            foreach (int type in new[] { 4, 5, 6, 7, 20, 22, 29 })
                Assert.IsTrue(AutoPickGear.AllowsQuality(0, Def(type), Quality.Common), "loại không có phẩm chất: " + type);
            Assert.IsTrue(AutoPickGear.AllowsQuality(0, null, Quality.Common), "món mới bảng chưa có");
            foreach (int ring in SmithSpec.RingTiers)
                Assert.IsTrue(AutoPickGear.AllowsQuality(epic, new ItemDef { id = ring, type = 3, gender = ItemSpec.AnyGender }, Quality.Common), "nhẫn Luyện Ngục: " + ring);

            int male = AutoPickGear.GenderBit(AutoPickGear.Male), female = AutoPickGear.GenderBit(AutoPickGear.Female);
            foreach (int gender in new[] { 0, 1, ItemSpec.AnyGender })
                Assert.IsTrue(AutoPickGear.AllowsGender(AutoFarmSpec.Window.PickGendersDefault, Def(1, gender)), "mặc định nhặt cả đồ nam lẫn đồ nữ");
            Assert.IsTrue(AutoPickGear.AllowsGender(male, Def(1, 0)));
            Assert.IsFalse(AutoPickGear.AllowsGender(male, Def(1, 1)), "chỉ tích Đồ nam");
            Assert.IsFalse(AutoPickGear.AllowsGender(female, Def(8, 0)), "chỉ tích Đồ nữ");
            Assert.IsTrue(AutoPickGear.AllowsGender(0, Def(2)), "vũ khí dùng chung không bị lọc");
            Assert.IsTrue(AutoPickGear.AllowsGender(0, null));
        }

        [Test]
        public void Start_checks_in_order_paused_running_mobs_level_time()
        {
            Assert.AreEqual(AutoFarmError.PickMob, _farm.StartPressed(Mobs(), 50, 1, 0, 0));
            Assert.AreEqual(AutoFarmError.None, _farm.StartPressed(Mobs(7), 1, 1, 0, 0), "cấp mở mặc định 1 (chủ game 09/12); chưa có giờ thì để server quyết");
            _farm.Clock.Set(false, 0, 0, 0, 12, 0);
            Assert.AreEqual(AutoFarmError.LevelTooLow, _farm.StartPressed(Mobs(7), 11, 1, 0, 0));
            Assert.AreEqual("Đạt cấp 12 để dùng tự động.", AutoFarmErrorText.Of(AutoFarmError.LevelTooLow, _farm.Clock.Level), "cấp mở theo s2c/1276");
            Assert.AreEqual(AutoFarmError.OutOfTime, _farm.StartPressed(Mobs(7), 12, 1, 0, 0));
            _farm.Clock.Set(false, 1, 0, 0, 12, 0);
            Assert.AreEqual(AutoFarmError.None, _farm.StartPressed(Mobs(7), 12, 1, 0, 0), "còn 1 ms là qua");
            Assert.IsEmpty(_io.Sent);
        }

        [Test]
        public void Begin_sends_mobs_and_flags_then_the_reply_starts_or_turns_off()
        {
            _farm.Begin(Mobs(101, 102), 5, 2);
            Assert.AreEqual(AutoFarmPhase.Waiting, _farm.Phase);
            Assert.AreEqual((AutoMessages.Start, 3), (_io.Sent[0].kind, _io.Sent[0].extra));
            CollectionAssert.AreEqual(new[] { 101, 102 }, _io.Sent[0].mobs);
            Assert.AreEqual((5, 2), (_farm.Map, _farm.Zone));
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
            Assert.AreEqual(AutoFarmError.Handled, _farm.StartPressed(Mobs(7), 50, 5, 2, 0), "đang chạy: không làm gì");

            _farm.Stop(0);
            _farm.Begin(Mobs(7), 5, 2);
            _farm.OnStatus(St(AutoMessages.Start, false, 0, 3, AutoFarmSpec.Text.OutOfTime), 0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase, "server từ chối: tắt, thanh biến mất");
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.OutOfTime }, _io.Toasts, "lời của server hiện bằng toast");
        }

        [Test]
        public void Stop_sends_2_0_unless_already_paused_and_pause_resume_resends_start()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(_farm.Pause());
            Assert.AreEqual((AutoFarmPhase.Paused, AutoFarmSpec.Text.Paused), (_farm.Phase, _farm.StatusText));
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopPlain), (_io.Sent[1].kind, _io.Sent[1].extra));
            Assert.IsFalse(_farm.Pause(), "đang tạm dừng");
            Assert.AreEqual(AutoFarmError.PickMob, _farm.StartPressed(Mobs(), 1, 5, 0, 0), "Tiếp tục mà bỏ chọn hết quái");
            Assert.AreEqual(AutoFarmError.None, _farm.StartPressed(Mobs(7), 1, 5, 0, 0), "Tiếp tục chỉ kiểm đã chọn quái");
            Assert.AreEqual(AutoFarmPhase.Paused, _farm.Phase, "StartPressed không tự chạy tiếp");
            _farm.Resume(5, 0, 0);
            Assert.AreEqual((AutoFarmPhase.Waiting, AutoMessages.Start), (_farm.Phase, _io.Sent[2].kind), "thanh: chạy tiếp gửi lại gói bắt đầu với cài đặt cũ");
            CollectionAssert.AreEqual(new[] { 7 }, _io.Sent[2].mobs);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.Pause();
            _io.Payloads.Clear();
            _farm.UserStop(0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            Assert.IsEmpty(_io.Sent, "đã gửi [2][0] lúc tạm dừng");
        }

        [Test]
        public void Resume_from_the_window_uses_the_new_mob_and_keeps_the_losses()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.EnteredBattle();
            _farm.LeftBattle(true, 0);
            _farm.Phase = AutoFarmPhase.Seeking;
            _farm.TargetMob = 42;
            Assert.IsTrue(_farm.Pause());
            _io.Payloads.Clear();
            _farm.ResumeWith(Mobs(9), 5, 0, 0);
            Assert.AreEqual((AutoFarmPhase.Waiting, AutoMessages.Start), (_farm.Phase, _io.Sent[0].kind));
            CollectionAssert.AreEqual(new[] { 9 }, _io.Sent[0].mobs, "gửi quái mới chọn, không phải quái cũ");
            CollectionAssert.AreEqual(new[] { 9 }, _farm.Running.Mobs);
            Assert.AreEqual(BattleFlowSpec.AutoStop.NoTarget, _farm.TargetMob, "quên con đang nhắm");
            Assert.AreEqual(1, _farm.Losses, "chạy tiếp giữ số trận thua");

            _io.Payloads.Clear();
            _farm.ResumeWith(Mobs(3), 5, 0, 0);
            Assert.IsEmpty(_io.Sent, "không tạm dừng thì không làm gì");
        }

        [Test]
        public void Resume_from_the_window_on_another_map_starts_a_new_run_there()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.EnteredBattle();
            _farm.LeftBattle(true, 0);
            _farm.Phase = AutoFarmPhase.Seeking;
            Assert.IsTrue(_farm.Pause());
            Assert.AreEqual(AutoFarmError.LevelTooLow, _farm.StartPressed(Mobs(9), 9, 6, 0, 0), "bản đồ khác: kiểm cấp như lần chạy mới");
            Assert.AreEqual(AutoFarmError.None, _farm.StartPressed(Mobs(9), 10, 6, 0, 0));
            _io.Payloads.Clear();
            _farm.ResumeWith(Mobs(9), 6, 1, 0);
            Assert.AreEqual((AutoFarmPhase.Waiting, 6, 1), (_farm.Phase, _farm.Map, _farm.Zone));
            CollectionAssert.AreEqual(new[] { 9 }, _io.Sent[0].mobs);
            Assert.AreEqual(0, _farm.Losses, "lần chạy mới đếm thua lại từ 0");
            Assert.IsEmpty(_io.Toasts, "không báo rời bản đồ");
        }

        [Test]
        public void Resume_from_the_window_with_a_loss_limit_already_reached_stops()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.EnteredBattle();
            _farm.LeftBattle(true, 0);
            _farm.Phase = AutoFarmPhase.Seeking;
            Assert.IsTrue(_farm.Pause());
            AutoSettings s = Mobs(9);
            s.LossLimit = 1;
            _farm.ResumeWith(s, 5, 0, 0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.Lost(1) }, _io.Toasts);
        }

        [Test]
        public void Resume_on_another_map_stops_with_the_left_map_toast()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.Pause();
            _farm.Resume(6, 0, 0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.LeftMap }, _io.Toasts);
        }

        [Test]
        public void Changing_map_or_zone_while_seeking_stops_with_2_1()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.CheckPlace(5, 0, 0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
            _farm.CheckPlace(5, 1, 0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopNotice), (_io.Sent[1].kind, _io.Sent[1].extra));
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.LeftMap }, _io.Toasts);
        }

        [Test]
        public void In_battle_there_is_no_pause_and_the_bar_shrinks_with_auto_play()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true, 3_723_000), 0);
            Assert.AreEqual(("Đang tự động - còn 1:02:03", "Dừng"), _farm.BarText(false, 0));
            Assert.IsTrue(_farm.EnteredBattle());
            Assert.IsTrue(_farm.Busy);
            Assert.IsFalse(_farm.Pause());
            Assert.AreEqual(("Tự động", "Dừng sau trận"), _farm.BarText(true, 0));
            Assert.AreEqual(AutoFarmController.BarTap.Ignored, _farm.TapBar(false, true, 5, 0, 0), "trong trận chạm chữ trái không mở cửa sổ");
            _farm.LeftBattle(false, 0);
            Assert.AreEqual(AutoFarmPhase.AfterBattle, _farm.Phase);
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "không bấm Dừng sau trận thì tìm quái tiếp");
            _farm.Pause();
            Assert.AreEqual(("Tạm dừng - còn 1:02:03", "Tiếp tục"), _farm.BarText(false, 0));
        }

        // docs/app/auto-fight-original.md#tiếp-tục-giữa-trận
        [Test]
        public void Joining_a_manual_battle_sends_the_start_only_after_the_battle_and_the_pickup()
        {
            Assert.IsTrue(_farm.JoinBattle(Mobs(7), 5, 2));
            Assert.IsTrue(_farm.Busy);
            Assert.AreEqual(("Tự động", "Dừng sau trận"), _farm.BarText(true, 0));
            Assert.AreEqual(0, _io.Sent.Count, "server không nhận gói bắt đầu lúc đang đánh");
            _farm.LeftBattle(true, 0);
            Assert.AreEqual((1, 1), (_farm.Fights, _farm.Losses), "trận này tính vào lần chạy");
            _farm.OnStatus(St(AutoMessages.Push, false), 0);
            Assert.AreEqual(AutoFarmPhase.AfterBattle, _farm.Phase, "server chưa chạy tự động là đúng, không dừng");
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmPhase.Waiting, _farm.Phase);
            Assert.AreEqual(AutoMessages.Start, _io.Sent[0].kind);
            CollectionAssert.AreEqual(new[] { 7 }, _io.Sent[0].mobs);
            Assert.AreEqual((5, 2, 1), (_farm.Map, _farm.Zone, _farm.Losses));
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(_farm.EnteredBattle());
            _farm.LeftBattle(false, 0);
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
            Assert.AreEqual(1, _io.Sent.Count, "trận sau không gửi lại");
        }

        [Test]
        public void Joining_from_pause_keeps_the_run_and_without_a_mob_changes_nothing()
        {
            Assert.IsFalse(_farm.JoinBattle(null, 5, 0), "chưa chọn quái: chỉ đánh nốt trận này");
            Assert.IsFalse(_farm.JoinBattle(new AutoSettings(), 5, 0));
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);

            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.EnteredBattle();
            _farm.LeftBattle(true, 0);
            _farm.AfterBattleDone(0);
            _farm.Pause();
            Assert.IsTrue(_farm.JoinBattle(Mobs(9), 5, 0));
            CollectionAssert.AreEqual(new[] { 7 }, _farm.Running.Mobs, "tạm dừng: giữ cài đặt đang chạy");
            Assert.AreEqual(1, _farm.Losses, "và số trận thua");
            _farm.LeftBattle(false, 0);
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoMessages.Start, _io.Sent[_io.Sent.Count - 1].kind);

            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.Pause();
            Assert.IsTrue(_farm.JoinBattle(Mobs(9), 6, 0), "tạm dừng rồi sang bản đồ khác: lần chạy mới với cài đặt của bản đồ đó");
            CollectionAssert.AreEqual(new[] { 9 }, _farm.Running.Mobs);
            Assert.AreEqual((6, 0), (_farm.Map, _farm.Losses));
        }

        [Test]
        public void Stop_after_battle_and_manual_play_cancel_the_start_that_waits()
        {
            _farm.JoinBattle(Mobs(7), 5, 0);
            _farm.TapBar(true, true, 5, 0, 0);
            _farm.LeftBattle(false, 0);
            _farm.AfterBattleDone(0);
            Assert.IsFalse(_farm.Active);
            Assert.IsFalse(_io.Sent.Exists(p => p.kind == AutoMessages.Start));

            _farm.JoinBattle(Mobs(7), 5, 0);
            _farm.BattleStop(0);
            _farm.LeftBattle(false, 0);
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            Assert.IsFalse(_io.Sent.Exists(p => p.kind == AutoMessages.Start));
            Assert.IsTrue(_farm.JoinBattle(Mobs(7), 5, 0), "đổi ý bật lại trong cùng trận");
        }

        // Thanh đọc chữ mỗi khung hình: cùng giây thì trả lại đúng chuỗi cũ (không cấp chuỗi mới), giây hay trạng thái đổi mới dựng lại.
        [Test]
        public void Bar_clock_text_is_rebuilt_only_when_the_second_or_state_changes()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true, 3_723_000), 0);
            string first = _farm.BarText(false, 0).left;
            Assert.AreEqual("Đang tự động - còn 1:02:03", first);
            Assert.AreSame(first, _farm.BarText(false, 0).left, "cùng giây: cùng chuỗi");
            string next = _farm.BarText(false, 1).left;
            Assert.AreEqual("Đang tự động - còn 1:02:02", next, "3_722_999 ms: giây làm tròn xuống");
            Assert.AreNotSame(first, next);
            Assert.AreSame(next, _farm.BarText(false, 500).left);
            Assert.AreSame(next, _farm.BarText(false, 1000).left, "3_722_000 ms vẫn giây 3722");
            Assert.AreEqual("Đang tự động - còn 1:02:01", _farm.BarText(false, 1001).left);
            _farm.Pause();
            StringAssert.StartsWith("Tạm dừng - còn ", _farm.BarText(false, 1001).left, "đổi chữ đầu thì dựng lại");
        }

        [Test]
        public void Stop_after_battle_finishes_the_fight_and_the_pickup_then_stops()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(_farm.EnteredBattle());
            Assert.AreEqual(AutoFarmController.BarTap.StopAfterBattle, _farm.TapBar(true, true, 5, 0, 0));
            Assert.AreEqual(("Hết trận sẽ dừng", "Hủy"), _farm.BarText(true, 0));
            Assert.AreEqual(("Hết trận sẽ dừng", "Hủy"), _farm.BarText(false, 0), "tắt tự đánh trong trận vẫn hiện lệnh dừng");
            Assert.AreEqual(AutoFarmController.BarTap.StopAfterBattle, _farm.TapBar(true, true, 5, 0, 0), "bấm lại là huỷ");
            Assert.IsFalse(_farm.StopAfterBattle);
            _farm.TapBar(true, true, 5, 0, 0);
            Assert.AreEqual(1, _io.Sent.Count, "bấm trong trận không gửi gói, trận vẫn tự đánh");
            _farm.LeftBattle(false, 0);
            Assert.IsTrue(_farm.Active, "còn nhặt rương, sửa đồ sau trận");
            _farm.AfterBattleDone(0);
            Assert.IsFalse(_farm.Active);
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopNotice), (_io.Sent[1].kind, _io.Sent[1].extra));
            Assert.AreEqual(AutoFarmSpec.Text.StoppedAfterBattle, _farm.StopReason);
            _farm.Begin(Mobs(7), 5, 0);
            Assert.IsFalse(_farm.StopAfterBattle, "lần chạy mới không giữ lệnh dừng cũ");
        }

        [Test]
        public void Fights_and_the_stop_reason_are_kept_for_the_power_saver()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int i = 0; i < 3; i++)
            {
                _farm.Phase = AutoFarmPhase.Seeking;
                Assert.IsTrue(_farm.EnteredBattle());
                _farm.LeftBattle(i == 0, 0);
            }
            Assert.AreEqual(3, _farm.Fights);
            Assert.AreEqual(1, _farm.Losses);
            Assert.IsNull(_farm.StopReason);
            _farm.StopWith("Hết giờ", 0);
            Assert.AreEqual("Hết giờ", _farm.StopReason);
            Assert.AreEqual(3, _farm.Fights, "dừng rồi vẫn giữ số trận để màn treo máy hiện");
            _farm.Begin(Mobs(7), 5, 0);
            Assert.AreEqual(0, _farm.Fights, "lần chạy mới đếm lại");
            Assert.IsNull(_farm.StopReason);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.OnStatus(St(AutoMessages.Push, false, 0, text: "Đã hết giờ tự động"), 0);
            Assert.IsFalse(_farm.Active);
            Assert.AreEqual("Đã hết giờ tự động", _farm.StopReason, "server dừng: giữ lời của server");
        }

        [Test]
        public void Bar_taps_stop_resume_or_open_the_window()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(AutoFarmController.BarTap.Window, _farm.TapBar(false, true, 5, 0, 0));
            Assert.AreEqual(AutoFarmController.BarTap.Stopped, _farm.TapBar(true, true, 5, 0, 0));
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            Assert.AreEqual(AutoFarmController.BarTap.Ignored, _farm.TapBar(false, true, 5, 0, 0));
        }

        [Test]
        public void Server_push_that_is_not_running_stops_and_the_battle_button_sends_2_2()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.OnStatus(St(AutoMessages.Push, true, 99), 10);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "qua 0:00: vẫn chạy, giờ mới");
            _farm.OnStatus(St(AutoMessages.Push, false, 0, 0, AutoFarmSpec.Text.OutOfTime), 20);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.OutOfTime }, _io.Toasts);

            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.EnteredBattle();
            _io.Payloads.Clear();
            _farm.BattleStop(0);
            Assert.AreEqual((AutoMessages.Stop, AutoMessages.StopBattle), (_io.Sent[0].kind, _io.Sent[0].extra));
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
        }

        [Test]
        public void Failed_challenges_skip_the_mob_go_back_to_seeking_then_stop()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int i = 1; i < AutoFarmSpec.Loop.ChallengeTries; i++)
            {
                _farm.Phase = AutoFarmPhase.Challenging;
                _farm.ChallengeFailed(40 + i, 1000);
                Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
                Assert.IsTrue(_farm.Skipped(40 + i, 1000), "không đánh lại ngay con vừa từ chối");
            }
            Assert.IsFalse(_farm.Skipped(41, 1000 + AutoFarmSpec.Loop.UnreachableMs), "hết hạn thì thử lại");
            Assert.IsFalse(_farm.Skipped(99, 1000));
            _farm.Phase = AutoFarmPhase.Challenging;
            _farm.ChallengeFailed(-1, 1000);
            Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            CollectionAssert.AreEqual(new[] { AutoFarmSpec.Text.CantEnter }, _io.Toasts);
        }

        [Test]
        public void A_missed_swing_goes_back_to_seeking_without_stopping_and_skips_only_a_mob_never_hit()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int round = 0; round < 3 * AutoFarmSpec.Loop.ChallengeTries; round++)
            {
                _farm.Phase = AutoFarmPhase.Challenging;
                _farm.SwingMissed(100 + round, 1000);
                Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "trượt nhiều con khác nhau: vẫn chạy");
            }
            Assert.AreEqual(0, _farm.ChallengeFails, "trượt không tính là thách đấu hỏng");
            Assert.IsEmpty(_io.Toasts);
            for (int i = 0; i < AutoFarmSpec.Loop.ChallengeTries; i++)
            {
                Assert.IsFalse(_farm.Skipped(7, 1000));
                _farm.Phase = AutoFarmPhase.Challenging;
                _farm.SwingMissed(7, 1000);
            }
            Assert.IsTrue(_farm.Skipped(7, 1000), "trượt mãi cùng một con: bỏ con đó một lúc");
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
            _farm.SwingMissed(8, 1000);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "không đang chém thì bỏ qua");
        }

        [Test]
        public void A_battle_wins_back_the_challenge_count()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int round = 0; round < 3; round++)
            {
                for (int i = 1; i < AutoFarmSpec.Loop.ChallengeTries; i++)
                {
                    _farm.Phase = AutoFarmPhase.Challenging;
                    _farm.ChallengeFailed(i, 0);
                }
                Assert.IsTrue(_farm.EnteredBattle());
                _farm.LeftBattle(false, 0);
                _farm.Phase = AutoFarmPhase.Seeking;
            }
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
        }

        [Test]
        public void Only_a_seeking_or_challenging_run_makes_an_auto_battle()
        {
            Assert.IsFalse(_farm.EnteredBattle(), "tắt");
            _farm.Begin(Mobs(7), 5, 0);
            Assert.IsFalse(_farm.EnteredBattle(), "đang chờ server");
            Assert.AreEqual(AutoFarmPhase.Waiting, _farm.Phase);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(_farm.Pause());
            Assert.IsFalse(_farm.EnteredBattle(), "tạm dừng: người chơi tự đánh tay");
            Assert.AreEqual(AutoFarmPhase.Paused, _farm.Phase);
            _farm.Resume(5, 0, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.Phase = AutoFarmPhase.Challenging;
            Assert.IsTrue(_farm.EnteredBattle());
            Assert.AreEqual(AutoFarmPhase.Battle, _farm.Phase);
        }

        // docs/remake/clan-war-plan.md mục 9: bị khiêu chiến ở Tàn Sát là vào trận ngay, không ai đánh thì thua vì lỡ lượt.
        [Test]
        public void A_forced_duel_is_auto_fought_in_every_running_phase()
        {
            Assert.IsFalse(_farm.EnteredBattle(true), "tắt: tự đánh tay");
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(_farm.Pause());
            Assert.IsFalse(_farm.EnteredBattle(true), "tạm dừng: người chơi tự đánh tay");
            Assert.AreEqual(AutoFarmPhase.Paused, _farm.Phase);
            _farm.Resume(5, 0, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            int sent = _io.Sent.Count;

            // Trận 1 tới lúc đang tìm quái, thắng. Trận 2 tới ngay khi màn bản đồ hiện lại: tự động còn ở bước sau trận (nhặt, sửa đồ).
            Assert.IsTrue(_farm.EnteredBattle(true));
            _farm.LeftBattle(false, 0);
            Assert.AreEqual(AutoFarmPhase.AfterBattle, _farm.Phase);
            Assert.IsFalse(_farm.EnteredBattle(), "trận thường lúc đang nhặt đồ: như cũ");
            Assert.AreEqual(AutoFarmPhase.AfterBattle, _farm.Phase);
            Assert.IsTrue(_farm.EnteredBattle(true), "trận bị kéo vào: máy đánh");
            Assert.IsTrue(_farm.Busy);
            Assert.AreEqual(("Tự động", "Dừng sau trận"), _farm.BarText(true, 0));
            _farm.LeftBattle(false, 0);
            Assert.AreEqual((AutoFarmPhase.AfterBattle, 2, 0), (_farm.Phase, _farm.Fights, _farm.Losses));
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "xong trận: nhặt, sửa rồi về tìm quái như mọi trận");
            Assert.AreEqual(sent, _io.Sent.Count, "server vẫn đang chạy tự động: không gửi lại gói bắt đầu");

            // Đã chém một con (hộp VS đang mở) mà bị kéo vào trận: cũng là trận tự chơi.
            _farm.Phase = AutoFarmPhase.Challenging;
            Assert.IsTrue(_farm.EnteredBattle(true));
            _farm.LeftBattle(true, 0);
            Assert.AreEqual((3, 1), (_farm.Fights, _farm.Losses), "thua trận bị kéo vào cũng đếm như mọi trận");
        }

        [Test]
        public void A_forced_duel_while_waiting_for_the_server_resends_the_start_after_the_battle()
        {
            _farm.Begin(Mobs(7), 5, 2);
            Assert.AreEqual(AutoFarmPhase.Waiting, _farm.Phase);
            Assert.IsFalse(_farm.EnteredBattle(), "trận thường lúc chờ server: như cũ");
            Assert.IsTrue(_farm.EnteredBattle(true));
            Assert.AreEqual(AutoFarmPhase.Battle, _farm.Phase);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            _farm.OnStatus(St(AutoMessages.Push, false), 0);
            Assert.AreEqual(AutoFarmPhase.Battle, _farm.Phase, "trả lời tới giữa trận, server dừng đếm lúc đang đánh: không đổi gì");
            _farm.LeftBattle(false, 0);
            _farm.AfterBattleDone(0);
            Assert.AreEqual(AutoFarmPhase.Waiting, _farm.Phase, "chưa biết server đã chạy chưa: gửi lại gói bắt đầu");
            Assert.AreEqual(2, _io.Sent.Count);
            Assert.AreEqual(AutoMessages.Start, _io.Sent[1].kind);
            CollectionAssert.AreEqual(new[] { 7 }, _io.Sent[1].mobs);
            Assert.AreEqual((5, 2, 1), (_farm.Map, _farm.Zone, _farm.Fights));
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
        }

        [Test]
        public void A_forced_duel_keeps_the_stop_after_battle_order()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            Assert.IsTrue(_farm.EnteredBattle());
            _farm.TapBar(true, true, 5, 0, 0);
            Assert.IsTrue(_farm.StopAfterBattle);
            _farm.LeftBattle(false, 0);
            Assert.IsTrue(_farm.EnteredBattle(true), "chưa kịp dừng mà bị kéo vào trận: máy vẫn đánh trận này");
            Assert.AreEqual(("Hết trận sẽ dừng", "Hủy"), _farm.BarText(true, 0));
            _farm.LeftBattle(false, 0);
            _farm.AfterBattleDone(0);
            Assert.IsFalse(_farm.Active, "xong trận thì dừng như đã bấm");
            Assert.AreEqual(AutoFarmSpec.Text.StoppedAfterBattle, _farm.StopReason);
            Assert.IsFalse(_farm.EnteredBattle(true), "đã dừng: trận bị kéo vào sau đó đánh tay");
        }

        [Test]
        public void A_vs_box_replaced_by_a_forced_duel_is_not_a_failed_challenge()
        {
            _farm.Begin(Mobs(7), 5, 0);
            _farm.OnStatus(St(AutoMessages.Start, true), 0);
            for (int i = 0; i < 2 * AutoFarmSpec.Loop.ChallengeTries; i++)
            {
                _farm.Phase = AutoFarmPhase.Challenging;
                _farm.ChallengeReplaced();
                Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
                Assert.IsTrue(_farm.EnteredBattle(true));
                _farm.LeftBattle(false, 0);
                _farm.AfterBattleDone(0);
            }
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase, "bị kéo vào trận bao nhiêu lần cũng không dừng tự động");
            Assert.AreEqual(0, _farm.ChallengeFails);
            Assert.IsFalse(_farm.Skipped(7, 0), "không bỏ con đang chém");
            Assert.IsEmpty(_io.Toasts);

            // Không đếm thêm vào số lần hỏng đang có; ngoài lúc đã chém thì không đổi gì.
            _farm.Phase = AutoFarmPhase.Challenging;
            _farm.ChallengeFailed(40, 0);
            _farm.Phase = AutoFarmPhase.Challenging;
            _farm.ChallengeReplaced();
            Assert.AreEqual(1, _farm.ChallengeFails);
            _farm.Phase = AutoFarmPhase.AfterBattle;
            _farm.ChallengeReplaced();
            Assert.AreEqual(AutoFarmPhase.AfterBattle, _farm.Phase);
        }

        [Test]
        public void Settings_round_trip_and_flags_follow_sqc_a()
        {
            var s = new AutoSettings { Mobs = new List<int> { 3, 9 }, Skills = new List<int> { 2003, 2005 }, Potion = false, PotionPct = 45, PieceOrder = new[] { 6, 5, 4, 3, 2, 1, 0 } };
            Assert.AreEqual(AutoFarmSpec.FlagSkill, s.Flags);
            AutoSettings back = AutoSettings.Parse(s.Write());
            CollectionAssert.AreEqual(s.Mobs, back.Mobs);
            CollectionAssert.AreEqual(new[] { 2003, 2005 }, back.Skills);
            Assert.AreEqual((false, 45), (back.Potion, back.PotionPct));
            Assert.AreEqual("1", s.Write().Split(';')[4], "ô mức của bản cũ: luôn Thông minh");
            Assert.IsNotNull(AutoSettings.Parse("3;-1;1;30;0;0,1,2,3,4,5,6"), "chuỗi cũ mức Thường vẫn đọc được");
            CollectionAssert.AreEqual(s.PieceOrder, back.PieceOrder);
            Assert.IsNull(AutoSettings.Parse("1;2"));
            Assert.IsNull(AutoSettings.Parse("1;2;1;30;1;0,0,1,2,3,4,5"), "thứ tự lặp");
            Assert.AreEqual(AutoFarmSpec.FlagSkill | AutoFarmSpec.FlagPotion, Mobs(1).Flags);
            var none = new AutoSettings { Mobs = new List<int> { 3 } };
            Assert.AreEqual(AutoFarmSpec.FlagPotion, none.Flags, "không tích chưởng: không bật bit kỹ năng");
            StringAssert.StartsWith("3,9;-1;", s.Write(), "ô chưởng ưu tiên cũ luôn −1: bản cũ đọc chuỗi mới không ưu tiên chưởng nào");
            StringAssert.EndsWith(";2003,2005", s.Write(), "chưởng tích ở ô cuối");
            CollectionAssert.IsEmpty(AutoSettings.Parse(none.Write()).Skills);
            CollectionAssert.IsEmpty(AutoSettings.Parse("3;2003;1;30;1;0,1,2,3,4,5,6").Skills,
                "chuỗi cũ có chưởng ưu tiên: không đổi thành \"chỉ dùng chưởng đó\"");
            CollectionAssert.IsEmpty(AutoSettings.Parse("3;-1;1;30;1;0,1,2,3,4,5,6;10").Skills, "chuỗi cũ không kỹ năng");
            Assert.IsNull(AutoSettings.Parse("3;20x3;1;30;1;0,1,2,3,4,5,6"), "ô kỹ năng cũ hỏng");
            AutoSettings trial = AutoSettings.Parse("3;2003,2005;1;30;1;0,1,2,3,4,5,6;10");
            Assert.IsNotNull(trial, "chuỗi của bản thử (danh sách ở ô thứ hai) không mất cả bộ cài đặt");
            CollectionAssert.IsEmpty(trial.Skills);
            Assert.IsNull(AutoSettings.Parse("3;-1;1;30;1;0,1,2,3,4,5,6;10;20x3"), "mã chưởng tích hỏng");
        }

        static MapLayout Floor()
        {
            const int rows = 8, cols = 30;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static PlatformBody Stand(MapLayout layout, float x)
        {
            var body = new PlatformBody(layout, x, 6 * MapSpec.ClientTile);
            for (int i = 0; i < 60; i++) body.Step();
            return body;
        }

        [Test]
        public void Seek_is_in_range_only_when_the_swing_box_faces_the_mob()
        {
            PlatformBody body = Stand(Floor(), 200);
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = (int)(body.X + PhysicsSpec.Width / 2);
            mob.Y = (int)(body.Y - mob.Height);
            body.FacingRight = true;
            Assert.IsTrue(AutoSeek.InRange(body, mob));
            body.FacingRight = false;
            Assert.IsFalse(AutoSeek.InRange(body, mob), "quay lưng lại thì chém không trúng");
        }

        // Sửa 12/12: tới tầm mà chém mãi không được (InRange trả trước khi đếm tick) thì trước đây đứng mãi trước con đó.
        [Test]
        public void Seek_gives_up_when_the_swing_keeps_failing_in_range()
        {
            PlatformBody body = Stand(Floor(), 200);
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = (int)(body.X + PhysicsSpec.Width / 2);
            mob.Y = (int)(body.Y - mob.Height);
            body.FacingRight = true;
            var seek = new AutoSeek();
            int ticks = 0;
            bool gaveUp = false;
            while (!gaveUp && ticks <= AutoFarmSpec.Loop.SeekTicksMax + 5)
            {
                Assert.AreEqual(AutoSeek.Outcome.InRange, seek.Tick(body, null, mob, 1, out _));
                ticks++;
                gaveUp = seek.SwingFailed();
            }
            Assert.IsTrue(gaveUp, "chém hỏng mãi thì bỏ con này");
            Assert.AreEqual(AutoFarmSpec.Loop.SeekTicksMax + 1, ticks, "tối đa SeekTicksMax tick chém hỏng");
            Assert.AreEqual(AutoSeek.Outcome.InRange, seek.Tick(body, null, mob, 1, out _));
            Assert.IsFalse(seek.SwingFailed(), "đã đặt lại: đếm lại từ đầu");
        }

        [Test]
        public void Seek_walks_to_a_mob_on_the_floor_through_the_key_feed()
        {
            PlatformBody body = Stand(Floor(), 200);
            var keys = new KeyFeed();
            keys.Down = code =>
            {
                body.KeyDown(code);
                return false;
            };
            keys.Up = code => body.KeyUp(code);
            body.KeyTableCleared = keys.Clear;
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = 900;
            mob.Y = (int)(body.Y - mob.Height);
            var seek = new AutoSeek();
            AutoSeek.Outcome last = AutoSeek.Outcome.Walking;
            for (int t = 0; t < 400 && last != AutoSeek.Outcome.InRange; t++)
            {
                last = seek.Tick(body, keys, mob, 1, out int mask);
                if (last == AutoSeek.Outcome.Lost) break;
                keys.Stick(last == AutoSeek.Outcome.Walking ? mask : 0);
                body.Step();
            }
            Assert.AreEqual(AutoSeek.Outcome.InRange, last);
            Assert.IsTrue(body.X > 600, "đã đi về phía quái");
        }

        [Test]
        public void Seek_chases_a_mob_walking_away_on_the_same_floor_without_stopping()
        {
            PlatformBody body = Stand(Floor(), 200);
            var keys = new KeyFeed();
            keys.Down = code =>
            {
                body.KeyDown(code);
                return false;
            };
            keys.Up = code => body.KeyUp(code);
            body.KeyTableCleared = keys.Clear;
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = 900;
            mob.Y = (int)(body.Y - mob.Height);
            var seek = new AutoSeek();
            AutoSeek.Outcome last = AutoSeek.Outcome.Walking;
            int stops = 0, t = 0;
            for (; t < 400 && last != AutoSeek.Outcome.InRange; t++)
            {
                last = seek.Tick(body, keys, mob, 1, out int mask);
                if (last == AutoSeek.Outcome.Lost) break;
                keys.Stick(last == AutoSeek.Outcome.Walking ? mask : 0);
                float x = body.X;
                body.Step();
                if (t > 1 && last == AutoSeek.Outcome.Walking && body.X == x) stops++;
                mob.X += 3;
            }
            Assert.AreEqual(AutoSeek.Outcome.InRange, last, "quái đi xa vẫn đuổi kịp, không bỏ");
            Assert.AreEqual(0, stops, "cùng nền thì chạy một mạch, không đứng lại giữa đường");
            Assert.Less(t, 120);
        }

        // docs/app/auto-fight-original.md#đeo-cánh
        static (PlatformBody body, KeyFeed keys) Hover(MapLayout layout, float x, float y)
        {
            PlatformBody body = PlatformBody.Spawn(layout, x, y, MoveState.Stand);
            body.Flying = true;
            var keys = new KeyFeed();
            keys.Down = code =>
            {
                body.KeyDown(code);
                return false;
            };
            keys.Up = code => body.KeyUp(code);
            body.KeyTableCleared = keys.Clear;
            for (int i = 0; i < 5; i++) body.Step();
            return (body, keys);
        }

        [Test]
        public void Winged_seek_flies_down_to_a_mob_on_the_floor()
        {
            (PlatformBody body, KeyFeed keys) = Hover(Floor(), 200, 2 * MapSpec.ClientTile);
            Assert.AreEqual(2 * MapSpec.ClientTile, body.Y, "đeo cánh thì lơ lửng, không rơi");
            var mob = MobWalker.AtTile(0, 0, 40, 40, 0, 0);
            mob.X = 900;
            mob.Y = (int)(6 * MapSpec.ClientTile - mob.Height);
            var seek = new AutoSeek();
            AutoSeek.Outcome last = AutoSeek.Outcome.Walking;
            for (int t = 0; t < 400 && last != AutoSeek.Outcome.InRange; t++)
            {
                last = seek.Tick(body, keys, mob, 1, out int mask);
                if (last == AutoSeek.Outcome.Lost) break;
                keys.Stick(last == AutoSeek.Outcome.Walking ? mask : 0);
                body.Step();
            }
            Assert.AreEqual(AutoSeek.Outcome.InRange, last, "trước 06/12 đứng im giữa trời rồi bỏ quái");
            Assert.Greater(body.Y, 4 * MapSpec.ClientTile, "đã bay xuống tầm quái");
        }

        [Test]
        public void Winged_fly_mask_stops_holding_an_axis_once_the_swing_box_covers_it()
        {
            (PlatformBody body, _) = Hover(Floor(), 200, 2 * MapSpec.ClientTile);
            body.FacingRight = true;
            var box = (left: 600f, top: body.Y - 10, width: 40f, height: 10f);
            Assert.AreEqual(AutoSeekPlanner.Right, AutoSeek.FlyMask(body, box), "cùng độ cao: chỉ bay ngang");
            box = (left: body.X + 10, top: 5 * MapSpec.ClientTile, width: 40f, height: 10f);
            Assert.AreEqual(AutoSeekPlanner.Down, AutoSeek.FlyMask(body, box) & AutoSeekPlanner.Down, "quái ở dưới: giữ xuống");
        }

        [Test]
        public void Session_reset_stops_map_auto_and_clears_the_potion_flag()
        {
            int released = -1;
            _farm.TargetMob = 7;
            _farm.StatusText = "x";
            _farm.Phase = AutoFarmPhase.Waiting;
            _farm.HoldingKey = true;
            _io.OnKeyUp = k => released = k;
            _farm.Play.PotionsTaken = 1;
            try
            {
                _farm.Reset(1234);
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, (string)null, AutoFarmPhase.Off, 1234L), (_farm.TargetMob, _farm.StatusText, _farm.Phase, _farm.StoppedAtMs), "sqb.reset 0x19bd0a8 → sqb.j()");
                Assert.AreEqual(0, _farm.Play.PotionsTaken, "→ sqa.a(): j = 0 (sb_reset.out)");
                Assert.AreEqual(BattleFlowSpec.AutoStop.HeldKey, released);
                Assert.IsFalse(_farm.HoldingKey);
            }
            finally
            {
                _io.OnKeyUp = null;
                _farm.HoldingKey = false;
                _farm.Stop(0);
            }
        }

        public class StopResets
        {
            AutoFarmController _farm;

            [SetUp]
            public void Begin() => _farm = new AutoFarmController(new FakeAutoTransport());

            [Test]
            public void Stopping_auto_resets_the_map_auto_farm_like_sqb_j()
            {
                _farm.TargetMob = 3;
                _farm.StatusText = "x";
                _farm.Phase = AutoFarmPhase.Seeking;
                _farm.Stop(0);
                Assert.AreEqual(BattleFlowSpec.AutoStop.NoTarget, _farm.TargetMob);
                Assert.IsNull(_farm.StatusText);
                Assert.AreEqual(AutoFarmPhase.Off, _farm.Phase);
            }

            [Test]
            public void Potion_flag_clears_on_leave_and_on_auto_farm_reset()
            {
                _farm.Play.PotionsTaken = 1;
                _farm.Stop(0);
                Assert.AreEqual(1, _farm.Play.PotionsTaken, "sqb.j() không xoá cờ j");
                _farm.Reset(0);
                Assert.AreEqual(0, _farm.Play.PotionsTaken, "sqb.reset → sqa.a()");
                _farm.Play.PotionsTaken = 1;
                _farm.Play.Clear();
                Assert.AreEqual(0, _farm.Play.PotionsTaken, "sqmb.v21 → sqa.a()");
            }
        }

        public class StopReleasesKey
        {
            FakeAutoTransport _io;
            AutoFarmController _farm;

            [SetUp]
            public void Begin()
            {
                _io = new FakeAutoTransport();
                _farm = new AutoFarmController(_io);
            }

            [Test]
            public void Map_auto_farm_stop_releases_key_95_stops_path_walk_and_stamps_time()
            {
                var keys = new List<int>();
                int stops = 0;
                bool walking = true;
                _io.OnKeyUp = k => keys.Add(k);
                _io.Walking = () => walking;
                _io.OnStopWalk = () => { stops++; walking = false; };
                _farm.HoldingKey = true;
                _farm.TargetMob = 2;
                _farm.StatusText = "q";
                _farm.Phase = (AutoFarmPhase)3;
                _farm.Stop(777000);
                CollectionAssert.AreEqual(new[] { BattleFlowSpec.AutoStop.HeldKey }, keys, "sqb.m: e_(95) khi L");
                Assert.AreEqual(95, BattleFlowSpec.AutoStop.HeldKey);
                Assert.IsFalse(_farm.HoldingKey, "L = false");
                Assert.AreEqual(1, stops, "com.mh.b.sqa.e() khi b()");
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, (string)null, AutoFarmPhase.Off, 777000L),
                    (_farm.TargetMob, _farm.StatusText, _farm.Phase, _farm.StoppedAtMs), "G, Q = null; sqb.b(0): C = 0, I = now");
                _farm.Stop(778000);
                Assert.AreEqual(1, keys.Count, "không giữ phím: không nhả");
                Assert.AreEqual(1, stops, "không đi đường: không tắt");
                Assert.AreEqual(778000L, _farm.StoppedAtMs);
            }
        }
    }
}
