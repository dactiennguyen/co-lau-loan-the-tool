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
            /// pixelsPerUnitMultiplier của khung panel_dialog_white (9 mảnh): đo trên ảnh chụp, thanh tiêu đề của game cao
            /// 34 đơn vị (73 điểm ảnh ở màn 1080), viền trái 9 đơn vị.
            /// </summary>
            public const float PanelSlice = 0.82f;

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
            /// hằng số của com.g.t.sqer). Đo trên ảnh chụp: tâm cách mép phải hàng 18 đơn vị, giữa hàng theo chiều dọc.
            /// </summary>
            public static readonly Vector2 Arrow = new Vector2(28, 28) * Scale;
            public const float ArrowCenterFromRight = 18 * Scale, ArrowFrameSeconds = 0.08f;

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
            /// Điểm chân nhân vật: giữa bệ, lún vào lớp cỏ 8 đơn vị. Ước lượng: game chỉ vẽ nhân vật khi có dữ liệu s2c/8,
            /// nên chưa chặn được lệnh vẽ của nó.
            /// </summary>
            public static readonly Vector2 FeetOffset = new Vector2(-166 + 147 / 2f, 250 - (307 + 8)) * Scale;

            /// <summary>
            /// Một điểm ảnh của tấm nhân vật = một đơn vị stage, như nhân vật trên bản đồ (đo trên ảnh chụp trong game:
            /// cao khoảng 95 đơn vị cho khoảng 100 điểm ảnh).
            /// </summary>
            public const float CharacterZoom = 1 * Scale;

            public const int TitleFont = 22, LabelFont = 19, InputFont = 19, ButtonFont = 19;
        }
    }
}
