using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public static readonly string[] ChatChannels = { "Chung", "Lân cận", "Thế giới", "Sứ quân", "Riêng", "Hệ thống" };
        public const int ChatAll = 0, ChatNear = 1, ChatWorld = 2, ChatClan = 3, ChatPrivate = 4, ChatSystem = 5;

        // docs/app/hud-windows.md#kênh-chat-đọc-tĩnh-0312
        public static string ChatChannelName(int channel) =>
            channel >= 0 && channel < ChatChannels.Length ? ChatChannels[channel] : ChatChannels[ChatAll];

        public sealed class ChatLine
        {
            public int Channel;
            public string Name = "", Text = "";

            /// <summary>Tin riêng: mã và tên người để trả lời (người gửi, hay người nhận nếu là tin của mình); 0 với kênh khác.</summary>
            public long PeerId;

            public string PeerName = "";
        }

        public List<ChatLine> ChatLines = new List<ChatLine>();
        public int WorldChatPrice = 1;
        public bool HideWorldChat;
    }
}
