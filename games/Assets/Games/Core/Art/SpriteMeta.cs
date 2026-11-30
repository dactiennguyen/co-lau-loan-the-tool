using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Art
{
    public readonly struct SpriteStep
    {
        public readonly int Frame, X, Y;
        public SpriteStep(int frame, int x, int y) { Frame = frame; X = x; Y = y; }
    }

    public sealed class SpriteAnim
    {
        public int Index, CanvasWidth = SpriteSpec.CanvasWidth, CanvasHeight = SpriteSpec.CanvasHeight, Count;
        public readonly List<SpriteStep> Steps = new List<SpriteStep>();
    }

    public readonly struct SpriteFrame
    {
        public readonly int X, Y, Width, Height;
        public SpriteFrame(int x, int y, int width, int height) { X = x; Y = y; Width = width; Height = height; }
        public bool IsEmpty => Width == 0 || Height == 0;
    }

    public sealed class SpriteMeta
    {
        public int Version, Id, SheetWidth, SheetHeight, Kind;
        public readonly List<SpriteFrame> Frames = new List<SpriteFrame>();
        public readonly List<SpriteAnim> Anims = new List<SpriteAnim>();

        public int Scale => Version == SpriteSpec.PixelVersion ? SpriteSpec.PixelScale : 1;

        public static SpriteMeta Parse(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            int at = 0;
            int U8() { if (at >= data.Length) throw new FormatException("Hết dữ liệu ở byte " + at); return data[at++]; }
            int U16() => (U8() << 8) | U8();
            int I16() { int v = U16(); return v >= 0x8000 ? v - 0x10000 : v; }
            int U32() => (U16() << 16) | U16();

            var meta = new SpriteMeta { Version = U8(), Id = U32() };
            if (meta.Version == SpriteSpec.SheetVersion)
            {
                meta.SheetWidth = U16();
                meta.SheetHeight = U16();
                meta.Kind = U8();
                for (int n = U16(); n > 0; n--) meta.Frames.Add(new SpriteFrame(U16(), U16(), U16(), U16()));
                for (int a = U8(); a > 0; a--)
                {
                    var anim = new SpriteAnim { Index = U8(), CanvasWidth = U16(), CanvasHeight = U16() };
                    for (int k = U8(); k > 0; k--) anim.Steps.Add(new SpriteStep(U16(), I16(), I16()));
                    meta.Anims.Add(anim);
                }
            }
            else if (meta.Version == SpriteSpec.PixelVersion)
            {
                for (int a = U8(); a > 0; a--)
                {
                    var anim = new SpriteAnim { Index = U8(), Count = U8() };
                    for (int k = U8(); k > 0; k--) anim.Steps.Add(new SpriteStep(U8(), I16(), I16()));
                    meta.Anims.Add(anim);
                }
            }
            else throw new FormatException("Phiên bản .meta chưa biết: " + meta.Version);
            if (at != data.Length) throw new FormatException($"Còn {data.Length - at} byte chưa đọc");
            return meta;
        }

        public SpriteStep Step(int anim, int step)
        {
            List<SpriteStep> steps = Anims[anim].Steps;
            return steps[((step % steps.Count) + steps.Count) % steps.Count];
        }
    }
}
