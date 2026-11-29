using System;
using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>Một bước của động tác: vẽ khung <see cref="frame"/> ở (<see cref="x"/>, <see cref="y"/>) trên khung chung.</summary>
    public readonly struct SpriteStep
    {
        public readonly int frame, x, y;
        public SpriteStep(int frame, int x, int y) { this.frame = frame; this.x = x; this.y = y; }
    }

    /// <summary>Một động tác: các bước nối nhau; <see cref="count"/> là số khung trong ảnh riêng (chỉ phiên bản 1).</summary>
    public sealed class SpriteAnim
    {
        public int index, canvasWidth = SpriteMeta.CanvasWidth, canvasHeight = SpriteMeta.CanvasHeight, count;
        public readonly List<SpriteStep> steps = new List<SpriteStep>();
    }

    /// <summary>Chữ nhật cắt trên tấm ảnh, toạ độ ảnh: gốc trên-trái, y tăng xuống dưới.</summary>
    public readonly struct SpriteFrame
    {
        public readonly int x, y, width, height;
        public SpriteFrame(int x, int y, int width, int height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public bool IsEmpty => width == 0 || height == 0;
    }

    /// <summary>
    /// File <c>(N + 99).meta</c> đi kèm tấm nhân vật <c>N.png</c> (docs/app/character-sprites.md), big-endian.
    /// Phiên bản 3: các khung cắt trên tấm và 10 động tác trên khung chung 168 × 162.
    /// Phiên bản 1 (đồ sự kiện vẽ pixel): mỗi động tác là ảnh riêng <c>N + thứTự</c>, gồm <c>count</c> khung xếp ngang,
    /// vẽ phóng ×3 (<see cref="Scale"/>).
    /// </summary>
    public sealed class SpriteMeta
    {
        public const int CanvasWidth = 168, CanvasHeight = 162;

        public int version, id, sheetWidth, sheetHeight, kind;
        public readonly List<SpriteFrame> frames = new List<SpriteFrame>();
        public readonly List<SpriteAnim> anims = new List<SpriteAnim>();

        /// <summary>Hệ số phóng ảnh và toạ độ: 3 với phiên bản 1, 1 với phiên bản 3.</summary>
        public int Scale => version == 1 ? 3 : 1;

        public static SpriteMeta Parse(byte[] data)
        {
            if (data == null) throw new ArgumentNullException(nameof(data));
            int at = 0;
            int U8() { if (at >= data.Length) throw new FormatException("Hết dữ liệu ở byte " + at); return data[at++]; }
            int U16() => (U8() << 8) | U8();
            int I16() { int v = U16(); return v >= 0x8000 ? v - 0x10000 : v; }
            int U32() => (U16() << 16) | U16();

            var meta = new SpriteMeta { version = U8(), id = U32() };
            if (meta.version == 3)
            {
                meta.sheetWidth = U16();
                meta.sheetHeight = U16();
                meta.kind = U8();
                for (int n = U16(); n > 0; n--) meta.frames.Add(new SpriteFrame(U16(), U16(), U16(), U16()));
                for (int a = U8(); a > 0; a--)
                {
                    var anim = new SpriteAnim { index = U8(), canvasWidth = U16(), canvasHeight = U16() };
                    for (int k = U8(); k > 0; k--) anim.steps.Add(new SpriteStep(U16(), I16(), I16()));
                    meta.anims.Add(anim);
                }
            }
            else if (meta.version == 1)
            {
                for (int a = U8(); a > 0; a--)
                {
                    var anim = new SpriteAnim { index = U8(), count = U8() };
                    for (int k = U8(); k > 0; k--) anim.steps.Add(new SpriteStep(U8(), I16(), I16()));
                    meta.anims.Add(anim);
                }
            }
            else throw new FormatException("Phiên bản .meta chưa biết: " + meta.version);
            if (at != data.Length) throw new FormatException($"Còn {data.Length - at} byte chưa đọc");
            return meta;
        }

        /// <summary>Bước <paramref name="step"/> của động tác <paramref name="anim"/> (vòng lại khi vượt số bước).</summary>
        public SpriteStep Step(int anim, int step)
        {
            List<SpriteStep> steps = anims[anim].steps;
            return steps[((step % steps.Count) + steps.Count) % steps.Count];
        }
    }
}
