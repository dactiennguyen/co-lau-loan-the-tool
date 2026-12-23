using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>Một chỗ có sét trên viền người: vị trí (phần vòng viền, 0 = đỉnh), cỡ, mảnh (đoạn viền kiếm), pha, lật,
    /// nhịp (chu kỳ, số khung sáng; đơn vị khung sét).</summary>
    public readonly struct BoltSlot
    {
        public readonly float Spot, Scale;
        public readonly int Window, Phase, Period, Lit;
        public readonly bool Flip;

        public BoltSlot(float spot, float scale, int window, int phase, bool flip, int period, int lit)
        {
            Spot = spot;
            Scale = scale;
            Window = window;
            Phase = phase;
            Flip = flip;
            Period = period;
            Lit = lit;
        }
    }

    /// <summary>Một mảnh sét đã đặt: giữa dây cung (X, Y), hướng dây cung (AlongX, AlongY), mép trong cách dây cung
    /// <see cref="Lift"/> về phía ngoài; cột/hàng của tấm mảnh nhân <see cref="Scale"/>.</summary>
    public struct BoltPiece
    {
        public int Window, Frame;
        public float X, Y, AlongX, AlongY, Lift, Scale;
        public bool Flip;
    }

    /// <summary>
    /// Sét quanh người +19/+20: các tia thật của sét Lôi trên kiếm, cắt sẵn thành mảnh thẳng (design/gear-art/plus20/bolts.py),
    /// đặt sát viền người theo từng dáng (có cánh thì viền người + cánh), không uốn cong. Mỗi chỗ sáng vài khung rồi tắt,
    /// lần sau nhích chỗ và lật mảnh. docs/app/character-sprites.md#vũ-khí-17-20
    /// </summary>
    public static class BodyBolts
    {
        static readonly IReadOnlyList<BoltSlot> Sparks = Ring(WeaponBlazeSpec.BoltSlotsSparks);
        static readonly IReadOnlyList<BoltSlot> Storm = Ring(WeaponBlazeSpec.BoltSlotsStorm);
        static readonly IReadOnlyList<BoltSlot> SparksWinged = Ring(WeaponBlazeSpec.BoltSlotsSparksWinged);
        static readonly IReadOnlyList<BoltSlot> StormWinged = Ring(WeaponBlazeSpec.BoltSlotsStormWinged);
        static readonly IReadOnlyList<BoltSlot> None = new BoltSlot[0];

        public static IReadOnlyList<BoltSlot> Slots(BlazeStage stage, bool winged)
        {
            if (stage == BlazeStage.Sparks) return winged ? SparksWinged : Sparks;
            if (stage >= BlazeStage.Storm) return winged ? StormWinged : Storm;
            return None;
        }

        /// <summary>Chia đều <paramref name="count"/> chỗ quanh viền; cỡ lần lượt to, vừa, nhỏ.</summary>
        public static IReadOnlyList<BoltSlot> Ring(int count)
        {
            var slots = new BoltSlot[count];
            float big = WeaponBlazeSpec.BoltBig, small = WeaponBlazeSpec.BoltSmall;
            IReadOnlyList<int> periods = WeaponBlazeSpec.BoltPeriods, lit = WeaponBlazeSpec.BoltLit;
            for (int i = 0; i < count; i++)
            {
                float scale = i % 3 == 0 ? big : i % 3 == 2 ? small : (big + small) / 2;
                float spot = i / (float)count + WeaponBlazeSpec.BoltSpotSpread * (i * 7 % 3 - 1);
                spot -= (float)System.Math.Floor(spot);
                slots[i] = new BoltSlot(spot, scale, i * 3 % WeaponBlazeSpec.BoltWindows, i * 5 % WeaponBlazeSpec.BoltFrames,
                    i % 2 == 1, periods[i % periods.Count], lit[i % lit.Count]);
            }
            return slots;
        }

        /// <summary>Các mảnh sáng ở <paramref name="tick"/> (tick 40 ms); mỗi khung sét dài <see cref="WeaponBlazeSpec.BoltFrameTicks"/> tick.</summary>
        public static void Place(BoltContour? outline, IReadOnlyList<BoltSlot> slots, long tick, List<BoltPiece> into)
        {
            into.Clear();
            if (outline == null || outline.Count < 8) return;
            float[] x = outline.X, y = outline.Y;
            int n = outline.Count;
            long frame = System.Math.Max(0, tick) / WeaponBlazeSpec.BoltFrameTicks;
            for (int a = 0; a < slots.Count; a++)
            {
                BoltSlot s = slots[a];
                long cycle = frame + s.Phase * 3;
                if (cycle % s.Period >= s.Lit) continue;
                long round = cycle / s.Period;
                float spot = s.Spot + WeaponBlazeSpec.BoltDrift * ((round * 7 + a * 3) % 5 - 2);
                int from = ((int)(spot * n) % n + n) % n, span = (int)(WeaponBlazeSpec.BoltSpan * s.Scale);
                if (span < 2 || span >= n) continue;
                int to = (from + span) % n;
                float ux = x[to] - x[from], uy = y[to] - y[from], len = (float)System.Math.Sqrt(ux * ux + uy * uy);
                if (len < 1e-3f) continue;
                ux /= len;
                uy /= len;
                float ox = uy, oy = -ux, lift = float.MinValue;
                for (int k = 0; k < span; k++)
                {
                    int i = (from + k) % n;
                    float d = (x[i] - x[from]) * ox + (y[i] - y[from]) * oy;
                    if (d > lift) lift = d;
                }
                into.Add(new BoltPiece
                {
                    Window = s.Window,
                    Frame = (int)((frame + s.Phase * 2) % WeaponBlazeSpec.BoltFrames),
                    X = (x[from] + x[to]) / 2,
                    Y = (y[from] + y[to]) / 2,
                    AlongX = ux,
                    AlongY = uy,
                    Lift = lift * WeaponBlazeSpec.BoltLift,
                    Scale = s.Scale,
                    Flip = s.Flip ^ (round % 2 == 1),
                });
            }
        }
    }
}
