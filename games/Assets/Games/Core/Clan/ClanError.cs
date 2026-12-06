using Games.Core.Text;

namespace Games.Core.Clan
{
    /// <summary>
    /// Lỗi client kiểm trước khi gửi lệnh Sứ quân (<see cref="ClanRules"/>). Chữ ở <see cref="ClanErrorText.Of"/> (khoá
    /// <c>clan.error.&lt;tên&gt;</c>); câu theo game gốc khi đã đo (docs/app/events/22-su-quan.md#chức-và-quyền, bảng Hộp thoại).
    /// </summary>
    public enum ClanError
    {
        None,
        /// <summary>"Bạn không có quyền làm việc này".</summary>
        NoPermission,
        /// <summary>"Hãy chọn một thành viên trước" (hộp C43).</summary>
        NoSelection,
        /// <summary>"Không thể chọn chính mình" (hộp C43).</summary>
        SelectedSelf,
        /// <summary>"Chức không hợp lệ" (hộp D44).</summary>
        InvalidRole,
        /// <summary>Tên sứ quân ngắn / dài quá (câu của project, số theo Config).</summary>
        NameLength,
        /// <summary>Tên có ký tự lạ hay hai dấu cách liền (câu của <c>sqt</c>).</summary>
        NameChars,
        /// <summary>"Mỗi lần góp tối thiểu 1.000 Xu" (hộp x37).</summary>
        DonateTooSmall,
        /// <summary>Cáo thị quá dài (câu của project theo dòng "Tối đa 150 ký tự").</summary>
        NoticeTooLong,
        /// <summary>"Cấp tối thiểu từ 10 đến 300" (<c>sqbv</c>).</summary>
        MinLevelRange,
        /// <summary>"Sứ quân đã đạt cấp tối đa" (hộp y39).</summary>
        MaxLevel,
        /// <summary>"Hãy gõ lại tên Sứ quân &lt;tên&gt;" (hộp A41).</summary>
        DisbandName,
    }

    /// <summary>Chữ của <see cref="ClanError"/>: chỗ duy nhất đổi lỗi thành câu.</summary>
    public static class ClanErrorText
    {
        /// <param name="config">số trong câu (độ dài tên, góp tối thiểu, cấp tối thiểu).</param>
        /// <param name="clanName">tên sứ quân cho <see cref="ClanError.DisbandName"/>.</param>
        public static string? Of(ClanError error, ClanConfig config, string clanName = "") => error switch
        {
            ClanError.None => null,
            ClanError.NoPermission => L.T("clan.error.no_permission"),
            ClanError.NoSelection => L.T("clan.error.no_selection"),
            ClanError.SelectedSelf => L.T("clan.error.selected_self"),
            ClanError.InvalidRole => L.T("clan.error.invalid_role"),
            ClanError.NameLength => L.F("clan.error.name_length", ("min", config.NameMin), ("max", config.NameMax)),
            ClanError.NameChars => L.T("clan.error.name_chars"),
            ClanError.DonateTooSmall => L.F("clan.error.donate_too_small", ("min", ClanText.Money(config.DonateMin))),
            ClanError.NoticeTooLong => L.F("clan.error.notice_too_long", ("max", config.NoticeMax)),
            ClanError.MinLevelRange => L.F("clan.error.min_level_range", ("low", config.MinLevelLow), ("high", config.MinLevelHigh)),
            ClanError.MaxLevel => L.T("clan.error.max_level"),
            ClanError.DisbandName => L.F("clan.error.disband_name", ("name", clanName)),
            _ => "",
        };
    }
}
