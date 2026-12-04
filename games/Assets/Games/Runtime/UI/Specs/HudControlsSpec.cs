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

        // docs/remake/portrait-mode.md#nút-trên-bản-đồ: nhánh dọc của com.g.t.sqag.a(float w, float h, boolean dọc)
        // (1.1.2 0x36a468c). R = Action-lift của sqag (m = 60, n = 889): R = max(0, round(h·60/889) − 60).
        // Toạ độ y tính từ đáy stage lên. Đo bằng Frida trên máy 1080×2307 (stage 500×1068, R = 12): nút đánh 368,896 100×100,
        // nhảy 288,910 72×72, đổi 424,844 44×44, vùng joystick v.sqcu 0,796 280×272: khớp từng số.
        public static class Portrait
        {
            public const float AttackRight = 32, AttackBottom = 60;          // x = W − 32 − 100 (0x36a6d08), y = 60 + R (0x36a6d24)
            public const float JumpGap = 8, JumpDy = 14;                     // x = đánh.x − 72 − 8, y = đánh.y + 14 (0x36a813c)
            public const float TargetRight = 32, TargetGap = 8;              // x = W − 32 − 44 (0x36a8490), y = đánh.y + 100 + 8 (0x36a87d4)
            public const float StickSize = 140;                              // sqct.a(140) (0x36a8d40); ngang 175
            public const float StickCenterX = 102, StickCenterUp = 66 + 70;  // sqct.a(…, 102.0, R + 66 + 70) (0x36aa41c, 0x36aa2a4)
            public const float AreaGap = 8, AreaBaseH = 260;                 // vùng: rộng = nhảy.x − 8 (0x36a9d08); cao 260 + R (sqag.i = 260)
            public const float KnobTravel = 0.3f * StickSize, DeadZone = 0.06f * StickSize;
            public const float FloatBeyond = 1.8f * KnobTravel, FloatHalf = StickSize / 2;

            public static int Lift(int stageH) => System.Math.Max(0,
                (int)System.Math.Floor((double)(stageH * (float)Action.PortraitPer / Action.PortraitHeight) + Action.Round) - Action.PortraitFrom);

            /// <summary>Ô của nút đánh, nhảy, đổi mục tiêu theo khung dọc (x từ trái, y từ trên, khung thiết kế 500×1068).</summary>
            public static (Rect attack, Rect jump, Rect target) Buttons(float designW, float designH, int stageH)
            {
                int r = Lift(stageH);
                float ax = designW - AttackRight - AttackRect.width, ay = AttackBottom + r;
                float jx = ax - JumpGap - JumpRect.width, jy = ay + JumpDy;
                float tx = designW - TargetRight - TargetRect.width, ty = ay + AttackRect.height + TargetGap;
                Rect Top(float x, float yUp, Rect size) => new Rect(x, designH - yUp - size.height, size.width, size.height);
                return (Top(ax, ay, AttackRect), Top(jx, jy, JumpRect), Top(tx, ty, TargetRect));
            }

            public static float AreaHeight(int stageH) => AreaBaseH + Lift(stageH);
            public static float CenterUp(int stageH) => StickCenterUp + Lift(stageH);

            // docs/remake/portrait-mode.md#bàn-phím-4-nút: sqag.a(FFZ) 0x36a468c đặt (O, P) rồi moveBy bốn nút F, G, H, I và hai ô chéo
            // J, K theo phần đổi so với (O, P) cũ (giả lập 03/12): ngang (0, 8), dọc (−73, 40 + R), O không theo W (500, 560, 600 đều −73).
            // Pad ở trên đã gồm (0, 8) của bản ngang, nên khi dọc dời thêm (−73, 40 + R − 8), y lên.
            public const float PadO = -73, PadP = 40, LandscapePadP = 8;

            public static Vector2 PadShift(int stageH) => new Vector2(PadO, PadP + Lift(stageH) - LandscapePadP);
        }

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
