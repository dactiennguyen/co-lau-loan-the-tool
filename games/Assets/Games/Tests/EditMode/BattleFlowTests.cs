using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Match3;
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

        sealed class Stage : IBattleStage
        {
            public readonly List<string> Log = new List<string>();
            public int Requests, Sent, Units, Leaves;
            public Move? Hint;

            public void FillBoard(Board board) => Log.Add("fill");
            public void ClearBoard(Board board) => Log.Add("clearboard");
            public void SwapPieces(Move move) => Log.Add("swap");
            public void SwapBack(Move move) => Log.Add("swapback");
            public void ClearWave(Wave wave, int index, int side) => Log.Add("clear" + index);
            public void DropWave(Wave wave) => Log.Add("drop");
            public void ShowTurn(int side, bool changed) => Log.Add("turn" + side);
            public void ClockStarted(int startTick, int turnMs) => Log.Add("clock");
            public void ClockStopped() { }
            public void ShowHint(Move move) => Hint = move;
            public void HideHint() { }
            public void ApplyUnits(MoveResult result) => Units++;
            public void ShowEnd(bool won) => Log.Add(won ? "win" : "lose");
            public void ShowNoMoves() => Log.Add("nomove");
            public void Leave() => Leaves++;
            public void MobGlide(Move move) => Log.Add("glide");
            public void MobCursor(Move move) => Log.Add("cursor");
            public void Waiting(bool on) { }
            public void Sound(string key) { }
            public void SendSwap(Move move) => Sent++;
            public void RequestMobMove() => Requests++;
            public void SendSkill(int skill) => Sent++;
            public void SendItem(int slot) => Sent++;
            public void CastSkill(MoveResult result) => Log.Add("cast" + result.Skill);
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

        [Test]
        public void A_winning_result_shows_the_banner_for_51_ticks_then_leaves_15_ticks_later()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(12);
            BattleFlow flow = Ready(stage, start);
            start.Opponent.Hp = 1;
            Move m = Rules.LegalMoves(flow.Board)[0];
            flow.TryMove(m);
            MoveResult r = battle.PlayerMove(m);
            r.End = true;
            r.Won = true;
            flow.OnResult(r);
            int guard = 0;
            while (flow.State != BattleFlow.End && guard++ < 500) flow.Tick();
            Assert.AreEqual(BattleFlowSpec.End.BannerTicks, flow.Wait);
            Assert.Contains("win", stage.Log);
            Run(flow, BattleFlowSpec.End.BannerTicks + 1);
            Assert.AreEqual(BattleFlow.Leave, flow.State);
            Assert.AreEqual(0, stage.Leaves);
            Run(flow, BattleFlowSpec.End.LeaveTicks + 1);
            Assert.AreEqual(1, stage.Leaves);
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
            Assert.AreEqual(BattleSkillSpec.Open.CastWait, flow.Wait);
            Assert.Contains("cast" + skill, stage.Log);
            Run(flow, BattleSkillSpec.Open.CastWait + 1);
            Assert.AreEqual(BattleFlow.Clear, flow.State);
            Run(flow, 400);
            Assert.AreEqual(1, stage.Units);
            if (r.Reshuffle == null) CollectionAssert.AreEqual(battle.Board.Cells, flow.Board.Cells);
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
    }
}
