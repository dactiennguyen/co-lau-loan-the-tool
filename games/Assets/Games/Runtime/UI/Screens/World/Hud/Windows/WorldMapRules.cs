using Games.UI.Specs;
using UnityEngine;
using Spec = Games.UI.Specs.HudWorldMapSpec;

namespace Games.UI.Screens
{
    public enum WorldMapTap { None, Select, Enter }

    public static class WorldMapRules
    {
        public static bool InRange(int region) => region >= 0 && region < Spec.Regions.Length;

        /// <summary>Dòng của vùng trong gói WorldMap (<see cref="Spec.Region.Row"/>); ngoài bảng: -1.</summary>
        public static int RowOf(int region) => InRange(region) ? Spec.Regions[region].Row : -1;

        /// <summary>Vùng có dòng <paramref name="row"/>; dòng không có ô (Luyện Ngục, M26–M29…): -1.</summary>
        public static int RegionOfRow(int row)
        {
            for (int i = 0; i < Spec.Regions.Length; i++)
                if (row >= 0 && Spec.Regions[i].Row == row) return i;
            return -1;
        }

        static WorldMapState.WorldRegion RowState(HudState s, int region)
        {
            int row = RowOf(region);
            return s != null && row >= 0 && row < s.WorldMap.Regions.Count ? s.WorldMap.Regions[row] : null;
        }

        public static int LevelOf(HudState s, int region) => RowState(s, region)?.Level ?? 0;

        /// <summary>Khoá của vùng. Gói đã tới mà thiếu dòng của vùng (server cũ chưa có dòng 32/33 = M33/M34): khoá, không cho Vào;
        /// chưa có gói (danh sách rỗng, chưa nối): mở như trước.</summary>
        public static bool LockedOf(HudState s, int region)
        {
            WorldMapState.WorldRegion r = RowState(s, region);
            if (r != null) return r.Locked;
            return s != null && s.WorldMap.Regions.Count > 0 && InRange(region);
        }

        public static int CurrentOf(HudState s) => s != null && InRange(s.WorldMap.CurrentRegion) ? s.WorldMap.CurrentRegion : -1;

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

        /// <summary>Cỡ nội dung cuộn: <c>com.g.h.sqbz</c> (WidgetGroup trong ScrollPane) muốn 1080 × 720, ScrollPane kéo nó ra bằng khung
        /// nhìn khi khung lớn hơn (dọc 500 × 1068: Frida P-worldmap.tw.log sqbz 1080 × 1068).</summary>
        public static Vector2 ContentSize(float viewW, float viewH) => new Vector2(Mathf.Max(Spec.MapW, viewW), Mathf.Max(Spec.MapH, viewH));

        /// <summary>Chỗ ảnh bản đồ trong nội dung: <c>sqbz.layout</c> (0x319162c) đặt Group ở (sqbx.a(rộng, 1080), sqbx.a(cao, 720)),
        /// <c>sqbx.a(F,I)</c> (0x3181ab8) = làm tròn (cỡ − ảnh) · 0,5. Dọc 1068: y 174 (Frida Group (−173, 174)).</summary>
        public static Vector2 MapOffset(float viewW, float viewH)
        {
            Vector2 c = ContentSize(viewW, viewH);
            return new Vector2(Mathf.Floor((c.x - Spec.MapW) * 0.5f + 0.5f), Mathf.Floor((c.y - Spec.MapH) * 0.5f + 0.5f));
        }

        public static Vector2 ScrollFor(Rect hit, float viewW, float viewH) =>
            new Vector2(Mathf.Clamp(hit.x + hit.width / 2 - viewW / 2, 0, Mathf.Max(0, Spec.MapW - viewW)),
                Mathf.Clamp(hit.y + hit.height / 2 - viewH / 2, 0, Mathf.Max(0, Spec.MapH - viewH)));
    }
}
