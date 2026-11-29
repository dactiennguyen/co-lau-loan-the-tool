using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Loại ô nhập của <see cref="UiKit.Input(string, Transform, string, InputKind, int, InputStyle)"/>.</summary>
    public enum InputKind
    {
        /// <summary>Chữ một dòng.</summary>
        Text,
        Password,
        /// <summary>Số nguyên, cho phép dấu trừ.</summary>
        Integer,
        /// <summary>Số thập phân.</summary>
        Decimal,
        /// <summary>Chỉ chữ số 0–9 (số điện thoại, mã), bàn phím số trên điện thoại.</summary>
        Digits,
        Email,
        /// <summary>Nhiều dòng, Enter xuống dòng (chat, thư).</summary>
        Multiline,
    }

    /// <summary>
    /// Cách vẽ một ô nhập: nền, chữ, gợi ý, con trỏ. <see cref="Default"/> theo <see cref="UiKit.Theme"/>;
    /// màn có hình riêng (đăng nhập, đăng ký) tạo style của nó rồi truyền vào <c>UiKit.Input</c>.
    /// </summary>
    public sealed class InputStyle
    {
        public Sprite sprite;
        public Color background = Color.white;
        public float pixelsPerUnitMultiplier = 1;
        /// <summary>Viền 1 px; null là không viền.</summary>
        public Color? border;
        /// <summary>Chiều cao trong layout (VerticalLayoutGroup); 0 là không đặt, dùng khi tự đặt vị trí.</summary>
        public float height;

        /// <summary>null là font chung <see cref="UiKit.Font"/>.</summary>
        public Font font;
        public int fontSize = 20;
        public Color text = Color.black;
        public Color placeholder = Color.gray;
        public FontStyle placeholderStyle = FontStyle.Normal;
        /// <summary>Khoảng cách chữ tới mép ô (trái/phải, trên/dưới).</summary>
        public Vector2 padding = new Vector2(16, 6);
        /// <summary>Cắt chữ thừa theo chiều dọc (font to hơn ô).</summary>
        public bool truncate;

        public Color caret = Color.black;
        public Color selection = new Color(0.3f, 0.5f, 0.9f, 0.3f);
        public Selectable.Transition transition = Selectable.Transition.ColorTint;
        /// <summary>null là giữ màu mặc định của Unity.</summary>
        public ColorBlock? colors;

        public InputStyle Clone() => (InputStyle)MemberwiseClone();

        /// <summary>Ô nhập theo bộ màu hiện tại (tối, viền mảnh, gợi ý in nghiêng).</summary>
        public static InputStyle Default()
        {
            Theme t = UiKit.Theme;
            return new InputStyle
            {
                sprite = t.fieldSprite != null ? t.fieldSprite : UiKit.Rounded,
                background = t.field,
                border = t.fieldBorder,
                height = 52,
                text = t.text,
                placeholder = t.muted,
                placeholderStyle = FontStyle.Italic,
                caret = t.text,
                selection = new Color(t.primary.r, t.primary.g, t.primary.b, 0.35f),
            };
        }
    }
}
