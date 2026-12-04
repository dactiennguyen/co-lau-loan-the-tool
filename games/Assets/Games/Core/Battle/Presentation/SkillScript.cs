using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Skills;

namespace Games.Core.Battle.Presentation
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

        /// <summary>X scaled by the fighter's scale around its box centre (<c>d(side, x)</c> in <c>a74</c>, docs/app/battle-skills.md).</summary>
        public int ScaledX(int side, int v)
        {
            SkillBox b = Boxes[side];
            float cx = b.X + b.W * 0.5f;
            return Round(cx + (v - cx) * b.Scale);
        }

        /// <summary>Y scaled by the fighter's scale around its feet (<c>e(side, y)</c> in <c>a74</c>, docs/app/battle-skills.md).</summary>
        public int ScaledY(int side, int v)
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
        public static SkillPlan Plan(int code, int side, SkillStage stage, IReadOnlyList<int> targets, IReadOnlyList<int> cells, Func<int, int> rand, int arg = MoveResult.NoArg)
        {
            var plan = new SkillPlan();
            IReadOnlyList<int> aimed = targets, broken = cells;
            int t = 1 - side, n = BattleBoardSpec.Grid, half = stage.Half;
            SkillBox tb = stage.Boxes[t], cb = stage.Boxes[side];
            // w24 in a74: horizontal offset of the diagonal flight
            int diagonalX = side == 0 ? SkillScriptSpec.Diagonal : -SkillScriptSpec.Diagonal;
            int tx = stage.ScaledX(t, tb.Cx), ty = stage.ScaledY(t, tb.Cy), tf = stage.ScaledY(t, tb.Foot);
            float sT = tb.Scale, sC = cb.Scale, o = stage.Zoom;
            plan.Wait = FixedWait(code);
            switch (code)
            {
                case 1000:
                case 2003:
                case 4000:
                case 4008:
                {
                    int sheet = code == SkillScriptSpec.Meteor ? SkillScriptSpec.MeteorSheet : code;
                    Add(plan, sheet, SkillFx.Projectile, tx - diagonalX, ty - SkillScriptSpec.Diagonal, tx, ty, SkillScriptSpec.FirstDelay, sT, tx, ty);
                    if (code == 2003) break;
                    int spread = code == SkillScriptSpec.Meteor ? SkillScriptSpec.MeteorDelayRandom : SkillScriptSpec.CellDelayRandom, most = Math.Max(SkillScriptSpec.Wait.MeteorFloor, SkillScriptSpec.FirstDelay);
                    foreach (int c in aimed)
                    {
                        int x = stage.CellX(c % n) + half, y = stage.CellY(c / n) + half, delay = rand(spread) + SkillScriptSpec.CellDelayBase;
                        Add(plan, sheet, SkillFx.Projectile, x - diagonalX, y - SkillScriptSpec.Diagonal, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    plan.Wait = most - SkillScriptSpec.Wait.Back;
                    break;
                }
                case 1001:
                    for (int i = 0; i < broken.Count; i++)
                    {
                        int x = stage.CellX(broken[i] % n), y = stage.CellY(broken[i] / n);
                        Add(plan, code, SkillFx.Ring, x, y, x, y, SkillScriptSpec.RingDelayBase + SkillScriptSpec.RingDelayStep * i, o, x, y);
                    }
                    plan.Wait = SkillScriptSpec.RingDelayBase + SkillScriptSpec.RingDelayStep * (broken.Count - 1) - SkillScriptSpec.Wait.Back;
                    break;
                case 1004:
                    Add(plan, code, SkillFx.Lion, tx, tf, tx, tf, 0, sT, tx, tf);
                    break;
                case 4003:
                    Add(plan, code, SkillFx.Still, tx, tf, tx, tf, SkillScriptSpec.FirstDelay, sT, tx, tf);
                    plan.Hits.Add(new SkillHit(SkillHitKind.Recoil, t, 0, 0));
                    break;
                case 1005:
                case 4005:
                {
                    int x1 = SkillStage.Toward(stage.ScaledX(side, cb.Cx), tx, sT), y1 = SkillStage.Toward(stage.ScaledY(side, cb.Cy), ty, sT);
                    Add(plan, code, SkillFx.Palm, x1, y1, tx, ty, SkillScriptSpec.PalmWait, sT, tx, ty);
                    break;
                }
                case 1006:
                {
                    int most = Math.Max(SkillScriptSpec.Wait.ColumnFloor, SkillScriptSpec.FirstDelay);
                    Add(plan, code, SkillFx.Projectile, tx - diagonalX, tf - SkillScriptSpec.Diagonal, tx, tf, SkillScriptSpec.FirstDelay, sT, tx, tf);
                    foreach (int c in aimed)
                    {
                        int x = stage.CellX(c % n + 1), y = stage.CellY(c / n + 1), delay = rand(SkillScriptSpec.ColumnDelayRandom) + SkillScriptSpec.ColumnDelayBase;
                        Add(plan, code, SkillFx.Projectile, x - diagonalX, y - SkillScriptSpec.Diagonal, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    plan.Wait = most - SkillScriptSpec.Wait.Back;
                    break;
                }
                case 1007:
                {
                    int most = Math.Max(SkillScriptSpec.Wait.ColumnFloor, SkillScriptSpec.FirstDelay);
                    Add(plan, code, SkillFx.Drop, tx, tf, tx, tf, SkillScriptSpec.FirstDelay, sT, tx, tf);
                    foreach (int c in aimed)
                    {
                        int x = stage.CellX(c % n + 1) + half, y = stage.CellY(c / n + 3) + half, delay = rand(SkillScriptSpec.ColumnDelayRandom) + SkillScriptSpec.LavaDelayBase;
                        Add(plan, code, SkillFx.Drop, x, y, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    plan.Wait = most - SkillScriptSpec.Wait.Back;
                    break;
                }
                case 4007:
                {
                    int most = SkillScriptSpec.LateHitFloor;
                    foreach (int c in aimed)
                    {
                        int x = stage.CellX(c % n + 1), y = stage.CellY(c / n + 2) + half, delay = rand(SkillScriptSpec.SnowDelayRandom) + SkillScriptSpec.SnowDelayBase;
                        Add(plan, code, SkillFx.Drop, x, y, x, SkillStage.Toward(0, y, o), delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    LateHit(plan, t, most);
                    plan.Wait = most - SkillScriptSpec.Wait.Back;
                    break;
                }
                case 4006:
                {
                    int most = SkillScriptSpec.Wait.ColumnFloor;
                    Add(plan, code, SkillFx.Projectile, tx, ty - SkillScriptSpec.Diagonal, tx, ty, 0, sT, tx, ty);
                    foreach (int c in aimed)
                    {
                        int x = stage.CellX(c % n + 1), y = stage.CellY(c / n + 1), delay = rand(SkillScriptSpec.SnowDelayRandom) + SkillScriptSpec.SnowDelayBase;
                        Add(plan, code, SkillFx.Projectile, x, y - SkillScriptSpec.Diagonal, x, y, delay, o, x, y);
                        most = Math.Max(most, delay);
                    }
                    plan.Wait = most - SkillScriptSpec.Wait.Back;
                    break;
                }
                case 1008:
                    if (aimed.Count > 0)
                    {
                        int x = stage.CellX(aimed[0] % n + 1) + half, y = stage.CellY(SkillScriptSpec.PhoenixRow) + half;
                        Add(plan, code, SkillFx.Phoenix, x, y, x, SkillStage.Toward(0, y, o), SkillScriptSpec.FirstDelay, o, x, y);
                    }
                    break;
                case 4001:
                {
                    int x = stage.ScaledX(side, cb.Cx), y = stage.ScaledY(side, cb.Foot - SkillScriptSpec.HealRaise);
                    Add(plan, code, SkillFx.Still, x, y, x, y, SkillScriptSpec.FirstDelay, sC, x, y);
                    plan.Hits.Add(new SkillHit(SkillHitKind.Bars, side, 0, SkillScriptSpec.HealBars));
                    break;
                }
                case 2000:
                    plan.Wait = Chain(plan, stage, t, tx, ty, broken) - SkillScriptSpec.Wait.Back;
                    break;
                case 2004:
                {
                    int ex = side == 0 ? cb.X + cb.W : cb.X;
                    int x2 = stage.ScaledX(t, side == 0 ? tb.Cx + SkillScriptSpec.ShockReach : tb.Cx - SkillScriptSpec.ShockReach), y2 = stage.ScaledY(t, tb.Cy + SkillScriptSpec.ShockDrop);
                    int x1 = SkillStage.Toward(stage.ScaledX(side, ex), x2, sT), y1 = SkillStage.Toward(stage.ScaledY(side, cb.Cy + SkillScriptSpec.ShockDrop), y2, sT);
                    Add(plan, code, SkillFx.Shock, x1, y1, x2, y2, SkillScriptSpec.FirstDelay, sT, x2, y2);
                    if (arg + 1 > 0) plan.Icons.Add(new SkillIcon(t, SkillScriptSpec.Icons.Debuff, false));
                    break;
                }
                case 4002:
                {
                    int y = stage.ScaledY(side, cb.Cy + SkillScriptSpec.PoisonDrop);
                    Add(plan, code, SkillFx.Poison, SkillStage.Toward(stage.ScaledX(side, cb.Cx), tx, sT), y, tx, y, SkillScriptSpec.FirstDelay, sT, tx, y);
                    plan.Icons.Add(new SkillIcon(t, SkillScriptSpec.Icons.Debuff, false));
                    break;
                }
                case 2006:
                    Bolts(plan, stage, side, tx, aimed, rand);
                    break;
                case 2007:
                {
                    int most = SkillScriptSpec.LateHitFloor;
                    for (int i = 0; i < aimed.Count; i++)
                    {
                        int x = stage.CellX(aimed[i] % n + 1), y = stage.CellY(aimed[i] / n + 1) - half;
                        int wait = SkillScriptSpec.PillarDelayBase + rand(SkillScriptSpec.PillarDelayRandom);
                        Add(plan, code, SkillFx.Pillar, x, y, x, SkillStage.Toward(0, y, o), wait + SkillScriptSpec.PillarDelayStep * i, o, x, y);
                        most = Math.Max(most, wait);
                    }
                    int by = stage.ScaledY(t, tb.Foot - SkillScriptSpec.PillarBodyRaise);
                    Add(plan, code, SkillFx.Pillar, tx, by, tx, SkillStage.Toward(0, by, sT), most - SkillScriptSpec.PillarBodyLead, sT, tx, by);
                    LateHit(plan, t, most);
                    plan.Wait = most - SkillScriptSpec.Wait.Back;
                    break;
                }
                case 2008:
                {
                    SkillSpawn orb = Add(plan, code, SkillFx.Orbs, 0, 0, tx, ty, SkillScriptSpec.OrbDelay, sT, tx, ty);
                    orb.Xs = new int[broken.Count];
                    orb.Ys = new int[broken.Count];
                    for (int i = 0; i < broken.Count; i++)
                    {
                        orb.Xs[i] = SkillStage.Toward(stage.CellX(broken[i] % n), tx, sT);
                        orb.Ys[i] = SkillStage.Toward(stage.CellY(broken[i] / n), ty, sT);
                    }
                    break;
                }
                default:
                {
                    int icon = Array.IndexOf(SkillScriptSpec.Icons.Codes, code);
                    if (icon >= 0) plan.Icons.Add(new SkillIcon(side, SkillScriptSpec.Icons.Types[icon], true));
                    else if (Array.IndexOf(SkillScriptSpec.Sword.Codes, code) >= 0)
                    {
                        plan.Sword = new SkillSword { Side = side, Burst = cb.Element / 2, X = tb.Cx, Y = tb.Cy, SlashX = cb.Cx, SlashY = cb.Foot };
                        plan.Hits.Add(new SkillHit(SkillHitKind.Struck, t, SkillScriptSpec.Sword.HitCount, SkillScriptSpec.Sword.HitTicks, SkillScriptSpec.Sword.HitDelay, true));
                    }
                    break;
                }
            }
            foreach (int[] row in SkillScriptSpec.Struck)
                if (row[0] == code) plan.Hits.Add(new SkillHit(SkillHitKind.Struck, t, row[1], row[2]));
            return plan;
        }

        static int FixedWait(int code)
        {
            foreach (int[] row in SkillScriptSpec.Wait.Fixed)
                if (row[0] == code) return row[1];
            return SkillScriptSpec.Wait.Unknown;
        }

        // docs/app/battle-skills.md#chờ-sau-kỹ-năng-sqnca46
        /// <param name="skillWait">Wait returned by the skill script (<c>a74</c>).</param>
        public static int CastWait(int code, int skillWait) =>
            StepPacer.Ticks(Math.Max(skillWait, code == SkillScriptSpec.Wait.Phoenix ? SkillScriptSpec.Wait.PhoenixFloor : 0) + SkillScriptSpec.Wait.Add);

        static void LateHit(SkillPlan p, int t, int most) => p.Hits.Add(new SkillHit(SkillHitKind.Struck, t, most, most - SkillScriptSpec.LateHitBars));

        public static string CastSound(int code) => (code / BattleSkillSpec.Stride) switch
        {
            1 => SkillScriptSpec.CastSounds[0],
            2 => SkillScriptSpec.CastSounds[1],
            4 => SkillScriptSpec.CastSounds[2],
            _ => null,
        };

        public static string SkillSound(int code)
        {
            int i = Array.IndexOf(SkillScriptSpec.Sword.Codes, code);
            if (i >= 0) return SkillScriptSpec.Sword.Sounds[i];
            return Array.IndexOf(SkillScriptSpec.SkillSounds.Codes, code) >= 0 ? SkillScriptSpec.SkillSounds.Prefix + code : null;
        }

        static int Chain(SkillPlan plan, SkillStage stage, int t, int tx, int ty, IReadOnlyList<int> points)
        {
            int n = BattleBoardSpec.Grid, count = points.Count + 1;
            var xs = new int[count];
            var ys = new int[count];
            for (int i = 0; i < points.Count; i++)
            {
                xs[i] = SkillStage.Toward(stage.CellX(points[i] % n), tx, stage.Zoom);
                ys[i] = SkillStage.Toward(stage.CellY(points[i] / n), ty, stage.Zoom);
            }
            xs[count - 1] = tx;
            ys[count - 1] = ty;
            int life = SkillScriptSpec.ChainLifeBase + SkillScriptSpec.ChainStep * count;
            plan.Hits.Add(new SkillHit(SkillHitKind.Struck, t, life, SkillScriptSpec.ChainHitBase + SkillScriptSpec.ChainStep * count));
            SkillSpawn chain = Add(plan, 2000, SkillFx.Chain, tx, ty, tx, ty, life, stage.Zoom, tx, ty);
            chain.Xs = xs;
            chain.Ys = ys;
            return life;
        }

        static void Bolts(SkillPlan plan, SkillStage stage, int side, int tx, IReadOnlyList<int> rows, Func<int, int> rand)
        {
            int t = 1 - side, n = BattleBoardSpec.Grid;
            SkillBox cb = stage.Boxes[side];
            float sT = stage.Boxes[t].Scale, sC = cb.Scale;
            int left = stage.BoardX - SkillScriptSpec.Bolt.LeftGap, right = stage.BoardX + stage.BoardWidth + SkillScriptSpec.Bolt.RightGap;
            int far = side == 0 ? left + stage.BoardWidth + SkillScriptSpec.Bolt.FarRight : stage.BoardX - SkillScriptSpec.Bolt.FarLeft;
            int start = side == 0 ? left : right;
            int y0 = stage.ScaledY(side, cb.Cy + SkillScriptSpec.Bolt.Rise);
            int x0 = side == 0 ? start - rand(SkillScriptSpec.Bolt.Spread) : start + rand(SkillScriptSpec.Bolt.Spread);
            Add(plan, 2006, SkillFx.Bolt, x0, y0, SkillStage.Toward(tx, x0, sT), y0, SkillScriptSpec.Bolt.Delay, sT, x0, y0);
            int shift = side == 0 ? -SkillScriptSpec.Bolt.RowShift : SkillScriptSpec.Bolt.RowShift;
            for (int k = 0; k < rows.Count; k++)
            {
                int x = start + (k % 2 == 1 ? shift : 0), y = stage.CellY(rows[k] / n);
                Add(plan, 2006, SkillFx.Bolt, x, y, SkillStage.Toward(far, x, stage.Zoom), y, SkillScriptSpec.Bolt.Delay, stage.Zoom, x, y);
            }
            for (int k = 0; k < SkillScriptSpec.Bolt.Tail; k++)
            {
                int y = stage.ScaledY(side, cb.Cy + SkillScriptSpec.Bolt.Rise + SkillScriptSpec.Bolt.TailStart + SkillScriptSpec.Bolt.TailStep * k);
                int x = side == 0 ? start - rand(SkillScriptSpec.Bolt.Spread) : start + rand(SkillScriptSpec.Bolt.Spread);
                Add(plan, 2006, SkillFx.Bolt, x, y, SkillStage.Toward(far, x, sC), y, SkillScriptSpec.Bolt.Delay, sC, x, y);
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
