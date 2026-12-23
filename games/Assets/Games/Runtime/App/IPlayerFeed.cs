using System.Collections.Generic;
using Games.Core.Players;

namespace Games
{
    public interface IPlayerFeed
    {
        void Poll(long nowMs, List<MapPlayer> entered, List<PlayerMove> moved, List<int> left);
    }

    /// <summary>
    /// Nguồn biết một người vừa báo rời (<c>left</c> của <see cref="IPlayerFeed.Poll"/>) chỉ khuất vì đang trong trận: còn ở khu,
    /// hết trận sẽ báo vào lại. <c>MapPlayerLayer</c> ẩn hình người đó thay vì huỷ rồi dựng lại; danh sách người
    /// (<see cref="PlayerRoster"/>) vẫn bỏ họ như cũ nên không chọn, không chạm được.
    /// </summary>
    public interface IPlayerAway
    {
        /// <summary>Người <paramref name="id"/> còn ở khu của bản đồ này và đang trong trận.</summary>
        bool Away(int id);
    }
}
