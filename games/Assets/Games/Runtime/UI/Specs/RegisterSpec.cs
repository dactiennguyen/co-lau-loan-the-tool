using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#màn-đăng-ký-comgesqfxc-0x2bc8938-đo-code
    public static class RegisterSpec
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

        public const float DimAlpha = 0.4f;
        public const float PanelSlice = 1f / 1.2f;
        public static readonly Vector2 PanelOffset = new Vector2(0, 3);
        public static readonly Vector2 CornerSize = new Vector2(42, 42);
        public static readonly Rect AgreeBox = new Rect(0, 4, 27, 27);
        public const float AgreeTextX = 31;
        public const int SubmitFont = 19, MessageFont = 18;

        public const float FieldSlice = 1f / .48f;
        public static readonly Vector2 FieldPadding = new Vector2(11, 0);
        public const uint SelectionBlue = 0xA8CEFF;
        public const float SelectionAlpha = 192 / 255f;

        public static readonly Vector2 ChoiceArrowSize = new Vector2(45, 30);
        public static readonly Vector2 ChoiceArrowMargin = new Vector2(13, 0);
        public const float ChoiceCaptionLeft = 10, ChoiceCaptionRight = 52;
        public const float ChoiceListHeight = 285;
        public static readonly Vector2 ChoiceViewportMin = new Vector2(14, 12);
        public static readonly Vector2 ChoiceViewportMax = new Vector2(-30, -12);
        public const float ChoiceItemHeight = 44;
        public const float ChoiceItemTextLeft = 10;
        public static readonly Vector2 ChoiceScrollbarSize = new Vector2(15, 251);
        public static readonly Vector2 ChoiceScrollbarMargin = new Vector2(18, 0);

        public const int DefaultYearIndex = 30;
        public const string ArtResource = "GameRegister";
    }
}
