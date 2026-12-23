using Games.Core.Text;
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

        /// <summary>
        /// Màn dọc (cửa sổ của bản làm lại, không có trong game gốc): khung 500 rộng như bản ngang, đặt bằng khung Dialog dọc dùng chung
        /// (<see cref="HudPortraitDialogSpec"/>), vùng cuộn cao thêm cho vừa cột <see cref="ContentH"/>. 694 của bản đầu (10 + 18, 2 + 15, 10 + 36, 14 + 25,
        /// 4 + 15, 4 + 180, 14 + 25, 4 + 36, 4 + 36, 14 + 25, 4 + 15, 4 + 32, 4 + 32, 4 + 32, 4, 2 · (32 + 4)).
        /// Stage thấp hơn thì bớt phần thêm cho khung vừa stage trừ hàng 6 đáy.
        /// </summary>
        public static class Portrait
        {
            /// <summary>Cột có kỹ năng đã học, ô bình máu tích sẵn, chưa tích Tự sửa, bình mana và đổi nhẫn: 694, mục "Chưởng tự đánh
            /// dùng" 164 (tiêu đề 39, gợi ý hai dòng 34, dải 74, dòng chưởng đã chọn 17), hàng số bình máu 40, mục Luyện Ngục 238 cả hàng đổi nhẫn,
            /// bớt 72 (nhặt rương nằm ở Cài đặt › NHẶT ĐỒ) và 76 của bảy ô sửa đang ẩn. Mở thêm thì cuộn.</summary>
            public const float ContentH = 988;
            public static float Extra(float stageH) => Mathf.Max(0, Mathf.Min(ContentH - ScrollH, stageH - HudPortraitDialogSpec.BottomRow - Box.height));
        }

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
            public const float Status = 10, Line = 2, Header = 14, Hint = 4, Block = 4, Potion = 6;
        }

        /// <summary>Khung danh sách quái cao 180 như 1.2.0 (ScrollPane nền kiểu <c>R</c>, <c>i()</c> 0x28c1514). 1.2.0 đặt dòng
        /// <c>sql.d</c> bước 34 xuống 16 và cắt vùng nhìn 14 trên, dưới (dòng thứ năm bị cắt, ảnh window-5); bản làm lại dùng
        /// <see cref="MobRow"/>.</summary>
        public const float MobsH = 180;
        public const float NoMobsX = 18, NoMobsDy = 16, NoMobsPad = 30;
        /// <summary>Ô ảnh của dòng quái lùi 20 so với cột: ảnh window-5 có ô thấy ở x 704 điểm ảnh, ô bình máu (x = 0) ở 661, nên
        /// (704 − 661) / 2,16 = 19,9 [Đo-ảnh]; trước 04/12 là 18.</summary>
        public const int MobX = 20;

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Dòng quái của bản làm lại (người dùng chốt 04/12, khác 1.2.0): [ô tích][icon hệ][hình quái][Tên (Lv.N)], cả dòng là một
        /// nút. Bước 40 (1.2.0: 34) cho hình quái cao 36 (ô 48 × 36 để quái dài như hổ, báo không bị thu quá nhỏ). Mọi phần nằm trên
        /// cùng một đường giữa dọc của dòng. Khung 180 vừa đúng 4 dòng (4 · 40 − 4 = 156) với lề trên, dưới bằng nhau 12: lúc đứng yên
        /// không có dòng bị cắt nửa (1.2.0 cắt dòng thứ năm); ít hơn 4 dòng thì khối dòng nằm giữa khung; cuộn hết thì dòng cuối sát lề
        /// dưới 12 như dòng đầu với lề trên. Icon hệ là ô <c>element &gt;&gt; 1</c> của
        /// <c>unclassified/elementsicon</c> như nhãn quái trên bản đồ; hình là bước đầu của động tác 0 tấm đi (<c>sprite + 1</c>, thiếu thì
        /// tấm cục theo hệ) như hộp VS, thu vừa ô (giữ tỉ lệ), giữa ngang và giữa dọc.</summary>
        public static class MobRow
        {
            /// <summary>Ô tích lên 1: ảnh <c>checkbox-0</c> có ô thấy ở 8…60 của 64 điểm nên giữa ô thấy thấp hơn giữa ảnh 1 (32 · 2 / 64);
            /// dời lên thì ô thấy nằm đúng đường giữa của dòng (mock: lề trên 37, dưới 36 điểm ảnh).</summary>
            public const float CheckArtDy = -1;
            public const float Step = 40, H = 36, Gap = Step - H, CheckDy = (H - CheckH) / 2 + CheckArtDy;
            public const int Visible = 4;
            public const float Pad = (MobsH - (Visible * Step - Gap)) / 2, ViewH = MobsH - 2 * Pad;
            public const float ElementX = MobX + CheckH + 6, ElementSize = 18;
            public const float ImageX = ElementX + ElementSize + 4, ImageW = 48, ImageH = H;
            public const float NameX = ImageX + ImageW + 6;
        }
        /// <summary>Nền khung danh sách quái: ảnh nét cao <c>unclassified/bg-2</c> 136 điểm (bậc 2), cùng hình với <c>ui/x1/panel_list</c>
        /// 68 điểm nhưng viền mảnh như máy (viền a5 c9 ef, ruột de eb f6 khớp ảnh window-5) [Đo-ảnh]; lề cắt 28 điểm = 14.</summary>
        public const string MobsPanel = "unclassified/bg-2";
        public static readonly Vector4 MobsPanelSlice = new Vector4(28, 28, 28, 28);

        /// <summary>Ảnh ô tích chung của mọi cửa sổ, khớp ảnh máy 1.2.0 [Đo-ảnh window-1..5].</summary>
        public const string CheckOn = HudCommonSpec.Check.On, CheckOff = HudCommonSpec.Check.Off;

        /// <summary>Hàng bình máu (<c>table5</c>): CheckBox <c>padRight(8)</c>, ô số 64 × 36, "%" <c>padLeft(6)</c>; hàng cao 36, mỗi ô giữa
        /// dọc. Ô số ở x = 32 + 6 + rộng("Dùng bình máu khi HP dưới", chelthm16) + 8: GlyphLayout lấy chữ cuối theo nét (15) trừ
        /// <c>padRight</c> 3 của phông nên rộng 205,7 (không phải 206,7 theo xadvance) → 251,7; ảnh window-2 cho mép ô ở 1200 điểm ảnh,
        /// mock x = 253 ở 1205, tức 250,7 [Đo-ảnh]. Lấy 251.</summary>
        public const float PotionRowH = 36;
        public const int PercentMax = 3;
        public const float PercentX = 251, PercentW = 64, PercentSignGap = 6;

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Mục "Bình máu, mana" của bản làm lại: hai hàng như hàng bình máu 1.2.0 (cao 36, ô số khung-12 64 × 36, "%" cách 6),
        /// hàng sau <c>padTop(4)</c>. Hai ô số thẳng cột theo nhãn dài hơn: 32 + 6 + rộng("Dùng bình mana khi mana dưới", chelthm16 =
        /// 237,7) + 8 = 283,7 → 284.</summary>
        public static class Potions
        {
            public const float X = 284, RowPad = 4;
            public static string Hp => L.T("auto.window.potion_hp");
            public static string Mp => L.T("auto.window.potion_mp");
            /// <summary>Hàng "Số bình mỗi trận: tối thiểu [1] tối đa [3]", dưới hàng bình máu, hàng bình mana, chỉ hiện khi tích ô đó: thụt vào cột của chữ sau ô tích, ô số hai
            /// chữ số hẹp hơn ô %, chữ cách ô 8 như hàng "Thua … trận".</summary>
            public const float CountX = 38, CountW = 48, CountGap = 8;
            public const int CountChars = 2;
            public static string Min => L.T("auto.window.potion_min");
            public static string Max => L.T("auto.window.potion_max");
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        /// <summary>Mục "Luyện Ngục": chọn một trong hai cách dùng bình mana ở trận tính giờ, mỗi cách một hàng và lời giải thích ngay dưới;
        /// dưới đó là ô đổi nhẫn, cách lời giải thích xa hơn vì không thuộc lựa chọn trên.</summary>
        public static class Timed
        {
            public const int FastNoteLines = 2;
            public const float RingPad = 10;
            public static string Title => L.T("auto.window.timed_title");
            public static string Smart => L.T("auto.window.timed_smart");
            public static string Fast => L.T("auto.window.timed_fast");
            public static string Note => L.T("auto.window.timed_note");
            public static string SmartNote => L.T("auto.window.timed_smart_note");
            public static string FastNote => L.T("auto.window.timed_fast_note");
        }

        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động
        /// <summary>Mục "Chưởng tự đánh dùng" (06/12, tích nhiều từ 11/12; phần thêm của bản làm lại): dải icon kỹ năng đã học như
        /// dải kỹ năng của 1.2.0 (icon 42 bước 52, ô tích 24 giữa dưới icon cách 4, dải cao 70); 9 icon vừa rộng 460. Icon là ô thứ <c>mã % 1000</c> của dải
        /// <c>skill</c> + hệ (9 ô), như tab Kỹ năng.</summary>
        public static class Skill
        {
            public const int Step = 52, Divisor = 1000;
            public const float StripH = 70, Size = 42, CheckSize = 24, CheckDx = (Size - CheckSize) / 2, CheckDy = Size + 4;
            public static string Title => L.T("auto.window.skill_title");
            public static string Hint => L.T("auto.window.skill_hint");
            public static string None => L.T("auto.window.skill_none");
            public static string NoPump => L.T("auto.window.skill_no_pump");
            public static string Many(int count) => L.F("auto.window.skill_many", ("count", count));
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Hàng "Thua [ô] trận thì dừng" dưới dòng giờ (phần thêm của bản làm lại): ô số như ô % (64 × 36, ba chữ số), chữ cách 8.</summary>
        public static class Loss
        {
            public const float RowH = PotionRowH, FieldW = PercentW, Gap = 8;
            public const int MaxChars = 3;
            public static string Before => L.T("auto.loss.before");
            public static string After => L.T("auto.loss.after");
        }

        /// <summary>Bốn ô loại đồ dưới "Tự nhặt" (phần thêm của bản làm lại), một hàng, cùng cột với ô sửa đồ.</summary>
        public static class PickKinds
        {
            public static string Item => L.T("auto.pick.item");
            public static string Material => L.T("auto.pick.material");
            public static string Stone => L.T("auto.pick.stone");
            public static string Xu => L.T("common.currency.xu");
            public static string XuKhoa => L.T("common.currency.xu_locked");
        }

        /// <summary>Khối ô loại đồ nhặt, khối ô sửa đồ trượt xuống khi tích, thu lên khi bỏ (giây, chậm dần cuối); các hàng dưới dời theo.</summary>
        public const float SlideSeconds = 0.18f;

        public const int RepairColumns = 4, RepairRows = 2;
        /// <summary>Bảy ô sửa đồ (<c>sqo.b</c>, CheckBox "default"): bảng lùi 24, ô <c>padRight(10).padBottom(4)</c>, 4 cột vì 460 − 24 ≥ 420.</summary>
        public static readonly float[] RepairX = { 24, 103, 179, 302 };
        /// <summary><c>sqo</c>: mỗi hàng <c>padBottom(4)</c>.</summary>
        public const float PickGap = 4;

        public static readonly Rect Start = new Rect(185, 400, 130, 40);
        /// <summary>Chữ mọi nút của cửa sổ (Bắt đầu, Tiếp tục, Dừng): kiểu <c>blue-bd-2-16</c> /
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
        public static string StartText => L.T("common.button.start");
        public static string ResumeText => L.T("common.button.continue");
        public static string StopText => L.T("common.button.stop");
        public const string StartDisabled = "ui/x1/btn_blue_disabled";

        public const float CheckH = 32;
    }
}
