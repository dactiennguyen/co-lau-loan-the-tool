using System;
using System.Collections.Generic;
using System.Threading;
using Games.Core.Auth;
using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Tua các lượt dồn lại lúc game ở nền (<see cref="BattleController.CatchUp"/>): cùng bàn, cùng máu như diễn bình thường, chỉ nhanh
    /// hơn. docs/app/battle-screen.md#tua-các-lượt-dồn
    /// </summary>
    public class BattleCatchUpTests
    {
        /// <summary>Trận giả báo là đang dồn lượt cho tới khi quái đã đi <see cref="BehindMobMoves"/> nước.</summary>
        sealed class PiledSource : IBattleSource
        {
            readonly OfflineBattleSource _inner;
            public int BehindMobMoves, MobMoves;
            /// <summary>Âm thanh đã tắt ở mọi kết quả quái lúc tua, và đã bật ở mọi kết quả khác.</summary>
            public bool SoundRight = true;

            public PiledSource(OfflineBattleSource inner)
            {
                _inner = inner;
                _inner.Started += s => Started?.Invoke(s);
                _inner.Turn += t => Turn?.Invoke(t);
                _inner.Moved += r =>
                {
                    SoundRight &= BattleSound.Quiet == Behind;
                    if (r.Side == 1) MobMoves++;
                    Moved?.Invoke(r);
                };
            }

            public event Action<BattleStart> Started;
            public event Action<bool> Turn;
            public event Action<MoveResult> Moved;
            public event Action<string> Rejected { add { } remove { } }
            public event Action TurnLost { add { } remove { } }
            public event Action<string, int> Heard { add { } remove { } }

            public bool Behind => MobMoves < BehindMobMoves;
            public void Challenge(BattleTarget target, CharacterRecord player) => _inner.Challenge(target, player);
            public void Join() => _inner.Join();
            public bool Swap(Move move) => _inner.Swap(move);
            public bool UseSkill(int skill) => _inner.UseSkill(skill);
            public bool UseItem(int slot) => _inner.UseItem(slot);
            public void Say(string text) { }
            public void RequestMobMove() => _inner.RequestMobMove();
            public void Surrender() => _inner.Surrender();
            public void StopAuto(int first, int second) { }
            public void Tick() => _inner.Tick();
        }

        GameObject _host;
        bool _buff;

        [SetUp]
        public void SetUp()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
        }

        [TearDown]
        public void TearDown()
        {
            OfflineBattle.BuffPlayer = _buff;
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
        }

        (BattleController, BattleStage) Open(BattleStart start, IBattleSource source, CharacterRecord look)
        {
            // Hiệu ứng trận gọi Object.Destroy, EditMode in lỗi. Đặt trong thân test: đặt ở SetUp thì test vẫn hỏng.
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            _host = new GameObject("Host", typeof(RectTransform));
            var rng = new System.Random(5);
            var stage = new BattleStage(UiKit.Node(_host.transform, "Stage"), start, look, null, 1068, 500, BattleLayoutSpec.BoardScaleDefault, rng);
            var ctl = new BattleController(start, source, stage, rng);
            ctl.Begin();
            return (ctl, stage);
        }

        /// <summary>Bỏ lượt mãi tới khi quái đi <paramref name="moves"/> nước và trả lượt; trả (bàn, máu hai bên, số khung đã dùng).</summary>
        (string board, int me, int mob, int frames, PiledSource source) Idle(int seed, int moves, bool piled)
        {
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            look.appearance.gender = 1;
            var source = new PiledSource(new OfflineBattleSource { Seed = seed }) { BehindMobMoves = piled ? moves : 0 };
            BattleStart start = null;
            source.Started += s => start = s;
            source.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) source.Tick();
            Assert.IsNotNull(start);
            // Đủ máu để không thua giữa chừng.
            start.Player.Hp = start.Player.HpMax = 1_000_000;
            (BattleController ctl, BattleStage stage) = Open(start, source, look);
            int frames = 0;
            for (; frames < 20000 && !(source.MobMoves >= moves && ctl.Flow.AcceptsInput); frames++)
            {
                if (ctl.CatchUp(BattleViewSpec.CatchUp.MaxSteps, 1000) == 0) ctl.Step();
                ctl.Present(0);
            }
            Assert.IsTrue(ctl.Flow.AcceptsInput, $"kẹt ở {ctl.Flow.State}");
            for (int i = 0; i < ctl.Flow.Board.Cells.Length; i++)
                Assert.AreEqual(ctl.Flow.Board[i], stage.Board.CodeAt(i), $"ô {i} trên màn khác bàn");
            return (string.Join(",", ctl.Flow.Board.Cells), start.Player.Hp, start.Opponent.Hp, frames, source);
        }

        [TestCase(7)]
        [TestCase(11)]
        [TestCase(23)]
        public void Fast_forward_ends_on_the_same_board_and_health_as_normal_speed(int seed)
        {
            var slow = Idle(seed, 6, false);
            var fast = Idle(seed, 6, true);
            Assert.AreEqual(slow.source.MobMoves, fast.source.MobMoves);
            Assert.AreEqual(slow.board, fast.board);
            Assert.AreEqual((slow.me, slow.mob), (fast.me, fast.mob));
            Assert.Less(fast.frames * 5, slow.frames, "nhanh hơn hẳn");
            Assert.IsTrue(fast.source.SoundRight && slow.source.SoundRight, "chỉ lúc tua mới tắt tiếng");
            Assert.IsFalse(BattleSound.Quiet);
        }

        [Test]
        public void Nothing_runs_when_no_turn_is_waiting()
        {
            var look = new CharacterRecord { name = "test", level = 15, element = 1 };
            var source = new PiledSource(new OfflineBattleSource { Seed = 7 });
            BattleStart start = null;
            source.Started += s => start = s;
            source.Challenge(BattlePoses.Target(), look);
            for (int i = 0; i < 1000 && start == null; i++) source.Tick();
            (BattleController ctl, BattleStage stage) = Open(start, source, look);
            int steps = stage.Steps;
            Assert.AreEqual(0, ctl.CatchUp());
            Assert.AreEqual(steps, stage.Steps);
            source.BehindMobMoves = 99;
            Assert.AreEqual(3, ctl.CatchUp(3, 1000), "không quá số tick cho phép");
            Assert.AreEqual(1, ctl.CatchUp(400, 0), "hết giờ của khung thì nghỉ, vẫn đi ít nhất một tick");
        }

        /// <summary>
        /// Server thật (<c>turn_secs</c> ≤ 5): game đứng qua nhiều lần hết giờ rồi chạy lại, đúng đường của màn trận. Mỗi lần tới lượt
        /// mình, bàn đúng CRC server và máu đúng gói cuối.
        /// </summary>
        [Test]
        public void A_game_that_slept_through_many_turns_catches_up_with_a_real_server()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var character = new RemoteCharacter(net);
                var session = new RemoteBattleSession(net, () => character.Info);
                var source = new RemoteBattleSource(session, character);
                var auth = new RemoteAuthService(net, "s1");
                uint crc = 0;
                int skips = 0, mobTurns = 0, me = -1;
                void Saw(BattleOutcomeInfo o)
                {
                    crc = o.Crc;
                    if (o.Side == 1) mobTurns++;
                    foreach (UnitChange u in BattleWireMapper.Result(o).Units)
                        if (u.Id == BattleWireMapper.PlayerId && u.Hp != UnitChange.Same) me = u.Hp;
                }
                net.Router.On(Opcodes.S2C.BattleTurn, f => Saw(BattleMessages.Turn(f.Payload)));
                net.Router.On(Opcodes.S2C.BattleCast, f => Saw(BattleMessages.Cast(f.Payload)));
                net.Router.On(Opcodes.S2C.BattleSkip, f => skips++);
                NetKit.NewCharacterInGame(net, auth);
                NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && character.Info != null, "Map, Mobs, CharacterInfo");
                MobInfo mob = NetBattleTests.WalkToNearestMob(net, world);
                BattleStart start = null;
                source.Started += s => start = s;
                var look = new CharacterRecord { name = "test", level = 1, element = 1 };
                source.Challenge(new BattleTarget { Spawn = mob.Spawn, Name = "mob" }, look);
                NetKit.Until(net, () =>
                {
                    source.Tick();
                    return start != null;
                }, "BattleStart");
                if (start.TurnSeconds > 5) Assert.Ignore($"server có turn_secs = {start.TurnSeconds}: cần ≤ 5 để thử game đứng");
                (BattleController ctl, _) = Open(start, source, look);
                int desyncs = 0;
                ctl.Flow.Desynced += (_, __) => desyncs++;
                for (int round = 0; round < 2; round++)
                {
                    NetKit.Until(net, () =>
                    {
                        if (ctl.CatchUp() == 0) ctl.Step();
                        return ctl.Flow.AcceptsInput || ctl.Flow.Ended;
                    }, "lượt mình", 30);
                    if (ctl.Flow.Ended) break;
                    int skipped = skips;
                    Thread.Sleep((start.TurnSeconds * 4 + 1) * 1000);
                    net.Pump();
                    Assert.GreaterOrEqual(skips - skipped, 3, "server đã bỏ nhiều lượt");
                    Assert.IsTrue(session.Behind);
                    var watch = System.Diagnostics.Stopwatch.StartNew();
                    int frames = 0, steps = 0, all = mobTurns;
                    while (session.Behind && frames < 2000)
                    {
                        steps += ctl.CatchUp();
                        frames++;
                    }
                    Assert.IsFalse(session.Behind);
                    Debug.Log($"[tua] {skips - skipped} lần hết giờ: {steps} tick trong {frames} khung, {watch.ElapsedMilliseconds} ms");
                    for (int i = 0; i < 400 && !ctl.Flow.AcceptsInput && !ctl.Flow.Ended; i++) ctl.Step();
                    if (ctl.Flow.Ended) break;
                    Assert.IsTrue(ctl.Flow.AcceptsInput, $"kẹt ở {ctl.Flow.State}");
                    Assert.AreEqual(all, mobTurns, "không đọc thêm gói nào trong lúc tua");
                    Assert.AreEqual(crc, BoardHash.Crc32(ctl.Flow.Board), "bàn server");
                    if (me >= 0) Assert.AreEqual(me, start.Player.Hp, "máu server");
                }
                Assert.AreEqual(0, desyncs);
                source.Surrender();
            }
        }
    }
}
