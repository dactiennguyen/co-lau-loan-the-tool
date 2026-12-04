using Games.Core.Arena;
using Games.Core.Battle.Net;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Vector byte của Khiêu chiến (C2S 220–221, S2C 220–222): cùng giá trị mẫu với vectors.rs (<c>duel_sample</c>).</summary>
    public partial class NetVectorTests
    {
        static readonly string[] DuelCovered = { "c2s DuelInvite", "c2s DuelAnswer", "s2c DuelInvited", "s2c DuelRefused", "s2c DuelStart" };

        [Test]
        public void Duel_packets()
        {
            Same(V("c2s DuelInvite", Opcodes.C2S.DuelInvite).Bytes, DuelMessages.Invite(CharName, new DuelFlags(true, false)), "DuelInvite");
            Same(V("c2s DuelAnswer", Opcodes.C2S.DuelAnswer).Bytes, DuelMessages.Answer(42, true), "DuelAnswer");

            byte[] invited = V("s2c DuelInvited", Opcodes.S2C.DuelInvited).Bytes;
            DuelInvitation inv = DuelMessages.Invited(invited);
            Assert.AreEqual((42ul, 1001ul, CharName, 105, 2u, 1u, true, true, 20),
                (inv.Id, inv.From, inv.Name, inv.Level, inv.Wins, inv.Losses, inv.Flags.Watch, inv.Flags.NoSkills, inv.Seconds));
            Same(invited, DuelMessages.Invited(inv), "DuelInvited mã hoá lại");

            byte[] refused = V("s2c DuelRefused", Opcodes.S2C.DuelRefused).Bytes;
            Assert.AreEqual(CharName, DuelMessages.Refused(refused));
            Same(refused, DuelMessages.Refused(CharName), "DuelRefused");

            DuelStartInfo start = DuelMessages.Start(V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes);
            Assert.AreEqual((7ul, 1001ul, CharName, 12, false, true), (start.Id, start.Foe.Id, start.Foe.Name, start.Foe.Level, start.Flags.Watch, start.Flags.NoSkills));
            Assert.AreEqual(400700, start.Foe.Look.Weapon, "đồ của đối thủ như PlayerEnter");
            var b = start.Battle;
            Assert.AreEqual((0u, 0u, CharName, 12, 2, 0), (b.Spawn, b.MobId, b.Name, b.Level, b.Element, b.Sprite), "BattleStart không có quái");
            Assert.AreEqual((1662u, 1662u, 1003u, 1003u), (b.Player.Hp, b.Player.MaxHp, b.Mob.Hp, b.Mob.MaxHp), "cả hai vào trận đầy máu");
            Assert.AreEqual((30, 1, 0), (b.TurnSeconds, b.First, b.Kind), "cấp 121 đi trước (bên 1 với người mời)");
            Assert.IsNotEmpty(b.Board);
        }

        /// <summary>
        /// DuelStart tới khi không có trận: <see cref="RemoteBattleSession.DuelOffered"/> (như trận NPC tự mở); nhận bằng Challenge(0) không
        /// gửi gì; trận khiêu chiến ghi ở <see cref="RemoteBattleSession.Duel"/>; lượt của đối thủ tới trước khi nhận được giữ lại; bỏ chạy gửi
        /// Flee. Trận quái sau đó không còn là khiêu chiến.
        /// </summary>
        [Test]
        public void Duel_start_is_offered_like_a_server_opened_battle()
        {
            var router = new PacketRouter();
            var sent = new System.Collections.Generic.List<int>();
            var battle = new RemoteBattleSession(router, (op, _) =>
            {
                sent.Add(op);
                return true;
            }, null);
            DuelStartInfo offered = null;
            battle.DuelOffered += d => offered = d;
            int started = 0;
            battle.Started += (_, info) =>
            {
                started++;
                Assert.AreSame(battle.Duel.Battle, info);
            };
            router.Dispatch(new Frame(Opcodes.S2C.DuelStart, V("s2c DuelStart", Opcodes.S2C.DuelStart).Bytes));
            Assert.IsNotNull(offered);
            Assert.AreSame(offered, battle.Duel);
            Assert.IsTrue(battle.Challenge(offered.Battle.Spawn));
            Assert.IsEmpty(sent, "nhận trận đã mở: không gửi Challenge");
            battle.Tick();
            Assert.AreEqual(1, started);
            Assert.IsTrue(battle.InBattle);
            Assert.AreSame(offered, battle.Duel, "vẫn là khiêu chiến khi đang đánh");
            battle.Surrender();
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.Flee }, sent);

            // Trận NPC tự mở sau đó: không còn là khiêu chiến.
            router.Dispatch(new Frame(Opcodes.S2C.BattleEnd, Bytes("s2c BattleEnd(fled)")));
            router.Dispatch(new Frame(Opcodes.S2C.BattleStart, Bytes("s2c BattleStart")));
            Assert.IsNull(battle.Duel);
        }
    }
}
