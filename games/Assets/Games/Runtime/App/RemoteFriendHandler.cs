using System;
using Games.Core.Friends;
using Games.UI.Screens;

namespace Games
{
    /// <summary>
    /// Bạn bè và chat riêng của HUD ở chế độ Online: chuyển lời gọi của cửa sổ thành gói của <see cref="RemoteFriends"/>
    /// (FriendList 170, FriendAdd 171, FriendRemove 172, Whisper 173). Gửi được thì trả "", kết quả về bằng gói server.
    /// </summary>
    public sealed class RemoteFriendHandler : IFriendHandler
    {
        readonly RemoteFriends _friends;

        public RemoteFriendHandler(RemoteFriends friends) => _friends = friends ?? throw new ArgumentNullException(nameof(friends));

        static string Sent(bool ok) => ok ? "" : RemoteWorldSource.Lost;

        public void Opened() => _friends.RequestList();

        public string Add(long id) => id > 0 ? Sent(_friends.Add((ulong)id)) : "";

        public string Remove(long id) => id > 0 ? Sent(_friends.Remove((ulong)id)) : "";

        public string Whisper(long id, string text) => id > 0 ? Sent(_friends.Whisper((ulong)id, text)) : "";
    }
}
