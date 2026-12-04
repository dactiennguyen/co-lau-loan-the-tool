using Games.Core.Text;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Tab Thư đã gửi và Gửi thư của Hòm thư (game 1.1.1, docs/app/events/18-players-checkin.md#chuyển-đồ-gửi-thư). Bố cục hai tab
    /// này của game gốc **chưa đo** (chỉ biết các trường: người nhận, chủ đề, nội dung, 6 ô đính kèm, túi bên phải, phí 1.000 Xu):
    /// mọi vị trí dưới đây là của project, đặt trong hai khung List/Detail của tab Danh sách thư (<see cref="HudMailSpec"/>).
    /// </summary>
    public static class HudMailSendSpec
    {
        public const float LabelSize = 14, FieldSize = 14;
        public const float LabelX = 12, LabelW = 86, FieldX = 100, FieldW = 232, RowH = 30;
        public const float ToY = 8, SubjectY = 44, BodyLabelY = 80;
        public static readonly Rect Body = new Rect(12, 104, 320, 86);
        public const float AttachLabelY = 196, AttachY = 220, AttachX = 12, AttachSize = 46, AttachStep = 53;
        public static readonly Rect Fee = new Rect(12, 270, 320, 20);
        public const int ToMax = 50, SubjectMax = 100, BodyMax = 1000;

        /// <summary>Túi bên phải, trong khung Detail.</summary>
        public const float GridPad = 10, Cell = 44, Step = 47;
        public const int Cols = 7;

        public static string To => L.T("mail.send.to");
        public static string Subject => L.T("mail.send.subject");
        public static string BodyLabel => L.T("mail.send.body");
        public static string Attach => L.T("mail.send.attach");
        public static string Send => L.T("mail.send.send");
        public static string ToHint => L.T("mail.send.to_hint");
        public static string SubjectHint => L.T("mail.send.subject_hint");
        public static string BodyHint => L.T("mail.send.body_hint");
        public static string Fee1 => L.T("mail.send.fee_prefix");
        public static string Fee2 => L.T("mail.send.fee_suffix");
        public static string Choose => L.T("common.button.choose");
        public static string TakeOut => L.T("common.button.take_out");
        public static string Set => L.T("common.button.place");

        /// <summary>Thư đã gửi: dòng người nhận, trạng thái (0 "chưa nhận", 2 dấu ĐÃ NHẬN như game gốc).</summary>
        public static string SentTo => L.T("mail.sent.to");
        public static string SentDetailTo => L.T("mail.sent.detail_to");
        public static string Waiting => L.T("mail.sent.waiting");
        public static string NoSent => L.T("mail.sent.none");
    }
}
