using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] AttackScreens =
            { "attack:0", "attack:2", "attack:4", "attack:6", "attack:8", "attack-target" };

        const string AttackWorld = "M1+cx=0+cy=604+x=240+y=672+gender=1";

        static async Task<bool> AttackAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name.StartsWith("attack-target"))
            {
                string spec = name.Length > "attack-target:".Length ? name.Substring("attack-target:".Length) : "M1+cx=0+cy=230+x=110+y=320+gender=1";
                await WorldAt(app, auth, spec);
                await Task.Delay(100);
                if (WorldPoses.SwitchTarget(app.Get<WorldScreen>()) < 0) throw new InvalidOperationException("Không có quái trong khung để chọn");
                await Task.Delay(100);
                return true;
            }
            string[] parts = name.Split(new[] { ':' }, 3);
            if (parts.Length < 2 || !int.TryParse(parts[1], out int ticks) || ticks < 0) return false;
            if (parts[0] == "jump")
            {
                await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);
                await Task.Delay(100);
                WorldPoses.Jump(app.Get<WorldScreen>(), ticks);
                await Task.Delay(50);
                return true;
            }
            await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);
            await Task.Delay(100);
            if (!WorldPoses.Attack(app.Get<WorldScreen>(), ticks)) throw new InvalidOperationException("Không chém được (nhân vật không đứng trên đất?)");
            return true;
        }
    }
}
