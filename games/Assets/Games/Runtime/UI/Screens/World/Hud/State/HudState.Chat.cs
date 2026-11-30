using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public static readonly string[] ChatChannels = { "Chung", "Lân cận", "Thế giới", "Sứ quân", "Riêng", "Hệ thống" };
        public const int ChatAll = 0, ChatNear = 1, ChatWorld = 2, ChatClan = 3, ChatPrivate = 4, ChatSystem = 5;

        public sealed class ChatLine
        {
            public int Channel;
            public string Name = "", Text = "";
        }

        public List<ChatLine> ChatLines = new List<ChatLine>();
        public int WorldChatPrice = 1;
        public bool HideWorldChat;
    }
}
