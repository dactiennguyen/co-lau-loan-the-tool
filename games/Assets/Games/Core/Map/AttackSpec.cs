using System.Collections.Generic;

namespace Games.Core.Map
{
    // docs/app/events/06-map-mobs.md#tấn-công-nút-chém-trên-bản-đồ-game-112
    public static class AttackSpec
    {
        public const int State = 4;
        public const int Motion = 2;

        public const float BoxWidth = 39, BoxHeight = 48;
        public const float MobHitHeight = 30;

        // docs/app/events/06-map-mobs.md#tự-chọn-mục-tiêu
        public const float SelectRangeX = 80;
        public const float SelectRangeY = 30;
        public const float SwitchInset = 10;
        public const int SelectEvery = 4;
        public const int TickWrap = 10001;

        // docs/app/events/06-map-mobs.md#bỏ-chọn-tay-phím-hướng
        public static class Key
        {
            public const int Right = 96, Left = 97, Down = 98, Up = 99;
            public static readonly IReadOnlyList<int> DropManual = new int[] { 96, 97, 98, 99, 149, 150, 151, 152, 154, 156 };
        }

        public const int NpcPointLeft = 32, NpcPointUp = 48;

        // docs/app/events/06-map-mobs.md#nút-chém-khi-chọn-npc
        public const int ActReachX = 60, ActReachY = 40;

        // docs/app/events/06-map-mobs.md#đổi-mục-tiêu-người-chơi
        public static class Player
        {
            public const string Level = " lv", Hp = ": ", HpMax = "/", Thousands = ".";

            /// <summary>Chạm trúng người chơi (<c>sqis.g(II)</c> 0x1021a58, docs/app/player-menu-ui.md#chạm-bản-đồ):
            /// hộp va chạm 25 × 48 nới thêm 8 bên trái và 16 phía trên.</summary>
            public const float TapPadLeft = 8, TapPadTop = 16;
        }

        // docs/app/player-menu-ui.md#chạm-bản-đồ
        public static class Drop
        {
            /// <summary>Chạm trúng đồ rơi (<c>sqcp.a(x, y, A, B + d(5), C, D, d(10))</c> 0x1026d3c): hộp hòm hạ 7 rồi nới 15 mỗi phía
            /// (<c>d(5)</c> = 7, <c>d(10)</c> = 15 trên Android).</summary>
            public const int TapShift = 7, TapPad = 15;

            /// <summary>Tự đi tới hòm mà đứng một x quá ngần này tick thì dừng (<c>sqtz.a(I)</c> 0x19ed0c0, <c>sqtz.a</c> = 8).</summary>
            public const int WalkStuckTicks = 8;
        }
    }
}
