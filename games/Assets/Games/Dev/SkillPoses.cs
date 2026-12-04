using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.UI.Screens;

namespace Games.Dev
{
    public static class SkillPoses
    {
        public static readonly int[] Codes =
        {
            1000, 1001, 1002, 1003, 1004, 1005, 1006, 1007, 1008,
            2000, 2001, 2002, 2003, 2004, 2005, 2006, 2007, 2008,
            4000, 4001, 4002, 4003, 4004, 4005, 4006, 4007, 4008,
        };

        public static readonly int[] Ticks =
        {
            18, 18, 14, 38, 8, 6, 18, 16, 14,
            18, 14, 14, 18, 5, 4, 10, 22, 12,
            18, 6, 5, 8, 38, 6, 12, 18, 18,
        };

        static int Cell(int row, int col) => row * 8 + col;

        static void Block(List<int> into, int row, int col, int size)
        {
            for (int r = 0; r < size; r++)
                for (int c = 0; c < size; c++) into.Add(Cell(row + r, col + c));
        }

        public static MoveResult Result(int code, int side)
        {
            var r = new MoveResult { Side = side, Skill = code };
            switch (code)
            {
                case 1000:
                case 4000:
                    r.Targets.AddRange(new[] { Cell(2, 5), Cell(0, 2) });
                    Block(r.Cells, 2, 5, 2);
                    Block(r.Cells, 0, 2, 2);
                    break;
                case 4008:
                    r.Targets.AddRange(new[] { Cell(1, 1), Cell(4, 4), Cell(6, 2) });
                    foreach (int t in r.Targets) Block(r.Cells, t / 8, t % 8, 2);
                    break;
                case 1001:
                    r.Cells.AddRange(new[] { Cell(0, 1), Cell(1, 4), Cell(2, 6), Cell(3, 2), Cell(4, 5), Cell(5, 0), Cell(6, 3), Cell(7, 7) });
                    break;
                case 1006:
                case 4006:
                    r.Targets.Add(Cell(3, 3));
                    Block(r.Cells, 2, 2, 3);
                    break;
                case 1007:
                    r.Targets.Add(Cell(0, 2));
                    Block(r.Cells, 0, 2, 4);
                    break;
                case 4007:
                    r.Targets.Add(Cell(1, 1));
                    Block(r.Cells, 1, 1, 4);
                    break;
                case 1008:
                    r.Targets.Add(Cell(0, 3));
                    for (int row = 0; row < 8; row++) r.Cells.Add(Cell(row, 3));
                    break;
                case 2000:
                    r.Cells.AddRange(new[] { Cell(5, 0), Cell(2, 4), Cell(7, 5) });
                    break;
                case 2006:
                    r.Targets.Add(Cell(4, 0));
                    for (int col = 0; col < 8; col++) r.Cells.Add(Cell(4, col));
                    break;
                case 2007:
                    r.Targets.AddRange(new[] { Cell(1, 1), Cell(3, 4), Cell(5, 2), Cell(6, 6) });
                    break;
                case 2008:
                    r.Cells.AddRange(new[] { Cell(1, 2), Cell(3, 6), Cell(5, 1), Cell(6, 5) });
                    break;
            }
            return r;
        }

        public static void Cast(BattleScreen s, int code, int side)
        {
            s.Stage.Fighter(side).Cast();
            s.Stage.Skills.Cast(Result(code, side), s.Controller.Start.Side(side).Element);
        }

        public static void Buffs(BattleScreen s)
        {
            foreach (int code in new[] { 1002, 2001, 2002 }) s.Stage.Skills.Cast(Result(code, 0));
            s.Stage.Skills.Cast(Result(4002, 0));
        }
    }
}
