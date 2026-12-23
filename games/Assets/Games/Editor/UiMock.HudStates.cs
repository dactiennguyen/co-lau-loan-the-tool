using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] HudStatesScreens = { "hud02-target", "hud02-state", "hud02-fixv", "hud02-fixv-full", "hud02-x2", "hud02-x2-min", "hud02-exp-lock", "hud02-exp-lock-ask" };

        static async Task<bool> HudStatesAt(GameApp app, LocalAuthService auth, string name)
        {
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            switch (name)
            {
                case "hud02-target":
                {
                    var other = new CharacterRecord { name = "NguoiChoiA", level = 57, element = 1 };
                    other.appearance.gender = 0;
                    hud.ShowTarget("NguoiChoiA lv57: 1.234/2.000");
                    hud.ShowSelected(other, 1234, 2000);
                    return true;
                }
                case "hud02-state":
                {
                    bool row = hud.State.Frame.QuickRowFull, finding = hud.State.Quest.PathFinding;
                    AfterShot.Add(() =>
                    {
                        hud.State.Frame.QuickRowFull = row;
                        hud.Refresh();
                        hud.SetPathFinding(finding);
                    });
                    hud.State.Frame.QuickRowFull = false;
                    hud.Refresh();
                    hud.SetPathFinding(true);
                    return true;
                }
                case "hud02-x2":
                case "hud02-x2-min":
                {
                    // docs/app/hud-windows.md#ngôi-sao-x2-exp: ms của symap ở đuôi s2c/9 (P4) → "3h"; bản "-min" 59 phút 59 giây → "59m".
                    long ms = name == "hud02-x2" ? 13_257_567 : 3_599_999;
                    AfterShot.Add(() =>
                    {
                        hud.State.Effects.Set(null);
                        hud.Refresh();
                    });
                    hud.State.Effects.Set(new[] { new EffectState.TimedEffect { Kind = Games.UI.Specs.HudEffectSpec.X2ExpKind, MsLeft = ms } });
                    hud.Refresh();
                    return true;
                }
                case "hud02-exp-lock":
                case "hud02-exp-lock-ask":
                {
                    // Ẩn Binh Phù 7 ngày vừa dùng, đứng sau sao x2.
                    AfterShot.Add(() =>
                    {
                        hud.State.Effects.Set(null);
                        hud.Refresh();
                    });
                    hud.State.Effects.Set(new[]
                    {
                        new EffectState.TimedEffect { Kind = Games.UI.Specs.HudEffectSpec.X2ExpKind, MsLeft = 13_257_567 },
                        new EffectState.TimedEffect { Kind = Games.UI.Specs.HudEffectSpec.ExpLockKind, MsLeft = 7L * 24 * 3_600_000 },
                    });
                    hud.Refresh();
                    if (name == "hud02-exp-lock-ask") hud.AskEffect(hud.State.Effects.Active[1]);
                    return true;
                }
                case "hud02-fixv":
                case "hud02-fixv-full":
                {
                    const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public;
                    bool full = name == "hud02-fixv-full";
                    bool row = hud.State.Frame.QuickRowFull, arrow = hud.State.Zone.Arrow;
                    AfterShot.Add(() =>
                    {
                        hud.State.Frame.QuickRowFull = row;
                        hud.State.Zone.Arrow = arrow;
                        hud.Refresh();
                    });
                    hud.State.Frame.QuickRowFull = full;
                    hud.State.Zone.Arrow = full;
                    hud.Refresh();
                    typeof(WorldHud).GetMethod("SetControlMode", any).Invoke(hud, new object[] { false });
                    object controls = typeof(WorldHud).GetField("_controls", any).GetValue(hud);
                    var stick = (Games.Controls.VirtualJoystick)controls.GetType().GetProperty("Joystick", any).GetValue(controls);
                    if (!full) stick.PressAt(new UnityEngine.Vector2(380, 60) * Games.UI.Specs.HudStageSpec.Scale);
                    return true;
                }
            }
            return false;
        }
    }
}
