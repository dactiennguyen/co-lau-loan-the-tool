namespace Games.Dev
{
    // docs/app/events/05-battle.md#bàn-chơi
    public static class OfflineBattleSpec
    {
        public const int PlayerHp = 130, MobHp = 202;
        public const int ManaMax = 100, PowerMax = 100;
        public const int PlayerSword = 10, MobSword = 5;
        public const int HeartHeal = 2, YinYangMana = 2, PeachPower = 5;
        public const int PowerMultiplier = 2;
        public const int StartTicks = 62;
        public const int TurnTicks = 25;
        public const int TimeoutMs = 34000;
        public const string Uuid = "offline";
        public const int SkillArg = -1;

        public static class TestBuff
        {
            public const bool On = true;
            public const int ManaFactor = 10, PowerFactor = 5;
        }

        // docs/app/events/12-skills-items.md#c2s-44
        public static class Items
        {
            public static readonly int[] Slots = { 3, 4 }, Ids = { 0, 1 }, Counts = { 4, 2 };
            public const int Heal = 0, Mana = 1;
            public const int HealPercent = 25, ManaGain = 25;
            public const int NoDamage = -1;
        }
    }
}
