using Games.Core.Text;
using UnityEngine;
using BagGrid = Games.UI.Specs.HudSelfSpec.Portrait.Bag;

namespace Games.UI.Specs
{
    /// <summary>
    /// Tab Thư đã gửi và Gửi thư của Hòm thư (game 1.1.1, docs/app/events/18-players-checkin.md#chuyển-đồ-gửi-thư). Bố cục hai tab
    /// này của game gốc **chưa đo** (chỉ biết các trường: người nhận, chủ đề, nội dung, 6 ô đính kèm, túi bên phải, phí 1.000 Xu):
    /// mọi vị trí bản ngang dưới đây là của project, đặt trong hai khung List/Detail của tab Danh sách thư (<see cref="HudMailSpec"/>).
    /// Bản dọc theo game gốc: <see cref="Portrait"/>.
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

        /// <summary>Các ô của tab Gửi thư theo hướng đang chạy. <see cref="Form"/>, <see cref="Bag"/>, <see cref="BagView"/>,
        /// <see cref="Send"/> tính từ góc khung cửa sổ; các ô nhập tính từ góc <see cref="Form"/>.</summary>
        public sealed class Layout
        {
            public Rect Form, Bag, BagView, Send;
            /// <summary>Khung xanh sau các ô nhập (bản dọc của game gốc không có).</summary>
            public bool FormPanel;
            public Rect ToLabel, To, SubjectLabel, Subject, BodyLabel, Body;
            /// <summary>Nhãn "Đính kèm:" (cao 0: không có, như bản dọc của game gốc).</summary>
            public Rect AttachLabel;
            public float AttachX, AttachY, AttachSize, AttachStep;
            public Rect Fee;
            /// <summary>Ô túi đầu tiên so với góc <see cref="BagView"/>, cỡ ô, bước ô.</summary>
            public float CellX, CellY, Cell, Step;
            public int Cols;

            public static Layout Now => Games.UI.StageMode.Portrait ? Portrait.Box : Landscape;

            static Layout _landscape;
            internal static Layout Landscape => _landscape ??= new Layout
            {
                Form = HudMailSpec.List, FormPanel = true, Bag = HudMailSpec.Detail,
                BagView = new Rect(HudMailSpec.Detail.x, HudMailSpec.Detail.y + GridPad, HudMailSpec.Detail.width, HudMailSpec.Detail.height - GridPad * 2),
                Send = HudMailSpec.ClaimAll,
                ToLabel = new Rect(LabelX, ToY, LabelW, RowH), To = new Rect(FieldX, ToY, FieldW, RowH),
                SubjectLabel = new Rect(LabelX, SubjectY, LabelW, RowH), Subject = new Rect(FieldX, SubjectY, FieldW, RowH),
                BodyLabel = new Rect(LabelX, BodyLabelY, LabelW, RowH), Body = HudMailSendSpec.Body,
                AttachLabel = new Rect(LabelX, AttachLabelY, LabelW, RowH),
                AttachX = HudMailSendSpec.AttachX, AttachY = HudMailSendSpec.AttachY, AttachSize = HudMailSendSpec.AttachSize, AttachStep = HudMailSendSpec.AttachStep,
                Fee = HudMailSendSpec.Fee,
                CellX = GridPad, Cell = HudMailSendSpec.Cell, Step = HudMailSendSpec.Step, Cols = HudMailSendSpec.Cols,
            };
        }

        // docs/remake/portrait-mode.md#gửi-thư-dọc: com.g.h.squ(460, 460, 604, 288, true) (hàm dựng Java 1.1.2), đặt ở góc Stack (20, 80).
        public static class Portrait
        {
            public const float X = 20, Y = 80, W = 460, FieldW = W - 8, LabelH = 20, FieldH = 34, LabelTop = 2, BodyH = 70;
            public const float RowTop = 6, SlotSize = 48, SlotGap = 6, SendW = 120, SendH = 40, BagH = 288;
            const float ToTop = LabelH, SubjectLabelTop = ToTop + FieldH + LabelTop, SubjectTop = SubjectLabelTop + LabelH;
            const float BodyLabelTop = SubjectTop + FieldH + LabelTop, BodyTop = BodyLabelTop + LabelH;
            const float SlotTop = BodyTop + BodyH + RowTop, SendTop = SlotTop + SlotSize + RowTop, FormH = SendTop + SendH;
            const float BagTop = Y + FormH + RowTop;

            public static readonly Layout Box = new Layout
            {
                Form = new Rect(X, Y, W, FormH),
                ToLabel = new Rect(0, 0, FieldW, LabelH), To = new Rect(0, ToTop, FieldW, FieldH),
                SubjectLabel = new Rect(0, SubjectLabelTop, FieldW, LabelH), Subject = new Rect(0, SubjectTop, FieldW, FieldH),
                BodyLabel = new Rect(0, BodyLabelTop, FieldW, LabelH), Body = new Rect(0, BodyTop, FieldW, BodyH),
                AttachX = 0, AttachY = SlotTop, AttachSize = SlotSize, AttachStep = SlotSize + SlotGap,
                Fee = new Rect(0, SendTop, FieldW - SendW, SendH),
                Send = new Rect(X + FieldW - SendW, Y + SendTop, SendW, SendH),
                Bag = new Rect(X, BagTop, W, BagH),
                // Lưới túi com.g.t.sqck như tab Trang bị dọc: lùi 14, 8 cột ô 48 cách 2 căn giữa, hàng đầu xuống 3.
                BagView = new Rect(X + BagGrid.Inset, BagTop + BagGrid.Inset, W - 2 * BagGrid.Inset, BagH - 2 * BagGrid.Inset),
                CellX = BagGrid.X - BagGrid.ViewX, CellY = BagGrid.Y - BagGrid.ViewY, Cell = SlotSize, Step = SlotSize + 2, Cols = BagGrid.Cols,
            };
        }

        public static string To => L.T("mail.send.to");
        public static string Subject => L.T("mail.send.subject");
        public static string BodyLabel => L.T("mail.send.body");
        public static string Attach => L.T("mail.send.attach");
        public static string Send => L.T("mail.send.send");
        public static string ToHint => L.T("mail.send.to_hint");
        public static string SubjectHint => L.T("mail.send.subject_hint");
        public static string BodyHint => L.T("mail.send.body_hint");
        public static string NoSendable => L.T("mail.send.no_sendable");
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
