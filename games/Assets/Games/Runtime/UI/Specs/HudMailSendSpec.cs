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

        public const string To = "Người nhận:", Subject = "Chủ đề:", BodyLabel = "Nội dung:", Attach = "Đính kèm:", Send = "Gửi thư";
        public const string ToHint = "Tên nhân vật", SubjectHint = "Chủ đề", BodyHint = "Nội dung (không bắt buộc)";
        public const string Fee1 = "Phí gửi thư: ", Fee2 = " Xu";
        public const string Choose = "Chọn", TakeOut = "Bỏ ra", Set = "Đặt";

        /// <summary>Thư đã gửi: dòng người nhận, trạng thái (0 "chưa nhận", 2 dấu ĐÃ NHẬN như game gốc).</summary>
        public const string SentTo = "Gửi: ", SentDetailTo = "Người nhận: ", Waiting = "chưa nhận", NoSent = "Chưa gửi thư nào.";
    }
}
