using Games.Core.Specs;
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
        public Sprite sprite;
        public Color background = Color.white;
        public float pixelsPerUnitMultiplier = 1;
        public Color? border;
        public float height;

        public Font font;
        public int fontSize = UiKitSpec.Input.FontSize;
        public Color text = UiColor.Of(Palette.Black);
        public Color placeholder = Color.gray;
        public FontStyle placeholderStyle = FontStyle.Normal;
        public Vector2 padding = UiKitSpec.Input.Padding;
        public bool truncate;

        public Color caret = UiColor.Of(Palette.Black);
        public Color selection = UiKitSpec.Input.Selection;
        public Selectable.Transition transition = Selectable.Transition.ColorTint;
        public ColorBlock? colors;

        public InputStyle Clone() => (InputStyle)MemberwiseClone();

        public static InputStyle Default()
        {
            Theme t = UiKit.Theme;
            return new InputStyle
            {
                sprite = t.fieldSprite != null ? t.fieldSprite : UiKit.Rounded,
                background = t.field,
                border = t.fieldBorder,
                height = UiKitSpec.Input.DefaultHeight,
                text = t.text,
                placeholder = t.muted,
                placeholderStyle = FontStyle.Italic,
                caret = t.text,
                selection = new Color(t.primary.r, t.primary.g, t.primary.b, UiKitSpec.Input.DefaultSelectionAlpha),
            };
        }
    }
}
