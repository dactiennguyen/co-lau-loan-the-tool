using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.World;
using Games.UI.Screens;

namespace Games.EditorTools
{
    /// <summary>
    /// Cửa sổ Pháp sư (captures/evidence-smith-0212): mỗi tab một ảnh, trên túi giả của MockWorld (ô 4 = Đá cấp 5 ×999,
    /// ô 10 = bùa 36 ×2, ô 12 = vũ khí +1, ô 16 = nhẫn +13, ô 17 = vũ khí +0) và Pháp sư giả <c>MockSmith</c>.
    /// </summary>
    public static partial class UiMock
    {
        public static readonly string[] SmithScreens =
        {
            "smith-upgrade", "smith-careful", "smith-transmute", "smith-split", "smith-fuse", "smith-bag", "smith-result", "smith-info",
            "smith-qty", "smith-empty", "smith-reelement", "smith-ring", "smith-ring-empty",
        };

        const BindingFlags AnyMember = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

        static object Call(object target, string method, params object[] args) =>
            target.GetType().GetMethod(method, AnyMember).Invoke(target, args);

        static async Task<bool> SmithAt(GameApp app, LocalAuthService auth, string name)
        {
            Games.Dev.MockWorld.Enabled = true; // UiMock chỉ bật túi giả cho tên "mock-…"
            await MockAt(app, auth, "mock-world");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", AnyMember).GetValue(screen);
            object windows = typeof(WorldHud).GetField("_windows", AnyMember).GetValue(hud);
            HudState s = hud.State;
            ItemStack Bag(int slot) => slot < s.BagItems.Count ? s.BagItems[slot] : null;
            void Put(int slot, int qty = 1) => Call(windows, "SmithPut", slot, Bag(slot), qty);
            int Add(ItemStack it)
            {
                int slot = s.BagItems.Count;
                s.BagItems.Add(it);
                return slot;
            }

            SmithMode mode = name switch
            {
                "smith-careful" => SmithMode.Careful,
                "smith-transmute" => SmithMode.Transmute,
                "smith-split" => SmithMode.Split,
                "smith-fuse" => SmithMode.FuseLock,
                "smith-reelement" => SmithMode.Reelement,
                "smith-ring" or "smith-ring-empty" => SmithMode.RingMerge,
                _ => SmithMode.Upgrade,
            };
            hud.OpenSmith(mode);
            switch (name)
            {
                case "smith-upgrade":
                case "smith-careful":
                case "smith-result":
                    Put(12);
                    Put(4, 2);
                    Put(10);
                    if (name == "smith-result") Call(windows, "SmithBegin");
                    break;
                case "smith-transmute":
                    Put(12);
                    Put(17);
                    Put(Add(new ItemStack { ItemId = 616, Quantity = 1, Locked = true }));
                    break;
                case "smith-split":
                    Put(16);
                    break;
                case "smith-fuse":
                    Put(4, 4);
                    Put(5, 3);
                    break;
                case "smith-reelement":
                    Put(12);
                    Put(Add(new ItemStack { ItemId = 19, Quantity = 5 }));
                    break;
                case "smith-ring":
                    Put(Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 60 }));
                    Put(Add(new ItemStack { ItemId = 375, Quantity = 1, Durability = 60, Locked = true }));
                    break;
                case "smith-bag":
                    Put(12);
                    Put(4, 2);
                    Call(windows, "SmithTab", 1);
                    break;
                case "smith-info":
                    Call(windows, "SmithTab", 1);
                    Call(windows, "SmithBagInfo", 4);
                    break;
                case "smith-qty":
                    Call(windows, "SmithTab", 1);
                    Call(windows, "SmithAskQuantity", 4, Bag(4));
                    break;
            }
            await Task.Delay(200);
            return true;
        }

        static bool IsSmithScreen(string name) => SmithScreens.Contains(name);
    }
}
