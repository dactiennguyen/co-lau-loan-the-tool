using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#màn-tạo-nhân-vật-comgtsqbpb-0x3738864-đo-code
    public static class CharacterCreateSpec
    {
        public static readonly Vector2 PanelSize = new Vector2(316, 330) * HudStageSpec.Scale;
        public static readonly Vector2 PanelOffset = new Vector2(158, 0) * HudStageSpec.Scale;

        public const float PanelSlice = 1f / HudStageSpec.Scale;

        public static readonly Rect Title = new Rect(0, 9.5f * HudStageSpec.Scale, 316 * HudStageSpec.Scale, 19.9f * HudStageSpec.Scale);
        public static readonly Rect Close = new Rect(283 * HudStageSpec.Scale, 6 * HudStageSpec.Scale, 27 * HudStageSpec.Scale, 27 * HudStageSpec.Scale);
        public static readonly Rect Name = new Rect(20 * HudStageSpec.Scale, 54 * HudStageSpec.Scale, 276 * HudStageSpec.Scale, 40 * HudStageSpec.Scale);
        public const float NameSlice = 78f / (40 * HudStageSpec.Scale);
        public static readonly Rect FirstRow = new Rect(20 * HudStageSpec.Scale, 94 * HudStageSpec.Scale, 276 * HudStageSpec.Scale, 36 * HudStageSpec.Scale);
        public const float LabelWidth = 100 * HudStageSpec.Scale;

        public static readonly Vector2 ButtonSize = new Vector2(140, 42) * HudStageSpec.Scale;
        public const float ButtonBottom = 20 * HudStageSpec.Scale, ExitLeft = 10 * HudStageSpec.Scale;

        public static readonly Vector2 Arrow = new Vector2(28, 28) * HudStageSpec.Scale;
        public const float ArrowCenter = 15 * HudStageSpec.Scale, ArrowFrameSeconds = 0.08f;

        public static readonly Vector2 AgeBannerSize = new Vector2(246, 48) * HudStageSpec.Scale;

        public static readonly Vector2 StoneSize = new Vector2(147, 49) * HudStageSpec.Scale;
        public static readonly Vector2 StoneOffset = new Vector2(-166 + 147 / 2f, 250 - (307 + 49 / 2f)) * HudStageSpec.Scale;

        public static readonly Vector2 FeetOffset = new Vector2(-166 + 79.5f, 250 - 316) * HudStageSpec.Scale;

        public const float CharacterZoom = 0.5f * HudStageSpec.Scale;

        public const bool CharacterMirrored = true;

        public const int TitleFont = 22, LabelFont = 19, InputFont = 19, ButtonFont = 19;

        public static readonly Vector2 FallbackPreviewSize = new Vector2(380, 420);
        public static readonly Vector2 FallbackPreviewLift = new Vector2(0, 240);
        public const float TitleOutline = 1.5f;
        public static readonly Vector2 NamePadding = new Vector2(12, 2);
        public const float ButtonSlice = 1f / 1.2f;
        public const string ArtResource = "CharacterCreateArt";

        /// <summary>Màn tạo nhân vật khi dọc (stage units; docs/remake/portrait-mode.md). Chưa có ảnh máy: số lấy từ giả lập.</summary>
        public static class Portrait
        {
            // com.g.t.sqbp.layout 0x3741d04 (giả lập, sqo.g): bảng q (giữa khung p) setPosition(W/2, 76 + prefH/2) trục y lên →
            // đáy khung cách đáy màn 76 (= sqbp.b); ngang (W/2 + 158, H/2).
            public const float FormBottom = 76;
            // Cùng hàm: "Vào game" (W/2 − 12 − rộng, 20), "Thoát" (W/2 + 12, 20); ngang "Vào game" giữa, "Thoát" (10, 20).
            public const float ButtonGap = 12;
            // new sqda(Stage) (jadx, nhánh sqo.g && sqda.B != null): bệ đá (⌊(W − rộng bệ) / 2⌋, round(H − B.a()) − 40 − cao bệ),
            // B.a() = sqbp.a() 0x3741844 = p.prefH + 76 → đáy bệ cao hơn đỉnh khung 40.
            public const float StoneAboveForm = 40;
            /// <summary>Mép trái bệ đá (stage units).</summary>
            public static float StoneLeft(float stageW) => Mathf.Floor((stageW - StoneSize.x / HudStageSpec.Scale) / 2);
            /// <summary>Đáy bệ đá tính từ đáy màn (stage units).</summary>
            public static float StoneBottom => FormBottom + PanelSize.y / HudStageSpec.Scale + StoneAboveForm;
            // sqda.s() 0xa24a1c đặt nhân vật theo bệ (m) và cỡ bệ (j, k), không đọc cờ dọc: chân lệch bệ như bản ngang
            // (FeetOffset − mép trên trái bệ = (79,5, 9)).
            public static readonly Vector2 FeetFromStone = new Vector2(79.5f, 316 - 307);
            // sqda.c(sql) 0xa154f4: nền lobby0 vẽ bằng sql.a(Texture, W, H) 0x2584f00 (phủ kín giữ tỉ lệ, đặt giữa).
        }
    }
}
