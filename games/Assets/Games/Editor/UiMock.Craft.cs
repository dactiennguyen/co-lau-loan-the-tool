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
        public static readonly string[] CraftScreens = { "craft-short", "craft-ready", "craft-split", "craft-result", "craft-fine", "craft-again", "craft-bag", "craft-wings", "craft-wings-pick", "craft-ice", "craft-tier3", "craft-tier4" };

        /// <summary>Số bốc cho ra món Quý (<c>MockCraft.RollQuality</c>).</summary>
        sealed class FineRoll : System.Random
        {
            public override int Next(int max) => System.Math.Min(30, max - 1);
        }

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
            if (name == "craft-split") // Quặng ở hai chồng: lưới thêm ô, mỗi ô ghi số nó góp
            {
                Add(598, 10);
                s.Items.Bag[Add(598, 50)].Locked = false;
            }
            else Add(598, name == "craft-short" ? 15 : 86);
            Add(610, name == "craft-again" ? 67 : 43);
            Add(9, 320);
            Add(10, name.StartsWith("craft-wings") ? 210 : 1);
            Add(21, 1);
            if (name.StartsWith("craft-wings")) Add(13, 2);
            if (name == "craft-wings-pick") Add(14, 1); // có cả hai mảnh: người chơi chọn
            ICraftService craft = hud.Craft;
            CraftRecipe Recipe(int id) => craft.Recipes.First(r => r.Id == id);
            switch (name)
            {
                case "craft-wings":
                case "craft-wings-pick":
                    hud.OpenCraft(CraftKind.Wings, craft.Recipes.Where(r => r.Group == CraftRecipe.Wings));
                    break;
                case "craft-ice":
                    hud.OpenCraft(CraftKind.IceSword, craft.Recipes.Where(r => r.Group == CraftRecipe.IceSword));
                    break;
                case "craft-tier3": // Vũ khí Bậc III (cấp 101); túi có cả nguyên liệu Bậc 2
                    if (app.Character != null) app.Character.level = 101;
                    Add(599, 200);
                    Add(605, 200);
                    Add(600, 90);
                    Add(606, 75);
                    hud.OpenCraft(CraftKind.Gear, new[] { Recipe(9) });
                    fxAt.Prepare(craftWindow, "_craftService");
                    break;
                case "craft-tier4": // Vũ khí Bậc IV (world.toml [[craft]] 23): 48 Quặng Bậc 4 + 48 Gỗ Bậc 4, cấp 151
                    if (app.Character != null) app.Character.level = 151;
                    Add(601, 30);
                    Add(607, 48);
                    hud.OpenCraft(CraftKind.Gear, new[] { Recipe(23) });
                    break;
                default:
                    hud.OpenCraft(CraftKind.Gear, new[] { Recipe(10) }); // Nhẫn Bậc I
                    fxAt.Prepare(craftWindow, "_craftService");
                    if (name == "craft-fine") craft.GetType().GetField("_rng", AnyMember).SetValue(craft, new FineRoll());
                    if (name is "craft-result" or "craft-fine" or "craft-again") Call(craftWindow, "CraftBegin");
                    if (name == "craft-bag")
                    {
                        CraftBench b = hud.CraftBench;
                        Call(craftWindow, "CraftTakeOut", b.Grid[1]);
                        Call(craftWindow, "OpenPicker");
                    }
                    break;
            }
            fxAt.Finish(craftWindow, "CraftBegin");
            await Task.Delay(200);
            return true;
        }

        static bool IsCraftScreen(string name) => CraftScreens.Contains(new FxShotAt(name).Scene);
    }
}
