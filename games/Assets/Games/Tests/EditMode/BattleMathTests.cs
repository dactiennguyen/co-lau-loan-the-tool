using System;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Dev;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleMathTests
    {
        [Test]
        public void The_shadow_is_the_file_halved_and_shifted_toward_the_mirrored_side()
        {
            Assert.AreEqual((38, 8, -6), BattleGeometry.Shadow(77, 17, 0), "sqj.e2 0x1e060dc: tệp / sqk.c() = 2; sqh.c(4, 38, 26) 0x1d6452c = round(5,85) = 6, G.h = 2 → trừ");
            Assert.AreEqual((38, 8, 6), BattleGeometry.Shadow(77, 17, 1), "G.h = 0 ở bên 1 → cộng");
            Assert.AreEqual((26, 4, -4), BattleGeometry.Shadow(52, 8, 0), "cỡ logic 26 × 4 (sqh.G) thì lệch 4");
            Assert.AreEqual((17, 79, 38, 8), BattleGeometry.FrameShadow(77, 17, 84, 81, true),
                "hồ sơ quay phải (e(2), h = 2): tâm 84/2 − 6 = 36, trái 36 − 19; đỉnh 0 + 81 − 2");
            Assert.AreEqual((29, 79, 38, 8), BattleGeometry.FrameShadow(77, 17, 84, 81, false), "không lật thì cộng 6");
        }

        [Test]
        public void The_cell_size_and_origin_match_the_documented_1068x500_example()
        {
            Assert.AreEqual(48, BattleGeometry.Cell(1068, 500, 100));
            Assert.AreEqual((342, 93), BattleGeometry.Origin(1068, 500, 48));
            Assert.AreEqual(120, BattleGeometry.MaxScale(1068, 500));
            Assert.AreEqual(58, BattleGeometry.Cell(1068, 500, 300));
            Assert.AreEqual(24, BattleGeometry.Cell(1068, 500, 50));
            Assert.AreEqual(24, BattleGeometry.Cell(1068, 500, 10));
        }

        [Test]
        public void At_half_board_scale_the_board_lands_where_the_real_screenshot_shows_it()
        {
            (int x, int y) = BattleGeometry.Origin(1068, 500, 24);
            Assert.AreEqual(438, x);
            Assert.AreEqual(189, y);
            Assert.AreEqual((217, 644, 173), BattleGeometry.Panels(x, y, 24));
        }

        [Test]
        public void Side_panels_and_fighter_spots_match_the_documented_example()
        {
            Assert.AreEqual((121, 740, 77), BattleGeometry.Panels(342, 93, 48));
            Assert.AreEqual((282, 420), BattleGeometry.Spot(0, 1068, 500, 48));
            Assert.AreEqual((820, 420), BattleGeometry.Spot(3, 1068, 500, 48));
            Assert.AreEqual((534, 235), BattleGeometry.BannerCenter(1068, 500));
        }

        [Test]
        public void Drop_waits_follow_the_documented_rows_to_ticks_table()
        {
            int[] expected = { 3, 4, 5, 6, 6, 7, 7, 8 };
            for (int n = 1; n <= 8; n++)
                Assert.AreEqual(expected[n - 1], BattlePacing.DropTicks(BattleBoardSpec.Cell * n) + BattleFlowSpec.DropExtra, "rows " + n);
        }

        [Test]
        public void Piece_codes_map_to_sheets()
        {
            Assert.AreEqual(0, PieceMotion.SheetOf(0));
            Assert.AreEqual(8, PieceMotion.SheetOf(10));
            Assert.AreEqual(3, PieceMotion.SheetOf(13));
            Assert.AreEqual(5, PieceMotion.SheetOf(25));
            Assert.AreEqual(6, PieceMotion.SheetOf(70));
            Assert.AreEqual(-1, PieceMotion.SheetOf(90));
        }

        [Test]
        public void A_swap_slides_14_units_a_tick_and_takes_three_ticks()
        {
            var p = new PieceMotion();
            p.Place(0, 0, 1);
            p.Slide(1, 0);
            p.Step();
            Assert.AreEqual(21 + 14, p.X);
            p.Step();
            p.Step();
            Assert.AreEqual(63, p.X);
            Assert.AreEqual(BattleBoardSpec.RowIdle, p.Row);
            Assert.AreEqual(1, p.Draw(0.5f).ScaleX);
        }

        [Test]
        public void A_fall_speeds_up_by_14_and_bounces_for_ten_ticks()
        {
            var p = new PieceMotion();
            p.Fall(0, -2, 0, 3, 2, 0);
            int ticks = 0;
            while (p.Row == BattleBoardSpec.RowFall) { p.Step(); ticks++; }
            Assert.AreEqual(BattlePacing.DropTicks(5 * BattleBoardSpec.Cell), ticks);
            Assert.AreEqual(PieceMotion.CellY(3), p.Y);
            Assert.AreEqual(0, p.Bounce);
            PieceDraw d = p.Draw(0.5f);
            Assert.Less(d.ScaleY, 1f);
            Assert.Greater(d.ScaleX, 1f);
            for (int i = 0; i < BattleBoardSpec.BounceTicks; i++) p.Step();
            Assert.AreEqual(-1, p.Bounce);
            Assert.IsFalse(p.Busy);
        }

        [Test]
        public void Falling_stretch_is_capped_at_ten_percent()
        {
            Assert.AreEqual(1f, PieceMotion.Stretch(0));
            Assert.AreEqual(1.1f, PieceMotion.Stretch(1000), 1e-5);
            Assert.AreEqual(0f, PieceMotion.Wobble(0, 14));
            Assert.AreEqual(0f, PieceMotion.Wobble(1, 14));
        }

        [Test]
        public void A_cleared_piece_plays_eight_frames_then_hides()
        {
            var p = new PieceMotion();
            p.Place(2, 2, 4);
            p.Clear(0);
            var frames = new System.Collections.Generic.List<int>();
            for (int i = 0; i < 8; i++)
            {
                frames.Add(p.Draw().Frame);
                p.Step();
            }
            CollectionAssert.AreEqual(BattleBoardSpec.ClearFrames, frames);
            Assert.IsFalse(p.Draw().Visible);
        }

        [Test]
        public void Box_clear_shrinks_three_a_tick_after_its_delay()
        {
            var p = new PieceMotion();
            p.Place(0, 0, 1);
            p.BoxClear(2);
            p.Step();
            p.Step();
            Assert.AreEqual(42, p.Box);
            p.Step();
            Assert.AreEqual(39, p.Box);
            for (int i = 0; i < 14; i++) p.Step();
            Assert.IsFalse(p.Draw().Visible);
        }

        [Test]
        public void Damage_colours_follow_the_flag_and_power_table()
        {
            Assert.AreEqual(BattleNumberSpec.RowPurple, BattleNumbers.ColorRow(1, true, -5));
            Assert.AreEqual(BattleNumberSpec.RowGreen, BattleNumbers.ColorRow(1, false, -5));
            Assert.AreEqual(BattleNumberSpec.RowOrange, BattleNumbers.ColorRow(3, true, -5));
            Assert.AreEqual(BattleNumberSpec.RowGold, BattleNumbers.ColorRow(3, false, -5));
            Assert.AreEqual(BattleNumberSpec.RowBlue, BattleNumbers.ColorRow(0, true, -5));
            Assert.AreEqual(BattleNumberSpec.RowRed, BattleNumbers.ColorRow(0, false, -5));
            Assert.AreEqual(BattleNumberSpec.RowRed, BattleNumbers.ColorRow(1, true, 5));
        }

        [Test]
        public void Numbers_lay_out_with_the_advance_table_and_rise_one_unit_a_tick_for_30_ticks()
        {
            Assert.AreEqual(BattleNumberSpec.Advance[11] + BattleNumberSpec.Advance[1] + BattleNumberSpec.Advance[4] - 2, BattleNumbers.Width("-14"), 1e-4);
            var layout = BattleNumbers.Layout("-1", 100);
            Assert.AreEqual(BattleNumberSpec.Minus, layout[0].glyph);
            Assert.AreEqual(1, layout[1].glyph);
            float start = 100 - BattleNumbers.Width("-1") / 2;
            Assert.AreEqual((int)Math.Round(start + BattleNumberSpec.Advance[11] / 2 - 11, MidpointRounding.AwayFromZero), layout[0].x);
            Assert.AreEqual(12, BattleNumbers.Glyph('x'));
            Assert.AreEqual(90, BattleNumbers.Rise(100, 10));
            Assert.IsTrue(BattleNumbers.Alive(29));
            Assert.IsFalse(BattleNumbers.Alive(30));
        }

        [Test]
        public void Turn_banners_pop_from_1_4_and_fade_after_960_ms()
        {
            Assert.AreEqual(1.4f, BattleBanners.Scale(BattleBannerSpec.Mine, 0), 1e-4);
            Assert.AreEqual(1f, BattleBanners.Scale(BattleBannerSpec.Mine, 6), 1e-4);
            Assert.AreEqual(1f, BattleBanners.Alpha(BattleBannerSpec.Mine, 10, 30), 1e-4);
            Assert.AreEqual(0.5f, BattleBanners.Alpha(BattleBannerSpec.Mine, 27, 30), 1e-4);
            Assert.AreEqual(6f, BattleBanners.Shift(BattleBannerSpec.Theirs, 27), 1e-4);
            Assert.AreEqual(1.3f, BattleBanners.Scale(BattleBannerSpec.NoMove, 0), 1e-4);
            Assert.AreEqual(1f, BattleBanners.Scale(BattleBannerSpec.NoMove, 6), 1e-4);
            Assert.AreEqual(30, BattleBanners.Duration(BattleBannerSpec.Mine));
            Assert.AreEqual(20, BattleBanners.Duration(BattleBannerSpec.NoMove));
            Assert.AreEqual(40, BattleBanners.Duration(BattleBannerSpec.Count));
        }

        [Test]
        public void The_clock_turns_red_under_six_seconds_and_pulses_for_250_ms()
        {
            Assert.AreEqual(30, BattleClock.Seconds(30000));
            Assert.AreEqual(30, BattleClock.Seconds(29001));
            Assert.AreEqual(6, BattleClock.Seconds(5400));
            Assert.AreEqual(5, BattleClock.Seconds(5000));
            Assert.AreEqual(1, BattleClock.Seconds(1));
            Assert.AreEqual(0, BattleClock.Seconds(0));
            Assert.AreEqual(0, BattleClock.Seconds(-40));
            Assert.IsFalse(BattleClock.Red(6000));
            Assert.IsFalse(BattleClock.Red(5400));
            Assert.IsFalse(BattleClock.Red(5001));
            Assert.IsTrue(BattleClock.Red(5000));
            Assert.AreEqual(1f, BattleClock.Scale(10000));
            Assert.AreEqual(1.08f, BattleClock.Scale(5000), 1e-4);
            Assert.AreEqual(1f, BattleClock.Scale(4700), 1e-4);
        }

        [Test]
        public void The_clock_digits_sit_on_the_plate_circle_not_the_plate_centre()
        {
            Assert.AreEqual(2, BattleClock.PlateTop(41));
            Assert.AreEqual(35, BattleClock.DigitTop(41));
            Assert.AreEqual(-6, BattleClock.DigitTop(100) - 100);
        }

        [Test]
        public void The_end_banner_runs_its_intro_then_holds_frame_two_for_51_ticks()
        {
            Assert.AreEqual(51, BattleEndBanner.Length);
            Assert.AreEqual(0, BattleEndBanner.Frame(0));
            Assert.AreEqual(2, BattleEndBanner.Frame(3));
            Assert.AreEqual(1, BattleEndBanner.Frame(4));
            Assert.AreEqual(2, BattleEndBanner.Frame(50));
            Assert.AreEqual(-1, BattleEndBanner.Frame(51));
        }

        [Test]
        public void The_combat_dialog_slides_8_7_5_holds_20_and_closes_when_ready()
        {
            var m = new VsDialogModel();
            m.Step();
            Assert.AreEqual(8, m.Offset);
            m.Step();
            Assert.AreEqual(15, m.Offset);
            m.Step();
            Assert.AreEqual(20, m.Offset);
            for (int i = 0; i < 25; i++) m.Step();
            Assert.IsFalse(m.Closed);
            m.Ready = true;
            m.Step();
            Assert.IsTrue(m.Closed);
            Assert.IsFalse(m.TimedOut);
        }

        [Test]
        public void The_combat_dialog_times_out_after_2000_ticks()
        {
            var m = new VsDialogModel();
            for (int i = 0; i < BattleVsSpec.Timeout; i++) m.Step();
            Assert.IsFalse(m.Closed);
            m.Step();
            Assert.IsTrue(m.TimedOut);
        }

        [Test]
        public void Iq_labels_follow_the_thresholds()
        {
            Assert.AreEqual("Siêu gà", BattleIq.Name(0));
            Assert.AreEqual("Bờm", BattleIq.Name(5));
            Assert.AreEqual("Ma lanh", BattleIq.Name(9));
            Assert.AreEqual("Tốc chiến", BattleIq.Name(11));
            Assert.AreEqual("Tuyệt đỉnh", BattleIq.Name(10));
        }

        [Test]
        public void The_offline_battle_rejects_illegal_moves_and_its_refill_replays_on_the_client()
        {
            var battle = new OfflineBattle(new Random(4));
            BattleStart start = battle.Open("hero", 3, new BattleTarget { MobId = "m", Name = "Gà", Level = 1 });
            var client = new Board(start.Board);
            Move bad = default;
            for (int c = 0; c + 1 < 8; c++)
                if (!Rules.IsLegal(client, new Move(0, c, 0, c + 1))) { bad = new Move(0, c, 0, c + 1); break; }
            Assert.IsNull(battle.PlayerMove(bad));
            Move m = Rules.LegalMoves(client)[0];
            MoveResult r = battle.PlayerMove(m);
            Assert.IsNotNull(r);
            client.Swap(m);
            Outcome o = Rules.Settle(client, new ListRefill(r.Refill));
            if (r.Reshuffle == null) CollectionAssert.AreEqual(battle.Board.Cells, client.Cells);
            Assert.AreEqual(o.Count(Piece.Sword) * OfflineBattleSpec.PlayerSword, r.Units[0].Damage);
            Assert.AreEqual(r.ExtraTurn ? 0 : 1, battle.Side);
        }

        [Test]
        public void The_offline_battle_ends_when_a_side_reaches_zero_hp()
        {
            var battle = new OfflineBattle(new Random(8));
            BattleStart start = battle.Open("hero", 3, new BattleTarget { MobId = "m", Name = "Gà", Level = 1 });
            start.Opponent.Hp = 1;
            start.Player.Hp = 1;
            MoveResult last = null;
            for (int i = 0; i < 200 && !battle.Over; i++)
                last = battle.Side == 0 ? battle.PlayerMove(Rules.LegalMoves(battle.Board)[0]) : battle.MobMove();
            Assert.IsTrue(battle.Over);
            Assert.IsTrue(last.End);
            Assert.AreEqual(start.Opponent.Hp <= 0, last.Won);
        }
    }
}
