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
    /// <summary>Vector byte của Thập Nhị Ải (opcode 370, 371; docs/remake/thap-nhi-ai-plan.md), <see cref="RemoteTrials"/> và Tự leo.</summary>
    public partial class NetVectorTests
    {
        static readonly string[] TrialCovered =
        {
            "c2s Trials(pick)", "s2c TrialInfo(none)", "s2c TrialInfo(cards)", "s2c TrialCharge(charging)", "s2c TrialCharge(countered)",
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

            TrialInfo i = TrialMessages.Info(V("s2c TrialInfo(cards)", Opcodes.S2C.TrialInfo).Bytes);
            Assert.AreEqual((false, TrialState.Cards, 640, 1, false), (i.Open, i.State, i.Hp, i.Cleared, i.Risky));
            CollectionAssert.AreEqual(new[] { (1, 1) }, i.Hand.Select(c => (c.Id, c.Level)));
            CollectionAssert.AreEqual(new[] { (1, 2), (5, 1), (4, 1) }, i.Offer.Select(c => (c.Id, c.Level)));
            Assert.AreEqual((3, 30, 25, 4, 7, 6, 100), (i.HandMax, i.CampHeal, i.RiskPercent, i.ChargeTurns, i.GuardNeed, i.CounterNeed, i.OpenPercent));
            Assert.AreEqual(2, i.Gates.Count);
            Assert.AreEqual((55, 3, 5, 0), (i.Gates[0].Percent, i.Gates[0].Guard, i.Gates[0].Counter, i.Gates[0].SwapLeft));
            Assert.AreEqual((2, 1, 4), (i.Gates[1].SwapLeft, i.Gates[1].Guard2, i.Gates[1].Counter2));
            Assert.AreSame(i.Gates[1], i.Next);
            Assert.AreEqual((50, 75, 30), (i.Rule(TrialCards.LastStand).Value(1), i.Rule(TrialCards.LastStand).Value(2), i.Rule(TrialCards.LastStand).Extra));

            TrialInfo none = TrialMessages.Info(V("s2c TrialInfo(none)", Opcodes.S2C.TrialInfo).Bytes);
            Assert.AreEqual((true, TrialState.None, 1000, 0, 0), (none.Open, none.State, none.Hp, none.Hand.Count, none.Offer.Count));

            TrialCharge c = TrialMessages.Charge(V("s2c TrialCharge(charging)", Opcodes.S2C.TrialCharge).Bytes);
            Assert.AreEqual((true, false, false, TrialEvent.None, 4, 4), (c.Charging, c.Stunned, c.Double, c.Event, c.Left, c.Total));
            Assert.AreEqual((3, 4, 7, 5, 200, 600), (c.GuardKind, c.GuardHave, c.GuardNeed, c.CounterKind, c.CounterHave, c.CounterNeed));
            TrialCharge done = TrialMessages.Charge(V("s2c TrialCharge(countered)", Opcodes.S2C.TrialCharge).Bytes);
            Assert.AreEqual((false, true, true, TrialEvent.Countered, 2), (done.Charging, done.Stunned, done.Double, done.Event, done.Rest));
        }

        [Test]
        public void Trial_commands_wait_for_the_reply_and_a_refusal_stops_the_climb()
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
            trials.Climb(true);
            router.Dispatch(TrialFrame("s2c TrialInfo(cards)", Opcodes.S2C.TrialInfo));
            Assert.AreEqual((false, false, true), (trials.Waiting, trials.TakeOpen(), trials.Climber.On));

            trials.Send(TrialClimber.Next(trials.Info));
            router.Dispatch(new Frame(Opcodes.S2C.Refused, SessionMessages.Refused(Opcodes.C2S.Trials)));
            Assert.AreEqual((false, false), (trials.Waiting, trials.Climber.On));

            trials.Climb(true);
            trials.Send(TrialMessages.Enter());
            now = 60;
            trials.Tick();
            Assert.AreEqual((false, false), (trials.Waiting, trials.Climber.On), "quá hạn");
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
            Assert.AreEqual((TrialEvent.Countered, false), (got[0].Trial.Event, got[0].Unusual), "nước vừa Phản chưa được gấp đôi");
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
                charge[charge.Length - 2] = (byte)card;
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

        [Test]
        public void Climber_takes_upgrades_first_and_skips_new_cards_when_the_hand_is_full()
        {
            TrialCard Card(int id, int level) => new TrialCard(id, level);
            TrialInfo With(TrialCard[] hand, params TrialCard[] offer) =>
                new TrialInfo { State = TrialState.Cards, HandMax = 3, Hand = hand, Offer = offer };
            Assert.AreEqual(2, TrialClimber.Choose(With(new[] { Card(1, 1) }, Card(3, 1), Card(5, 1), Card(1, 2))), "lên bậc trước");
            Assert.AreEqual(1, TrialClimber.Choose(With(new TrialCard[0], Card(2, 1), Card(3, 1), Card(1, 1))), "không có thì theo thứ tự");
            Assert.AreEqual(-1, TrialClimber.Choose(With(new[] { Card(1, 1), Card(2, 1), Card(3, 1) }, Card(4, 1), Card(5, 1), Card(6, 1))));
            CollectionAssert.AreEqual(TrialMessages.Enter(), TrialClimber.Next(new TrialInfo { State = TrialState.Ready }));
            CollectionAssert.AreEqual(TrialMessages.Camp(false), TrialClimber.Next(new TrialInfo { State = TrialState.Camp }));
            Assert.IsNull(TrialClimber.Next(new TrialInfo { State = TrialState.Lost }));
        }
    }
}
