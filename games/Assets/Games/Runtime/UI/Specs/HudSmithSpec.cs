using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Cửa sổ Pháp sư <c>com.g.e.sqjf</c> / <c>sqad</c> (1.1.2), toạ độ stage y xuống tính từ góc trên-trái khung
    /// (captures/evidence-smith-0212/README.md, bảng vị trí).
    /// </summary>
    public static class HudSmithSpec
    {
        /// <summary>Khung <c>c</c>: 668 × 390 = 20 + 628 + 20 × 44 + 280 + (6 + 40) + 20, giữa stage: (⌊(1068 − 668)/2⌋, 52).</summary>
        public static readonly Rect Box = new Rect(200, 52, 668, 390);

        /// <summary>Hàng tiêu đề <c>padTop(−44)</c> (không phải −58 như <c>sqba</c>): tấm 240 × 40 đỉnh ở 2.</summary>
        public const float PlateTop = 2;

        public static readonly Rect Close = new Rect(632, 0, 36, 36);

        /// <summary>Công tắc Thường / Cẩn thận của Nâng cấp (project đặt), hai nút ở phải, trên vùng nội dung.</summary>
        public static class Mode
        {
            public const float W = 100, H = 28, Gap = 4, Font = 14, Top = 45;

            /// <summary>Icon Kim (<see cref="HudCommonSpec.Gold"/>) sau chữ "Cẩn thận" (kiểu này tốn thêm Kim): cạnh <see cref="KimIcon"/>, cách chữ <see cref="KimGap"/>, cả cụm căn giữa nút.</summary>
            public const float KimIcon = 17, KimGap = 2;
            public static Rect At(bool careful, float right) => new Rect(right - (careful ? W : 2 * W + Gap), Top, W, H);
        }

        /// <summary>Stack chứa nội dung tab (<c>sqbm</c> / <c>sqj</c> / <c>sqbs</c>) 628 × 248.</summary>
        public static readonly Rect Stack = new Rect(20, 76, 628, 248);

        /// <summary>Nút <c>blue-bd-2-16</c> <c>size(110, 40).padTop(6).right()</c>.</summary>
        public static readonly Rect Start = new Rect(538, 330, 110, 40);
        public const string StartUp = "ui/x1/btn_blue", StartDown = "ui/x1/btn_blue_pressed", StartDisabled = "ui/x1/btn_blue_disabled";
        public static readonly Vector4 StartSlice = new Vector4(14, 14, 14, 14);
        public const float StartFont = 16;

        /// <summary>Nền mờ toàn màn <c>com.d.sqk.aA</c> = <c>ui/dim_overlay</c> lề 4, vẽ trước khung (<c>sqjf.draw</c>).</summary>
        public const string Dim = "ui/x1/dim_overlay";
        public static readonly Vector4 DimSlice = new Vector4(4, 4, 4, 4);

        /// <summary>
        /// Dải tiền <c>com.g.t.sqdn</c>: từ x 20, đáy ô ở y-up 77 (y xuống 339). Game gốc có ba ô 160 × 32 cách 170 (dải rộng 500);
        /// bản làm lại chỉ có Xu và Kim nên hai ô chia đều dải đó.
        /// </summary>
        public static class Money
        {
            public const float X = 20, Y = 339, H = 32, Gap = 10, Strip = 500;
            public const float W = (Strip - Gap) / 2, Step = W + Gap;
            public const float IconX = 6, IconGap = 3;
            public static readonly Vector2 XuIcon = new Vector2(21, 20), GoldIcon = new Vector2(21, 21);     // gốc m-gold 29 × 18; viên kim cương Kim, cỡ như Xu
            /// <summary>regular16 (<c>sqey.I</c>) BLACK. Đỉnh dòng = 16 + <c>sqey.I.b()</c> (OPEN): chữ đặt giữa ô.</summary>
            public const float ValueSize = 16;
        }

        /// <summary>Tab Nâng cấp <c>sqbm</c> (toạ độ trong Stack).</summary>
        public static class Upgrade
        {
            public const float Slot = 48;
            public static readonly Vector2 Left = new Vector2(79, 0), LeftAlone = new Vector2(141, 0), Right = new Vector2(203, 0);
            /// <summary>Mũi tên <c>sqbq</c>: <c>pointer_arrow</c> 11 khung, khung = (sqfr.c / 2) mod 11, vẽ 28 × 28.</summary>
            public static readonly Rect Arrow = new Rect(151, 10, 28, 28);
            public const string ArrowSheet = "unclassified/pointer_arrow";
            public const float ArrowFrameSize = 28;
            public const int ArrowFrames = 11, ArrowTicksPerFrame = 2;
            /// <summary>
            /// ScrollPane "inventory-detail" (nền <c>panel_list</c> lề 14) của lưới đá. Game gốc ở y 53; project đặt 62 để chữ trên viền lưới
            /// (<see cref="Picker.LegendH"/>) không dính đáy ô món.
            /// </summary>
            public static readonly Rect Grid = new Rect(0, 62, 330, 186);
            public static readonly Rect Text = new Rect(335, 0, 293, 248);
        }

        /// <summary>Tab Kết hợp <c>sqj</c> (toạ độ trong Stack): lưới style "inventory" 330 × 248, chữ như Nâng cấp.</summary>
        public static class Fuse
        {
            public static readonly Rect Grid = new Rect(0, 0, 330, 248);
            public static readonly Rect Text = new Rect(335, 0, 293, 248);
        }

        /// <summary>
        /// Danh sách bùa của Ghép bùa (project đặt), ở chỗ lưới của tab Kết hợp: mỗi dòng một thẻ (ảnh 44, tên và ghi chú, số bùa, nút
        /// "Bỏ"), dòng tổng ở dưới.
        /// </summary>
        public static class Charms
        {
            public const float Inset = 10, Gap = 4, RowH = 54, RowStep = RowH + Gap;
            public const float Icon = 44, IconX = 5, NameX = 54, TextTop = 3, NameFont = 14, NoteH = 14, NoteFont = 12;
            public const float QtyW = 44, QtyFont = 16, DropX = 62, DropW = 56, DropH = 34;
            public const float FootH = 22, CountFont = 15;
            public static readonly Color LockedColor = new Color32(0xA0, 0x40, 0x20, 0xFF), ReceivedColor = new Color32(0x1E, 0x7A, 0x2E, 0xFF);
        }

        /// <summary>Lưới đá <c>com.g.t.sqfs</c>: 6 cột = (330 − 2·10)/(48 + 2), ô 48 bước 50, ô (c, r) ở (16 + 50c, 17 + 50r) trong ScrollPane.</summary>
        public static class Cells
        {
            public const int Columns = 6;
            public const float Size = 48, Step = 50, Left = 16, Top = 17;

            /// <summary>Lưới nhiều nhất chừng này ô thì nằm giữa khung (project đặt), không dồn vào góc.</summary>
            public const int Few = 3;

            /// <summary>Cách từ ô cuối tới mũi tên và từ mũi tên tới món sẽ ra.</summary>
            public const float ArrowGap = 8;

            /// <summary>Lời dưới các ô (Chuyển hoá, Tách đá): cách ô, cao, cỡ chữ.</summary>
            public const float NoteGap = 10, NoteH = 40, NoteSize = 13;

            /// <summary>Số cột để các hàng đầy đều (12 ô: 6 + 6, không 8 + 4); không chia đều được thì <paramref name="max"/>.</summary>
            public static int EvenColumns(int cells, int max)
            {
                if (cells <= max) return Mathf.Max(1, cells);
                for (int c = max; c >= Columns; c--)
                    if (cells % c == 0) return c;
                return max;
            }
        }

        /// <summary>
        /// Bảng chữ <c>com.g.t.sqfu(293)</c>: rộng chữ 265, regular14 (<c>sqey.y</c>) BLACK, dòng đầu cách đỉnh ScrollPane 18,
        /// lề trái 14 (nền <c>panel_list</c> lề 14).
        /// </summary>
        public static class TextPanel
        {
            public const float Inset = 14, Top = 18, Width = 265, Size = 14;
        }

        /// <summary>Ô món 48 của lưới túi (<c>sqck</c>, docs/app/hud-windows.md#lưới-túi-sqck) và dấu đang mặc trên ô.</summary>
        public static class Bag
        {
            public const float Size = 48;

            /// <summary>
            /// Dấu đang mặc trên món đang mặc (icon ở góc dưới trái, góc trống của ô; ổ khoá ở trên trái, "+N" dưới
            /// phải): áo giáp lam viền vàng 48 × 48 điểm ảnh (design/icon-art/jobs/dang_mac.json, lần 2 ô 6), vẽ 11 × 11 cách mép 2.
            /// </summary>
            public const string WornMark = "ui/smith_worn_mark";
            public static readonly Rect WornMarkRect = new Rect(2, Size - 11 - 2, 11, 11);
        }

        /// <summary>
        /// Bảng chọn trang bị, đá, bùa của mọi cửa sổ Pháp sư, Bảo thạch, Chế tạo (project đặt): khung xanh giữa màn, bảng nội dung lùi như <see cref="HudPortraitDialogSpec"/>,
        /// một lưới ô; 8 cột để 8 món đang mặc vừa một hàng. Dọc: khung hẹp theo stage, số cột theo bề ngang.
        /// </summary>
        public static class Picker
        {
            public const float W = 540, H = 380, Margin = 8;
            public const float PanelX = 20, PanelTop = 50, PanelBottom = 20, Inset = 10;
            public const int Columns = 8;
            public const float Size = 48, Step = 56, EmptyFont = 16;
            /// <summary>Dòng tiêu đề "Đang mặc" / "Hành trang" trên mỗi phần của bảng chọn khi có món đang mặc: cao, cỡ chữ.</summary>
            public const float SectionH = 24, SectionFont = 15;
            /// <summary>Dấu "+" mảnh trong ô trống của Nâng cấp: xanh đậm hơn viền ô (68AFFD đo trên ảnh mock).</summary>
            public const float PlusFont = 34;
            public static readonly Color PlusInk = new Color32(61, 139, 224, 255);

            /// <summary>Chữ "Chọn trang bị" / "Chọn bùa bảo vệ" trên ô trống (mất khi đã chọn): cao 16, sát trên ô, rộng hơn ô mỗi bên 30.</summary>
            public const float LabelFont = 13, LabelH = 16, LabelGap = 1, LabelOut = 30;

            /// <summary>
            /// Lưới đá kiểu fieldset: không có nền khung, chỉ một đường viền mảnh bo góc (dày <see cref="LineW"/>, bán kính góc
            /// <see cref="Radius"/>, màu <see cref="Line"/>) vẽ bằng code; chữ "Chọn đá" căn giữa trên đường viền trên, viền đứt sau chữ
            /// (rộng bằng chữ cộng <see cref="LegendPad"/> mỗi bên, bắt đầu từ <see cref="LegendX"/>).
            /// </summary>
            public const float LegendX = 14, LegendH = 18, LegendFont = 13, LegendPad = 4;
            public const float LineW = 1.5f, Radius = 8;
            /// <summary>Ảnh viền có <see cref="LineDensity"/> điểm ảnh mỗi đơn vị sân khấu; pixelsPerUnit của sprite như ảnh HUD (100, khớp referencePixelsPerUnit của canvas), cỡ chỉnh bằng pixelsPerUnitMultiplier.</summary>
            public const int LineDensity = 4;
            public const float LinePpu = 100;
            public static readonly Color Line = new Color32(150, 186, 222, 255);

            /// <summary>Số cột vừa bề ngang <paramref name="inner"/> của vùng cuộn, nhiều nhất <see cref="Columns"/>.</summary>
            public static int ColumnsFor(float inner) => Mathf.Clamp(Mathf.FloorToInt((inner + Step - Size) / Step), 1, Columns);
        }

        /// <summary>Hiệu ứng lên cấp <c>sqbl</c>: 0,48 s, phóng 1 + (đổi bậc ? 0,40 : 0,25)·c, alpha 1 − c, hai lớp khi đổi bậc.</summary>
        public static class Flash
        {
            public const float Seconds = 0.48f, Grow = 0.25f, GrowTier = 0.40f;
        }

        /// <summary>
        /// Hiệu ứng nâng cấp ở ô món (project đặt, game-server/docs/rules/smith.md#hiệu-ứng-nâng-cấp-app), đơn vị stage và giây; thời điểm chung ở
        /// <see cref="Games.Core.Smith.SmithFxSpec"/>. Ảnh <c>ui/smith_fx_*</c> vẽ bằng code (tia, vòng, vệt) và sao <c>i-star</c> đổi sang vàng.
        /// </summary>
        public static class Fx
        {
            public const string Rays = "ui/smith_fx_rays", Ring = "ui/smith_fx_ring", Shine = "ui/smith_fx_shine", Star = "ui/smith_fx_star";
            public const string Spark = "unclassified/slotfx_glint";
            public const string StrikeSound = "smith_strike", SuccessSound = "smith_success", TierUpSound = "smith_tier", FailSound = "smith_fail";

            // Đập: ô lún xuống theo nhát búa, mỗi nhát một chùm tia lửa toả lên.
            public const float StrikeSquash = 0.10f, StrikeDip = 3, ImpactScale = 1.7f, ImpactAlpha = 0.9f;
            /// <summary>Đập nhiều ô cùng lúc (lưới): chia tia lửa, mỗi ô ít nhất <see cref="SparksMin"/>.</summary>
            public const int SparksPerHit = 10, SparksMin = 2;
            public const float SparkLife = 0.38f, SparkFan = 160, SparkSpeedMin = 90, SparkSpeedMax = 190, SparkGravity = 480, SparkRise = 10, SparkSize = 24;
            /// <summary>Vàng sáng, vàng, cam (bảng màu của icon-art).</summary>
            public static readonly System.Collections.Generic.IReadOnlyList<uint> SparkColours = new uint[] { 0xF7DF79, 0xF7C243, 0xF08A30 };

            // Thành công.
            public const float SuccessPop = 0.12f, SuccessPopSeconds = 0.22f, FadeOut = 0.35f;
            public const float RaysScale = 2.5f, TierRaysScale = 3.4f, RaysGrow = 0.22f, RaysFadeIn = 0.08f, RaysSpin = 40, RaysAlpha = 0.85f;
            public const float RingSeconds = 0.6f, RingFrom = 0.7f, RingTo = 3.6f;
            public const float ShineFrom = 0.06f, ShineSeconds = 0.34f, ShineW = 14, ShineH = 90, ShineAngle = -28, ShineAlpha = 0.9f;
            public const int Stars = 8, TierStars = 12;
            public const float StarRadius = 0.95f, TierStarRadius = 1.3f, StarSize = 15, StarSeconds = 0.75f, StarDelay = 0.08f;

            // Việc luôn thành công: cùng hình với thành công, nhỏ và nhạt hơn.
            public const int DoneStars = 6;
            public const float DoneRaysScale = 2.1f, DoneRaysAlpha = 0.75f, DoneStarRadius = 0.8f, DoneStarSeconds = 0.5f;

            // Chữ "Thất bại" (và "Tụt về +N") nổi ngay trên ô.
            public const float PopSeconds = 0.18f, FailPopFrom = 1.3f, PopFadeIn = 0.05f, Fall = 12, PopGap = 2;
            public const float WordW = 140, WordH = 18, WordSize = 15, SubSize = 12, SubH = 15, WordOutline = 1.2f;
            public const uint Red = 0xFF6A55, RedFoot = 0xD83A30, Outline = 0x4B2015;

            // Thất bại: chớp đỏ trong ô.
            public const float FlashSeconds = 0.38f, FlashAlpha = 0.55f;

            /// <summary>
            /// Băng "+N chữ" giữa màn khi thành công, theo hạng 1–7 (<see cref="Games.Core.Smith.SmithFxTimeline.Grade"/>): màu số và chữ theo màu viền
            /// ô của bậc (đo từ <c>slotfx_frame_t1…t5</c>: lục 247A3D, lam 1E62CA, tím 7C33CA, cam CF7811, đỏ C01A26), hạng 6–7 vàng của viền lửa.
            /// Hạng càng cao: số, chữ, tia sáng to hơn, thêm lớp tia, thêm sao, vòng sóng từ hạng 3.
            /// </summary>
            public static class Banner
            {
                public const string Rays = "ui/smith_fx_rays_white", GoldRays = "ui/smith_fx_rays", Band = "ui/smith_fx_band", Ring = "ui/smith_fx_ring_white";
                /// <summary>Hàng của <c>mb_numbers</c>: lục, lam, tím, cam, đỏ, vàng, vàng.</summary>
                public static readonly System.Collections.Generic.IReadOnlyList<int> NumberRow = new[] { 0, 3, 1, 4, 2, 5, 5 };
                /// <summary>Chữ: màu trên, màu dưới (chuyển dần), màu tia sáng.</summary>
                public static readonly System.Collections.Generic.IReadOnlyList<uint> WordColour = new uint[] { 0xE4FFD0, 0xDDF0FF, 0xF4E0FF, 0xFFF0C0, 0xFFE0D8, 0xFFF8C8, 0xFFFFFF };
                public static readonly System.Collections.Generic.IReadOnlyList<uint> WordFootColour = new uint[] { 0x4CC040, 0x3A8CF0, 0xA860F5, 0xF59020, 0xF04A3A, 0xF5B030, 0xFFC020 };
                public static readonly System.Collections.Generic.IReadOnlyList<uint> RayColour = new uint[] { 0x9CF07A, 0x8CC8FF, 0xD4A0FF, 0xFFC060, 0xFF8A70, 0xFFE08A, 0xFFF2B0 };
                public const uint WordOutline = 0x2A1020;

                public const float Seconds = 1.3f, SecondsPerGrade = 0.12f, PopSeconds = 0.24f, PopFrom = 2.4f, FadeOut = 0.35f, Rise = 14;
                public const float NumberScale = 1.55f, NumberScalePerGrade = 0.14f, NumberLift = -4;
                /// <summary>Băng của món ghép ra (Ghép Nhẫn, Ghép bùa, Dung hợp): cỡ icon thay cho số cấp.</summary>
                public const float ItemSize = 46, ItemSizePerGrade = 3;
                public const float WordSize = 21, WordSizePerGrade = 1.6f, WordTop = 6, WordW = 420, WordH = 34, Outline = 2;
                public const float BandW = 380, BandWPerGrade = 30, BandH = 132, BandY = -8;
                public const float RaysSize = 150, RaysSizePerGrade = 28, RaysAlpha = 0.55f, RaysAlphaPerGrade = 0.06f, RaysSpin = 30;
                /// <summary>Lớp tia thứ hai quay ngược, từ hạng này.</summary>
                public const int SecondRaysFrom = 4, RingFrom = 3;
                public const float RingSeconds = 0.7f, RingFrom0 = 0.4f, RingTo = 2.6f, RingSize = 120;
                public const int TwinkleBase = 2, TwinklePerGrade = 2;
                public const float TwinkleRadiusX = 105, TwinkleRadiusXPerGrade = 9, TwinkleRadiusY = 48, TwinkleSize = 16, TwinkleHz = 1.4f;
            }
        }

        /// <summary>
        /// Khi dọc (<c>sqo.g</c>), giả lập 1.1.2 ở stage 500 × 1068 (docs/remake/portrait-mode.md#lò-rèn-chế-tạo). <c>sqjf.b()</c> 0x2d7af00 và
        /// <c>sqad.b()</c> 0x28a4538: <c>q = sqo.g</c> (0x2d7f878), rộng nội dung min(<c>sqo.h</c>, 668) − 20 − 20 (lề <c>draw-bg-dlg-white</c>),
        /// Stack 460 × 400 (400 hằng), ô Stack 460 × 432, thêm một hàng rỗng cao 48 trước nút Bắt đầu (size 110 × 40, padTop 6, right).
        /// <c>sqjf.a(FF)</c> 0x2da4260 → <c>sqat.a(Window, Stage, c, q)</c> 0x28f6f60: q đúng thì Dialog lấp stage, tỉ lệ 1 (không thu như
        /// <see cref="HudPortraitDialogSpec"/>), khung giữa phần trên hàng nút rỗng 6. Toạ độ y xuống tính từ góc trên-trái khung.
        /// </summary>
        public static class Portrait
        {
            public const float MaxW = 668, Pad = 20, StackH = 400, EmptyRow = 48, ModeRow = 32;
            /// <summary>
            /// 44 + 32 (hàng tab của game gốc; bản này: hai nút Thường / Cẩn thận) + 400 + 48 + (6 + 40) + 20 = 590. Cửa sổ không có hai nút
            /// đó dùng <see cref="StackNoRow"/>: khung cao như nhau, nội dung lên một nửa chỗ hàng đó.
            /// </summary>
            public const float H = 44 + ModeRow + StackH + EmptyRow + 46 + 20;

            public static float W(int stageW) => Mathf.Min(stageW, MaxW);
            public static float ContentW(int stageW) => W(stageW) - 2 * Pad;

            public static Rect Stack(float contentW) => new Rect(Pad, 76, contentW, StackH);
            /// <summary>
            /// Stack khi không có hàng Thường / Cẩn thận (project đặt): lên <see cref="NoRowLift"/>, cao thêm chừng đó. Không lên hết
            /// <see cref="ModeRow"/>: nhãn trên hàng ô (Stack y − 17) phải nằm dưới bảng tên cửa sổ (đáy y = <see cref="PlateTop"/> + 40 = 42).
            /// </summary>
            public const float NoRowLift = 16;
            public static Rect StackNoRow(float contentW) => new Rect(Pad, 76 - NoRowLift, contentW, StackH + NoRowLift);

            /// <summary>Nút Bắt đầu: hàng 44 + 432 + 48 = 524, padTop 6, căn phải trong vùng nội dung.</summary>
            public static Rect Start(float contentW) => new Rect(Pad + contentW - 110, 44 + 32 + StackH + EmptyRow + 6, 110, 40);

            /// <summary>
            /// Dải tiền: <c>sqjf.draw</c> 0x2d8f5e4 nhánh q gọi <c>sqdn.a(Batch, c.x + n, c.y + o + 54, c.w − n − p)</c> (= 20, 74, 460);
            /// <c>sqdn.a4</c> 0x381c0c4: ba ô rộng <c>sqdn.b(460)</c> = 146, x, x + 156, x + 312, cao 32 (bản làm lại: hai ô Xu, Kim chia
            /// đều bề rộng đó). y lấy theo bảng <c>table3</c> nên thấp
            /// hơn khung 6 (hàng nút rỗng), như Chợ trời (máy P-shop.png). Đỉnh ô = 590 − 74 − 32 + 6 = 490.
            /// </summary>
            public const float MoneyX = 20, MoneyY = H - 74 - 32 + HudPortraitDialogSpec.BottomRow, MoneyGap = 10;
            public static float MoneyW(float contentW) => (int)(contentW - MoneyGap) / 2;

            /// <summary>
            /// Tab Nâng cấp <c>sqbm(18, 460, 400, true)</c> <c>k()</c> 0x314b3b4: bảng trên 460 × (400 − 130 − 8) = 262 gồm hàng ô cao 48
            /// padBottom 5 center (bản này cách 14 cho chữ trên viền lưới; hàng <c>l()</c> 0x3157a88 rộng 48 + 24 + 28 + 24 + 48 = 172, không đọc cờ dọc) và lưới 460 × 209; ô chữ
            /// <c>sqfu(460)</c> 460 × 130 padTop 8.
            /// </summary>
            public const float TextH = 130, TextGap = 8, SlotRow = 48, SlotRowGap = 14, SlotRowW = 172;
            public const float UpperH = StackH - TextH - TextGap;
            public static float SlotLeft(float contentW, bool alone) => (contentW - (alone ? Upgrade.Slot : SlotRowW)) / 2;
            public const float ArrowDx = 72, RightDx = 124;
            public static Rect UpgradeGrid(float contentW) => new Rect(0, SlotRow + SlotRowGap, contentW, UpperH - SlotRow - SlotRowGap);
            /// <summary>Danh sách bùa khi dọc: hết phần trên ô chữ (ô chữ như tab Nâng cấp).</summary>
            public static Rect CharmList(float contentW, float stackH = StackH) => new Rect(0, 0, contentW, stackH - TextH - TextGap);
            /// <summary>Ô chữ dưới hàng ô và lưới, kéo tới đáy Stack (<paramref name="stackH"/>: <see cref="StackH"/> hay Stack không hàng nút).</summary>
            public static Rect UpgradeText(float contentW, float stackH = StackH) => new Rect(0, UpperH + TextGap, contentW, stackH - UpperH - TextGap);
            /// <summary>Ô chữ cao <see cref="TextH"/> sát đáy Stack.</summary>
            public static Rect BottomText(float contentW, float stackH) => new Rect(0, stackH - TextH, contentW, TextH);

            /// <summary>
            /// Tab Kết hợp <c>sqj(n, 460, 400, true)</c>: <c>j()</c> 0x304d17c xếp lưới (ScrollPane "inventory") rồi chữ (padTop 8) một cột;
            /// <c>k()</c> 0x30565f4: cao lưới = min(400 − 130 − 8, ceil(14 + 14 + <c>sqfs.getPrefHeight</c>)), prefHeight = 48r + 2(r − 1) + 6
            /// (giả lập: n 2/5 → 54, n 18/24 → 154). Bảng 460 × 400 không gọi top(): khối lưới + chữ nằm giữa theo chiều cao. Bản này
            /// (project đặt): lưới sát trên, ô chữ kéo tới đáy Stack, không để hai khoảng trống trên dưới.
            /// </summary>
            public static float FuseGridH(int cells, float contentW)
            {
                int c = Mathf.Max(1, Columns(contentW));
                int rows = Mathf.Max(1, (cells + c - 1) / c);
                return Mathf.Min(UpperH, 2 * GridInset + Cells.Size * rows + Cells.Gap * (rows - 1) + 2 * Cells.Pad);
            }

            public static Rect FuseGrid(int cells, float contentW) => new Rect(0, 0, contentW, FuseGridH(cells, contentW));

            public static Rect FuseText(int cells, float contentW, float stackH = StackH)
            {
                Rect g = FuseGrid(cells, contentW);
                return new Rect(0, g.yMax + TextGap, contentW, stackH - g.yMax - TextGap);
            }

            const float GridInset = 14;

            /// <summary>
            /// Lưới <c>sqfs(460)</c>: cột = (460 − 2·10)/50 = 8 (<c>sqfs.a(Array, n)</c> 0x394917c), ô đầu ở
            /// (432 − (48c + 2(c − 1)))/2 với c = min(8, n) (<c>sqfs.draw</c> 0x394dba4: n ≥ 8 → 17, n 2 → 167, n 5 → 92), cộng lề 14.
            /// </summary>
            public static int Columns(float contentW) => (int)((contentW - 2 * 10) / Cells.Step);
            public static float CellLeft(int cells, float contentW)
            {
                int c = Mathf.Clamp(cells, 1, Mathf.Max(1, Columns(contentW)));
                return GridInset + Mathf.Floor((contentW - 2 * GridInset - (Cells.Size * c + Cells.Gap * (c - 1))) / 2);
            }

            /// <summary>Chữ <c>sqfu(w)</c>: xuống dòng ở w − 28 (<c>sqfu.a()</c> 0x395cfc8 gọi <c>sqd.a(chữ, 432)</c>).</summary>
            public static float TextWidth(float contentW) => contentW - 2 * TextPanel.Inset;

            public static class Cells
            {
                public const float Size = 48, Gap = 2, Step = 50, Top = 17, Pad = 3;
            }
        }

        /// <summary>
        /// Hộp chọn dòng giữ lại của Tẩy Linh có Định Linh Phù (project đặt 11/12): cùng khung với hộp số lượng, tiêu đề, mỗi dòng một nút
        /// xanh xếp dọc, nút "Hủy" dưới cùng.
        /// </summary>
        public static class Keep
        {
            public const float W = 420, LabelTop = 20, LabelH = 24, RowTop = 56, RowW = 320, RowH = 40, RowGap = 8, Bottom = 18, Font = 16;
            public const float ButtonW = 110, ButtonH = 40;

            /// <summary>Cao hộp cho <paramref name="rows"/> dòng: các nút dòng, khoảng cách, nút Hủy.</summary>
            public static float H(int rows) => RowTop + rows * (RowH + RowGap) + RowGap + ButtonH + Bottom;

            public static float RowY(int i) => RowTop + i * (RowH + RowGap);
        }

        /// <summary>
        /// "Ghép nhiều" của Luyện đá (project đặt): nút ở góc dưới phải bảng chữ (cả ngang lẫn dọc), hộp chọn cấp cùng khung với hộp số
        /// lượng của "Chọn nhiều".
        /// </summary>
        public static class Batch
        {
            public const float ButtonW = 110, ButtonH = 36, Inset = 8, Font = 16;
            /// <summary>Ghép nhanh khi dọc: nút cách mép phải lưới 2 ô (lề <c>panel_list</c> 14), giữa theo chiều cao.</summary>
            public const float GridInset = 14;
            /// <summary>Hộp chọn: hàng hai nút loại đá, nhãn, hàng − Đá cấp N +, chữ tính trước, hai nút.</summary>
            public const float W = 460, H = 392, KindTop = 22, KindW = 170, KindH = 36, KindGap = 10;
            public const float LabelTop = 66, LabelH = 24, StepTop = 98, StepH = 40, LevelW = 160, StepW = 40, Gap = 8;
            public const float SummaryTop = 150, SummaryH = 170, SummaryInset = 24, ButtonTop = 330;
        }

        /// <summary>
        /// Cửa sổ "Ghép nhanh" của Ghép Nhẫn Luyện Ngục (project đặt; game gốc 1.2.1 <c>com.g.s.sqa</c> rộng 444, cuộn; ô dải nhẫn 48, nút
        /// Ghép / Đóng 120 × 40). Bản làm lại không cuộn: một cột vừa stage ngang cao 500 và stage dọc rộng 500, nên ngang và dọc dùng chung
        /// số đo, khung giữa stage. Toạ độ y xuống tính từ góc trên-trái khung.
        /// </summary>
        public static class RingQuick
        {
            public const float W = 460, H = 486, Pad = 22;
            public const float IntroTop = 40, IntroH = 36, IntroFont = 14;

            /// <summary>Dải nhẫn: mỗi tầng một thẻ (ảnh 44, số nhẫn ở góc, tên tầng dưới), thẻ của tầng Từ sáng.</summary>
            public const float StripTop = 80, CardW = 62, CardH = 68, CardStep = 68, Icon = 44, IconTop = 4, TierTop = 50, TierH = 16, TierFont = 13;

            /// <summary>Bốn hàng − / + và hàng Dùng nhẫn.</summary>
            public const float RowTop = 156, RowH = 30, RowStep = 35, LabelW = 150, LabelFont = 15;
            public const float StepX = 176, StepW = 36, ValueW = 180, Gap = 6;
            public const float ModeW = 82, ModeGap = 5;

            public const float EstimateTop = 334, EstimateH = 52, ResultTop = 388, ResultH = 46, TextFont = 14;
            public const float ButtonTop = 436, ButtonW = 120, ButtonH = 40, ButtonGap = 30;

            public static float RowY(int i) => RowTop + i * RowStep;
            public static float StripLeft(int cards) => (W - (CardW + CardStep * (cards - 1))) / 2;
        }

        /// <summary>
        /// Hộp số lượng của "Chọn nhiều" (<c>com.g.e.sqhz</c>, nút OK đổi "Mua" → "Đặt"). Vị trí, cỡ chưa đọc (OPEN): khung và
        /// nút theo hộp hỏi <c>sqam</c> của bản làm lại.
        /// </summary>
        public static class Quantity
        {
            public const float W = 420, H = 190, LabelTop = 22, LabelH = 24, FieldTop = 66, FieldW = 120, FieldH = 40, StepW = 40, Gap = 8;
            public const float ButtonTop = 128, ButtonW = 110, ButtonH = 40, ButtonGap = 30, Font = 16;
        }
    }
}
