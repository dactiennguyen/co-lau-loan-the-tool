using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Clan
{
    /// <summary>
    /// Chi tiết một sứ quân (lệnh 2, loại 2 Detail của s2c 250; như <c>sqn</c> của game gốc): hộp <c>com.g.r.sqbg</c> mở khi chạm một dòng
    /// danh sách (docs/app/events/22-su-quan.md#sqn-chi-tiết-sứ-quân).
    /// </summary>
    public sealed class ClanDetail
    {
        public uint Id;
        public string Name = "";
        public int Flag, Level;
        public ulong Prestige;
        public int Members, Capacity;
        public ClanAdmission Admission;
        public int MinLevel;
        public string Leader = "";
        public string Notice = "";
        /// <summary>Mình đang có đơn còn hạn ở sứ quân này (hộp hiện Huỷ đơn thay Xin vào).</summary>
        public bool Applied;
        /// <summary>Hạng ở tab Sứ quân của BXH, 0 = ngoài top (hộp chỉ ghi ", hạng m" khi m &gt; 0).</summary>
        public int Rank;
    }

    /// <summary>Một dòng lịch sử kênh sứ quân (như <c>sqi</c>): dòng hệ thống có mã 0, tên rỗng, chức 0.</summary>
    public sealed class ClanChatLine
    {
        public ulong AtMs;
        public ulong SenderId;
        public string Name = "";
        public ClanRole Role;
        public string Text = "";
    }

    /// <summary>ClanChat (S2C 252, như <c>s2c/1266</c>): <see cref="Replace"/> = xoá kênh sứ quân rồi thêm các dòng (cũ trước).</summary>
    public sealed class ClanChatHistory
    {
        public bool Replace;
        public List<ClanChatLine> Lines = new List<ClanChatLine>();
    }

    /// <summary>
    /// Gói Sứ quân của giao thức 10 (game-server/docs/rules/clan.md#giao-thức): thân Detail của s2c 250 và s2c 252 ClanChat. Có cả đọc lẫn
    /// ghi (ghi cho test vector và server giả Offline). Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class ClanInfoMessages
    {
        /// <summary>Thân Detail sau byte loại: <c>u32 mã, str tên, u8 cờ, u8 cấp, u64 Thanh thế, u8 quân số, u8 tối đa, u8 cách nhận,
        /// u16 cấp tối thiểu, str Chủ soái, str cáo thị, u8 đã xin, u16 hạng</c>.</summary>
        public static ClanDetail ReadDetail(PacketReader r) => new ClanDetail
        {
            Id = r.U32(), Name = r.Str(), Flag = r.U8(), Level = r.U8(), Prestige = r.U64(), Members = r.U8(), Capacity = r.U8(),
            Admission = (ClanAdmission)r.U8(), MinLevel = r.U16(), Leader = r.Str(), Notice = r.Str(), Applied = r.U8() != 0, Rank = r.U16(),
        };

        public static void WriteDetail(PacketWriter w, ClanDetail d) =>
            w.U32(d.Id).Str(d.Name).U8(d.Flag).U8(d.Level).U64(d.Prestige).U8(d.Members).U8(d.Capacity).U8((int)d.Admission).U16(d.MinLevel).Str(d.Leader)
                .Str(d.Notice).U8(d.Applied ? 1 : 0).U16(d.Rank);

        /// <summary>ClanChat: <c>u8 thay, u8 n, n × {u64 lúc (ms), u64 mã người nói, str tên, u8 chức, str chữ}</c>.</summary>
        public static ClanChatHistory ReadChat(byte[] payload)
        {
            var r = new PacketReader(payload);
            var h = new ClanChatHistory { Replace = r.U8() != 0 };
            for (int i = r.U8(); i > 0; i--)
                h.Lines.Add(new ClanChatLine { AtMs = r.U64(), SenderId = r.U64(), Name = r.Str(), Role = (ClanRole)r.U8(), Text = r.Str() });
            r.End();
            return h;
        }

        public static byte[] WriteChat(ClanChatHistory h)
        {
            if (h == null) throw new ArgumentNullException(nameof(h));
            PacketWriter w = new PacketWriter().U8(h.Replace ? 1 : 0).U8(h.Lines.Count);
            foreach (ClanChatLine l in h.Lines) w.U64(l.AtMs).U64(l.SenderId).Str(l.Name).U8((int)l.Role).Str(l.Text);
            return w.ToArray();
        }
    }
}
