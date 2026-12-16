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
        public const float HeightSpread = 34, HeightGain = 1.28f, WidthBase = 10, WidthSpread = 8;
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

        // Người đứng trong khung: tâm và bán kính theo góc (30 hướng, từ phải đi xuống)
        public const float BodyX = 103, BodyY = 75;
        public static readonly IReadOnlyList<float> SlashBodyShift = new float[] { -18, -38, -41, -20 };
        public static readonly IReadOnlyList<float> BodyRing = new float[]
        {
            39, 37, 49, 77, 84, 82, 85, 87, 87, 87, 81, 70, 52, 45, 39, 44, 54, 59, 66, 81, 83, 87, 91, 93, 85, 69, 64, 60, 53, 46,
        };
        /// <summary>Đeo cánh: vòng nửa trên rộng thêm cho tia không chìm vào cánh.</summary>
        public const float WingRing = 1.22f;

        // Tia sét
        public const int BoltSeed = 8, BoltShapes = 3;
        public const int StormSparks = 66, FewSparks = 22;
        public static readonly IReadOnlyList<float> IdleBeats = new float[] { 0.04f, 0.28f, 0.5f, 0.76f, 1.04f, 1.32f, 1.6f, 1.82f, 2.08f };
        public static readonly IReadOnlyList<int> IdleBeatBolts = new int[] { 4, 4, 5, 4, 4, 4, 4, 4, 5 };
        public static readonly IReadOnlyList<float> IdleBeatSize = new float[] { 1, 0.9f, 1.1f, 0.9f, 1, 0.9f, 1, 0.9f, 1.1f };
        public static readonly IReadOnlyList<float> SlashBeats = new float[] { 0.06f, 0.17f, 0.31f };
        public static readonly IReadOnlyList<int> SlashBeatBolts = new int[] { 8, 6, 5 };
        public static readonly IReadOnlyList<float> SlashBeatSize = new float[] { 1.4f, 1.3f, 1.1f };
        public const int FewSlashBolts = 3;
        public const float BoltScale = 0.9f, MainBolt = 0.7f, AlongShare = 0.45f;
    }
}
