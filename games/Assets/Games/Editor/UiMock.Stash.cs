using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Text;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        // Món mẫu: trang bị (285, 110, 60, 200, 300), đá và nguyên liệu xếp chồng, rương.
        static ItemStack StashGear(int id, int plus, Quality quality, bool locked) =>
            new ItemStack { ItemId = id, Quantity = 1, Durability = 240, Plus = plus, Quality = quality, Locked = locked };

        static ItemStack StashPile(int id, int quantity, bool locked = false) => new ItemStack { ItemId = id, Quantity = quantity, Durability = -1, Locked = locked };

        /// <summary>Kho đồ (docs/app/hud-windows.md#kho-đồ) với túi và kho mẫu: mở sẵn; chạm món trong kho (-withdraw); Cất vào một chồng,
        /// hộp số lượng (-quantity); kho trống (-empty). Trả null: cửa sổ đã mở ở đây.</summary>
        static string MockStash(WorldHud hud, string part)
        {
            const int Pile = 3;
            HudState s = hud.State;
            s.Stash.Slots = new ItemStack[30];
            AfterShot.Add(() => s.Stash.Slots = new ItemStack[0]);
            s.Items.Bag.Clear();
            s.Items.Bag.AddRange(new[]
            {
                StashGear(285, 4, Quality.Rare, false), StashGear(110, 0, Quality.Common, false), StashGear(60, 2, Quality.Precious, true),
                StashPile(601, 48), StashPile(607, 120), StashPile(746, 3, true), null, StashPile(417, 36, true),
            });
            if (part != "stash-empty")
            {
                ItemStack[] kept =
                {
                    StashGear(300, 12, Quality.Epic, true), StashGear(200, 8, Quality.Rare, true), StashGear(292, 0, Quality.Epic, true), StashPile(417, 250),
                    StashPile(744, 5), StashPile(607, 999, true),
                };
                kept.CopyTo(s.Stash.Slots, 0);
                s.Stash.Slots[10] = StashPile(16, 2, true);
            }
            hud.Open("stash");
            if (part == "stash-withdraw") ClickDeep(FindDeep(hud.Windows.CurrentRoot, "StashGrid"), "Item 0");
            if (part == "stash-quantity")
            {
                ClickDeep(FindDeep(hud.Windows.CurrentRoot, "BagGrid"), "Item " + Pile);
                ClickDeep(FindDeep(hud.Windows.CurrentRoot, "ItemInfo"), L.T("stash.button.deposit"));
            }
            return null;
        }
    }
}
