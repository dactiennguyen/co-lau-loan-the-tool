using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Common;
using Games.Core.Text;
using ActionQuantity = Games.Core.Items.ItemActionSpec.Quantity;

namespace Games.Core.Items
{
    public enum ItemAction
    {
        Use,
        Equip,
        Unequip,
        Repair,
        Drop,
        Open,
    }

    public static class ItemSlotRules
    {
        public static int Rows(int open, int cols) => cols <= 0 ? 0 : Math.Max(0, open) / cols + 1;

        public static bool Locked(int index, int open) => index >= open;

        public static bool ShowPlus(int plus) => plus >= 1;

        public const int StackableMin = 2;

        public static bool ShowQuantity(int maxStack, int quantity) => maxStack >= StackableMin && quantity >= 1;

        public static int Element(int itemElement, int templateElement) => itemElement >= 1 ? itemElement : templateElement;

        public static int ElementCell(int element) => element >> ItemSpec.ElementCellShift;

        public static bool Broken(int durability, int maxDurability) => durability == 0 && maxDurability > 0;

        public static bool HasQuality(int type, Quality quality) => ItemSpec.Quality.Types.Contains(type) && quality >= Quality.Common && quality <= ItemSpec.Quality.Max;

        public static string Title(string name, int plus) => ShowPlus(plus) ? name + " +" + plus : name;

        public static bool Wearable(int type) => type >= 0 && type <= ItemActionSpec.MaxEquipType;

        public static bool Worn(int durability, int maxDurability) => maxDurability > 0 && durability < maxDurability;

        public static bool CanRepair(int durability, int maxDurability, int hammers) => Worn(durability, maxDurability) && hammers >= 1;

        public static string RepairLine(int hammers) => hammers >= 1 ? ItemActionSpec.RepairNeed + hammers + ItemActionSpec.RepairNeedEnd : ItemActionSpec.RepairNever;

        /// <param name="ended">Cải trang đã hết hạn: không mặc lại được.</param>
        public static List<ItemAction> Actions(int type, bool worn, bool canRepair, bool ended = false)
        {
            var list = new List<ItemAction>();
            if (worn)
            {
                list.Add(ItemAction.Unequip);
                if (canRepair) list.Add(ItemAction.Repair);
                return list;
            }
            if (type == ItemActionSpec.TitleType) list.Add(ItemAction.Use);
            else if (Wearable(type))
            {
                if (!ended) list.Add(ItemAction.Equip);
                if (canRepair) list.Add(ItemAction.Repair);
            }
            else list.Add(type == ItemActionSpec.OpenType ? ItemAction.Open : ItemAction.Use);
            list.Add(ItemAction.Drop);
            return list;
        }

        public static string Label(ItemAction a) => a switch
        {
            ItemAction.Use => ItemActionSpec.Use,
            ItemAction.Equip => ItemActionSpec.Equip,
            ItemAction.Unequip => ItemActionSpec.Unequip,
            ItemAction.Repair => ItemActionSpec.Repair,
            ItemAction.Drop => ItemActionSpec.Drop,
            _ => ItemActionSpec.Open,
        };

        public static string DropAsk(string name) => ItemActionSpec.DropAsk + name + ItemActionSpec.DropAskEnd;

        public static string RepairAsk(string name, int hammers) => ItemActionSpec.RepairAsk + name + ItemActionSpec.RepairAskMid + hammers + ItemActionSpec.RepairAskEnd;

        public static string? BindAsk(string name, bool unlocked) => unlocked ? ItemActionSpec.BindAsk + name + ItemActionSpec.BindAskEnd : null;

        public static int OpenCheck(int fee, int currency, long xu, long xuLock)
        {
            if (fee < 1 || currency > ItemActionSpec.OpenFee.CurrencyXu) return ItemActionSpec.OpenFee.Free;
            if (xu < 0) return ItemActionSpec.OpenFee.Enough;
            if (currency == ItemActionSpec.OpenFee.CurrencyXu) return xu < fee ? ItemActionSpec.OpenFee.NoXu : ItemActionSpec.OpenFee.Enough;
            return xuLock < fee ? ItemActionSpec.OpenFee.NoXuLock : ItemActionSpec.OpenFee.Enough;
        }

        public static string OpenAsk(string name, int fee, int currency) =>
            ItemActionSpec.OpenFee.Ask + name + ItemActionSpec.OpenFee.AskMid + fee + " " + (currency == ItemActionSpec.OpenFee.CurrencyXu ? ItemActionSpec.OpenFee.Xu : ItemActionSpec.OpenFee.XuLock) + ItemActionSpec.OpenFee.AskEnd;

        public static string Quantity(long n)
        {
            if (n < ActionQuantity.Plain) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long div = n >= ActionQuantity.Billion ? ActionQuantity.Billion : n >= ActionQuantity.Million ? ActionQuantity.Million : ActionQuantity.Thousand;
            string unit = n >= ActionQuantity.Billion ? ActionQuantity.Ty : n >= ActionQuantity.Million ? ActionQuantity.Tr : ActionQuantity.K;
            long whole = n / div, tenth = (n - whole * div) * 10 / div;
            return tenth > 0 ? whole + ActionQuantity.Dot + tenth + unit : whole + unit;
        }
    }
}
