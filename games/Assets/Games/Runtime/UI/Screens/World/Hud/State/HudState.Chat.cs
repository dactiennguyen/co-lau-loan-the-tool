using System.Collections.Generic;
using Games.Core.Text;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public ChatState Chat { get; } = new ChatState();
    }

    public sealed class ChatState
    {
        public static readonly IReadOnlyList<string> ChatChannels = new TextList("chat.channel.all", "chat.channel.near", "chat.channel.world",
            "chat.channel.clan", "chat.channel.private", "chat.channel.system");
        public const int ChatAll = 0, ChatNear = 1, ChatWorld = 2, ChatClan = 3, ChatPrivate = 4, ChatSystem = 5;

        // docs/app/hud-windows.md#kênh-chat-đọc-tĩnh-0312
        public static string ChatChannelName(int channel) =>
            channel >= 0 && channel < ChatChannels.Count ? ChatChannels[channel] : ChatChannels[ChatAll];

        public sealed class ChatLine
        {
            public int Channel;
            public string Name = "", Text = "";

            /// <summary>Tin riêng: mã và tên người để trả lời (người gửi, hay người nhận nếu là tin của mình); 0 với kênh khác.</summary>
            public long PeerId;

            public string PeerName = "";

            /// <summary>Mã nhân vật người nói (0: server, tin của mình lúc Offline); tin của người bị chặn chat bị bỏ theo mã này.</summary>
            public long SenderId;
        }

        public List<ChatLine> Lines = new List<ChatLine>();
        public int WorldPrice = 1;
        public bool HideWorld;
    }
}
