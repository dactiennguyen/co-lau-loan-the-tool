using Games.Core.Specs;

namespace Games.UI.Specs
{
    // docs/app/map-entities.md
    public static class MapEntityViewSpec
    {
        public const string ArtResource = "MapEntityArt";

        public const int NpcFontSize = 14, MobFontSize = 12;
        public const int NameLine = 20;
        public const uint NpcName = Palette.NameGold;
        public const uint GateName = Palette.White;
        public const uint MobName = Palette.White;

        // docs/app/events/06-map-mobs.md#đi-lại
        public static class Ticks
        {
            public const int MaxPerUpdate = 2;
            public const float MobSpeedScale = 0.75f;
            public const int MobPhase = 7;
        }

        public static class Npc
        {
            public const int BoxWidth = 94, BoxHeight = 138;
        }

        public static class Gate
        {
            public const int SignWidth = 96, SignHeight = 48;
        }

        // docs/app/map-entities.md#quái
        public static class Mob
        {
            public const int WalkSheetOffset = 8;
            public const int BoxDefault = 100;
            public const float ElementColumns = 4f;
            public const float ElementWidth = 0.25f;
        }

        public const float NinePatchPixelsPerUnit = 100f;
    }
}
