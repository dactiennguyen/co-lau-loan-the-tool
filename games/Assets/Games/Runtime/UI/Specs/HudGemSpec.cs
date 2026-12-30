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

        /// <summary>
        /// Lỗ đã đục (vòng vàng bốn chấu), lỗ chưa đục (mặt đá nứt), lỗ sẽ đục lần này (mũi đục trên đá)
        /// (design/icon-art/jobs/bao_thach_ui2.json).
        /// </summary>
        public const string HoleOpen = "ui/gem_hole_open", HoleShut = "ui/gem_hole_shut", HoleNext = "ui/gem_hole_next";

        /// <summary>Sao vàng và khuôn sao trống của bảng Nâng sao, bảng chi tiết món (design/icon-art/jobs/bao_thach_sao.json).</summary>
        public const string StarOn = "ui/gem_star_on", StarOff = "ui/gem_star_off";

        /// <summary>Số sao của mỗi bậc màu ở góc ô trang bị.</summary>
        public const int BadgeTier = 2;

        /// <summary>Sao ở góc ô trang bị theo bậc màu: lục, lam, tím, cam, đỏ (design/icon-art/star_tiers.py).</summary>
        static readonly string[] Badges = { "ui/gem_star_green", "ui/gem_star_blue", "ui/gem_star_violet", "ui/gem_star_orange", "ui/gem_star_red" };

        /// <summary>Viền của số trong lòng sao: sắc tối của màu sao.</summary>
        static readonly Color[] BadgeInks =
        {
            new Color32(8, 44, 18, 255), new Color32(10, 28, 74, 255), new Color32(40, 12, 72, 255), new Color32(92, 30, 2, 255), new Color32(84, 4, 16, 255),
        };

        static int BadgeAt(int stars) => Mathf.Clamp((stars - 1) / BadgeTier, 0, Badges.Length - 1);

        /// <summary>Ngôi sao ở góc ô của món <paramref name="stars"/> sao (từ 1).</summary>
        public static string Badge(int stars) => Badges[BadgeAt(stars)];

        /// <summary>Viền của số trong lòng <see cref="Badge"/>.</summary>
        public static Color BadgeInk(int stars) => BadgeInks[BadgeAt(stars)];

        /// <summary>
        /// Đục lỗ, Nâng sao: bảng lỗ / sao dưới hai ô món, lưới búa / vật phẩm nâng sao dưới cùng. Lưới một hàng thì bảng cao: lỗ to, sao
        /// hai hàng, một dòng chữ; đặt đầy hàng đó thì lưới hai hàng và bảng thấp, chỉ một hàng lỗ / sao.
        /// </summary>
        public static class Step
        {
            public static readonly Rect Strip = new Rect(0, 54, 330, 104), Grid = new Rect(0, 168, 330, 80);
            public static readonly Rect LowStrip = new Rect(0, 54, 330, 56), LowGrid = new Rect(0, 120, 330, 128);
            public const float Hole = 46, HoleStep = 52, HoleTop = 16, LowHole = 40, LowHoleStep = 48;
            public const int StarRow = 5;
            public const float Star = 34, StarStep = 46, StarTop = 5, StarRowStep = 37, LowStar = 26, LowStarStep = 30;
            public const float NoteTop = 79, HoleNoteTop = 70, NoteH = 22, NoteSize = 14;

            /// <summary>Sao kế tiếp: bóng sao mờ sáng dần rồi tắt dần trong khuôn.</summary>
            public const float GhostLow = 0.15f, GhostHigh = 0.75f, GhostSeconds = 1.2f;

            /// <summary>Số lỗ ở góc dưới trái hai ô món của Đục lỗ: vòng vàng, số trong lòng.</summary>
            public const float Count = 19, CountInset = 1, CountText = 11;
        }

        /// <summary>Khảm: ô đá (trái), mũi tên, ô trang bị (phải); bảng 6 lỗ (2 hàng × 3) với tên đá và cấp dưới mỗi lỗ.</summary>
        public static class Inlay
        {
            public static readonly Rect Sockets = new Rect(0, 53, 330, 195);
            public const int Columns = 3;
            public const float Cell = 52, ColW = 110, RowTop = 10, RowStep = 92, Mark = 40, LabelGap = 2, NameH = 17, NameSize = 13, LevelSize = 12;
        }

        /// <summary>Chế Tạo Bảo Thạch: hai ô nguyên liệu, mũi tên, ô kết quả; hàng chọn cấp; hàng chọn nguyên liệu khoá / không khoá.</summary>
        public static class Craft
        {
            public static readonly Rect Panel = new Rect(0, 0, 330, 248);
            public const float Slot = 52, SlotTop = 18, BloodX = 34, GoldX = 104, ArrowX = 172, ResultX = 222, ArrowDy = 12, PlusSize = 22;
            public const float NameTop = 74, NameH = 18, NameSize = 13;
            public const float LevelTop = 108, LabelX = 16, LabelW = 100, RowH = 38, StepW = 38, ValueW = 56, LabelSize = 15, ValueSize = 20;
            public const float UseTop = 158, ToggleW = 98, ToggleGap = 6, ToggleText = 0.85f;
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

        /// <summary>Ô vật phẩm: cấp của bảo thạch (góc trên phải); số sao của trang bị nằm trong lòng ngôi sao ở cùng góc (bảo thạch không có sao).</summary>
        public static class Slot
        {
            public const float LevelSize = 15, LevelInset = 3, LevelBoxH = 18;
            public const float StarSize = 20.5f, StarInset = 0.5f, StarText = 9.5f, StarText10 = 8, StarTextDrop = 0.8f, StarOutline = 1;
            /// <summary>Đồ hỏng: sao nhỏ lại để nằm vừa giữa dấu hỏng và "+N".</summary>
            public const float BrokenScale = 0.78f;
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
