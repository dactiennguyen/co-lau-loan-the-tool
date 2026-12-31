using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Ai;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Net;
using Games.Core.Trials;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Thập Nhị Ải (opcode 370, 371; game-server/docs/rules/trials.md), <see cref="RemoteTrials"/>.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] TrialCovered =
        {
            "c2s Trials(pick)", "c2s Trials(continue)", "s2c TrialInfo(none)", "s2c TrialInfo(cards)", "s2c TrialInfo(fallen)", "s2c TrialCharge(charging)", "s2c TrialCharge(countered)",
        };

        static Frame TrialFrame(string name, int op) => new Frame(op, V(name, op).Bytes);

        [Test]
        public void Trial_packets()
        {
            CollectionAssert.AreEqual(V("c2s Trials(pick)", Opcodes.C2S.Trials).Bytes, TrialMessages.Pick(2, -1));
            CollectionAssert.AreEqual(new byte[] { 2, 0, 0 }, TrialMessages.Start());
            CollectionAssert.AreEqual(new byte[] { 3, 0, 0 }, TrialMessages.Enter());
            CollectionAssert.AreEqual(new byte[] { 5, 1, 0 }, TrialMessages.Camp(true));
            CollectionAssert.AreEqual(new byte[] { 6, 0, 0 }, TrialMessages.GiveUp());
            CollectionAssert.AreEqual(V("c2s Trials(continue)", Opcodes.C2S.Trials).Bytes, TrialMessages.Continue(15));
            CollectionAssert.AreEqual(new byte[] { 8, 0, 0 }, TrialMessages.Claim());

            TrialInfo i = TrialMessages.Info(V("s2c TrialInfo(cards)", Opcodes.S2C.TrialInfo).Bytes);
            Assert.AreEqual((false, TrialState.Cards, 640, 1, false), (i.Open, i.State, i.Hp, i.Cleared, i.Risky));
            CollectionAssert.AreEqual(new[] { (1, 1), (10, 3) }, i.Hand.Select(c => (c.Id, c.Level)));
            CollectionAssert.AreEqual(new[] { (1, 2), (5, 1), (4, 1) }, i.Offer.Select(c => (c.Id, c.Level)));
            Assert.AreEqual((3, 30, 25, 100, 4, 3), (i.HandMax, i.CampHeal, i.RiskPercent, i.OpenPercent, i.Gates[0].Turns, i.Gates[1].Turns));
            Assert.AreEqual((10, 3, true, 2, 30), (i.Spin.Value.Card.Id, i.Spin.Value.Card.Level, i.Spin.Value.Hit, i.CardEvery, i.SpinPercent));
            Assert.AreEqual(2, i.Gates.Count);
            Assert.AreEqual(12, i.Cards.Count);
            Assert.AreEqual((1, 2), (i.Gates[0].Blows.Count, i.Gates[1].Blows.Count));
            TrialBlow a = i.Gates[0].Blows[0], b = i.Gates[1].Blows[0], more = i.Gates[1].Blows[1];
            Assert.AreEqual((55, 3, 5, 0, TrialTrick.Ward, 40), (a.Percent, a.Guard, a.Counter, a.SwapLeft, a.Trick, a.Value));
            Assert.AreEqual((2, 1, 4), (b.SwapLeft, b.Guard2, b.Counter2));
            Assert.AreEqual((60, 2, 6, TrialTrick.Crush), (more.Percent, more.Guard, more.Counter, more.Trick));
            Assert.AreEqual((30, 7, 6, 6), (i.Gates[1].Fury, a.GuardNeed, a.CounterNeed, more.CounterNeed));
            Assert.AreSame(i.Gates[1], i.Next);
            i.Cleared = 2;
            Assert.IsNull(i.Next, "đã qua hết");
            TrialCardRule last = i.Rule(TrialCards.LastStand);
            Assert.AreEqual((30, 45, 60, 30), (last.Value(1), last.Value(2), last.Value(3), last.Extra));

            Assert.AreEqual(1, i.Replays);
            CollectionAssert.AreEqual(new[] { 1, 2 }, i.Gifts.Select(g => g.Gate));
            CollectionAssert.AreEqual(new[] { (414u, 1, 1u, 10000, true) }, i.Gifts[0].Picks.Select(x => (x.Item.ItemId, x.Min, x.Item.Quantity, x.Share, x.Item.Locked)));
            CollectionAssert.AreEqual(new[] { (415u, 1, 1u, 7500, true), (5u, 1, 3u, 2500, false) }, i.Gifts[1].Picks.Select(x => (x.Item.ItemId, x.Min, x.Item.Quantity, x.Share, x.Item.Locked)));
            Assert.AreEqual((1000, 2, 300, false), (i.MobHp, i.Continues, i.Gates[1].Kim, i.Claimed));
            CollectionAssert.AreEqual(new[] { (1, 414u, 1u, true) }, i.Got.Select(x => (x.Gate, x.Item.ItemId, x.Item.Quantity, x.Item.Locked)));
            Assert.AreEqual(414u, i.GotAt(1)?.ItemId);
            Assert.IsNull(i.GotAt(2));
            i.ReceivedMs = 10_000;
            Assert.AreEqual((3600L, 3590L, 0L), (i.SecondsLeft(9_000), i.SecondsLeft(20_500), i.SecondsLeft(4_000_000)));

            TrialInfo fallen = TrialMessages.Info(V("s2c TrialInfo(fallen)", Opcodes.S2C.TrialInfo).Bytes);
            Assert.AreEqual((TrialState.Fallen, 0, 500, 1, false, false), (fallen.State, fallen.Hp, fallen.MobHp, fallen.Continues, fallen.Done, fallen.Claimable));

            TrialInfo none = TrialMessages.Info(V("s2c TrialInfo(none)", Opcodes.S2C.TrialInfo).Bytes);
            Assert.AreEqual((true, TrialState.None, 1000, 0, 0), (none.Open, none.State, none.Hp, none.Hand.Count, none.Offer.Count));
            Assert.IsNull(none.Spin);

            TrialCharge c = TrialMessages.Charge(V("s2c TrialCharge(charging)", Opcodes.S2C.TrialCharge).Bytes);
            Assert.AreEqual((true, false, false, TrialEvent.None, 3, 3), (c.Charging, c.Stunned, c.Double, c.Event, c.Left, c.Total));
            Assert.AreEqual((3, 4, 7, 5, 200, 600), (c.GuardKind, c.GuardHave, c.GuardNeed, c.CounterKind, c.CounterHave, c.CounterNeed));
            Assert.AreEqual((100, 2, TrialTrick.Ward, 40, 2), (c.OpenPercent, c.Floor, c.Trick, c.Value, c.SwapLeft));
            Assert.AreEqual((0, 0ul, 100, 0, 10000), (c.Stolen, c.Zone, c.PieceWorth, c.Thrift, c.Shield), "thẻ Phản Kích có sẵn khiên 10% máu");
            TrialCharge done = TrialMessages.Charge(V("s2c TrialCharge(countered)", Opcodes.S2C.TrialCharge).Bytes);
            Assert.AreEqual((false, true, true, TrialEvent.Countered, 2), (done.Charging, done.Stunned, done.Double, done.Event, done.Rest));
        }

        [Test]
        public void Trial_commands_wait_for_the_reply()
        {
            var sent = new List<byte[]>();
            var router = new PacketRouter();
            double now = 0;
            var trials = new RemoteTrials(router, (op, payload) => { sent.Add(payload); return op == Opcodes.C2S.Trials; }, () => now);
            Assert.IsFalse(trials.Send(TrialMessages.Start()), "chưa nhận TrialInfo: server cũ ngắt kết nối khi gặp gói lạ");
            router.Dispatch(TrialFrame("s2c TrialInfo(none)", Opcodes.S2C.TrialInfo));
            Assert.IsTrue(trials.TakeOpen());
            Assert.IsFalse(trials.TakeOpen(), "chỉ mở một lần");

            Assert.IsTrue(trials.Send(TrialMessages.Start()));
            Assert.IsFalse(trials.Send(TrialMessages.Start()), "đang chờ trả lời");
            router.Dispatch(TrialFrame("s2c TrialInfo(cards)", Opcodes.S2C.TrialInfo));
            Assert.AreEqual((false, false), (trials.Waiting, trials.TakeOpen()));

            Assert.IsTrue(trials.Send(TrialMessages.Pick(0, -1)));
            router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(Opcodes.C2S.Trials)));
            Assert.IsFalse(trials.Waiting, "bị từ chối");

            int entered = 0;
            trials.Entered += () => entered++;
            Assert.IsTrue(trials.Send(TrialMessages.Enter()));
            router.Dispatch(TrialFrame("s2c BattleStart", Opcodes.S2C.BattleStart));
            Assert.AreEqual((false, 1), (trials.Waiting, entered), "vào ải: BattleStart trả lệnh đang chờ");
            router.Dispatch(TrialFrame("s2c BattleStart", Opcodes.S2C.BattleStart));
            Assert.AreEqual(1, entered, "trận khác (không có lệnh chờ) không tính");

            Assert.IsTrue(trials.Send(TrialMessages.Enter()));
            now = 60;
            trials.Tick();
            Assert.IsFalse(trials.Waiting, "quá hạn");
            Assert.AreEqual(1, entered);
            trials.Reset();
            Assert.IsNull(trials.Info);
        }

        /// <summary>TrialCharge đi trước BattleStart và mỗi kết quả: gắn vào đúng kết quả đó; đòn gấp đôi và tuyệt chiêu thì tự đánh không học.</summary>
        [Test]
        public void Trial_charge_is_attached_to_the_battle_packet_after_it()
        {
            var router = new PacketRouter();
            var battle = new RemoteBattleSession(router, (op, p) => true, () => null);
            BattleStart start = null;
            var got = new List<MoveResult>();
            battle.Started += (s, _) => start = s;
            battle.Moved += got.Add;
            battle.Challenge(1);
            router.Dispatch(TrialFrame("s2c TrialCharge(charging)", Opcodes.S2C.TrialCharge));
            router.Dispatch(TrialFrame("s2c BattleStart", Opcodes.S2C.BattleStart));
            battle.Tick();
            Assert.IsTrue(start.Trial.Charging);
            battle.Join();

            byte[] turn = V("s2c BattleTurn", Opcodes.S2C.BattleTurn).Bytes;
            void Play(string charge)
            {
                if (charge != null) router.Dispatch(TrialFrame(charge, Opcodes.S2C.TrialCharge));
                router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, turn));
                for (int i = 0; i < 4; i++) { battle.RequestMobMove(); battle.Tick(); }
            }
            Play("s2c TrialCharge(countered)");
            Play("s2c TrialCharge(charging)");
            Play(null);
            Assert.AreEqual(3, got.Count);
            Assert.AreEqual((TrialEvent.Countered, got[0].Side == 0), (got[0].Trial.Event, got[0].Unusual), "nước vừa Phản còn chịu khiên của lúc tụ chiêu");
            Assert.AreEqual((TrialEvent.None, got[1].Side == 0), (got[1].Trial.Event, got[1].Unusual), "nước sau thì có");
            Assert.IsNull(got[2].Trial, "trận thường");
            Assert.IsFalse(got[2].Unusual);
        }

        /// <summary>Mất kết nối giữa gói TrialCharge và gói trận của nó: trận thường của phiên sau không được thành trận ải.</summary>
        [Test]
        public void A_charge_left_over_from_a_lost_session_is_forgotten()
        {
            var router = new PacketRouter();
            var battle = new RemoteBattleSession(router, (op, p) => true, () => null);
            BattleStart start = null;
            battle.Started += (s, _) => start = s;
            router.Dispatch(TrialFrame("s2c TrialCharge(charging)", Opcodes.S2C.TrialCharge));
            battle.Clear();
            battle.Challenge(1);
            router.Dispatch(TrialFrame("s2c BattleStart", Opcodes.S2C.BattleStart));
            battle.Tick();
            Assert.IsNotNull(start);
            Assert.IsNull(start.Trial);
        }

        /// <summary>Đòn được thẻ cộng sát thương thì tự đánh không học: Tử Chiến lúc cạn máu.</summary>
        [Test]
        public void A_hit_raised_by_a_card_is_not_learnt_from()
        {
            bool Unusual(int card, byte hp)
            {
                var router = new PacketRouter();
                var battle = new RemoteBattleSession(router, (op, p) => true, () => null);
                MoveResult got = null;
                battle.Moved += r => got = r;
                battle.Challenge(1);
                router.Dispatch(TrialFrame("s2c BattleStart", Opcodes.S2C.BattleStart));
                battle.Tick();
                battle.Join();
                byte[] charge = (byte[])V("s2c TrialCharge(charging)", Opcodes.S2C.TrialCharge).Bytes.Clone();
                charge[charge.Length - 4] = (byte)card; // hai thẻ cuối gói, mỗi thẻ 2 byte
                router.Dispatch(new Frame(Opcodes.S2C.TrialCharge, charge));
                byte[] turn = (byte[])V("s2c BattleTurn", Opcodes.S2C.BattleTurn).Bytes.Clone();
                int at = -1; // máu 60/80 của người chơi
                for (int i = 0; i + 4 < turn.Length && at < 0; i++)
                    if (turn[i] == 60 && turn[i + 4] == 80) at = i;
                turn[at] = hp;
                router.Dispatch(new Frame(Opcodes.S2C.BattleTurn, turn));
                for (int i = 0; i < 4; i++) { battle.RequestMobMove(); battle.Tick(); }
                Assert.IsNotNull(got);
                return got.Unusual;
            }
            Assert.IsTrue(Unusual(TrialCards.LastStand, 20));
            Assert.IsFalse(Unusual(TrialCards.LastStand, 60), "còn nhiều máu");
            Assert.IsFalse(Unusual(TrialCards.FireAttack, 20), "thẻ không cộng sát thương");
        }

        /// <summary>Phản xong thì sứ quân mất lượt (BattleSkip bên 1): lượt về lại mình, tuyệt chiêu của trận là của gói đi trước BattleSkip.</summary>
        [Test]
        public void A_stunned_mob_gives_the_turn_back_with_its_new_charge()
        {
            var router = new PacketRouter();
            var battle = new RemoteBattleSession(router, (op, p) => true, () => null);
            BattleStart start = null;
            var turns = new List<bool>();
            battle.Started += (s, _) => start = s;
            battle.Turn += turns.Add;
            battle.Challenge(1);
            router.Dispatch(TrialFrame("s2c TrialCharge(charging)", Opcodes.S2C.TrialCharge));
            router.Dispatch(TrialFrame("s2c BattleStart", Opcodes.S2C.BattleStart));
            battle.Tick();
            battle.Join();
            for (int i = 0; i < 4; i++) battle.Tick();
            turns.Clear();
            router.Dispatch(TrialFrame("s2c TrialCharge(countered)", Opcodes.S2C.TrialCharge));
            router.Dispatch(new Frame(Opcodes.S2C.BattleSkip, new PacketWriter().U8(1).U32(9).ToArray()));
            for (int i = 0; i < 4; i++) battle.Tick();
            CollectionAssert.AreEqual(new[] { true }, turns);
            Assert.AreEqual((TrialEvent.Countered, true), (start.Trial.Event, start.Trial.Double));
        }
    }
}
