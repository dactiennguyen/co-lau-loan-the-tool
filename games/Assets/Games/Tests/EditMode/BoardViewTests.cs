using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.UI.Screens;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class BoardViewTests
    {
        GameObject _host;

        BoardView Board()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            var b = new BoardView(_host.transform, 0, 0, BattleBoardSpec.Cell, 0) { CanTouch = () => true };
            return b;
        }

        [TearDown]
        public void Close()
        {
            if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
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

        [Test]
        public void My_turn_shows_the_cyan_cursor_at_the_last_cell_without_a_tap()
        {
            BoardView b = Board();
            Assert.IsFalse(b.CursorOn);
            b.MyTurn();
            Assert.IsTrue(b.CursorOn);
            Assert.AreEqual(0, b.CursorSide);
            Assert.AreEqual(BattleBoardSpec.Cursor.StartCell, b.LastCell, "lượt đầu: ô ban đầu");
            b.MobTurn();
            b.Glide(1, 10);
            b.MyTurn();
            Assert.AreEqual(0, b.CursorSide, "lượt quái xong: khung đỏ thành xanh");
            Assert.AreEqual(10, b.LastCell, "đứng ở ô quái vừa đi");
        }

        [Test]
        public void A_diagonal_tie_drags_horizontally()
        {
            Assert.AreEqual(new Move(3, 3, 3, 4), BoardView.DragMove(3 * 8 + 3, 4 * 8 + 4));
            Assert.AreEqual(new Move(3, 3, 3, 4), BoardView.DragMove(3 * 8 + 3, 2 * 8 + 4));
            Assert.AreEqual(new Move(3, 3, 3, 2), BoardView.DragMove(3 * 8 + 3, 4 * 8 + 2));
            Assert.AreEqual(new Move(3, 3, 3, 2), BoardView.DragMove(3 * 8 + 3, 2 * 8 + 2));
            Assert.AreEqual(new Move(3, 3, 4, 3), BoardView.DragMove(3 * 8 + 3, 5 * 8 + 4), "(1, 2) → xuống");
        }

        [Test]
        public void Hint_phase_only_advances_while_shown_and_the_cursor_glides_one_cell_at_two_and_three()
        {
            _host = new GameObject("Host", typeof(RectTransform));
            var b = new BoardView(_host.transform, 0, 0, BattleBoardSpec.Cell, 0) { CanTouch = () => true };
            for (int i = 0; i < 3; i++) b.Step();
            Assert.AreEqual(0, b.HintPhase, "ẩn thì không tăng");
            b.ShowHint(new Move(1, 1, 1, 2));
            b.Step();
            b.Step();
            Assert.AreEqual(2, b.HintPhase);
            b.HideHint();
            b.Step();
            Assert.AreEqual(2, b.HintPhase);
            b.ShowHint(new Move(1, 1, 1, 2));
            Assert.AreEqual(2, b.HintPhase, "hiện lại không đặt về 0");
            Assert.AreEqual(1, BoardView.GlideStep(0, 1));
            Assert.AreEqual(1, BoardView.GlideStep(0, 2));
            Assert.AreEqual(1, BoardView.GlideStep(0, 3));
            Assert.AreEqual(2, BoardView.GlideStep(0, 4));
            Assert.AreEqual(3, BoardView.GlideStep(5, 0));
            Assert.AreEqual(4, BattleBoardSpec.Cursor.StartCell / 8);
            Assert.AreEqual(3, BattleBoardSpec.Cursor.StartCell % 8);
        }
    }
}
