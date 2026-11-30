using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Art
{
    public readonly struct PetFrame
    {
        public readonly int X, Y, Width, Height, AnchorX, AnchorY;

        public PetFrame(int x, int y, int width, int height, int anchorX, int anchorY)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
            AnchorX = anchorX;
            AnchorY = anchorY;
        }
    }

    public sealed class PetState
    {
        public string Name = "", Group = "", Role = "";
        public int[] Frames = new int[0];
    }

    public sealed class PetSheet
    {
        public int Id, Width, Height;
        public string Type = "";
        public PetFrame[] Frames = new PetFrame[0];
        public readonly List<PetState> States = new List<PetState>();

        public PetState Base()
        {
            foreach (PetState s in States)
                if (s.Role == PetSpec.BaseRole) return s;
            return States.Count > 0 ? States[0] : null;
        }

        public PetFrame? BaseFrame()
        {
            PetState s = Base();
            if (s == null || s.Frames.Length == 0) return null;
            int f = s.Frames[0];
            return f >= 0 && f < Frames.Length ? Frames[f] : (PetFrame?)null;
        }

        public static PetSheet Parse(string json)
        {
            if (!(Json.Parse(json) is Dictionary<string, object> root)) throw new FormatException("pet: không phải object JSON");
            var sheet = new PetSheet { Id = Json.Int(root, "id") };
            if (root.TryGetValue("type", out object type)) sheet.Type = type as string ?? "";
            int[] size = Json.Ints(root, "size", 2);
            sheet.Width = size[0];
            sheet.Height = size[1];
            if (root.TryGetValue("frames", out object frames) && frames is List<object> list)
            {
                sheet.Frames = new PetFrame[list.Count];
                for (int i = 0; i < list.Count; i++)
                    if (list[i] is Dictionary<string, object> f)
                        sheet.Frames[i] = new PetFrame(Json.Int(f, "x"), Json.Int(f, "y"), Json.Int(f, "w"), Json.Int(f, "h"), Json.Int(f, "ax"), Json.Int(f, "ay"));
            }
            if (root.TryGetValue("states", out object states) && states is Dictionary<string, object> map)
                foreach (KeyValuePair<string, object> kv in map)
                {
                    if (!(kv.Value is Dictionary<string, object> st)) continue;
                    var s = new PetState { Name = kv.Key };
                    if (st.TryGetValue("group", out object g)) s.Group = g as string ?? "";
                    if (st.TryGetValue("role", out object r)) s.Role = r as string ?? "";
                    if (st.TryGetValue("frames", out object fr) && fr is List<object> ids)
                    {
                        s.Frames = new int[ids.Count];
                        for (int i = 0; i < ids.Count; i++) s.Frames[i] = (int)Json.ToFloat(ids[i]);
                    }
                    sheet.States.Add(s);
                }
            return sheet;
        }
    }
}
