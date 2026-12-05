using System.Collections.Generic;
using Games.Core.AutoFarm;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Tự động sau khi tự nối lại (games/README.md#kết-nối-lại): <see cref="AutoFarmController.Suspend"/> rồi
    /// <see cref="AutoFarmController.Restore"/>.</summary>
    public sealed class AutoResumeTests
    {
        FakeAutoTransport _io;
        AutoFarmController _farm;

        [SetUp]
        public void SetUp()
        {
            _io = new FakeAutoTransport();
            _farm = new AutoFarmController(_io);
        }

        static AutoSettings Mobs(params int[] ids) => new AutoSettings { Mobs = new List<int>(ids), Skill = 2003, Potion = true };

        static AutoStatus Started() => new AutoStatus { Kind = AutoMessages.Start, Code = AutoMessages.Ok, Running = true, LeftMs = 3_600_000, Level = 10 };

        void Run(AutoSettings s, int map, int zone)
        {
            _farm.Begin(s, map, zone);
            _farm.OnStatus(Started(), 0);
            Assert.AreEqual(AutoFarmPhase.Seeking, _farm.Phase);
        }

        [Test]
        public void Running_auto_is_suspended_without_a_packet_and_restored_on_the_same_map()
        {
            Run(Mobs(7, 8), 5, 2);
            _farm.Play.MpPotion = true;
            Assert.IsTrue(_farm.EnteredBattle());
            _farm.LeftBattle(true, 0);
            int sent = _io.Payloads.Count;

            AutoResume resume = _farm.Suspend(1000);
            Assert.IsNotNull(resume);
            Assert.AreEqual(5, resume.Map);
            CollectionAssert.AreEqual(new[] { 7, 8 }, resume.Settings.Mobs);
            Assert.IsFalse(_farm.Active);
            Assert.AreEqual(sent, _io.Payloads.Count, "kết nối đã mất: không gửi gói dừng");
            Assert.IsTrue(_farm.Play.MpPotion, "giữ cài đặt trong trận");

            Assert.IsTrue(_farm.Restore(resume, 5, 7), "khu đổi (server chọn khu lúc vào game) vẫn chạy lại");
            Assert.AreEqual(AutoFarmPhase.Waiting, _farm.Phase);
            Assert.AreEqual(7, _farm.Zone, "khu đang đứng, để CheckPlace không dừng ngay");
            (int kind, List<int> mobs, int _) = _io.Sent[_io.Sent.Count - 1];
            Assert.AreEqual(AutoMessages.Start, kind);
            CollectionAssert.AreEqual(new[] { 7, 8 }, mobs);
            Assert.AreEqual(1, _farm.Losses, "không đếm lại số trận thua của lần chạy");
            _farm.CheckPlace(5, 7, 2000);
            Assert.IsTrue(_farm.Active);
        }

        [Test]
        public void Another_map_or_already_active_does_not_restore()
        {
            Run(Mobs(7), 5, 0);
            AutoResume resume = _farm.Suspend(0);
            int sent = _io.Payloads.Count;
            Assert.IsFalse(_farm.Restore(resume, 6, 0), "vào lại ở bản đồ khác");
            Assert.IsFalse(_farm.Active);
            Assert.AreEqual(sent, _io.Payloads.Count);

            Run(Mobs(9), 6, 0);
            Assert.IsFalse(_farm.Restore(resume, 5, 0), "người chơi đã tự bật lại");
        }

        [Test]
        public void Paused_or_off_auto_has_nothing_to_restore()
        {
            Assert.IsNull(_farm.Suspend(0), "không tự động");
            Run(Mobs(7), 5, 0);
            Assert.IsTrue(_farm.Pause());
            Assert.IsNull(_farm.Suspend(0), "người chơi đã chạm màn hình (tạm dừng): không tự chạy lại");
            Assert.IsFalse(_farm.Active);
        }
    }
}
