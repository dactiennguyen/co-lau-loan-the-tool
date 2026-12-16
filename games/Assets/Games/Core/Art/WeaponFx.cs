using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Games.Core.Art
{
    public static class WeaponFx
    {
        public static int Tier(int level) => level < 1 ? 0 : Math.Max(0, WeaponFxSpec.Grade[Math.Min(level, WeaponFxSpec.Grade.Count - 1)] - 1);

        public static int ElementIndex(int element) => element switch { WeaponFxSpec.ElementFire => 0, WeaponFxSpec.ElementLightning => 1, WeaponFxSpec.ElementFrost => 2, _ => -1 };

        public static int Code(int level, int element, bool enabled = true)
        {
            int tier = Tier(level);
            if (!enabled || tier == 0) return 0;
            return (tier << WeaponFxSpec.TierShift | 1) + (level >= WeaponFxSpec.FlashLevel ? 1 << WeaponFxSpec.FlashShift : 0)
                + ((int)WeaponBlaze.StageOf(level) << WeaponFxSpec.BlazeShift) + ElementIndex(element);
        }

        public static int TierOf(int code) => code >> WeaponFxSpec.TierShift & WeaponFxSpec.TierMask;
        public static int ElementOf(int code) => (code & WeaponFxSpec.ElementMask) - 1;
        public static BlazeStage Blaze(int code) => (BlazeStage)(code >> WeaponFxSpec.BlazeShift & WeaponFxSpec.BlazeMask);
        public static bool Flash(int code) => (code >> WeaponFxSpec.FlashShift & 1) != 0;

        public static float GlowAlpha(int tier, int step)
        {
            if (tier < 1 || tier >= WeaponFxSpec.TierStrength.Count) return 0;
            int grade = tier + 1;
            IReadOnlyList<float> wave = WeaponFxSpec.Pulse;
            float pulse = grade < WeaponFxSpec.Pulses.Count && WeaponFxSpec.Pulses[grade] ? wave[(step % wave.Count + wave.Count) % wave.Count] : 1f;
            return WeaponFxSpec.TierStrength[tier] * WeaponFxSpec.GlowScale * pulse;
        }

        public static float Edge(float reach, float nearStep) => WeaponFxSpec.EdgeMax - reach * nearStep;

        public static float Keep(float near255, float edge) => Math.Max(0f, Math.Min(1f, (near255 - edge + WeaponFxSpec.KeepSoft) / WeaponFxSpec.KeepWidth));

        public static int LoopFrame(long tick) => (int)(tick * WeaponFxSpec.LoopPerMille / WeaponFxSpec.PerMille % WeaponFxSpec.LoopFrames);

        public static int PulseStep(long tick) => (int)(tick % WeaponFxSpec.Pulse.Count);

        public static float StarTimeAt(long tick) => (float)(tick % WeaponStarSpec.TickWrap * WeaponStarSpec.TickSeconds);

        public static float StarTime(double seconds) =>
            (float)((long)Math.Floor(seconds / WeaponStarSpec.TickSeconds + 1e-6) % WeaponStarSpec.TickWrap * WeaponStarSpec.TickSeconds);

        public static float StarPhase(float time, float delay, float period, float duration)
        {
            float u = (time - delay) % period;
            if (u < 0) u += period;
            float p = u / duration;
            return p < 1 ? p : -1;
        }

        public static float StarPulse(float phase) => phase >= 0 ? (float)Math.Sin(phase * Math.PI) : 0f;

        public static float StarSize(float size, float scale, float pulse) => size * scale * (pulse * WeaponStarSpec.SizeGain + WeaponStarSpec.SizeFloor);

        public static float StarRayLength(float starSize, WfxStar star, float scale) => starSize * star.RayTimesSize * (scale < 1 ? star.SmallRayBoost : 1f);

        public static float StarTurn(float phase, WfxStar star) => phase * star.TurnDeg;

        public static float StarDotAlpha(float pulse) => pulse * WeaponStarSpec.DotAlpha;

        public static float StarRayAlpha(float pulse) => Math.Min(1f, pulse * WeaponStarSpec.RayAlpha);

        public static float StarDot(int x, int y)
        {
            double r = Hypot(x + 0.5 - WeaponStarSpec.DotHalf, y + 0.5 - WeaponStarSpec.DotHalf);
            float soft = (float)(1.0 / (Math.Exp((r - WeaponStarSpec.DotCore) / WeaponStarSpec.DotSoftness) + 1.0));
            float fade = Math.Max(0f, 1f - (float)r / WeaponStarSpec.DotHalf);
            return Math.Min(1f, fade * WeaponStarSpec.DotEdgeGain) * soft;
        }

        public static float StarRay(int x, int y)
        {
            float dy = y + 0.5f - WeaponStarSpec.RayHalfHeight;
            float across = (float)Math.Exp(dy * dy / WeaponStarSpec.RayGaussDiv);
            float along = Math.Max(0f, 1f - Math.Abs((x + 0.5f) * WeaponStarSpec.RayInvHalfWidth - 1f));
            return WeaponStarSpec.RayPeak * across * (float)Math.Pow(along, WeaponStarSpec.RayPower);
        }

        public static byte Alpha8(float v) => (byte)Math.Floor(Math.Max(0f, Math.Min(1f, v)) * 255f + 0.5f);

        static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
    }

    public struct WfxFlash
    {
        public float X, Y, Scale, Delay;
    }

    public sealed class WfxStar
    {
        public uint Rgb;
        public float Period, Duration, Size;
        public float RayTimesSize = WeaponStarSpec.DefaultRayTimesSize, SmallRayBoost = WeaponStarSpec.DefaultSmallRayBoost, TurnDeg = WeaponStarSpec.DefaultTurnDeg;
        public uint[] Halo = new uint[WeaponFxSpec.Elements.Count];

        public uint HaloOf(int element) => element >= 0 && element < Halo.Length ? Halo[element] : Rgb;
    }

    public struct WfxFrame
    {
        public int X, Y, W, H;
        public float Ox, Oy;
        public bool IsEmpty => W <= 0 || H <= 0;
    }

    public sealed class WfxSub
    {
        public int[] Glow = new int[4], Near = new int[4];
        public bool Smear;
        public float[]? Affine;
        public WfxFlash[]? Flash;
    }

    public sealed class WfxSheet
    {
        public int Weapon, PageId, ArtScale = WeaponFxSpec.DefaultArtScale, GlowPad, NearPad, NearStep = WeaponFxSpec.DefaultNearStep;
        public float Length;
        public readonly float[] Reach = new float[WeaponFxSpec.MaxTier + 1];
        public readonly List<WfxSub> Subs = new List<WfxSub>();
        public WfxStar? Star;
        public readonly Dictionary<string, WfxElement> Elements = new Dictionary<string, WfxElement>();

        public sealed class WfxElement
        {
            public string? Page;
            public readonly WfxFrame[][] Loop = new WfxFrame[WeaponFxSpec.MaxTier + 1][];
            public readonly Dictionary<int, WfxFrame[]> Smear = new Dictionary<int, WfxFrame[]>();
        }

        public bool TryFrame(string element, int tier, int sub, int loopFrame, out WfxFrame frame)
        {
            frame = default;
            if (sub < 0 || sub >= Subs.Count || tier < 1 || tier > WeaponFxSpec.MaxTier || !Elements.TryGetValue(element, out WfxElement e)) return false;
            if (Subs[sub].Smear)
            {
                if (!e.Smear.TryGetValue(sub, out WfxFrame[] byTier) || byTier[tier].IsEmpty) return false;
                frame = byTier[tier];
                return true;
            }
            WfxFrame[] loop = e.Loop[tier];
            if (loop == null || loop.Length == 0) return false;
            frame = loop[(loopFrame % loop.Length + loop.Length) % loop.Length];
            return !frame.IsEmpty;
        }

        public static WfxSheet Parse(string json)
        {
            var root = Json.Parse(json) as Dictionary<string, object>;
            if (root == null) throw new FormatException("wfx: không phải object JSON");
            var s = new WfxSheet
            {
                Weapon = Json.Int(root, "weapon"),
                PageId = Json.Int(root, "pageId"),
                ArtScale = Json.Int(root, "artScale", WeaponFxSpec.DefaultArtScale),
                GlowPad = Json.Int(root, "glowPad"),
                NearPad = Json.Int(root, "nearPad"),
                NearStep = Json.Int(root, "nearStep", WeaponFxSpec.DefaultNearStep),
                Length = Json.Float(root, "length"),
            };
            if (root.TryGetValue("reach", out object r) && r is Dictionary<string, object> reach)
                foreach (KeyValuePair<string, object> kv in reach)
                    if (int.TryParse(kv.Key, out int t) && t >= 1 && t <= WeaponFxSpec.MaxTier) s.Reach[t] = Json.ToFloat(kv.Value);
            if (root.TryGetValue("subs", out object subs) && subs is List<object> list)
                foreach (object o in list)
                {
                    var d = o as Dictionary<string, object>;
                    var sub = new WfxSub();
                    if (d != null)
                    {
                        sub.Glow = Json.Ints(d, "glow", 4);
                        sub.Near = Json.Ints(d, "near", 4);
                        sub.Smear = d.TryGetValue("mode", out object m) && m as string == "smear";
                        if (d.TryGetValue("affine", out object a) && a is List<object> af && af.Count == 6)
                        {
                            sub.Affine = new float[6];
                            for (int i = 0; i < 6; i++) sub.Affine[i] = Json.ToFloat(af[i]);
                        }
                        if (d.TryGetValue("flash", out object fl) && fl is List<object> points)
                            sub.Flash = points.ConvertAll(ParseFlash).ToArray();
                    }
                    s.Subs.Add(sub);
                }
            if (root.TryGetValue("elements", out object els) && els is Dictionary<string, object> elements)
                foreach (KeyValuePair<string, object> kv in elements)
                {
                    if (!(kv.Value is Dictionary<string, object> ed)) continue;
                    var e = new WfxElement { Page = ed.TryGetValue("page", out object p) ? p as string : null };
                    if (ed.TryGetValue("loop", out object lo) && lo is Dictionary<string, object> loop)
                        foreach (KeyValuePair<string, object> t in loop)
                            if (int.TryParse(t.Key, out int tier) && tier >= 1 && tier <= WeaponFxSpec.MaxTier && t.Value is List<object> frames)
                                e.Loop[tier] = frames.ConvertAll(Frame).ToArray();
                    if (ed.TryGetValue("smear", out object sm) && sm is Dictionary<string, object> smear)
                        foreach (KeyValuePair<string, object> su in smear)
                        {
                            if (!int.TryParse(su.Key, out int subIndex) || !(su.Value is Dictionary<string, object> byTier)) continue;
                            var arr = new WfxFrame[WeaponFxSpec.MaxTier + 1];
                            foreach (KeyValuePair<string, object> t in byTier)
                                if (int.TryParse(t.Key, out int tier) && tier >= 1 && tier <= WeaponFxSpec.MaxTier) arr[tier] = Frame(t.Value);
                            e.Smear[subIndex] = arr;
                        }
                    s.Elements[kv.Key] = e;
                }
            if (root.TryGetValue("flashStar", out object fs) && fs is Dictionary<string, object> star) s.Star = ParseStar(star);
            return s;
        }

        static WfxStar? ParseStar(Dictionary<string, object> d)
        {
            if (!d.ContainsKey("periodSec") || !d.ContainsKey("durSec") || !d.ContainsKey("sizeLogical")) return null;
            var star = new WfxStar
            {
                Period = Json.Float(d, "periodSec"),
                Duration = Json.Float(d, "durSec"),
                Rgb = Rgb(d.TryGetValue("rgb", out object rgb) ? rgb : null),
                Size = Json.Float(d, "sizeLogical"),
                RayTimesSize = d.ContainsKey("rayTimesSize") ? Json.Float(d, "rayTimesSize") : WeaponStarSpec.DefaultRayTimesSize,
                SmallRayBoost = d.ContainsKey("smallRayBoost") ? Json.Float(d, "smallRayBoost") : WeaponStarSpec.DefaultSmallRayBoost,
                TurnDeg = d.ContainsKey("turnDeg") ? Json.Float(d, "turnDeg") : WeaponStarSpec.DefaultTurnDeg,
            };
            var halo = d.TryGetValue("halo", out object h) ? h as Dictionary<string, object> : null;
            for (int i = 0; i < star.Halo.Length; i++)
                star.Halo[i] = halo != null && halo.TryGetValue(WeaponFxSpec.Elements[i], out object c) ? Rgb(c) : 0;
            return star;
        }

        static uint Rgb(object? o)
        {
            if (!(o is List<object> l) || l.Count < 3) return 0;
            return ((uint)Math.Round(Json.ToFloat(l[0])) & 0xFF) << 16 | ((uint)Math.Round(Json.ToFloat(l[1])) & 0xFF) << 8 | (uint)Math.Round(Json.ToFloat(l[2])) & 0xFF;
        }

        static WfxFlash ParseFlash(object o)
        {
            var d = o as Dictionary<string, object>;
            return d == null ? default : new WfxFlash { X = Json.Float(d, "x"), Y = Json.Float(d, "y"), Scale = Json.Float(d, "scale"), Delay = Json.Float(d, "delay") };
        }

        static WfxFrame Frame(object o)
        {
            var d = o as Dictionary<string, object>;
            if (d == null) return default;
            int[] r = Json.Ints(d, "rect", 4);
            var f = new WfxFrame { X = r[0], Y = r[1], W = r[2], H = r[3] };
            if (d.TryGetValue("origin", out object or) && or is List<object> ol && ol.Count >= 2)
            {
                f.Ox = Json.ToFloat(ol[0]);
                f.Oy = Json.ToFloat(ol[1]);
            }
            return f;
        }
    }

    static class Json
    {
        public static object? Parse(string s)
        {
            int i = 0;
            object? v = Value(s, ref i);
            return v;
        }

        public static int Int(Dictionary<string, object> d, string key, int fallback = 0) =>
            d.TryGetValue(key, out object v) && v != null ? (int)Math.Round(ToFloat(v)) : fallback;

        public static float Float(Dictionary<string, object> d, string key) => d.TryGetValue(key, out object v) ? ToFloat(v) : 0;

        public static float ToFloat(object v) => v switch
        {
            double x => (float)x,
            string str when float.TryParse(str, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) => f,
            _ => 0f,
        };

        public static int[] Ints(Dictionary<string, object> d, string key, int n)
        {
            int[] r = new int[n];
            if (d.TryGetValue(key, out object v) && v is List<object> l)
                for (int i = 0; i < n && i < l.Count; i++) r[i] = (int)Math.Round(ToFloat(l[i]));
            return r;
        }

        static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object? Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON hết giữa chừng");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object?>();
                i++;
                Skip(s, ref i);
                if (s[i] == '}') { i++; return d; }
                while (true)
                {
                    Skip(s, ref i);
                    string key = Str(s, ref i);
                    Skip(s, ref i);
                    if (s[i++] != ':') throw new FormatException("JSON thiếu ':'");
                    d[key] = Value(s, ref i);
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == '}') { i++; return d; }
                    throw new FormatException("JSON thiếu ',' hoặc '}'");
                }
            }
            if (c == '[')
            {
                var l = new List<object?>();
                i++;
                Skip(s, ref i);
                if (s[i] == ']') { i++; return l; }
                while (true)
                {
                    l.Add(Value(s, ref i));
                    Skip(s, ref i);
                    if (s[i] == ',') { i++; continue; }
                    if (s[i] == ']') { i++; return l; }
                    throw new FormatException("JSON thiếu ',' hoặc ']'");
                }
            }
            if (c == '"') return Str(s, ref i);
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "true", 0, 4) == 0) { i += 4; return true; }
            if (s.Length - i >= 5 && string.CompareOrdinal(s, i, "false", 0, 5) == 0) { i += 5; return false; }
            if (s.Length - i >= 4 && string.CompareOrdinal(s, i, "null", 0, 4) == 0) { i += 4; return null; }
            int start = i;
            while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
            if (i == start) throw new FormatException($"JSON: ký tự lạ '{c}'");
            return double.Parse(s.Substring(start, i - start), NumberStyles.Float, CultureInfo.InvariantCulture);
        }

        static string Str(string s, ref int i)
        {
            if (s[i] != '"') throw new FormatException("JSON: cần chuỗi");
            i++;
            var sb = new StringBuilder();
            while (s[i] != '"')
            {
                char c = s[i++];
                if (c != '\\') { sb.Append(c); continue; }
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            i++;
            return sb.ToString();
        }
    }
}
