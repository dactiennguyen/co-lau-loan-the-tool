using System;
using System.Collections.Generic;

namespace Games.Core.Art
{
    public readonly struct PetFrame
    {
        public readonly int X, Y, Width, Height, AnchorX, AnchorY, HoldMin, HoldMax;

        // Remake-only: frame drawn this many pet units higher (docs/app/character-sprites.md#thú-cưng-tệp).
        public readonly int Lift;

        public PetFrame(int x, int y, int width, int height, int anchorX, int anchorY, int holdMin = -1, int holdMax = -1, int lift = 0)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            AnchorX = anchorX;
            AnchorY = anchorY;
            HoldMin = holdMin;
            HoldMax = holdMax;
            Lift = lift;
        }
    }

    public sealed class PetState
    {
        public string Name = "", Group = "", Role = "";
        public int[] Frames = new int[0];
        public double Weight = PetSpec.Sheet.Weight, Chance = PetSpec.Sheet.Chance;
        public int LoopsMin = PetSpec.Sheet.Loops, LoopsMax = PetSpec.Sheet.Loops;
        public int GapMin = PetSpec.Sheet.NoValue, GapMax = PetSpec.Sheet.NoValue;
        public int HoldMin = PetSpec.Sheet.NoValue, HoldMax = PetSpec.Sheet.NoValue;
        public int Cooldown = PetSpec.Sheet.Cooldown;
        public bool Flavor;
        // Remake-only: the file names a cooldown (the attack state uses none when it doesn't).
        public bool CooldownSet;
        public readonly List<string> On = new List<string>();
    }

    public sealed class PetSheet
    {
        public int Id, Width, Height;
        public string Type = "";
        public int GapMin = PetSpec.Sheet.GapMin, GapMax = PetSpec.Sheet.GapMax, SleepAfter = PetSpec.Sheet.SleepAfter;
        public PetFrame[] Frames = new PetFrame[0];
        public readonly List<PetState> States = new List<PetState>();
        public readonly List<int> Variants = new List<int>(), Emotes = new List<int>();
        public int BaseIndex = -1, SleepIndex = -1, MoveIndex = -1, JumpIndex = -1, FlyIndex = -1, HangIndex = -1;
        // Remake-only (docs/app/character-sprites.md#thú-cưng-làm-lại-thêm): state named "attack", -1 when the art has none.
        public int AttackIndex = -1;
        public bool Lifts;

        public bool Flies => Type == PetSpec.Sheet.FlyType;

        public PetState? Base() => BaseIndex >= 0 ? States[BaseIndex] : States.Count > 0 ? States[0] : null;

        /// <summary>True when <paramref name="state"/> is an emote whose <c>on</c> lists <paramref name="cue"/> (remake-only cues).</summary>
        public bool Answers(int state, string cue) => States[state].Group == PetSpec.Sheet.Emote && States[state].On.Contains(cue);

        public PetFrame? BaseFrame()
        {
            PetState? s = Base();
            if (s == null || s.Frames.Length == 0) return null;
            int f = s.Frames[0];
            return f >= 0 && f < Frames.Length ? Frames[f] : (PetFrame?)null;
        }

        public int FrameOf(int state, int step) => States[state].Frames[step];

        public int Hold(int state, int step, bool low)
        {
            PetState s = States[state];
            PetFrame f = Frames[s.Frames[step]];
            int v = low ? f.HoldMin : f.HoldMax;
            if (v >= 0) return v;
            v = low ? s.HoldMin : s.HoldMax;
            return v >= 0 ? v : 0;
        }

        public static PetSheet Parse(string json)
        {
            if (!(Json.Parse(json) is Dictionary<string, object> root)) throw new FormatException("pet: không phải object JSON");
            var sheet = new PetSheet { Id = Json.Int(root, "id") };
            if (root.TryGetValue("type", out object type)) sheet.Type = type as string ?? "";
            int[] size = Json.Ints(root, "size", 2);
            sheet.Width = size[0];
            sheet.Height = size[1];
            if (root.TryGetValue("idle", out object idle) && idle is Dictionary<string, object> id)
            {
                (sheet.GapMin, sheet.GapMax) = Pair(id, "gap", sheet.GapMin, sheet.GapMax);
                sheet.SleepAfter = Json.Int(id, "sleepAfter", sheet.SleepAfter);
            }
            if (root.TryGetValue("frames", out object frames) && frames is List<object> list)
            {
                sheet.Frames = new PetFrame[list.Count];
                for (int i = 0; i < list.Count; i++)
                    if (list[i] is Dictionary<string, object> f)
                    {
                        (int lo, int hi) = Pair(f, "hold", PetSpec.Sheet.NoValue, PetSpec.Sheet.NoValue);
                        int lift = Json.Int(f, "lift", 0);
                        sheet.Frames[i] = new PetFrame(Json.Int(f, "x"), Json.Int(f, "y"), Json.Int(f, "w"), Json.Int(f, "h"), Json.Int(f, "ax"), Json.Int(f, "ay"), lo, hi, lift);
                        sheet.Lifts |= lift != 0;
                    }
            }
            if (root.TryGetValue("states", out object states) && states is Dictionary<string, object> map)
                foreach (KeyValuePair<string, object> kv in map)
                    if (kv.Value is Dictionary<string, object> st) sheet.Add(kv.Key, st);
            return sheet;
        }

        void Add(string name, Dictionary<string, object> st)
        {
            var s = new PetState { Name = name };
            if (st.TryGetValue("group", out object g)) s.Group = g as string ?? "";
            if (st.TryGetValue("role", out object r)) s.Role = r as string ?? "";
            if (st.TryGetValue("frames", out object fr) && fr is List<object> ids)
            {
                s.Frames = new int[ids.Count];
                for (int i = 0; i < ids.Count; i++) s.Frames[i] = (int)Json.ToFloat(ids[i]);
            }
            s.Weight = Real(st, "weight", s.Weight);
            s.Chance = Real(st, "chance", s.Chance);
            s.Cooldown = Json.Int(st, "cooldown", s.Cooldown);
            s.CooldownSet = st.ContainsKey("cooldown");
            if (s.Role == PetSpec.Sheet.SleepRole) (s.LoopsMin, s.LoopsMax) = (PetSpec.Sheet.SleepLoopsMin, PetSpec.Sheet.SleepLoopsMax);
            (s.LoopsMin, s.LoopsMax) = Pair(st, "loops", s.LoopsMin, s.LoopsMax);
            (s.GapMin, s.GapMax) = Pair(st, "gap", s.GapMin, s.GapMax);
            (s.HoldMin, s.HoldMax) = Pair(st, "hold", s.HoldMin, s.HoldMax);
            if (st.TryGetValue("on", out object on) && on is List<object> events)
                foreach (object e in events)
                    if (e is string ev) s.On.Add(ev);
            s.Flavor = s.On.Contains(PetSpec.Sheet.IdleFlavor);
            int index = States.Count;
            States.Add(s);
            if (s.Group == PetSpec.Sheet.Idle && s.Role == PetSpec.BaseRole && BaseIndex < 0) BaseIndex = index;
            if (s.Group == PetSpec.Sheet.Idle && s.Role == PetSpec.Sheet.VariantRole) Variants.Add(index);
            if (s.Group == PetSpec.Sheet.Idle && s.Role == PetSpec.Sheet.SleepRole && SleepIndex < 0) SleepIndex = index;
            if (s.Group == PetSpec.Sheet.Emote) Emotes.Add(index);
            if (name == PetSpec.Sheet.Move) MoveIndex = index;
            if (name == PetSpec.Sheet.Jump) JumpIndex = index;
            if (name == PetSpec.Sheet.Fly) FlyIndex = index;
            if (name == PetSpec.Sheet.Hang) HangIndex = index;
            if (name == PetSpec.Sheet.Attack && s.Frames.Length > 0) AttackIndex = index;
        }

        static double Real(Dictionary<string, object> d, string key, double fallback) =>
            d.TryGetValue(key, out object v) && v is double x ? x : fallback;

        static (int, int) Pair(Dictionary<string, object> d, string key, int lo, int hi)
        {
            if (!d.TryGetValue(key, out object v) || v == null) return (lo, hi);
            if (v is List<object> l && l.Count >= 2) return ((int)Math.Round(Json.ToFloat(l[0])), (int)Math.Round(Json.ToFloat(l[1])));
            int n = (int)Math.Round(Json.ToFloat(v));
            return (n, n);
        }
    }
}
