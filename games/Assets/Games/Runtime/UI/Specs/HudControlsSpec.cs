using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudcontrolscs
    public static class HudControlsSpec
    {
        // docs/app/events/06-map-mobs.md#joystick
        public static class Stick
        {
            public const float CenterX = 199, CenterY = 378, Size = 175;
            public const float AreaInset = 85, AreaH = 250, AreaY = 250;
            public const string Ring = "ui/x1/joystick_ring", Knob = "ui/x1/joystick_knob";
            public const float KnobTravel = 0.3f * Size, DeadZone = 0.06f * Size;
            public const float FloatBeyond = 1.8f * KnobTravel, FloatHalf = Size / 2;
            public const float RestUp = HudStageSpec.Height - CenterY;
            public const long TapMs = 250;
            public const float AreaShare = 0.5f;

            public static float AreaWidth(float stageWidth) => stageWidth / 2 - AreaInset;

            public static float AreaHeight(float stageHeight) => stageHeight * AreaShare;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudcontrolscs
        public static class Pad
        {
            public const float Size = 56;
            public const string KeyPrefix = "unclassified/a0";
            public const int PressedOffset = 5;
            public const int Up = 0, Left = 1, Right = 2, Down = 3;
            public static readonly Vector2 UpCenter = new Vector2(199, 378);
            public static readonly Vector2 LeftCenter = new Vector2(133, 444);
            public static readonly Vector2 RightCenter = new Vector2(265, 444);
            public static readonly Vector2 DownCenter = new Vector2(199, 444);
            public static readonly Rect UpLeft = new Rect(105, 350, 66, 66);
            public static readonly Rect UpRight = new Rect(227, 350, 66, 66);
        }

        public const string Jump = "ui/btn_jump", JumpDown = "ui/btn_jump_down";
        public static readonly Rect JumpRect = new Rect(862, 299, 72, 72);
        public const string Target = "unclassified/a10", TargetDown = "unclassified/a11";
        public static readonly Rect TargetRect = new Rect(968, 336, 44, 44);
        public const string Attack = "unclassified/a04", AttackDown = "unclassified/a09";
        public static readonly Rect AttackRect = new Rect(863, 380, 100, 100);

        // docs/app/battle-ui.md#nút-lệnh-của-hud-comgtsqag
        public static class Action
        {
            public const int W = 140, H = 42, Bottom = 20, PortraitBottom = 272;
            public const int PortraitPer = 60, PortraitHeight = 889, PortraitFrom = 60;
            public const float Half = 0.5f, Round = 0.5f;
            public const float Slice = 14, FontSize = 16, PressDrop = 2;
            public const string Up = "ui/x1/btn_blue", Down = "ui/x1/btn_blue_pressed";
        }
    }
}
