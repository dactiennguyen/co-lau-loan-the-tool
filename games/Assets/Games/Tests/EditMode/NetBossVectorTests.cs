using System.Collections.Generic;
using Games.Core.Boss;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Vector byte của boss thế giới (C2S 70, S2C 70–71): cùng giá trị mẫu với vectors.rs (<c>boss_vectors</c>), và
    /// <see cref="RemoteBoss"/> với gói như server gửi.
    /// </summary>
    public partial class NetVectorTests
    {
        static readonly string[] BossCovered =
            { "c2s BossBoard", "c2s BossBoard(any)", "s2c BossHp", "s2c BossBoard", "s2c BossBoard(killed)", "s2c BossBoard(none)",
            "c2s BossHistory", "c2s BossSession", "s2c BossHistory", "s2c BossHistory(empty)", "s2c BossSession", "s2c BossSession(escaped)",
        };

        [Test]
        public void Boss_packets()
        {
            Same(V("c2s BossBoard", Opcodes.C2S.BossBoard).Bytes, BossMessages.AskBoard(6), "BossBoard");
            Same(V("c2s BossBoard(any)", Opcodes.C2S.BossBoard).Bytes, BossMessages.AskBoard(0), "BossBoard(0)");

            byte[] hpBytes = V("s2c BossHp", Opcodes.S2C.BossHp).Bytes;
            BossHp hp = BossMessages.Hp(hpBytes);
            Assert.AreEqual((6u, 3u, 4_050_000u, 5_400_000u, 4, 26, 75), (hp.Spawn, hp.Session, hp.Hp, hp.MaxHp, hp.Fighting, hp.Players, hp.Percent));
            Same(hpBytes, BossMessages.Hp(hp), "BossHp mã hoá lại");

            byte[] openBytes = V("s2c BossBoard", Opcodes.S2C.BossBoard).Bytes;
            BossBoard b = BossMessages.Board(openBytes);
            Assert.AreEqual((6u, BossState.Open, 3u, 1795440780000ul, 0ul, 75), (b.Spawn, b.State, b.Session, b.Started, b.NextOpen, b.Percent));
            Assert.IsFalse(b.HasKiller);
            Assert.AreEqual(4, b.Tiers.Count);
            BossTier t = b.Tiers[1];
            Assert.AreEqual((2, 51, 100, 12_000ul, 2u, 2), (t.Tier, t.MinLevel, t.MaxLevel, t.Threshold, t.Count, t.Rows.Count));
            Assert.AreEqual((1u, 1001ul, CharName, 68, 15_261ul), (t.Rows[0].Rank, t.Rows[0].Id, t.Rows[0].Name, t.Rows[0].Level, t.Rows[0].Damage));
            Assert.AreEqual((2u, "Hà", 9_800ul), (t.Rows[1].Rank, t.Rows[1].Name, t.Rows[1].Damage));
            Assert.IsTrue(b.Tiers[3].Open, "bậc cuối không có cấp trên");
            Assert.AreEqual((2, 1u, 15_261ul, true), (b.MyTier, b.MyRank, b.MyDamage, b.MyReached));
            Same(openBytes, BossMessages.Board(b), "BossBoard mã hoá lại");

            byte[] killedBytes = V("s2c BossBoard(killed)", Opcodes.S2C.BossBoard).Bytes;
            BossBoard k = BossMessages.Board(killedBytes);
            Assert.AreEqual((BossState.Killed, 0u, true, "Hà", 2, 9_800ul), (k.State, k.Hp, k.HasKiller, k.KillerName, k.KillerTier, k.KillerDamage));
            Assert.AreEqual((0, 0u), (k.MyTier, k.MyRank), "chưa đánh phiên này");
            Same(killedBytes, BossMessages.Board(k), "BossBoard(killed) mã hoá lại");

            byte[] noneBytes = V("s2c BossBoard(none)", Opcodes.S2C.BossBoard).Bytes;
            BossBoard n = BossMessages.Board(noneBytes);
            Assert.AreEqual((BossState.NoSession, 0u, 1), (n.State, n.Session, n.Tiers.Count));
            Same(noneBytes, BossMessages.Board(n), "BossBoard(none) mã hoá lại");
        }

        [Test]
        public void Boss_history_packets()
        {
            Same(V("c2s BossHistory", Opcodes.C2S.BossHistory).Bytes, BossMessages.AskHistory(6, 2), "BossHistory");
            Same(V("c2s BossSession", Opcodes.C2S.BossSession).Bytes, BossMessages.AskSession(42), "BossSession");

            byte[] pageBytes = V("s2c BossHistory", Opcodes.S2C.BossHistory).Bytes;
            BossHistoryPage p = BossMessages.History(pageBytes);
            Assert.AreEqual((6u, 1, 3, 41u, 2), (p.Spawn, p.Page, p.Pages, p.Total, p.Sessions.Count));
            BossHistoryEntry killed = p.Sessions[0];
            Assert.AreEqual((42ul, 1795440780000ul, 1795441500000ul, BossState.Killed, "Hà", 2, 5u, true),
                (killed.Id, killed.Started, killed.Ended, killed.Outcome, killed.KillerName, killed.KillerTier, killed.Participants, killed.HasKiller));
            Assert.AreEqual(1, killed.Leaders.Count);
            BossHistoryLeader l = killed.Leaders[0];
            Assert.AreEqual((2, 51, 100, 1001ul, CharName, 68, 15_261ul), (l.Tier, l.MinLevel, l.MaxLevel, l.CharacterId, l.Name, l.Level, l.Damage));
            BossHistoryEntry escaped = p.Sessions[1];
            Assert.AreEqual((41ul, BossState.Escaped, false, 0, 0u, 0), (escaped.Id, escaped.Outcome, escaped.HasKiller, escaped.KillerTier, escaped.Participants,
                escaped.Leaders.Count));
            Same(pageBytes, BossMessages.History(p), "BossHistory mã hoá lại");

            byte[] emptyBytes = V("s2c BossHistory(empty)", Opcodes.S2C.BossHistory).Bytes;
            BossHistoryPage e = BossMessages.History(emptyBytes);
            Assert.AreEqual((6u, 1, 0, 0u, 0), (e.Spawn, e.Page, e.Pages, e.Total, e.Sessions.Count));
            Same(emptyBytes, BossMessages.History(e), "BossHistory(empty) mã hoá lại");

            byte[] sessionBytes = V("s2c BossSession", Opcodes.S2C.BossSession).Bytes;
            BossPastSession s = BossMessages.Session(sessionBytes);
            BossBoard b = s.Board;
            Assert.AreEqual((42ul, 1795441500000ul), (s.Id, s.Ended));
            Assert.AreEqual((6u, BossState.Killed, 3u, 1795440780000ul, 0ul, 0u), (b.Spawn, b.State, b.Session, b.Started, b.NextOpen, b.Hp));
            Assert.AreEqual((1002ul, "Hà", 2, 9_800ul), (b.KillerId, b.KillerName, b.KillerTier, b.KillerDamage));
            Assert.AreEqual(4, b.Tiers.Count);
            Assert.AreEqual(2, b.Tiers[1].Rows.Count);
            Assert.AreEqual((2, 2u, 9_800ul, false), (b.MyTier, b.MyRank, b.MyDamage, b.MyReached));
            Same(sessionBytes, BossMessages.Session(s), "BossSession mã hoá lại");

            byte[] escapedBytes = V("s2c BossSession(escaped)", Opcodes.S2C.BossSession).Bytes;
            BossPastSession x = BossMessages.Session(escapedBytes);
            Assert.AreEqual((41ul, 1795357980000ul, BossState.Escaped, 2u, 100, false), (x.Id, x.Ended, x.Board.State, x.Board.Session, x.Board.Percent, x.Board.HasKiller));
            Assert.AreEqual(2, x.Board.Tiers.Count);
            Assert.IsTrue(x.Board.Tiers[1].Open);
            Assert.AreEqual(0, x.Board.MyTier, "người xem chưa đánh phiên này");
            Same(escapedBytes, BossMessages.Session(x), "BossSession(escaped) mã hoá lại");
        }

        [Test]
        public void Remote_boss_asks_history_of_the_known_spawn_and_keeps_the_last_page_and_session()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] data)>();
            var boss = new RemoteBoss(router, (op, data) =>
            {
                sent.Add((op, data));
                return true;
            });
            Assert.IsTrue(boss.AskHistory(1));
            Assert.AreEqual(Opcodes.C2S.BossHistory, sent[0].op);
            Same(new byte[] { 0, 0, 0, 0, 0, 1 }, sent[0].data, "chưa biết spawn: hỏi 0, trang 1");
            Assert.IsTrue(boss.AskHistory(0));
            Same(new byte[] { 0, 0, 0, 0, 0, 1 }, sent[1].data, "trang dưới 1 thành 1");

            BossHistoryPage got = null;
            boss.HistoryChanged += p => got = p;
            router.Dispatch(new Frame(Opcodes.S2C.BossHistory, V("s2c BossHistory", Opcodes.S2C.BossHistory).Bytes));
            Assert.AreEqual(2, got.Sessions.Count);
            Assert.AreSame(got, boss.History);
            Assert.IsTrue(boss.AskHistory(2));
            Same(V("c2s BossHistory", Opcodes.C2S.BossHistory).Bytes, sent[2].data, "spawn của trang đã nhận");

            Assert.IsTrue(boss.AskSession(42));
            Assert.AreEqual(Opcodes.C2S.BossSession, sent[3].op);
            BossPastSession session = null;
            boss.SessionChanged += s => session = s;
            router.Dispatch(new Frame(Opcodes.S2C.BossSession, V("s2c BossSession", Opcodes.S2C.BossSession).Bytes));
            Assert.AreEqual(42ul, session.Id);
            Assert.IsNull(boss.Board, "bảng phiên cũ không thay bảng đang diễn ra");

            boss.Reset();
            Assert.IsNull(boss.History);
            Assert.IsNull(boss.Session);
        }

        [Test]
        public void Remote_boss_reports_a_notice_that_answers_a_history_or_session_request_so_the_window_stops_loading()
        {
            var router = new PacketRouter();
            var boss = new RemoteBoss(router, (op, data) => true);
            var history = new List<string>();
            var sessions = new List<(ulong id, string text)>();
            boss.HistoryRefused += t => history.Add(t);
            boss.SessionRefused += (id, t) => sessions.Add((id, t));
            Frame Notice(string text) => new Frame(Opcodes.S2C.Notice, new PacketWriter().Str(text).ToArray());

            router.Dispatch(Notice("Chưa lại gần NPC"));
            Assert.AreEqual((0, 0), (history.Count, sessions.Count), "không chờ gì: Notice của việc khác không đụng Lịch sử");

            Assert.IsTrue(boss.AskSession(42));
            router.Dispatch(Notice("Không tìm thấy phiên boss 42"));
            Assert.AreEqual(new[] { (42ul, "Không tìm thấy phiên boss 42") }, sessions.ToArray());
            router.Dispatch(Notice("Lời khác"));
            Assert.AreEqual(1, sessions.Count, "chỉ báo một lần cho mỗi lần hỏi");

            Assert.IsTrue(boss.AskSession(42));
            router.Dispatch(new Frame(Opcodes.S2C.BossSession, V("s2c BossSession", Opcodes.S2C.BossSession).Bytes));
            router.Dispatch(Notice("Lời khác"));
            Assert.AreEqual(1, sessions.Count, "BossSession đã về: Notice sau đó không phải lời từ chối");

            Assert.IsTrue(boss.AskHistory(1));
            router.Dispatch(Notice("Không có boss 7"));
            Assert.AreEqual(new[] { "Không có boss 7" }, history.ToArray());

            Assert.IsTrue(boss.AskHistory(1));
            Assert.IsTrue(boss.AskSession(43));
            boss.Reset();
            router.Dispatch(Notice("Lời sau khi nối lại"));
            Assert.AreEqual((1, 1), (history.Count, sessions.Count), "mất kết nối: quên các lần đang chờ");
        }

        [Test]
        public void Remote_boss_knows_world_boss_spawns_and_keeps_the_board_hp_fresh()
        {
            var router = new PacketRouter();
            var sent = new List<(int op, byte[] data)>();
            var boss = new RemoteBoss(router, (op, data) =>
            {
                sent.Add((op, data));
                return true;
            });
            Assert.IsFalse(boss.IsWorldBoss(6));
            Assert.IsTrue(boss.AskBoard());
            Same(new byte[] { 0, 0, 0, 0 }, sent[0].data, "chưa biết spawn: hỏi 0");

            router.Dispatch(new Frame(Opcodes.S2C.BossBoard, V("s2c BossBoard", Opcodes.S2C.BossBoard).Bytes));
            Assert.IsTrue(boss.IsWorldBoss(6));
            Assert.IsTrue(boss.AskBoard());
            Same(new byte[] { 0, 0, 0, 6 }, sent[1].data, "đã biết spawn");

            BossHp lower = BossMessages.Hp(V("s2c BossHp", Opcodes.S2C.BossHp).Bytes);
            lower.Hp = 540_000;
            BossHp got = null;
            boss.HpChanged += h => got = h;
            router.Dispatch(new Frame(Opcodes.S2C.BossHp, BossMessages.Hp(lower)));
            Assert.AreEqual(540_000u, got.Hp);
            Assert.AreEqual(10, boss.Board.Percent, "máu mới vào bảng cùng phiên đang mở");
            Assert.AreEqual(540_000u, boss.Hp(6).Hp);

            boss.Reset();
            Assert.IsNull(boss.Board);
            Assert.IsFalse(boss.IsWorldBoss(6));
        }
    }
}
