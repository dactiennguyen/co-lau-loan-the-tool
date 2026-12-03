using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động
    /// <summary>
    /// Cửa sổ Tự động theo hàm dựng Java 1.2.0 (<c>com.g.b.sqa</c>, <c>sqs</c>, <c>sqo</c>, kiểu chữ <c>sql</c>). Cột 460 trong
    /// ScrollPane; mỗi hàng là <c>padTop</c> rồi cao của hàng (cỡ Label theo phông MSDF, Table làm tròn lên), cửa sổ dựng bằng con trỏ
    /// y như Table của scene2d (bảng vị trí ở docs).
    /// </summary>
    public static class HudAutoSpec
    {
        public static readonly Rect Box = new Rect(284, 14, 500, 466);
        public const float W = 460, ScrollH = 348, ScrollX = 20, ScrollY = 44;

        /// <summary>Kiểu chữ <c>sql</c> (<c>a()</c> 0x28e43e4): tiêu đề chelthm18 nâu, dòng giờ chelthm16 xanh lá, gợi ý regular14 xám
        /// (wrap), ô tích và "%" chelthm16 xanh đậm; ô sửa đồ và số thứ tự quân giữ kiểu "default" chelthm14.</summary>
        public static class Font
        {
            public const float Header = 18, Status = 16, Hint = 14, Check = 16, Small = 14;
        }

        /// <summary>Cao một Label (cap − 2·descent, dòng sau + lineHeight, Table làm tròn lên): <c>gdx_layout.py font</c>.</summary>
        public static class Line
        {
            public const float Header = 20, Status = 18, Check = 18, Small = 16;
            /// <summary>regular14: một dòng 14,875, mỗi dòng thêm 14,583.</summary>
            public const float HintFirst = 14.875f, HintNext = 14.583333f;
            public static float Hint(int lines) => Mathf.Ceil(HintFirst + (lines - 1) * HintNext);
        }

        /// <summary>Dời chữ Unity lên cho khớp chỗ chữ của Label scene2d trong cùng ô (phông Unity đặt nét chữ thấp hơn MSDF): đo trên
        /// ảnh máy 1.2.0 với vạch gạch tiêu đề khớp từng điểm ảnh [Đo-ảnh], không phải số của game.</summary>
        public static class TextDy
        {
            public const float Header = -3, Status = -2.8f, Hint = -1.4f, Check = -1.4f, Small = -1.9f;
            /// <summary>Chữ nút (cỡ 16) thấp hơn máy 3 điểm ảnh, số trong ô % thấp hơn 4 điểm ảnh (window-2).</summary>
            public const float Button = -1.4f, Field = -1.9f;
        }

        /// <summary><c>sql.a(String, float)</c> 0x28e7df0: Table gồm Label tiêu đề rồi gạch <c>sqn</c> (màu <c>sql.b</c>) rộng 460, cao 2,
        /// <c>padTop(3)</c>.</summary>
        public static class Header
        {
            public const float RuleGap = 3, RuleH = 2, H = Line.Header + RuleGap + RuleH;
        }

        /// <summary><c>padTop</c> của các hàng trong hàm dựng <c>sqa()</c>.</summary>
        public static class Pad
        {
            public const float Status = 10, Line = 2, Header = 14, Hint = 4, Block = 4, SkillNote = 2, Potion = 6;
        }

        /// <summary>Danh sách quái: ScrollPane 180 nền kiểu <c>R</c>; dòng <c>sql.d</c> (CheckBox 32, bước 34) lùi 18, xuống 16
        /// (<c>i()</c> 0x28c1514). Phần nhìn thấy (cắt) lùi vào 14 ở trên và dưới theo lề của nền: ảnh window-5 cắt dòng thứ năm ở
        /// 166 = 180 − 14 [Đo-ảnh]; nhiều quái thì cuộn riêng trong khung, như ScrollPane lồng trong cột.</summary>
        public const float MobsH = 180, MobsClip = 14;
        public const float NoMobsX = 18, NoMobsDy = 16, NoMobsPad = 30;
        /// <summary>Ô ảnh của dòng quái lùi 20 so với cột: ảnh window-5 có ô thấy ở x 704 điểm ảnh, ô bình máu (x = 0) ở 661, nên
        /// (704 − 661) / 2,16 = 19,9 [Đo-ảnh]; trước 04/12 là 18.</summary>
        public const int MobX = 20, MobDy = 16, MobStep = 34;
        /// <summary>Nền khung danh sách quái: ảnh nét cao <c>unclassified/bg-2</c> 136 điểm (bậc 2), cùng hình với <c>ui/x1/panel_list</c>
        /// 68 điểm nhưng viền mảnh như máy (viền a5 c9 ef, ruột de eb f6 khớp ảnh window-5) [Đo-ảnh]; lề cắt 28 điểm = 14.</summary>
        public const string MobsPanel = "unclassified/bg-2";
        public static readonly Vector4 MobsPanelSlice = new Vector4(28, 28, 28, 28);

        /// <summary>Ảnh ô tích của cửa sổ này: trên máy 1.2.0 là ô xanh bo góc 64 điểm vẽ 32 (ô thấy 26, dấu tích xanh lá vượt góc trên phải),
        /// đúng <c>unclassified/checkbox-0/1</c>, không phải ô viền sẫm 24 điểm <c>ui/x1/checkbox_off/on</c> [Đo-ảnh window-1..5].
        /// Tệp <c>assets/x1/ui/checkbox_*.dat</c> của APK 1.2.0 chưa giải mã được bằng hai khoá đã biết.</summary>
        public const string CheckOn = "unclassified/checkbox-1", CheckOff = "unclassified/checkbox-0";

        public const string SkillSheet = "skills/skill";
        public const int SkillSheetDivisor = 1000, SkillSheetCount = 4, SkillCells = 9;
        /// <summary>Dải kỹ năng (<c>sqa.g()</c> 0x28b7aa4, ScrollPane cao 70): mỗi kỹ năng một cột, icon <c>size(42)</c>, dưới là CheckBox
        /// "default" mà <c>com.g.sqe.a(CheckBox, 24)</c> 0x27a45c8 đặt ô ảnh <c>size(24)</c>, <c>padTop(4)</c>, giữa cột; cột sau
        /// <c>padLeft(10)</c> nên bước 52. "Chưa học kỹ năng nào." xuống 10.</summary>
        public const int SkillStep = 52;
        public const float SkillStripH = 70, SkillSize = 42, SkillCheckSize = 24, SkillCheckDx = (SkillSize - SkillCheckSize) / 2,
            SkillCheckDy = SkillSize + 4, NoSkillDy = 10;

        /// <summary>Hàng bình máu (<c>table5</c>): CheckBox <c>padRight(8)</c>, ô số 64 × 36, "%" <c>padLeft(6)</c>; hàng cao 36, mỗi ô giữa
        /// dọc. Ô số ở x = 32 + 6 + rộng("Dùng bình máu khi HP dưới", chelthm16) + 8: GlyphLayout lấy chữ cuối theo nét (15) trừ
        /// <c>padRight</c> 3 của phông nên rộng 205,7 (không phải 206,7 theo xadvance) → 251,7; ảnh window-2 cho mép ô ở 1200 điểm ảnh,
        /// mock x = 253 ở 1205, tức 250,7 [Đo-ảnh]. Lấy 251.</summary>
        public const float PotionRowH = 36;
        public const int PercentMax = 3;
        public const float PercentX = 251, PercentW = 64, PercentSignGap = 6;

        public const int RepairColumns = 4, RepairRows = 2;
        /// <summary>Bảy ô sửa đồ (<c>sqo.b</c>, CheckBox "default"): bảng lùi 24, ô <c>padRight(10).padBottom(4)</c>, 4 cột vì 460 − 24 ≥ 420.</summary>
        public static readonly float[] RepairX = { 24, 103, 179, 302 };
        /// <summary><c>sqo</c>: mỗi hàng <c>padBottom(4)</c>.</summary>
        public const float PickGap = 4;

        public static readonly Rect Start = new Rect(185, 400, 130, 40);
        /// <summary>Chữ mọi nút của cửa sổ (Bắt đầu, Tiếp tục, Dừng, &lt; Trước, Sau &gt;, Mặc định): kiểu <c>blue-bd-2-16</c> /
        /// <c>btn-red-bd-16</c>, cỡ 16; ảnh máy rộng chữ bằng 0,94…0,96 của cỡ 17 cũ [Đo-ảnh window-2].</summary>
        public const float ButtonFont = 16;

        /// <summary>Ô % (<c>TextField</c> kiểu <c>com.g.sqe.k</c>): nền <c>khung-12</c> như ô chat trong trận (viền 05 5b ab, ruột
        /// e7 f2 fe khớp từng điểm ảnh window-2), số cỡ 18 (cao số 28 điểm ảnh trên máy, 25 ở cỡ 16) [Đo-ảnh].</summary>
        public const string PercentField = "unclassified/khung-12";
        public const float PercentSlice = 18, PercentFont = 18;

        /// <summary>Đang chạy hay tạm dừng: hai nút 130 cách 16 (<c>padLeft(16)</c>), hàng rộng 276 giữa cửa sổ nên nút trái lùi 73
        /// (docs/app/auto-fight-original.md#hàng-nút-sqak-0x27b4104-gọi-mỗi-khung-hình-từ-act).</summary>
        public static readonly Rect StartPair = new Rect(Start.x - 73, Start.y, 130, 40);
        public static readonly Rect StopPair = new Rect(Start.x - 73 + 130 + 16, Start.y, 130, 40);
        public const string StartText = "Bắt đầu", ResumeText = "Tiếp tục", StopText = "Dừng";
        public const string StartDisabled = "ui/x1/btn_blue_disabled";

        public const float CheckH = 32;

        /// <summary>Chỗ cuộn của các mock so ảnh máy (<c>captures/auto-original-2026-12-03/window-1..4.png</c>): đỉnh vùng cuộn ở y này
        /// của cột.</summary>
        public static class ScrollTo
        {
            public const float Skills = 348, Checks = 689;
        }

        // docs/app/hud-windows.md#ô-quân-comgbsqv
        public static class Pieces
        {
            /// <summary>Khối <c>sqs</c> (1.2.0): lời dẫn 2 dòng <c>padBottom(4)</c>, hàng quân 44 + số 16, dòng trạng thái <c>padTop(2)</c>,
            /// nút <c>padTop(6)</c>, ba ô tích <c>padTop(10)</c>, lời chú thụt 36 <c>padTop(2)</c>.</summary>
            public const int HelpLines = 2, NoteLines = 2;
            public const float RowPad = 4, StatePad = 2, ButtonPad = 6, CheckPad = 10, NotePad = 2, NoteX = 36;
            public const int Column = 50, Gap = 4, Step = Column + Gap;
            public const float ImageSize = 44, ImageDx = (Column - ImageSize) / 2;
            public const float NumberY = 44, NumberW = 50, NumberH = Line.Small, RowH = ImageSize + NumberH;
            public const float ButtonH = 36;
            public static readonly float[] ButtonX = { 0, 108, 216 };
            public static readonly float[] ButtonW = { 100, 100, 110 };
        }
    }
}
