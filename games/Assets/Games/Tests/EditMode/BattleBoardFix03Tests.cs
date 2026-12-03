using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;
using Games.Dev;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class BattleBoardFix03Tests
    {
        sealed class Stage : IBattleStage
        {
            public readonly List<string> Log = new List<string>();
            public int Requests;
            public void FillBoard(Board board) => Log.Add("fill");
            public void ClearBoard(Board board) { }
            public void SwapPieces(Move move) { }
            public void SwapBack(Move move) { }
            public void ClearWave(Wave wave, int index, int side) { }
            public void DropWave(Wave wave) { }
            public void ShowTurn(int side, bool changed) => Log.Add("turn" + side + (changed ? "+" : "="));
            public void ClockStarted(int startTick, int turnMs) { }
            public void ClockStopped() { }
            public void ShowHint(Move move) { }
            public void HideHint() { }
            public void ApplyUnits(MoveResult result) { }
            public bool FightersSettled => true;
            public void TakeEnd(bool won) { }
            public void ShowEnd(bool won) { }
            public void ShowNoMoves() { }
            public void Leave() { }
            public void MobGlide(Move move) { }
            public void MobCursor(Move move) { }
            public void Waiting(bool on) => Log.Add(on ? "wait" : "unwait");
            public void Sound(string key) { }
            public void SendSwap(Move move) { }
            public void SendSkill(int skill) { }
            public void SendItem(int slot) { }
            public int CastSkill(MoveResult result) => 0;
            public void RequestMobMove() => Requests++;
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

        [Test]
        public void The_clock_shows_whole_seconds_rounded_up()
        {
            Assert.AreEqual(6, BattleClock.Seconds(5400));
            Assert.IsFalse(BattleClock.Red(5400));
            Assert.AreEqual(5, BattleClock.Seconds(5000));
            Assert.IsTrue(BattleClock.Red(5000));
            Assert.AreEqual(1, BattleClock.Seconds(1));
            Assert.AreEqual(0, BattleClock.Seconds(0));
            Assert.AreEqual(30, BattleClock.Seconds(29001));
        }

        [Test]
        public void The_turn_wait_is_15_for_the_mob_5_on_a_side_change_and_0_for_an_extra_turn()
        {
            Assert.AreEqual(15, BattleFlow.TurnWait(1, true));
            Assert.AreEqual(15, BattleFlow.TurnWait(1, false));
            Assert.AreEqual(5, BattleFlow.TurnWait(0, true));
            Assert.AreEqual(0, BattleFlow.TurnWait(0, false));
        }

        [Test]
        public void The_turn_banner_shows_only_on_a_side_change_outside_battle_kinds_1_and_9()
        {
            Assert.IsTrue(BattleFlow.TurnBanner(true, 0));
            Assert.IsFalse(BattleFlow.TurnBanner(false, 0));
            Assert.IsFalse(BattleFlow.TurnBanner(true, 1));
            Assert.IsFalse(BattleFlow.TurnBanner(true, 9));
            Assert.IsTrue(BattleFlow.TurnBanner(true, 2));
        }

        [Test]
        public void The_turn_sound_plays_on_a_side_change_outside_battle_kind_9()
        {
            Assert.IsTrue(BattleFlow.TurnSound(true, 0));
            Assert.IsTrue(BattleFlow.TurnSound(true, 1));
            Assert.IsFalse(BattleFlow.TurnSound(false, 1));
            Assert.IsFalse(BattleFlow.TurnSound(true, 9));
        }

        [Test]
        public void Without_the_turn_packet_the_fill_ends_waiting_for_the_opponent_until_the_turn_arrives()
        {
            var stage = new Stage();
            var flow = new BattleFlow(stage, Start());
            flow.Begin();
            Run(flow, BattleFlowSpec.FillWait + 1);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            CollectionAssert.AreEqual(new[] { "fill", "wait" }, stage.Log);
            Run(flow, 50);
            Assert.AreEqual(BattleFlow.Idle, flow.State);
            flow.OnTurn(true);
            Assert.AreEqual("unwait", stage.Log[stage.Log.Count - 1]);
            flow.Tick();
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.AreEqual(BattleFlowSpec.TurnWaitPlayer, flow.Wait);
        }

        [Test]
        public void A_turn_packet_during_the_fill_skips_the_waiting_notice()
        {
            var stage = new Stage();
            var flow = new BattleFlow(stage, Start());
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 2);
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.IsFalse(stage.Log.Contains("wait"));
            Assert.Contains("turn0+", stage.Log);
        }

        [Test]
        public void An_extra_turn_for_the_same_side_reports_no_change_and_skips_the_wait()
        {
            var stage = new Stage();
            var flow = new BattleFlow(stage, Start());
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitPlayer + 1);
            Assert.AreEqual(BattleFlow.Input, flow.State);
            flow.OnTurn(true);
            Assert.AreEqual(BattleFlow.Turn, flow.State);
            Assert.AreEqual(0, flow.Wait);
            Assert.AreEqual("turn0=", stage.Log[stage.Log.Count - 1]);
        }

        [Test]
        public void Using_an_item_enters_state_15_which_closes_the_dialogs()
        {
            var stage = new Stage();
            BattleStart start = Start();
            var flow = new BattleFlow(stage, start);
            var entered = new List<int>();
            flow.Entered += entered.Add;
            flow.Begin();
            flow.OnTurn(true);
            Run(flow, BattleFlowSpec.FillWait + 2 + BattleFlowSpec.TurnWaitPlayer + 1);
            entered.Clear();
            Assert.IsTrue(flow.TryItem(0));
            CollectionAssert.AreEqual(new[] { BattleFlow.Idle }, entered);
        }

        [Test]
        public void The_hp_bar_width_is_clamped_to_12_177()
        {
            Assert.AreEqual(177, BattleGeometry.HpWidth(150, 100));
            Assert.AreEqual(0, BattleGeometry.HpWidth(0, 100));
            Assert.AreEqual(0, BattleGeometry.HpWidth(10, 0));
            Assert.AreEqual(12, BattleGeometry.HpWidth(1, 1000));
            Assert.AreEqual(88, BattleGeometry.HpWidth(50, 100));
        }

        [Test]
        public void The_battle_sliders_snap_to_multiples_of_5()
        {
            Assert.AreEqual(50, BattleGeometry.SliderValue(0, 100, 0.52f));
            Assert.AreEqual(55, BattleGeometry.SliderValue(0, 100, 0.53f));
            Assert.AreEqual(60, BattleGeometry.SliderValue(0, 100, 0.58f));
            Assert.AreEqual(50, BattleGeometry.SliderValue(50, 200, 0));
            Assert.AreEqual(200, BattleGeometry.SliderValue(50, 200, 1));
        }

        [Test]
        public void The_chat_box_is_600_wide_until_the_stage_is_narrower_than_660()
        {
            Assert.AreEqual(600, BattleGeometry.ChatWidth(983));
            Assert.AreEqual(540, BattleGeometry.ChatWidth(600));
            Assert.AreEqual(100, BattleGeometry.ChatWidth(120));
        }

        [Test]
        public void The_banner_shift_scale_is_cell_over_52_clamped_to_0_8_1_3()
        {
            Assert.AreEqual(0.8f, BattleGeometry.ShiftScale(24), 1e-4);
            Assert.AreEqual(48 / 52f, BattleGeometry.ShiftScale(48), 1e-4);
            Assert.AreEqual(58 / 52f, BattleGeometry.ShiftScale(58), 1e-4);
            Assert.AreEqual(1.3f, BattleGeometry.ShiftScale(80), 1e-4);
        }

        [Test]
        public void The_banner_band_fades_in_columns_of_2()
        {
            List<(int x, int w, float alpha)> c = BannerBand.Columns(100, 336, 1);
            Assert.AreEqual((130, 276), (c[0].x, c[0].w));
            Assert.AreEqual(0.45f, c[0].alpha, 1e-5);
            Assert.AreEqual((100, 2), (c[1].x, c[1].w));
            Assert.AreEqual(0.015f, c[1].alpha, 1e-5);
            Assert.AreEqual((434, 2), (c[2].x, c[2].w));
            Assert.AreEqual(0.045f, c[3].alpha, 1e-5);
            Assert.AreEqual(31, c.Count);
            List<(int x, int w, float alpha)> odd = BannerBand.Columns(100, 345, 1);
            (int x, int w, float alpha) last = odd[odd.Count - 2];
            Assert.AreEqual((130, 1), (last.x, last.w));
            Assert.AreEqual(0.45f * 30.5f / 31, last.alpha, 1e-5);
        }

        [Test]
        public void Draw_region_applies_the_anchor_with_the_unrotated_size()
        {
            Assert.AreEqual((-50f, 266f, -270f), DrawRegion.Place(100, 200, 150, 132, 6, 10));
            Assert.AreEqual((25f, 200f, 0f), DrawRegion.Place(100, 200, 150, 132, 0, 17));
            Assert.AreEqual((250f, 134f, -90f), DrawRegion.Place(100, 200, 150, 132, 5, 6));
            Assert.AreEqual((175f, 200f, -180f), DrawRegion.Place(100, 200, 150, 132, 3, 33));
        }

        [Test]
        public void The_chat_bubble_sits_outside_the_speaker_and_clamps_to_the_stage()
        {
            int w = BattleBubble.Width(300, 700, 80);
            Assert.AreEqual(240, w);
            Assert.AreEqual(52, BattleBubble.Height(2));
            Assert.AreEqual(228, BattleBubble.Wrap(w));
            Assert.AreEqual((130, 348, 306, 397), BattleBubble.Place(300, 400, w, 52, 0, 983));
            Assert.AreEqual((710, 348, 766, 397), BattleBubble.Place(300, 400, w, 52, 1, 983));
            Assert.AreEqual((4, 348, 58, 397), BattleBubble.Place(52, 400, w, 52, 0, 983));
            Assert.AreEqual((739, 348, 1066, 397), BattleBubble.Place(600, 400, w, 52, 1, 983));
        }

        [Test]
        public void The_chat_bubble_lives_100_ticks_without_a_fade()
        {
            var m = new BattleBubble();
            m.Say("xin chào", 0);
            for (int i = 0; i < BattleLayoutSpec.Bubble.Life - 1; i++) m.Step();
            Assert.IsTrue(m.Visible);
            m.Step();
            Assert.IsFalse(m.Visible);
            m.Say("a", 0);
            m.Say("b", 0);
            Assert.AreEqual("b", m.Text);
        }

        [Test]
        public void Combo_stars_grow_3_per_tick_until_25_plus_5_n()
        {
            Assert.AreEqual(35, ComboStars.End(2));
            Assert.AreEqual(3, ComboStars.Radius(0));
            Assert.IsTrue(ComboStars.Alive(10, 2));
            Assert.AreEqual(33, ComboStars.Radius(10));
            Assert.IsFalse(ComboStars.Alive(11, 2));
            Assert.AreEqual(40, ComboStars.End(3));
        }

        [Test]
        public void The_frame_flash_plays_18_ticks_from_the_start_and_again_only_on_a_new_side()
        {
            var f = new BoardFlash();
            var seen = new List<float>();
            for (int i = 0; i < 20; i++)
            {
                seen.Add(f.Alpha);
                f.Step();
            }
            CollectionAssert.AreEqual(new[] { 1f, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1, 0, 1f / 3, 2f / 3, 1, 0, 1f / 3, 2f / 3, 0, 0 }, seen);
            Assert.IsFalse(f.Restart(0));
            Assert.AreEqual(0, f.Alpha);
            Assert.IsTrue(f.Restart(1));
            Assert.AreEqual(1, f.Alpha);
            Assert.IsFalse(f.Restart(1));
        }

        [Test]
        public void The_bounce_amplitude_is_a_float_quarter_of_the_speed()
        {
            var p = new PieceMotion();
            p.Fall(0, 0, 0, 1, 1, 0);
            for (int i = 0; i < 20 && p.Row == BattleBoardSpec.RowFall; i++) p.Step();
            Assert.AreEqual(0, p.Bounce);
            PieceDraw d = p.Draw(0.5f);
            float t = 0.5f / BattleBoardSpec.BounceTicks;
            Assert.AreEqual(PieceMotion.Wobble(t, 28 * BattleBoardSpec.BounceGain), d.Shift, 1e-4);
        }

        GameObject _host;

        [TearDown]
        public void Close()
        {
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
        }

        BoardView Board()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            var b = new BoardView(_host.transform, 0, 0, BattleBoardSpec.Cell, 0) { CanTouch = () => true };
            return b;
        }

        [Test]
        public void A_45_degree_drag_swaps_horizontally()
        {
            BoardView b = Board();
            Move? got = null;
            b.Swiped += m => got = m;
            b.Down(2 * 8 + 2);
            b.Drag(3 * 8 + 3);
            Assert.AreEqual(new Move(2, 2, 2, 3), got.Value, "sqjg.b: bằng nhau thì trục x thắng");
            got = null;
            b.Down(2 * 8 + 2);
            b.Drag(3 * 8 + 4);
            Assert.AreEqual(new Move(2, 2, 2, 3), got.Value);
        }

        [Test]
        public void The_mob_cursor_starts_at_the_last_cell_and_glides_from_there()
        {
            BoardView b = Board();
            Assert.AreEqual(BattleBoardSpec.Cursor.StartCell, b.LastCell);
            b.MobTurn();
            b.Glide(1, 10);
            Assert.AreEqual(10, b.LastCell);
            b.Select(20);
            Assert.AreEqual(20, b.LastCell);
        }
    }
}
