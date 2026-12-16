using System;
using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>Một đoạn tia sét: đường gãy với bề rộng và độ sáng từng điểm.</summary>
    public sealed class BoltRun
    {
        public readonly float[] X = new float[WeaponBolts.MaxPoints], Y = new float[WeaponBolts.MaxPoints],
            Width = new float[WeaponBolts.MaxPoints], Light = new float[WeaponBolts.MaxPoints];
        public int Count;
        /// <summary>Vẽ sau lưng nhân vật.</summary>
        public bool Behind;
    }

    /// <summary>Tia sét nổ quanh người ở +19, +20: một phần chạy dọc viền người, một phần toé ra ngoài.</summary>
    public sealed class WeaponBolts
    {
        public const int MaxPoints = 33;

        readonly struct Burst
        {
            public readonly float At, Life, Angle, Size;
            public readonly int Id;
            public Burst(float at, float life, float angle, float size, int id) => (At, Life, Angle, Size, Id) = (at, life, angle, size, id);
        }

        static readonly Burst[] StormIdle = Idle(WeaponBlazeSpec.StormSparks, beats: true), StormSlash = Slash(int.MaxValue),
            FewIdle = Idle(WeaponBlazeSpec.FewSparks, beats: false), FewSlash = Slash(WeaponBlazeSpec.FewSlashBolts);

        readonly List<BoltRun> _pool = new List<BoltRun>();

        public int Count { get; private set; }
        public BoltRun this[int i] => _pool[i];
        /// <summary>Độ sáng tia hắt lên người, 0…1.</summary>
        public float Flash { get; private set; }

        static Burst[] Idle(int sparks, bool beats)
        {
            var r = new BlazeRandom(WeaponBlazeSpec.BoltSeed);
            var list = new List<Burst>();
            if (beats)
                for (int b = 0; b < WeaponBlazeSpec.IdleBeats.Count; b++)
                    Beat(list, ref r, b, WeaponBlazeSpec.IdleBeats[b], WeaponBlazeSpec.IdleBeatBolts[b], WeaponBlazeSpec.IdleBeatSize[b]);
            for (int j = 0; j < sparks; j++)
                list.Add(new Burst((j + r.Next()) / sparks * WeaponBlazeSpec.LoopSeconds, r.Range(0.1f, 0.17f), j * 2.399f + r.Range(-0.3f, 0.3f),
                    r.Range(0.42f, 0.62f), list.Count));
            return list.ToArray();
        }

        static Burst[] Slash(int most)
        {
            var r = new BlazeRandom(WeaponBlazeSpec.BoltSeed + 1);
            var list = new List<Burst>();
            for (int b = 0; b < WeaponBlazeSpec.SlashBeats.Count && list.Count < most; b++)
                Beat(list, ref r, b, WeaponBlazeSpec.SlashBeats[b], Math.Min(most, WeaponBlazeSpec.SlashBeatBolts[b]), WeaponBlazeSpec.SlashBeatSize[b]);
            return list.ToArray();
        }

        static void Beat(List<Burst> list, ref BlazeRandom r, int beat, float at, int bolts, float size)
        {
            for (int j = 0; j < bolts; j++)
                list.Add(new Burst(at + r.Range(0, 0.06f), r.Range(0.16f, 0.24f), beat * 2.4f + j * 2 * (float)Math.PI / bolts + r.Range(-0.4f, 0.4f),
                    size * r.Range(0.8f, 1.12f), list.Count));
        }

        /// <summary>Dựng các tia đang sáng. <paramref name="ago"/>: giây từ lúc giơ tay chém, âm là không chém.</summary>
        public void Build(BlazeStage stage, float time, float ago, float centerX, float centerY, bool winged)
        {
            Count = 0;
            Flash = 0;
            if (stage < BlazeStage.Sparks) return;
            bool storm = stage == BlazeStage.Storm;
            foreach (Burst b in storm ? StormIdle : FewIdle)
            {
                float u = (time - b.At + WeaponBlazeSpec.LoopSeconds) % WeaponBlazeSpec.LoopSeconds / b.Life;
                if (u < 1) Strike(b, u, centerX, centerY, winged, 0);
            }
            if (ago < 0) return;
            foreach (Burst b in storm ? StormSlash : FewSlash)
            {
                float u = (ago - b.At) / b.Life;
                if (u >= 0 && u < 1) Strike(b, u, centerX, centerY, winged, 5000);
            }
        }

        /// <summary>Viền người theo góc (radian, 0 là bên phải, tăng theo chiều xuống).</summary>
        public static float Ring(float angle, bool winged)
        {
            IReadOnlyList<float> ring = WeaponBlazeSpec.BodyRing;
            float turn = angle / (2 * (float)Math.PI);
            float at = (turn - (float)Math.Floor(turn)) * ring.Count;
            int i = (int)at % ring.Count;
            float r = ring[i] + (ring[(i + 1) % ring.Count] - ring[i]) * (at - (int)at);
            return winged ? r * (1 + (WeaponBlazeSpec.WingRing - 1) * Math.Max(0f, -(float)Math.Sin(angle))) : r;
        }

        void Strike(Burst b, float u, float cx, float cy, bool winged, int salt)
        {
            var own = new BlazeRandom(b.Id + salt);
            var shape = new BlazeRandom((b.Id + salt) * 5 + 100000 + (int)(u * WeaponBlazeSpec.BoltShapes));
            float light = Curve(u, 0.15f, 1, 0.34f, 0.62f, 0.5f, 1, 0.75f, 0.7f, 0.05f);
            float fat = u < 0.12f ? 0.85f + u / 0.12f * 0.3f : u < 0.5f ? 1.15f - (u - 0.12f) / 0.38f * 0.2f : 0.95f - (u - 0.5f) / 0.5f * 0.55f;
            float size = b.Size * WeaponBlazeSpec.BoltScale;
            bool main = b.Size > WeaponBlazeSpec.MainBolt, behind = b.Id % 4 == 0;
            float length, grow = Math.Min(1.25f, (float)Math.Pow(size, 0.6));
            int from = Count;
            BoltRun run = Take(behind);
            if (own.Next() < WeaponBlazeSpec.AlongShare)
            {
                float ring = Ring(b.Angle, winged);
                length = own.Range(48, 76) * size;
                float gap = own.Range(4, 22), sweep = length / (ring + gap + 8) * own.Sign(), peak = gap + length * own.Range(0.1f, 0.24f);
                (float x, float y) start = At(cx, cy, b.Angle, gap, winged), middle = At(cx, cy, b.Angle + sweep * 0.5f, peak, winged),
                    end = At(cx, cy, b.Angle + sweep, gap + own.Range(-3, 10), winged);
                Crack(run, ref shape, start, middle, 0.2f, main ? 4 : 3);
                Crack(run, ref shape, middle, end, 0.2f, main ? 4 : 3);
                for (int i = 0; i < run.Count; i++)
                {
                    float v = i / (run.Count - 1f);
                    run.Width[i] = 0.55f + 2.5f * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1f, v * 0.9f + 0.07f)), 0.8);
                }
            }
            else
            {
                length = own.Range(40, 68) * size;
                float aim = b.Angle + own.Range(-0.55f, 0.55f);
                (float x, float y) start = At(cx, cy, b.Angle, own.Range(0, 14), winged);
                Crack(run, ref shape, start, (start.x + length * (float)Math.Cos(aim), start.y + length * (float)Math.Sin(aim)), 0.21f, main ? 5 : 3);
                for (int i = 0; i < run.Count; i++)
                {
                    float v = i / (run.Count - 1f);
                    run.Width[i] = 0.45f + 3.1f * (float)Math.Pow(1 - v, 0.8) * WeaponBlaze.Smooth(-0.04f, 0.16f, v);
                }
            }
            for (int i = 0; i < run.Count; i++)
            {
                run.Width[i] *= fat * grow;
                run.Light[i] = Math.Max(0f, Math.Min(1f, (1.04f - 0.35f * i / (run.Count - 1f)) * light));
            }
            int kids = b.Size > 1 ? 3 : main ? 2 : b.Id % 2;
            for (int k = 0; k < kids; k++) Branch(_pool[from], ref shape, length, light, behind);
            if (main) Flash = Math.Max(Flash, Math.Min(1f, b.Size) * Curve(u, 0.1f, 0.9f, 0.34f, 0.45f, 0.5f, 0.7f, 0.75f, 0.35f, 0));
        }

        void Branch(BoltRun trunk, ref BlazeRandom r, float length, float light, bool behind)
        {
            int at = trunk.Count / 6 + (int)(r.Next() * (trunk.Count * 3 / 4 - trunk.Count / 6)), ahead = Math.Min(trunk.Count - 1, at + 4);
            double turn = Math.Atan2(trunk.Y[ahead] - trunk.Y[at], trunk.X[ahead] - trunk.X[at]) + r.Sign() * r.Range(0.5f, 1.05f);
            float reach = length * r.Range(0.22f, 0.42f);
            BoltRun kid = Take(behind);
            Crack(kid, ref r, (trunk.X[at], trunk.Y[at]), (trunk.X[at] + reach * (float)Math.Cos(turn), trunk.Y[at] + reach * (float)Math.Sin(turn)), 0.22f, 3);
            for (int i = 0; i < kid.Count; i++)
            {
                kid.Width[i] = 0.4f + trunk.Width[at] * 0.55f * (float)Math.Pow(1 - i / (kid.Count - 1f), 0.8);
                kid.Light[i] = light * 0.95f;
            }
        }

        BoltRun Take(bool behind)
        {
            if (Count == _pool.Count) _pool.Add(new BoltRun());
            BoltRun run = _pool[Count++];
            run.Count = 0;
            run.Behind = behind;
            return run;
        }

        static (float x, float y) At(float cx, float cy, float angle, float gap, bool winged)
        {
            float r = Ring(angle, winged) + gap;
            return (cx + r * (float)Math.Cos(angle), cy + r * (float)Math.Sin(angle));
        }

        /// <summary>Nối thêm đường gãy từ <paramref name="a"/> tới <paramref name="b"/>: chia đôi nhiều lần, lệch điểm giữa.</summary>
        static void Crack(BoltRun run, ref BlazeRandom r, (float x, float y) a, (float x, float y) b, float rough, int depth)
        {
            int first = run.Count > 0 ? run.Count - 1 : 0, n = 1 << depth, last = first + n;
            (run.X[first], run.Y[first], run.X[last], run.Y[last]) = (a.x, a.y, b.x, b.y);
            for (int step = n; step > 1; step /= 2)
                for (int i = first; i < last; i += step)
                {
                    int j = i + step, m = i + step / 2;
                    float off = r.Range(-rough, rough), dx = run.X[j] - run.X[i], dy = run.Y[j] - run.Y[i];
                    run.X[m] = (run.X[i] + run.X[j]) / 2 - dy * off;
                    run.Y[m] = (run.Y[i] + run.Y[j]) / 2 + dx * off;
                }
            run.Count = last + 1;
        }

        /// <summary>Đường gấp khúc từ (0, 1) qua bốn điểm tới (1, <paramref name="end"/>).</summary>
        static float Curve(float u, float x1, float y1, float x2, float y2, float x3, float y3, float x4, float y4, float end)
        {
            if (u < x1) return 1 + (y1 - 1) * u / x1;
            if (u < x2) return y1 + (y2 - y1) * (u - x1) / (x2 - x1);
            if (u < x3) return y2 + (y3 - y2) * (u - x2) / (x3 - x2);
            if (u < x4) return y3 + (y4 - y3) * (u - x3) / (x4 - x3);
            return y4 + (end - y4) * (u - x4) / (1 - x4);
        }
    }
}
