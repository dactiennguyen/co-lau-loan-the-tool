namespace Games.Core.Privilege
{
    // docs/app/hud-windows.md#đặc-quyền-comgesqfn
    public static class PrivilegeSpec
    {
        public const string Title = "Đặc quyền";
        public const string TabRecharge = "Nạp tích lũy", TabBaoDien = "Bảo Điển";
        public const string Key = "RECHARGE_MONTHLY";

        public const string GroupSeparator = ".";
        public const string RowSuffix = " Lượng";
        public const string ProgressPrefix = "Đã nạp ", ProgressSuffix = " Lượng";
        public const string BarSlash = "/";
        public const string BarMax = "Tối đa";
        public const string EndPrefix = "Kết thúc vào lúc: ";
        public const string EndFormat = "HH:mm:ss dd/MM/yyyy";
        public const string Claimable = "Có phần thưởng đang chờ nhận";
        public const string NothingClaimable = "Chưa có phần thưởng nào nhận được";
        public const string Loading = "Đang tải…";
        public const string NoProgram = "Hiện chưa có chương trình nào";
        public const string NoMilestones = "Chương trình này chưa có mốc nào";
        public const string NotReached = "Chưa đạt", Claimed = "Đã nhận";
        public const string Claim = "Nhận";
        public const string ClaimAll = "Nhận tất cả";

        public const int StateLocked = 0, StateReady = 1, StateClaimed = 2;
        public const float FullBar = 1f;
        public const int VietnamOffsetHours = 7;
    }
}
