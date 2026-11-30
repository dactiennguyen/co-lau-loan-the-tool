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
    }
}
