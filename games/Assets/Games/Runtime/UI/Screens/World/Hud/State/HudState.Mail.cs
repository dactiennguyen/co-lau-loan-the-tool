using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Text;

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
            public string Title = "", Sender = L.T("mail.sender.system"), Time = "";
            public bool Read, Claimed, Gift;
            /// <summary>Mã thư của server (chế độ Online); 0 với thư giả.</summary>
            public ulong Id;
            /// <summary>Thư hết hạn: không nhận quà được nữa.</summary>
            public bool Expired;

            /// <summary>Còn quà nhận được (luật Xoá một thư của server: thư này không xoá).</summary>
            public bool Claimable => Gift && !Claimed && !Expired;
        }

        public List<Mail> Mails = new List<Mail>();

        /// <summary>Nội dung thư đã mở. Online: chỉ có sau MailContent; chưa có thì ô nội dung hiện "Đang tải nội dung…".</summary>
        public Dictionary<Mail, MailExtra> MailExtras = new Dictionary<Mail, MailExtra>();

        /// <summary>Một thư ở tab Thư đã gửi.</summary>
        public sealed class SentMail
        {
            public string To = "", Title = "", Body = "", Time = "";
            /// <summary>Người nhận đã nhận quà ("ĐÃ NHẬN").</summary>
            public bool Received;
            public List<ItemStack> Items = new List<ItemStack>();
        }

        public List<SentMail> SentMails = new List<SentMail>();

        /// <summary>Tab đang mở của Hòm thư (0 Danh sách thư, 1 Thư đã gửi, 2 Gửi thư), thư đang chọn của hai tab đầu: giữ khi
        /// cửa sổ vẽ lại vì gói server.</summary>
        public int MailTab;
        public Mail MailSelected;
        public SentMail SentSelected;

        /// <summary>Ô của tab Gửi thư: giữ khi cửa sổ vẽ lại; gửi được thì xoá.</summary>
        public string MailTo = "", MailSubject = "", MailBody = "";
        /// <summary>Món đính kèm: ô túi, số lượng (tối đa 6).</summary>
        public List<(int slot, int quantity)> MailAttach = new List<(int, int)>();
        /// <summary>Mã món lúc đính kèm, theo ô túi: túi đổi (xếp túi, gói server) mà ô đó thành món khác thì bỏ, không gửi nhầm.</summary>
        public Dictionary<int, int> MailAttachItem = new Dictionary<int, int>();

        /// <summary>Gửi thư được (Online: MailSendResult 0): xoá các ô của tab Gửi thư.</summary>
        public void ClearMailForm()
        {
            MailTo = MailSubject = MailBody = "";
            MailAttach.Clear();
            MailAttachItem.Clear();
        }
    }
}
