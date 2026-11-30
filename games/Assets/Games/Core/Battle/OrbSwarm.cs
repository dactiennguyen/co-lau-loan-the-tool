using System;
using O = Games.Core.Specs.SkillFxSpec.Orbs;

namespace Games.Core.Battle
{
    public sealed class OrbSwarm
    {
        public sealed class Orb
        {
            public int X, Y, Action, Tick, Tx, Ty, Vx, Vy;
            public bool Visible;
        }

        public readonly Orb[] Orbs;
        public int Stage, Gather;
        public bool Running = true;
        readonly int _p, _q;
        readonly Func<int, bool> _ended;

        public OrbSwarm(int[] xs, int[] ys, int p, int q, Func<int, bool> ended)
        {
            int n = Math.Min(O.Max, xs.Length);
            Orbs = new Orb[n];
            for (int i = 0; i < n; i++) Orbs[i] = new Orb { X = xs[i], Y = ys[i] };
            _p = p;
            _q = q;
            _ended = ended;
        }

        static int Toward(int a, int b, int v) => a < b ? Math.Min(b, a + v) : Math.Max(b, a - v);

        public void Step(Func<int, int> rand, Func<int> signed)
        {
            if (!Running) return;
            foreach (Orb o in Orbs) o.Tick++;
            switch (Stage)
            {
                case 0:
                    Gather = O.Gather;
                    foreach (Orb o in Orbs)
                    {
                        o.Visible = true;
                        o.Action = O.Fly;
                        o.Tick = 0;
                        o.Tx = _p + signed() % O.Spread;
                        o.Ty = _q + signed() % O.Spread;
                        int n = O.FlightBase + rand(O.FlightRandom);
                        o.Vx = Math.Max(1, Math.Abs(o.Tx - o.X) / n);
                        o.Vy = Math.Max(1, Math.Abs(o.Ty - o.Y) / n);
                    }
                    Stage = 1;
                    break;
                case 1:
                    if (--Gather == 0)
                    {
                        foreach (Orb o in Orbs)
                        {
                            o.Action = O.Wait;
                            o.Tick = 0;
                        }
                        Stage = 2;
                    }
                    break;
                default:
                    int seen = 0;
                    foreach (Orb o in Orbs)
                    {
                        if (o.Action == O.Wait)
                        {
                            o.X = Toward(o.X, o.Tx, o.Vx);
                            o.Y = Toward(o.Y, o.Ty, o.Vy);
                            if (o.X == o.Tx && o.Y == o.Ty)
                            {
                                o.Action = O.Pop;
                                o.Tick = 0;
                            }
                        }
                        else if (o.Visible && o.Action == O.Pop && _ended(o.Tick)) o.Visible = false;
                        if (o.Visible) seen++;
                    }
                    if (seen == 0) Running = false;
                    break;
            }
        }
    }
}
