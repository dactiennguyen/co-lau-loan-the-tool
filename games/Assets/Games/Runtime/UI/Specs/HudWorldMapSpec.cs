using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudhudpanelscs
    public static class HudWorldMapSpec
    {
        public static readonly (string name, float x, float y, float lx, float ly, int level)[] Towns =
        {
            ("Lam Linh", 347, 36.7f, 348, 88.9f, 120), ("Cửu Phong", 570, 30, 570.2f, 48.9f, 30), ("Thiên Môn", 818, 36.7f, 0, 0, -1),
            ("Bạch Nham", 474.7f, 86.7f, 474.7f, 106.7f, 50), ("Nguyệt Đàm", 693.6f, 61, 731.3f, 80, 100), ("Tân Trạch", 636, 96.7f, 637, 161, 110),
            ("Luyện Ngục", 287, 181, 287, 200, 30), ("Lạc Cốc", 543.6f, 194.4f, 543.6f, 214.4f, 40), ("Hồng Giang", 784.6f, 175.5f, 784.6f, 195.5f, 20),
            ("Thanh Khê", 423.6f, 287.8f, 0, 0, -1), ("Vân Sơn", 739, 264.4f, 739, 284.4f, 10), ("Cổ Phong", 247, 354.4f, 247, 373.3f, 130),
        };
        public const int DefaultTown = 9;
        public const string Hand = "unclassified/hand";
        public static readonly Rect HandRect = new Rect(0, 0, 22, 26);
        public const float HandDx = 1.6f, HandDy = 32, HandW = 22.5f, HandH = 27;
        public const float NameSize = 21, NameW = 160, NameH = 26, NameOutline = 1.4f;
        public const float LevelSize = 14, LevelW = 100, LevelH = 16;
        public static readonly Rect Enter = new Rect(464.7f, 449, 136.6f, 37.7f);
        public const string Close = "ui/x1/btn_close";
        public static readonly Rect CloseRect = new Rect(1015, 19, 33, 33);
    }
}
