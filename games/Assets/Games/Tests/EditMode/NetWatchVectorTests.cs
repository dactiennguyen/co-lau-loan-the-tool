using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Xem trận (C2S 222–224, S2C 223–225): cùng giá trị mẫu với vectors.rs (<c>match_sample</c>,
    /// <c>duel_sample</c>).</summary>
    public partial class NetVectorTests
    {
        static readonly string[] WatchCovered =
        {
            "c2s WatchList", "c2s WatchStart", "c2s WatchLeave", "s2c WatchList", "s2c WatchMatch", "s2c WatchMatchRemove", "s2c WatchStart",
        };

        [Test]
        public void Watch_packets()
        {
            Same(V("c2s WatchList", Opcodes.C2S.WatchList).Bytes, WatchMessages.List(WatchMessages.Close), "WatchList đóng");
            Same(V("c2s WatchStart", Opcodes.C2S.WatchStart).Bytes, WatchMessages.Watch(7), "WatchStart");
            Same(V("c2s WatchLeave", Opcodes.C2S.WatchLeave).Bytes, WatchMessages.Leave(), "WatchLeave");

            byte[] list = V("s2c WatchList", Opcodes.S2C.WatchList).Bytes;
            (bool open, List<ArenaMatch> rows) = WatchMessages.Listed(list);
            Assert.IsTrue(open);
            Assert.AreEqual(2, rows.Count);
            ArenaMatch m = rows[0];
            Assert.AreEqual((7ul, 1002ul, "Bạn Đồng Hành", 121, 1001ul, CharName, 105, 75u, 3, true),
                (m.Id, m.AId, m.AName, m.ALevel, m.BId, m.BName, m.BLevel, m.Seconds, m.Viewers, m.NoSkills));
            Assert.AreEqual((false, ArenaBracket.None), (m.Ranked, m.Bracket), "khiêu chiến tự do");
            Assert.AreEqual((8ul, 0, false, true, ArenaBracket.Lv101), (rows[1].Id, rows[1].Viewers, rows[1].NoSkills, rows[1].Ranked, rows[1].Bracket), "trận xếp hạng bậc 3");
            Same(list, WatchMessages.Listed(true, rows), "WatchList mã hoá lại");

            byte[] upsert = V("s2c WatchMatch", Opcodes.S2C.WatchMatch).Bytes;
            (ArenaMatch changed, ulong removed) = WatchMessages.Match(upsert);
            Assert.AreEqual((7ul, 3, 0ul), (changed.Id, changed.Viewers, removed));
            Same(upsert, WatchMessages.Match(changed), "WatchMatch thêm");
            byte[] remove = V("s2c WatchMatchRemove", Opcodes.S2C.WatchMatch).Bytes;
            (changed, removed) = WatchMessages.Match(remove);
            Assert.IsNull(changed);
            Assert.AreEqual(7ul, removed);
            Same(remove, WatchMessages.Removed(7), "WatchMatch bỏ");

            WatchStartInfo w = WatchMessages.Start(V("s2c WatchStart", Opcodes.S2C.WatchStart).Bytes);
            Assert.AreEqual((7ul, 1002ul, "Bạn Đồng Hành", 1001ul, CharName, true, 75u, 12),
                (w.Id, w.A.Id, w.A.Name, w.B.Id, w.B.Name, w.NoSkills, w.Seconds, w.TurnLeft));
            Assert.AreEqual(400700, w.B.Look.Weapon, "đồ của hai người như PlayerEnter");
            BattleStartInfo b = w.Battle;
            Assert.AreEqual((0u, 0u, CharName, 12), (b.Spawn, b.MobId, b.Name, b.Level), "tên và cấp bên 1 là người được mời");
            Assert.AreEqual((1662u, 1003u), (b.Player.Hp, b.Mob.Hp), "nhìn từ phía người mời");
            Assert.AreEqual((30, 1, BattleFlowSpec.WatchKind), (b.TurnSeconds, b.First, b.Kind));
            Assert.IsNotEmpty(b.Board);
        }

        /// <summary>
        /// WatchStart tới khi không có trận: <see cref="RemoteBattleSession.WatchOffered"/>; nhận bằng Challenge(0) không gửi gì. Lượt của bên 0
        /// (người mời) không nhả ngay như lượt của mình mà chờ <see cref="RemoteBattleSession.RequestMobMove"/> như lượt quái. Thoát gửi
        /// WatchLeave (không Flee) và về Idle ngay: trận NPC mở sau đó không bị bỏ chạy.
        /// </summary>
        [Test]
        public void Watch_start_is_offered_and_every_turn_waits_like_a_mob_turn()
        {
            var router = new PacketRouter();
            var sent = new List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            WatchStartInfo offered = null;
            battle.WatchOffered += w => offered = w;
            battle.Offered += _ => { };
            int started = 0, moved = 0;
            battle.Started += (_, info) =>
            {
                started++;
                Assert.AreSame(battle.Watching.Battle, info);
            };
            battle.Moved += _ => moved++;
            router.Dispatch(new Frame(Opcodes.S2C.WatchStart, V("s2c WatchStart", Opcodes.S2C.WatchStart).Bytes));
            Assert.IsNotNull(offered);
            Assert.AreSame(offered, battle.Watching);
            Assert.IsNull(battle.Duel);
            Assert.IsTrue(battle.Challenge(offered.Battle.Spawn));
            Assert.IsEmpty(sent, "nhận trận đã mở: không gửi Challenge");
            battle.Tick();
            Assert.AreEqual(1, started);
            battle.Join();

            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Bytes("s2c BattleTurn")));
            for (int i = 0; i < 4; i++) battle.Tick();
            Assert.AreEqual(0, moved, "lượt bên 0 chờ client hỏi");
            battle.RequestMobMove();
            battle.Tick();
            Assert.AreEqual(1, moved);

            battle.Surrender();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.WatchLeave }, sent);
            Assert.IsFalse(battle.InBattle);
            Assert.IsNull(battle.Watching);

            // Trận NPC tự mở sau đó: được mời như thường, không bị Flee vì đang "rời".
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Bytes("s2c BattleStart")));
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.WatchLeave }, sent);
        }

        /// <summary>Cửa sổ "Trận đang diễn ra": WatchList, WatchMatch tới thành sự kiện; Làm mới, đóng, xem gửi đúng gói.</summary>
        [Test]
        public void Arena_watch_service_events_and_commands()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] body)>();
            var watch = new RemoteArenaWatch(router, (op, body) =>
            {
                sent.Add((op, body));
                return true;
            });
            bool? open = null;
            int rows = -1;
            ArenaMatch changed = null;
            ulong removed = 0;
            watch.Listed += (o, r) => (open, rows) = (o, r.Count);
            watch.Changed += m => changed = m;
            watch.Removed += id => removed = id;
            router.Dispatch(new Frame(Opcodes.S2C.WatchList, V("s2c WatchList", Opcodes.S2C.WatchList).Bytes));
            router.Dispatch(new Frame(Opcodes.S2C.WatchMatch, V("s2c WatchMatch", Opcodes.S2C.WatchMatch).Bytes));
            router.Dispatch(new Frame(Opcodes.S2C.WatchMatch, V("s2c WatchMatchRemove", Opcodes.S2C.WatchMatch).Bytes));
            Assert.AreEqual(true, open);
            Assert.AreEqual(2, rows);
            Assert.AreEqual(7ul, changed.Id);
            Assert.AreEqual(7ul, removed);
            Assert.IsTrue(watch.Refresh());
            Assert.IsTrue(watch.Close());
            Assert.IsTrue(watch.Watch(7));
            Assert.AreEqual((Opcodes.C2S.WatchList, 0), (sent[0].op, (int)sent[0].body[0]));
            Assert.AreEqual((Opcodes.C2S.WatchList, 1), (sent[1].op, (int)sent[1].body[0]));
            Same(V("c2s WatchStart", Opcodes.C2S.WatchStart).Bytes, sent[2].body, "WatchStart");
        }
    }
}
