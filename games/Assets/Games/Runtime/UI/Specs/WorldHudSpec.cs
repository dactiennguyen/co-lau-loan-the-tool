using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldhudworldhudcs
    public static class WorldHudSpec
    {
        public const string AgeBanner = "ui/x1/age_banner";
        public static readonly Rect AgeBannerRect = new Rect(255, 0, 246, 48);

        public const float FpsSize = 14;
        public static readonly Rect Fps = new Rect(11, 472, 260, 19);
        public const float FpsStart = 60, FpsMinDelta = 0.0001f, FpsSmoothing = 0.1f, FpsInterval = 0.5f;

        public const float TargetSize = 14;
        public const float TargetX = 22, TargetY = 132, TargetW = 300, TargetH = 20;
    }
}
