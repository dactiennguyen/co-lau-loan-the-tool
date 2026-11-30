using Games.UI.Specs;
using UnityEngine;
using Spec = Games.UI.Specs.HudWorldMapSpec;

namespace Games.UI.Screens
{
    public enum WorldMapTap { None, Select, Enter }

    public static class WorldMapRules
    {
        public static bool InRange(int region) => region >= 0 && region < Spec.Regions.Length;

        public static int LevelOf(HudState s, int region) =>
            s != null && region >= 0 && region < s.WorldRegions.Count && s.WorldRegions[region] != null ? s.WorldRegions[region].Level : 0;

        public static bool LockedOf(HudState s, int region) =>
            s != null && region >= 0 && region < s.WorldRegions.Count && s.WorldRegions[region] != null && s.WorldRegions[region].Locked;

        public static int CurrentOf(HudState s) => s != null && InRange(s.CurrentRegion) ? s.CurrentRegion : -1;

        public static int FirstSelected(int current) => InRange(current) ? current : Spec.DefaultRegion;

        public static bool LevelVisible(int region, int current, int level) => region != current && level > Spec.LevelHiddenMax;

        public static bool LevelTooHigh(int level, int characterLevel) => level > characterLevel;

        public static Color LevelColor(int level, int characterLevel) =>
            UiColor.Of(LevelTooHigh(level, characterLevel) ? Spec.LevelTooHigh : Spec.LevelReachable);

        public static string LevelText(int level) => Spec.LevelPrefix + level + Spec.LevelSuffix;

        public static Color NameColor(int region, int selected) => UiColor.Of(region == selected ? Spec.NameSelected : Spec.NameNormal);

        public static bool EnterEnabled(int selected, bool locked) => InRange(selected) && !locked;

        public static WorldMapTap Tap(int region, int selected, bool selectedLocked, bool scrolling)
        {
            if (scrolling || !InRange(region)) return WorldMapTap.None;
            if (region != selected) return WorldMapTap.Select;
            return selectedLocked ? WorldMapTap.None : WorldMapTap.Enter;
        }

        public static Vector2 HandTopLeft(Rect hit) => new Vector2(hit.x + hit.width / 2, hit.y + hit.height / 2);

        public static Vector2 HeroTopLeft(Rect hit) => new Vector2(hit.x + hit.width / 2 - Spec.HeroW / 2, hit.y - Spec.HeroH);

        public static float Bob(float seconds)
        {
            float o = Mathf.Repeat(seconds, Spec.BobPeriod);
            return 1 - Mathf.Cos(2 * Mathf.PI * o / Spec.BobPeriod);
        }

        public static Vector2 ScrollFor(Rect hit, float viewW, float viewH) =>
            new Vector2(Mathf.Clamp(hit.x + hit.width / 2 - viewW / 2, 0, Mathf.Max(0, Spec.MapW - viewW)),
                Mathf.Clamp(hit.y + hit.height / 2 - viewH / 2, 0, Mathf.Max(0, Spec.MapH - viewH)));
    }
}
