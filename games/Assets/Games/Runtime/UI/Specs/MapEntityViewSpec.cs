namespace Games.UI.Specs
{
    // docs/app/map-entities.md
    public static class MapEntityViewSpec
    {
        public const string ArtResource = "MapEntityArt";

        public const int NpcFontSize = 14, MobFontSize = 12;
        public const int NameLine = 20;

        // docs/app/events/06-map-mobs.md#toạ-độ-và-di-chuyển
        public static class Ticks
        {
            public const int MaxPerUpdate = 2;
            public const float MobSpeedScale = 0.75f;
        }

        public static class Npc
        {
            public const int BoxWidth = 94, BoxHeight = 138;
        }

        // docs/app/map-entities.md#cổng-biển-sqfu-loại-0-và-vòng-xoáy-sqij-loại-1
        public static class Vortex
        {
            public const int BoxWidth = 82, BoxHeight = 82;
        }

        public static class Gate
        {
            public const int SignWidth = 96, SignHeight = 48;
        }

        // docs/app/map-entities.md#quái-sqkf-sqkg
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
