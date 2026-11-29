using UnityEngine;

namespace Games.UI
{
    public static partial class UiSpec
    {
        // Game viewport 2306×1080, excluding the 94-pixel Android inset. Canvas height is 600.
        public static class Register
        {
            public static readonly Vector2 PanelSize = new Vector2(686, 430);
            public static readonly Rect Title = new Rect(201, -7, 284, 48);
            public static readonly Rect Close = new Rect(644, 0, 42, 42);
            public static readonly Rect Username = new Rect(36, 64, 301, 48);
            public static readonly Rect FullName = new Rect(349, 64, 301, 48);
            public static readonly Rect Password = new Rect(36, 119, 301, 48);
            public static readonly Rect Confirm = new Rect(349, 119, 301, 48);
            public static readonly Rect BirthLabel = new Rect(36, 167, 250, 36);
            public static readonly Rect BirthDay = new Rect(36, 203, 201, 48);
            public static readonly Rect BirthMonth = new Rect(242, 203, 202, 48);
            public static readonly Rect BirthYear = new Rect(449, 203, 201, 48);
            public static readonly Rect Phone = new Rect(36, 258, 614, 48);
            public static readonly Rect Agreement = new Rect(36, 314, 614, 35);
            public static readonly Rect RegisterButton = new Rect(259, 357, 168, 50);
            public static readonly Rect Message = new Rect(12, 435, 662, 38);
            public const int InputFont = 19;
        }
    }
}
