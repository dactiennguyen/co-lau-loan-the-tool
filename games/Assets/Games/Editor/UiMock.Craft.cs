using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Craft;
using Games.Core.Items;
using Games.UI.Screens;

namespace Games.EditorTools
{
    /// <summary>
    /// Cửa sổ Chế tạo (captures/evidence-craft-0312): trên túi giả của MockWorld thêm nguyên liệu như lần chế thật O1 (Quặng Bậc 1 ×86,
    /// Linh Thạch Bậc 1 ×43) và nguyên liệu cánh / Băng Kiếm; Chế tạo giả <c>MockCraft</c>.
    /// </summary>
    public static partial class UiMock
    {
        public static readonly string[] CraftScreens = { "craft-gear", "craft-ready", "craft-result", "craft-again", "craft-bag", "craft-wings", "craft-ice", "craft-tier4" };

        static async Task<bool> CraftAt(GameApp app, LocalAuthService auth, string name)
        {
            var fxAt = new FxShotAt(name);
            name = fxAt.Scene;
            Games.Dev.MockWorld.Enabled = true;
            await MockAt(app, auth, "mock-world");
            if (app.Character != null) app.Character.level = 31; // O1: Ttuananh cấp 31
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", AnyMember).GetValue(screen);
            object windows = typeof(WorldHud).GetField("_windows", AnyMember).GetValue(hud);
            object craftWindow = windows.GetType().GetField("_craft", AnyMember).GetValue(windows); // CraftWindow
            HudState s = hud.State;
            s.Items.BagOpen = 60; // túi giả đã kín 42 ô: chừa chỗ cho nguyên liệu và món chế ra
            int Add(int id, int qty)
            {
                int slot = s.Items.Bag.FindIndex(it => it == null);
                if (slot < 0 || slot >= s.Items.BagOpen)
                {
                    slot = s.Items.Bag.Count;
                    s.Items.Bag.Add(null);
                }
                s.Items.Bag[slot] = new ItemStack { ItemId = id, Quantity = qty, Locked = true };
                return slot;
            }
            void Put(int slot) => Call(craftWindow, "CraftPut", slot, s.Items.Bag[slot]);
            int ore = Add(598, 86), jade = Add(610, name == "craft-again" ? 67 : 43), gold = Add(9, 120), blood = Add(10, 1), ice = Add(21, 1);
            ICraftService craft = hud.Craft;
            CraftRecipe Recipe(int id) => craft.Recipes.First(r => r.Id == id);
            switch (name)
            {
                case "craft-wings":
                    hud.OpenCraft(CraftKind.Wings, craft.Recipes.Where(r => r.Group == CraftRecipe.Wings));
                    Put(gold);
                    break;
                case "craft-ice":
                    hud.OpenCraft(CraftKind.IceSword, craft.Recipes.Where(r => r.Group == CraftRecipe.IceSword));
                    break;
                case "craft-tier4": // Vũ khí Bậc IV (world.toml [[craft]] 23): 48 Quặng Bậc 4 + 48 Gỗ Bậc 4, cấp 151
                    if (app.Character != null) app.Character.level = 151;
                    int ore4 = Add(601, 30), wood4 = Add(607, 48);
                    hud.OpenCraft(CraftKind.Gear, new[] { Recipe(23) });
                    Put(ore4);
                    Put(wood4);
                    break;
                default:
                    hud.OpenCraft(CraftKind.Gear, new[] { Recipe(10) }); // Nhẫn Bậc I
                    fxAt.Prepare(craftWindow, "_craftService");
                    if (name != "craft-gear")
                    {
                        Put(ore);
                        if (name != "craft-bag") Put(jade);
                    }
                    if (name is "craft-result" or "craft-again") Call(craftWindow, "CraftBegin");
                    if (name == "craft-bag") Call(craftWindow, "OpenPicker");
                    break;
            }
            fxAt.Finish(craftWindow, "CraftBegin");
            await Task.Delay(200);
            return true;
        }

        static bool IsCraftScreen(string name) => CraftScreens.Contains(new FxShotAt(name).Scene);
    }
}
