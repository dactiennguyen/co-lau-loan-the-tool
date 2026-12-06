namespace Games.Core.Clan
{
    /// <summary>Chức trong sứ quân, đúng số trên gói (<c>sqy.a(I)</c>; game-server/docs/rules/clan.md#chức).</summary>
    public enum ClanRole
    {
        Soldier = 0,
        Elite = 1,
        Commander = 2,
        Strategist = 3,
        Leader = 4,
    }

    /// <summary>Cách nhận người (<c>sql.a(I)</c>): đủ cấp là vào, Thống lĩnh trở lên duyệt đơn, chỉ vào bằng lời mời.</summary>
    public enum ClanAdmission
    {
        Auto = 0,
        Review = 1,
        Closed = 2,
    }

    /// <summary>Lệnh của gói c2s 250 Clan (giữ số lệnh của <c>c2s/1265</c> game gốc; game-server/docs/rules/clan.md#giao-thức).</summary>
    public enum ClanCommand
    {
        Mine = 0,
        List = 1,
        Create = 3,
        Apply = 4,
        CancelApply = 5,
        Applications = 6,
        Approve = 7,
        Reject = 8,
        Invite = 9,
        AnswerInvite = 10,
        Members = 11,
        Kick = 12,
        SetRole = 13,
        Transfer = 14,
        Leave = 15,
        Disband = 16,
        CancelDisband = 17,
        SetNotice = 18,
        SetAdmission = 19,
        Donate = 20,
        Upgrade = 21,
        Logs = 22,
        Activity = 23,
    }

    /// <summary>Loại của gói s2c 250 Clan.</summary>
    public enum ClanKind
    {
        Mine = 0,
        List = 1,
        Applications = 6,
        Members = 11,
        Logs = 22,
        Activity = 23,
        Config = 100,
        Invite = 102,
    }

    /// <summary>Mục tiêu tuần (<c>sqac.b</c>); server hiện chỉ có <see cref="MobWins"/>.</summary>
    public enum ClanGoalKind
    {
        MobWins = 1,
        Activity = 2,
        Raid = 3,
    }

    /// <summary>Tab của bảng Sứ quân khi đã vào, theo số <c>sqi.t</c> của game gốc (thứ tự hiện ở <see cref="ClanRules.Tabs"/>).</summary>
    public enum ClanTab
    {
        Overview = 0,
        Members = 1,
        Applications = 2,
        Log = 3,
        Activity = 4,
    }

    /// <summary>Nút ở hàng dưới tab Tổng quan (<c>sqi.a21</c>).</summary>
    public enum ClanOverviewAction
    {
        Donate,
        Upgrade,
        Notice,
        Leave,
        Disband,
        CancelDisband,
    }

    /// <summary>Nút ở hàng dưới tab Thành viên (<c>sqi.b31</c>).</summary>
    public enum ClanMemberAction
    {
        Invite,
        SetRole,
        Transfer,
        Kick,
    }
}
