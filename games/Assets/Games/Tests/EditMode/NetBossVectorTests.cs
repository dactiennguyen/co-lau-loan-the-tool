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
            { "c2s BossBoard", "c2s BossBoard(any)", "s2c BossHp", "s2c BossBoard", "s2c BossBoard(killed)", "s2c BossBoard(none)" };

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
