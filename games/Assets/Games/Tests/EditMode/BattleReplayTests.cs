using System;
using System.Collections.Generic;
using System.IO;
using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    /// <summary>
    /// Chạy lại một trận thật của server (game-server/tests/vectors/battle-replay.txt, ghi qua TCP bởi battle_replay_tcp.rs) qua đúng
    /// đường của client Online: PacketRouter → RemoteBattleSession → RemoteBattleSource → BattleController/BattleFlow → BattleStage. Client gửi
    /// đúng nước server đã nhận; gói trả lời tới sau <c>latency</c> tick. Mỗi lần tới lượt mình: bàn của flow ra đúng CRC server gửi, hình
    /// trên bàn đúng từng viên. Mỗi lần server xếp lại bàn (lượt mình, lượt quái, kỹ năng): trạng thái 20 và biển "hết nước" hiện đủ
    /// 20 tick, rồi bàn mới là bàn server gửi; không có lần dựng lại bàn nào khác.
    /// </summary>
    public class BattleReplayTests
    {
        struct Line
        {
            public bool Up;
            public int Opcode;
            public byte[] Bytes;
        }

        GameObject _host;
        PacketRouter _router;
        RemoteBattleSource _src;
        BattleStage _stage;
        BattleController _ctl;
        byte[] _sent;
        int _sentOpcode;
        readonly List<(int at, Frame f)> _inbox = new List<(int, Frame)>();
        int _tick, _noMoves, _fills, _noticeTicks, _shortNotice, _clearTicks, _shortClear, _lastAt, _desyncs;
        bool _inNoMove;
        System.Random _jitterRng;

        static string FindFile()
        {
            string rel = Path.Combine("game-server", "tests", "vectors", "battle-replay.txt");
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Environment.CurrentDirectory })
                for (var dir = new DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    string path = Path.Combine(dir.FullName, rel);
                    if (File.Exists(path)) return path;
                }
            return null;
        }

        static List<Line> Load()
        {
            string path = FindFile();
            if (path == null) Assert.Fail("Không thấy game-server/tests/vectors/battle-replay.txt (chạy test trong repo)");
            var list = new List<Line>();
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split(' ');
                var bytes = new byte[p[2] == "-" ? 0 : p[2].Length / 2];
                for (int i = 0; i < bytes.Length; i++) bytes[i] = Convert.ToByte(p[2].Substring(i * 2, 2), 16);
                list.Add(new Line { Up = p[0] == "c2s", Opcode = int.Parse(p[1]), Bytes = bytes });
            }
            return list;
        }

        [TearDown]
        public void Close()
        {
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
        }

        void Open(List<Line> lines, ref int at)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _tick = _noMoves = _fills = _noticeTicks = _clearTicks = _lastAt = _desyncs = 0;
            _shortNotice = _shortClear = int.MaxValue;
            _inNoMove = false;
            _inbox.Clear();
            _host = new GameObject("Host", typeof(RectTransform));
            _router = new PacketRouter();
            var battle = new RemoteBattleSession(_router, (op, data) =>
            {
                _sentOpcode = op;
                _sent = data;
                return true;
            }, () => null);
            _src = new RemoteBattleSource(battle, null);
            BattleStart start = null;
            _src.Started += s => start = s;
            var look = new CharacterRecord { name = "test", level = 1, element = 1 };
            look.appearance.gender = 1;
            _src.Challenge(new BattleTarget { Spawn = 1, Name = "Lợn Rừng" }, look);
            Assert.IsTrue(lines[at].Up && lines[at].Opcode == Opcodes.C2S.Challenge);
            CollectionAssert.AreEqual(lines[at].Bytes, _sent, "Challenge");
            at++;
            for (; at < lines.Count && !lines[at].Up; at++) _router.Dispatch(new Frame(lines[at].Opcode, lines[at].Bytes));
            for (int i = 0; i < 10 && start == null; i++) _src.Tick();
            Assert.IsNotNull(start, "BattleStart");
            RectTransform root = UiKit.Node(_host.transform, "Stage");
            var rng = new System.Random(5);
            _stage = new BattleStage(root, start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, rng);
            _ctl = new BattleController(start, _src, _stage, rng);
            _ctl.Flow.Entered += s =>
            {
                if (s == BattleState.NoMove) _noMoves++;
                if (s == BattleState.Fill) _fills++;
            };
            _ctl.Flow.Desynced += (server, mine) => _desyncs++;
            _ctl.Begin();
        }

        bool NoticeShown()
        {
            Transform notice = _stage.Center.Find("Notice");
            return _stage.Notice.Kind == BattleBannerSpec.NoMove && notice.gameObject.activeInHierarchy &&
                   Array.Exists(notice.GetComponentsInChildren<Image>(), i => i.enabled && i.sprite != null && i.sprite == BattleArt.Load().Get(BattleViewSpec.NoMove));
        }

        float NoticeInk() => _stage.Center.Find("Notice/Image Root").GetComponent<CanvasGroup>().alpha;

        void Tick()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _tick++;
            for (int i = 0; i < _inbox.Count; i++)
            {
                if (_inbox[i].at > _tick) continue;
                Frame f = _inbox[i].f;
                _inbox.RemoveAt(i--);
                _router.Dispatch(f);
            }
            _ctl.Step();
            _ctl.Present(0);
            bool now = _ctl.Flow.State == BattleState.NoMove;
            if (now && !_inNoMove) _noticeTicks = _clearTicks = 0;
            if (_inNoMove && !now)
            {
                _shortNotice = Math.Min(_shortNotice, _noticeTicks);
                _shortClear = Math.Min(_shortClear, _clearTicks);
            }
            if (now && NoticeShown())
            {
                _noticeTicks++;
                if (NoticeInk() >= 0.99f) _clearTicks++;
            }
            _inNoMove = now;
        }

        bool Until(Func<BattleFlow, bool> done, int max = 4000)
        {
            for (int i = 0; i < max && !done(_ctl.Flow); i++) Tick();
            return done(_ctl.Flow);
        }

        void SameBoard(uint crc, int turn)
        {
            Board b = _ctl.Flow.Board;
            Assert.AreEqual(crc, BoardHash.Crc32(b), $"lượt {turn}: bàn của client lệch bàn server\n{b}");
            for (int i = 0; i < b.Cells.Length; i++)
                Assert.AreEqual(b[i], _stage.Board.CodeAt(i), $"lượt {turn}: ô {i} trên màn khác bàn của flow");
        }

        [TestCase(1, 0)]
        [TestCase(7, 0)]
        [TestCase(30, 0)]
        [TestCase(2, 40)]
        [TestCase(3, 25)]
        public void A_real_server_battle_replays_with_the_server_board_and_a_no_move_notice_on_every_reshuffle(int latency, int jitter)
        {
            _jitterRng = new System.Random(latency * 100 + jitter);
            List<Line> lines = Load();
            int at = 0;
            Open(lines, ref at);
            int reshuffles = 0, castShuffles = 0, mobShuffles = 0, turns = 0;
            uint crc = BoardHash.Crc32(_ctl.Flow.Board);
            var boards = new List<short[]>();
            _ctl.Flow.Entered += s =>
            {
                if (s == BattleState.NoMove) boards.Add((short[])_ctl.Flow.Board.Cells.Clone());
            };
            var expected = new List<short[]>();
            while (at < lines.Count && lines[at].Opcode != Opcodes.C2S.Flee)
            {
                Line up = lines[at++];
                Assert.AreEqual(Opcodes.C2S.BattleMove, up.Opcode);
                Assert.IsTrue(Until(f => f.AcceptsInput), $"lượt {turns}: không tới lượt mình (trạng thái {_ctl.Flow.State})");
                SameBoard(crc, turns);
                Move m = BattleMessages.BattleMove(up.Bytes);
                _sent = null;
                Assert.IsTrue(_ctl.Flow.TryMove(m), $"lượt {turns}: client không nhận nước {m}");
                Assert.AreEqual(Opcodes.C2S.BattleMove, _sentOpcode, $"lượt {turns}: client coi {m} là nước sai");
                CollectionAssert.AreEqual(up.Bytes, _sent, $"lượt {turns}: nước gửi đi");
                for (; at < lines.Count && !lines[at].Up; at++)
                {
                    Line down = lines[at];
                    _lastAt = Math.Max(_lastAt, _tick + latency + _jitterRng.Next(jitter + 1));
                    _inbox.Add((_lastAt, new Frame(down.Opcode, down.Bytes)));
                    BattleOutcomeInfo o = down.Opcode == Opcodes.S2C.BattleTurn ? BattleMessages.Turn(down.Bytes)
                        : down.Opcode == Opcodes.S2C.BattleCast ? (BattleOutcomeInfo)BattleMessages.Cast(down.Bytes) : null;
                    if (o == null) continue;
                    crc = o.Crc;
                    if (o.Reshuffled == null) continue;
                    reshuffles++;
                    expected.Add(o.Reshuffled);
                    if (o is BattleCastInfo) castShuffles++;
                    else if (o.Side == 1) mobShuffles++;
                }
                turns++;
            }
            Assert.IsTrue(Until(f => f.AcceptsInput), "lượt cuối");
            SameBoard(crc, turns);
            Assert.GreaterOrEqual(castShuffles, 1, "trận ghi lại có xếp lại bàn sau kỹ năng");
            Assert.GreaterOrEqual(mobShuffles, 1, "trận ghi lại có xếp lại bàn sau lượt quái");
            Assert.AreEqual(reshuffles, _noMoves, "mỗi lần server xếp lại bàn là một lần trạng thái 20");
            Assert.AreEqual(1 + reshuffles, _fills, "bàn chỉ dựng lại (trạng thái 0) lúc mở trận và sau trạng thái 20");
            Assert.GreaterOrEqual(_shortNotice, BattleBannerSpec.NoMoveTicks - 1, "biển hết nước hiện đủ sqmx.p86 O.a(4, 20)");
            Assert.GreaterOrEqual(_shortClear, BattleBannerSpec.NoMoveTicks - (int)BattleBannerSpec.FadeInTicks - (int)BattleBannerSpec.FadeOutTicks,
                "biển hết nước rõ hẳn (độ đục 1) giữa hiện dần 3 tick và mờ dần 6 tick");
            for (int i = 0; i < expected.Count; i++) CollectionAssert.AreEqual(expected[i], boards[i], $"bàn xếp lại thứ {i}");
            Assert.AreEqual(0, _desyncs, "không lần nào CRC của client khác CRC server");
            Debug.Log($"[replay latency {latency} jitter {jitter}] {turns} lượt, {reshuffles} lần xếp lại ({mobShuffles} lượt quái, {castShuffles} kỹ năng), {_tick} tick");
        }

        [Test]
        public void A_board_that_differs_from_the_server_crc_is_reported()
        {
            List<Line> lines = Load();
            int first = lines.FindIndex(l => !l.Up && l.Opcode == Opcodes.S2C.BattleTurn && BattleMessages.Turn(l.Bytes).Side == 0);
            byte[] bad = (byte[])lines[first].Bytes.Clone();
            bad[bad.Length - 5] ^= 0xff;
            lines[first] = new Line { Up = false, Opcode = lines[first].Opcode, Bytes = bad };
            int at = 0;
            Open(lines, ref at);
            for (int turn = 0; turn < 2; turn++)
            {
                Line up = lines[at++];
                Assert.IsTrue(Until(f => f.AcceptsInput));
                Assert.IsTrue(_ctl.Flow.TryMove(BattleMessages.BattleMove(up.Bytes)));
                for (; !lines[at].Up; at++) _inbox.Add((_tick + 1, new Frame(lines[at].Opcode, lines[at].Bytes)));
            }
            Assert.IsTrue(Until(f => f.AcceptsInput));
            Assert.AreEqual(1, _desyncs, "đúng nước có CRC sai");
        }
    }
}
