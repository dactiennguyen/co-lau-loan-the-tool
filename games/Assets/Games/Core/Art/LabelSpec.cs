using Games.Core.Common;

namespace Games.Core.Art
{
    // docs/app/character-sprites.md#tên-và-thẻ-sứ-quân-trên-đầu
    public static class LabelSpec
    {
        public const int IconSize = 20, IconGap = 4;
        public const int NameGap = 10;
        public const int FrameWidth = 84;
        public const int NameLineHeight = 17;
        public const int NameFontSize = 14;
        public const uint SelfNameColor = Palette.Opaque | Palette.Name.Cyan;
        public const uint OtherNameColor = Palette.Opaque | Palette.Name.White;
        public const uint TagColor = 0xFFFFD660;
        // Uy danh (project đặt, docs/app/character-sprites.md#uy-danh-trên-thẻ-remake): tên sứ quân và khung cờ màu GOLD của game
        // (Palette.Name.Gold), khung dày 2 đơn vị quanh ô cờ 20 × 20.
        public const uint HonorColor = Palette.Opaque | Palette.Name.Gold;
        public const int HonorFrame = 2;
        public const uint ShadowColor = 0xBF000000;
        // Danh hiệu trên đầu (docs/app/character-sprites.md#danh-hiệu-trên-đầu, sqls.a 0x12bcca0 [Đo code]): hình .fx của món danh hiệu
        // (graphic 9400…9415), động tác 0, vẽ ở (cx, đỉnh hàng thẻ − 2) căn 33 (giữa ngang + đáy), nửa cỡ tấm; bước =
        // Ticks[(tick / hold + mã nhân vật) % số bước].
        public const int TitleGap = 2, TitleAction = 0, TitleDivisor = 2;
        /// <summary>Thu hình danh hiệu so với nửa cỡ tấm của game gốc, chân giữ nguyên chỗ [chủ game 16/12]: tấm của bản làm lại cao hơn tấm gốc.</summary>
        public const float TitleScale = 0.85f;
    }
}
