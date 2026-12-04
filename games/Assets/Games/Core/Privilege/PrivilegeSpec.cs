using Games.Core.Text;

namespace Games.Core.Privilege
{
    // docs/app/hud-windows.md#đặc-quyền-comgesqfn
    public static class PrivilegeSpec
    {
        public static string Title => L.T("privilege.window.title");
        public static string TabRecharge => L.T("privilege.tab.recharge");
        public static string TabBaoDien => L.T("privilege.tab.bao_dien");
        public const string Key = "RECHARGE_MONTHLY";

        public const string GroupSeparator = ".";
        public static string RowSuffix => L.T("privilege.row.suffix");
        public static string ProgressPrefix => L.T("privilege.progress.prefix");
        public static string ProgressSuffix => L.T("privilege.progress.suffix");
        public const string BarSlash = "/";
        public static string BarMax => L.T("common.text.max");
        public static string EndPrefix => L.T("privilege.window.end_prefix");
        public const string EndFormat = "HH:mm:ss dd/MM/yyyy";
        public static string Claimable => L.T("privilege.window.claimable");
        public static string NothingClaimable => L.T("privilege.window.nothing_claimable");
        public static string Loading => L.T("privilege.window.loading");
        public static string NoProgram => L.T("privilege.window.no_program");
        public static string NoMilestones => L.T("privilege.window.no_milestones");
        public static string NotReached => L.T("privilege.row.not_reached");
        public static string Claimed => L.T("privilege.row.claimed");
        public static string Claim => L.T("privilege.row.claim");
        public static string ClaimAll => L.T("privilege.window.claim_all");

        public const int StateLocked = 0, StateReady = 1, StateClaimed = 2;
        public const float FullBar = 1f;
        public const int VietnamOffsetHours = 7;
    }
}
