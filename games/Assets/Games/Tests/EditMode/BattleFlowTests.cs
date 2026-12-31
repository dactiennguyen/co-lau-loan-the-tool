using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Ai;
using Games.Core.Battle.Net;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Net;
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
            public bool ThrowOnUnits;
            public override void ApplyUnits(MoveResult result)
            {
                Units++;
                if (ThrowOnUnits) throw new InvalidOperationException("màn lỗi");
            }
            public override bool FightersSettled => Settled;
            public int Shows;
            public override void ShowBlow(MoveResult blow)
            {
                Shows++;
                Log.Add("blow");
            }
            public int Settles;
            public override void SettleFighters()
            {
                Settles++;
                Settled = true;
            }
            public override void TakeEnd(bool won) => Log.Add("take");
            public override void ShowEnd(bool won) => Log.Add(won ? "win" : "lose");
            public override void ShowNoMoves() => Log.Add("nomove");
            public override void Leave() => Leaves++;
            public override void MobGlide(Move move) => Log.Add("glide");
            public override void MobCursor(Move move) => Log.Add("cursor");
            public override void AutoGlide(Move move) => Log.Add("auto glide");
            public override void Sound(string key) => Sounds.Add(key);
            /// <summary>false: giả gửi không được (mất kết nối, không còn trong trận).</summary>
            public bool SendFails;
            public override bool SendSwap(Move move)
            {
                Sent++;
                return !SendFails;
            }
            public override void RequestMobMove() => Requests++;
            public override bool SendSkill(int skill)
            {
                Sent++;
                return !SendFails;
            }

            public override bool SendItem(int slot)
            {
                Sent++;
                return !SendFails;
            }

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
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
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
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(true);
            Assert.AreEqual(BattleState.Fill, flow.State);
            Assert.AreEqual(BattleFlowSpec.FillWait, flow.Wait);
            Run(flow, BattleFlowSpec.FillWait + 1);
            Assert.AreEqual(BattleState.Idle, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleState.Turn, flow.State);
            Assert.AreEqual(BattleFlowSpec.TurnWaitPlayer, flow.Wait);
            Run(flow, BattleFlowSpec.TurnWaitPlayer + 1);
            Assert.AreEqual(BattleState.Input, flow.State);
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
            Assert.AreEqual(BattleState.Swap, flow.State);
            Run(flow, 9);
            Assert.AreEqual(BattleState.SwapBack, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleState.Idle, flow.State);
            CollectionAssert.AreEqual(before, flow.Board.Cells);
            flow.Tick();
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.Contains("swapback", stage.Log);
        }

        [Test]
        public void Input_is_refused_outside_the_input_state()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(6);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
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
            Assert.AreEqual(BattleState.Swap, flow.State);
            Assert.IsTrue(flow.Awaiting);
            MoveResult r = battle.PlayerMove(m);
            flow.OnResult(r);
            flow.Tick();
            Assert.AreEqual(BattleState.Clear, flow.State);
            Assert.AreEqual(BattleFlowSpec.ClearWait, flow.Wait);
            int waves = flow.Waves.Count;
            Run(flow, BattleFlowSpec.ClearWait + 1);
            Assert.AreEqual(BattleState.Drop, flow.State);
            int rows = BattlePacing.DropRows(flow.Waves[0], 8);
            Assert.AreEqual(BattlePacing.DropTicks(BattleBoardSpec.Cell * rows) + BattleFlowSpec.DropExtra, flow.Wait);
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
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(false);
            Run(flow, BattleFlowSpec.FillWait + 1);
            Assert.AreEqual(0, stage.Requests);
            flow.Tick();
            Assert.AreEqual(BattleState.Turn, flow.State);
            Assert.AreEqual(0, stage.Requests, "lượt đầu trận: sqh.b = 25");
            Assert.AreEqual(BattleFlowSpec.Mob.RequestDelay, flow.MobDelay);
            Run(flow, BattleFlowSpec.Mob.RequestDelay - 1);
            Assert.AreEqual(0, stage.Requests);
            flow.Tick();
            Assert.AreEqual(1, stage.Requests);
            Run(flow, BattleFlowSpec.TurnWaitMob + 1);
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.IsFalse(flow.AcceptsInput);
            flow.OnResult(battle.MobMove());
            flow.Tick();
            Assert.Contains("glide", stage.Log);
            Assert.AreEqual(BattleFlowSpec.Mob.GlidePause, flow.Pause);
            Run(flow, BattleFlowSpec.Mob.GlidePause - 1);
            Assert.AreEqual(BattleState.Input, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleState.Swap, flow.State);
            Assert.Contains("cursor", stage.Log);
        }

        static int Ticks(int ms) => (ms + BattleFlowSpec.TickMs - 1) / BattleFlowSpec.TickMs;

        [Test]
        public void Auto_waits_1000_ms_before_the_first_move()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(3);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 1 + 1 + BattleFlowSpec.TurnWaitPlayer + 1);
            Assert.IsTrue(flow.AcceptsInput);
            flow.SetAuto(true);
            Assert.AreEqual(Ticks(BattleFlowSpec.Auto.MoveMs), flow.AutoDelay, "bản làm lại: đúng 1 s, không ngẫu nhiên");
        }

        [Test]
        public void An_auto_swap_glides_our_cursor_to_the_source_and_swaps_20_ticks_later()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(3);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 1 + 1 + BattleFlowSpec.TurnWaitPlayer + 1);
            flow.SetAuto(true);
            Run(flow, flow.AutoDelay);
            Assert.Contains("auto glide", stage.Log, "khác game gốc có chủ ý (07/12): thấy con trỏ xanh trước khi tráo");
            Assert.AreEqual(BattleFlowSpec.Auto.CursorPause, flow.AutoPause);
            Run(flow, BattleFlowSpec.Auto.CursorPause - 1);
            Assert.AreEqual(BattleState.Input, flow.State);
            flow.Tick();
            Assert.AreEqual(BattleState.Swap, flow.State);
            Assert.AreEqual(0, flow.AutoPause);
        }

        [Test]
        public void Stopping_auto_while_the_cursor_glides_drops_the_auto_swap()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(3);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 1 + 1 + BattleFlowSpec.TurnWaitPlayer + 1);
            flow.SetAuto(true);
            Run(flow, flow.AutoDelay);
            Assert.Greater(flow.AutoPause, 0);
            flow.StopAutoThisBattle();
            Assert.AreEqual(0, flow.AutoPause);
            Run(flow, BattleFlowSpec.Auto.CursorPause);
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.IsTrue(flow.AcceptsInput);
        }

        [Test]
        public void Auto_still_waits_2650_ms_after_the_last_result_arrived()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(9, false);
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(false);
            Run(flow, 400);
            Assert.AreEqual(BattleState.Input, flow.State);
            int arrived = flow.Now;
            flow.OnResult(battle.MobMove());
            Run(flow, 1);
            for (int i = 0; i < 400 && flow.State != BattleState.Input; i++) flow.Tick();
            flow.OnTurn(true);
            for (int i = 0; i < 400 && !flow.AcceptsInput; i++) flow.Tick();
            Assert.IsTrue(flow.AcceptsInput);
            flow.SetAuto(true);
            int gate = arrived + Ticks(BattleFlowSpec.Auto.AfterResultMs + BattleFlowSpec.Auto.GapMs) - flow.Now;
            Assert.Greater(gate, 0);
            Assert.AreEqual(Math.Max(Ticks(BattleFlowSpec.Auto.MoveMs), gate), flow.AutoDelay, "sqa.a7 0x19af690: max(1 s, z+150+x), x = sqg.e 2500 giữ như game gốc");
        }

        // docs/app/battle-skills.md#nhịp-tự-chơi-trận-tính-giờ
        [Test]
        public void A_timed_fight_keeps_the_same_auto_pace()
        {
            (_, BattleStart start) = Open(3);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(new Stage(), start);
            flow.SetAuto(true);
            Assert.AreEqual(Ticks(BattleFlowSpec.Auto.MoveMs), flow.AutoDelay);
            Run(flow, flow.AutoDelay);
            Assert.AreEqual(BattleFlowSpec.Auto.CursorPause, flow.AutoPause);
        }

        [Test]
        public void A_turn_change_during_input_shows_the_banner_for_the_other_side()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(10);
            BattleFlow flow = Ready(stage, start);
            flow.OnTurn(false);
            Assert.AreEqual(BattleState.Turn, flow.State);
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
                Assert.AreEqual(BattleState.End, flow.State, "T: sqnc.w lấy gói hết trận, a48 → d(9)");
                Assert.AreEqual(BattleFlowSpec.End.PauseTicks, flow.Wait, "d(9): E = 30 (0x14c7c24)");
                Assert.AreEqual(1, stage.Log.FindAll(x => x == "take").Count);
                Assert.AreSame(r.Reward, flow.Reward);
                string banner = won ? "win" : "lose";
                for (int t = 1; t <= 30; t++)
                {
                    flow.Tick();
                    Assert.IsFalse(stage.Log.Contains(banner), "T+" + t + ": chưa banner");
                    Assert.AreEqual(BattleState.End, flow.State);
                }
                flow.Tick();
                Assert.Contains(banner, stage.Log, "T+31: sqmx.g(i), sqll.h(i)");
                Assert.AreEqual(BattleState.Leave, flow.State, "T+31: d(16) cùng lần");
                Assert.AreEqual(BattleFlowSpec.End.LeaveTicks, flow.Wait, "d(16): E = 15 đè lên 51 (0x14c83a8)");
                for (int t = 32; t <= 46; t++)
                {
                    flow.Tick();
                    Assert.AreEqual(0, stage.Leaves, "T+" + t);
                }
                flow.Tick();
                Assert.AreEqual(1, stage.Leaves, "T+47: sqma.b() → sqnc.o() → exitGame");
                Assert.AreEqual(BattleState.Gone, flow.State);
            }
        }

        [Test]
        public void The_end_waits_in_idle_while_a_fighter_is_still_moving()
        {
            (Stage stage, BattleFlow flow, MoveResult _) = Ending(true, false);
            Assert.IsTrue(flow.Ended);
            Assert.IsFalse(flow.AcceptsInput);
            for (int t = 0; t < BattleFlowSpec.End.SettleTicks - 2; t++)
            {
                flow.Tick();
                Assert.AreEqual(BattleState.Idle, flow.State, "sqnc.w 0x155f904 / 0x155fcc0: a[0].f() và a[1].f() phải đúng");
            }
            Assert.IsFalse(stage.Log.Contains("take"));
            Assert.IsFalse(stage.Log.Contains("win"));
            stage.Settled = true;
            flow.Tick();
            Assert.AreEqual(BattleState.End, flow.State);
            Assert.Contains("take", stage.Log);
            Assert.AreEqual(0, stage.Settles);
        }

        [Test]
        public void No_move_is_taken_while_our_late_result_glides_in_like_a_mob_move()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(12);
            BattleFlow flow = Ready(stage, start);
            Move m = Rules.LegalMoves(flow.Board)[0];
            Assert.IsTrue(flow.TryMove(m));
            flow.Reject();
            for (int t = 0; t < 200 && !flow.AcceptsInput; t++) flow.Tick();
            Assert.IsTrue(flow.AcceptsInput, "bị từ chối: đổi lại, trả lượt");
            // Kết quả thật của nước đó tới muộn (Notice khác + mạng chậm): diễn như nước quái.
            flow.OnResult(battle.PlayerMove(m));
            flow.Tick();
            Assert.Greater(flow.Pause, 0, "con trỏ lướt tới nước đó");
            while (flow.Pause > 0)
            {
                Assert.IsFalse(flow.AcceptsInput);
                Assert.IsFalse(flow.TryMove(m));
                flow.Tick();
            }
        }

        // docs/app/battle-screen.md#gửi-không-được-hay-không-có-trả-lời
        [Test]
        public void A_swap_that_cannot_be_sent_swaps_back_and_gives_the_turn_back()
        {
            var stage = new Stage();
            (OfflineBattle _, BattleStart start) = Open(12);
            BattleFlow flow = Ready(stage, start);
            stage.SendFails = true;
            Assert.IsTrue(flow.TryMove(Rules.LegalMoves(flow.Board)[0]));
            Assert.IsFalse(flow.Awaiting, "không chờ kết quả của nước không gửi được");
            for (int t = 0; t < 200 && !flow.AcceptsInput; t++) flow.Tick();
            Assert.Contains("swapback", stage.Log);
            Assert.IsTrue(flow.AcceptsInput);
        }

        [Test]
        public void A_skill_or_potion_that_cannot_be_sent_keeps_the_turn()
        {
            var stage = new Stage();
            (OfflineBattle _, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            start.Player.Mana = 100;
            stage.SendFails = true;
            Assert.IsFalse(flow.TryCast(start.Player.Skills[0].Id));
            Assert.IsFalse(flow.TryItem(0));
            Assert.IsFalse(flow.Awaiting);
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.IsTrue(flow.AcceptsInput);
        }

        // Máy đánh thì khoá bàn cờ (chủ game 29/12), nhưng không được kẹt tay khi máy đã thôi gửi.
        [Test]
        public void Board_unlocks_for_the_hand_once_auto_gives_up_sending()
        {
            var stage = new Stage();
            (OfflineBattle _, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            Assert.IsTrue(flow.AcceptsInput, "đang tới lượt mình");
            flow.SetAuto(true);
            Assert.IsFalse(flow.AcceptsTouch, "máy đánh: tay không tráo viên");
            stage.SendFails = true;
            for (int t = 0; t < 5000 && !flow.AcceptsTouch; t++) flow.Tick();
            Assert.IsTrue(flow.AutoActive, "tự đánh vẫn bật");
            Assert.IsTrue(flow.AcceptsTouch, "gửi hỏng liền mấy lần: tay đi được, không chờ hết lượt");
        }

        [Test]
        public void Auto_is_rearmed_in_input_when_its_countdown_ran_out_without_a_move()
        {
            var stage = new Stage();
            (OfflineBattle _, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            start.Player.Mana = 100;
            flow.SetAuto(true);
            Assert.Greater(flow.AutoDelay, 0);
            // Kỹ năng gửi không được: lượt vẫn ở Input, hẹn giờ tự đánh đã xoá. Trước đây không ai hẹn lại: tự đánh đứng tới hết trận.
            stage.SendFails = true;
            Assert.IsFalse(flow.TryCast(start.Player.Skills[0].Id));
            Assert.AreEqual(0, flow.AutoDelay);
            stage.SendFails = false;
            flow.Tick();
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.Greater(flow.AutoDelay, 0, "hẹn lại");
            int sent = stage.Sent;
            for (int t = 0; t < 600 && stage.Sent == sent; t++) flow.Tick();
            Assert.Greater(stage.Sent, sent, "tự đánh đi tiếp");
        }

        [Test]
        public void Auto_stops_trying_after_repeated_failed_sends_until_a_turn_comes()
        {
            var stage = new Stage { SendFails = true };
            (OfflineBattle _, BattleStart start) = Open(12);
            BattleFlow flow = Ready(stage, start);
            flow.SetAuto(true);
            // Trong giờ lượt (30 s = 750 tick): mỗi lần thử khoảng 100 tick.
            Run(flow, 600);
            Assert.AreEqual(BattleFlowSpec.Auto.MaxSendFails, stage.Sent, "mất kết nối: không đổi viên rồi đổi lại mãi");
            Assert.IsTrue(flow.AcceptsInput, "người chơi vẫn đi tay được");
            stage.SendFails = false;
            flow.OnTurn(true);
            Run(flow, 600);
            Assert.Greater(stage.Sent, BattleFlowSpec.Auto.MaxSendFails, "có lượt mới: tự đánh thử lại");
        }

        [Test]
        public void The_end_is_kept_when_applying_the_last_result_throws()
        {
            var stage = new Stage { ThrowOnUnits = true };
            (OfflineBattle battle, BattleStart start) = Open(12);
            BattleFlow flow = Ready(stage, start);
            start.Opponent.Hp = 1;
            Move m = Rules.LegalMoves(flow.Board)[0];
            flow.TryMove(m);
            MoveResult r = battle.PlayerMove(m);
            r.End = true;
            r.Won = true;
            flow.OnResult(r);
            bool threw = false;
            for (int t = 0; t < 500 && !threw; t++)
            {
                try { flow.Tick(); }
                catch (InvalidOperationException) { threw = true; }
            }
            Assert.IsTrue(threw);
            stage.ThrowOnUnits = false;
            Assert.IsTrue(flow.Ended, "hết trận đã ghi trước lời gọi màn ném lỗi");
            for (int t = 0; t < 10 && !stage.Log.Contains("take"); t++) flow.Tick();
            Assert.Contains("take", stage.Log);
        }

        // docs/app/battle-screen.md#lưới-an-toàn-chờ-hai-người-rảnh
        [Test]
        public void A_fighter_that_never_rests_is_put_home_after_the_settle_limit_and_the_end_still_comes()
        {
            (Stage stage, BattleFlow flow, MoveResult _) = Ending(true, false);
            for (int t = 0; t < BattleFlowSpec.End.SettleTicks - 2; t++) flow.Tick();
            Assert.AreEqual(BattleState.Idle, flow.State);
            Assert.AreEqual(0, stage.Settles);
            for (int t = 0; t < 5 && !stage.Log.Contains("take"); t++) flow.Tick();
            Assert.AreEqual(1, stage.Settles, "bản làm lại: game gốc chờ mãi");
            Assert.Contains("take", stage.Log);
            Assert.AreEqual(BattleState.End, flow.State);
        }

        [Test]
        public void A_skill_waiting_on_a_fighter_that_never_rests_is_cast_after_the_settle_limit()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(14);
            BattleFlow flow = Ready(stage, start);
            start.Player.Mana = 100;
            int skill = start.Player.Skills[0].Id;
            Assert.IsTrue(flow.TryCast(skill));
            stage.Settled = false;
            flow.OnResult(battle.PlayerSkill(skill));
            for (int t = 0; t < BattleFlowSpec.End.SettleTicks + 5 && !stage.Log.Contains("cast" + skill); t++) flow.Tick();
            Assert.AreEqual(1, stage.Settles);
            Assert.Contains("cast" + skill, stage.Log);
        }

        [Test]
        public void With_both_fighters_idle_the_end_is_taken_on_the_tick_the_last_result_is_applied()
        {
            (Stage stage, BattleFlow flow, MoveResult _) = Ending(true, true);
            Assert.AreEqual(BattleState.End, flow.State);
            Assert.AreEqual(BattleFlowSpec.End.PauseTicks, flow.Wait);
            Assert.Contains("take", stage.Log);
        }

        [Test]
        public void The_end_packet_carries_exp_money_x_and_n_pairs_and_the_gain_is_exp_minus_x_when_won()
        {
            byte[] data = new PacketWriter().U32(8).U32(4).U32(3).U32(2).U32(10).U32(20).U32(30).U32(40).ToArray();
            BattleReward w = BattleMessages.Reward(true, new PacketReader(data));
            Assert.AreEqual((8, 4, 3, 0), (w.Exp, w.Money, w.Bonus, w.Extra), "sqpv.a53 0x18cdac4: w (w28), y ([sp,0x14]), x ([sp,0x10]), z = 0 (stur wzr 0x18cf330)");
            CollectionAssert.AreEqual(new[] { 10, 30 }, w.From);
            CollectionAssert.AreEqual(new[] { 20, 40 }, w.To);
            Assert.AreEqual(5, new ResultDialogModel(w, ResultLayout.At(1068, 500), 0).ExpGain, "hộp thưởng lấy Q = sqdn.k từ cùng mô hình");
            Assert.AreEqual(5, w.Gain, "sqnc.a48: sqdn.k = w − x khi thắng");
            BattleReward l = BattleMessages.Reward(false, new PacketReader(data));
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
            int skill = start.Player.Skills[0].Id;
            Assert.IsTrue(flow.TryCast(skill));
            Assert.AreEqual(1, stage.Sent);
            Run(flow, 5);
            Assert.AreEqual(BattleState.Idle, flow.State);
            MoveResult r = battle.PlayerSkill(skill);
            Assert.IsNotNull(r);
            flow.OnResult(r);
            flow.Tick();
            Assert.AreEqual(BattleState.Skill, flow.State);
            int wait = BattlePacing.CastWait(skill, stage.CastReturn);
            Assert.AreEqual(wait, flow.Wait);
            Assert.Contains("cast" + skill, stage.Log);
            Run(flow, wait + 1);
            Assert.AreEqual(BattleState.Clear, flow.State);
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
            int skill = start.Player.Skills[0].Id;
            Assert.IsTrue(flow.TryCast(skill));
            stage.Settled = false;
            flow.OnResult(battle.PlayerSkill(skill));
            for (int t = 0; t < 50; t++)
            {
                flow.Tick();
                Assert.AreEqual(BattleState.Idle, flow.State, "sqnc.w 0x155f904 / 0x155fcc0 trước nhánh s2c/20 0x156db80");
            }
            Assert.IsFalse(stage.Log.Contains("cast" + skill));
            stage.Settled = true;
            flow.Tick();
            Assert.AreEqual(BattleState.Skill, flow.State);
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
            int skill = start.Player.Skills[0].Id;
            Assert.IsTrue(flow.TryCast(skill));
            Assert.IsFalse(flow.PacedPieces, "trạng thái 15");
            flow.OnResult(battle.PlayerSkill(skill));
            flow.Tick();
            Assert.AreEqual(BattleState.Skill, flow.State);
            Assert.IsTrue(flow.PacedPieces, "d(11) → sqmx.a(true) 0x14cb5e0");
            int wait = BattlePacing.CastWait(skill, stage.CastReturn);
            for (int i = 0; i < wait; i++)
            {
                flow.Tick();
                Assert.IsTrue(flow.PacedPieces, "N giữ suốt trạng thái 11");
            }
            flow.Tick();
            Assert.AreNotEqual(BattleState.Skill, flow.State);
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
            var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
            flow.Begin();
            flow.OnTurn(false);
            Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitMob + 1);
            Assert.AreEqual(BattleState.Input, flow.State);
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
            Assert.AreEqual(BattleState.Skill, flow.State);
            Assert.IsFalse(stage.Log.Contains("glide"));
        }

        [Test]
        public void New_pieces_of_a_column_start_at_rows_minus_two_minus_three_and_up()
        {
            var w = new Wave();
            w.Spawns.Add(new Spawn(7 * 8 + 2, 1));
            w.Spawns.Add(new Spawn(6 * 8 + 2, 1));
            w.Spawns.Add(new Spawn(7 * 8 + 3, 1));
            List<(int cell, int startRow)> s = BattlePacing.SpawnStarts(w, 8);
            Assert.AreEqual(-2, s[0].startRow);
            Assert.AreEqual(-3, s[1].startRow);
            Assert.AreEqual(-2, s[2].startRow);
            Assert.AreEqual(9, BattlePacing.DropRows(w, 8));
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
            // Online (RemoteBattleSession.OnItem): kết quả bình diễn ở tick sau, lượt quái tới thêm một tick sau nữa. Trước đây cờ chờ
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
            Assert.AreNotEqual(BattleState.Idle, flow.State, "trận đứng im sau khi dùng bình");
            Assert.Greater(stage.Requests, 0, "lượt quái phải hỏi nước của quái");
        }

        // docs/app/battle-screen.md#dùng-bình-trong-trận
        [Test]
        public void An_item_result_holds_state_19_for_15_ticks_before_the_mob_turn()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(11);
            BattleFlow flow = Ready(stage, start);
            start.Player.Hp = 40;
            int slot = start.Items[0].Slot;
            Assert.IsTrue(flow.TryItem(slot));
            MoveResult r = battle.PlayerItem(slot);
            Assert.AreEqual((true, PotionBar.Hp), (r.ItemUsed, r.ItemBar));
            flow.OnResult(r);
            flow.OnTurn(false);
            int guard = 0;
            while (flow.State != BattleState.Item && guard++ < 3) flow.Tick();
            Assert.AreEqual(BattleState.Item, flow.State);
            Assert.AreEqual(1, stage.Units);
            Run(flow, BattleFlowSpec.ItemWait);
            Assert.AreEqual(BattleState.Item, flow.State, "sqnc.d(19): E = 15");
            Assert.AreEqual(0, stage.Requests);
            flow.Tick();
            Assert.AreEqual(BattleState.Idle, flow.State);
            Run(flow, BattleFlowSpec.TurnWaitMob + 40);
            Assert.Greater(stage.Requests, 0, "hết chờ thì sang lượt quái");
        }

        [Test]
        public void The_offline_mana_potion_flies_to_the_mana_bar()
        {
            (OfflineBattle battle, BattleStart start) = Open(12);
            BattleItem mana = start.Items.Find(x => x.ItemId == OfflineBattleSpec.Items.Mana);
            MoveResult r = battle.PlayerItem(mana.Slot);
            Assert.AreEqual((true, PotionBar.Mana), (r.ItemUsed, r.ItemBar));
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
            Assert.AreEqual(BattleState.Input, flow.State);
            Run(flow, 2);
            Assert.AreEqual(BattleState.Idle, flow.State);
            Assert.IsFalse(flow.AcceptsInput);
            Run(flow, 20);
            Assert.AreEqual(BattleState.Idle, flow.State);
            flow.OnTurn(false);
            flow.Tick();
            Assert.AreEqual(BattleState.Turn, flow.State);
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
            Assert.AreEqual(BattleState.Input, flow.State);
        }

        [Test]
        public void A_world_boss_battle_from_the_server_keeps_input_open_after_the_turn_runs_out()
        {
            BattleStart boss = BattleWireMapper.ToStart(BattleMessages.Start(NetVectorTests.Bytes("s2c BattleStart")));
            Assert.AreEqual(1, boss.Kind);
            Assert.IsTrue(boss.PlayerFirst);
            var stage = new Stage();
            BattleFlow flow = Ready(stage, boss);
            Assert.AreEqual(BattleState.Input, flow.State);
            Run(flow, flow.TurnRemainingMs / BattleFlowSpec.TickMs + 20);
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.IsTrue(flow.AcceptsInput);

            BattleStart mob = BattleWireMapper.ToStart(BattleMessages.Start(NetVectorTests.Bytes("s2c BattleStart")));
            mob.Kind = 0;
            flow = Ready(new Stage(), mob);
            Run(flow, flow.TurnRemainingMs / BattleFlowSpec.TickMs + 20);
            Assert.AreEqual(BattleState.Idle, flow.State);
        }

        // Bạch Hổ, Luyện Ngục: hai đòn theo giờ tới khi kết quả nước của mình chưa áp: cả hai đều áp sau nước, không đòn nào mất.
        [Test]
        public void Every_blow_held_behind_my_move_lands_after_it()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(7);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(stage, start);
            Move m = Rules.LegalMoves(flow.Board)[0];
            Assert.IsTrue(flow.TryMove(m));
            MoveResult r = battle.PlayerMove(m);
            Assert.IsFalse(r.End);
            flow.OnResult(r);
            flow.OnTurn(true); // trận tính giờ: lượt luôn trả lại cho mình
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Assert.AreEqual(0, stage.Units, "nước còn diễn: đòn chờ");
            Run(flow, 400);
            Assert.AreEqual(3, stage.Units, "nước rồi hai đòn");
            Assert.AreEqual(2, stage.Shows, "hai đòn diễn lần lượt");
            Assert.Less(stage.Log.LastIndexOf("clear0"), stage.Log.IndexOf("blow"), "quái chém sau nước của mình");
        }

        // Lúc quái đang chém: bàn chưa nhận nước, còn Kỹ năng, Túi vẫn bấm được (kỹ năng chờ hai người về chỗ mới đánh, bình chỉ rải lên
        // thanh). Thanh thời gian về 0 lúc quái chém, không phải lúc gói đòn tới.
        [Test]
        public void During_a_swing_skills_and_potions_still_work_and_the_time_bar_restarts_at_the_swing()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(7);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(stage, start);
            Move m = Rules.LegalMoves(flow.Board)[0];
            Assert.IsTrue(flow.TryMove(m));
            Run(flow, 50);
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Assert.Greater(flow.BlowElapsedMs, 40 * BattleFlowSpec.TickMs, "đòn mới tới, quái chưa chém: thanh chưa về 0");
            MoveResult r = battle.PlayerMove(m);
            flow.OnResult(r);
            flow.OnTurn(true);
            for (int i = 0; i < 400 && stage.Shows == 0; i++) flow.Tick();
            Assert.AreEqual(1, stage.Shows);
            Assert.Less(flow.BlowElapsedMs, 2 * BattleFlowSpec.TickMs, "thanh về 0 lúc quái chém");
            Assert.AreEqual(flow.TurnRemainingMs, flow.BlowBarMs - flow.BlowElapsedMs, "thanh đầy đúng lúc đòn kế tới");

            stage.Settled = false; // quái đang chém
            Run(flow, 2);
            Assert.IsFalse(flow.AcceptsInput);
            Assert.IsTrue(flow.AcceptsAction, "nút Kỹ năng, Túi không tắt theo đòn quái");
            int sent = stage.Sent;
            Assert.IsTrue(flow.TryItem(0));
            Assert.AreEqual(sent + 1, stage.Sent);

            // Bình trả về giữa lúc quái chém: đi hết đường bình, quái về chỗ thì bàn nhận nước lại; đòn sau vẫn chém.
            flow.OnResult(new MoveResult { Side = 0 });
            flow.OnTurn(true);
            Run(flow, 20);
            Assert.IsFalse(flow.AcceptsInput, "quái chưa về chỗ");
            stage.Settled = true;
            for (int i = 0; i < 400 && !flow.AcceptsInput; i++) flow.Tick();
            Assert.IsTrue(flow.AcceptsInput);
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Run(flow, 2);
            Assert.AreEqual(2, stage.Shows, "đòn sau vẫn chém");
        }

        // Bấm Kỹ năng lúc quái đang chém: gửi được, nhưng chỉ đánh khi hai người đã về chỗ.
        [Test]
        public void A_skill_pressed_during_a_swing_casts_only_after_the_mob_is_back()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(14);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(stage, start);
            start.Player.Mana = 100;
            int skill = start.Player.Skills[0].Id;
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Run(flow, 1);
            Assert.AreEqual(1, stage.Shows);
            stage.Settled = false;
            Run(flow, 2);
            Assert.IsTrue(flow.TryCast(skill));
            flow.OnResult(battle.PlayerSkill(skill));
            Run(flow, 30);
            Assert.IsFalse(stage.Log.Contains("cast" + skill), "quái chưa về chỗ: chưa đánh");
            stage.Settled = true;
            Run(flow, 5);
            Assert.IsTrue(stage.Log.Contains("cast" + skill));
        }

        // Đòn hết trận tới lúc nhân vật mình còn đang đánh: quái chờ mình về chỗ rồi mới chém, sau đó mới hết trận.
        [Test]
        public void The_end_blow_waits_for_my_fighter_to_settle()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(7);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(stage, start);
            stage.Settled = false;
            flow.OnResult(new MoveResult { Side = 1, Blow = true, End = true, Won = false });
            Run(flow, 60);
            Assert.AreEqual(0, stage.Shows, "mình chưa về chỗ");
            Assert.IsFalse(stage.Log.Contains("take"));
            stage.Settled = true;
            Run(flow, 5);
            Assert.AreEqual(1, stage.Shows);
            Assert.IsTrue(flow.Ended);
            Assert.Less(stage.Log.IndexOf("blow"), stage.Log.IndexOf("take"), "chém rồi mới hết trận");
        }

        // Luyện Ngục: đòn quái tới lúc mình vừa đổi viên, chờ server trả. Máu áp ngay (đúng thứ tự gói), quái chỉ lao lên chém khi nước
        // của mình diễn xong và hai người đã về chỗ; lúc quái chém thì không nhận nước mới.
        [Test]
        public void A_timed_blow_during_my_move_swings_after_it_and_holds_input_until_the_mob_is_back()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(7);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(stage, start);
            Move m = Rules.LegalMoves(flow.Board)[0];
            Assert.IsTrue(flow.TryMove(m));
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Assert.AreEqual(1, stage.Units, "máu của đòn áp ngay: gói nước tới sau mang máu sau đòn");
            Run(flow, 5);
            Assert.AreEqual(0, stage.Shows, "đang chờ kết quả nước: quái chưa chém");
            MoveResult r = battle.PlayerMove(m);
            Assert.IsFalse(r.End);
            flow.OnResult(r);
            flow.OnTurn(true); // trận tính giờ: lượt luôn trả lại cho mình
            stage.Settled = false; // nhân vật mình còn đang chém, chạy về
            Run(flow, 60);
            Assert.AreEqual(0, stage.Shows, "mình chưa về chỗ: quái chưa chém");
            Assert.AreEqual(0, stage.Settles, "chưa tới lưới an toàn");
            stage.Settled = true;
            for (int i = 0; i < 400 && stage.Shows == 0; i++) flow.Tick();
            Assert.AreEqual(1, stage.Shows);
            Assert.AreEqual(BattleState.Input, flow.State);
            Assert.AreEqual(2, stage.Units, "đòn rồi nước, không áp lại");
            Assert.Less(stage.Log.LastIndexOf("clear0"), stage.Log.IndexOf("blow"), "quái chém sau khi nước của mình đã ăn viên");

            stage.Settled = false; // quái đang lao lên chém
            Run(flow, 3);
            Assert.IsFalse(flow.AcceptsInput, "quái chưa về chỗ: chưa đi tiếp");
            Assert.IsFalse(flow.TryMove(Rules.LegalMoves(flow.Board)[0]));
            stage.Settled = true;
            Run(flow, 1);
            Assert.IsTrue(flow.AcceptsInput, "quái về chỗ: đi tiếp");
        }

        // Đòn tới lúc mình đang nghĩ nước (Input, hai người đứng yên): chém ngay tick sau; nước mới chờ tới khi quái về chỗ.
        [Test]
        public void A_timed_blow_while_I_think_swings_at_once_and_blocks_the_next_move_until_settled()
        {
            var stage = new Stage();
            (_, BattleStart start) = Open(7);
            start.Kind = BattleFlowSpec.TimedKind;
            BattleFlow flow = Ready(stage, start);
            Assert.IsTrue(flow.AcceptsInput);
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Assert.IsFalse(flow.AcceptsInput, "có đòn chờ diễn");
            Run(flow, 1);
            Assert.AreEqual(1, stage.Shows);
            stage.Settled = false;
            Run(flow, 10);
            Assert.IsFalse(flow.AcceptsInput);
            stage.Settled = true;
            Run(flow, 1);
            Assert.IsTrue(flow.AcceptsInput);
            Assert.AreEqual(1, stage.Shows, "mỗi đòn diễn một lần");
        }

        // docs/app/auto-fight-levels.md#máu-ở-trận-tính-giờ
        [Test]
        public void The_auto_sees_every_timed_blow()
        {
            (_, BattleStart start) = Open(7);
            start.Kind = BattleFlowSpec.TimedKind;
            var ai = new AutoAi();
            var flow = new BattleFlow(new Stage(), start, ai, new Random(1));
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 1 + 1 + BattleFlowSpec.TurnWaitPlayer + 1);
            var blow = new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs };
            blow.Units.Add(new UnitChange(start.Opponent.Id, 33, start.Opponent.Hp, 0, 0));
            flow.OnResult(blow);
            Run(flow, 5);
            Assert.AreEqual(1, ai.Observed);
        }

        // Hết trận không qua nước (BattleEnd không có lượt cuối, đòn hết trận) tới lúc nước của mình đang diễn: máu, nội lực của nước vẫn áp.
        [Test]
        public void An_abort_during_my_move_applies_the_move_first()
        {
            var stage = new Stage();
            (OfflineBattle battle, BattleStart start) = Open(7);
            BattleFlow flow = Ready(stage, start);
            Move m = Rules.LegalMoves(flow.Board)[0];
            Assert.IsTrue(flow.TryMove(m));
            MoveResult r = battle.PlayerMove(m);
            Assert.IsFalse(r.End);
            flow.OnResult(r);
            flow.OnResult(new MoveResult { Side = 1, Blow = true, NextMs = 27 * BattleFlowSpec.SecondMs });
            Run(flow, BattleFlowSpec.SwapWait + 1);
            flow.OnResult(new MoveResult { Side = 0, End = true, Aborted = true });
            Run(flow, 400);
            Assert.IsTrue(flow.Ended);
            Assert.AreEqual(3, stage.Units, "nước, đòn giữ sau nó, rồi kết quả hết trận");
            Assert.Contains("take", stage.Log);
        }

        public class TurnChanges
        {
            sealed class Stage : FakeStage
            {
                public readonly List<string> Log = new List<string>();
                public int Requests;
                public override void FillBoard(Board board) => Log.Add("fill");
                public override void ShowTurn(int side, bool changed) => Log.Add("turn" + side + (changed ? "+" : "="));
                public override void ShowCount(int side, int count) => Log.Add("count" + side + "x" + count);
                public override void Waiting(bool on) => Log.Add(on ? "wait" : "unwait");
                public override void RequestMobMove() => Requests++;
            }

            static BattleStart Start(bool playerFirst = true, int kind = 0)
            {
                var battle = new OfflineBattle(new System.Random(3));
                BattleStart start = battle.Open("hero", 3, new BattleTarget { MobId = "mob1", Name = "Gà Điên", Level = 1, Button = playerFirst });
                start.Kind = kind;
                return start;
            }

            static void Run(BattleFlow f, int n)
            {
                for (int i = 0; i < n; i++) f.Tick();
            }

            static short[] CountRefill()
            {
                var refill = new short[200];
                for (int i = 0; i < refill.Length; i++) refill[i] = (short)(i * 5 % 6);
                return refill;
            }

            static BattleFlow ExtraTurnFlow(Stage stage, int kind, int side, int extra = 1)
            {
                var flow = new BattleFlow(stage, Start(true, kind), new AutoAi());
                flow.Begin();
                flow.OnTurn(side == 0);
                Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitMob + 1);
                Move m = Rules.LegalMoves(flow.Board)[0];
                if (side == 0) Assert.IsTrue(flow.TryMove(m));
                flow.OnResult(new MoveResult { Side = side, Move = m, ExtraTurns = extra, Refill = CountRefill() });
                for (int i = 0; i < 400 && flow.TurnsLeft == 0; i++) flow.Tick();
                return flow;
            }

            /// <summary>Xem trận (kiểu 9, game-server/docs/rules/arena.md#xem-trận): không nhận nước, không gợi ý; lượt của bên 0 cũng hỏi nước
            /// và kết quả của bên 0 diễn như nước quái (lướt, con trỏ, đổi chỗ).</summary>
            [Test]
            public void A_watched_battle_takes_no_input_and_plays_side_0_like_a_mob_turn()
            {
                var stage = new Stage();
                var advisor = new CountingAdvisor();
                var flow = new BattleFlow(stage, Start(true, BattleFlowSpec.WatchKind), advisor);
                Assert.IsTrue(flow.Watching);
                flow.Begin();
                flow.OnTurn(true);
                for (int i = 0; i < 400 && stage.Requests == 0; i++) flow.Tick();
                Assert.AreEqual(1, stage.Requests, "lượt bên 0 cũng hỏi nước");
                Assert.AreEqual(0, flow.Side);
                Assert.IsFalse(flow.AcceptsInput, "người xem không đi nước");
                Move m = Rules.LegalMoves(flow.Board)[0];
                Assert.IsFalse(flow.TryMove(m));
                Assert.IsFalse(flow.TryCast(1));
                flow.OnResult(new MoveResult { Side = 0, Move = m, Refill = CountRefill(), NextSide = 1 });
                for (int i = 0; i < 400 && flow.State != BattleState.Swap; i++) flow.Tick();
                Assert.AreEqual(BattleState.Swap, flow.State, "nước của bên 0 diễn như nước quái");
                Assert.IsFalse(flow.Awaiting);
                for (int i = 0; i < 400; i++) flow.Tick();
                Assert.AreNotEqual(BattleState.Swap, flow.State, "nước đã diễn xong");
                Assert.AreEqual(0, advisor.Observed, "nước của người khác không dạy tự đánh");
            }

            [TestCase(0ul, false)]
            [TestCase(ulong.MaxValue, true)]
            public void Auto_does_not_learn_from_pieces_under_water(ulong water, bool nothing)
            {
                var stage = new Stage();
                var advisor = new CountingAdvisor();
                BattleStart start = Start(true);
                start.Trial = new Games.Core.Trials.TrialCharge { Charging = true, Trick = Games.Core.Trials.TrialTrick.Tide, Zone = water };
                var flow = new BattleFlow(stage, start, advisor);
                flow.Begin();
                flow.OnTurn(true);
                for (int i = 0; i < 400 && flow.State != BattleState.Input; i++) flow.Tick();
                Move m = Rules.LegalMoves(flow.Board)[0];
                Assert.IsTrue(flow.TryMove(m));
                flow.OnResult(new MoveResult { Side = 0, Move = m, Refill = CountRefill(), NextSide = 1 });
                for (int i = 0; i < 1000 && advisor.Observed == 0; i++) flow.Tick();
                Assert.AreEqual((1, nothing), (advisor.Observed, advisor.Pieces == 0));
            }

            /// <summary>Tự đánh giả: đếm số kết quả, số viên được cho xem.</summary>
            sealed class CountingAdvisor : IBattleAdvisor
            {
                public int Observed, Pieces;
                public void Observe(MoveResult result, Outcome? settled, Fighter before, int side) => (Observed, Pieces) = (Observed + 1, Pieces + (settled?.Total ?? 0));
                public AutoChoice Decide(Board board, BattleStart start, AutoPlayConfig cfg, bool rejected, int bonusLeft) => default;
            }

            /// <summary>Vào xem giữa lượt (WatchStart <c>turn_left</c>): lượt đầu chỉ còn số giây đó, lượt sau đủ giờ; trận thường bỏ qua.</summary>
            [Test]
            public void A_viewer_joining_mid_turn_sees_only_the_seconds_left_of_the_first_turn()
            {
                BattleStart start = Start(true, BattleFlowSpec.WatchKind);
                start.TurnLeft = 12;
                var stage = new Stage();
                var flow = new BattleFlow(stage, start, new AutoAi());
                flow.Begin();
                flow.OnTurn(true);
                for (int i = 0; i < 400 && flow.State != BattleState.Turn && flow.State != BattleState.Input; i++) flow.Tick();
                Assert.That(flow.TurnRemainingMs, Is.InRange(11_000, 12_000), "lượt đầu còn 12 giây");
                Move m = Rules.LegalMoves(flow.Board)[0];
                flow.OnResult(new MoveResult { Side = 0, Move = m, Refill = CountRefill(), NextSide = 0 });
                flow.OnTurn(true);
                int turns = stage.Requests;
                for (int i = 0; i < 2000 && stage.Requests == turns; i++) flow.Tick();
                Assert.AreEqual(turns + 1, stage.Requests, "lượt kế đã mở");
                Assert.That(flow.TurnRemainingMs, Is.GreaterThan(25_000), "lượt sau đủ giờ");

                BattleStart own = Start(true);
                own.TurnLeft = 12;
                var mine = new BattleFlow(new Stage(), own, new AutoAi());
                mine.Begin();
                mine.OnTurn(true);
                for (int i = 0; i < 400 && mine.State != BattleState.Input; i++) mine.Tick();
                Assert.That(mine.TurnRemainingMs, Is.GreaterThan(25_000), "trận của mình không dùng TurnLeft");
            }

            [Test]
            public void The_turn_wait_is_15_for_the_mob_5_on_a_side_change_and_0_for_an_extra_turn()
            {
                Assert.AreEqual(15, BattlePacing.TurnWait(1, true));
                Assert.AreEqual(15, BattlePacing.TurnWait(1, false));
                Assert.AreEqual(5, BattlePacing.TurnWait(0, true));
                Assert.AreEqual(0, BattlePacing.TurnWait(0, false));
            }

            [Test]
            public void The_turn_banner_shows_only_on_a_side_change_outside_battle_kinds_1_and_9()
            {
                Assert.IsTrue(BattlePacing.TurnBanner(true, 0));
                Assert.IsFalse(BattlePacing.TurnBanner(false, 0));
                Assert.IsFalse(BattlePacing.TurnBanner(true, 1));
                Assert.IsFalse(BattlePacing.TurnBanner(true, 9));
                Assert.IsTrue(BattlePacing.TurnBanner(true, 2));
            }

            [Test]
            public void The_turn_sound_plays_on_a_side_change_outside_battle_kind_9()
            {
                Assert.IsTrue(BattlePacing.TurnSound(true, 0));
                Assert.IsTrue(BattlePacing.TurnSound(true, 1));
                Assert.IsFalse(BattlePacing.TurnSound(false, 1));
                Assert.IsFalse(BattlePacing.TurnSound(true, 9));
            }

            [Test]
            public void Without_the_turn_packet_the_fill_ends_waiting_for_the_opponent_until_the_turn_arrives()
            {
                var stage = new Stage();
                var flow = new BattleFlow(stage, Start(), new AutoAi());
                flow.Begin();
                Run(flow, BattleFlowSpec.FillWait + 1);
                Assert.AreEqual(BattleState.Idle, flow.State);
                CollectionAssert.AreEqual(new[] { "fill", "wait" }, stage.Log);
                Run(flow, 50);
                Assert.AreEqual(BattleState.Idle, flow.State);
                flow.OnTurn(true);
                Assert.AreEqual("unwait", stage.Log[stage.Log.Count - 1]);
                flow.Tick();
                Assert.AreEqual(BattleState.Turn, flow.State);
                Assert.AreEqual(BattleFlowSpec.TurnWaitPlayer, flow.Wait);
            }

            [Test]
            public void A_turn_packet_during_the_fill_skips_the_waiting_notice()
            {
                var stage = new Stage();
                var flow = new BattleFlow(stage, Start(), new AutoAi());
                flow.Begin();
                flow.OnTurn(true);
                Run(flow, BattleFlowSpec.FillWait + 2);
                Assert.AreEqual(BattleState.Turn, flow.State);
                Assert.IsFalse(stage.Log.Contains("wait"));
                Assert.Contains("turn0+", stage.Log);
            }

            [Test]
            public void An_extra_turn_for_the_same_side_reports_no_change_and_skips_the_wait()
            {
                var stage = new Stage();
                var flow = new BattleFlow(stage, Start(), new AutoAi());
                flow.Begin();
                flow.OnTurn(true);
                Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitPlayer + 1);
                Assert.AreEqual(BattleState.Input, flow.State);
                flow.OnTurn(true);
                Assert.AreEqual(BattleState.Turn, flow.State);
                Assert.AreEqual(0, flow.Wait);
                Assert.AreEqual("turn0=", stage.Log[stage.Log.Count - 1]);
            }

            [Test]
            public void Using_an_item_enters_state_15_which_closes_the_dialogs()
            {
                var stage = new Stage();
                BattleStart start = Start();
                var flow = new BattleFlow(stage, start, new AutoAi());
                var entered = new List<BattleState>();
                flow.Entered += entered.Add;
                flow.Begin();
                flow.OnTurn(true);
                Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitPlayer + 1);
                entered.Clear();
                Assert.IsTrue(flow.TryItem(0));
                CollectionAssert.AreEqual(new[] { BattleState.Idle }, entered);
            }

            [Test]
            public void A_four_match_extra_turn_shows_con_1_luot_on_the_next_turn_packet_then_never_again()
            {
                var stage = new Stage();
                BattleFlow flow = ExtraTurnFlow(stage, 0, 0);
                Assert.AreEqual(1, flow.TurnsLeft);
                Assert.IsFalse(stage.Log.Exists(x => x.StartsWith("count")));
                Run(flow, 60);
                flow.OnTurn(true);
                Run(flow, 2);
                int c = stage.Log.IndexOf("count0x1");
                Assert.GreaterOrEqual(c, 0);
                Assert.AreEqual("turn0=", stage.Log[c + 1]);
                Assert.AreEqual(0, flow.TurnsLeft);
                flow.OnTurn(false);
                Run(flow, 60);
                Assert.AreEqual(1, stage.Log.FindAll(x => x.StartsWith("count")).Count);
            }

            // docs/app/events/07-auto-battle.md#thêm-lượt
            [Test]
            public void Two_extra_turns_show_con_2_luot_then_con_1_luot_after_a_plain_move()
            {
                var stage = new Stage();
                BattleFlow flow = ExtraTurnFlow(stage, 0, 0, 2);
                Assert.AreEqual(2, flow.TurnsLeft);
                Run(flow, 60);
                flow.OnTurn(true);
                Run(flow, 2);
                Assert.Contains("count0x2", stage.Log);
                Assert.AreEqual(1, flow.TurnsLeft);
                for (int i = 0; i < 400 && !flow.AcceptsInput; i++) flow.Tick();
                Move m = Rules.LegalMoves(flow.Board)[0];
                Assert.IsTrue(flow.TryMove(m));
                flow.OnResult(new MoveResult { Side = 0, Move = m, ExtraTurns = 0, Refill = CountRefill() });
                Run(flow, 400);
                flow.OnTurn(true);
                Run(flow, 2);
                Assert.Contains("count0x1", stage.Log);
                Assert.AreEqual(0, flow.TurnsLeft);
            }

            [Test]
            public void The_mob_extra_turn_count_is_red_side_1_and_world_boss_battles_never_count()
            {
                var mob = new Stage();
                BattleFlow flow = ExtraTurnFlow(mob, 0, 1);
                Assert.AreEqual(1, flow.TurnsLeft);
                flow.OnTurn(false);
                Run(flow, 60);
                Assert.Contains("count1x1", mob.Log);

                var boss = new Stage();
                BattleFlow b = ExtraTurnFlow(boss, BattleFlowSpec.Count.SkipKind, 0);
                Assert.AreEqual(0, b.TurnsLeft);
                b.OnTurn(true);
                Run(b, 60);
                Assert.IsFalse(boss.Log.Exists(x => x.StartsWith("count")));
            }
        }

        public class FirstTurnDelay
        {
            bool _buff;

            sealed class Stage : FakeStage
            {
                public int Requests;
                public override void RequestMobMove() => Requests++;
            }

            static (OfflineBattle battle, BattleFlow flow, Stage stage) Flow(bool playerFirst)
            {
                var battle = new OfflineBattle(new Random(9));
                BattleStart start = battle.Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = playerFirst });
                var stage = new Stage();
                var flow = new BattleFlow(stage, start, new AutoAi(), new Random(1));
                flow.Begin();
                return (battle, flow, stage);
            }

            [SetUp]
            public void Begin()
            {
                _buff = OfflineBattle.BuffPlayer;
                OfflineBattle.BuffPlayer = false;
            }

            [TearDown]
            public void End() => OfflineBattle.BuffPlayer = _buff;

            [Test]
            public void Only_the_first_turn_delays_c2s_14_and_a_new_turn_clears_the_delay()
            {
                (_, BattleFlow flow, Stage stage) = Flow(false);
                flow.OnTurn(false);
                for (int i = 0; i < BattleFlowSpec.FillWait + 2; i++) flow.Tick();
                Assert.AreEqual(BattleFlowSpec.Mob.RequestDelay, flow.MobDelay, "lượt đầu: chờ 25");
                for (int i = 0; i < BattleFlowSpec.TurnWaitMob + 1; i++) flow.Tick();
                Assert.AreEqual(BattleState.Input, flow.State);
                Assert.AreEqual(0, stage.Requests);
                Assert.Greater(flow.MobDelay, 0);
                flow.OnTurn(false);
                Assert.AreEqual(1, stage.Requests, "lượt sau gửi ngay");
                Assert.AreEqual(0, flow.MobDelay, "gói lượt mới xoá đếm");
                for (int i = 0; i < 40; i++) flow.Tick();
                Assert.AreEqual(1, stage.Requests, "đếm cũ không bắn nữa");
            }
        }

        public class StopAutoThisBattle
        {
            static BattleFlow Flow(bool playerFirst)
            {
                var battle = new OfflineBattle(new Random(9));
                BattleStart start = battle.Open("hero", 30, new BattleTarget { MobId = "mob1", Name = "Gà", Element = 1, Button = playerFirst });
                var flow = new BattleFlow(new Stage(), start, new AutoAi(), new Random(1));
                return flow;
            }

            static void ToInput(BattleFlow flow)
            {
                for (int i = 0; i < 400 && flow.State != BattleState.Input; i++) flow.Tick();
                Assert.AreEqual(BattleState.Input, flow.State);
            }

            sealed class Stage : FakeStage
            {
            }

            [Test]
            public void Stop_auto_marks_this_battle_and_keeps_auto_on()
            {
                BattleFlow flow = Flow(true);
                flow.SetAuto(true);
                flow.Begin();
                Assert.IsTrue(flow.AutoActive, "sqa.c() = g && !i");
                flow.StopAutoThisBattle();
                Assert.IsTrue(flow.Auto, "g giữ nguyên");
                Assert.IsTrue(flow.AutoStopped, "sqa.i = 1");
                Assert.IsFalse(flow.AutoActive);
                Assert.AreEqual(0, flow.AutoDelay);
                flow.OnTurn(true);
                ToInput(flow);
                Assert.AreEqual(0, flow.AutoDelay, "sqma.c13 chỉ gọi q() khi sqa.c()");
                flow.Begin();
                Assert.IsTrue(flow.AutoActive, "trận sau: sqa.a(Z) đặt i = 0");
            }

            // Chủ game 29/12: đang tự đánh mà tay vẫn tráo viên được.
            [Test]
            public void Board_touch_is_locked_while_the_machine_plays_and_back_after_Tu_choi()
            {
                BattleFlow flow = Flow(true);
                flow.Begin();
                flow.OnTurn(true);
                ToInput(flow);
                Assert.IsTrue(flow.AcceptsTouch, "đánh tay: chạm được");
                flow.StartAutoThisBattle();
                Assert.IsTrue(flow.AcceptsInput, "máy vẫn đi được nước");
                Assert.IsFalse(flow.AcceptsTouch, "máy đánh: tay không tráo viên");
                flow.StopAutoThisBattle();
                Assert.IsTrue(flow.AcceptsTouch, "bấm Tự chơi: tay đi lại được");
            }

            // docs/app/auto-fight-original.md#đánh-hộ
            [Test]
            public void Auto_can_be_switched_on_in_the_middle_of_a_manual_battle_and_again_after_a_stop()
            {
                BattleFlow flow = Flow(true);
                flow.Begin();
                flow.OnTurn(true);
                ToInput(flow);
                Assert.AreEqual(0, flow.AutoDelay, "đánh tay");
                flow.StartAutoThisBattle();
                Assert.IsTrue(flow.AutoActive);
                Assert.Greater(flow.AutoDelay, 0, "đang tới lượt mình: hẹn nước ngay");
                flow.StopAutoThisBattle();
                Assert.AreEqual(0, flow.AutoDelay);
                flow.StartAutoThisBattle();
                Assert.IsTrue(flow.AutoActive, "đã bấm Tự chơi vẫn bật lại được");
                Assert.IsFalse(flow.AutoStopped);
                Assert.Greater(flow.AutoDelay, 0);
            }

            // docs/app/auto-fight-original.md#đánh-hộ
            [Test]
            public void Finishing_a_manual_battle_does_not_keep_a_machine_pace()
            {
                BattleFlow flow = Flow(true);
                flow.Begin();
                flow.OnTurn(true);
                ToInput(flow);
                flow.SetAuto(true);
                int steady = flow.AutoDelay;
                var seen = new HashSet<int>();
                for (int i = 0; i < 200; i++)
                {
                    flow.StartAutoThisBattle();
                    seen.Add(flow.AutoDelay);
                }
                Assert.AreEqual(steady, seen.Min(), "không nhanh hơn tự động thường");
                Assert.AreEqual(steady + BattleFlowSpec.Auto.AssistSpreadMs / BattleFlowSpec.TickMs, seen.Max());
                Assert.Greater(seen.Count, 5);
            }

            [Test]
            public void Auto_still_plays_when_not_stopped()
            {
                BattleFlow flow = Flow(true);
                flow.SetAuto(true);
                flow.Begin();
                flow.OnTurn(true);
                ToInput(flow);
                Assert.Greater(flow.AutoDelay, 0);
            }
        }
    }
}
