namespace Games.Core.Specs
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
        }
    }
}
