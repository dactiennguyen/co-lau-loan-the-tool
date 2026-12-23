using Games.Core.Text;

namespace Games.UI.Specs
{
    /// <summary>
    /// Hai hộp Khiêu chiến (docs/app/events/20-dau-truong.md mục "Hộp khiêu chiến"). Khung chung <c>com.g.e.sqbb</c> = khung của
    /// <c>BattleDialogLayout.Box</c> + <c>BagDialog.Shell</c> (nền trắng, bảng tên 240 × 24, nút đóng 36) cộng một hàng trống cao 12 dưới
    /// nội dung. Kiểu chữ của nhãn chưa REA: chữ đậm 16, dòng 16, đếm ngược thường 14 khớp khoảng cách các dòng trên ảnh DT2
    /// (<c>kc-gui</c>, <c>kc-nhan</c>) [Chưa đo từ code].
    /// </summary>
    public static class HudDuelSpec
    {
        public static string Title => L.T("arena.invite.title");
        /// <summary>Hàng trống <c>table.add().height(12)</c> của <c>sqbb</c> dưới nội dung.</summary>
        public const float FrameSpacer = 12;
        /// <summary>Nút <c>blue-bd-2-16</c> / <c>btn-gray-bd-16</c> 130 × 40, nút đầu padRight 16, hàng nút padTop 16.</summary>
        public const float ButtonW = 130, ButtonH = 40, ButtonGap = 16, ButtonTop = 16, ButtonFont = 16;
        public const float TextFont = 16, TextLine = 16;
        public const string MarkWatch = "unclassified/ld_mark_view", MarkNoSkills = "unclassified/ld_mark_noskill";
        /// <summary>Ô dấu của hàng "Cho xem" / "Không dùng kỹ năng" (ảnh 20 × 20 ở mật độ 2), chữ cách 6.</summary>
        public const float MarkSize = 20, MarkGap = 6;

        /// <summary>Hộp gửi lời mời <c>com.g.m.sqj</c>.</summary>
        public static class Send
        {
            /// <summary>Hàng trống rộng 420 quyết định bề rộng nội dung.</summary>
            public const float Width = 420;
            /// <summary>Nhãn "Mời X (cấp N) đấu": wrap, rộng 364, padTop 14 (ô căn giữa nên lề trái (420 − 364) / 2 = 28).</summary>
            public const float LabelW = 364, LabelTop = 14;
            /// <summary>Ô "Cho xem" padLeft 28 padTop 12, ô "Không dùng kỹ năng" padLeft 28 padTop 10.</summary>
            public const float CheckLeft = 28, WatchTop = 12, NoSkillsTop = 10, CheckBox = 32;
            /// <summary>Ô tích xanh bo góc (như ảnh DT2 <c>kc-gui</c>), vẽ 26 giữa ô 32.</summary>
            public const string CheckOn = HudCommonSpec.Check.On, CheckOff = HudCommonSpec.Check.Off;
            public const float CheckArt = 26;
            /// <summary>Khoá của nhãn: có cấp / không biết cấp (chuỗi gốc <c>"Mời " + tên + " (cấp " + N + ") đấu"</c>, <c>" đấu"</c>).</summary>
            public const string AskKey = "arena.invite.ask", AskNoLevelKey = "arena.invite.ask_no_level";
            public static string Watch => L.T("arena.invite.watch");
            public static string NoSkills => L.T("arena.invite.no_skills");
            public static string Ok => L.T("arena.invite.send");
            public static string Cancel => L.T("arena.invite.cancel");
        }

        /// <summary>Phần thưởng trong hai hộp (game-server/docs/rules/arena.md#phần-thưởng-khiêu-chiến) [project đặt, game gốc không có].</summary>
        public static class Prize
        {
            /// <summary>Ô "Có phần thưởng" cách ô trên; hàng chọn tiền và số góp; dòng "Đóng góp…, phần thưởng…" dưới hàng.</summary>
            public const float Top = 10, RowTop = 6, RowH = 32, NoteTop = 6, NoteLine = 16, NoteFont = 14, CurrencyW = 72, Gap = 8;
            /// <summary>Nút "?" cạnh chữ.</summary>
            public const float HelpSize = 28, HelpFont = 15, HelpSpacing = 1.15f;
            public const string HelpMark = "?";
            /// <summary>Màu chữ về tiền góp, như dòng phí ở Chợ trời.</summary>
            public const uint NoteInk = HudMarketSpec.SellDialog.FeeInk;
            /// <summary>Khung phần thưởng của lời mời tới, dưới dòng Thắng/Thua: hàng "Mỗi bên đóng góp" và hàng "Phần thưởng", số tiền hai hàng
            /// thẳng cột; dưới là phí và khi nào mất. Thẻ vàng của dòng đang chọn để không lẫn với lời mời thường.</summary>
            public const float IncomingTop = 8, IncomingBottom = 6, CardPad = 10, CardLine = 26, AmountLeft = 146, CoinSize = 24, CoinGap = 6;
            public const float LabelFont = 16, AmountFont = 18, TermsTop = 5, TermsFont = 14;
            public const string Card = HudCommonSpec.RowCardSelected;
            public const uint WinInk = 0xb34700;
            public static string StakeLabel => L.T("arena.prize.incoming_stake");
            public static string PayoutLabel => L.T("arena.prize.incoming_payout");
            public static string Title => L.T("arena.prize.title");
            public static string Label => L.T("arena.prize.label");
            public static string Hint => L.T("arena.prize.hint");
            public static string HelpClose => L.T("common.button.close");
        }

        /// <summary>Hộp lời mời tới <c>com.g.m.sqf</c>.</summary>
        public static class Incoming
        {
            /// <summary>Hàng trống rộng 440; bảng chữ + biểu tượng rộng 400, padTop 14.</summary>
            public const float Width = 440, RowW = 400, RowTop = 14;
            /// <summary>Ô biểu tượng <c>ic_action_challenge</c> cỡ 44, padRight 14, căn trên; ảnh vẽ cỡ gốc 28 giữa ô (như ảnh DT2
            /// <c>kc-nhan</c>).</summary>
            public const string Icon = "ui/ic_action_challenge";
            public const float IconSize = 44, IconGap = 14, IconArt = 28;
            /// <summary>Chữ "X (cấp N) mời bạn đấu" wrap rộng 326; "Thắng a, Thua b" padTop 4; hàng dấu padTop 4; đếm ngược
            /// <c>lb-regular-14</c> navy padTop 6.</summary>
            public const float TextW = 326, RecordTop = 4, MarksTop = 4, CountdownTop = 6, CountdownFont = 14, CountdownLine = 16;
            public static string Agree => L.T("common.button.agree");
            public static string Refuse => L.T("arena.incoming.refuse");
        }
    }
}
