using Games.Core.Common;
using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/hud-windows.md#bản-đồ-thế-giới-đọc-lúc-chạy-3011
    public static class HudWorldMapSpec
    {
        public readonly struct Region
        {
            /// <summary>Dòng của vùng trong gói WorldMap (dòng = mã bản đồ − 1, như "M99" của game gốc): 17 vùng gốc là dòng
            /// 0–16, M30, M31, M33, M34 của bản làm lại là dòng 29, 30, 32, 33 (dòng 17–28 là Luyện Ngục, Hang Bạch Hổ, Rìa Hồng Giang và
            /// M26–M29, dòng 31 là M32 Chiến Trường Tranh Bá, đều không có ô).</summary>
            public readonly int Row;
            /// <summary>Khoá bảng chữ của tên vùng; tên hiện là <see cref="Name"/>.</summary>
            public readonly string NameKey;
            public readonly Rect Hit;
            public readonly Vector2 NameTop, LevelTop, LockTopLeft;

            public string Name => L.T(NameKey);

            public Region(int row, string nameKey, float x, float y, float w, float h, float nameX, float nameY, float levelX, float levelY, float lockX, float lockY)
            {
                Row = row;
                NameKey = nameKey;
                Hit = new Rect(x, y, w, h);
                NameTop = new Vector2(nameX, nameY);
                LevelTop = new Vector2(levelX, levelY);
                LockTopLeft = new Vector2(lockX, lockY);
            }
        }

        public static readonly Region[] Regions =
        {
            new Region(0, "worldmap.region.thanh_khe", 386, 445, 74, 60, 424, 496, 424, 521, 410, 458),
            new Region(1, "worldmap.region.van_son", 701, 420, 74, 60, 738, 472, 738, 497, 724, 433),
            new Region(2, "worldmap.region.co_phong", 209, 497, 77, 60, 247, 561, 247, 586, 234, 510),
            new Region(3, "worldmap.region.hong_giang", 746, 331, 77, 60, 785, 383, 785, 408, 771, 344),
            new Region(4, "worldmap.region.lac_coc", 506, 350, 77, 60, 545, 402, 545, 427, 531, 363),
            new Region(5, "worldmap.region.tan_trach", 598, 312, 77, 60, 636, 304, 638, 374, 622, 325),
            new Region(6, "worldmap.region.nguyet_dam", 655, 211, 77, 60, 694, 268, 733, 293, 680, 212),
            new Region(7, "worldmap.region.bach_nham", 437, 242, 77, 60, 475, 294, 475, 319, 462, 255),
            new Region(8, "worldmap.region.lam_linh", 310, 252, 77, 60, 348, 244, 348, 302, 334, 265),
            new Region(9, "worldmap.region.cuu_phong", 533, 185, 77, 60, 571, 237, 571, 262, 558, 199),
            new Region(10, "worldmap.region.tien_coc", 708, 120, 77, 60, 746, 112, 750, 91, 733, 133),
            new Region(11, "worldmap.region.tam_khe", 521, 110, 77, 60, 559, 150, 559, 175, 555, 105),
            new Region(12, "worldmap.region.phong_nguyen", 324, 125, 77, 60, 362, 177, 410, 202, 358, 120),
            new Region(13, "worldmap.region.huyen_ho", 233, 82, 77, 60, 271, 134, 271, 158, 267, 77),
            new Region(14, "worldmap.region.luyen_nguc", 250, 336, 77, 60, 288, 388, 288, 413, 284, 331),
            new Region(15, "worldmap.region.thien_mon", 742, 182, 77, 60, 818, 244, 830, 269, 790, 177),
            new Region(16, "worldmap.region.mau_son", 461, 48, 77, 60, 499, 76, 499, 101, 495, 43),
            // Bản làm lại (10/12): hai điểm vẽ thêm lên mm (design/map-art/ai/worldmap_m30_m31).
            new Region(29, "worldmap.region.tuyet_linh", 901, 50, 77, 60, 939, 112, 939, 137, 925, 63),
            new Region(30, "worldmap.region.hoa_diem_son", 932, 220, 77, 60, 970, 274, 970, 299, 956, 233),
            // Vạn Độc Trạch (M33) vẽ thêm dưới Hỏa Diệm Sơn, thấp hơn chữ cấp của ô đó (design/map-art/ai/worldmap_m33, chân hình
            // ở (955, 422)).
            new Region(32, "worldmap.region.van_doc_trach", 897, 364, 77, 60, 935, 418, 935, 443, 921, 377),
            // Bích Hải Đảo (M34) vẽ thay đảo cây xanh ở góc dưới phải, cách đặt như Vạn Độc Trạch (design/map-art/ai/worldmap_m34,
            // chân hình ở (972, 606)).
            new Region(33, "worldmap.region.bich_hai_dao", 914, 548, 77, 60, 952, 602, 952, 627, 938, 561),
        };

        public const int DefaultRegion = 0;

        public const string Map = "unclassified/mm";
        public const float MapW = 1080, MapH = 720;

        public const int BlurW = 33, BlurH = 22;
        public const uint BlurTint = Palette.Gray;

        public const float NameSize = 24, NameH = 26, NameOutline = 1.4f;
        public const uint NameSelected = Palette.Name.Red, NameNormal = Palette.White;

        public const float LevelSize = 14, LevelH = 14.9f;
        public const string LevelPrefix = "(Lv.", LevelSuffix = ")";
        public const int LevelHiddenMax = 1;
        public const uint LevelTooHigh = HudColorSpec.TownLocked, LevelReachable = Palette.Black;

        public const string Lock = "unclassified/lock";
        public const float LockW = 26, LockH = 31;

        public const string Hand = "unclassified/hand";
        public const float HandW = 22, HandH = 27;

        public const string Hero = "unclassified/map-hero";
        public const float HeroW = 40, HeroH = 46;
        public const float BobPeriod = 1.2f;

        public static string EnterLabel => L.T("worldmap.button.enter");
        public const string EnterUp = "ui/x1/btn_blue", EnterDown = "ui/x1/btn_blue_pressed", EnterDisabled = "ui/x1/btn_blue_disabled";
        public static readonly Vector4 EnterSlice = new Vector4(14, 14, 14, 14);
        public const float EnterW = 140, EnterH = 42, EnterBottom = 10, EnterFontSize = 16;
        public static readonly Rect Enter = new Rect(HudStageSpec.Width / 2 - EnterW / 2, HudStageSpec.Height - EnterBottom - EnterH, EnterW, EnterH);

        public const string Close = HudFrameSpec.Dialog.Close;
        public const float CloseSize = 36, CloseInset = 18;
        public static readonly Rect CloseRect = new Rect(HudStageSpec.Width - CloseSize - CloseInset, CloseInset, CloseSize, CloseSize);
    }
}
