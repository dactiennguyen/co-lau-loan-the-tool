using UnityEngine;

namespace Games.UI.Specs
{
    // docs/app/ui-colors.md#màn-đăng-ký-comgesqfxc-0x2bc8938-đo-code
    public static class RegisterSpec
    {
        /// <summary>
        /// Hàng chữ nhắc nhập đúng Gmail dưới ô Gmail (thêm riêng, game gốc không có): đẩy dòng đồng ý, nút và khung xuống
        /// <see cref="NoteRow"/>.
        /// </summary>
        public const float NoteRow = 26, NoteHeight = 24, NoteGap = 1, NoteIndent = 11;
        public static readonly Vector2 PanelSize = new Vector2(686, 430 + NoteRow);
        public static readonly Rect Title = new Rect(201, -7, 284, 48);
        public static readonly Rect Close = new Rect(644, 0, 42, 42);
        public static readonly Rect Username = new Rect(36, 64, 301, 48);
        public static readonly Rect FullName = new Rect(349, 64, 301, 48);
        public static readonly Rect Password = new Rect(36, 119, 301, 48);
        public static readonly Rect Confirm = new Rect(349, 119, 301, 48);
        public static readonly Rect BirthLabel = new Rect(36, 167, 250, 36);
        public static readonly Rect BirthDay = new Rect(36, 203, 201, 48);
        public static readonly Rect BirthMonth = new Rect(242, 203, 202, 48);
        public static readonly Rect BirthYear = new Rect(449, 203, 201, 48);
        public static readonly Rect Email = new Rect(36, 258, 614, 48);
        public static readonly Rect EmailNote = new Rect(Email.x + NoteIndent, Email.yMax + NoteGap, Email.width - NoteIndent, NoteHeight);
        public static readonly Rect Agreement = new Rect(36, 314 + NoteRow, 614, 35);
        public static readonly Rect RegisterButton = new Rect(259, 357 + NoteRow, 168, 50);
        public static readonly Rect Message = new Rect(12, 435 + NoteRow, 662, 38);
        /// <summary>
        /// Hàng mã xác nhận (thêm riêng, game gốc không có; chỉ hiện khi server bật captcha): dưới chữ nhắc Gmail, đẩy dòng đồng ý, nút và
        /// khung xuống <see cref="CaptchaShift"/>. Trong hàng: ô nhập lấp phần trái, ảnh (cao <see cref="CaptchaPictureHeight"/>, rộng theo
        /// ảnh) trong khung ô nhập, nút đổi mã sát phải.
        /// </summary>
        public const float CaptchaRowGap = 7, CaptchaRowHeight = 48, CaptchaShift = CaptchaRowHeight + CaptchaRowGap;
        public static readonly Rect CaptchaRow = new Rect(Email.x, EmailNote.yMax + CaptchaRowGap, Email.width, CaptchaRowHeight);
        public const float CaptchaPictureHeight = 42, CaptchaFramePad = 3, CaptchaGap = 8;
        public const float CaptchaRefreshWidth = 110;
        public const int CaptchaRefreshFont = 17;

        /// <summary>
        /// Bản ngang khi hiện hàng mã: khung không được cao thêm đủ <see cref="CaptchaShift"/> (đỉnh lên đè chữ 18+ góc trên trái, đáy đẩy
        /// dòng báo lỗi ra khỏi màn 600). Đỉnh khung giữ chỗ cũ, khung chỉ dài xuống <see cref="PanelGrow"/>; phần thiếu bù bằng nhích khối ô
        /// nhập lên <see cref="Lift"/> và khép các khoảng quanh hàng mã, dòng đồng ý, nút. Không có mã thì bố cục như cũ.
        /// </summary>
        public static class WithCaptcha
        {
            public const float Lift = 8, RowGap = 4, AgreeGap = 2, ButtonFromAgree = 37;
            public static readonly Rect Row = new Rect(Email.x, EmailNote.yMax - Lift + RowGap, Email.width, CaptchaRowHeight);
            public static readonly Rect Agreement = new Rect(RegisterSpec.Agreement.x, Row.yMax + AgreeGap, RegisterSpec.Agreement.width, RegisterSpec.Agreement.height);
            public static readonly Rect RegisterButton =
                new Rect(RegisterSpec.RegisterButton.x, Agreement.y + ButtonFromAgree, RegisterSpec.RegisterButton.width, RegisterSpec.RegisterButton.height);
            public static readonly float PanelGrow = RegisterButton.y - RegisterSpec.RegisterButton.y;
            public static readonly Vector2 PanelSize = new Vector2(RegisterSpec.PanelSize.x, RegisterSpec.PanelSize.y + PanelGrow);
            public static readonly Vector2 PanelOffset = RegisterSpec.PanelOffset - new Vector2(0, PanelGrow / 2);
            public static readonly Rect Message = new Rect(RegisterSpec.Message.x, RegisterSpec.Message.y + PanelGrow, RegisterSpec.Message.width, RegisterSpec.Message.height);
        }
        public const int NoteFont = AuthArtSpec.Size14;
        public const int InputFont = 19;

        public const float DimAlpha = 0.4f;
        public const float PanelSlice = 1f / 1.2f;
        public static readonly Vector2 PanelOffset = new Vector2(0, 3);
        public static readonly Vector2 CornerSize = new Vector2(42, 42);
        public static readonly Rect AgreeBox = new Rect(0, 4, 27, 27);
        public const float AgreeTextX = 31;
        public const int SubmitFont = 19, MessageFont = 18;

        public static readonly Vector2 FieldPadding = new Vector2(11, 0);
        public const uint SelectionBlue = 0xA8CEFF;
        public const float SelectionAlpha = 192 / 255f;

        public static readonly Vector2 ChoiceArrowSize = new Vector2(45, 30);
        public static readonly Vector2 ChoiceArrowMargin = new Vector2(13, 0);
        public const float ChoiceCaptionLeft = 10, ChoiceCaptionRight = 52;
        public const float ChoiceListHeight = 285;
        public static readonly Vector2 ChoiceViewportMin = new Vector2(14, 12);
        public static readonly Vector2 ChoiceViewportMax = new Vector2(-30, -12);
        public const float ChoiceItemHeight = 44;
        public const float ChoiceItemTextLeft = 10;
        public static readonly Vector2 ChoiceScrollbarSize = new Vector2(15, 251);
        public static readonly Vector2 ChoiceScrollbarMargin = new Vector2(18, 0);

        public const int DefaultYearIndex = 30;
        public const string ArtResource = "GameRegister";

        /// <summary>
        /// Màn đăng ký khi dọc (Unity units trong khung, như bản ngang; docs/remake/portrait-mode.md). <c>com.g.e.sqfx.a(F, F)</c>
        /// 0x2bff300 → <c>a(Stage)</c> 0x2bea648: hẹp = <c>a(stage rộng)</c> 0x2bea2dc = <c>sqo.f() · 0,5 + 20 + 60 &gt; rộng</c>
        /// (sqo.f() = bề rộng stage ngang, 1068 trên máy) → khi dọc (rộng 500) dựng lại nội dung bằng <c>a(true)</c> 0x2bd777c
        /// (giả lập): mỗi ô nhập một hàng 400 × 40 (padTop 10 hàng đầu, 6 các hàng sau, lề 10), ba ô ngày sinh (400 − 12) / 3 =
        /// 129,33 cách 4, dòng đồng ý xuống hai hàng 25 (hàng hai lùi theo cột chữ), ô nút 42 padTop 10. Bản ngang: hai ô một hàng,
        /// ngày sinh (sqo.f()/2 − 24 − 8) / 3. Lề khung (25 mỗi bên, 64 trên, 22,6 dưới) giữ theo bản ngang.
        /// </summary>
        public static class Portrait
        {
            const float S = HudStageSpec.Scale;
            public const float NarrowHalf = 0.5f, NarrowAdd = 20 + 60;
            /// <summary><c>sqfx.a(F)</c> 0x2bea2dc: bố cục hẹp khi <c>sqo.f() · 0,5 + 20 + 60 &gt; rộng stage</c>.</summary>
            public static bool Narrow(float landscapeW, float stageW) => landscapeW * NarrowHalf + NarrowAdd > stageW;
            public const float FieldStage = 400, RowStage = 40 + 6, BirthGapStage = 4, AgreeRowStage = 25, ButtonPadStage = 10;
            public const float Left = 37, FieldW = FieldStage * S, Row = RowStage * S;
            public const float BirthW = (FieldStage - 3 * BirthGapStage) / 3 * S, BirthGap = BirthGapStage * S;
            public const float Top = 64, PanelW = Left * 2 + FieldW;
            public static readonly Rect Title = new Rect((PanelW - 284) / 2, -7, 284, 48);
            public static readonly Rect Close = new Rect(PanelW - 42, 0, 42, 42);
            public static readonly Rect Username = new Rect(Left, Top, FieldW, 48);
            public static readonly Rect FullName = new Rect(Left, Top + Row, FieldW, 48);
            public static readonly Rect Password = new Rect(Left, Top + 2 * Row, FieldW, 48);
            public static readonly Rect Confirm = new Rect(Left, Top + 3 * Row, FieldW, 48);
            // Nhãn "Ngày sinh" và hàng ngày sinh cách hàng trên như bản ngang (BirthLabel − Password = 48, BirthDay − Password = 84).
            public static readonly Rect BirthLabel = new Rect(Left, Confirm.y + 48, 250, 36);
            // Ba ô chỉ rộng 3 · 129,33 + 2 · 4 = 396 trong ô 400 (growX): bảng con căn giữa (Table mặc định center) → lùi 2.
            public const float BirthInset = (FieldStage - 3 * (FieldStage - 3 * BirthGapStage) / 3 - 2 * BirthGapStage) / 2 * S;
            public static readonly Rect BirthDay = new Rect(Left + BirthInset, Confirm.y + 84, BirthW, 48);
            public static readonly Rect BirthMonth = new Rect(BirthDay.x + BirthW + BirthGap, BirthDay.y, BirthW, 48);
            public static readonly Rect BirthYear = new Rect(BirthDay.x + 2 * (BirthW + BirthGap), BirthDay.y, BirthW, 48);
            public static readonly Rect Email = new Rect(Left, BirthDay.y + Row, FieldW, 48);
            public static readonly Rect EmailNote =
                new Rect(Left + NoteIndent, Email.yMax + NoteGap, FieldW - NoteIndent, NoteHeight);
            public static readonly Rect CaptchaRow = new Rect(Left, EmailNote.yMax + CaptchaRowGap, FieldW, CaptchaRowHeight);
            public static readonly Rect Agreement = new Rect(Left, Email.y + Row + NoteRow, FieldW, 35 + AgreeRowStage * S);
            public const float AgreeLine2 = AgreeRowStage * S;
            public static readonly Rect RegisterButton =
                new Rect((PanelW - 168) / 2, Agreement.y + 2 * AgreeRowStage * S + ButtonPadStage * S, 168, 50);
            // Khoảng từ đỉnh nút tới đáy khung giữ như bản ngang.
            public static readonly Vector2 PanelSize = new Vector2(PanelW, RegisterButton.y + RegisterSpec.PanelSize.y - RegisterSpec.RegisterButton.y);
            public static readonly Rect Message = new Rect(12, PanelSize.y + 5, PanelW - 24, 38);
        }
    }
}
