using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Nút Mở ở chế độ Online: túi đồ và hộp chờ <c>com.g.e.sqjk(sqjp)</c> ngay sau khi gửi OpenItem (captures/evidence-open-0212).</summary>
        public static readonly string[] OpenScreens = { "open-wait" };

        static async Task<bool> OpenAt(GameApp app, LocalAuthService auth, string name)
        {
            if (!OpenScreens.Contains(name)) return false;
            MockWorld.Enabled = true;
            await WorldAt(app, auth, "M1+x=520+y=600+gender=1");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            hud.CloseAll();
            MockWorld.ActionRow(hud.State, app.Character.element);
            hud.Open("self");
            await Task.Delay(100);
            UiTimedWait.Show(screen.Root, () => false, null);
            return true;
        }
    }
}
