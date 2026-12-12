using Games.Core.Clan;

namespace Games.UI.Screens
{
    public sealed partial class WorldHud
    {
        /// <summary>
        /// Lịch sử kênh sứ quân (ClanChat, game-server/docs/rules/clan.md#lịch-sử-chat): <see cref="ClanChatHistory.Replace"/> thì bỏ mọi dòng
        /// kênh Sứ quân trong cửa sổ chat rồi thêm các dòng (cũ trước), như <c>com.mh.d.sqf.a(Z, sqh[])</c> 0x1c3fbf0 của game gốc (cờ 1:
        /// <c>sqf.f(3)</c> xoá kênh 3). Các dòng chỉ vào cửa sổ chat, không hiện lại trên khung chat nhỏ [project đặt]. Người bị chặn chat
        /// bị bỏ như dòng chat thường.
        /// </summary>
        public void HearClanHistory(ClanChatHistory h)
        {
            if (h == null) return;
            if (h.Replace) State.Chat.Lines.RemoveAll(l => l.Channel == ChatState.ChatClan);
            foreach (ClanChatLine l in h.Lines)
            {
                long sender = (long)l.SenderId;
                if (State.Social.IsBlocked(sender)) continue;
                State.Chat.Lines.Add(new ChatState.ChatLine { Channel = ChatState.ChatClan, Name = l.Name, Text = l.Text, SenderId = sender });
            }
            State.Chat.Trim();
            _windows.ChatChanged();
        }
    }
}
