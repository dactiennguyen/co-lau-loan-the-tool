using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Match3;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Trận chế độ Online (bước 4): <see cref="RemoteBattleSession"/> chạy cùng đúng <see cref="BattleFlow"/> của client (sân khấu giả, không
    /// hoạt cảnh). Ca không cần server: chuỗi gói vector của server qua bộ định tuyến, kiểm thứ tự sự kiện (lượt quái chỉ nhả khi client
    /// hỏi, lượt cuối chờ BattleEnd, nước bị từ chối trả lượt lại). Ca server thật (<c>GAME_SERVER_URI</c>): đi bộ tới con quái gần nhất,
    /// thách đấu, đánh tới hết trận; mỗi lượt của mình bàn client phải có đúng CRC server gửi.
    /// </summary>
    public class NetBattleTests
    {
        /// <summary>Sân khấu giả: không vẽ gì, gửi nước qua <see cref="RemoteBattleSession"/>, đếm lời hỏi lượt quái.</summary>
        sealed class Stage : RemoteFakeStage
        {
            public int MobRequests, Applied;
            public bool? Ended;
            public MoveResult LastApplied;

            public Stage(RemoteBattleSession battle) : base(battle) { }

            public override void ApplyUnits(MoveResult result)
            {
                Applied++;
                LastApplied = result;
            }

            public override void TakeEnd(bool won) => Ended = won;

            public override void RequestMobMove()
            {
                MobRequests++;
                base.RequestMobMove();
            }
        }

        /// <summary>Server cũ, chưa có gói Refused: lời từ chối đoán theo Notice và hạn chờ.</summary>
        const int OldServer = Opcodes.RefusedProtocol - 1;

        /// <param name="protocol">Số giao thức đã bắt tay; mặc định là bản mới nhất (server báo từ chối bằng Refused).</param>
        static (RemoteBattleSession battle, PacketRouter router, List<(int op, byte[] payload)> sent) Fake(int protocol = Opcodes.ProtocolVersion)
        {
            var router = new PacketRouter();
            var sent = new List<(int, byte[])>();
            var battle = new RemoteBattleSession(router, (op, p) =>
            {
                sent.Add((op, p));
                return true;
            }, () => new CharacterInfo { Exp = 5, ExpNext = 100, Hp = 60, MaxHp = 80, GoldBar = 9995, GoldBarCap = 10_000, Character = new CharacterBlock { Level = 1 } },
                () => protocol);
            return (battle, router, sent);
        }

        static Frame Notice(string text) => new Frame(Opcodes.S2C.Notice, new PacketWriter().Str(text).ToArray());
        static Frame Refused(int opcode) => new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(opcode));

        static void Tick(RemoteBattleSession b, BattleFlow f, int n)
        {
            for (int i = 0; i < n; i++)
            {
                b.Tick();
                f?.Tick();
            }
        }

        static byte[] Vec(string name) => NetVectorTests.Bytes(name);

        /// <summary>
        /// Trận tính giờ (BattleStart kiểu 1: Bạch Hổ, Luyện Ngục; game-server/docs/rules/battle.md#trận-tính-giờ): đòn theo giờ của quái
        /// (BattleBlow) trừ máu ngay, không đổi lượt, đồng hồ đếm tới đòn kế; tới cả khi nước của mình đang chờ; bình không trao lượt; đòn
        /// hết HP kết thúc trận thua sau BattleEnd.
        /// </summary>
        [Test]
        public void Timed_battle_blows_keep_the_turn_and_end_the_battle()
        {
            BattleBlowInfo blow = BattleMessages.Blow(Vec("s2c BattleBlow"));
            Assert.AreEqual((7u, false, false, 0, 27), (blow.Damage, blow.Missed, blow.Crit, blow.Next, blow.NextSeconds));
            Assert.AreEqual((0x35u, 0x50u), (blow.Player.Hp, blow.Player.MaxHp));
            BattleBlowInfo last = BattleMessages.Blow(Vec("s2c BattleBlow(end)"));
            Assert.AreEqual((0u, BattleOutcomeInfo.Over, 0), (last.Player.Hp, last.Next, last.NextSeconds));

            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            Assert.AreEqual(BattleFlowSpec.TimedKind, start.Kind, "vector BattleStart là trận kiểu 1");

            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            Assert.IsTrue(flow.Timed);
            var turns = new List<bool>();
            battle.Turn += mine =>
            {
                turns.Add(mine);
                flow.OnTurn(mine);
            };
            battle.Moved += flow.OnResult;
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);

            // Đòn theo giờ lúc đang nhận nước: máu trừ, vẫn lượt mình, đồng hồ đếm lại 27 s.
            router.Dispatch(new Frame(Opcodes.S2C.BattleBlow, Vec("s2c BattleBlow")));
            Tick(battle, flow, 2);
            Assert.AreEqual(1, stage.Applied);
            Assert.AreEqual(0, stage.MobRequests, "quái không đi viên");
            Assert.IsTrue(flow.AcceptsInput);
            Assert.AreEqual(0, flow.Side);
            Assert.AreEqual(27 * BattleFlowSpec.SecondMs, flow.TurnMs);
            Assert.Greater(flow.TurnRemainingMs, 26 * BattleFlowSpec.SecondMs);

            // Bình trong trận tính giờ: lượt vẫn là của mình.
            Assert.IsTrue(flow.TryItem(0));
            router.Dispatch(new Frame(Opcodes.S2C.BattleItem, Vec("s2c BattleItem")));
            Tick(battle, flow, 200);
            Assert.AreEqual(true, turns.Last(), "bình không trao lượt cho quái");
            Assert.IsTrue(flow.AcceptsInput);

            // Đòn hết HP khi nước của mình đang chờ: nước đổi lại, trận thua sau BattleEnd.
            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.IsTrue(flow.TryMove(mv));
            Assert.Greater(flow.BlowElapsedMs, BattleFlowSpec.SecondMs);
            int clock = flow.TurnElapsedMs;
            router.Dispatch(new Frame(Opcodes.S2C.BattleBlow, Vec("s2c BattleBlow(end)")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd(fled)")));
            for (int i = 0; i < 400 && !flow.Ended; i++) Tick(battle, flow, 1);
            Assert.IsTrue(flow.Ended);
            Assert.Less(flow.BlowElapsedMs, BattleFlowSpec.SecondMs, "đòn hết trận cũng đặt lại thanh thời gian lúc quái chém (w69)");
            Assert.Greater(flow.TurnElapsedMs, clock, "đồng hồ số không bị đặt lại");
            Tick(battle, flow, 600);
            Assert.IsTrue(flow.Ended);
            Assert.IsFalse(flow.Won);
            Assert.AreEqual(false, stage.Ended, "thua");
            Assert.AreEqual(0, stage.MobRequests);
        }

        /// <summary>
        /// game-server/docs/rules/battle.md#thêm-lượt: bình tốn một lượt. Sau nước được hai lượt thêm còn một lượt thêm: bình thứ nhất vẫn
        /// là lượt mình, bình thứ hai hết lượt thêm thì chuyển lượt cho quái (BattleItem không có byte bên đi tiếp, RemoteBattleSession tự đếm).
        /// </summary>
        [Test]
        public void A_potion_spends_one_turn_and_keeps_the_extra_ones()
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            var turns = new List<bool>();
            battle.Turn += turns.Add;
            Assert.IsTrue(battle.Challenge(1));
            byte[] start = (byte[])Vec("s2c BattleStart").Clone(); // bản chép: Vec dùng chung mảng
            start[start.Length - 1] = 0; // trận theo lượt (byte cuối là kiểu trận)
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, start));
            Tick(battle, null, 1);
            battle.Join();
            Tick(battle, null, 5);
            turns.Clear();

            // Đuôi BattleTurn không xếp lại bàn: bên đi tiếp, cờ xếp lại, CRC, seq (10 byte); trước đó hai khối 21 byte, cờ hồi sinh và lượt thêm.
            byte[] turn = (byte[])Vec("s2c BattleTurn").Clone();
            turn[turn.Length - 10 - 2 * 21 - 2] = 2;
            turn[turn.Length - 10] = 0;
            BattleTurnInfo t = BattleMessages.Turn(turn);
            Assert.AreEqual((0, 2, 0), (t.Side, t.ExtraTurns, t.Next));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, turn));
            Tick(battle, null, 5);
            CollectionAssert.AreEqual(new[] { true }, turns, "nước được thêm lượt: đi tiếp");

            Assert.IsTrue(battle.UseItem(0));
            router.Dispatch(new Frame(Opcodes.S2C.BattleItem, Vec("s2c BattleItem")));
            Tick(battle, null, 5);
            CollectionAssert.AreEqual(new[] { true, true }, turns, "còn một lượt thêm: bình không trao lượt");

            Assert.IsTrue(battle.UseItem(0));
            router.Dispatch(new Frame(Opcodes.S2C.BattleItem, Vec("s2c BattleItem")));
            Tick(battle, null, 5);
            CollectionAssert.AreEqual(new[] { true, true, false }, turns, "hết lượt thêm: bình chuyển lượt cho quái");
        }

        /// <summary>
        /// Đòn theo giờ tới sau kết quả nước của mình (cùng tick hay lúc nước còn đang diễn): áp sau nước đó, vì kết quả nước mang HP
        /// tuyệt đối từ trước đòn; HP cuối là của đòn.
        /// </summary>
        [TestCase(0)]
        [TestCase(3)]
        public void A_blow_after_my_move_lands_after_the_move(int gap)
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);

            Assert.IsTrue(flow.TryMove(BattleMessages.BattleMove(Vec("c2s BattleMove"))));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            Tick(battle, flow, gap);
            router.Dispatch(new Frame(Opcodes.S2C.BattleBlow, Vec("s2c BattleBlow")));
            Tick(battle, flow, 600);
            Assert.AreEqual(2, stage.Applied, "nước rồi đòn");
            Assert.IsTrue(stage.LastApplied.Blow, "HP cuối là của đòn, không bị kết quả nước cũ hơn ghi đè");
            Assert.AreEqual(27 * BattleFlowSpec.SecondMs, flow.TurnMs);
        }

        // docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời
        [Test]
        public void A_move_with_no_answer_at_all_is_dropped_after_the_answer_wait_and_the_turn_comes_back()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            int rejects = 0;
            battle.Rejected += _ =>
            {
                rejects++;
                flow.Reject();
            };
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);
            Assert.IsTrue(flow.TryMove(BattleMessages.BattleMove(Vec("c2s BattleMove"))));
            // Gói trả lời mất: không kết quả, không Notice, không BattleSkip.
            Tick(battle, flow, RemoteBattleSpec.AnswerWaitTicks - 5);
            Assert.AreEqual(0, rejects, "còn trong hạn chờ");
            Assert.IsFalse(flow.AcceptsInput);
            Tick(battle, flow, 100);
            Assert.AreEqual(1, rejects, "quá hạn: như bị từ chối");
            Assert.IsTrue(flow.AcceptsInput, "nước đổi lại, lại tới lượt mình");
            Assert.IsTrue(flow.TryMove(BattleMessages.BattleMove(Vec("c2s BattleMove"))), "gửi lại được");
        }

        [TestCase(OldServer)]
        [TestCase(Opcodes.ProtocolVersion)]
        public void Vector_battle_runs_through_the_client_flow_in_order(int protocol)
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake(protocol);
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            Assert.IsTrue(battle.Challenge(1));
            Assert.AreEqual(Opcodes.C2S.Challenge, sent.Last().op);
            CollectionAssert.AreEqual(BattleMessages.Challenge(1), sent.Last().payload);
            Assert.IsFalse(battle.Challenge(2), "đang chờ thì không thách con khác");

            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            Assert.IsNotNull(start);

            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            var turns = new List<bool>();
            battle.Turn += mine =>
            {
                turns.Add(mine);
                flow.OnTurn(mine);
            };
            battle.Moved += flow.OnResult;
            int rejects = 0;
            battle.Rejected += _ =>
            {
                rejects++;
                flow.Reject();
            };
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput, "lượt đầu của mình");

            // Nước của mình: server trả lượt mình rồi lượt quái liền một mạch.
            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.IsTrue(flow.TryMove(mv));
            CollectionAssert.AreEqual(BattleMessages.BattleMove(mv, 0), sent.Last().payload);
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            Tick(battle, flow, 600);
            Assert.GreaterOrEqual(stage.MobRequests, 1, "client hỏi lượt quái");
            Assert.AreEqual(2, stage.Applied, "kết quả lượt mình và lượt quái");
            Assert.AreEqual(BattleMessages.Turn(Vec("s2c BattleTurn(mob)")).Crc, BoardHash.Crc32(flow.Board), "bàn client = bàn server sau lượt quái");
            Assert.AreEqual(new[] { true, false, true }, turns.ToArray(), "lượt đầu, sang quái, rồi về mình (theo byte bên đi tiếp)");
            Assert.IsTrue(flow.AcceptsInput);

            // Server từ chối: client trả lượt lại, không treo.
            Assert.IsTrue(flow.TryCast(1000));
            Assert.IsFalse(flow.AcceptsInput);
            router.Dispatch(Notice("Chưa học kỹ năng này"));
            if (protocol >= Opcodes.RefusedProtocol)
            {
                // Notice rồi Refused của BattleSkill: từ chối ngay, không chờ hạn đoán.
                Tick(battle, flow, 2);
                Assert.AreEqual(0, rejects, "chỉ có Notice: chưa phải từ chối");
                router.Dispatch(Refused(Opcodes.C2S.BattleSkill));
                Assert.AreEqual(1, rejects);
                Tick(battle, flow, 2);
            }
            else
            {
                // Server cũ chỉ gửi Notice: tính là từ chối khi hết hạn chờ.
                Tick(battle, flow, RemoteBattleSpec.RejectWaitTicks - 1);
                Assert.AreEqual(0, rejects, "chưa hết hạn chờ: chưa tính là từ chối");
                Tick(battle, flow, 5);
            }
            Assert.AreEqual(1, rejects);
            Assert.IsTrue(flow.AcceptsInput, "bị từ chối thì lại tới lượt mình");

            // Kỹ năng được: kết quả phá ô, cùng bàn. Một Notice khác (thư thưởng boss) tới ngay trước kết quả: không phải từ chối.
            Assert.IsTrue(flow.TryCast(1000));
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Thưởng Boss đã gửi vào hộp thư").ToArray()));
            Tick(battle, flow, 3);
            router.Dispatch(new Frame(Opcodes.S2C.BattleCast, Vec("s2c BattleCast")));
            // vectors.rs ép lượt về mình sau kỹ năng; ở đây quái mất lượt (BattleSkip bên 1) để về lượt mình.
            if (BattleMessages.Cast(Vec("s2c BattleCast")).Next == 1)
            {
                Tick(battle, flow, 300);
                router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(1).U32(4).ToArray()));
            }
            Tick(battle, flow, 600);
            Assert.AreEqual(1, rejects, "Notice không liên quan không bị tính là từ chối");
            Assert.AreEqual(BattleMessages.Cast(Vec("s2c BattleCast")).Crc, BoardHash.Crc32(flow.Board), "bàn client = bàn server sau kỹ năng");
            Assert.IsTrue(flow.AcceptsInput);

            // Lượt cuối tới trước BattleEnd: client chưa kết thúc cho tới khi có BattleEnd.
            Move last = BattleMessages.Turn(Vec("s2c BattleTurn(end)")).Move;
            Assert.IsTrue(flow.TryMove(last));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(end)")));
            Tick(battle, flow, 300);
            Assert.IsFalse(flow.Ended, "chờ BattleEnd");
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd")));
            Tick(battle, flow, 600);
            Assert.IsTrue(flow.Ended);
            Assert.IsTrue(flow.Won);
            Assert.AreEqual(true, stage.Ended);
            Assert.IsNotNull(flow.Reward);
            Assert.AreEqual((true, 12, 9), (flow.Reward.Won, flow.Reward.Exp, flow.Reward.Money), "dòng hạt đậu là điểm thanh vàng của BattleEnd, không phải Xu 7");
            Assert.AreEqual((1, 5L, 9995L, 10_000L), (flow.Reward.Before.Level, flow.Reward.Before.Exp, flow.Reward.Before.Points, flow.Reward.Before.PointsMax));
            CollectionAssert.AreEqual(new[] { 100 }, flow.Reward.To);
            Assert.IsNull(flow.Reward.PointsEnd, "chưa có CharacterInfo sau trận");
            Assert.IsFalse(battle.InBattle);

            // CharacterInfo sau BattleEnd: chỉ số mới cho hộp kết quả; thanh vàng 9995 + 9 đã đầy, server đổi một lần, còn 4.
            var after = new CharacterInfo
            {
                Exp = 17, ExpNext = 100, Hp = 50, MaxHp = 80, GoldBar = 4, GoldBarCap = 10_000, Character = new CharacterBlock { Name = "A", Level = 1 },
            };
            router.Dispatch(new Frame(Opcodes.S2C.CharacterInfo, CharacterMessages.Info(after)));
            Assert.AreEqual((17L, 50L), (flow.Reward.Now.Exp, flow.Reward.Now.Hp));
            Assert.AreEqual((4L, 10_000L, (long?)4L), (flow.Reward.Now.Points, flow.Reward.Now.PointsMax, flow.Reward.PointsEnd));
        }

        /// <summary>
        /// BattleSkip tới khi nước của mình đang chờ kết quả: server đã cho mình mất lượt nên sẽ bỏ nước đó (số thứ tự gói cũ, không trả
        /// lời). Client trả nước lại ngay, sang lượt quái, và nước sau gửi số thứ tự của gói mới nhất.
        /// docs/app/battle-screen.md#số-thứ-tự-gói-trận
        /// </summary>
        [Test]
        public void A_skip_while_a_move_is_pending_takes_the_move_back_and_the_next_move_sends_the_new_seq()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            int rejects = 0;
            battle.Rejected += _ =>
            {
                rejects++;
                flow.Reject();
            };
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);
            short[] before = (short[])flow.Board.Cells.Clone();
            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.IsTrue(flow.TryMove(mv));
            CollectionAssert.AreEqual(BattleMessages.BattleMove(mv, 0), sent.Last().payload);
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            Assert.AreEqual(1, rejects, "nước đang chờ bị bỏ ngay, không chờ Notice");
            Tick(battle, flow, 100);
            Assert.AreEqual(1, flow.Side, "sang lượt quái");
            Assert.GreaterOrEqual(stage.MobRequests, 1);
            CollectionAssert.AreEqual(before, flow.Board.Cells, "nước bị bỏ đã trả lại");
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(1).U32(2).ToArray()));
            Tick(battle, flow, 100);
            Assert.IsTrue(flow.AcceptsInput);
            Assert.AreEqual(2u, battle.Seq);
            Assert.IsTrue(flow.TryMove(mv));
            CollectionAssert.AreEqual(BattleMessages.BattleMove(mv, 2), sent.Last().payload);
        }

        /// <summary>
        /// BattleSkip tới lúc bàn đang nhận nước: thôi nhận ngay, không chờ lượt quái ở tick sau (nước vuốt trong khoảng đó mang seq cũ,
        /// server bỏ không trả lời, client treo tới lần hết giờ sau). docs/app/battle-screen.md#số-thứ-tự-gói-trận
        /// </summary>
        [Test]
        public void A_skip_closes_input_at_once_so_a_swipe_before_the_mob_turn_sends_nothing()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            battle.Rejected += _ => flow.Reject();
            battle.TurnLost += flow.LoseTurn;
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);
            int before = sent.Count;
            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            Assert.IsFalse(flow.AcceptsInput, "thôi nhận nước ngay khi BattleSkip tới");
            Assert.IsFalse(flow.TryMove(mv));
            flow.Tick();
            Assert.IsFalse(flow.TryMove(mv), "lượt quái chưa tới vẫn không nhận");
            Assert.AreEqual(before, sent.Count, "không gửi nước nào với seq cũ");
            Tick(battle, flow, 100);
            Assert.AreEqual(1, flow.Side, "sang lượt quái");
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(1).U32(2).ToArray()));
            Tick(battle, flow, 100);
            Assert.IsTrue(flow.AcceptsInput, "lượt kế của mình nhận nước lại");
            Assert.IsTrue(flow.TryMove(mv));
            CollectionAssert.AreEqual(BattleMessages.BattleMove(mv, 2), sent.Last().payload);
        }

        /// <summary>
        /// Trận server tự mở (tỷ thí NPC) hết giờ lượt đầu trước khi người chơi nhận: BattleSkip, lượt quái tới lúc client còn rảnh được giữ
        /// lại và diễn sau Join, nên seq và bàn theo kịp server. docs/app/battle-screen.md#số-thứ-tự-gói-trận
        /// </summary>
        [Test]
        public void Battle_packets_sent_before_an_offer_is_accepted_play_after_join()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStartInfo offered = null;
            battle.Offered += o => offered = o;
            var events = new List<string>();
            battle.Started += (_, __) => events.Add("start");
            battle.Turn += mine => events.Add(mine ? "mine" : "mob");
            battle.Moved += r => events.Add("moved" + r.Side);
            battle.TurnLost += () => events.Add("lost");
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.IsEmpty(events, "chưa nhận trận: chưa diễn gì");
            int before = sent.Count;
            Assert.IsTrue(battle.Challenge(offered.Spawn));
            battle.Tick();
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            battle.RequestMobMove();
            for (int i = 0; i < 5; i++) battle.Tick();
            // Lượt đầu đã bị bỏ (BattleSkip giữ lại): không báo thêm lượt đầu "mine" cũ sau "lost".
            Assert.AreEqual(new[] { "start", "lost", "mob", "moved1", "mine" }, events.ToArray());
            Assert.AreEqual(2u, battle.Seq, "seq theo gói server gửi lúc chưa nhận trận");
            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.IsTrue(battle.Swap(mv));
            Assert.AreEqual(before + 1, sent.Count);
            CollectionAssert.AreEqual(BattleMessages.BattleMove(mv, 2), sent.Last().payload);
        }

        /// <summary>
        /// Trận server mở sẵn: gói giữ trước khi nhận và gói tới lúc hộp VS (đã nhận, chưa Join) phát lại cùng một hàng theo thứ tự tới.
        /// Trước đây gói lúc VS chạy ngay còn gói cũ phát lại sau ở Join: lượt lộn thứ tự và seq lùi về gói cũ (nước kế bị server bỏ).
        /// </summary>
        [Test]
        public void Packets_held_before_accepting_and_during_the_vs_box_replay_in_arrival_order()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStartInfo offered = null;
            battle.Offered += o => offered = o;
            var events = new List<string>();
            battle.Started += (_, __) => events.Add("start");
            battle.Turn += mine => events.Add(mine ? "mine" : "mob");
            battle.Moved += r => events.Add("moved" + r.Side);
            battle.TurnLost += () => events.Add("lost");
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            Assert.IsTrue(battle.Challenge(offered.Spawn));
            battle.Tick();
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            for (int i = 0; i < 5; i++) battle.Tick();
            Assert.AreEqual(new[] { "start" }, events.ToArray(), "hộp VS còn hiện: chưa diễn gì");
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            battle.RequestMobMove();
            for (int i = 0; i < 5; i++) battle.Tick();
            Assert.AreEqual(new[] { "start", "lost", "mob", "moved1", "mine" }, events.ToArray());
            Assert.AreEqual(2u, battle.Seq, "seq của gói mới nhất, không lùi về gói giữ cũ");
            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.IsTrue(battle.Swap(mv));
            CollectionAssert.AreEqual(BattleMessages.BattleMove(mv, 2), sent.Last().payload);
        }

        [Test]
        public void Mob_turns_wait_for_the_client_and_skips_pass_the_turn()
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            var events = new List<string>();
            battle.Turn += mine => events.Add(mine ? "mine" : "mob");
            battle.Moved += r => events.Add("moved" + r.Side);
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Swap(BattleMessages.BattleMove(Vec("c2s BattleMove")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.AreEqual(new[] { "moved0", "mob" }, events.ToArray(), "lượt quái chưa nhả khi client chưa hỏi");
            battle.RequestMobMove();
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.AreEqual(new[] { "moved0", "mob", "moved1", "mine" }, events.ToArray());

            events.Clear();
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, Vec("s2c BattleSkip")));
            for (int i = 0; i < 5; i++) battle.Tick();
            Assert.AreEqual(new[] { "mob" }, events.ToArray(), "mình hết giờ: sang lượt quái");
        }

        /// <summary>
        /// App ở nền (tắt màn hình) giữa trận: server hết giờ lượt mình, bỏ lượt, cho quái đi, rồi lại hết giờ, nhiều lần; quay lại thì mọi
        /// gói tới cùng lúc. Bỏ lượt phải chờ sau lượt quái tới trước nó: lượt mình chỉ mở sau lượt quái cuối, trên bàn đã diễn hết các
        /// lượt đó (trước đây mở ngay sau lượt quái đầu, nước gửi đi lệch bàn server: Crashlytics "bàn lệch server" sau "app back to
        /// foreground"). docs/app/battle-screen.md#bỏ-lượt-khi-app-ở-nền
        /// </summary>
        [Test]
        public void Skips_that_piled_up_while_the_app_was_in_the_background_wait_behind_the_mob_turns_before_them()
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            var events = new List<string>();
            int mobTurnsAsked = 0;
            battle.Turn += mine =>
            {
                events.Add(mine ? "mine" : "mob");
                // Như BattleFlow: tới lượt quái thì hỏi lượt quái kế.
                if (!mine)
                {
                    mobTurnsAsked++;
                    battle.RequestMobMove();
                }
            };
            battle.Moved += r => events.Add("moved" + r.Side);
            battle.TurnLost += () => events.Add("lost");
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            Assert.AreEqual(new[] { "mine" }, events.ToArray());

            events.Clear();
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(3).ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(5).ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            for (int i = 0; i < 30; i++) battle.Tick();
            Assert.AreEqual(new[] { "lost", "mob", "moved1", "mob", "moved1", "mob", "moved1", "mine" }, events.ToArray());
            Assert.AreEqual(3, mobTurnsAsked);
            Assert.AreEqual(BattleMessages.Turn(Vec("s2c BattleTurn(mob)")).Seq, battle.Seq, "nước kế mang seq của gói cuối");
        }

        static byte[] SkipPacket(int side, uint seq) => new PacketWriter().U8(side).U32(seq).ToArray();

        /// <summary>Gói lượt quái với byte "bên đi tiếp" khác: 1 quái đi thêm, 255 hết trận.</summary>
        static byte[] MobTurn(byte next)
        {
            byte[] p = (byte[])Vec("s2c BattleTurn(mob)").Clone();
            p[p.Length - 10] = next;
            return p;
        }

        /// <summary>Trận giả đã vào, màn trận hỏi lượt quái như BattleFlow; <paramref name="log"/> ghi lượt và kết quả kèm "~" khi lúc đó phải tua.</summary>
        static (RemoteBattleSession, PacketRouter) Joined(List<string> log)
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            battle.Turn += mine =>
            {
                log.Add(mine ? "mine" : "mob");
                if (!mine) battle.RequestMobMove();
            };
            battle.Moved += r => log.Add((battle.Behind ? "~" : "") + "moved" + r.Side + (r.End ? "E" : ""));
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            log.Clear();
            return (battle, router);
        }

        /// <summary>
        /// Game ở nền qua nhiều lần hết giờ: mọi lượt quái trừ lượt cuối là cũ (<see cref="RemoteBattleSession.Behind"/>, màn trận tua
        /// nhanh), lượt cuối diễn bình thường. docs/app/battle-screen.md#tua-các-lượt-dồn
        /// </summary>
        [Test]
        public void Only_the_last_of_the_mob_turns_that_piled_up_is_played_at_normal_speed()
        {
            var log = new List<string>();
            (RemoteBattleSession battle, PacketRouter router) = Joined(log);
            Assert.IsFalse(battle.Behind, "chưa có gì");
            for (uint i = 0; i < 4; i++)
            {
                router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, SkipPacket(0, 1 + 2 * i)));
                router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(0)));
            }
            Assert.IsTrue(battle.Behind);
            for (int i = 0; i < 40; i++) battle.Tick();
            Assert.AreEqual(new[] { "mob", "~moved1", "mob", "~moved1", "mob", "~moved1", "mob", "moved1", "mine" }, log.ToArray());
            Assert.IsFalse(battle.Behind, "xong");
        }

        /// <summary>Nhịp bình thường không bao giờ tua: một lần hết giờ, quái đi lượt thêm, rồi lại hết giờ khi đã diễn xong.</summary>
        [Test]
        public void Turns_that_arrive_one_at_a_time_are_never_behind()
        {
            var log = new List<string>();
            (RemoteBattleSession battle, PacketRouter router) = Joined(log);
            for (uint i = 0; i < 3; i++)
            {
                router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, SkipPacket(0, 1 + 4 * i)));
                router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(1)));
                router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(1)));
                router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(0)));
                Assert.IsFalse(battle.Behind, "lượt thêm của quái là cùng một lượt");
                for (int t = 0; t < 40; t++)
                {
                    battle.Tick();
                    Assert.IsFalse(battle.Behind);
                }
            }
            Assert.AreEqual(9, log.FindAll(x => x == "moved1").Count);
        }

        /// <summary>Nước của mình rồi lượt quái trả lời: lượt quái trước đó đã diễn từ lâu, không phải tua.</summary>
        [Test]
        public void The_mob_answer_to_my_own_move_is_not_behind()
        {
            var log = new List<string>();
            (RemoteBattleSession battle, PacketRouter router) = Joined(log);
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, SkipPacket(0, 1)));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(0)));
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.AreEqual("mine", log[log.Count - 1]);
            Assert.IsTrue(battle.Swap(new Move(0, 0, 0, 1)));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(0)));
            for (int i = 0; i < 20; i++)
            {
                Assert.IsFalse(battle.Behind);
                battle.Tick();
            }
        }

        /// <summary>Thua trong lúc game ở nền: tua tới nhát cuối, nhát cuối diễn bình thường; chưa có BattleEnd thì không tua suông.</summary>
        [Test]
        public void A_battle_lost_in_the_background_fast_forwards_to_the_final_blow()
        {
            var log = new List<string>();
            (RemoteBattleSession battle, PacketRouter router) = Joined(log);
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, SkipPacket(0, 1)));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(0)));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, SkipPacket(0, 3)));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, MobTurn(255)));
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.AreEqual(new[] { "mob", "moved1", "mob" }, log.ToArray());
            Assert.IsFalse(battle.Behind, "chờ BattleEnd");
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd")));
            Assert.IsTrue(battle.Behind);
            for (int i = 0; i < 5; i++) battle.Tick();
            Assert.AreEqual(new[] { "mob", "moved1", "mob", "moved1E" }, log.ToArray());
            Assert.IsFalse(battle.Behind);
        }

        /// <summary>
        /// Quái đi lượt thêm rồi kết liễu: BattleEnd tới ngay sau khi lượt thêm vừa diễn (trước khi trao lượt kế). Lượt kế (của quái) vẫn
        /// được trao để client hỏi và diễn nhát cuối đang giữ, trận không treo.
        /// </summary>
        [Test]
        public void BattleEnd_right_after_a_mob_extra_turn_still_plays_the_final_blow()
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            byte[] mob = Vec("s2c BattleTurn(mob)");
            // Byte bên đi tiếp đứng trước cờ xếp lại bàn (0), CRC và seq (u32 mỗi số).
            byte[] extra = (byte[])mob.Clone(), last = (byte[])mob.Clone();
            Assert.AreEqual(0, mob[mob.Length - 9], "không xếp lại bàn");
            extra[mob.Length - 10] = 1;
            last[mob.Length - 10] = 255;
            var events = new List<string>();
            bool ended = false;
            battle.Turn += mine =>
            {
                events.Add(mine ? "mine" : "mob");
                if (!mine) battle.RequestMobMove();
            };
            battle.Moved += r =>
            {
                events.Add("moved" + r.Side + (r.End ? "E" : ""));
                if (ended) return;
                ended = true;
                router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd")));
            };
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            events.Clear();
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, extra));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, last));
            for (int i = 0; i < 20; i++) battle.Tick();
            Assert.AreEqual(new[] { "mob", "moved1", "mob", "moved1E" }, events.ToArray());
        }

        /// <summary>
        /// Bỏ lượt tới đúng lúc kết quả quái vừa diễn mà lượt kế chưa trao (tick giữa Moved và Turn): cũng chờ, không trao lượt mình rồi
        /// lấy lại ngay.
        /// </summary>
        [Test]
        public void A_skip_right_after_a_mob_turn_is_played_does_not_open_the_turn_first()
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            var events = new List<string>();
            battle.Turn += mine =>
            {
                events.Add(mine ? "mine" : "mob");
                if (!mine) battle.RequestMobMove();
            };
            battle.Moved += r =>
            {
                events.Add("moved" + r.Side);
                if (r.Side == 1) router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(9).ToArray()));
            };
            battle.TurnLost += () => events.Add("lost");
            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            events.Clear();
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(0).U32(1).ToArray()));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.AreEqual(new[] { "lost", "mob", "moved1", "mob" }, events.Take(4).ToArray(), "không có \"mine\" giữa kết quả quái và bỏ lượt");
        }

        /// <summary>
        /// Notice của việc khác (thư thưởng boss, Hiệu triệu, công thành) tới lúc chờ trả lời thách đấu: không phải từ chối. BattleStart tới
        /// sau đó là trận vừa thách (không thành trận server tự mở, không Flee).
        /// </summary>
        [Test]
        public void An_unrelated_notice_while_challenging_does_not_refuse_the_battle()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake(OldServer);
            var rejected = new List<string>();
            int started = 0;
            BattleStartInfo offered = null;
            battle.Rejected += t => rejected.Add(t);
            battle.Started += (_, __) => started++;
            battle.Offered += o => offered = o;

            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Sứ quân đang Hiệu triệu").ToArray()));
            for (int i = 0; i < 3; i++) battle.Tick();
            Assert.IsEmpty(rejected);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            for (int i = 0; i < RemoteBattleSpec.RejectWaitTicks + 5; i++) battle.Tick();
            Assert.AreEqual(1, started, "trận vừa thách mở bình thường");
            Assert.IsNull(offered, "không thành trận server tự mở");
            Assert.IsEmpty(rejected, "hết hạn chờ sau khi trận đã mở: không từ chối");
            Assert.IsTrue(battle.InBattle);
            Assert.IsFalse(sent.Any(x => x.op == Opcodes.C2S.Flee), "không bỏ chạy");
        }

        /// <summary>
        /// Duel, xem trận: lượt của bên kia bị bỏ (BattleSkip bên 1) lúc client đang hỏi nước của họ. Lời hỏi đó hết hiệu lực: nước kế của
        /// bên kia (sau lượt mình) chỉ nhả khi client hỏi lại, không đè lượt đang chờ của BattleFlow.
        /// </summary>
        [Test]
        public void A_skipped_other_turn_drops_the_pending_request()
        {
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            var events = new List<string>();
            battle.Turn += mine => events.Add(mine ? "mine" : "theirs");
            battle.Moved += r => events.Add("moved" + r.Side);
            Assert.IsTrue(battle.Challenge(1));
            byte[] start = (byte[])Vec("s2c BattleStart").Clone();
            start[start.Length - 1] = 0; // trận theo lượt
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, start));
            battle.Tick();
            battle.Join();
            for (int i = 0; i < 5; i++) battle.Tick();
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            for (int i = 0; i < 5; i++) battle.Tick();
            CollectionAssert.AreEqual(new[] { "mine", "moved0", "theirs" }, events);
            battle.RequestMobMove();
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(1).U32(2).ToArray()));
            for (int i = 0; i < 5; i++) battle.Tick();
            Assert.AreEqual("mine", events.Last(), "bên kia hết giờ: về lượt mình");
            events.Clear();

            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            for (int i = 0; i < 10; i++) battle.Tick();
            CollectionAssert.AreEqual(new[] { "moved0", "theirs" }, events, "nước của bên kia chờ client hỏi");
            battle.RequestMobMove();
            for (int i = 0; i < 5; i++) battle.Tick();
            CollectionAssert.AreEqual(new[] { "moved0", "theirs", "moved1", "mine" }, events);
        }

        /// <summary>
        /// Server cũ (chưa có gói Refused). Notice của việc khác tới lúc nước của mình đang chờ, kết quả về chậm hơn hạn chờ: client đã trả
        /// nước lại. Kết quả muộn (seq + 1, đúng nước đó) vẫn được diễn; nước gửi sau mang seq cũ (server bỏ) thì bị trả lại. Bàn client
        /// theo kịp bàn server.
        /// </summary>
        [TestCase(false)]
        [TestCase(true)]
        public void A_late_result_after_a_false_refusal_still_plays(bool movedAgain)
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake(OldServer);
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            int rejects = 0;
            battle.Rejected += _ =>
            {
                rejects++;
                flow.Reject();
            };
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);
            short[] before = (short[])flow.Board.Cells.Clone();

            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.AreEqual(mv, BattleMessages.Turn(Vec("s2c BattleTurn")).Move, "vector: kết quả là của nước này");
            Assert.IsTrue(flow.TryMove(mv));
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Thưởng Boss đã gửi vào hộp thư").ToArray()));
            for (int i = 0; i < 300 && !flow.AcceptsInput; i++) Tick(battle, flow, 1);
            Assert.AreEqual(1, rejects, "hết hạn chờ: client tưởng bị từ chối");
            Assert.IsTrue(flow.AcceptsInput);
            CollectionAssert.AreEqual(before, flow.Board.Cells, "nước đã trả lại");

            if (movedAgain)
            {
                Move other = Rules.LegalMoves(flow.Board).First(m => !m.Equals(mv));
                Assert.IsTrue(flow.TryMove(other));
                CollectionAssert.AreEqual(BattleMessages.BattleMove(other, 0), sent.Last().payload, "nước sau mang seq cũ");
            }
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            Assert.AreEqual(movedAgain ? 2 : 1, rejects, "server đã đi nước trước: nước gửi sau bị bỏ");
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            Tick(battle, flow, 600);
            Assert.AreEqual(2, stage.Applied, "kết quả muộn của mình và lượt quái");
            Assert.AreEqual(BattleMessages.Turn(Vec("s2c BattleTurn(mob)")).Crc, BoardHash.Crc32(flow.Board), "bàn client = bàn server");
            Assert.IsTrue(flow.AcceptsInput);
        }

        /// <summary>
        /// Server có gói Refused: Notice của việc khác tới lúc nước của mình đang chờ và kết quả về rất chậm thì nước vẫn chờ (không trả
        /// lại, không gửi được nước thứ hai); kết quả tới thì diễn bình thường. Chỉ Refused đúng opcode của nước đang chờ mới trả lượt.
        /// </summary>
        [Test]
        public void A_move_waits_for_its_result_or_its_refusal_whatever_notices_arrive()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var stage = new Stage(battle);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            var rejects = new List<string>();
            battle.Rejected += text =>
            {
                rejects.Add(text);
                flow.Reject();
            };
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput);

            Move mv = BattleMessages.BattleMove(Vec("c2s BattleMove"));
            Assert.IsTrue(flow.TryMove(mv));
            int moves = sent.Count;
            router.Dispatch(Notice("Thưởng Boss đã gửi vào hộp thư"));
            // Refused của gói khác (một lần mở hộp bị từ chối trước khi vào trận): không phải của nước này.
            router.Dispatch(Refused(Opcodes.C2S.OpenItem));
            Tick(battle, flow, RemoteBattleSpec.RejectWaitTicks * 3);
            CollectionAssert.IsEmpty(rejects, "Notice của việc khác + kết quả về chậm: nước vẫn chờ");
            Assert.IsFalse(flow.AcceptsInput);
            Assert.AreEqual(moves, sent.Count, "không gửi nước thứ hai");

            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            Tick(battle, flow, 600);
            CollectionAssert.IsEmpty(rejects);
            Assert.AreEqual(2, stage.Applied, "kết quả của mình và lượt quái");
            Assert.AreEqual(BattleMessages.Turn(Vec("s2c BattleTurn(mob)")).Crc, BoardHash.Crc32(flow.Board), "bàn client = bàn server");
            Assert.IsTrue(flow.AcceptsInput);

            // Kỹ năng bị từ chối: Notice rồi Refused của BattleSkill trả lượt ngay, lời là Notice ngay trước.
            Assert.IsTrue(flow.TryCast(1000));
            router.Dispatch(Notice("Thưởng Boss đã gửi vào hộp thư"));
            router.Dispatch(Notice("Chưa học kỹ năng này"));
            router.Dispatch(Refused(Opcodes.C2S.BattleMove));
            CollectionAssert.IsEmpty(rejects, "Refused của opcode khác với yêu cầu đang chờ");
            router.Dispatch(Refused(Opcodes.C2S.BattleSkill));
            CollectionAssert.AreEqual(new[] { "Chưa học kỹ năng này" }, rejects);
            Tick(battle, flow, 5);
            Assert.IsTrue(flow.AcceptsInput, "bị từ chối thì lại tới lượt mình");
            router.Dispatch(Refused(Opcodes.C2S.BattleSkill));
            Tick(battle, flow, RemoteBattleSpec.AnswerWaitTicks + 5);
            Assert.AreEqual(1, rejects.Count, "báo một lần");
        }

        /// <summary>
        /// Server có gói Refused: lời thách đấu chờ BattleStart hay Refused của Challenge; Notice của việc khác không đóng hộp VS; không
        /// có gì về thì hết hạn an toàn mới thôi chờ.
        /// </summary>
        [Test]
        public void A_challenge_waits_for_the_battle_or_its_refusal()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();
            var rejected = new List<string>();
            int started = 0;
            battle.Rejected += t => rejected.Add(t);
            battle.Started += (s, _) => started++;

            // Notice của việc khác, trận mở rất chậm: vẫn là trận vừa thách.
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(Notice("Sứ quân đang Hiệu triệu"));
            for (int i = 0; i < RemoteBattleSpec.RejectWaitTicks * 3; i++) battle.Tick();
            Assert.IsEmpty(rejected);
            Assert.IsTrue(battle.InBattle);
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Tick();
            Assert.AreEqual(1, started);
            // Hạn an toàn của lời thách đấu không còn sau khi trận đã mở.
            for (int i = 0; i < RemoteBattleSpec.AnswerWaitTicks + 5; i++) battle.Tick();
            Assert.IsEmpty(rejected);
            Assert.IsTrue(battle.InBattle);
            battle.Clear();

            // Bị từ chối: Notice rồi Refused của Challenge, đóng hộp VS ngay.
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(Notice("Hãy lại gần Lợn Rừng để thách đấu"));
            battle.Tick();
            Assert.IsEmpty(rejected, "chỉ có Notice: chưa phải từ chối");
            router.Dispatch(Refused(Opcodes.C2S.BattleMove));
            Assert.IsEmpty(rejected, "Refused của opcode khác");
            router.Dispatch(Refused(Opcodes.C2S.Challenge));
            Assert.AreEqual(new[] { "Hãy lại gần Lợn Rừng để thách đấu" }, rejected.ToArray());
            Assert.IsFalse(battle.InBattle);

            // Không có gì về: hết hạn an toàn thì thôi chờ với lời của client.
            rejected.Clear();
            Assert.IsTrue(battle.Challenge(1));
            for (int i = 0; i < RemoteBattleSpec.AnswerWaitTicks - 1; i++) battle.Tick();
            Assert.IsEmpty(rejected);
            Assert.IsTrue(battle.InBattle);
            for (int i = 0; i < 2; i++) battle.Tick();
            Assert.AreEqual(new[] { RemoteBattleSpec.NoAnswer }, rejected.ToArray());
            Assert.IsFalse(battle.InBattle);
            Assert.IsFalse(sent.Any(x => x.op == Opcodes.C2S.Flee));
        }

        /// <summary>Server cũ (chưa có gói Refused): lời thách đấu bị từ chối bằng Notice, tính sau hạn chờ.</summary>
        [Test]
        public void Rejected_challenge_and_fleeing_swallow_the_rest()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake(OldServer);
            var rejected = new List<string>();
            int started = 0, moved = 0;
            battle.Rejected += t => rejected.Add(t);
            battle.Started += (s, _) => started++;
            battle.Moved += _ => moved++;

            battle.Challenge(1);
            router.Dispatch(new Frame(Opcodes.S2C.Notice, new PacketWriter().Str("Hãy lại gần Lợn Rừng để thách đấu").ToArray()));
            for (int i = 0; i < RemoteBattleSpec.RejectWaitTicks - 1; i++) battle.Tick();
            Assert.IsEmpty(rejected, "chưa hết hạn chờ: Notice có thể là của việc khác");
            Assert.IsTrue(battle.InBattle);
            for (int i = 0; i < 2; i++) battle.Tick();
            Assert.AreEqual(new[] { "Hãy lại gần Lợn Rừng để thách đấu" }, rejected.ToArray());
            Assert.IsFalse(battle.InBattle);

            // Bỏ chạy giữa trận: gửi Flee, các gói còn lại của trận (BattleEnd 2) bỏ qua.
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            battle.Tick();
            Assert.AreEqual(1, started);
            battle.Surrender();
            Assert.AreEqual(Opcodes.C2S.Flee, sent.Last().op);
            router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, Vec("s2c BattleTurn(mob)")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd(fled)")));
            for (int i = 0; i < 10; i++) battle.Tick();
            Assert.AreEqual(0, moved);

            // Trận server tự mở (tỷ thí): Offered, rồi Challenge cùng spawn nhận mà không gửi gì.
            BattleStartInfo offered = null;
            battle.Offered += s => offered = s;
            int before = sent.Count;
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Assert.IsNotNull(offered);
            Assert.IsTrue(battle.Challenge(offered.Spawn));
            battle.Tick();
            Assert.AreEqual(2, started);
            Assert.AreEqual(before, sent.Count);
        }

        [Test]
        public void Declined_offer_still_flees()
        {
            (RemoteBattleSession battle, PacketRouter router, var sent) = Fake();

            // Không ai nhận trận server tự mở: Flee ngay (server đang giữ trận, không Flee thì mọi gói bị "Đang trong trận").
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Assert.AreEqual(Opcodes.C2S.Flee, sent.Last().op);
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd(fled)")));

            // Có người nghe nhưng không nhận (đang mở hộp VS khác): Surrender vẫn gửi Flee.
            BattleStartInfo offered = null;
            battle.Offered += o => offered = o;
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Assert.IsNotNull(offered);
            int before = sent.Count;
            battle.Surrender();
            Assert.AreEqual(before + 1, sent.Count);
            Assert.AreEqual(Opcodes.C2S.Flee, sent.Last().op);
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd(fled)")));
            Assert.IsTrue(battle.Challenge(1), "thách đấu lại được sau khi bỏ trận");
            Assert.AreEqual(Opcodes.C2S.Challenge, sent.Last().op);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Boss_end_without_a_last_turn_ends_the_flow(bool midSwap)
        {
            // Boss thế giới bị hạ hay tẩu thoát giữa trận: server chỉ gửi BattleEnd, không có lượt cuối.
            (RemoteBattleSession battle, PacketRouter router, _) = Fake();
            BattleStart start = null;
            battle.Started += (st, _) => start = st;
            Assert.IsTrue(battle.Challenge(1));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Vec("s2c BattleStart")));
            Tick(battle, null, 1);
            var flow = new BattleFlow(new Stage(battle), start, new AutoAi(), new Random(1));
            battle.Turn += flow.OnTurn;
            battle.Moved += flow.OnResult;
            battle.Rejected += _ => flow.Reject();
            flow.Begin();
            battle.Join();
            Tick(battle, flow, 200);
            Assert.IsTrue(flow.AcceptsInput, "lượt mình");
            if (midSwap) Assert.IsTrue(flow.TryMove(BattleMessages.BattleMove(Vec("c2s BattleMove"))), "đang chờ kết quả nước đổi chỗ");

            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Vec("s2c BattleEnd")));
            Tick(battle, flow, 600);
            Assert.IsTrue(flow.Ended, "màn trận không treo");
            Assert.IsTrue(flow.Won);
            Assert.IsNotNull(flow.Reward);
            Assert.IsTrue(flow.Board.Cells.All(c => c >= Piece.Sword), "nước đổi chỗ trả về, bàn không có ô trống");
        }

        // ---- Server thật ----

        [Test]
        public void Fight_a_mob_on_the_server_with_the_client_flow()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var character = new RemoteCharacter(net);
                var battle = new RemoteBattleSession(net, () => character.Info);
                var auth = new RemoteAuthService(net, "s1");
                var crcs = new List<uint>();
                BattleEndInfo end = null;
                net.Router.On(Opcodes.S2C.BattleTurn, f => crcs.Add(BattleMessages.Turn(f.Payload).Crc));
                net.Router.On(Opcodes.S2C.BattleCast, f => crcs.Add(BattleMessages.Cast(f.Payload).Crc));
                net.Router.On(Opcodes.S2C.BattleEnd, f => end = BattleMessages.End(f.Payload));

                NetKit.NewCharacterInGame(net, auth);
                NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && character.Info != null, "Map, Mobs, CharacterInfo");
                MobInfo mob = WalkToNearestMob(net, world);

                BattleStart start = null;
                var rejected = new List<string>();
                battle.Started += (s, _) => start = s;
                battle.Rejected += t => rejected.Add(t);
                Assert.IsTrue(battle.Challenge(mob.Spawn));
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    return start != null || rejected.Count > 0;
                }, "BattleStart");
                Assert.IsNotNull(start, "server từ chối: " + string.Join("; ", rejected));
                TestContext.Out.WriteLine($"Trận với {start.Opponent.Name} cấp {start.Opponent.Level}, HP {start.Player.Hp}/{start.Opponent.Hp}");

                var stage = new Stage(battle);
                var flow = new BattleFlow(stage, start, new AutoAi(), new Random(3));
                int moved = 0;
                battle.Turn += flow.OnTurn;
                battle.Moved += r =>
                {
                    moved++;
                    flow.OnResult(r);
                };
                battle.Rejected += _ => flow.Reject();
                flow.Begin();
                battle.Join();

                bool triedSkill = false;
                int checks = 0;
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    flow.Tick();
                    if (flow.AcceptsInput)
                    {
                        // Mọi kết quả đã diễn: bàn client phải đúng bàn server sau gói cuối cùng.
                        if (moved > 0 && moved <= crcs.Count)
                        {
                            Assert.AreEqual(crcs[moved - 1], BoardHash.Crc32(flow.Board), $"CRC sau kết quả thứ {moved}");
                            checks++;
                        }
                        if (!triedSkill)
                        {
                            triedSkill = true;
                            flow.TryCast(1000); // nhân vật mới chưa học: server từ chối, client trả lượt lại
                        }
                        else flow.TryMove(Rules.LegalMoves(flow.Board)[0]);
                    }
                    return flow.State == BattleState.Gone && flow.Ended;
                }, "hết trận", 180);

                Assert.IsNotNull(end, "BattleEnd");
                Assert.AreEqual(end.Result == BattleEndInfo.Won, flow.Won);
                Assert.IsNotNull(flow.Reward);
                Assert.AreEqual((int)end.Exp, flow.Reward.Exp);
                Assert.IsNotEmpty(rejected, "kỹ năng chưa học bị từ chối");
                Assert.Greater(stage.MobRequests, 0);
                Assert.Greater(checks, 0);
                NetKit.Until(net, () => flow.Reward.Now.Exp != flow.Reward.Before.Exp || !flow.Won || flow.Reward.Exp == 0, "CharacterInfo sau trận");
                TestContext.Out.WriteLine($"{(flow.Won ? "Thắng" : "Thua")}: +{end.Exp} EXP, +{end.Xu} Xu, {end.Drops.Count} món rơi; {moved} kết quả, {checks} lần so CRC, từ chối: {rejected[0]}");
                Assert.IsTrue(net.Connected);
            }
        }

        /// <summary>
        /// App ở nền giữa trận (client không đọc gói, không chạy tick) qua hai lần hết giờ lượt: quay lại thì diễn đủ các lượt quái server
        /// đã đi rồi mới mở lượt mình, bàn khớp CRC server, không lần nào lệch tới hết trận. Cần server có <c>turn_secs</c> ngắn (≤ 5),
        /// không thì bỏ qua (chờ quá lâu). docs/app/battle-screen.md#bỏ-lượt-khi-app-ở-nền
        /// </summary>
        [Test]
        public void A_battle_resumed_after_the_app_slept_through_two_turn_timeouts_stays_in_sync_with_the_server()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var character = new RemoteCharacter(net);
                var battle = new RemoteBattleSession(net, () => character.Info);
                var auth = new RemoteAuthService(net, "s1");
                var crcs = new List<uint>();
                int skips = 0;
                net.Router.On(Opcodes.S2C.BattleTurn, f => crcs.Add(BattleMessages.Turn(f.Payload).Crc));
                net.Router.On(Opcodes.S2C.BattleCast, f => crcs.Add(BattleMessages.Cast(f.Payload).Crc));
                net.Router.On(Opcodes.S2C.BattleSkip, f => skips++);

                NetKit.NewCharacterInGame(net, auth);
                NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && character.Info != null, "Map, Mobs, CharacterInfo");
                MobInfo mob = WalkToNearestMob(net, world);

                BattleStart start = null;
                var rejected = new List<string>();
                battle.Started += (s, _) => start = s;
                battle.Rejected += t => rejected.Add(t);
                Assert.IsTrue(battle.Challenge(mob.Spawn));
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    return start != null || rejected.Count > 0;
                }, "BattleStart");
                Assert.IsNotNull(start, "server từ chối: " + string.Join("; ", rejected));
                if (start.TurnSeconds > 5) Assert.Ignore($"server có turn_secs = {start.TurnSeconds}: cần ≤ 5 để thử app ở nền");

                var stage = new Stage(battle);
                var flow = new BattleFlow(stage, start, new AutoAi(), new Random(3));
                int moved = 0, desyncs = 0, checks = 0;
                battle.Turn += flow.OnTurn;
                battle.TurnLost += flow.LoseTurn;
                battle.Moved += r =>
                {
                    moved++;
                    flow.OnResult(r);
                };
                battle.Rejected += _ => flow.Reject();
                flow.Desynced += (_, __) => desyncs++;
                flow.Begin();
                battle.Join();

                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    flow.Tick();
                    return flow.AcceptsInput;
                }, "lượt đầu", 30);
                // App ở nền: không đọc gói, không tick, qua hai lần hết giờ lượt.
                Thread.Sleep((start.TurnSeconds * 2 + 1) * 1000);

                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    flow.Tick();
                    if (flow.AcceptsInput)
                    {
                        if (moved > 0 && moved <= crcs.Count)
                        {
                            Assert.AreEqual(crcs[moved - 1], BoardHash.Crc32(flow.Board), $"CRC sau kết quả thứ {moved} (đã bỏ {skips} lượt)");
                            Assert.AreEqual(crcs.Count, moved, "lượt mình mở khi còn lượt quái chưa diễn");
                            checks++;
                        }
                        flow.TryMove(Rules.LegalMoves(flow.Board)[0]);
                    }
                    return flow.State == BattleState.Gone && flow.Ended;
                }, "hết trận", 180);

                Assert.GreaterOrEqual(skips, 2, "server đã bỏ lượt khi app ở nền");
                Assert.Greater(checks, 0);
                Assert.AreEqual(0, desyncs, "bàn không lệch server");
                TestContext.Out.WriteLine($"{skips} lần bỏ lượt, {moved} kết quả, {checks} lần so CRC");
            }
        }

        [Test]
        public void Flee_from_a_server_battle()
        {
            ServerUri uri = NetKit.LiveUri();
            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var character = new RemoteCharacter(net);
                var battle = new RemoteBattleSession(net, () => character.Info);
                var auth = new RemoteAuthService(net, "s1");
                BattleEndInfo end = null;
                net.Router.On(Opcodes.S2C.BattleEnd, f => end = BattleMessages.End(f.Payload));
                NetKit.NewCharacterInGame(net, auth);
                NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && character.Info != null, "Map, Mobs, CharacterInfo");
                MobInfo mob = WalkToNearestMob(net, world);
                bool started = false;
                battle.Started += (s, _) => started = true;
                Assert.IsTrue(battle.Challenge(mob.Spawn));
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    return started;
                }, "BattleStart");
                battle.Surrender();
                NetKit.Until(net, () => end != null, "BattleEnd sau Flee");
                Assert.AreEqual(BattleEndInfo.Fled, end.Result);
                Assert.IsFalse(battle.InBattle);
            }
        }

        /// <summary>
        /// Dùng bình trong trận Online (Hoàn Linh Dược khi đã mất máu, Kim Đan Dược) rồi đánh tiếp tới hết trận. Trước đây cờ chờ của
        /// BattleFlow không tắt sau kết quả bình: trận đứng im, client im lặng và server ngắt kết nối sau 120 s.
        /// </summary>
        [TestCase(0, "Hoàn Linh Dược")]
        [TestCase(10001, "Kim Đan Dược")]
        public void A_potion_in_a_server_battle_and_the_battle_goes_on_to_the_end(int potion, string label)
        {
            ServerUri uri = NetKit.LiveUri();
            System.Net.Http.HttpClient http = NetSmithTests.Admin();
            string user = NetKit.NewUser();
            const string pass = "matkhau-12345";
            using (var net = new NetClient(uri))
            {
                var auth = new RemoteAuthService(net, "s1");
                AuthResult reg = NetKit.Run(net, () => auth.Register(new RegisterForm
                {
                    Username = user, Password = pass, Confirm = pass, FullName = "Nguyễn Văn An", BirthDate = new DateTime(2000, 1, 31), Email = user + "@gmail.com",
                }));
                Assert.IsTrue(reg.Ok, reg.Error);
                var c = new CharacterRecord
                {
                    name = "Binh" + user.Substring(1, 6).ToUpperInvariant(), serverId = "s1",
                    appearance = new Appearance { gender = 0, face = 1, hair = 1, skin = 1, hairTint = 1, element = 0 },
                };
                Assert.IsNull(NetKit.Run(net, () => auth.CreateCharacter(reg.Session, c)));
            }
            var m = System.Text.RegularExpressions.Regex.Match(NetSmithTests.Send(http, System.Net.Http.HttpMethod.Get, "players?q=" + user), "\"id\"\\s*:\\s*(\\d+)");
            Assert.IsTrue(m.Success, "không thấy nhân vật vừa tạo");
            NetSmithTests.Send(http, System.Net.Http.HttpMethod.Post, $"players/{m.Groups[1].Value}/items", $"{{\"item\":{potion},\"qty\":5,\"kick\":true}}");

            using (var net = new NetClient(uri))
            {
                var world = new RemoteWorld(net);
                var character = new RemoteCharacter(net);
                var battle = new RemoteBattleSession(net, () => character.Info);
                var auth = new RemoteAuthService(net, "s1");
                int itemPackets = 0;
                BattleEndInfo end = null;
                net.Router.On(Opcodes.S2C.BattleItem, f => itemPackets++);
                net.Router.On(Opcodes.S2C.BattleEnd, f => end = BattleMessages.End(f.Payload));
                AuthResult login = NetKit.Run(net, () => auth.Login(user, pass));
                Assert.IsTrue(login.Ok, login.Error);
                NetKit.Run(net, () => auth.Characters(login.Session));
                NetKit.Until(net, () => world.MapPayload != null && world.Mobs.Count > 0 && character.Info != null && character.Capacity > 0, "vào game");
                ItemRow row = character.Bag.FirstOrDefault(r => r.ItemId == potion);
                Assert.NotNull(row, label + " trong túi");
                MobInfo mob = WalkToNearestMob(net, world);

                BattleStart start = null;
                var rejected = new List<string>();
                battle.Started += (s, _) => start = s;
                battle.Rejected += t => rejected.Add(t);
                Assert.IsTrue(battle.Challenge(mob.Spawn));
                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    return start != null || rejected.Count > 0;
                }, "BattleStart");
                Assert.IsNotNull(start, "server từ chối: " + string.Join("; ", rejected));

                var stage = new Stage(battle);
                var flow = new BattleFlow(stage, start, new AutoAi(), new Random(3));
                // Hoàn Linh Dược chỉ dùng khi máu đang thiếu: ăn ô tim hồi đầy thì server từ chối "HP đã đầy" (đúng luật), nên theo dõi
                // máu hiện tại thay vì chỉ "đã từng mất máu".
                bool used = false, hurt = false;
                int hp = start.Player.Hp, afterItem = 0;
                bool Hurt() => potion != 0 || hp < start.Player.HpMax;
                battle.Turn += flow.OnTurn;
                battle.Moved += r =>
                {
                    foreach (UnitChange u in r.Units)
                    {
                        if (u.Id != BattleWireMapper.PlayerId) continue;
                        if (u.Hp != UnitChange.Same) hp = u.Hp;
                        else if (u.Damage > 0) hp = Math.Max(0, hp - u.Damage);
                    }
                    if (used && r.Item < 0) afterItem++;
                    flow.OnResult(r);
                };
                battle.Rejected += _ => flow.Reject();
                flow.Begin();
                battle.Join();

                NetKit.Until(net, () =>
                {
                    battle.Tick();
                    flow.Tick();
                    if (flow.AcceptsInput)
                    {
                        hurt |= Hurt();
                        if (!used && Hurt()) used = flow.TryItem(row.Slot);
                        else flow.TryMove(Rules.LegalMoves(flow.Board)[0]);
                    }
                    return flow.State == BattleState.Gone && flow.Ended;
                }, "hết trận sau khi dùng " + label, 180);

                if (!hurt) Assert.Ignore("Quái đánh trượt cả trận: không lúc nào thiếu máu để dùng " + label);
                Assert.IsTrue(used, "chưa dùng " + label);
                Assert.AreEqual(1, itemPackets, "server trả BattleItem");
                Assert.Greater(afterItem, 0, "trận phải đi tiếp sau khi dùng bình");
                Assert.IsNotNull(end, "BattleEnd");
                Assert.IsTrue(net.Connected);
                TestContext.Out.WriteLine($"{label}: {afterItem} kết quả sau bình, {(flow.Won ? "thắng" : "thua")}");
            }
        }

        /// <summary>
        /// Đi bộ (trạng thái đi, đúng tốc độ server) theo chiều ngang tới gần con quái sẵn sàng gần nhất cùng tầng với chỗ đứng, tới khi
        /// còn cách điểm sinh dưới 3 ô (luật thách đấu của server). Server kéo về (bản đồ có tường, hố) thì bỏ qua ca này.
        /// </summary>
        internal static MobInfo WalkToNearestMob(NetClient net, RemoteWorld world)
        {
            MapData map = MapPacket.Read(world.MapPayload);
            int x = map.x, y = map.y;
            MobInfo mob = world.Mobs.Where(m => m.State == MobState.Ready && Math.Abs(m.Y - y) <= 2 * MapSpec.ServerTile)
                .OrderBy(m => Math.Abs(m.X - x)).FirstOrDefault();
            if (mob == null) Assert.Ignore($"Không có quái sẵn sàng cùng tầng với chỗ vào game ({x}, {y}) trên bản đồ {map.id}");
            int corrected = 0;
            world.PositionCorrected += (_, __) => corrected++;
            const int step = 15;
            int goal = mob.X + (mob.X > x ? -2 : 2) * (int)MapSpec.ServerTile;
            int dir = Math.Sign(goal - x);
            long now = 0;
            while (Math.Abs(goal - x) > step && dir != 0)
            {
                x += dir * step;
                now += 120;
                world.ReportMove(x * MapSpec.ClientPerServer, y * MapSpec.ClientPerServer, 1, dir > 0, now);
                Thread.Sleep(120);
                net.Pump();
                if (corrected > 0) Assert.Ignore($"Server kéo về khi đi tới quái (bản đồ {map.id}): đường không thẳng");
            }
            world.FlushMove(x * MapSpec.ClientPerServer, y * MapSpec.ClientPerServer, 0, dir > 0, now + 120);
            Thread.Sleep(150);
            net.Pump();
            if (corrected > 0) Assert.Ignore("Server kéo về khi dừng");
            TestContext.Out.WriteLine($"Đi tới ({x}, {y}), quái {mob.Name} spawn {mob.Spawn} ở ({mob.X}, {mob.Y})");
            return mob;
        }
    }
}
