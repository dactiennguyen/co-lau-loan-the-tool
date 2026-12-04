using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Dev;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleFlowTests
    {
        bool _buff;

        [SetUp]
        public void Unbuff()
        {
            _buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
        }

        [TearDown]
        public void Rebuff() => OfflineBattle.BuffPlayer = _buff;

        sealed class Stage : FakeStage
        {
            public readonly List<string> Log = new List<string>();
            public readonly List<string> Sounds = new List<string>();
            public int Requests, Sent, Units, Leaves;
            public Move? Hint;
            public bool Settled = true;
            public int CastReturn = 7;

            public override void FillBoard(Board board) => Log.Add("fill");
            public override void ClearBoard(Board board) => Log.Add("clearboard");
            public override void SwapPieces(Move move) => Log.Add("swap");
            public override void SwapBack(Move move) => Log.Add("swapback");
            public override void ClearWave(Wave wave, int index, int side) => Log.Add("clear" + index);
            public override void DropWave(Wave wave) => Log.Add("drop");
            public override void ShowTurn(int side, bool changed) => Log.Add("turn" + side);
            public override void ShowCount(int side, int count) => Log.Add("count" + side + "x" + count);
            public override void ClockStarted(int startTick, int turnMs) => Log.Add("clock");
            public override void ShowHint(Move move) => Hint = move;
            public override void ApplyUnits(MoveResult result) => Units++;
            public override bool FightersSettled => Settled;
            public override void TakeEnd(bool won) => Log.Add("take");
            public override void ShowEnd(bool won) => Log.Add(won ? "win" : "lose");
            public override void ShowNoMoves() => Log.Add("nomove");
            public override void Leave() => Leaves++;
            public override void MobGlide(Move move) => Log.Add("glide");
            public override void MobCursor(Move move) => Log.Add("cursor");
            public override void Sound(string key) => Sounds.Add(key);
            public override void SendSwap(Move move) => Sent++;
            public override void RequestMobMove() => Requests++;
            public override void SendSkill(int skill) => Sent++;
            public override void SendItem(int slot) => Sent++;

            public override int CastSkill(MoveResult result)
            {
                Log.Add("cast" + result.Skill);
                return CastReturn;
            }
        }

        static (OfflineBattle battle, BattleStart start) Open(int seed, bool playerFirst = true)
        {
            var battle = new OfflineBattle(new Random(seed));
            BattleStart start = battle.Open("hero", 3, new BattleTarget { MobId = "mob1", Name = "Gà Điên", Level = 1, Button = playerFirst });
            return (battle, start);
        }

        static void Run(BattleFlow f, int ticks)
        {
            for (int i = 0; i < ticks; i++) f.Tick();
        }

        static BattleFlow Ready(Stage stage, BattleStart start)
        {
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            flow.OnTurn(start.PlayerFirst);
            Run(flow, BattleFlowSpec.FillWait + 1 + 1 + BattleFlowSpec.TurnWaitPlayer + 1);
            return flow;
        }

        static Move Invalid(Board b)
        {
            for (int r = 0; r < b.Size; r++)
                for (int c = 0; c + 1 < b.Size; c++)
                {
                    var m = new Move(r, c, r, c + 1);
                    if (!Rules.IsLegal(b, m)) return m;
                }
            throw new InvalidOperationException("no invalid move");
        }

        [Test]
        public void The_battle_opens_with_the_fill_wait_then_the_turn_banner_then_input()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(3);
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            flow.OnTurn(true);
            Assert.AreEqual(BattleFlow.Fill, flow.State);
            Assert.AreEqual(BattleFlowSpec.FillWait, flow.Wait);
            Run(flow, BattleFlowSpec.FillWait + 1);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.AreEqual(BattleFlowSpec.TurnWaitPlayer, flow.Wait);
            Run(flow, BattleFlowSpec.TurnWaitPlayer + 1);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Assert.IsTrue(flow.AcceptsInput);
            CollectionAssert.AreEqual(new[] { "fill", "turn0", "clock" }, stage.Log);
        }

        [Test]
        public void An_invalid_swap_slides_over_and_back_and_reaches_idle_after_ten_updates()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(5);
            BattleFlow flow = Ready(stage, start);
            Move bad = Invalid(flow.Board);
            short[] before = (short[])flow.Board.Cells.Clone();
            Assert.IsTrue(flow.TryMove(bad));
            Assert.AreEqual(0, stage.Sent);
            Assert.AreEqual(BattleFlow.Swap, flow.State);
            Run(flow, 9);
            Assert.AreEqual(BattleFlow.SwapBack, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            CollectionAssert.AreEqual(before, flow.Board.Cells);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Assert.Contains("swapback", stage.Log);
        }

        [Test]
        public void Input_is_refused_outside_the_input_state()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(6);
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            Assert.IsFalse(flow.TryMove(new Move(0, 0, 0, 1)));
        }

        [Test]
        public void A_valid_swap_waits_for_the_result_then_clears_drops_and_scans_each_wave()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(7);
            BattleFlow flow = Ready(stage, start);
            Move m = Rules.LegalMoves(flow.Board)[0];
            Assert.IsTrue(flow.TryMove(m));
            Assert.AreEqual(1, stage.Sent);
            Run(flow, 10);
            Assert.AreEqual(BattleFlow.Swap, flow.State);
            Assert.IsTrue(flow.Awaiting);
            MoveResult r = battle.PlayerMove(m);
            flow.OnResult(r);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Clear, flow.State);
            Assert.AreEqual(BattleFlowSpec.ClearWait, flow.Wait);
            int waves = flow.Waves.Count;
            Run(flow, BattleFlowSpec.ClearWait + 1);
            Assert.AreEqual(BattleFlow.Drop, flow.State);
            int rows = BattleFlow.DropRows(flow.Waves[0], 8);
            Assert.AreEqual(PieceMotion.DropTicks(BattleBoardSpec.Cell * rows) + BattleFlowSpec.DropExtra, flow.Wait);
            Run(flow, 400);
            Assert.AreEqual(waves, stage.Log.FindAll(x => x == "drop").Count);
            Assert.AreEqual(1, stage.Units);
            if (r.Reshuffle == null) CollectionAssert.AreEqual(battle.Board.Cells, flow.Board.Cells);
        }

        [Test]
        public void The_first_mob_turn_requests_a_move_25_ticks_after_the_turn_and_swaps_20_ticks_after_the_reply()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(9, false);
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            flow.OnTurn(false);
            Run(flow, BattleFlowSpec.FillWait + 1);
            Assert.AreEqual(0, stage.Requests);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.AreEqual(0, stage.Requests, "lượt đầu trận: sqh.b = 25");
            Assert.AreEqual(BattleFlowSpec.Mob.RequestDelay, flow.MobDelay);
            Run(flow, BattleFlowSpec.Mob.RequestDelay - 1);
            Assert.AreEqual(0, stage.Requests);
            flow.Tick();
            Assert.AreEqual(1, stage.Requests);
            Run(flow, BattleFlowSpec.TurnWaitMob + 1);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Assert.IsFalse(flow.AcceptsInput);
            flow.OnResult(battle.MobMove());
            flow.Tick();
            Assert.Contains("glide", stage.Log);
            Assert.AreEqual(BattleFlowSpec.Mob.GlidePause, flow.Pause);
            Run(flow, BattleFlowSpec.Mob.GlidePause - 1);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Swap, flow.State);
            Assert.Contains("cursor", stage.Log);
        }

        static int Ticks(int ms) => (ms + BattleFlowSpec.TickMs - 1) / BattleFlowSpec.TickMs;

        [Test]
        public void Auto_waits_700_to_1400_ms_before_the_first_move()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(3);
            var flow = new BattleFlow(stage, start, new Random(1), new Random(7));
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 1 + 1 + BattleFlowSpec.TurnWaitPlayer + 1);
            Assert.IsTrue(flow.AcceptsInput);
            flow.SetAuto(true);
            int ms = BattleFlowSpec.Auto.BaseMs + new Random(7).Next(BattleFlowSpec.Auto.SpreadMs + 1);
            Assert.AreEqual(Ticks(ms), flow.AutoDelay, "com.mh.a.sqa.a6 0x19aec90: m = 700 + nextInt(701), chưa có gói (x<1 → l+m)");
        }

        [Test]
        public void Auto_waits_2650_ms_after_the_last_result_arrived()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(9, false);
            var flow = new BattleFlow(stage, start, new Random(1), new Random(7));
            flow.Begin();
            flow.OnTurn(false);
            Run(flow, 400);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            int arrived = flow.Now;
            flow.OnResult(battle.MobMove());
            Run(flow, 1);
            for (int i = 0; i < 400 && flow.State != BattleFlow.Input; i++) flow.Tick();
            flow.OnTurn(true);
            for (int i = 0; i < 400 && !flow.AcceptsInput; i++) flow.Tick();
            Assert.IsTrue(flow.AcceptsInput);
            flow.SetAuto(true);
            int rolled = Ticks(BattleFlowSpec.Auto.BaseMs + new Random(7).Next(BattleFlowSpec.Auto.SpreadMs + 1));
            int gate = arrived + Ticks(BattleFlowSpec.Auto.AfterResultMs + BattleFlowSpec.Auto.GapMs) - flow.Now;
            Assert.Greater(gate, 0);
            Assert.AreEqual(Math.Max(rolled, gate), flow.AutoDelay, "sqa.a7 0x19af690: max(l+m, z+150+x), x = sqg.e 2500");
        }

        [Test]
        public void A_turn_change_during_input_shows_the_banner_for_the_other_side()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(10);
            BattleFlow flow = Ready(stage, start);
            flow.OnTurn(false);
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.AreEqual(BattleFlowSpec.TurnWaitMob, flow.Wait);
            Assert.AreEqual(1, flow.Side);
        }

        [Test]
        public void The_hint_shows_once_after_ten_seconds_of_the_player_turn()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(11);
            BattleFlow flow = Ready(stage, start);
            int needed = BattleFlowSpec.HintMs / BattleFlowSpec.TickMs;
            Run(flow, needed - flow.TurnElapsedMs / BattleFlowSpec.TickMs - 1);
            Assert.IsNull(stage.Hint);
            Run(flow, 2);
            Assert.IsNotNull(stage.Hint);
            Assert.IsTrue(Rules.IsLegal(flow.Board, stage.Hint.Value));
        }

        static (Stage stage, BattleFlow flow, MoveResult r) Ending(bool won, bool settled)
        {
            var stage = new Stage { Settled = settled };
            (OfflineBattle battle, BattleStart start) = Open(12);
            BattleFlow flow = Ready(stage, start);
            start.Opponent.Hp = 1;
            Move m = Rules.LegalMoves(flow.Board)[0];
            flow.TryMove(m);
            MoveResult r = battle.PlayerMove(m);
            r.End = true;
            r.Won = won;
            r.Reward = new BattleReward { Won = won, Exp = 8, Money = 4, Bonus = 3 };
            flow.OnResult(r);
            int guard = 0;
            while (stage.Units == 0 && guard++ < 500) flow.Tick();
            Assert.AreEqual(1, stage.Units, "kết quả cuối đã áp");
            return (stage, flow, r);
        }

        [Test]
        public void The_end_is_taken_at_T_shows_the_banner_at_T31_and_leaves_at_T47()
        {
            foreach (bool won in new[] { true, false })
            {
                (Stage stage, BattleFlow flow, MoveResult r) = Ending(won, false);
                flow.Tick();
                stage.Settled = true;
                flow.Tick();
                Assert.AreEqual(BattleFlow.End, flow.State, "T: sqnc.w lấy gói hết trận, a48 → d(9)");
                Assert.AreEqual(BattleFlowSpec.End.PauseTicks, flow.Wait, "d(9): E = 30 (0x14c7c24)");
                Assert.AreEqual(1, stage.Log.FindAll(x => x == "take").Count);
                Assert.AreSame(r.Reward, flow.Reward);
                string banner = won ? "win" : "lose";
                for (int t = 1; t <= 30; t++)
                {
                    flow.Tick();
                    Assert.IsFalse(stage.Log.Contains(banner), "T+" + t + ": chưa banner");
                    Assert.AreEqual(BattleFlow.End, flow.State);
                }
                flow.Tick();
                Assert.Contains(banner, stage.Log, "T+31: sqmx.g(i), sqll.h(i)");
                Assert.AreEqual(BattleFlow.Leave, flow.State, "T+31: d(16) cùng lần");
                Assert.AreEqual(BattleFlowSpec.End.LeaveTicks, flow.Wait, "d(16): E = 15 đè lên 51 (0x14c83a8)");
                for (int t = 32; t <= 46; t++)
                {
                    flow.Tick();
                    Assert.AreEqual(0, stage.Leaves, "T+" + t);
                }
                flow.Tick();
                Assert.AreEqual(1, stage.Leaves, "T+47: sqma.b() → sqnc.o() → exitGame");
                Assert.AreEqual(BattleFlow.Gone, flow.State);
            }
        }

        [Test]
        public void The_end_waits_in_idle_while_a_fighter_is_still_moving()
        {
            (Stage stage, BattleFlow flow, MoveResult _) = Ending(true, false);
            Assert.IsTrue(flow.Ended);
            Assert.IsFalse(flow.AcceptsInput);
            for (int t = 0; t < 200; t++)
            {
                flow.Tick();
                Assert.AreEqual(BattleFlow.Idle, flow.State, "sqnc.w 0x155f904 / 0x155fcc0: a[0].f() và a[1].f() phải đúng");
            }
            Assert.IsFalse(stage.Log.Contains("take"));
            Assert.IsFalse(stage.Log.Contains("win"));
            stage.Settled = true;
            flow.Tick();
            Assert.AreEqual(BattleFlow.End, flow.State);
            Assert.Contains("take", stage.Log);
        }

        [Test]
        public void With_both_fighters_idle_the_end_is_taken_on_the_tick_the_last_result_is_applied()
        {
            (Stage stage, BattleFlow flow, MoveResult _) = Ending(true, true);
            Assert.AreEqual(BattleFlow.End, flow.State);
            Assert.AreEqual(BattleFlowSpec.End.PauseTicks, flow.Wait);
            Assert.Contains("take", stage.Log);
        }

        [Test]
        public void The_end_packet_carries_exp_money_x_and_n_pairs_and_the_gain_is_exp_minus_x_when_won()
        {
            byte[] data = new PacketWriter().U32(8).U32(4).U32(3).U32(2).U32(10).U32(20).U32(30).U32(40).ToArray();
            BattleReward w = BattleReward.Read(true, new PacketReader(data));
            Assert.AreEqual((8, 4, 3, 0), (w.Exp, w.Money, w.Bonus, w.Extra), "sqpv.a53 0x18cdac4: w (w28), y ([sp,0x14]), x ([sp,0x10]), z = 0 (stur wzr 0x18cf330)");
            CollectionAssert.AreEqual(new[] { 10, 30 }, w.From);
            CollectionAssert.AreEqual(new[] { 20, 40 }, w.To);
            Assert.AreEqual(5, new ResultDialogModel(w, ResultLayout.At(1068, 500), 0).Q, "hộp thưởng lấy Q = sqdn.k từ cùng mô hình");
            Assert.AreEqual(5, w.Gain, "sqnc.a48: sqdn.k = w − x khi thắng");
            BattleReward l = BattleReward.Read(false, new PacketReader(data));
            Assert.AreEqual(0, l.Gain, "thua: sqdn.k = 0");
            Assert.AreEqual(4, l.Money);
        }

        [Test]
        public void A_player_skill_waits_for_its_result_then_casts_clears_and_applies_once()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            start.Player.Mana = 100;
            int skill = start.Player.Skills[0];
            Assert.IsTrue(flow.TryCast(skill));
            Assert.AreEqual(1, stage.Sent);
            Run(flow, 5);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            MoveResult r = battle.PlayerSkill(skill);
            Assert.IsNotNull(r);
            flow.OnResult(r);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Skill, flow.State);
            int wait = SkillScript.CastWait(skill, stage.CastReturn);
            Assert.AreEqual(wait, flow.Wait);
            Assert.Contains("cast" + skill, stage.Log);
            Run(flow, wait + 1);
            Assert.AreEqual(BattleFlow.Clear, flow.State);
            Run(flow, 400);
            Assert.AreEqual(1, stage.Units);
            if (r.Reshuffle == null) CollectionAssert.AreEqual(battle.Board.Cells, flow.Board.Cells);
        }

        [Test]
        public void A_skill_result_waits_in_idle_until_both_fighters_rest()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            start.Player.Mana = 100;
            int skill = start.Player.Skills[0];
            Assert.IsTrue(flow.TryCast(skill));
            stage.Settled = false;
            flow.OnResult(battle.PlayerSkill(skill));
            for (int t = 0; t < 50; t++)
            {
                flow.Tick();
                Assert.AreEqual(BattleFlow.Idle, flow.State, "sqnc.w 0x155f904 / 0x155fcc0 trước nhánh s2c/20 0x156db80");
            }
            Assert.IsFalse(stage.Log.Contains("cast" + skill));
            stage.Settled = true;
            flow.Tick();
            Assert.AreEqual(BattleFlow.Skill, flow.State);
            Assert.Contains("cast" + skill, stage.Log);
        }

        [Test]
        public void Only_the_skill_state_paces_the_pieces_like_sqmx_N()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            Assert.IsFalse(flow.PacedPieces, "trạng thái 8: d(8) → sqmx.a(false)");
            start.Player.Mana = 100;
            int skill = start.Player.Skills[0];
            Assert.IsTrue(flow.TryCast(skill));
            Assert.IsFalse(flow.PacedPieces, "trạng thái 15");
            flow.OnResult(battle.PlayerSkill(skill));
            flow.Tick();
            Assert.AreEqual(BattleFlow.Skill, flow.State);
            Assert.IsTrue(flow.PacedPieces, "d(11) → sqmx.a(true) 0x14cb5e0");
            int wait = SkillScript.CastWait(skill, stage.CastReturn);
            for (int i = 0; i < wait; i++)
            {
                flow.Tick();
                Assert.IsTrue(flow.PacedPieces, "N giữ suốt trạng thái 11");
            }
            flow.Tick();
            Assert.AreNotEqual(BattleFlow.Skill, flow.State);
            Assert.IsFalse(flow.PacedPieces, "d(3)/d(5) → sqmx.a(false)");
        }

        [Test]
        public void A_swap_plays_no_sound_and_only_the_swap_back_plays_swap_fail()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(5);
            BattleFlow flow = Ready(stage, start);
            stage.Sounds.Clear();
            Move bad = Invalid(flow.Board);
            Assert.IsTrue(flow.TryMove(bad));
            CollectionAssert.IsEmpty(stage.Sounds, "d(1) 0x14c4cf0: không gọi sqnj; chuỗi board_swap chỉ có trong bảng sqfp");
            Run(flow, 10);
            CollectionAssert.AreEqual(new[] { BattleFlow.SoundFail }, stage.Sounds, "d(2) 0x14c7e44");
            var stage2 = new Stage();
            (_, BattleStart start2) = Open(7);
            BattleFlow flow2 = Ready(stage2, start2);
            stage2.Sounds.Clear();
            Assert.IsTrue(flow2.TryMove(Rules.LegalMoves(flow2.Board)[0]));
            CollectionAssert.IsEmpty(stage2.Sounds);
        }

        [Test]
        public void A_mob_skill_result_casts_without_the_cursor_glide()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(15, false);
            var flow = new BattleFlow(stage, start, new Random(1));
            flow.Begin();
            flow.OnTurn(false);
            Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitMob + 1);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            start.Opponent.Mana = 100;
            MoveResult r = null;
            for (int i = 0; i < 200 && (r == null || r.Skill != 4000); i++)
            {
                var b = new OfflineBattle(new Random(100 + i));
                b.Open("hero", 3, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 4, Button = false });
                b.Start.Opponent.Mana = 100;
                r = b.MobMove();
                if (r != null && r.Skill == 4000) battle = b;
            }
            Assert.AreEqual(4000, r.Skill);
            Assert.IsTrue(r.Cells.Count >= 4);
            flow.OnResult(r);
            flow.Tick();
            flow.Tick();
            Assert.AreEqual(BattleFlow.Skill, flow.State);
            Assert.IsFalse(stage.Log.Contains("glide"));
        }

        [Test]
        public void New_pieces_of_a_column_start_at_rows_minus_two_minus_three_and_up()
        {
            var w = new Wave();
            w.Spawns.Add(new Spawn(7 * 8 + 2, 1));
            w.Spawns.Add(new Spawn(6 * 8 + 2, 1));
            w.Spawns.Add(new Spawn(7 * 8 + 3, 1));
            List<(int cell, int startRow)> s = BattleFlow.SpawnStarts(w, 8);
            Assert.AreEqual(-2, s[0].startRow);
            Assert.AreEqual(-3, s[1].startRow);
            Assert.AreEqual(-2, s[2].startRow);
            Assert.AreEqual(9, BattleFlow.DropRows(w, 8));
        }

        [Test]
        public void An_item_waits_for_its_result_then_applies_the_units_and_ends_the_turn()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(11);
            BattleFlow flow = Ready(stage, start);
            start.Player.Hp = 40;
            int slot = start.Items[0].Slot;
            Assert.IsTrue(flow.TryItem(slot));
            Assert.AreEqual(1, stage.Sent);
            Assert.IsFalse(flow.AcceptsInput);
            Run(flow, 5);
            Assert.AreEqual(0, stage.Units);
            MoveResult r = battle.PlayerItem(slot);
            Assert.AreEqual(slot, r.Item);
            Assert.AreEqual(40 + OfflineBattleSpec.PlayerHp * OfflineBattleSpec.Items.HealPercent / 100, start.Player.Hp);
            Assert.AreEqual(1, battle.Side);
            flow.OnResult(r);
            Run(flow, 2);
            Assert.AreEqual(1, stage.Units);
            Assert.IsFalse(flow.AcceptsInput);
        }

        [Test]
        public void An_item_result_before_the_turn_packet_still_hands_the_turn_to_the_mob()
        {
            // Online (RemoteBattle.OnItem): kết quả bình diễn ở tick sau, lượt quái tới thêm một tick sau nữa. Trước đây cờ chờ
            // không tắt nên trận đứng im ở Idle, không hỏi nước quái, và server ngắt kết nối khi client im lặng.
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(11);
            BattleFlow flow = Ready(stage, start);
            start.Player.Hp = 40;
            int slot = start.Items[0].Slot;
            Assert.IsTrue(flow.TryItem(slot));
            MoveResult r = battle.PlayerItem(slot);
            flow.OnResult(r);
            Run(flow, 2);
            Assert.AreEqual(1, stage.Units);
            flow.OnTurn(false);
            Run(flow, BattleFlowSpec.TurnWaitPlayer + BattleFlowSpec.TurnWaitMob + 40);
            Assert.AreNotEqual(BattleFlow.Idle, flow.State, "trận đứng im sau khi dùng bình");
            Assert.Greater(stage.Requests, 0, "lượt quái phải hỏi nước của quái");
        }

        [Test]
        public void The_offline_bag_holds_both_potions_and_refuses_an_empty_slot_or_the_mob_turn()
        {
            (OfflineBattle battle, BattleStart start) = Open(12);
            Assert.AreEqual(OfflineBattleSpec.Items.Slots.Length, start.Items.Count);
            Assert.IsNull(battle.PlayerItem(99));
            BattleItem mana = start.Items.Find(x => x.ItemId == OfflineBattleSpec.Items.Mana);
            MoveResult r = battle.PlayerItem(mana.Slot);
            Assert.AreEqual(OfflineBattleSpec.Items.ManaGain, start.Player.Mana);
            Assert.AreEqual(OfflineBattleSpec.Items.NoDamage, r.Units[0].Damage);
            Assert.IsNull(battle.PlayerItem(mana.Slot));
        }

        [Test]
        public void The_player_turn_times_out_into_idle_until_the_server_hands_over_the_turn()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(11);
            BattleFlow flow = Ready(stage, start);
            Run(flow, flow.TurnRemainingMs / BattleFlowSpec.TickMs - 1);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Run(flow, 2);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            Assert.IsFalse(flow.AcceptsInput);
            Run(flow, 20);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            flow.OnTurn(false);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.AreEqual(1, flow.Side);
        }

        [Test]
        public void Only_battle_kind_0_times_out_the_player_turn()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(11);
            start.Kind = 9;
            BattleFlow flow = Ready(stage, start);
            Run(flow, flow.TurnRemainingMs / BattleFlowSpec.TickMs + 20);
            Assert.AreEqual(BattleFlow.Input, flow.State);
        }

        [Test]
        public void A_world_boss_battle_from_the_server_keeps_input_open_after_the_turn_runs_out()
        {
            BattleStart boss = RemoteBattle.ToStart(BattleMessages.Start(NetVectorTests.Bytes("s2c BattleStart")));
            Assert.AreEqual(1, boss.Kind);
            Assert.IsTrue(boss.PlayerFirst);
            var stage = new Stage();
            BattleFlow flow = Ready(stage, boss);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Run(flow, flow.TurnRemainingMs / BattleFlowSpec.TickMs + 20);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            Assert.IsTrue(flow.AcceptsInput);

            BattleStart mob = RemoteBattle.ToStart(BattleMessages.Start(NetVectorTests.Bytes("s2c BattleStart")));
            mob.Kind = 0;
            flow = Ready(new Stage(), mob);
            Run(flow, flow.TurnRemainingMs / BattleFlowSpec.TickMs + 20);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
        }
    }
}
