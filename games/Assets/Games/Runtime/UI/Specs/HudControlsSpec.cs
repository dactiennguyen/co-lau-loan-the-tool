using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudcontrolscs
    public static class HudControlsSpec
    {
        // docs/app/code-sources.md#runtimeuiscreensworldhudhudcontrolscs
        public static class Stick
        {
            public const float CenterX = 198.5f, CenterY = 378, Size = 175;
            public const float AreaW = 449, AreaH = 250, AreaY = 250;
            public const string Ring = "ui/x1/joystick_ring", Knob = "ui/x1/joystick_knob";
            public const float KnobTravel = 40;
        }

        // docs/app/code-sources.md#runtimeuiscreensworldhudhudcontrolscs
        public static class Pad
        {
            public const float Size = 56;
            public const string KeyPrefix = "unclassified/a0";
            public const int PressedOffset = 5;
            public const int Up = 0, Left = 1, Right = 2, Down = 3;
            public static readonly Vector2 UpCenter = new Vector2(199, 378);
            public static readonly Vector2 LeftCenter = new Vector2(132.6f, 444.5f);
            public static readonly Vector2 RightCenter = new Vector2(264.6f, 444.5f);
            public static readonly Vector2 DownCenter = new Vector2(199, 444.5f);
        }

        public const string Jump = "ui/btn_jump", JumpDown = "ui/btn_jump_down";
        public static readonly Rect JumpRect = new Rect(862, 299, 72, 72);
        public const string Target = "unclassified/a10", TargetDown = "unclassified/a11";
        public static readonly Rect TargetRect = new Rect(968, 336, 44, 44);
        public const string Attack = "unclassified/a04", AttackDown = "unclassified/a09";
        public static readonly Rect AttackRect = new Rect(863, 380, 100, 100);
    }
}
