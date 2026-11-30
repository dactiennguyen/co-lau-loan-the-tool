using System.Collections.Generic;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class MailExtra
        {
            public string body = "";
            public List<ItemStack> items = new List<ItemStack>();
        }

        public sealed class Mail
        {
            public string title = "", sender = "Hệ Thống", time = "";
            public bool read, claimed, gift;
        }

        public List<Mail> mails = new List<Mail>();

        public Dictionary<Mail, MailExtra> mailExtras = new Dictionary<Mail, MailExtra>();
    }
}
