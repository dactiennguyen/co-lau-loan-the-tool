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
        /// Lúc đang tải (<c>i()</c>): dưới chữ là thanh <c>ProgressBar(0, 100, 1)</c> rộng 360, cách trên 14; dưới thanh là chữ
        /// phần trăm căn giữa, cách trên 6 (<see cref="Percent"/>).
        /// </summary>
        public const float BarWidth = 360, BarTop = 14, PercentTop = 6;

        /// <summary>
        /// Kiểu ProgressBar duy nhất của skin <c>com.g.sqe</c> ("default-horizontal", 1.1.2 0x26916d0–0x26928b4):
        /// <list type="bullet">
        /// <item>background "scroll-h": NinePatch <c>ui/scroll_knob_h</c> lề 8/8/7/7, bọc bằng ảnh ×2 <c>scroll-e</c> 24 × 15
        /// (viên xanh đậm);</item>
        /// <item>knob và knobAfter "kscroll-h": <c>ui/scroll_track_h</c>, bọc bằng ảnh ×2 <c>scroll-d</c> 24 × 15, lề 8/8/7/7
        /// (viên xanh nhạt);</item>
        /// <item>knobBefore không có.</item>
        /// </list>
        /// Còn mở: lớp bọc <c>com.mh.q.sqk</c>/<c>sql</c> vẽ ảnh ×2 thế nào; ở đây dùng ảnh ×2 làm 9 mảnh lề 8/8/7/7.
        /// </summary>
        public const string BarBack = "unclassified/scroll-e", BarKnob = "unclassified/scroll-d";
        public const float BarLeft = 8, BarRight = 8, BarCapTop = 7, BarCapBottom = 7;

        /// <summary>Cỡ tối thiểu của mỗi ảnh thanh (không đặt minSize nên bằng cả ảnh): 24 × 15.</summary>
        public const float BarKnobWidth = 24, BarHeight = 15;

        /// <summary>
        /// Chữ phần trăm (<c>j()</c>): <c>lb-azuki-bd-24</c> màu <c>Color.ORANGE</c> của libGDX (1, 0.647, 0), căn giữa.
        /// </summary>
        public static readonly UnityEngine.Color Percent = new UnityEngine.Color(1f, 0xa5 / 255f, 0f);
    }
}
