using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Các cửa sổ bảo thạch trong khung Pháp sư (docs/remake/bao-thach-plan.md; project đặt, game gốc không có): toạ độ trong Stack
    /// 628 × 248 của <see cref="HudSmithSpec"/>, y xuống. Bảng chữ bên phải giữ chỗ <see cref="HudSmithSpec.Upgrade.Text"/>.
    /// </summary>
    public static class HudGemSpec
    {
        /// <summary>Vùng nội dung của mỗi cửa sổ bảo thạch (cột trái Stack khi ngang; giữa bề ngang, trên bảng chữ khi dọc).</summary>
        public const float AreaW = 330, AreaH = 248;

        /// <summary>Lỗ đã đục (vòng vàng, lòng sẫm), lỗ chưa đục (đĩa đá xám), sao đã nâng, sao chưa nâng (design/icon-art/jobs/bao_thach_ui.json).</summary>
        public const string HoleOpen = "ui/gem_hole_open", HoleShut = "ui/gem_hole_shut", StarOn = "ui/gem_star_on", StarOff = "ui/gem_star_off";

        /// <summary>Đục lỗ, Nâng sao: hàng lỗ / sao dưới hai ô món, lưới búa / vật phẩm nâng sao (2 hàng) dưới cùng.</summary>
        public static class Step
        {
            public static readonly Rect Strip = new Rect(0, 53, 330, 62), Grid = new Rect(0, 120, 330, 128);
            public const float Hole = 40, HoleStep = 48, Star = 26, StarStep = 30;
            /// <summary>Dấu chọn quanh sao (sao nhỏ: bốn góc ôm sát thì gần như khung kín).</summary>
            public const float StarFocusPad = 3;
        }

        /// <summary>Khảm: ô đá (trái), mũi tên, ô trang bị (phải); bảng 6 lỗ (2 hàng × 3) với tên đá và cấp dưới mỗi lỗ.</summary>
        public static class Inlay
        {
            public static readonly Rect Sockets = new Rect(0, 53, 330, 195);
            public const int Columns = 3;
            public const float Cell = 52, ColW = 110, RowTop = 10, RowStep = 92, Mark = 34, LabelGap = 2, NameH = 17, NameSize = 13, LevelSize = 12;
        }

        /// <summary>Chế Tạo Bảo Thạch: hai ô nguyên liệu, mũi tên, ô kết quả; hàng chọn cấp; hàng chọn nguyên liệu khoá / không khoá.</summary>
        public static class Craft
        {
            public static readonly Rect Panel = new Rect(0, 0, 330, 248);
            public const float Slot = 52, SlotTop = 18, BloodX = 34, GoldX = 104, ArrowX = 172, ResultX = 222, ArrowDy = 12, PlusSize = 22;
            public const float NameTop = 74, NameH = 18, NameSize = 13;
            public const float LevelTop = 108, LabelX = 18, LabelW = 110, RowH = 38, StepW = 38, ValueW = 56, LabelSize = 15, ValueSize = 20;
            public const float UseTop = 158, ToggleW = 98, ToggleGap = 4, FitMin = 0.7f;
            public const float HintTop = 210, HintH = 26, HintSize = 13;
            public const float QuestionSize = 30;
            /// <summary>Ô nguyên liệu mờ khi túi không có viên nào.</summary>
            public const float EmptyAlpha = 0.5f;
        }

        /// <summary>Dung hợp: 4 ô đá, mũi tên, ô kết quả; lời dặn dưới hàng ô.</summary>
        public static class Fuse
        {
            public static readonly Rect Panel = new Rect(0, 0, 330, 248);
            public const float Slot = 48, SlotStep = 54, Left = 12, Top = 70, ArrowX = 232, ResultX = 270, ArrowDy = 10;
            public const float HintTop = 140, HintH = 40, HintSize = 14;
        }

        /// <summary>Ô vật phẩm: cấp của bảo thạch (góc trên phải), số sao của trang bị (góc trên phải, số rồi ngôi sao; bảo thạch không có sao nên không đè nhau).</summary>
        public static class Slot
        {
            public const float LevelSize = 15, LevelInset = 3, LevelBoxH = 18, StarSize = 13, StarInset = 2, StarText = 11, StarTextLift = 0, StarTextTuck = 1;
        }

        /// <summary>Bảng chi tiết món: một dòng "★ sao/10" (chữ nhỏ hơn dòng chỉ số) rồi "Bảo thạch:" và ảnh từng lỗ.</summary>
        public static class Info
        {
            public const float Star = 16, StarText = 13, StarGap = 3, GroupGap = 12, Row = 30, Icon = 26, IconGap = 6, IconStep = 28;
            /// <summary>Thêm vào bề ngang đo được của nhãn để chữ cuối không bị xuống dòng vì làm tròn.</summary>
            public const float LabelSlack = 1;
            /// <summary>Phần tách sau tổng của dòng chỉ số ("(88 +6 +3)", mỗi phần một màu): cách tổng, bề ngang đo chữ tối đa.</summary>
            public const float PartGap = 8, PartTextW = 120;
        }
    }
}
