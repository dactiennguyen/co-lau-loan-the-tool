namespace Games.Core.Specs
{
    // docs/app/events/06-map-mobs.md#tấn-công-nút-chém-trên-bản-đồ-game-112
    public static class AttackSpec
    {
        public const int State = 4;
        public const int Motion = 2;

        public const float BoxWidth = 39, BoxHeight = 48;
        public const float MobHitRight = 3, MobHitLeft = 15, MobHitHeight = 30;

        public const float SelectRangeX = 60;
        public const float SelectRangeY = 30;
        public const float DeselectAfter = 96;
        public const float SwitchInset = 10;

        public const int NpcPointLeft = 32, NpcPointUp = 48;

        // docs/app/events/06-map-mobs.md#đổi-mục-tiêu-người-chơi
        public static class Player
        {
            public const string Level = " lv", Hp = ": ", HpMax = "/", Thousands = ".";
        }
    }
}
