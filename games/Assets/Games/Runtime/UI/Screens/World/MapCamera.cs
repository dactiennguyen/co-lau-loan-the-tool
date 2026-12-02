using Games.UI.Specs;

namespace Games.UI.Screens
{
    public static class MapCamera
    {
        public static float BelowMap(bool portrait, float viewHeight)
        {
            if (!portrait) return MapViewSpec.BelowMap;
            int n = (int)System.Math.Floor(viewHeight * MapViewSpec.PortraitExtraPer / MapViewSpec.PortraitExtraHeight + 0.5) - (int)MapViewSpec.PortraitExtraFrom;
            return MapViewSpec.BelowMapPortrait + System.Math.Max(0, n);
        }
    }
}
