using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    public enum InputKind
    {
        Text,
        Password,
        Integer,
        Decimal,
        Digits,
        Email,
        Multiline,
    }

    public sealed class InputStyle
    {
        public Sprite Sprite;
        public Color Background = Color.white;
        public float PixelsPerUnitMultiplier = 1;
        public Color? Border;
        public float Height;

        public Font Font;
        public int FontSize = UiKitSpec.Input.FontSize;
        public Color Text = UiColor.Of(Palette.Black);
        public Color Placeholder = Color.gray;
        public FontStyle PlaceholderStyle = FontStyle.Normal;
        public Vector2 Padding = UiKitSpec.Input.Padding;
        public bool Truncate;

        public Color Caret = UiColor.Of(Palette.Black);
        public Color Selection = UiKitSpec.Input.Selection;
        public Selectable.Transition Transition = Selectable.Transition.ColorTint;
        public ColorBlock? Colors;

        public InputStyle Clone() => (InputStyle)MemberwiseClone();

        public static InputStyle Default()
        {
            Theme t = UiKit.Theme;
            return new InputStyle
            {
                Sprite = t.fieldSprite != null ? t.fieldSprite : UiKit.Rounded,
                Background = t.field,
                Border = t.fieldBorder,
                Height = UiKitSpec.Input.DefaultHeight,
                Text = t.text,
                Placeholder = t.muted,
                PlaceholderStyle = FontStyle.Italic,
                Caret = t.text,
                Selection = new Color(t.primary.r, t.primary.g, t.primary.b, UiKitSpec.Input.DefaultSelectionAlpha),
            };
        }
    }
}
