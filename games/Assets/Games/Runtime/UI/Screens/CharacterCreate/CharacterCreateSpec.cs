using UnityEngine;

namespace Games.UI
{
    public static partial class UiSpec
    {
        /// <summary>
        /// Màn tạo nhân vật, đo trong game 1.1.2 (lớp com.g.t.sqbp) bằng Frida: dựng màn, gọi layout() rồi đọc toạ độ từng
        /// phần tử (captures/cc1-2026-11-29/layout.out, ảnh create-screen-1.1.2.png). Stage của game cao 500 đơn vị
        /// (ExtendViewport), canvas ở đây cao 600, nên mọi số đo nhân <see cref="Scale"/> = 1,2. Toạ độ trong khung là
        /// (x, y, rộng, cao) tính từ góc trên-trái của khung; số trong ngoặc là số gốc của game.
        /// </summary>
        public static class CharacterCreate
        {
            public const float Scale = 600f / 500f;

            /// <summary>Khung form 316 × 330, tâm ở (692, 250) trên stage rộng 1068: lệch phải 158 so với giữa màn.</summary>
            public static readonly Vector2 PanelSize = new Vector2(316, 330) * Scale;
            public static readonly Vector2 PanelOffset = new Vector2(158, 0) * Scale;

            /// <summary>
            /// pixelsPerUnitMultiplier của khung: nền form là drawable skin "draw-bg-dlg-white" (com.g.t.sqbp.b 0x3738b8c) =
            /// NinePatchDrawable(com.d.sqk.X) = new NinePatch(ui/panel_dialog_white.png, 20, 20, 44, 20) (com.d.sqk.b 0x242598c),
            /// không đặt tỉ lệ: 1 điểm ảnh ảnh x1 = 1 đơn vị stage = 1,2 đơn vị canvas. Viền sprite trong Unity cũng là 20/20/44/20. [Đo code]
            /// </summary>
            public const float PanelSlice = 1f / Scale;

            /// <summary>Tiêu đề "Tạo Nhân Vật": nhãn của game rộng 111,8, cao 19,9, cách mép trên 9,5, căn giữa khung.</summary>
            public static readonly Rect Title = new Rect(0, 9.5f * Scale, 316 * Scale, 19.9f * Scale);
            /// <summary>Nút đóng 27 × 27 ở (283, 6).</summary>
            public static readonly Rect Close = new Rect(283 * Scale, 6 * Scale, 27 * Scale, 27 * Scale);
            /// <summary>Ô nhập tên 276 × 40 ở (20, 54), nền khung-12 (123 × 39, ảnh CDN gấp đôi 246 × 78) vẽ 1:1.</summary>
            public static readonly Rect Name = new Rect(20 * Scale, 54 * Scale, 276 * Scale, 40 * Scale);
            public const float NameSlice = 78f / (40 * Scale);
            /// <summary>Hàng đầu ở (20, 94), mỗi hàng 276 × 36, sát nhau; chữ rộng 100, bộ chọn rộng 176.</summary>
            public static readonly Rect FirstRow = new Rect(20 * Scale, 94 * Scale, 276 * Scale, 36 * Scale);
            public const float LabelWidth = 100 * Scale;

            /// <summary>Hai nút 140 × 42, cách mép dưới 20: "Vào game" giữa màn, "Thoát" cách mép trái 10.</summary>
            public static readonly Vector2 ButtonSize = new Vector2(140, 42) * Scale;
            public const float ButtonBottom = 20 * Scale, ExitLeft = 10 * Scale;

            /// <summary>
            /// Mũi tên của bộ chọn: ảnh động pointer_arrow (sqh.s, 28 × 28; dải 11 khung, đổi khung mỗi 0,08 giây theo
            /// hằng số của com.g.t.sqer), vẽ cỡ gốc giữa vùng bấm 30 rộng ở mỗi đầu bộ chọn: tâm cách mép 15, giữa hàng theo
            /// chiều dọc (sqer.layout 0x38a5268 / 0x38a5890 đặt vùng (0, 0, 30, h) và (w − 30, 0, 30, h); sqer.draw 0x38a90a8
            /// x = vùng.x + (vùng.w − 28) / 2). [Đo code]
            /// </summary>
            public static readonly Vector2 Arrow = new Vector2(28, 28) * Scale;
            public const float ArrowCenter = 15 * Scale, ArrowFrameSeconds = 0.08f;

            // Phần vẽ của màn com.mh.sqda (constructor là Java, đọc được; draw() là native, chặn lệnh vẽ bằng Frida):
            // nền lobby0 kéo phủ cả stage, dải 18+ ở góc trên-trái, bệ đá "stone" bên trái khung form, nhân vật đứng
            // trên bệ. Toạ độ của game tính từ góc trên-trái stage (kiểu J2ME); stage cao 500 nên giữa màn là y 250.

            /// <summary>Dải 18+ (ui/x1/age_banner, 492 × 96) vẽ ở (0, 0), cỡ 246 × 48.</summary>
            public static readonly Vector2 AgeBannerSize = new Vector2(246, 48) * Scale;

            /// <summary>
            /// Bệ đá "stone" (96 × 32 gốc, game vẽ 147 × 49) ở góc trên-trái (368, 307) trên stage 1068 × 500.
            /// Game tính x = (rộng stage − 135 − 147 − 50) / 2, tức mép trái luôn cách giữa màn 166 ở mọi tỉ lệ màn;
            /// y = (500 − 21 − 255) / 2 + 255 − 60 = 307.
            /// </summary>
            public static readonly Vector2 StoneSize = new Vector2(147, 49) * Scale;
            public static readonly Vector2 StoneOffset = new Vector2(-166 + 147 / 2f, 250 - (307 + 49 / 2f)) * Scale;

            /// <summary>
            /// Điểm chân nhân vật (giữa đáy khung thân 99000 ở bước đứng đầu), đo trong game 1.1.2 bằng Frida: com.mh.sqda.a(sqeq[] × 6)
            /// dựng nhân vật (sqci) với khung 168 × 162 thu ×0,5 thành 84 × 81, góc trên-trái ở (414, 234), lật ngang. Chân ở
            /// x = 414 + 84 − 101 × 0,5 = 447,5; y = 234 + 164 × 0,5 = 316 (docs/app/character-sprites.md#nền-bệ-đá-và-nhân-vật-commhsqda),
            /// tức 79,5 bên phải mép trái bệ (368). Chỉ đo ở stage rộng 1068; tính theo bệ để giữ khoảng cách ấy ở tỉ lệ màn khác.
            /// </summary>
            public static readonly Vector2 FeetOffset = new Vector2(-166 + 79.5f, 250 - 316) * Scale;

            /// <summary>
            /// Tấm nhân vật là bản ×2 (thư mục offline-a2 của game) và game vẽ mỗi lớp ở nửa cỡ: thân 82 × 158 điểm ảnh vẽ
            /// thành 41 × 79 đơn vị stage. Đo bằng Frida (sql.a(sqp, …, rộng/2, cao/2, …) cho thân, áo, kiếm).
            /// </summary>
            public const float CharacterZoom = 0.5f * Scale;

            /// <summary>Game vẽ mọi lớp với phép biến đổi 2 (lật ngang, như TRANS_MIRROR của J2ME): nhân vật quay sang phải.</summary>
            public const bool CharacterMirrored = true;

            public const int TitleFont = 22, LabelFont = 19, InputFont = 19, ButtonFont = 19;
        }
    }
}
