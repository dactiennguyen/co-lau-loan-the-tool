using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.World;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi
        static async Task<bool> MapSpawnAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(new[] { ':' }, 3);
            if (parts.Length < 3) return false;
            string kind = parts[1], spec = parts[2];
            var keys = new Dictionary<string, float>();
            foreach (string part in spec.Split('+'))
            {
                string[] kv = part.Split('=');
                if (kv.Length == 2 && float.TryParse(kv[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float v)) keys[kv[0]] = v;
            }
            WorldScreen screen = app.Get<WorldScreen>();
            screen.Pose.Reset();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            hud.CloseAll();
            bool mockHero = kind == "mock";
            MockWorld.Enabled = mockHero;
            if (mockHero) MockWorld.Forget(hud.State);
            if (!await WorldAt(app, auth, spec)) return false;
            return await MapSpawnPoses.Stage(screen, hud.State, app.Character, kind, keys);
        }
    }
}
