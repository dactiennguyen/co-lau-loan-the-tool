using System;
using Games.Core.Character;
using Games.Core.Items;
using Games.Core.Stash;
using Games.UI.Screens;

namespace Games
{
    /// <summary>Cửa sổ Kho đồ ở chế độ Online: lệnh gửi qua <see cref="RemoteStash"/>, gói Stash đổ vào <see cref="HudState.Stash"/>.</summary>
    public sealed class RemoteStashHandler : IStashHandler
    {
        readonly RemoteStash _stash;

        public RemoteStashHandler(RemoteStash stash) => _stash = stash ?? throw new ArgumentNullException(nameof(stash));

        public bool Waiting => _stash.Waiting;

        static string Sent(bool ok) => ok ? "" : RemoteWorldSource.Lost;

        public string Deposit(ItemStack it, int bagSlot, int quantity) => Sent(_stash.Deposit(bagSlot, ServerItemIds.ServerItemId(it.ItemId), quantity));

        public string Withdraw(ItemStack it, int stashSlot, int quantity) => Sent(_stash.Withdraw(stashSlot, ServerItemIds.ServerItemId(it.ItemId), quantity));

        public string Sort() => Sent(_stash.Sort());

        public void Apply(HudState s)
        {
            StashInfo info = _stash.Info;
            var slots = new ItemStack[info != null ? info.Capacity : 0];
            if (info != null)
                foreach (StashRow row in info.Rows)
                    if (row.Item.Slot < slots.Length) slots[row.Item.Slot] = Stack(row);
            s.Stash.Slots = slots;
        }

        static ItemStack Stack(StashRow row)
        {
            DurabilityRow? durability = row.MaxDurability > 0 ? new DurabilityRow(DurabilityRow.Stash, row.Item.Slot, row.Durability, row.MaxDurability) : null;
            ItemStack it = RemoteWorldSource.Stack(row.Item, durability);
            it.Term = row.Term;
            return it;
        }
    }
}
