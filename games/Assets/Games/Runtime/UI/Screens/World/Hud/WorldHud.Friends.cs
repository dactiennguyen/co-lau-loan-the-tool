using System.Collections.Generic;
using Games.Core.Friends;
using Games.Core.Text;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bạn bè và chat riêng qua server (chế độ Online, bước 6 của docs/remake/client-server-plan.md). Mỗi hàm trả câu lỗi để
    /// báo người chơi, "" khi đã gửi; kết quả về bằng gói Friends, Whisper (danh sách, tin) và Notice (lời server).
    /// </summary>
    public interface IFriendHandler
    {
        /// <summary>Cửa sổ Bạn bè vừa mở: xin danh sách (như <c>c2s/1196</c> của game gốc).</summary>
        void Opened();

        string Add(long id);
        string Remove(long id);
        string Whisper(long id, string text);
    }

    /// <summary>Luật bạn bè và chat riêng phía HUD, không phụ thuộc giao diện (test được).</summary>
    public static class HudFriends
    {
        /// <summary>Xoá bạn. Online: gửi FriendRemove, danh sách đổi khi server trả Friends. Offline: xoá trên máy như trước.</summary>
        public static string Remove(HudState s, IFriendHandler online, HudState.Friend f)
        {
            if (f == null) return "";
            if (online != null) return online.Remove(f.Id);
            s.Friends.Remove(f);
            return "";
        }

        /// <summary>Kết bạn một chiều. Online: gửi FriendAdd (server báo Notice rồi Friends). Offline: thêm trên máy, câu như server.</summary>
        public static string Add(HudState s, IFriendHandler online, long id, string name, int level, bool isOnline)
        {
            if (online != null) return online.Add(id);
            foreach (HudState.Friend f in s.Friends)
                if (f.Id == id) return L.F("friends.error.already_added", ("name", f.Name));
            s.Friends.Add(new HudState.Friend { Id = id, Name = name ?? "", Level = level, Online = isOnline });
            return "";
        }

        /// <summary>Danh sách từ gói Friends (đã xếp người online trước rồi theo tên ở server).</summary>
        public static List<HudState.Friend> FromServer(IReadOnlyList<FriendRow> rows)
        {
            var list = new List<HudState.Friend>(rows.Count);
            foreach (FriendRow r in rows) list.Add(new HudState.Friend { Id = (long)r.Id, Name = r.Name, Level = r.Level, Online = r.Online });
            return list;
        }

        /// <summary>
        /// Dòng tab Riêng của một tin chat riêng. Tin người khác gửi: tên người gửi, trả lời người gửi. Tin của mình (server gửi
        /// lại, nhận ra bằng tên nhân vật của mình): "mình → người nhận", trả lời người nhận. Cách game gốc ghi tin của mình
        /// (chuỗi "Tin nhắn riêng @") chưa đo.
        /// </summary>
        public static ChatState.ChatLine Line(WhisperMessage m, string myName)
        {
            bool mine = !string.IsNullOrEmpty(myName) && m.FromName == myName && m.ToName != myName;
            return mine
                ? Mine(m.FromName, (long)m.To, m.ToName, m.Text)
                : new ChatState.ChatLine
                {
                    Channel = ChatState.ChatPrivate, Name = m.FromName, Text = m.Text, PeerId = (long)m.From, PeerName = m.FromName, SenderId = (long)m.From,
                };
        }

        public static ChatState.ChatLine Mine(string myName, long to, string toName, string text) => new ChatState.ChatLine
        {
            Channel = ChatState.ChatPrivate, Name = (myName ?? "") + " → " + (toName ?? ""), Text = text ?? "", PeerId = to, PeerName = toName ?? "",
        };
    }

    public sealed partial class WorldHud
    {
        /// <summary>Chế độ Online: bạn bè và chat riêng qua server. null: Offline, danh sách sửa trên máy, tin riêng của mình vào
        /// tab Riêng ngay.</summary>
        public IFriendHandler FriendHandler;

        internal void FriendsOpened() => FriendHandler?.Opened();

        internal string RemoveFriend(HudState.Friend f) => HudFriends.Remove(State, FriendHandler, f);

        /// <summary>Kết bạn với nhân vật <paramref name="id"/> (popup người chơi của game gốc: "Kết bạn", <c>c2s/1197</c>).</summary>
        public string AddFriend(long id, string name, int level, bool online)
        {
            string error = HudFriends.Add(State, FriendHandler, id, name, level, online);
            if (FriendHandler == null && error.Length == 0) _windows.FriendsChanged();
            return error;
        }

        /// <summary>Gửi một tin chat riêng; trả câu lỗi, "" khi đã gửi.</summary>
        internal string Whisper(long id, string name, string text)
        {
            if (FriendHandler != null) return FriendHandler.Whisper(id, text);
            Hear(HudFriends.Mine(_character != null ? _character.name : "", id, name, text));
            return "";
        }

        /// <summary>Danh sách bạn của server (gói Friends): thay danh sách và vẽ lại cửa sổ Bạn bè đang mở.</summary>
        public void SetFriends(List<HudState.Friend> list)
        {
            State.Friends = list ?? new List<HudState.Friend>();
            _windows.FriendsChanged();
        }

        /// <summary>Tin chat riêng của server (gói Whisper): vào tab Riêng.</summary>
        public void HearWhisper(WhisperMessage m) => Hear(HudFriends.Line(m, _character != null ? _character.name : ""));
    }
}
