using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;

namespace Games.Core.Mail
{
    /// <summary>Đầu thư (MailList, MailNew): như <c>s2c/1215</c> của game gốc.</summary>
    public sealed class MailHeader
    {
        public ulong Id;
        public string Title = "", Sender = "";
        public bool Read, HasGift, Claimed, Expired;
        /// <summary>Giờ gửi, hết hạn lúc (ms Unix; 0 không hết hạn).</summary>
        public ulong SentAt, ExpiresAt;

        /// <summary>Còn quà nhận được: server không xoá thư này (game-server/docs/rules/mail.md, Xoá một thư).</summary>
        public bool Claimable => HasGift && !Claimed && !Expired;
    }

    /// <summary>Một món trong thư (MailContent, MailSentList): như một món của Bag, không có ô.</summary>
    public sealed class MailItem
    {
        public uint ItemId;
        public string Name = "";
        public int Quantity = 1;
        public bool Locked;
        public int Plus, Element;
        public Quality Quality;
        /// <summary>Chỉ số món (<see cref="ItemStatLines"/>): (mã it0, tổng).</summary>
        public List<KeyValuePair<int, int>> Stats = new List<KeyValuePair<int, int>>();
        /// <summary>Đuôi đá (giao thức 21, <see cref="ItemGemTail"/>).</summary>
        public int Holes, Stars;
        public List<GemSocket> Gems = new List<GemSocket>();
    }

    /// <summary>Nội dung một thư (MailContent): tiền ở hai trường riêng (Xu, Kim) thay cho vật phẩm tiền của game gốc.</summary>
    public sealed class MailContent
    {
        public ulong Id;
        public string Title = "", Body = "", Sender = "";
        public bool Claimed, Expired;
        public ulong Xu, Kim;
        public List<MailItem> Items = new List<MailItem>();
    }

    /// <summary>Một thư đã gửi (MailSentList): trạng thái 0 chưa nhận, 2 đã nhận.</summary>
    public sealed class SentMail
    {
        public const int Waiting = 0, Received = 2;
        public ulong Id;
        public string To = "", Title = "", Body = "";
        public ulong SentAt;
        public int Status;
        public List<MailItem> Items = new List<MailItem>();
    }

    /// <summary>
    /// Gói Hòm thư 80–87 (game-server/README.md, bảng Giao thức; game-server/docs/rules/mail.md). Vector byte:
    /// game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class MailMessages
    {
        /// <summary>Gửi được tối đa 6 món một thư (luật Gửi thư của server).</summary>
        public const int SendItemsMax = 6;

        /// <summary>Phí gửi thư (Xu), luật Gửi thư của server.</summary>
        public const long SendFee = 1000;

        /// <summary>MailOpen 81, MailClaim 82, MailDelete 84: <c>u64 mã thư</c>.</summary>
        public static byte[] MailId(ulong id) => new PacketWriter().U64(id).ToArray();

        public static ulong MailId(byte[] payload)
        {
            var r = new PacketReader(payload);
            ulong id = r.U64();
            r.End();
            return id;
        }

        /// <summary>MailSend 86: <c>str người nhận, str chủ đề, str nội dung, u8 n, n × {u8 ô túi, u16 số lượng}</c>.</summary>
        public static byte[] MailSend(string to, string title, string body, IReadOnlyList<(int slot, int quantity)>? items)
        {
            int n = items?.Count ?? 0;
            PacketWriter w = new PacketWriter().Str(to).Str(title).Str(body).U8(Math.Min(n, 255));
            if (items != null)
                for (int i = 0; i < n && i < 255; i++) w.U8(items[i].slot).U16(items[i].quantity);
            return w.ToArray();
        }

        public static (string to, string title, string body, List<(int slot, int quantity)> items) MailSend(byte[] payload)
        {
            var r = new PacketReader(payload);
            string to = r.Str(), title = r.Str(), body = r.Str();
            var items = new List<(int, int)>();
            for (int i = r.U8(); i > 0; i--) items.Add((r.U8(), r.U16()));
            r.End();
            return (to, title, body, items);
        }

        static MailHeader ReadHeader(PacketReader r) => new MailHeader
        {
            Id = r.U64(), Title = r.Str(), Sender = r.Str(), Read = r.U8() != 0, HasGift = r.U8() != 0, Claimed = r.U8() != 0,
            Expired = r.U8() != 0, SentAt = r.U64(), ExpiresAt = r.U64(),
        };

        static PacketWriter WriteHeader(PacketWriter w, MailHeader h) =>
            w.U64(h.Id).Str(h.Title).Str(h.Sender).U8(h.Read ? 1 : 0).U8(h.HasGift ? 1 : 0).U8(h.Claimed ? 1 : 0).U8(h.Expired ? 1 : 0)
                .U64(h.SentAt).U64(h.ExpiresAt);

        /// <summary>MailList 80: <c>u8 n</c>, n đầu thư, mới trước, tối đa 50.</summary>
        public static List<MailHeader> MailList(byte[] payload)
        {
            var r = new PacketReader(payload);
            var list = new List<MailHeader>();
            for (int i = r.U8(); i > 0; i--) list.Add(ReadHeader(r));
            r.End();
            return list;
        }

        public static byte[] MailList(IReadOnlyList<MailHeader> list)
        {
            var w = new PacketWriter().U8(list.Count);
            foreach (MailHeader h in list) WriteHeader(w, h);
            return w.ToArray();
        }

        /// <summary>MailNew 83: một đầu thư.</summary>
        public static MailHeader MailNew(byte[] payload)
        {
            var r = new PacketReader(payload);
            MailHeader h = ReadHeader(r);
            r.End();
            return h;
        }

        public static byte[] MailNew(MailHeader h) => WriteHeader(new PacketWriter(), h).ToArray();

        static MailItem ReadItem(PacketReader r)
        {
            var it = new MailItem
            {
                ItemId = r.U32(), Name = r.Str(), Quantity = r.U16(), Locked = r.U8() != 0, Plus = r.U8(), Element = r.U8(), Quality = (Quality)r.U8(),
            };
            ItemGemTail.Read(r, out it.Holes, out it.Stars, it.Gems);
            it.Stats = ItemStatLines.Read(r);
            return it;
        }

        static PacketWriter WriteItem(PacketWriter w, MailItem it) =>
            ItemStatLines.Write(ItemGemTail.Write(w.U32(it.ItemId).Str(it.Name).U16(it.Quantity).U8(it.Locked ? 1 : 0).U8(it.Plus).U8(it.Element)
                .U8((int)it.Quality), it.Holes, it.Stars, it.Gems), it.Stats);

        /// <summary>MailContent 81: <c>u64 mã, str tiêu đề, str nội dung, str người gửi, u8 đã nhận, u8 hết hạn, u64 Xu,
        /// u64 Kim, u8 n</c>, n món <c>u32 mã, str tên, u16 số lượng, u8 khoá, u8 cấp cường hoá, u8 hệ, u8 phẩm chất</c> + đuôi đá
        /// (<see cref="ItemGemTail"/>) + chỉ số món (<see cref="ItemStatLines"/>).</summary>
        public static MailContent MailContent(byte[] payload)
        {
            var r = new PacketReader(payload);
            var m = new MailContent
            {
                Id = r.U64(), Title = r.Str(), Body = r.Str(), Sender = r.Str(), Claimed = r.U8() != 0, Expired = r.U8() != 0, Xu = r.U64(),
                Kim = r.U64(),
            };
            for (int i = r.U8(); i > 0; i--) m.Items.Add(ReadItem(r));
            r.End();
            return m;
        }

        public static byte[] MailContent(MailContent m)
        {
            PacketWriter w = new PacketWriter().U64(m.Id).Str(m.Title).Str(m.Body).Str(m.Sender).U8(m.Claimed ? 1 : 0).U8(m.Expired ? 1 : 0)
                .U64(m.Xu).U64(m.Kim).U8(m.Items.Count);
            foreach (MailItem it in m.Items) WriteItem(w, it);
            return w.ToArray();
        }

        /// <summary>MailClaimed 82, MailDeleted 84: <c>u64 mã thư, u8 được (1) hay không (0)</c>.</summary>
        public static (ulong id, bool ok) Result(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U64(), r.U8() != 0);
            r.End();
            return v;
        }

        public static byte[] Result(ulong id, bool ok) => new PacketWriter().U64(id).U8(ok ? 1 : 0).ToArray();

        /// <summary>MailUnread 85: <c>u8</c> 1 khi còn thư chưa đọc (chấm đỏ của nút Thư).</summary>
        public static bool Unread(byte[] payload)
        {
            var r = new PacketReader(payload);
            bool v = r.U8() != 0;
            r.End();
            return v;
        }

        public static byte[] Unread(bool any) => new PacketWriter().U8(any ? 1 : 0).ToArray();

        /// <summary>MailSendResult 86: <c>u8 kết quả (0 đã gửi, 1 không gửi được), str lời</c>.</summary>
        public static (bool sent, string text) SendResult(byte[] payload)
        {
            var r = new PacketReader(payload);
            var v = (r.U8() == 0, r.Str());
            r.End();
            return v;
        }

        public static byte[] SendResult(bool sent, string text) => new PacketWriter().U8(sent ? 0 : 1).Str(text).ToArray();

        /// <summary>MailSentList 87: <c>u8 n</c>, mỗi thư <c>u64 mã thư, str người nhận, str chủ đề, str nội dung, u64 giờ gửi, u8 trạng
        /// thái, u8 k</c>, k món.</summary>
        public static List<SentMail> SentList(byte[] payload)
        {
            var r = new PacketReader(payload);
            var list = new List<SentMail>();
            for (int i = r.U8(); i > 0; i--)
            {
                var s = new SentMail { Id = r.U64(), To = r.Str(), Title = r.Str(), Body = r.Str(), SentAt = r.U64(), Status = r.U8() };
                for (int k = r.U8(); k > 0; k--) s.Items.Add(ReadItem(r));
                list.Add(s);
            }
            r.End();
            return list;
        }

        public static byte[] SentList(IReadOnlyList<SentMail> list)
        {
            var w = new PacketWriter().U8(list.Count);
            foreach (SentMail s in list)
            {
                w.U64(s.Id).Str(s.To).Str(s.Title).Str(s.Body).U64(s.SentAt).U8(s.Status).U8(s.Items.Count);
                foreach (MailItem it in s.Items) WriteItem(w, it);
            }
            return w.ToArray();
        }
    }
}
