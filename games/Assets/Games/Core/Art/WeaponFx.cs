using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Games.Core.Art
{
    /// <summary>
    /// Hiệu ứng sáng của vũ khí trên bản đồ, như gói <c>com.mh.af</c> của game 1.1.2 (docs/app/character-sprites.md#hiệu-ứng-vũ-khí).
    /// <para>
    /// Chọn hiệu ứng: <c>sqi.a(sqcc)</c> (0x235f1b0) lấy cấp cường hoá (+N) và hệ của vũ khí: của mình từ vật phẩm đang cầm
    /// (<c>sqf.q</c>, <c>sqf.a()</c>), người khác từ hai byte <c>sqcc.aq</c>, <c>sqcc.ar</c> (<c>sqpv.a(sqm, sqcc)</c> 0x18e89d8,
    /// đọc giữa bản ghi người chơi ở <c>sqpv.aa70</c> 0x18f1104, chỉ khi <c>sqn.a(m).e()</c>; chỗ đúng trong s2c/1167 chưa đo). Rồi <c>sqi.a(cấp, hệ, bật)</c> (0x23610b8) gói thành một số:
    /// bit 0–1 = hệ + 1, bit 2–4 = bậc, bit 5 = cấp 16. Bậc = max(0, <see cref="Grade"/>[cấp] − 1) (<c>af.sqh.a</c> 0x235a4a0).
    /// Người khác chỉ có hiệu ứng khi bật cài đặt <c>sqlr.l()</c>.
    /// </para>
    /// </summary>
    public static class WeaponFx
    {
        /// <summary>Bậc của ô vật phẩm theo cấp +0…+16: bảng <c>com.mh.q.sqe.d</c> (byte[17], clinit 0x1d4c700). [Đo]</summary>
        public static readonly int[] Grade = { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 };

        /// <summary>
        /// Tên hệ trong file <c>wfx_*.dat</c> = mảng <c>af.sqh.a</c> (clinit 0x235dd80: chuỗi pool 0x272a6 "fire", rồi "lightning",
        /// "frost"), theo chỉ số <c>af.sqh.b</c>: hệ 1 → 0, 2 → 1, 4 → 2. [Đo]
        /// </summary>
        public static readonly string[] Elements = { "fire", "lightning", "frost" };

        /// <summary>Màu quầng theo bậc 1…4 (<c>af.sqh.b</c> int[5], clinit 0x235dd80): xanh, tím, cam, đỏ. [Đo]</summary>
        public static readonly uint[] TierColors = { 0, 0x46B0FF, 0xC864FF, 0xFFB028, 0xFF562E };

        /// <summary>Độ đậm theo bậc (<c>af.sqh.c</c> float[5]). [Đo]</summary>
        public static readonly float[] TierStrength = { 0, 0.7f, 0.8f, 0.9f, 1f };

        /// <summary>Bậc ô vật phẩm có nhịp sáng (<c>q.sqe.l</c> boolean[6]): chỉ bậc 4 và 5. [Đo]</summary>
        public static readonly bool[] Pulses = { false, false, false, false, true, true };

        /// <summary>Nhịp sáng 48 bước (<c>q.sqe.m</c> float[48]): 0,85 → 1 → 0,7 → 0,85. [Đo]</summary>
        public static readonly float[] Pulse =
        {
            0.85f, 0.87f, 0.889f, 0.907f, 0.925f, 0.941f, 0.956f, 0.969f, 0.98f, 0.989f, 0.995f, 0.999f,
            1f, 0.999f, 0.995f, 0.989f, 0.98f, 0.969f, 0.956f, 0.941f, 0.925f, 0.907f, 0.889f, 0.87f,
            0.85f, 0.83f, 0.811f, 0.793f, 0.775f, 0.759f, 0.744f, 0.731f, 0.72f, 0.711f, 0.705f, 0.701f,
            0.7f, 0.701f, 0.705f, 0.711f, 0.72f, 0.731f, 0.744f, 0.759f, 0.775f, 0.793f, 0.811f, 0.83f,
        };

        /// <summary>Số khung của một vòng lửa/sét/băng (<c>af.sqh.a(long)</c> 0x235ae68: (t·480/1000) mod 12). [Đo]</summary>
        public const int LoopFrames = 12;
        /// <summary>
        /// Khung mỗi giây của vòng hiệu ứng: game lấy (sqfr.c · 480 / 1000) mod 12 (0x235ae68). Frida 30/11: sqfr.c tăng 163 trong
        /// 6,48 s, tức một tick 40 ms, nên 0,48 khung mỗi tick = 12 khung/giây. [Đo code + Frida]
        /// </summary>
        public const float LoopFps = 12;
        /// <summary>Bước nhịp sáng mỗi giây: bước = sqfr.c mod 48 (0x1d4033c), sqfr.c tăng mỗi tick 40 ms (Frida) → 25 bước/giây. [Đo]</summary>
        public const float PulseFps = 25;

        /// <summary>Bậc hiệu ứng 0…4 theo cấp cường hoá (<c>af.sqh.a</c>): +5…+8 là 1, +9…+12 là 2, +13, +14 là 3, +15, +16 là 4.</summary>
        public static int Tier(int level) => level < 1 || level >= Grade.Length ? 0 : Math.Max(0, Grade[level] - 1);

        /// <summary>Chỉ số hệ (0 fire, 1 lightning, 2 frost) theo mã hệ 1, 2, 4 (<c>af.sqh.b</c>); −1 khi không có hệ.</summary>
        public static int ElementIndex(int element) => element switch { 1 => 0, 2 => 1, 4 => 2, _ => -1 };

        /// <summary>Số hiệu ứng như <c>sqi.a(cấp, hệ, bật)</c>: 0 khi không bật hoặc bậc 0.</summary>
        public static int Code(int level, int element, bool enabled = true)
        {
            int tier = Tier(level);
            if (!enabled || tier == 0) return 0;
            return (tier << 2 | 1) + (level == 16 ? 32 : 0) + ElementIndex(element);
        }

        /// <summary>Bậc trong số hiệu ứng (<c>sqi.a(int)</c> 0x236152c: (v &gt;&gt; 2) &amp; 7).</summary>
        public static int TierOf(int code) => code >> 2 & 7;
        /// <summary>Chỉ số hệ trong số hiệu ứng (<c>sqi.c</c>: (v &amp; 3) − 1), −1 là không có hệ.</summary>
        public static int ElementOf(int code) => (code & 3) - 1;
        /// <summary>Có sao lấp lánh của +16 không (<c>sqi.b</c>: bit 5).</summary>
        public static bool Flash(int code) => (code >> 5 & 1) != 0;

        /// <summary>
        /// Độ đục của quầng (<c>af.sqh.a(int, int)</c> 0x235b894): sức[bậc] × 0,8 × <c>q.sqd.a(bậc + 1, bước)</c>. Hàm đó (0x1d40808)
        /// trả 1 khi <c>q.sqe.l[bậc ô]</c> sai, không thì <c>q.sqe.m[bước]</c> (chỉ đọc trường <c>m</c>, 0x1d40bbc). Bước =
        /// <c>q.sqd.a(t, i)</c> (0x1d4033c) = (t + i) mod 48. [Đo]
        /// </summary>
        public static float GlowAlpha(int tier, int step)
        {
            if (tier < 1 || tier >= TierStrength.Length) return 0;
            int grade = tier + 1;
            float pulse = grade < Pulses.Length && Pulses[grade] ? Pulse[(step % Pulse.Length + Pulse.Length) % Pulse.Length] : 1f;
            return TierStrength[tier] * 0.8f * pulse;
        }

        /// <summary>
        /// Ngưỡng của shader <c>wfx.frag</c>: <c>setUniformf("u_edge", af.sqh.a(sqj, bậc))</c> (sqg 0x2341268), với
        /// <c>af.sqh.a(sqj, bậc)</c> (0x235bd54) = 255 − <c>sqj.f</c> (nearStep) × <c>sqj.g[bậc]</c> (reach). [Đo]
        /// </summary>
        public static float Edge(float reach, float nearStep) => 255f - reach * nearStep;

        /// <summary>Phần giữ lại của shader: clamp((n − edge + 15) / 30, 0, 1) (wfx.frag; cùng công thức af.sqh.a(F, F) 0x235c254).</summary>
        public static float Keep(float near255, float edge) => Math.Max(0f, Math.Min(1f, (near255 - edge + 15f) / 30f));
    }

    /// <summary>Một khung trong trang hiệu ứng: chữ nhật trên trang và góc trên-trái so với khung vũ khí (điểm ảnh ×2).</summary>
    public struct WfxFrame
    {
        public int x, y, w, h;
        public float ox, oy;
        public bool IsEmpty => w <= 0 || h <= 0;
    }

    /// <summary>Một khung của tấm vũ khí trong <c>wfx_*.dat</c> (mục <c>subs</c>, cùng thứ tự với khung trong <c>.meta</c>).</summary>
    public sealed class WfxSub
    {
        public int[] glow = new int[4], near = new int[4];
        /// <summary><c>loop</c>: vòng 12 khung vẽ theo khung 0 rồi biến đổi bằng <see cref="affine"/>; <c>smear</c>: một khung tĩnh riêng.</summary>
        public bool smear;
        /// <summary>x' = a·x + b·y + c, y' = d·x + e·y + f, từ toạ độ khung 0 sang khung này; null với smear.</summary>
        public float[] affine;
    }

    /// <summary>File <c>wfx_&lt;meta&gt;.dat</c> (JSON trong gói base, docs/app/artifact.md) của một tấm vũ khí.</summary>
    public sealed class WfxSheet
    {
        public int weapon, pageId, artScale = 2, glowPad, nearPad, nearStep = 10;
        public float length;
        /// <summary>Tầm với theo bậc 1…4 (ô 0 bỏ trống), đơn vị logic.</summary>
        public readonly float[] reach = new float[5];
        public readonly List<WfxSub> subs = new List<WfxSub>();
        /// <summary>Theo hệ: <c>loop[bậc]</c> 12 khung, <c>smear[khung vũ khí][bậc]</c>.</summary>
        public readonly Dictionary<string, WfxElement> elements = new Dictionary<string, WfxElement>();

        public sealed class WfxElement
        {
            public string page;
            public readonly WfxFrame[][] loop = new WfxFrame[5][];
            public readonly Dictionary<int, WfxFrame[]> smear = new Dictionary<int, WfxFrame[]>();
        }

        /// <summary>Khung hiệu ứng của hệ <paramref name="element"/>, bậc <paramref name="tier"/> cho khung vũ khí <paramref name="sub"/>.</summary>
        public bool TryFrame(string element, int tier, int sub, int loopFrame, out WfxFrame frame)
        {
            frame = default;
            if (sub < 0 || sub >= subs.Count || tier < 1 || tier > 4 || !elements.TryGetValue(element, out WfxElement e)) return false;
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
                artScale = Json.Int(root, "artScale", 2),
                glowPad = Json.Int(root, "glowPad"),
                nearPad = Json.Int(root, "nearPad"),
                nearStep = Json.Int(root, "nearStep", 10),
                length = Json.Float(root, "length"),
            };
            if (root.TryGetValue("reach", out object r) && r is Dictionary<string, object> reach)
                foreach (var kv in reach)
                    if (int.TryParse(kv.Key, out int t) && t >= 1 && t <= 4) s.reach[t] = Json.ToFloat(kv.Value);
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
                            if (int.TryParse(t.Key, out int tier) && tier >= 1 && tier <= 4 && t.Value is List<object> frames)
                                e.loop[tier] = frames.ConvertAll(Frame).ToArray();
                    if (ed.TryGetValue("smear", out object sm) && sm is Dictionary<string, object> smear)
                        foreach (var su in smear)
                        {
                            if (!int.TryParse(su.Key, out int subIndex) || !(su.Value is Dictionary<string, object> byTier)) continue;
                            var arr = new WfxFrame[5];
                            foreach (var t in byTier)
                                if (int.TryParse(t.Key, out int tier) && tier >= 1 && tier <= 4) arr[tier] = Frame(t.Value);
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

    /// <summary>Đọc JSON tối giản (object, mảng, số, chuỗi, true/false/null) cho file dữ liệu của game; không phụ thuộc Unity.</summary>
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
