using System.Collections.Generic;

namespace Games.Dev
{
    // docs/app/events/05-battle.md#bàn-chơi
    public static class OfflineBattleSpec
    {
        public const int PlayerHp = 130, MobHp = 202;
        public const int ManaMax = 100, PowerMax = 100;
        public const int PlayerSword = 10, MobSword = 5;
        public const int HeartHeal = 2, PeachPower = 5;
        public const int PowerMultiplier = 2;
        public const int StartTicks = 62;
        public const int TurnTicks = 25;
        public const int TimeoutMs = 34000;
        public const string Uuid = "offline";
        public const int Percent = 100;
        public const int SkillArg = -1;

        public static class TestBuff
        {
            public const bool On = true;
            public const int ManaFactor = 10, PowerFactor = 5;
        }

        // docs/app/checklist/05-skill-select-logic.md#sửa-sau-xác-minh-lần-2
        public static class Mana
        {
            public const int Pieces = 3;
            public const double Player = 7.7, Mob = 6.4;
            public const int FourRunNum = 5, LongRun = 5, LongRunFactor = 3;
        }

        // docs/app/checklist/05-skill-select-logic.md#sửa-sau-xác-minh-lần-2
        public static class SkillDamage
        {
            public const int BaseSwords = 3, FullFactor = 2;
        }

        // docs/app/checklist/05-skill-select-logic.md#f2-quái-chọn-kỹ-năng
        public static class MobSkills
        {
            public static readonly int[] Weights = { 1, 1, 0, 1, 0, 0, 1, 0, 0 };
            public const int Level = 1;
        }

        // docs/app/events/12-skills-items.md#tab-kỹ-năng
        public static class Learned
        {
            public static readonly int[] Levels = { 4, 2, 0, 1, 0, 0, 1, 0, 0 };
            public const int Fallback = 1;
        }

        // docs/app/checklist/05-skill-select-logic.md#đối-chiếu-codex-bước-3
        public static class Destroy
        {
            public const int None = 0, Block = 1, Row = 2, Column = 3, Random = 4, Fire = 5;

            public static readonly Dictionary<int, (int kind, int h, int w)> Pattern = new Dictionary<int, (int, int, int)>
            {
                { 1000, (Block, 2, 2) }, { 4000, (Block, 2, 2) }, { 4008, (Block, 2, 2) },
                { 1006, (Block, 3, 3) }, { 4006, (Block, 3, 3) },
                { 1007, (Block, 4, 4) }, { 4007, (Block, 4, 4) },
                { 2007, (Block, 3, 4) },
                { 2006, (Row, 1, 0) }, { 1008, (Column, 0, 1) },
                { 2000, (Random, 1, 1) }, { 2008, (Random, 1, 1) },
                { 1001, (Fire, 1, 1) },
            };
        }

        // docs/app/events/12-skills-items.md#bảng-kỹ-năng
        public static class Text
        {
            public const string Range = @"từ (\d+) đến (\d+)", Count = @"phá hủy (\d+) ";
            public const string Chance = @"(\d+)% cơ hội đi tiếp", Always = "Được đi tiếp";
            public const string Heal = @"Phục hồi (\d+)% sinh lực", Damage = "sát thương", FlatDamage = @"gây (\d+) sát thương";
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
