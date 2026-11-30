using Games.Core.Controls;
using Games.Core.Specs;
using Games.Core.World;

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
