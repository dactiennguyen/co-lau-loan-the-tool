namespace Games.Core.Specs
{
    // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi
    public static class SpawnSpec
    {
        public const int FirstState = 0;
        public const bool FirstFacingRight = true;
        public const int BattleState = 4, BattleStateAfter = 0;
        public const int JumpState = 5, JumpStateAfter = 6;

        // docs/app/events/06-map-mobs.md#âm-thanh-rơi-và-chạm-đất
        public static class Sound
        {
            public const string Fall = "move_fall", Land = "move_land", LandHeavy = "move_land_heavy";
            public const int FallAt = 13, FallCountPerTick = 1;
        }
    }
}
