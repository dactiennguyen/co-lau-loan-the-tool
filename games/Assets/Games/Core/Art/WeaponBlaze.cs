using System;
using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>Bậc hiệu ứng vũ khí trên +16; bậc sau có hết của bậc trước.</summary>
    public enum BlazeStage
    {
        None = 0,
        /// <summary>+17: lửa cao, quầng và viền sáng quanh vũ khí.</summary>
        Flames = 1,
        /// <summary>+18: vệt sáng chạy dọc vũ khí, vầng lửa khi chém.</summary>
        Crescent = 2,
        /// <summary>+19: vài tia sét quanh người.</summary>
        Sparks = 3,
        /// <summary>+20: nhiều tia sét nổ theo nhịp, bùng khi chém.</summary>
        Storm = 4,
    }

    /// <summary>Một lưỡi lửa lúc đang vẽ; hàng <c>k</c> chạy từ 0 (chân) tới 1 (ngọn), âm là phần bo tròn dưới chân.</summary>
    public struct BlazeTongue
    {
        public float X, Y, Height, Wide, Half, Curl, Phase, Life, Grow, Fade;

        public float Middle(float k)
        {
            float up = Math.Max(0f, k);
            return X + Curl * Wide * 1.25f * Grow * (float)Math.Sin(Math.PI * 1.25 * up) * (float)Math.Pow(up, 0.6)
                + Wide * 0.38f * (float)Math.Sin(2 * Math.PI * (up * 0.55 - Life * 1.4 + Phase)) * up;
        }

        public float HalfWidth(float k) => k >= 0
            ? Half * (float)Math.Pow(Math.Max(0f, 1 - k), 0.85) * (0.8f + 0.75f * k)
            : Half * 0.8f * (float)Math.Sqrt(Math.Max(0f, 1 - k * k));

        /// <summary>Độ nóng ở giữa lưỡi (0…1): quyết định phần vàng, trắng rộng bao nhiêu.</summary>
        public float Heat(float k) => Math.Min(1f, HalfWidth(k) / (Wide * 0.55f)) * (1 - 0.42f * Math.Max(0f, k)) * (1 - 0.45f * Fade);

        public float Row(float k) => k >= 0 ? Y - Height * k : Y - Half * 0.85f * k;
    }

    /// <summary>Chân lửa của từng khung vũ khí (<c>vfx/plus20/flames.json</c>, sinh bằng design/gear-art/plus20/bake.py).</summary>
    public sealed class BlazeWeapon
    {
        public int Id;
        /// <summary>Tầm vung so với kiếm chuẩn: cỡ vầng chém.</summary>
        public float Reach = 1;
        public readonly List<float[]?> Subs = new List<float[]?>();

        public static Dictionary<int, BlazeWeapon> Parse(string json)
        {
            var all = new Dictionary<int, BlazeWeapon>();
            if (!(Json.Parse(json) is Dictionary<string, object> root) || !root.TryGetValue("weapons", out object list) || !(list is List<object> weapons))
                throw new FormatException("flames: missing weapons");
            foreach (object o in weapons)
            {
                if (!(o is Dictionary<string, object> d)) continue;
                var w = new BlazeWeapon { Id = Json.Int(d, "id"), Reach = Json.Float(d, "reach") };
                if (d.TryGetValue("subs", out object subs) && subs is List<object> rows)
                    foreach (object row in rows)
                        w.Subs.Add(row is List<object> r && r.Count == WeaponBlazeSpec.RootSamples + 2 ? r.ConvertAll(Json.ToFloat).ToArray() : null);
                all[w.Id] = w;
            }
            return all;
        }
    }

    /// <summary>Phép tính hiệu ứng vũ khí +17…+20: lửa, vầng chém, vệt sáng. Sét quanh người ở <see cref="BodyBolts"/>.</summary>
    public static class WeaponBlaze
    {
        readonly struct Seed
        {
            public readonly float Side, Curl, Tall, Wide, Phase;
            public Seed(ref BlazeRandom r) => (Side, Curl, Tall, Wide, Phase) = (r.Next(), r.Next(), r.Next(), r.Next(), r.Next());
        }

        static readonly Seed[] Seeds = MakeSeeds();

        static Seed[] MakeSeeds()
        {
            var r = new BlazeRandom(WeaponBlazeSpec.TongueSeed);
            var seeds = new Seed[WeaponBlazeSpec.MaxTongues];
            for (int i = 0; i < seeds.Length; i++) seeds[i] = new Seed(ref r);
            return seeds;
        }

        public static BlazeStage StageOf(int level) =>
            level < WeaponBlazeSpec.FirstLevel ? BlazeStage.None : (BlazeStage)Math.Min((int)BlazeStage.Storm, level - WeaponBlazeSpec.FirstLevel + 1);

        public static float Smooth(float from, float to, float x)
        {
            float k = Math.Max(0f, Math.Min(1f, (x - from) / (to - from)));
            return k * k * (3 - 2 * k);
        }

        public static float LoopTime(long tick) =>
            (tick % WeaponBlazeSpec.LoopTicks + WeaponBlazeSpec.LoopTicks) % WeaponBlazeSpec.LoopTicks * WeaponBlazeSpec.TickSeconds;

        /// <summary>Cỡ lửa theo chiều dài vũ khí: vũ khí ngắn cháy thấp hơn.</summary>
        public static float SizeOf(float length) => length <= 0 ? 1
            : Math.Max(WeaponBlazeSpec.MinSize, Math.Min(1f, (float)Math.Pow(length / WeaponBlazeSpec.FullLength, WeaponBlazeSpec.LengthPower)));

        /// <summary>Lửa phùng lên khi chém, 1 lúc vừa giơ tay rồi tắt dần; <paramref name="ago"/> âm là chưa chém.</summary>
        public static float Fierce(float ago) => ago < 0 ? 0
            : (float)Math.Exp(-ago * WeaponBlazeSpec.FierceDecay) * (1 - Smooth(WeaponBlazeSpec.FierceFadeFrom, WeaponBlazeSpec.FierceFadeTo, ago));

        public static int TongueCount(float[] root) =>
            (int)Math.Max(WeaponBlazeSpec.MinTongues, Math.Min(WeaponBlazeSpec.MaxTongues, Math.Round((root[1] - root[0]) * WeaponBlazeSpec.TonguesPerSpan)));

        /// <summary>Độ cao chân lửa ở vị trí <paramref name="along"/> (0…1) dọc vũ khí.</summary>
        public static float RootY(float[] root, float along)
        {
            float at = Math.Max(0f, Math.Min(1f, along)) * (WeaponBlazeSpec.RootSamples - 1);
            int i = Math.Min((int)at, WeaponBlazeSpec.RootSamples - 2);
            return root[2 + i] + (root[3 + i] - root[2 + i]) * (at - i);
        }

        /// <summary>Lưỡi lửa thứ <paramref name="i"/> lúc <paramref name="time"/>; false khi lưỡi đang tắt.</summary>
        public static bool Tongue(float[] root, int i, int count, float size, float time, float fierce, out BlazeTongue t)
        {
            Seed s = Seeds[i];
            float far = (i + 0.5f * s.Side) / count, along = 0.02f + 0.94f * far;
            float tall = (WeaponBlazeSpec.TongueHeights[i % WeaponBlazeSpec.TongueHeights.Count] + WeaponBlazeSpec.HeightSpread * s.Tall)
                * size * WeaponBlazeSpec.HeightGain * (1 - Math.Abs(far - 0.45f) * 0.7f) * (1 + 0.35f * fierce);
            float phase = (i * 0.618f + 0.06f * s.Phase) % 1;
            float u = (time / (WeaponBlazeSpec.LoopSeconds / (2 + i % 2)) + phase) % 1;
            float grow = (float)Math.Sin(Math.PI * Math.Min(1f, u / 0.55f) / 2) * (1 - Smooth(0.5f, 1, u) * 0.86f);
            float wide = (WeaponBlazeSpec.WidthBase + WeaponBlazeSpec.WidthSpread * s.Wide) * (0.35f + 0.65f * size);
            t = new BlazeTongue
            {
                X = root[0] + (root[1] - root[0]) * along,
                Y = RootY(root, along) + (s.Curl - 0.5f) * 6 - (float)Math.Pow(Smooth(0.45f, 1, u), 1.5) * tall * 0.62f,
                Height = tall * grow,
                Wide = wide,
                Half = wide * (0.55f + 0.45f * grow) * (1 - 0.25f * Smooth(0.6f, 1, u)),
                Curl = s.Curl > 0.5f ? 1 : -1,
                Phase = phase,
                Life = u,
                Grow = grow,
                Fade = Smooth(0.5f, 1, u),
            };
            return t.Height >= 3;
        }

        /// <summary>Vầng chém: hiện dần từ trên xuống rồi tan theo cùng chiều; <paramref name="along"/> 0 là đỉnh.</summary>
        public static float CrescentAlpha(float ago, float along)
        {
            float a = ago - WeaponBlazeSpec.CrescentFrom;
            if (a <= 0 || ago >= WeaponBlazeSpec.CrescentTo) return 0;
            return Smooth(0, 0.08f, Smooth(0, 0.09f, a) * 1.12f - along) * Smooth(0, 0.16f, along - Smooth(0.14f, 0.5f, a) * 1.32f + 0.14f);
        }

        /// <summary>Chỗ vệt sáng trên vũ khí: 0 là chuôi, 1 là mũi; ngoài khoảng là đang nghỉ.</summary>
        public static float BandAt(float time) => time / WeaponBlazeSpec.BandSeconds % 1 * WeaponBlazeSpec.BandSpan + WeaponBlazeSpec.BandStart;

        /// <summary>Số giây từ lúc giơ tay khi đang vẽ bước <paramref name="step"/> của động tác chém.</summary>
        public static float SlashAge(int step) => (WeaponBlazeSpec.RaiseTicks + (step - 1) * WeaponBlazeSpec.StepTicks) * WeaponBlazeSpec.TickSeconds;
    }

    /// <summary>Số giả ngẫu nhiên (xorshift32): cùng hạt thì cùng hình trên mọi máy.</summary>
    public struct BlazeRandom
    {
        uint _state;

        public BlazeRandom(int seed)
        {
            uint z = unchecked((uint)seed * 0x9E3779B9u + 0x6D2B79F5u);
            z = unchecked((z ^ z >> 15) * 0x85EBCA6Bu);
            _state = (z ^ z >> 13) | 1u;
        }

        /// <summary>0…1 (không tới 1).</summary>
        public float Next()
        {
            _state ^= _state << 13;
            _state ^= _state >> 17;
            _state ^= _state << 5;
            return (_state >> 8) / 16777216f;
        }

        public float Range(float from, float to) => from + (to - from) * Next();

        public float Sign() => Next() < 0.5f ? -1 : 1;
    }
}
