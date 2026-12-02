using System;
using System.Collections.Generic;
using Games.Core.Specs;
using P = Games.Core.Specs.SkillScriptSpec;

namespace Games.Core.Battle
{
    public enum SkillFx { Projectile, Ring, Drop, Still, Lion, Palm, Phoenix, Chain, Shock, Bolt, Pillar, Orbs, Poison }

    public enum SkillHitKind { Struck, Bars, Recoil }

    public sealed class SkillSpawn
    {
        public int Sheet;
        public SkillFx Fx;
        public int X1, Y1, X2, Y2, Delay;
        public float Scale = 1;
        public int PivotX, PivotY;
        public int[] Xs = new int[0], Ys = new int[0];
    }

    public readonly struct SkillHit
    {
        public readonly SkillHitKind Kind;
        public readonly int Side, Count, Ticks, Delay;
        public readonly bool Rush;

        public SkillHit(SkillHitKind kind, int side, int count, int ticks, int delay = 0, bool rush = false)
        {
            Kind = kind; Side = side; Count = count; Ticks = ticks; Delay = delay; Rush = rush;
        }
    }

    public readonly struct SkillIcon
    {
        public readonly int Side, Type;
        public readonly bool Up;

        public SkillIcon(int side, int type, bool up) { Side = side; Type = type; Up = up; }
    }

    public sealed class SkillSword
    {
        public int Side, Burst, X, Y, SlashX, SlashY;
    }

    public sealed class SkillPlan
    {
        public readonly List<SkillSpawn> Spawns = new List<SkillSpawn>();
        public readonly List<SkillHit> Hits = new List<SkillHit>();
        public readonly List<SkillIcon> Icons = new List<SkillIcon>();
        public SkillSword Sword;
        public int Wait;
    }

    public struct SkillBox
    {
        public int X, Y, W, H;
        public float Scale;
        public int Element;

        public SkillBox(int x, int y, int w, int h, float scale = 1, int element = -1)
        {
            X = x; Y = y; W = w; H = h; Scale = scale; Element = element;
        }

        public int Cx => X + W / 2;
        public int Cy => Y + H / 2;
        public int Foot => Y + H;
    }

    public sealed class SkillStage
    {
        public readonly SkillBox[] Boxes = new SkillBox[2];
        public int BoardX, BoardY, ScreenWidth;
        public float Zoom = 1;

        public int CellX(int col) => BoardX + Round((BattleBoardSpec.Half + col * BattleBoardSpec.Cell) * Zoom);
        public int CellY(int row) => BoardY + Round((BattleBoardSpec.Half + row * BattleBoardSpec.Cell) * Zoom);
        public int Half => Round(BattleBoardSpec.Half * Zoom);
        public int BoardWidth => Round(BattleBoardSpec.Grid * BattleBoardSpec.Cell * Zoom);

        public int D(int side, int v)
        {
            SkillBox b = Boxes[side];
            float cx = b.X + b.W * 0.5f;
            return Round(cx + (v - cx) * b.Scale);
        }

        public int E(int side, int v)
        {
            SkillBox b = Boxes[side];
            float dy = b.Y + b.H;
            return Round(dy + (v - dy) * b.Scale);
        }

        public static int Round(float v) => (int)Math.Floor(v + 0.5f);

        public static int Toward(int a, int b, float f) => f == 1 || f <= 0 ? a : Round((a - b) / f + b);
    }

    public static class SkillScript
    {
        public static SkillPlan Plan(int code, int side, SkillStage s, IReadOnlyList<int> targets, IReadOnlyList<int> cells, Func<int, int> rand, int arg = MoveResult.NoArg)
        {
            var p = new SkillPlan();
            IReadOnlyList<int> aimed = targets, broken = cells;
            int t = 1 - side, n = BattleBoardSpec.Grid, half = s.Half;
            SkillBox tb = s.Boxes[t], cb = s.Boxes[side];
            int w24 = side == 0 ? P.Diagonal : -P.Diagonal;
            int tx = s.D(t, tb.Cx), ty = s.E(t, tb.Cy), tf = s.E(t, tb.Foot);
            float sT = tb.Scale, sC = cb.Scale, o = s.Zoom;
            p.Wait = FixedWait(code);
            switch (code)
            {
                case 1000:
                case 2003:
                case 4000:
                case 4008:
                {
                    int sheet = code == P.Meteor ? P.MeteorSheet : code;
                    Add(p, sheet, SkillFx.Projectile, tx - w24, ty - P.Diagonal, tx, ty, P.FirstDelay, sT, tx, ty);
                    if (code == 2003) break;
                    int spread = code == P.Meteor ? P.MeteorDelayRandom : P.CellDelayRandom, most = Math.Max(P.Wait.MeteorFloor, P.FirstDelay);
                    foreach (int c in aimed)
                    {
                        int x = s.CellX(c % n) + half, y = s.CellY(c / n) + half, delay = rand(spread) + P.CellDelayBase;
                        Add(p, sheet, SkillFx.Projectile, x - w24, y - P.Diagonal, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    p.Wait = most - P.Wait.Back;
                    break;
                }
                case 1001:
                    for (int i = 0; i < broken.Count; i++)
                    {
                        int x = s.CellX(broken[i] % n), y = s.CellY(broken[i] / n);
                        Add(p, code, SkillFx.Ring, x, y, x, y, P.RingDelayBase + P.RingDelayStep * i, o, x, y);
                    }
                    p.Wait = P.RingDelayBase + P.RingDelayStep * (broken.Count - 1) - P.Wait.Back;
                    break;
                case 1004:
                    Add(p, code, SkillFx.Lion, tx, tf, tx, tf, 0, sT, tx, tf);
                    break;
                case 4003:
                    Add(p, code, SkillFx.Still, tx, tf, tx, tf, P.FirstDelay, sT, tx, tf);
                    p.Hits.Add(new SkillHit(SkillHitKind.Recoil, t, 0, 0));
                    break;
                case 1005:
                case 4005:
                {
                    int x1 = SkillStage.Toward(s.D(side, cb.Cx), tx, sT), y1 = SkillStage.Toward(s.E(side, cb.Cy), ty, sT);
                    Add(p, code, SkillFx.Palm, x1, y1, tx, ty, P.PalmWait, sT, tx, ty);
                    break;
                }
                case 1006:
                {
                    int most = Math.Max(P.Wait.ColumnFloor, P.FirstDelay);
                    Add(p, code, SkillFx.Projectile, tx - w24, tf - P.Diagonal, tx, tf, P.FirstDelay, sT, tx, tf);
                    foreach (int c in aimed)
                    {
                        int x = s.CellX(c % n + 1), y = s.CellY(c / n + 1), delay = rand(P.ColumnDelayRandom) + P.ColumnDelayBase;
                        Add(p, code, SkillFx.Projectile, x - w24, y - P.Diagonal, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    p.Wait = most - P.Wait.Back;
                    break;
                }
                case 1007:
                {
                    int most = Math.Max(P.Wait.ColumnFloor, P.FirstDelay);
                    Add(p, code, SkillFx.Drop, tx, tf, tx, tf, P.FirstDelay, sT, tx, tf);
                    foreach (int c in aimed)
                    {
                        int x = s.CellX(c % n + 1) + half, y = s.CellY(c / n + 3) + half, delay = rand(P.ColumnDelayRandom) + P.LavaDelayBase;
                        Add(p, code, SkillFx.Drop, x, y, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    p.Wait = most - P.Wait.Back;
                    break;
                }
                case 4007:
                {
                    int most = P.LateHitFloor;
                    foreach (int c in aimed)
                    {
                        int x = s.CellX(c % n + 1), y = s.CellY(c / n + 2) + half, delay = rand(P.SnowDelayRandom) + P.SnowDelayBase;
                        Add(p, code, SkillFx.Drop, x, y, x, SkillStage.Toward(0, y, o), delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    LateHit(p, t, most);
                    p.Wait = most - P.Wait.Back;
                    break;
                }
                case 4006:
                {
                    int most = P.Wait.ColumnFloor;
                    Add(p, code, SkillFx.Projectile, tx, ty - P.Diagonal, tx, ty, 0, sT, tx, ty);
                    foreach (int c in aimed)
                    {
                        int x = s.CellX(c % n + 1), y = s.CellY(c / n + 1), delay = rand(P.SnowDelayRandom) + P.SnowDelayBase;
                        Add(p, code, SkillFx.Projectile, x, y - P.Diagonal, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    p.Wait = most - P.Wait.Back;
                    break;
                }
                case 1008:
                    if (aimed.Count > 0)
                    {
                        int x = s.CellX(aimed[0] % n + 1) + half, y = s.CellY(P.PhoenixRow) + half;
                        Add(p, code, SkillFx.Phoenix, x, y, x, SkillStage.Toward(0, y, o), P.FirstDelay, o, x, y);
                    }
                    break;
                case 4001:
                {
                    int x = s.D(side, cb.Cx), y = s.E(side, cb.Foot - P.HealRaise);
                    Add(p, code, SkillFx.Still, x, y, x, y, P.FirstDelay, sC, x, y);
                    p.Hits.Add(new SkillHit(SkillHitKind.Bars, side, 0, P.HealBars));
                    break;
                }
                case 2000:
                    p.Wait = Chain(p, s, t, tx, ty, broken) - P.Wait.Back;
                    break;
                case 2004:
                {
                    int ex = side == 0 ? cb.X + cb.W : cb.X;
                    int x2 = s.D(t, side == 0 ? tb.Cx + P.ShockReach : tb.Cx - P.ShockReach), y2 = s.E(t, tb.Cy + P.ShockDrop);
                    int x1 = SkillStage.Toward(s.D(side, ex), x2, sT), y1 = SkillStage.Toward(s.E(side, cb.Cy + P.ShockDrop), y2, sT);
                    Add(p, code, SkillFx.Shock, x1, y1, x2, y2, P.FirstDelay, sT, x2, y2);
                    if (arg + 1 > 0) p.Icons.Add(new SkillIcon(t, P.Icons.Debuff, false));
                    break;
                }
                case 4002:
                {
                    int y = s.E(side, cb.Cy + P.PoisonDrop);
                    Add(p, code, SkillFx.Poison, SkillStage.Toward(s.D(side, cb.Cx), tx, sT), y, tx, y, P.FirstDelay, sT, tx, y);
                    p.Icons.Add(new SkillIcon(t, P.Icons.Debuff, false));
                    break;
                }
                case 2006:
                    Bolts(p, s, side, tx, aimed, rand);
                    break;
                case 2007:
                {
                    int most = P.LateHitFloor;
                    for (int i = 0; i < aimed.Count; i++)
                    {
                        int x = s.CellX(aimed[i] % n + 1), y = s.CellY(aimed[i] / n + 1) - half;
                        int wait = P.PillarDelayBase + rand(P.PillarDelayRandom);
                        Add(p, code, SkillFx.Pillar, x, y, x, SkillStage.Toward(0, y, o), wait + P.PillarDelayStep * i, o, x, y);
                        most = Math.Max(most, wait);
                    }
                    int by = s.E(t, tb.Foot - P.PillarBodyRaise);
                    Add(p, code, SkillFx.Pillar, tx, by, tx, SkillStage.Toward(0, by, sT), most - P.PillarBodyLead, sT, tx, by);
                    LateHit(p, t, most);
                    p.Wait = most - P.Wait.Back;
                    break;
                }
                case 2008:
                {
                    SkillSpawn orb = Add(p, code, SkillFx.Orbs, 0, 0, tx, ty, P.OrbDelay, sT, tx, ty);
                    orb.Xs = new int[broken.Count];
                    orb.Ys = new int[broken.Count];
                    for (int i = 0; i < broken.Count; i++)
                    {
                        orb.Xs[i] = SkillStage.Toward(s.CellX(broken[i] % n), tx, sT);
                        orb.Ys[i] = SkillStage.Toward(s.CellY(broken[i] / n), ty, sT);
                    }
                    break;
                }
                default:
                {
                    int icon = Array.IndexOf(P.Icons.Codes, code);
                    if (icon >= 0) p.Icons.Add(new SkillIcon(side, P.Icons.Types[icon], true));
                    else if (Array.IndexOf(P.Sword.Codes, code) >= 0)
                    {
                        p.Sword = new SkillSword { Side = side, Burst = cb.Element / 2, X = tb.Cx, Y = tb.Cy, SlashX = cb.Cx, SlashY = cb.Foot };
                        p.Hits.Add(new SkillHit(SkillHitKind.Struck, t, P.Sword.HitCount, P.Sword.HitTicks, P.Sword.HitDelay, true));
                    }
                    break;
                }
            }
            foreach (int[] row in P.Struck)
                if (row[0] == code) p.Hits.Add(new SkillHit(SkillHitKind.Struck, t, row[1], row[2]));
            return p;
        }

        static int FixedWait(int code)
        {
            foreach (int[] row in P.Wait.Fixed)
                if (row[0] == code) return row[1];
            return P.Wait.Unknown;
        }

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        public static int CastWait(int code, int a74) =>
            StepPacer.Ticks(Math.Max(a74, code == P.Wait.Phoenix ? P.Wait.PhoenixFloor : 0) + P.Wait.Add);

        static void LateHit(SkillPlan p, int t, int most) => p.Hits.Add(new SkillHit(SkillHitKind.Struck, t, most, most - P.LateHitBars));

        public static string CastSound(int code) => (code / BattleSkillSpec.Stride) switch
        {
            1 => P.CastSounds[0],
            2 => P.CastSounds[1],
            4 => P.CastSounds[2],
            _ => null,
        };

        public static string SkillSound(int code)
        {
            int i = Array.IndexOf(P.Sword.Codes, code);
            if (i >= 0) return P.Sword.Sounds[i];
            return Array.IndexOf(P.SkillSounds.Codes, code) >= 0 ? P.SkillSounds.Prefix + code : null;
        }

        static int Chain(SkillPlan p, SkillStage s, int t, int tx, int ty, IReadOnlyList<int> points)
        {
            int n = BattleBoardSpec.Grid, count = points.Count + 1;
            var xs = new int[count];
            var ys = new int[count];
            for (int i = 0; i < points.Count; i++)
            {
                xs[i] = SkillStage.Toward(s.CellX(points[i] % n), tx, s.Zoom);
                ys[i] = SkillStage.Toward(s.CellY(points[i] / n), ty, s.Zoom);
            }
            xs[count - 1] = tx;
            ys[count - 1] = ty;
            int life = P.ChainLifeBase + P.ChainStep * count;
            p.Hits.Add(new SkillHit(SkillHitKind.Struck, t, life, P.ChainHitBase + P.ChainStep * count));
            SkillSpawn chain = Add(p, 2000, SkillFx.Chain, tx, ty, tx, ty, life, s.Zoom, tx, ty);
            chain.Xs = xs;
            chain.Ys = ys;
            return life;
        }

        static void Bolts(SkillPlan p, SkillStage s, int side, int tx, IReadOnlyList<int> rows, Func<int, int> rand)
        {
            int t = 1 - side, n = BattleBoardSpec.Grid;
            SkillBox cb = s.Boxes[side];
            float sT = s.Boxes[t].Scale, sC = cb.Scale;
            int left = s.BoardX - SkillScriptSpec.Bolt.LeftGap, right = s.BoardX + s.BoardWidth + SkillScriptSpec.Bolt.RightGap;
            int far = side == 0 ? left + s.BoardWidth + SkillScriptSpec.Bolt.FarRight : s.BoardX - SkillScriptSpec.Bolt.FarLeft;
            int start = side == 0 ? left : right;
            int y0 = s.E(side, cb.Cy + SkillScriptSpec.Bolt.Rise);
            int x0 = side == 0 ? start - rand(SkillScriptSpec.Bolt.Spread) : start + rand(SkillScriptSpec.Bolt.Spread);
            Add(p, 2006, SkillFx.Bolt, x0, y0, SkillStage.Toward(tx, x0, sT), y0, SkillScriptSpec.Bolt.Delay, sT, x0, y0);
            int shift = side == 0 ? -SkillScriptSpec.Bolt.RowShift : SkillScriptSpec.Bolt.RowShift;
            for (int k = 0; k < rows.Count; k++)
            {
                int x = start + (k % 2 == 1 ? shift : 0), y = s.CellY(rows[k] / n);
                Add(p, 2006, SkillFx.Bolt, x, y, SkillStage.Toward(far, x, s.Zoom), y, SkillScriptSpec.Bolt.Delay, s.Zoom, x, y);
            }
            for (int k = 0; k < SkillScriptSpec.Bolt.Tail; k++)
            {
                int y = s.E(side, cb.Cy + SkillScriptSpec.Bolt.Rise + SkillScriptSpec.Bolt.TailStart + SkillScriptSpec.Bolt.TailStep * k);
                int x = side == 0 ? start - rand(SkillScriptSpec.Bolt.Spread) : start + rand(SkillScriptSpec.Bolt.Spread);
                Add(p, 2006, SkillFx.Bolt, x, y, SkillStage.Toward(far, x, sC), y, SkillScriptSpec.Bolt.Delay, sC, x, y);
            }
        }

        static SkillSpawn Add(SkillPlan p, int sheet, SkillFx fx, int x1, int y1, int x2, int y2, int delay, float scale, int px, int py)
        {
            var s = new SkillSpawn { Sheet = sheet, Fx = fx, X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Delay = delay, Scale = scale, PivotX = px, PivotY = py };
            p.Spawns.Add(s);
            return s;
        }
    }
}
