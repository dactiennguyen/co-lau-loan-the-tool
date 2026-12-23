using System.Linq;
using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Gói trận đấu (bước 4) so với vector của server: đọc đúng từng trường, và chạy lại viên rơi của chuỗi lượt liên tiếp
    /// (lượt mình, lượt quái, kỹ năng phá ô, lượt cuối) trên bàn của BattleStart ra đúng CRC server gửi mỗi lượt. Bàn client lệch bàn
    /// server ở bất kỳ lượt nào thì test này đỏ.
    /// </summary>
    public partial class NetVectorTests
    {
        /// <summary>Byte của vector <paramref name="key"/> (cho các test khác chạy chuỗi gói thật của server).</summary>
        internal static byte[] Bytes(string key)
        {
            Assert.IsTrue(Vectors.TryGetValue(key, out Vector v), $"Thiếu vector {key}");
            return v.Bytes;
        }

        [Test]
        public void Battle_requests()
        {
            Same(V("c2s Challenge", Opcodes.C2S.Challenge).Bytes, BattleMessages.Challenge(1), "Challenge");
            byte[] move = V("c2s BattleMove", Opcodes.C2S.BattleMove).Bytes;
            Move m = BattleMessages.BattleMove(move, out uint moveSeq);
            Assert.AreEqual(0u, moveSeq, "nước đầu: chưa có gói trận nào sau BattleStart");
            Same(move, BattleMessages.BattleMove(m, moveSeq), "BattleMove");
            byte[] skill = V("c2s BattleSkill", Opcodes.C2S.BattleSkill).Bytes;
            Assert.AreEqual((1000u, 2u), (BattleMessages.BattleSkill(skill, out uint skillSeq), skillSeq));
            Same(skill, BattleMessages.BattleSkill(1000, 2), "BattleSkill");
            Same(V("c2s UseItem(battle)", Opcodes.C2S.UseItem).Bytes, BattleMessages.BattleUseItem(0, 3), "UseItem trong trận");
            Same(V("c2s Flee", Opcodes.C2S.Flee).Bytes, BattleMessages.Flee(), "Flee");
        }

        [Test]
        public void Battle_start()
        {
            BattleStartInfo s = BattleMessages.Start(V("s2c BattleStart", Opcodes.S2C.BattleStart).Bytes);
            Assert.AreEqual((1u, 1u, "Lợn Rừng", 1, 1, 1234), (s.Spawn, s.MobId, s.Name, s.Level, s.Element, s.Sprite));
            Assert.AreEqual((60u, 80u, 0u, 100u, 0u), (s.Player.Hp, s.Player.MaxHp, s.Player.Mp, s.Player.MaxMp, s.Player.Rage));
            Assert.AreEqual(50u, s.Mob.Hp);
            Assert.AreEqual((30, 0), (s.TurnSeconds, s.First));
            Assert.AreEqual(1, s.Kind, "kiểu trận cuối gói: boss thế giới");
            Assert.AreEqual(BattleMessages.Cells, s.Board.Length);
            Assert.IsTrue(s.Board.All(v => v >= Piece.Sword), "bàn mới không có ô trống");

            BattleStart b = BattleWireMapper.ToStart(s);
            Assert.AreEqual((BattleWireMapper.PlayerId, BattleWireMapper.MobId), (b.Player.Id, b.Opponent.Id));
            Assert.AreEqual((60, 80, 0, 100, RemoteBattleSpec.RageFull), (b.Player.Hp, b.Player.HpMax, b.Player.Mana, b.Player.ManaMax, b.Player.PowerMax));
            Assert.IsTrue(b.Opponent.IsMob);
            Assert.AreEqual(1234, b.Opponent.Sprite, "hình quái theo server");
            Assert.AreEqual(("Lợn Rừng", 1, 30, true), (b.Opponent.Name, b.Opponent.Level, b.TurnSeconds, b.PlayerFirst));
            Assert.AreEqual(1, b.Kind, "kiểu trận của server vào BattleStart.Kind");
        }


        [Test]
        public void Battle_turns_replay_to_the_server_board()
        {
            BattleStartInfo s = BattleMessages.Start(V("s2c BattleStart", Opcodes.S2C.BattleStart).Bytes);
            var board = new Board(s.Board);

            BattleTurnInfo t = BattleMessages.Turn(V("s2c BattleTurn", Opcodes.S2C.BattleTurn).Bytes);
            Assert.AreEqual((0, 1, 1u), (t.Side, t.Next, t.Seq));
            Assert.AreEqual(BattleMessages.BattleMove(V("c2s BattleMove", Opcodes.C2S.BattleMove).Bytes), t.Move);
            Assert.IsTrue(Rules.IsLegal(board, t.Move), "nước của server hợp lệ với luật client");
            Replay(board, t, "lượt mình");

            BattleTurnInfo mob = BattleMessages.Turn(V("s2c BattleTurn(mob)", Opcodes.S2C.BattleTurn).Bytes);
            Assert.AreEqual((1, 2u), (mob.Side, mob.Seq));
            Replay(board, mob, "lượt quái");

            BattleCastInfo c = BattleMessages.Cast(V("s2c BattleCast", Opcodes.S2C.BattleCast).Bytes);
            Assert.AreEqual((0, 1000u, "Hỏa Cầu Thuật", 1, 3u), (c.Side, c.Skill, c.Name, c.Level, c.Seq));
            Assert.AreEqual(BattleCastInfo.BreakCells, c.Mode);
            Assert.IsNotEmpty(c.Cells);
            CollectionAssert.AreEqual(c.Cells.OrderBy(x => x).ToArray(), c.Cells, "server gửi ô đã sắp");
            Replay(board, c, "kỹ năng phá ô");

            BattleTurnInfo end = BattleMessages.Turn(V("s2c BattleTurn(end)", Opcodes.S2C.BattleTurn).Bytes);
            Assert.AreEqual(BattleOutcomeInfo.Over, end.Next);
            Replay(board, end, "lượt cuối");
        }

        [Test]
        public void Miss_byte_two_is_a_pet_block()
        {
            // Byte hụt của BattleTurn: 1 hụt, 2 cản đòn (thú cưng), game-server/docs/rules/battle.md#chỉ-số-của-thú-cưng.
            byte[] bytes = (byte[])V("s2c BattleTurn", Opcodes.S2C.BattleTurn).Bytes.Clone();
            int n = bytes[5] << 8 | bytes[6];
            int at = 1 + 4 + 2 + n + 7 * 2 + 4;
            foreach ((byte v, bool missed, bool blocked, int flag) in new[]
            {
                ((byte)1, true, false, BattleFighterSpec.Flags.Miss), ((byte)2, false, true, BattleFighterSpec.Flags.Block),
            })
            {
                bytes[at] = v;
                BattleTurnInfo t = BattleMessages.Turn(bytes);
                Assert.AreEqual((missed, blocked), (t.Missed, t.Blocked), $"byte {v}");
                Assert.AreEqual(flag, BattleWireMapper.Result(t).ColorFlag);
            }
        }

        // Như BattleFlow: đổi chỗ (nước) hay phá ô (kỹ năng), rồi rơi theo danh sách server; xếp lại thì lấy bàn mới.
        static void Replay(Board board, BattleOutcomeInfo o, string what)
        {
            MoveResult r = BattleWireMapper.Result(o);
            if (o is BattleTurnInfo t) board.Swap(t.Move);
            if (r.Fire)
                foreach (int cell in r.Cells) board[cell] = Piece.FireSword;
            Rules.Settle(board, new ListRefill(r.Refill), r.Skill > 0 && !r.Fire ? r.Cells : null);
            if (r.Reshuffle != null)
            {
                Board shuffled = new Board(r.Reshuffle);
                for (int i = 0; i < board.Cells.Length; i++) board[i] = shuffled[i];
            }
            Assert.AreEqual(o.Crc, BoardHash.Crc32(board), $"CRC sau {what}");
        }

        [Test]
        public void Battle_results_become_client_moves()
        {
            MoveResult t = BattleWireMapper.Result(BattleMessages.Turn(V("s2c BattleTurn", Opcodes.S2C.BattleTurn).Bytes));
            Assert.AreEqual((0, 1, false), (t.Side, t.NextSide, t.End));
            Assert.AreEqual(2, t.Units.Count);
            Assert.AreEqual(BattleWireMapper.PlayerId, t.Units[0].Id, "bên ra đòn trước, mang sát thương");
            Assert.AreEqual(UnitChange.Same, t.Units[1].Damage);

            MoveResult mob = BattleWireMapper.Result(BattleMessages.Turn(V("s2c BattleTurn(mob)", Opcodes.S2C.BattleTurn).Bytes));
            Assert.AreEqual(BattleWireMapper.MobId, mob.Units[0].Id);

            BattleCastInfo ci = BattleMessages.Cast(V("s2c BattleCast", Opcodes.S2C.BattleCast).Bytes);
            MoveResult c = BattleWireMapper.Result(ci);
            Assert.AreEqual((1000, false), (c.Skill, c.Fire));
            CollectionAssert.AreEqual(ci.Cells, c.Cells);
            // Hỏa Cầu Thuật phá vùng 2 × 2: mỗi điểm neo là ô trên trái của một vùng nằm trọn trong các ô bị phá.
            Assert.IsNotEmpty(c.Targets);
            foreach (int a in c.Targets)
                foreach (int cell in new[] { a, a + 1, a + 8, a + 9 }) CollectionAssert.Contains(c.Cells, cell);

            MoveResult end = BattleWireMapper.Result(BattleMessages.Turn(V("s2c BattleTurn(end)", Opcodes.S2C.BattleTurn).Bytes));
            Assert.AreEqual((true, -1), (end.End, end.NextSide));

            MoveResult shuffled = BattleWireMapper.Result(BattleMessages.Turn(V("s2c BattleTurn(reshuffle)", Opcodes.S2C.BattleTurn).Bytes));
            Assert.AreEqual(BattleMessages.Cells, shuffled.Reshuffle.Length);
        }

        /// <summary>Hồi sinh (giao thức 7): cờ trong BattleTurn/BattleCast thuộc đối thủ của bên đi, trong BattleBlow thuộc người chơi;
        /// chỉ dòng đó bật <see cref="UnitChange.Revive"/> để BattleController hiện chữ "Hồi sinh".</summary>
        [Test]
        public void Revive_flag_marks_the_fighter_who_came_back()
        {
            Assert.IsFalse(BattleMessages.Turn(V("s2c BattleTurn", Opcodes.S2C.BattleTurn).Bytes).Revived);
            MoveResult t = BattleWireMapper.Result(BattleMessages.Turn(V("s2c BattleTurn(revive)", Opcodes.S2C.BattleTurn).Bytes));
            Assert.AreEqual((BattleWireMapper.PlayerId, false), (t.Units[0].Id, t.Units[0].Revive), "bên đi không hồi sinh");
            Assert.AreEqual((BattleWireMapper.MobId, true), (t.Units[1].Id, t.Units[1].Revive), "đối thủ hồi sinh");

            BattleBlowInfo bi = BattleMessages.Blow(V("s2c BattleBlow(revive)", Opcodes.S2C.BattleBlow).Bytes);
            Assert.IsTrue(bi.Revived);
            Assert.AreNotEqual(BattleOutcomeInfo.Over, bi.Next, "sống lại thì trận còn");
            Assert.Greater(bi.Player.Hp, 0u);
            MoveResult b = BattleWireMapper.BlowResult(bi);
            Assert.AreEqual((BattleWireMapper.PlayerId, true), (b.Units[1].Id, b.Units[1].Revive));
            Assert.IsFalse(BattleWireMapper.BlowResult(BattleMessages.Blow(V("s2c BattleBlow", Opcodes.S2C.BattleBlow).Bytes)).Units[1].Revive);
        }

        [Test]
        public void Battle_item_skip_and_end()
        {
            BattleItemInfo it = BattleMessages.Item(V("s2c BattleItem", Opcodes.S2C.BattleItem).Bytes);
            Assert.AreEqual((0, 1u, "Bình máu nhỏ", 50u, 0u), (it.Side, it.ItemId, it.Name, it.Hp, it.Mp));
            Assert.AreEqual(80u, it.Player.MaxHp);
            Assert.AreEqual(4u, it.Seq);

            Assert.AreEqual((0, 6u), BattleMessages.Skip(V("s2c BattleSkip", Opcodes.S2C.BattleSkip).Bytes));

            BattleEndInfo e = BattleMessages.End(V("s2c BattleEnd", Opcodes.S2C.BattleEnd).Bytes);
            Assert.AreEqual((BattleEndInfo.Won, 12ul, 7ul, 9ul), (e.Result, e.Exp, e.Xu, e.GoldBar));
            Assert.AreEqual(new[] { (41u, 5), (1u, 1) }, e.Drops.Select(d => (d.item, d.qty)).ToArray());
            Assert.IsTrue(e.Drops.All(d => d.name.Length > 0));

            BattleEndInfo fled = BattleMessages.End(V("s2c BattleEnd(fled)", Opcodes.S2C.BattleEnd).Bytes);
            Assert.AreEqual((BattleEndInfo.Fled, 0ul, 0, 0), (fled.Result, fled.Exp, (int)fled.Xu, fled.Drops.Count));
            Assert.AreEqual(0ul, fled.GoldBar, "bỏ chạy không cộng thanh vàng");
        }
    }
}
