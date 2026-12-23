using System.Collections.Generic;

namespace Games.Core.Map
{
    // docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển
    public static class PhysicsSpec
    {
        public const float Tick = 0.04f;
        public const int MaxTicksPerFrame = 2;
        public const float MaxFrameSeconds = 0.25f;
        public const int GravityUp = 1, GravityDown = 2;
        public const int FallStart = 1;
        public const int LandTicks = 1;

        public const int LevelStep = 10;
        public const int RunBase = 7, RunMax = 9;
        public const int JumpBase = 14, JumpMax = 16;

        public const float Width = 25, Height = 48;
        public const float Snap = 20f;
        public const float SurfaceEps = 0.01f;
        public const int HeadAi = -33, HeadProbeDrop = 30;
        public const int HeadProbe = HeadAi + HeadProbeDrop;
        public const float GroundInset = 7;
        public const int GroundProbe = 5;
        public const int BelowProbe = 8;
        /// <summary>
        /// Đeo cánh <b>đứng</b> trên nền mà giữ chỉ xuống chừng này tick (0,32 s) thì bay xuyên xuống qua nền (project đặt 05/12, game gốc
        /// không có: docs/app/events/06-map-mobs.md#cánh-xuyên-nền); chạm xuống ngắn vẫn đứng yên. Đang bay giữ chỉ xuống mà chạm nền thì
        /// xuyên ngay, không chờ (project đặt 06/12).
        /// </summary>
        public const int FlyPassHoldTicks = 8;

        public const int DirUp = 1, DirDown = 2, DirLeft = 4, DirRight = 8;
        public static readonly IReadOnlyList<int> FlyDirX = new int[] { 0, 0, 0, 0, -1, -1, -1, 0, 1, 1, 1 };
        public static readonly IReadOnlyList<int> FlyDirY = new int[] { 0, -1, 1, 0, 0, -1, 1, 0, 0, -1, 1 };

        // docs/app/events/06-map-mobs.md#cờ-phím
        public static class Keys
        {
            public const int Count = 4;
            public const int Up = 0, Down = 1, Left = 2, Right = 3;
            public static int Index(int code) => AttackSpec.Key.Up - code;
            public static int Opposite(int index) => index ^ 1;
        }

        // docs/app/events/06-map-mobs.md#chém-đệm
        public static class Buffer
        {
            public const int AttackTicks = 6;
            public const int JumpTicks = 6;
        }
    }
}
