using System.Collections.Generic;
using Games.Core.Friends;
using Games.Core.Map;
using Games.Core.Players;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed partial class WorldScreen
    {
        RemoteFriends _friends;

        // Chế độ Online (bước 6): bạn bè và chat riêng khi màn đang hiện. Tin riêng tới lúc màn ẩn (trong trận) lấy lại khi hiện.
        void AttachFriends(RemoteFriends friends)
        {
            if (_friends == friends) return;
            if (_friends != null)
            {
                _friends.FriendsReceived -= OnFriends;
                _friends.WhisperReceived -= OnWhisper;
            }
            _friends = friends;
            _hud.FriendHandler = null;
            if (_friends == null) return;
            _friends.FriendsReceived += OnFriends;
            _friends.WhisperReceived += OnWhisper;
            _hud.FriendHandler = new RemoteFriendHandler(_friends);
            // Danh sách của server (trống tới khi mở cửa sổ Bạn bè lần đầu), không để bạn mẫu của nguồn giả.
            _hud.SetFriends(HudFriends.FromServer(_friends.Friends));
            foreach (WhisperMessage m in _friends.TakeBacklog()) OnWhisper(m);
        }

        void OnFriends(IReadOnlyList<FriendRow> rows) => _hud.SetFriends(HudFriends.FromServer(rows));

        void OnWhisper(WhisperMessage m) => _hud.HearWhisper(m);

        /// <summary>
        /// Kết bạn với người chơi khác gần nhất trong khu (chế độ Online). Game gốc kết bạn từ menu của ô mục tiêu ("Kết bạn",
        /// <c>c2s/1197</c>); bản làm lại chưa có menu đó nên tạm dùng menu Editor Games › Mạng. Trả tên người đã gửi, null nếu
        /// không gửi được.
        /// </summary>
        public string AddNearestPlayerAsFriend()
        {
            if (_friends == null || _players == null || _view == null) return null;
            PlayerInfo best = null;
            float bestD = float.MaxValue;
            foreach (PlayerInfo p in _players.Players.Values)
            {
                float d = (new Vector2(p.X, p.Y) * MapSpec.ClientPerServer - _view.Feet).sqrMagnitude;
                if (d < bestD) (best, bestD) = (p, d);
            }
            if (best == null) return null;
            return _hud.AddFriend((long)best.Id, best.Name, best.Level, true).Length == 0 ? best.Name : null;
        }
    }
}
