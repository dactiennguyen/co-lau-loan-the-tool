using System.Collections.Generic;
using IconsFx = Games.Core.Battle.Presentation.SkillFxSpec.Icons;

namespace Games.Core.Battle.Presentation
{
    public sealed class BuffRow
    {
        public sealed class Icon
        {
            public int Type, Action, Wait = IconsFx.Appear, Bob, Count;
            public bool Up;
            public bool Visible => Wait <= 0;
        }

        public readonly List<Icon> Icons = new List<Icon>();

        public bool Add(int type, bool up)
        {
            foreach (Icon i in Icons)
                if (i.Up == up && i.Type == type) return false;
            Icons.Add(new Icon { Type = type, Up = up, Action = up ? type : IconsFx.Down });
            return true;
        }

        public bool Remove(int type, bool up) => Icons.RemoveAll(i => i.Up == up && i.Type == type) > 0;

        public void Step()
        {
            foreach (Icon i in Icons)
            {
                if (i.Wait >= 1)
                {
                    i.Wait--;
                    continue;
                }
                if (i.Bob >= IconsFx.BobSteps) i.Bob = 0;
                else if (++i.Count >= IconsFx.BobTicks)
                {
                    i.Bob++;
                    i.Count = 0;
                }
            }
        }

        public static (int x, int y) Place(int side, int k, int n, int boxX, int boxY, int boxW, int bob)
        {
            int x0 = boxX + (boxW - IconsFx.Slot * n) / 2;
            int inset = side == 0 ? boxW / 2 - IconsFx.Inset : IconsFx.Inset - boxW / 2;
            return (inset + x0 + IconsFx.Pitch * k, boxY - IconsFx.Raise + bob / 2);
        }
    }
}
