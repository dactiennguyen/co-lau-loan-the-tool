using System;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Specs;
using Games.UI.Screens;

namespace Games.Dev
{
    public static class Board03Poses
    {
        public static void Say(BattleScreen s, string text) => s.SayChat(text);

        public static void Turn(BattleScreen s, int side) => s.Controller.ShowTurn(side, true);

        public static void Waiting(BattleScreen s) => s.Controller.Waiting(true);

        public static bool Hint(BattleScreen s, int dir)
        {
            foreach (Move legal in Rules.LegalMoves(s.Controller.Flow.Board))
                foreach (Move m in new[] { legal, new Move(legal.R2, legal.C2, legal.R1, legal.C1) })
                {
                    int d = m.C2 > m.C1 ? 0 : m.C2 < m.C1 ? 2 : m.R2 > m.R1 ? 1 : 3;
                    if (d != dir) continue;
                    s.Stage.Board.ShowHint(m);
                    return true;
                }
            return false;
        }

        public static void Arrow(BattleScreen s, int side, int dir)
        {
            int[] dr = { 0, 1, 0, -1 }, dc = { 1, 0, -1, 0 };
            s.Stage.Board.Point(side, new Move(3, 3, 3 + dr[dir], 3 + dc[dir]));
        }

        public static void Combo(BattleScreen s, int n)
        {
            (int px, int py) = ComboCounter.Place(new ComboRun(0, 3, 2, 1, 3));
            (float x, float y) = s.Stage.Board.BoardPoint(px, py);
            s.Stage.Effects.Combo(n, x, y);
        }

        public static void Flash(BattleScreen s, int side)
        {
            s.Stage.Board.Flash(side);
            if (side == 1) s.Stage.Board.MobTurn();
        }
    }
}
