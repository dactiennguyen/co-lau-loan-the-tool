using System.Collections.Generic;
using Games.Core.Items;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class MailExtra
        {
            public string Body = "";
            public List<ItemStack> Items = new List<ItemStack>();
        }

        public sealed class Mail
        {
            public string Title = "", Sender = "Hệ Thống", Time = "";
            public bool Read, Claimed, Gift;
        }

        public List<Mail> Mails = new List<Mail>();

        public Dictionary<Mail, MailExtra> MailExtras = new Dictionary<Mail, MailExtra>();
    }
}
