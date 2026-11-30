using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static readonly int[] WfxLevels = { 3, 6, 10, 13, 15, 16 };
        static readonly int[] WfxElements = { 1, 2, 4 };
        const double WfxStarSeconds = 98.7;
        const string WfxLook = "+weapon=83100+hat=97400+cloth=77400+gender=1+face=1+haircolor=1";
        const string WfxWorld = "M24+tag=0";
        const string WfxAttackWorld = "M1+cx=0+cy=604+x=240+y=672";

        public static string[] WfxScreens()
        {
            var list = new List<string>();
            foreach (int level in WfxLevels)
                foreach (int element in WfxElements) list.Add($"wfx:{level}:{element}");
            foreach (int level in new[] { 6, 15, 16 })
                foreach (int element in WfxElements) list.Add($"wfx-attack:4:{level}:{element}");
            return list.ToArray();
        }

        static async Task<bool> WfxAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            bool attack = parts[0] == "wfx-attack";
            if (parts[0] != "wfx" && !attack) return false;
            int at = attack ? 2 : 1, ticks = 0;
            if (parts.Length != at + 2 || (attack && !int.TryParse(parts[1], out ticks))
                || !int.TryParse(parts[at], out int level) || !int.TryParse(parts[at + 1], out int element)) return false;
            GameClock.Freeze(WfxStarSeconds);
            string look = WfxLook + $"+plus={level}+wel={element}";
            await WorldAt(app, auth, (attack ? WfxAttackWorld : WfxWorld) + look);
            await Task.Delay(100);
            if (attack && !WorldPoses.Attack(app.Get<WorldScreen>(), ticks)) throw new InvalidOperationException("Không chém được (nhân vật không đứng trên đất?)");
            return true;
        }
    }
}
