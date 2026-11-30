using System;
using System.Collections.Generic;
using Games.Core.Specs;
using A = Games.Core.Specs.ItemActionSpec;
using Q = Games.Core.Specs.ItemActionSpec.Quantity;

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

        public static bool HasQuality(int type, int quality) => ItemSpec.Quality.Types.Contains(type) && quality >= 0 && quality <= ItemSpec.Quality.Max;

        public static string Title(string name, int plus) => ShowPlus(plus) ? name + " +" + plus : name;

        public static bool Wearable(int type) => type >= 0 && type <= A.MaxEquipType;

        public static bool Worn(int durability, int maxDurability) => maxDurability > 0 && durability < maxDurability;

        public static bool CanRepair(int durability, int maxDurability, int hammers) => Worn(durability, maxDurability) && hammers >= 1;

        public static string RepairLine(int hammers) => hammers >= 1 ? A.RepairNeed + hammers + A.RepairNeedEnd : A.RepairNever;

        public static List<ItemAction> Actions(int type, bool worn, bool canRepair)
        {
            var list = new List<ItemAction>();
            if (worn)
            {
                list.Add(ItemAction.Unequip);
                if (canRepair) list.Add(ItemAction.Repair);
                return list;
            }
            if (type == A.TitleType) list.Add(ItemAction.Use);
            else if (Wearable(type))
            {
                list.Add(ItemAction.Equip);
                if (canRepair) list.Add(ItemAction.Repair);
            }
            else list.Add(type == A.OpenType ? ItemAction.Open : ItemAction.Use);
            list.Add(ItemAction.Drop);
            return list;
        }

        public static string Label(ItemAction a) => a switch
        {
            ItemAction.Use => A.Use,
            ItemAction.Equip => A.Equip,
            ItemAction.Unequip => A.Unequip,
            ItemAction.Repair => A.Repair,
            ItemAction.Drop => A.Drop,
            _ => A.Open,
        };

        public static string DropAsk(string name) => A.DropAsk + name + A.DropAskEnd;

        public static string RepairAsk(string name, int hammers) => A.RepairAsk + name + A.RepairAskMid + hammers + A.RepairAskEnd;

        public static string BindAsk(string name, bool unlocked) => unlocked ? A.BindAsk + name + A.BindAskEnd : null;

        public static int OpenCheck(int fee, int currency, long xu, long xuLock)
        {
            if (fee < 1 || currency > A.OpenFee.CurrencyXu) return A.OpenFee.Free;
            if (xu < 0) return A.OpenFee.Enough;
            if (currency == A.OpenFee.CurrencyXu) return xu < fee ? A.OpenFee.NoXu : A.OpenFee.Enough;
            return xuLock < fee ? A.OpenFee.NoXuLock : A.OpenFee.Enough;
        }

        public static string OpenAsk(string name, int fee, int currency) =>
            A.OpenFee.Ask + name + A.OpenFee.AskMid + fee + " " + (currency == A.OpenFee.CurrencyXu ? A.OpenFee.Xu : A.OpenFee.XuLock) + A.OpenFee.AskEnd;

        public static string Quantity(long n)
        {
            if (n < Q.Plain) return n.ToString(System.Globalization.CultureInfo.InvariantCulture);
            long div = n >= Q.Billion ? Q.Billion : n >= Q.Million ? Q.Million : Q.Thousand;
            string unit = n >= Q.Billion ? Q.Ty : n >= Q.Million ? Q.Tr : Q.K;
            long whole = n / div, tenth = (n - whole * div) * 10 / div;
            return tenth > 0 ? whole + Q.Dot + tenth + unit : whole + unit;
        }
    }
}
