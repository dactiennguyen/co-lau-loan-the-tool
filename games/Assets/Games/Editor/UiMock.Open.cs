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
        public static readonly string[] OpenScreens = { "open-wait", "choose-gear", "choose-gear-ask", "pick-item-pet", "pick-item-wing", "pick-item-ask", "pick-item-bag" };

        /// <summary>Hộp Như Ý +20 trong túi mẫu, ô trang bị (vũ khí) bấm sẵn ở "choose-gear-ask".</summary>
        const int ChooserBox = 840, ChooserKind = 4;

        /// <summary>Hộp chọn món của "pick-item-*": Hộp Như Ý Thần Thú (8 con), Hộp Như Ý Thiên Dực (5 cánh); "pick-item-ask" chạm sẵn Thần Long;
        /// "pick-item-bag" chỉ mở túi, bốn hộp ở bốn ô đầu.</summary>
        const int PetBox = 916, WingBox = 918, PickedPet = 630;
        static readonly int[] PickBoxes = { 915, 916, 917, 918 };

        static async Task<bool> OpenAt(GameApp app, LocalAuthService auth, string name)
        {
            if (!OpenScreens.Contains(name)) return false;
            MockWorld.Enabled = true;
            await WorldAt(app, auth, "M1+x=520+y=600+gender=1");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            hud.CloseAll();
            if (name.StartsWith("pick-item"))
            {
                hud.Open("self");
                // Túi mẫu đã kín ô mở: đặt hộp vào ô đầu.
                if (name == "pick-item-bag")
                {
                    for (int i = 0; i < PickBoxes.Length; i++) hud.State.Items.Bag[i] = new Games.Core.Items.ItemStack { ItemId = PickBoxes[i], Quantity = 3, Locked = true };
                    hud.CloseAll();
                    hud.Open("self");
                    await Task.Delay(100);
                    return true;
                }
                hud.State.Items.Bag[0] = new Games.Core.Items.ItemStack { ItemId = name == "pick-item-wing" ? WingBox : PetBox, Locked = true };
                hud._windows.PickItem(0);
                await Task.Delay(100);
                if (name == "pick-item-ask") Click(FindDeep(screen.Root, "Item " + PickedPet).GetComponent<UnityEngine.UI.Button>());
                return true;
            }
            if (name.StartsWith("choose-gear"))
            {
                hud.Open("self");
                hud._windows.ChooseGear(hud.State.Items.Bag.FindIndex(it => it != null && it.ItemId == ChooserBox));
                await Task.Delay(100);
                if (name == "choose-gear-ask") Click(FindDeep(screen.Root, "Kind " + ChooserKind).GetComponent<UnityEngine.UI.Button>());
                return true;
            }
            MockWorld.ActionRow(hud.State, app.Character.element);
            hud.Open("self");
            await Task.Delay(100);
            UiTimedWait.Show(screen.Root, () => false, null);
            return true;
        }
    }
}
