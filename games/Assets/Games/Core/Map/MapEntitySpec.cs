using Games.Core.Text;

namespace Games.Core.Map
{
    // docs/app/map-entities.md#còn-mở
    public static class MapEntitySpec
    {
        public const int Drop = 7;

        // docs/app/map-entities.md#npc-sqkv
        public static class Npc
        {
            public const int Box = 48;
            public const int NameGap = 20;
            public const int BubbleGap = 15, QuestBubbleGap = 10;
            public const int QuestGap = 10;
            public const int QuestWidth = 21, QuestHeight = 29;
            public const int QuestBlinkTicks = 20;
            public const int BottomLift = 16;
            public const int SheetDivisor = 2;
            public const int SelectHitWidth = 35, SelectHitHeight = 38;
        }

        // docs/app/map-entities.md
        public static class Portal
        {
            public const int Sheet = 9206;
            public const int NameGap = 64;
            public const int SignTextScale = 11;
            public const float SignTextUnit = 1 / 32f;
            public const int FacesLeft = 0, FacesRight = 1;
            public const int KeyReach = 10;

            /// <summary>
            /// Nút lệnh HUD khi đứng ở cổng (lệnh 101 trong hàm dựng <c>sqir</c>, docs/app/map-travel.md#hộp-chờ-và-nút-vào): bấm thì
            /// qua cổng như phím hướng, kể cả vòng xoáy (loại 1 chỉ vào được bằng nút này).
            /// </summary>
            public const int EnterCommand = 101;

            public static string EnterLabel => L.T("map.gate.enter");
        }
    }
}
