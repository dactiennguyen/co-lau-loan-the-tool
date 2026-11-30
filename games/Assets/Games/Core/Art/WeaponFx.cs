using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Games.Core.Specs;

namespace Games.Core.Art
{
    public static class WeaponFx
    {
        public static readonly string[] Elements = WeaponFxSpec.Elements;
        public static readonly uint[] TierColors = WeaponFxSpec.TierColors;
        public const float LoopFps = WeaponFxSpec.LoopFps;
        public const float PulseFps = WeaponFxSpec.PulseFps;

        public static int Tier(int level) => level < 1 || level >= WeaponFxSpec.Grade.Length ? 0 : Math.Max(0, WeaponFxSpec.Grade[level] - 1);

        public static int ElementIndex(int element) => element switch { WeaponFxSpec.ElementFire => 0, WeaponFxSpec.ElementLightning => 1, WeaponFxSpec.ElementFrost => 2, _ => -1 };

        public static int Code(int level, int element, bool enabled = true)
        {
            int tier = Tier(level);
            if (!enabled || tier == 0) return 0;
            return (tier << WeaponFxSpec.TierShift | 1) + (level == WeaponFxSpec.FlashLevel ? 1 << WeaponFxSpec.FlashShift : 0) + ElementIndex(element);
        }

        public static int TierOf(int code) => code >> WeaponFxSpec.TierShift & WeaponFxSpec.TierMask;
        public static int ElementOf(int code) => (code & WeaponFxSpec.ElementMask) - 1;
        public static bool Flash(int code) => (code >> WeaponFxSpec.FlashShift & 1) != 0;

        public static float GlowAlpha(int tier, int step)
        {
            if (tier < 1 || tier >= WeaponFxSpec.TierStrength.Length) return 0;
            int grade = tier + 1;
            float[] wave = WeaponFxSpec.Pulse;
            float pulse = grade < WeaponFxSpec.Pulses.Length && WeaponFxSpec.Pulses[grade] ? wave[(step % wave.Length + wave.Length) % wave.Length] : 1f;
            return WeaponFxSpec.TierStrength[tier] * WeaponFxSpec.GlowScale * pulse;
        }

        public static float Edge(float reach, float nearStep) => WeaponFxSpec.EdgeMax - reach * nearStep;

        public static float Keep(float near255, float edge) => Math.Max(0f, Math.Min(1f, (near255 - edge + WeaponFxSpec.KeepSoft) / WeaponFxSpec.KeepWidth));
    }

    public struct WfxFrame
    {
        public int x, y, w, h;
        public float ox, oy;
        public bool IsEmpty => w <= 0 || h <= 0;
    }

    public sealed class WfxSub
    {
        public int[] glow = new int[4], near = new int[4];
        public bool smear;
        public float[] affine;
    }

    public sealed class WfxSheet
    {
        public int weapon, pageId, artScale = WeaponFxSpec.DefaultArtScale, glowPad, nearPad, nearStep = WeaponFxSpec.DefaultNearStep;
        public float length;
        public readonly float[] reach = new float[WeaponFxSpec.MaxTier + 1];
        public readonly List<WfxSub> subs = new List<WfxSub>();
        public readonly Dictionary<string, WfxElement> elements = new Dictionary<string, WfxElement>();

        public sealed class WfxElement
        {
            public string page;
            public readonly WfxFrame[][] loop = new WfxFrame[WeaponFxSpec.MaxTier + 1][];
            public readonly Dictionary<int, WfxFrame[]> smear = new Dictionary<int, WfxFrame[]>();
        }

        public bool TryFrame(string element, int tier, int sub, int loopFrame, out WfxFrame frame)
        {
            frame = default;
            if (sub < 0 || sub >= subs.Count || tier < 1 || tier > WeaponFxSpec.MaxTier || !elements.TryGetValue(element, out WfxElement e)) return false;
            if (subs[sub].smear)
            {
                if (!e.smear.TryGetValue(sub, out WfxFrame[] byTier) || byTier[tier].IsEmpty) return false;
                frame = byTier[tier];
                return true;
            }
            WfxFrame[] loop = e.loop[tier];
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
                weapon = Json.Int(root, "weapon"),
                pageId = Json.Int(root, "pageId"),
                artScale = Json.Int(root, "artScale", WeaponFxSpec.DefaultArtScale),
                glowPad = Json.Int(root, "glowPad"),
                nearPad = Json.Int(root, "nearPad"),
                nearStep = Json.Int(root, "nearStep", WeaponFxSpec.DefaultNearStep),
                length = Json.Float(root, "length"),
            };
            if (root.TryGetValue("reach", out object r) && r is Dictionary<string, object> reach)
                foreach (var kv in reach)
                    if (int.TryParse(kv.Key, out int t) && t >= 1 && t <= WeaponFxSpec.MaxTier) s.reach[t] = Json.ToFloat(kv.Value);
            if (root.TryGetValue("subs", out object subs) && subs is List<object> list)
                foreach (object o in list)
                {
                    var d = o as Dictionary<string, object>;
                    var sub = new WfxSub();
                    if (d != null)
                    {
                        sub.glow = Json.Ints(d, "glow", 4);
                        sub.near = Json.Ints(d, "near", 4);
                        sub.smear = d.TryGetValue("mode", out object m) && m as string == "smear";
                        if (d.TryGetValue("affine", out object a) && a is List<object> af && af.Count == 6)
                        {
                            sub.affine = new float[6];
                            for (int i = 0; i < 6; i++) sub.affine[i] = Json.ToFloat(af[i]);
                        }
                    }
                    s.subs.Add(sub);
                }
            if (root.TryGetValue("elements", out object els) && els is Dictionary<string, object> elements)
                foreach (var kv in elements)
                {
                    if (!(kv.Value is Dictionary<string, object> ed)) continue;
                    var e = new WfxElement { page = ed.TryGetValue("page", out object p) ? p as string : null };
                    if (ed.TryGetValue("loop", out object lo) && lo is Dictionary<string, object> loop)
                        foreach (var t in loop)
                            if (int.TryParse(t.Key, out int tier) && tier >= 1 && tier <= WeaponFxSpec.MaxTier && t.Value is List<object> frames)
                                e.loop[tier] = frames.ConvertAll(Frame).ToArray();
                    if (ed.TryGetValue("smear", out object sm) && sm is Dictionary<string, object> smear)
                        foreach (var su in smear)
                        {
                            if (!int.TryParse(su.Key, out int subIndex) || !(su.Value is Dictionary<string, object> byTier)) continue;
                            var arr = new WfxFrame[WeaponFxSpec.MaxTier + 1];
                            foreach (var t in byTier)
                                if (int.TryParse(t.Key, out int tier) && tier >= 1 && tier <= WeaponFxSpec.MaxTier) arr[tier] = Frame(t.Value);
                            e.smear[subIndex] = arr;
                        }
                    s.elements[kv.Key] = e;
                }
            return s;
        }

        static WfxFrame Frame(object o)
        {
            var d = o as Dictionary<string, object>;
            if (d == null) return default;
            int[] r = Json.Ints(d, "rect", 4);
            var f = new WfxFrame { x = r[0], y = r[1], w = r[2], h = r[3] };
            if (d.TryGetValue("origin", out object or) && or is List<object> ol && ol.Count >= 2)
            {
                f.ox = Json.ToFloat(ol[0]);
                f.oy = Json.ToFloat(ol[1]);
            }
            return f;
        }
    }

    static class Json
    {
        public static object Parse(string s)
        {
            int i = 0;
            object v = Value(s, ref i);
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
            var r = new int[n];
            if (d.TryGetValue(key, out object v) && v is List<object> l)
                for (int i = 0; i < n && i < l.Count; i++) r[i] = (int)Math.Round(ToFloat(l[i]));
            return r;
        }

        static void Skip(string s, ref int i)
        {
            while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
        }

        static object Value(string s, ref int i)
        {
            Skip(s, ref i);
            if (i >= s.Length) throw new FormatException("JSON hết giữa chừng");
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>();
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
                var l = new List<object>();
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
