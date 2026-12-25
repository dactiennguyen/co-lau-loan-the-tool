using System.Linq;
using System.Threading.Tasks;
using Games.UI;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Screens;

namespace Games.EditorTools
{
    /// <summary>
    /// Các cửa sổ bảo thạch (docs/remake/bao-thach-plan.md) trên túi giả của MockWorld và Pháp sư giả <c>MockSmith</c>. Mã 900–912 chưa có
    /// trong bảng vật phẩm nên ghi tạm vào catalog (icon i461–i473).
    /// </summary>
    public static partial class UiMock
    {
        public static readonly string[] GemScreens =
        {
            "gem-socket", "gem-socket-empty", "gem-socket-done", "gem-star", "gem-star-done", "gem-inlay", "gem-inlay-empty", "gem-inlay-done", "gem-inlay-info",
            "gem-inlay-ask", "gem-inlay-removed", "gem-inlay-bag", "gem-craft", "gem-craft-done", "gem-craft-short", "gem-fuse", "gem-fuse-done", "gem-item-gear", "gem-item-gear-end", "gem-item-gem", "gem-bag-broken",
        };

        static readonly string[] GemNames =
        {
            "Bảo Thạch Cường Lực", "Bảo Thạch Thân Pháp", "Bảo Thạch Nội Lực", "Bảo Thạch Thể Lực", "Bảo Thạch Tấn Công", "Bảo Thạch Phòng Thủ",
            "Bảo Thạch Sinh Lực", "Bảo Thạch Chí Mạng", "Bảo Thạch Né Tránh", "Bảo Thạch Chính Xác",
        };

        /// <summary>Ghi tạm 10 bảo thạch, 2 búa, Bụi Sao vào catalog (cùng loại với Kim Thạch: vật phẩm chồng).</summary>
        static void RememberGems()
        {
            ItemCatalog cat = ItemArt.Catalog;
            int type = cat.Get(GemSpec.KimThach)?.type ?? 0;
            for (int i = 0; i < GemNames.Length; i++)
                cat.Remember(new ItemDef
                {
                    id = GemSpec.GemFirst + i, type = type, icon = 461 + i, name = GemNames[i], stack = 999,
                    description = "Khảm vào trang bị đã đục lỗ để tăng " + GemSpec.KindName((GemKind)(i + 1)) + ". Cấp càng cao tăng càng nhiều.",
                });
            cat.Remember(new ItemDef { id = GemSpec.Hammer, type = type, icon = 471, name = "Búa Đục Lỗ", stack = 999, description = "Đục thêm 1 lỗ trên trang bị." });
            cat.Remember(new ItemDef
            {
                id = GemSpec.HammerTop, type = type, icon = 472, name = "Búa Đục Lỗ Đặc Biệt", stack = 999, description = "Đục thêm 1 lỗ, chắc chắn thành công.",
            });
            cat.Remember(new ItemDef { id = GemSpec.StarDust, type = type, icon = 473, name = "Bụi Sao", stack = 999, description = "Dùng để nâng sao trang bị." });
        }

        static ItemStack Gem(GemKind kind, int level, int qty = 1, bool locked = false) =>
            new ItemStack { ItemId = GemSpec.ItemOf(kind), Plus = level, Quantity = qty, Locked = locked };

        static async Task<bool> GemAt(GameApp app, LocalAuthService auth, string name)
        {
            Games.Dev.MockWorld.Enabled = true;
            await MockAt(app, auth, "mock-world");
            RememberGems();
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", AnyMember).GetValue(screen);
            object windows = typeof(WorldHud).GetField("_windows", AnyMember).GetValue(hud);
            object smith = windows.GetType().GetField("_smith", AnyMember).GetValue(windows);
            HudState s = hud.State;
            ItemStack Bag(int slot) => slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            void Put(int slot, int qty = 1) => Call(smith, "SmithPut", slot, Bag(slot), qty);
            int Add(ItemStack it)
            {
                int slot = s.Items.Bag.Count;
                s.Items.Bag.Add(it);
                s.Items.BagOpen = System.Math.Max(s.Items.BagOpen, s.Items.Bag.Count + 4);
                return slot;
            }

            // Vũ khí ô 14 (+8): 3 lỗ, 2 viên, 4 sao; nón ô 12: chưa đục.
            ItemStack weapon = Bag(14);
            weapon.Holes = 3;
            weapon.Stars = 4;
            weapon.Gems.AddRange(new[] { new GemSocket(GemKind.Attack, 3), GemSocket.Empty, new GemSocket(GemKind.Crit, 2) });
            int hammer = Add(new ItemStack { ItemId = GemSpec.Hammer, Quantity = 6 });
            int hammerTop = Add(new ItemStack { ItemId = GemSpec.HammerTop, Quantity = 1, Locked = true });
            int dust = Add(new ItemStack { ItemId = GemSpec.StarDust, Quantity = 12 });
            int power = Add(Gem(GemKind.Power, 2, 3));
            Add(Gem(GemKind.Attack, 1, 2, true));
            int hp = Add(Gem(GemKind.Hp, 4, 1, true));
            Add(Gem(GemKind.Evasion, 1, 5));
            if (name != "gem-craft-short")
            {
                Add(new ItemStack { ItemId = GemSpec.HuyetThach, Quantity = 9 });
                Add(new ItemStack { ItemId = GemSpec.HuyetThach, Quantity = 4, Locked = true });
                Add(new ItemStack { ItemId = GemSpec.KimThach, Quantity = 7 });
            }
            s.Money.Xu = 2_500_000;
            if (name == "gem-bag-broken")
            {
                // Đồ có sao mà hỏng: dấu hỏng và "6★" cùng góc trên phải, sao phải lùi xuống.
                (weapon.Stars, weapon.Durability) = (6, 0);
                (Bag(12).Stars, Bag(12).Locked, Bag(12).Holes) = (10, true, 1); // có lỗ thì Khảm mới cho hiện ở Hành trang
            }

            SmithMode mode = name switch
            {
                var n when n.StartsWith("gem-socket") => SmithMode.Socket,
                var n when n.StartsWith("gem-star") => SmithMode.StarUp,
                var n when n.StartsWith("gem-inlay") => SmithMode.Inlay,
                var n when n.StartsWith("gem-craft") => SmithMode.GemCraft,
                var n when n.StartsWith("gem-fuse") => SmithMode.GemFuse,
                _ => SmithMode.Inlay,
            };
            hud.OpenSmith(mode);
            switch (name)
            {
                case "gem-socket":
                    Put(14);
                    Put(hammer, 1);
                    break;
                case "gem-socket-done":
                    // Búa Đục Lỗ Đặc Biệt: chắc chắn thành công, ảnh có lỗ thứ 4 vừa đục.
                    Put(14);
                    Put(hammerTop, 1);
                    Call(smith, "SmithBegin");
                    break;
                case "gem-star":
                case "gem-star-done":
                    Put(14);
                    Put(dust, 5);
                    if (name == "gem-star-done") Call(smith, "SmithBegin");
                    break;
                case "gem-inlay":
                case "gem-inlay-done":
                    Put(14);
                    Put(power);
                    if (name == "gem-inlay-done") Call(smith, "SmithBegin");
                    break;
                case "gem-inlay-info":
                    Put(14);
                    Call(smith, "SocketInfo", 0);
                    break;
                case "gem-inlay-ask":
                    Put(14);
                    Call(smith, "AskUnsocket", 0);
                    break;
                case "gem-inlay-removed":
                    Put(14);
                    Call(smith, "SendUnsocket", 0);
                    break;
                case "gem-inlay-bag":
                    Put(14);
                    Call(smith, "SmithTab", 1);
                    break;
                case "gem-craft":
                    Call(smith, "CraftLevel", 2);
                    break;
                case "gem-craft-done":
                    Call(smith, "CraftLevel", 2);
                    Call(smith, "SmithBegin");
                    break;
                case "gem-craft-short":
                    Call(smith, "CraftLevel", 3);
                    break;
                case "gem-fuse":
                case "gem-fuse-done":
                    Put(power, 3);
                    if (name == "gem-fuse-done") Call(smith, "SmithBegin");
                    break;
                case "gem-item-gear":
                case "gem-item-gear-end":
                    Call(smith, "SmithTab", 1);
                    Call(smith, "SmithBagInfo", 14);
                    if (name == "gem-item-gear-end")
                    {
                        await Task.Delay(100);
                        FindDeep(screen.Root, "ItemInfo").GetComponentInChildren<UnityEngine.UI.ScrollRect>().verticalNormalizedPosition = 0;
                    }
                    break;
                case "gem-item-gem":
                case "gem-bag-broken":
                    Call(smith, "SmithTab", 1);
                    if (name == "gem-bag-broken") break;
                    Call(smith, "SmithBagInfo", hp);
                    break;
            }
            await Task.Delay(200);
            return true;
        }

        static bool IsGemScreen(string name) => GemScreens.Contains(name);
    }
}
