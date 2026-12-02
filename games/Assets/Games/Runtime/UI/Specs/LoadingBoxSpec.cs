namespace Games.UI.Specs
{
    /// <summary>
    /// Khung tải giữa màn của <c>com.d.sqa</c> (màn tải của game gốc, docs/app/loading-screen.md), tách ra dùng lại
    /// (<see cref="UiLoadingBox"/>). Đơn vị stage 1068 × 500 (<see cref="HudStageSpec"/>).
    /// </summary>
    public static class LoadingBoxSpec
    {
        /// <summary>Nền khung: NinePatch <c>com.d.sqk.aA</c> = <c>ui/dim_overlay.png</c>, lề 4/4/4/4 (<c>sqk.b</c> 0x24340a8–0x2434f28).</summary>
        public const string Box = "ui/x1/dim_overlay";
        public const float BoxBorder = 4;

        /// <summary><c>table.pad(18)</c> (hằng <c>sqa.o = 18f</c>, <c>h()</c> 0x23e1924).</summary>
        public const float Pad = 18;

        /// <summary>Ô chữ trạng thái <c>width(560)</c> (<c>h()</c> 0x23e2358), căn giữa, tự xuống dòng.</summary>
        public const float LabelWidth = 560;

        /// <summary>
        /// Chữ <c>lb-azuki-bd-24</c> (azukibd24: trắng viền đen). Cỡ, cao dòng và viền như tên vùng ở Bản đồ thế giới
        /// (<see cref="HudWorldMapSpec.NameSize"/>, cùng kiểu chữ).
        /// </summary>
        public const float LabelSize = HudWorldMapSpec.NameSize, LabelLine = HudWorldMapSpec.NameH, LabelOutline = HudWorldMapSpec.NameOutline;

        /// <summary>
        /// Lúc đang tải (<c>i()</c> 0x23e2d90), chưa dựng: thanh <c>ProgressBar(0, 100, 1)</c> kiểu mặc định của skin rộng 360,
        /// cách trên 14; dưới là chữ phần trăm <c>lb-azuki-bd-24</c> màu <c>Color.ORANGE</c>, căn giữa, cách trên 6, dạng
        /// <c>"NN%  (…)"</c> (<c>j()</c>). Còn mở: ảnh của kiểu ProgressBar mặc định trong skin <c>com.g.sqe</c>.
        /// </summary>
        public const float BarWidth = 360, BarTop = 14, PercentTop = 6;
    }
}
