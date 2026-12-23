using System.Collections.Generic;
using Games.Core.Daily;
using Games.Core.Map;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// <see cref="RemoteDaily"/>: giữ nhiệm vụ ngày theo gói DailyQuest; trả nhiệm vụ thì báo qua <see cref="RemoteWorld.AnnounceCompleted"/>
    /// sau <see cref="RemoteDaily.Changed"/> (như khi RemoteWorld còn nhận gói này). Không dùng Unity: chạy cả bằng <c>dotnet test</c>.
    /// </summary>
    public class RemoteDailyTests
    {
        static void Send(PacketRouter router, DailyNews n) => router.Dispatch(new Frame(Opcodes.S2C.DailyQuest, DailyMessages.Quest(n)));

        [Test]
        public void Keeps_the_held_quest_and_announces_rewards_after_changed()
        {
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, b) => true);
            var daily = new RemoteDaily(router);
            daily.Completed += world.AnnounceCompleted;
            var order = new List<string>();
            daily.Changed += n => order.Add("changed " + n.Kind);
            world.Announced += text => order.Add(text);

            Send(router, new DailyNews { Kind = DailyNews.KindQuest, Id = 116, Name = "Nhặt xu", Text = "Nhặt %d xu", Target = 3 });
            Assert.AreEqual((116u, 0u, 3u), (daily.Quest.Id, daily.Quest.Progress, daily.Quest.Target));
            Send(router, new DailyNews { Kind = DailyNews.KindProgress, Progress = 2, Target = 3 });
            Assert.AreEqual(2u, daily.Quest.Progress);
            Send(router, new DailyNews { Kind = DailyNews.KindDone, Name = "Nhặt xu", Rewards = new[] { "590 xu khóa" } });
            Assert.IsNull(daily.Quest);
            Send(router, new DailyNews { Kind = DailyNews.KindProgress, Progress = 1, Target = 3 });
            Assert.IsNull(daily.Quest, "tiến độ khi không giữ nhiệm vụ: bỏ qua");

            CollectionAssert.AreEqual(new[]
            {
                "changed 1", "changed 3", "changed 2", "Hoàn thành Nhặt xu: 590 xu khóa", "changed 3",
            }, order);
        }

        [Test]
        public void Done_without_listener_waits_in_the_map_backlog_and_reset_forgets_the_quest()
        {
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, b) => true);
            var daily = new RemoteDaily(router);
            daily.Completed += world.AnnounceCompleted;

            Send(router, new DailyNews { Kind = DailyNews.KindDone, Name = "Nhặt xu" });
            CollectionAssert.AreEqual(new[] { "Hoàn thành Nhặt xu" }, world.TakeBacklog());

            Send(router, new DailyNews { Kind = DailyNews.KindQuest, Id = 1, Name = "Nhặt xu", Text = "Nhặt %d xu", Target = 3 });
            Assert.IsNotNull(daily.Quest);
            daily.Reset();
            Assert.IsNull(daily.Quest);
            Send(router, new DailyNews { Kind = DailyNews.KindNone });
            Assert.IsNull(daily.Quest);
        }
    }
}
