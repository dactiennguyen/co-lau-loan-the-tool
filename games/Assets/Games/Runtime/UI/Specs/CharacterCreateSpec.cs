using UnityEngine;
using LookSpec = Games.UI.Specs.HudProfileSpec.Look;
using SwatchSpec = Games.UI.Specs.HudProfileSpec.Look.Swatch;

namespace Games.UI.Specs
{
    // games/README.md#các-màn-hình-hiện-có: màn Tạo nhân vật dựng theo cửa sổ Ngoại hình (khung, hàng mũi tên và ô màu của
    // HudProfileSpec.Look), không theo bố cục màn tạo của game gốc. Đơn vị sân khấu, trừ AgeBannerSize.
    public static class CharacterCreateSpec
    {
        public const string ArtResource = "CharacterCreateArt";

        /// <summary>Dải 18+ ở góc trên trái (đơn vị canvas).</summary>
        public static readonly Vector2 AgeBannerSize = new Vector2(246, 48) * HudStageSpec.Scale;

        /// <summary>Hình xem trước phóng so với cỡ bản đồ, to hơn cửa sổ Ngoại hình vì đây là lúc chọn mặt và tóc lần đầu.</summary>
        public const float PreviewZoom = 1.6f;
        /// <summary>Tỉ lệ vẽ nhân vật: cỡ bản đồ 0,5 nhân <see cref="PreviewZoom"/>.</summary>
        public const float CharacterScale = 0.5f * PreviewZoom;
        public static readonly Vector2 PedestalSize = new Vector2(96, 32) * PreviewZoom;
        /// <summary>Chân nhân vật dưới đỉnh bệ, và dưới tâm ô hình (người cao hơn phần bệ nằm dưới chân, nên chân thấp hơn tâm).</summary>
        public const float FeetBelowPedestalTop = 5 * PreviewZoom, FeetBelowCenter = 42;
        public const float PreviewW = 200, PortraitPreviewH = 190, PreviewGap = 12;

        /// <summary>Điểm chân nhân vật trong ô hình.</summary>
        public static Vector2 FeetIn(Rect preview) => new Vector2(preview.x + preview.width / 2, preview.y + preview.height / 2 + FeetBelowCenter);

        /// <summary>Bệ đá trong ô hình: giữa theo chiều ngang, đỉnh bệ trên chân <see cref="FeetBelowPedestalTop"/>.</summary>
        public static Rect PedestalIn(Rect preview)
        {
            Vector2 feet = FeetIn(preview);
            return new Rect(feet.x - PedestalSize.x / 2, feet.y - FeetBelowPedestalTop, PedestalSize.x, PedestalSize.y);
        }

        public const float Top = 48, NameH = 38, RuleGap = 2, RuleH = 16, RuleSize = 13, RowGap = 4, ButtonGapY = 10, BottomPad = 14;
        /// <summary>Khung cách dải 18+ ít nhất chừng này.</summary>
        public const float BannerGap = 2;

        static float BannerW => AgeBannerSize.x / HudStageSpec.Scale;
        static float BannerH => AgeBannerSize.y / HudStageSpec.Scale;

        /// <summary>
        /// Chỗ đặt khung (ô của <see cref="HudProfileSpec.Box"/>): giữa màn như cửa sổ HUD. Màn không đủ rộng để dải 18+ ở góc trên
        /// trái nằm cạnh khung thì khung lùi xuống dưới dải, không đè lên dải.
        /// </summary>
        public static Rect Box(Plan plan, (int w, int h) stage, bool portrait)
        {
            Rect box = HudProfileSpec.Box(plan.W, plan.H, stage, portrait);
            // Đỉnh khung trên sân khấu thật: ô khi ngang viết theo khung thiết kế cao 500 đặt giữa màn, sân khấu có thể cao hơn (màn 4:3).
            float top = portrait ? box.y : (stage.h - plan.H) / 2f;
            float lower = BannerH + BannerGap - top;
            if ((stage.w - plan.W) / 2f < BannerW && lower > 0) box.y += lower;
            return box;
        }

        /// <summary>Icon hệ đứng sát bên trái tên hệ trong hàng Hệ.</summary>
        public const float ElementIcon = 20, ElementIconGap = 4;

        /// <summary>Ô icon hệ trong hàng Hệ rộng <paramref name="rowW"/>: tên hệ rộng <paramref name="textW"/> nằm giữa phần bên phải nhãn,
        /// icon ngay bên trái chữ.</summary>
        public static Rect ElementIconIn(float rowW, float textW)
        {
            float center = LookSpec.LabelW + (rowW - LookSpec.LabelW) / 2;
            return new Rect(center - textW / 2 - ElementIconGap - ElementIcon, (LookSpec.RowH - ElementIcon) / 2, ElementIcon, ElementIcon);
        }

        /// <summary>
        /// Bố cục của khung: ngang hình bên trái, ô tên và sáu hàng bên phải; dọc ô tên ở trên cùng (bàn phím ảo không che), hình ở
        /// giữa, sáu hàng bên dưới. Màu tóc nằm ngay dưới Kiểu tóc, Màu da ngay dưới Khuôn mặt.
        /// </summary>
        public readonly struct Plan
        {
            public readonly float W, H, ButtonY;
            public readonly Rect Name, Rule, Preview, Gender, Element, Hair, HairColor, Face, Skin;

            public Plan(bool portrait)
            {
                float pad = portrait ? 20 : 24;
                W = portrait ? 440 : 640;
                float content = W - 2 * pad;
                float x = portrait ? pad : pad + PreviewW + PreviewGap;
                float w = portrait ? content : content - PreviewW - PreviewGap;
                Name = new Rect(x, Top, w, NameH);
                Rule = new Rect(x, Name.yMax + RuleGap, w, RuleH);
                float y = Rule.yMax + RowGap;
                Rect preview = new Rect(pad, Top, PreviewW, 0);
                if (portrait)
                {
                    preview = new Rect((W - PreviewW) / 2, y, PreviewW, PortraitPreviewH);
                    y = preview.yMax + RowGap;
                }
                Gender = new Rect(x, y, w, LookSpec.RowH);
                Element = new Rect(x, Gender.yMax + RowGap, w, LookSpec.RowH);
                Hair = new Rect(x, Element.yMax + RowGap, w, LookSpec.RowH);
                HairColor = new Rect(x, Hair.yMax + LookSpec.SwatchGap, w, SwatchSpec.Pitch);
                Face = new Rect(x, HairColor.yMax + RowGap, w, LookSpec.RowH);
                Skin = new Rect(x, Face.yMax + LookSpec.SwatchGap, w, SwatchSpec.Pitch);
                // Ngang: ô hình cao bằng cả cột bên phải.
                if (!portrait) preview.height = Skin.yMax - Top;
                Preview = preview;
                ButtonY = Skin.yMax + ButtonGapY;
                H = ButtonY + HudProfileSpec.ButtonH + BottomPad;
            }
        }
    }
}
