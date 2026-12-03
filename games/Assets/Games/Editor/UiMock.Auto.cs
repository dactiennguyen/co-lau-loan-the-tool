using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Dev;
using Games.UI.Screens;
using UnityEngine;
using P = Games.Core.Specs.AutoFarmSpec.Phase;

namespace Games.EditorTools
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    public static partial class UiMock
    {
        public static readonly string[] AutoScreens =
        {
            "hud-auto-running", "hud-auto-paused", "hud-auto-battle", "hud-auto-window-running", "hud-auto-window-paused", "hud-auto-window-free",
        };

        /// <summary>Giờ giả: còn 1:02:03, đã dùng 0:30:00 / 1:00:00 miễn phí (mock <c>hud-auto-window-free</c>), không miễn phí ở các mock khác.</summary>
        static void AutoClockMock(bool running, bool free)
        {
            long now = GameClock.UtcNowMs;
            MapAutoFarm.Clock.Set(running, 3_723_000, free ? 1_800_000 : 0, free ? 3_600_000 : 0, AutoFarmSpec.DefaultLevel, now);
        }

        static void AutoRunning(int phase, int map)
        {
            MapAutoFarm.Running = new AutoSettings { Mobs = new List<int> { 100000 } };
            MapAutoFarm.Map = map;
            MapAutoFarm.Zone = 0;
            MapAutoFarm.Phase = phase;
            MapAutoFarm.Send = null;
            AfterShot.Add(() =>
            {
                MapAutoFarm.Reset(0);
                MapAutoFarm.Send = null;
            });
        }

        static async Task<bool> AutoAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name == "hud-auto-battle")
            {
                await SignIn(app, auth);
                app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
                app.Character.appearance.gender = 1;
                Vector2Int size = Size();
                BattleScreen s = BattlePoses.Open(app, BattleSeed, Games.UI.StageSize.Of(size.x, size.y).w, null, BattleLayoutSpec.BoardScaleDefault, null);
                await Task.Delay(50);
                Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Input && f.AcceptsInput), "input");
                s.Controller.SetAuto(true);
                AutoClockMock(true, false);
                AutoRunning(P.Battle, 1);
                s.AutoBar.Refresh();
                return true;
            }
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            bool paused = name.EndsWith("paused");
            AutoClockMock(!paused, name.EndsWith("free"));
            AutoRunning(paused ? P.Paused : P.Seeking, screen.View != null ? screen.View.Map.id : -1);
            hud.AutoBar.Refresh();
            if (name.StartsWith("hud-auto-window"))
            {
                hud.Open("auto");
                await Task.Delay(50);
                foreach (HudState.AutoMob m in hud.State.AutoMobs) m.Selected = true;
            }
            return true;
        }
    }
}
