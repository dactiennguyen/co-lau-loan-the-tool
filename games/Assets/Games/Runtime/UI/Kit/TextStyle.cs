using UnityEngine;

namespace Games.UI
{
    /// <summary>
    /// Kiểu chữ của <see cref="UiKit.Txt(Transform, string, string, TextStyle, float, float, float, float, Edge)"/>: cỡ (đơn vị
    /// sân khấu, nhân <c>HudStageSpec.Scale</c> rồi làm tròn), màu, đậm (phông <see cref="IUiFonts.Heading"/>, không thì
    /// <see cref="IUiFonts.Body"/>), căn, ngắt dòng, viền. Dựng bằng <see cref="Heading"/>/<see cref="Body"/> rồi thêm
    /// <see cref="Outlined"/>, <see cref="Wrapped"/>, <see cref="WithFont"/>, <see cref="Graded"/>.
    /// </summary>
    public readonly struct TextStyle
    {
        public readonly float Size;
        public readonly Color Color;
        public readonly bool Bold;
        public readonly TextAnchor Align;

        /// <summary>Ngắt dòng theo rộng khung (không thì tràn ngang).</summary>
        public readonly bool Wrap;

        /// <summary>Độ dày viền (đơn vị sân khấu); 0 là không viền.</summary>
        public readonly float Outline;

        /// <summary>Màu viền; null là đen.</summary>
        public readonly Color? Stroke;

        /// <summary>Màu chân chữ, chuyển dần từ <see cref="Color"/> ở đầu chữ; null là một màu.</summary>
        public readonly Color? Foot;

        /// <summary>Phông thay phông HUD; null là phông theo <see cref="Bold"/>.</summary>
        public readonly Font Font;

        public TextStyle(float size, Color color, bool bold, TextAnchor align = TextAnchor.MiddleLeft)
            : this(size, color, bold, align, false, 0, null, null, null) { }

        TextStyle(float size, Color color, bool bold, TextAnchor align, bool wrap, float outline, Color? stroke, Font font, Color? foot)
        {
            Size = size;
            Color = color;
            Bold = bold;
            Align = align;
            Wrap = wrap;
            Outline = outline;
            Stroke = stroke;
            Font = font;
            Foot = foot;
        }

        /// <summary>Chữ đậm (phông heading).</summary>
        public static TextStyle Heading(float size, Color color, TextAnchor align = TextAnchor.MiddleLeft) => new TextStyle(size, color, true, align);

        /// <summary>Chữ thường (phông body).</summary>
        public static TextStyle Body(float size, Color color, TextAnchor align = TextAnchor.MiddleLeft) => new TextStyle(size, color, false, align);

        public TextStyle Outlined(float width, Color? stroke = null) => new TextStyle(Size, Color, Bold, Align, Wrap, width, stroke, Font, Foot);
        public TextStyle Graded(Color foot) => new TextStyle(Size, Color, Bold, Align, Wrap, Outline, Stroke, Font, foot);
        public TextStyle Wrapped(bool wrap = true) => new TextStyle(Size, Color, Bold, Align, wrap, Outline, Stroke, Font, Foot);
        public TextStyle WithFont(Font font) => new TextStyle(Size, Color, Bold, Align, Wrap, Outline, Stroke, font, Foot);
        public TextStyle WithSize(float size) => new TextStyle(size, Color, Bold, Align, Wrap, Outline, Stroke, Font, Foot);
        public TextStyle WithColor(Color color) => new TextStyle(Size, color, Bold, Align, Wrap, Outline, Stroke, Font, Foot);
        public TextStyle WithAlign(TextAnchor align) => new TextStyle(Size, Color, Bold, align, Wrap, Outline, Stroke, Font, Foot);
    }
}
