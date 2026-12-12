using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Net;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>docs/app/battle-screen.md#kết-quả-tới-lúc-hộp-vs-còn-hiện</summary>
    public class BattleJoinTests
    {
        GameObject _host;
        readonly System.Random _rng = new System.Random(5);

        [SetUp]
        public void Open()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(_host);

        static PacketWriter Side(PacketWriter w) => w.U32(100).U32(100).U32(0).U32(100).U32(0).U8(0);

        static byte[] StartBody(Board b)
        {
            var cells = new byte[b.Cells.Length];
            for (int i = 0; i < cells.Length; i++) cells[i] = (byte)b.Cells[i];
            return Side(Side(new PacketWriter().U32(1).U32(1).Str("Gà Điên").U16(1).U8(1).U32(0))).U8(30).U8(0).Raw(cells).U8(0).ToArray();
        }

        [Test]
        public void A_turn_skipped_while_the_vs_box_shows_is_not_followed_by_a_stale_first_turn()
        {
            var router = new PacketRouter();
            var src = new RemoteBattleSource(new RemoteBattleSession(router, (op, data) => true, () => null), null);
            BattleStart start = null;
            src.Started += s => start = s;
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            src.Challenge(new BattleTarget { Spawn = 1, Name = "Gà Điên" }, look);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, StartBody(Rules.NewBoard(new RandomRefill(_rng)))));
            for (int i = 0; i < 10 && start == null; i++) src.Tick();
            Assert.IsNotNull(start);
            // Hộp VS còn hiện quá giờ lượt (app ở nền): server bỏ lượt của mình, lượt sang quái.
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            for (int i = 0; i < 10; i++) src.Tick();

            RectTransform root = UiKit.Node(_host.transform, "Stage");
            var stage = new BattleStage(root, start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, _rng);
            var ctl = new BattleController(start, src, stage, _rng);
            var turns = new System.Collections.Generic.List<bool>();
            src.Turn += turns.Add;
            ctl.Begin();
            for (int i = 0; i < 300; i++)
            {
                ctl.Step();
                ctl.Present(0);
            }
            CollectionAssert.AreEqual(new[] { false }, turns, "chỉ lượt quái; trước đây thêm lượt đầu (của mình) cũ sau nó");
            Assert.AreEqual(1, ctl.Flow.Side);
            Assert.IsFalse(ctl.Flow.AcceptsInput);
        }

        [Test]
        public void A_battle_end_that_arrives_while_the_vs_box_shows_still_ends_the_battle_after_joining()
        {
            var router = new PacketRouter();
            var src = new RemoteBattleSource(new RemoteBattleSession(router, (op, data) => true, () => null), null);
            BattleStart start = null;
            src.Started += s => start = s;
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            src.Challenge(new BattleTarget { Spawn = 1, Name = "Gà Điên" }, look);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, StartBody(Rules.NewBoard(new RandomRefill(_rng)))));
            for (int i = 0; i < 10 && start == null; i++) src.Tick();
            Assert.IsNotNull(start);
            // Hộp VS còn hiện (chưa có màn trận): server hết trận (boss chết, chạy, bị đá khỏi trận).
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, NetVectorTests.Bytes("s2c BattleEnd(fled)")));
            for (int i = 0; i < 10; i++) src.Tick();

            RectTransform root = UiKit.Node(_host.transform, "Stage");
            var stage = new BattleStage(root, start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, _rng);
            var ctl = new BattleController(start, src, stage, _rng);
            bool left = false;
            ctl.Left += () => left = true;
            ctl.Begin();
            for (int i = 0; i < 1000 && !left; i++)
            {
                ctl.Step();
                ctl.Present(0);
            }
            Assert.IsTrue(ctl.Flow.Ended, "trước đây: kết quả hết trận mất, màn trận chờ mãi");
            Assert.IsTrue(left);
        }
    }
}
