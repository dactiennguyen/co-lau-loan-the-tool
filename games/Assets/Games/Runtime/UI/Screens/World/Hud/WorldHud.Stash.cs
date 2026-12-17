using Games.Core.Items;

namespace Games.UI.Screens
{
    /// <summary>Lệnh của cửa sổ Kho đồ; mỗi lệnh trả câu lỗi, hay "" khi đã gửi (kết quả về sau bằng <see cref="HudState.Stash"/>).</summary>
    public interface IStashHandler
    {
        /// <summary>Đã gửi lệnh, server chưa trả lời: cửa sổ giữ hộp chờ.</summary>
        bool Waiting { get; }
        string Deposit(ItemStack it, int bagSlot, int quantity);
        string Withdraw(ItemStack it, int stashSlot, int quantity);
        string Sort();
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: gửi lệnh Kho đồ; null: Offline.</summary>
        public IStashHandler StashHandler;

        /// <summary>Kho đồ vừa đổi (gói Stash): cập nhật cửa sổ đang mở.</summary>
        public void StashUpdated() => _windows.RefreshStash();
    }
}
