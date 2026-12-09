using System;
using Games.Core.Battle.Net;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Gói BattleEnd (S2C 20): cuối gói của giao thức 14 là điểm thanh vàng của trận.</summary>
    public class BattleMessagesTests
    {
        static PacketWriter End(int result, ulong exp, ulong xu, params (uint item, string name, int qty)[] drops)
        {
            PacketWriter w = new PacketWriter().U8(result).U64(exp).U64(xu).U8(drops.Length);
            foreach ((uint item, string name, int qty) in drops) w.U32(item).Str(name).U16(qty);
            return w;
        }

        [Test]
        public void Battle_end_reads_the_gold_points_after_the_drops()
        {
            byte[] won = End(BattleEndInfo.Won, 12, 7, (41u, "Da thú", 5), (1u, "Bình máu nhỏ", 1)).U64(9).ToArray();
            BattleEndInfo e = BattleMessages.End(won);
            Assert.AreEqual((BattleEndInfo.Won, 12ul, 7ul, 9ul), (e.Result, e.Exp, e.Xu, e.GoldBar));
            CollectionAssert.AreEqual(new[] { (41u, "Da thú", 5), (1u, "Bình máu nhỏ", 1) }, e.Drops);

            BattleEndInfo plain = BattleMessages.End(End(BattleEndInfo.Won, 30, 0).U64(1234).ToArray());
            Assert.AreEqual((0ul, 1234ul, 0), (plain.Xu, plain.GoldBar, plain.Drops.Count), "Xu riêng của quái thường là 0; viên vàng cộng thanh vàng");
        }

        [Test]
        public void A_lost_or_fled_battle_carries_no_gold_points()
        {
            foreach (int result in new[] { BattleEndInfo.Lost, BattleEndInfo.Fled })
            {
                BattleEndInfo e = BattleMessages.End(End(result, 0, 0).U64(0).ToArray());
                Assert.AreEqual((result, 0ul, 0ul, 0ul, 0), (e.Result, e.Exp, e.Xu, e.GoldBar, e.Drops.Count));
            }
        }

        [Test]
        public void A_packet_of_the_previous_protocol_is_rejected()
        {
            Assert.Throws<FormatException>(() => BattleMessages.End(End(BattleEndInfo.Won, 12, 7).ToArray()), "thiếu u64 điểm thanh vàng");
            Assert.Throws<FormatException>(() => BattleMessages.End(End(BattleEndInfo.Won, 12, 7).U64(9).U8(0).ToArray()));
        }
    }
}
