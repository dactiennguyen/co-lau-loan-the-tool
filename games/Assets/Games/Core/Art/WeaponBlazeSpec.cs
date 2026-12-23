using System.Collections.Generic;

namespace Games.Core.Art
{
    /// <summary>Số đo hiệu ứng vũ khí +17…+20 (bản làm lại, game gốc không có). Đơn vị: điểm ảnh tấm nhân vật, giây.
    /// docs/app/character-sprites.md#vũ-khí-17-20</summary>
    public static class WeaponBlazeSpec
    {
        public const int FirstLevel = 17;

        /// <summary>Một vòng lửa, tia lúc đứng: 60 tick.</summary>
        public const int LoopTicks = 60;
        public const float TickSeconds = 0.04f, LoopSeconds = LoopTicks * TickSeconds;

        // Lưỡi lửa
        public const int MinTongues = 13, MaxTongues = 27, TongueSeed = 3, RootSamples = 9;
        public const float TonguesPerSpan = 27f / 190f;
        public static readonly IReadOnlyList<float> TongueHeights = new float[] { 82, 46, 62 };
        public const float HeightSpread = 34, HeightGain = 0.76f, WidthBase = 8, WidthSpread = 6;
        public const float FullLength = 197, LengthPower = 0.55f, MinSize = 0.6f;

        // Chém: thời gian tính từ lúc giơ tay (bước 0 của động tác chém)
        public const int RaiseTicks = 2, StepTicks = 2;
        public const float SlashSeconds = 0.9f;
        public const float FierceDecay = 3.2f, FierceFadeFrom = 1.2f, FierceFadeTo = 2.2f;

        // Vầng chém
        public const float CrescentFrom = 0.06f, CrescentTo = 0.56f, CrescentHeight = 321, CrescentTurn = 13, CrescentPivotX = 0.436f;
        public const float CrescentX = -62, CrescentY = 62, CrescentTravel = 46, CrescentGrow = 0.1f;
        public const float HandX = 62, HandY = 140;

        // Chớp lúc vũ khí tới đích
        public const float ImpactFrom = 0.12f, ImpactSeconds = 0.24f, ImpactX = -122, ImpactY = 160;

        // Vệt sáng chạy dọc vũ khí
        public const float BandSeconds = 1.2f, BandSpan = 1.7f, BandStart = -0.35f, BandWidth = 0.075f;

        // Sét quanh người (+19, +20): mảnh cắt sẵn ở vfx/plus20/bolts.png (design/gear-art/plus20/bolts.py), cột = đoạn viền
        // kiếm, hàng = khung; ô rộng BoltPieceWidth, cao BoltPieceHeight, hàng trên cùng nằm BoltInside điểm ảnh trong mép.
        public const int BoltWindows = 5, BoltFrames = 12, BoltPieceWidth = 114, BoltPieceHeight = 49, BoltInside = -9;
        /// <summary>Mỗi khung sét dài 2 tick (12,5 khung/giây, như sét trên kiếm).</summary>
        public const int BoltFrameTicks = 2;
        /// <summary>Số chỗ có sét quanh viền: +19, +20; đeo cánh thì viền dài hơn nên nhiều chỗ hơn.</summary>
        public const int BoltSlotsSparks = 5, BoltSlotsStorm = 9, BoltSlotsSparksWinged = 7, BoltSlotsStormWinged = 13;
        /// <summary>Cỡ mảnh to và nhỏ (mảnh vừa ở giữa); chu kỳ và số khung sáng, lần lượt theo chỗ.</summary>
        public const float BoltBig = 1.05f, BoltSmall = 0.65f;
        public static readonly IReadOnlyList<int> BoltPeriods = new[] { 8, 7, 6 }, BoltLit = new[] { 6, 5, 5 };
        /// <summary>Lệch chỗ cố định (phần vòng viền) và nhích chỗ mỗi lần sáng lại.</summary>
        public const float BoltSpotSpread = 0.02f, BoltDrift = 0.012f;
        /// <summary>Dây cung một mảnh cỡ 1 (điểm ảnh tấm, đo dọc viền); mép trong cách dây cung bằng phần này của chỗ lồi nhất.</summary>
        public const float BoltSpan = 62.64f, BoltLift = 0.75f;
        /// <summary>Viền người: lấp khe lõm hẹp hơn đĩa bán kính này, làm trơn Gauss độ lệch này (điểm ảnh tấm).</summary>
        public const int OutlineClose = 12;
        public const float OutlineSmooth = 5;
    }
}
