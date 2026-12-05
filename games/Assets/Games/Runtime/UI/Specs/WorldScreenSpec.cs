using Games.Core.Controls;
using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/code-sources.md#runtimeuiscreensworldworldscreencs
    public static class WorldScreenSpec
    {
        public const string OfflineMap = "OfflineMap";
        public const int WaitingFont = 22;
        public const float FightNotice = 2f;

        /// <summary>Màn đen lúc đổi cảnh: <c>glClearColor(0, 0, 0, 1)</c> của <c>sqla.k</c> (docs/app/map-swap.md).</summary>
        public static readonly Color SwapBlank = Color.black;

        public static readonly float StickDead = (StickSpec.DeadZone - StickSpec.DefaultDeadZone) / (1 - StickSpec.DefaultDeadZone);
    }
}
