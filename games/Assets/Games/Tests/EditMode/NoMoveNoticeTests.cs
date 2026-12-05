using System;
using System.Collections.Generic;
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
    public class NoMoveNoticeTests
    {
        GameObject _host;
        PacketRouter _router;
        RemoteBattleSource _src;
        BattleStage _stage;
        BattleController _ctl;
        readonly System.Random _rng = new System.Random(11);

        [SetUp]
        public void Open()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
            _router = new PacketRouter();
            var battle = new RemoteBattleSession(_router, (op, data) => true, () => null);
            _src = new RemoteBattleSource(battle, null);
            BattleStart start = null;
            _src.Started += s => start = s;
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            look.appearance.gender = 1;
            _src.Challenge(new BattleTarget { Spawn = 1, Name = "Gà Điên" }, look);
            _router.Dispatch(new Frame(Opcodes.S2C.BattleStart, StartBody(Rules.NewBoard(new RandomRefill(_rng)))));
            for (int i = 0; i < 10 && start == null; i++) _src.Tick();
            Assert.IsNotNull(start);
            RectTransform root = UiKit.Node(_host.transform, "Stage");
            _stage = new BattleStage(root, start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, _rng);
            _ctl = new BattleController(start, _src, _stage, _rng);
            _ctl.Begin();
        }

        [TearDown]
        public void Close() => UnityEngine.Object.DestroyImmediate(_host);

        static PacketWriter Side(PacketWriter w) => w.U32(100).U32(100).U32(0).U32(100).U32(0).U8(0);

        static byte[] StartBody(Board b) =>
            Side(Side(new PacketWriter().U32(1).U32(1).Str("Gà Điên").U16(1).U8(1).U32(0))).U8(30).U8(0).Raw(Cells(b)).U8(0).ToArray();

        static byte[] Cells(Board b)
        {
            var v = new byte[b.Cells.Length];
            for (int i = 0; i < v.Length; i++) v[i] = (byte)b.Cells[i];
            return v;
        }

        sealed class Recorder : IRefill
        {
            readonly IRefill _inner;
            public readonly List<short> Drawn = new List<short>();
            public Recorder(IRefill inner) => _inner = inner;
            public short Next() { short v = _inner.Next(); Drawn.Add(v); return v; }
        }

        byte[] TurnBody(Board server, Move m, Board shuffled)
        {
            var rec = new Recorder(new RandomRefill(_rng));
            server.Swap(m);
            Rules.Settle(server, rec);
            var w = new PacketWriter().U8(0).U8(m.R1).U8(m.C1).U8(m.R2).U8(m.C2).U16(rec.Drawn.Count);
            foreach (short v in rec.Drawn) w.U8((byte)v);
            for (int i = 0; i < BattleMessages.Kinds; i++) w.U16(0);
            w.U32(0).U8(0).U8(0).U8(0).U32(0).U32(0).U8(0).U8(0);
            Side(Side(w)).U8(1).U8(1).Raw(Cells(shuffled));
            return w.U32(BoardHash.Crc32(shuffled)).U32(1).ToArray();
        }

        void Tick(int n = 1)
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            for (int i = 0; i < n; i++)
            {
                _ctl.Step();
                _ctl.Present(0);
            }
        }

        bool Until(Func<BattleFlow, bool> done, int max = 2000)
        {
            for (int i = 0; i < max && !done(_ctl.Flow); i++) Tick();
            return done(_ctl.Flow);
        }

        bool NoticeShown(Transform notice) =>
            notice.gameObject.activeInHierarchy && Array.Exists(notice.GetComponentsInChildren<Image>(), i => i.enabled && i.sprite != null && i.sprite == BattleArt.Load().Get(BattleViewSpec.NoMove));

        [Test]
        public void A_reshuffled_board_from_the_server_shows_the_no_move_notice_for_20_ticks_then_clears_and_drops_the_new_board()
        {
            Assert.IsTrue(Until(f => f.AcceptsInput));
            Board server = _ctl.Flow.Board.Clone();
            Move m = Rules.LegalMoves(server)[0];
            Board shuffled = Rules.NewBoard(new RandomRefill(_rng));
            Assert.IsTrue(_ctl.Flow.TryMove(m));
            _router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, TurnBody(server, m, shuffled)));
            Assert.IsTrue(Until(f => f.State == BattleState.NoMove), "trạng thái 20");
            Transform notice = _stage.Center.Find("Notice");
            Assert.AreEqual(BattleBannerSpec.NoMove, _stage.Notice.Kind);
            for (int t = 0; t < BattleBannerSpec.NoMoveTicks - 1; t++)
            {
                Assert.IsTrue(NoticeShown(notice), "tick " + t + ": sqmx.p86 O.a(4, 20)");
                Tick();
            }
            Assert.IsTrue(Until(f => f.State == BattleState.NewBoard), "20 → 10");
            Assert.IsTrue(Until(f => f.State == BattleState.Fill), "10 → 0");
            CollectionAssert.AreEqual(shuffled.Cells, _ctl.Flow.Board.Cells);
        }
    }
}
