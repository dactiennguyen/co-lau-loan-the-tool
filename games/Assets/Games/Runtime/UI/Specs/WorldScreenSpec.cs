using Games.Core.Controls;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldworldscreencs
    public static class WorldScreenSpec
    {
        public const string OfflineMap = "OfflineMap";
        public const int WaitingFont = 22;
        public const float FightNotice = 2f;

        public static readonly float StickDead = (StickSpec.DeadZone - StickSpec.DefaultDeadZone) / (1 - StickSpec.DefaultDeadZone);
    }
}
