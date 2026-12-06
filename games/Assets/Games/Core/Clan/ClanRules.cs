using System.Collections.Generic;

namespace Games.Core.Clan
{
    /// <summary>
    /// Quyền theo chức và kiểm tra phía client của bảng Sứ quân, đúng các hàm <c>com.mh.ah.sqy</c> của game gốc
    /// (docs/app/events/22-su-quan.md#chức-và-quyền). Server kiểm lại mọi lệnh; client chỉ ẩn nút và chặn lỗi hiển nhiên.
    /// </summary>
    public static class ClanRules
    {
        /// <summary>Mời, xem / duyệt / từ chối đơn, đổi Cách nhận người: Thống lĩnh trở lên (<c>sqy.b</c>).</summary>
        public static bool CanRecruit(ClanRole r) => r >= ClanRole.Commander;

        /// <summary>Đổi chức (<c>sqy.c</c>), nhường Chủ soái (<c>sqy.d</c>): Chủ soái.</summary>
        public static bool CanSetRole(ClanRole r) => r == ClanRole.Leader;

        public static bool CanTransfer(ClanRole r) => r == ClanRole.Leader;

        /// <summary>Nâng cấp, sửa Cáo thị: Quân sư trở lên (<c>sqy.e</c>).</summary>
        public static bool CanManage(ClanRole r) => r >= ClanRole.Strategist;

        /// <summary>Rời: mọi chức trừ Chủ soái (<c>sqy.f</c>).</summary>
        public static bool CanLeave(ClanRole r) => r != ClanRole.Leader;

        /// <summary>Giải tán, huỷ giải tán: Chủ soái (<c>sqy.g</c>).</summary>
        public static bool CanDisband(ClanRole r) => r == ClanRole.Leader;

        /// <summary>Trục xuất người chức <paramref name="target"/> (<c>sqy.a(r, đích)</c>): Quân sư đuổi người chức dưới Quân sư, Chủ
        /// soái đuổi mọi người trừ Chủ soái.</summary>
        public static bool CanKick(ClanRole me, ClanRole target) =>
            me == ClanRole.Strategist && target < ClanRole.Strategist || me == ClanRole.Leader && target != ClanRole.Leader;

        static readonly IReadOnlyList<ClanRole> FromSoldier = new[] { ClanRole.Commander, ClanRole.Strategist };
        static readonly IReadOnlyList<ClanRole> FromCommander = new[] { ClanRole.Soldier, ClanRole.Strategist };
        static readonly IReadOnlyList<ClanRole> FromStrategist = new[] { ClanRole.Soldier, ClanRole.Commander };
        static readonly IReadOnlyList<ClanRole> None = new ClanRole[0];

        /// <summary>Chức chọn được trong hộp Đổi chức cho người đang giữ chức <paramref name="target"/> (<c>sqy.h</c>); Tinh binh do
        /// server tự phong nên không có trong danh sách.</summary>
        public static IReadOnlyList<ClanRole> SelectableRoles(ClanRole target) => target switch
        {
            ClanRole.Soldier => FromSoldier,
            ClanRole.Elite => FromSoldier,
            ClanRole.Commander => FromCommander,
            ClanRole.Strategist => FromStrategist,
            _ => None,
        };

        /// <summary>
        /// Tab theo chức, đúng thứ tự trên ảnh của Chủ soái (<c>captures/guild-2026-12-05/sq-*.png</c>): Tổng quan, Hoạt động, Thành
        /// viên, (Đơn xin), Nhật ký. Đơn xin chỉ cho Thống lĩnh trở lên (<c>sqi.n12</c> chọn danh sách tab bằng <c>sqy.b</c>).
        /// </summary>
        public static IReadOnlyList<ClanTab> Tabs(ClanRole r)
        {
            var tabs = new List<ClanTab> { ClanTab.Overview, ClanTab.Activity, ClanTab.Members };
            if (CanRecruit(r)) tabs.Add(ClanTab.Applications);
            tabs.Add(ClanTab.Log);
            return tabs;
        }

        /// <summary>Hàng nút Tổng quan (<c>sqi.a21</c>, chạy giả lập với chức 0–4 và cờ giải tán).</summary>
        public static IReadOnlyList<ClanOverviewAction> OverviewActions(ClanRole r, bool disbanding)
        {
            var list = new List<ClanOverviewAction> { ClanOverviewAction.Donate };
            if (CanManage(r))
            {
                list.Add(ClanOverviewAction.Upgrade);
                list.Add(ClanOverviewAction.Notice);
            }
            if (CanLeave(r)) list.Add(ClanOverviewAction.Leave);
            if (CanDisband(r)) list.Add(disbanding ? ClanOverviewAction.CancelDisband : ClanOverviewAction.Disband);
            return list;
        }

        /// <summary>
        /// Hàng nút tab Thành viên (<c>sqi.b31</c>): Mời theo <c>sqy.b</c>, Đổi chức <c>sqy.c</c>, Nhường <c>sqy.d</c>. Trục xuất: game gốc
        /// kiểm lúc bấm (<c>sqi.F46</c>); bản làm lại chỉ hiện cho Quân sư, Chủ soái (chức đuổi được ai đó) [project đặt].
        /// </summary>
        public static IReadOnlyList<ClanMemberAction> MemberActions(ClanRole r)
        {
            var list = new List<ClanMemberAction>();
            if (CanRecruit(r)) list.Add(ClanMemberAction.Invite);
            if (CanSetRole(r)) list.Add(ClanMemberAction.SetRole);
            if (CanTransfer(r)) list.Add(ClanMemberAction.Transfer);
            if (r >= ClanRole.Strategist) list.Add(ClanMemberAction.Kick);
            return list;
        }

        /// <summary>Người đã chọn ở tab Thành viên cho Đổi chức, Nhường, Trục xuất (hộp C43).</summary>
        public static ClanError CheckTarget(ClanMember? target, string myName)
        {
            if (target == null) return ClanError.NoSelection;
            if (!string.IsNullOrEmpty(myName) && target.Name == myName) return ClanError.SelectedSelf;
            return ClanError.None;
        }

        public static ClanError CheckKick(ClanRole me, ClanMember? target, string myName)
        {
            ClanError e = CheckTarget(target, myName);
            if (e != ClanError.None) return e;
            return CanKick(me, target!.Role) ? ClanError.None : ClanError.NoPermission;
        }

        /// <summary>Hộp D44: chức mới phải nằm trong <see cref="SelectableRoles"/>.</summary>
        public static ClanError CheckRole(ClanRole current, ClanRole next)
        {
            foreach (ClanRole r in SelectableRoles(current))
                if (r == next) return ClanError.None;
            return ClanError.InvalidRole;
        }

        /// <summary>
        /// Tên sứ quân (<c>sqay.b2</c>, <c>sqt</c>): độ dài <see cref="ClanConfig.NameMin"/>–<see cref="ClanConfig.NameMax"/> sau khi bỏ
        /// cách hai đầu; chỉ chữ (kể cả có dấu), số và một dấu cách giữa hai từ. Bộ lọc ký tự là luật project (<c>sqt.a</c> chưa chạy
        /// được), cùng luật server (game-server/docs/rules/clan.md#số-và-luật).
        /// </summary>
        public static ClanError CheckName(string? name, ClanConfig config)
        {
            string n = (name ?? "").Trim();
            if (n.Length < config.NameMin || n.Length > config.NameMax) return ClanError.NameLength;
            bool space = false;
            foreach (char c in n)
            {
                if (c == ' ')
                {
                    if (space) return ClanError.NameChars;
                    space = true;
                    continue;
                }
                if (!char.IsLetterOrDigit(c) && !IsCombiningMark(c)) return ClanError.NameChars;
                space = false;
            }
            return ClanError.None;
        }

        static bool IsCombiningMark(char c) =>
            char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.NonSpacingMark;

        /// <summary>Số Xu góp (hộp x37): số nguyên dương, tối thiểu <see cref="ClanConfig.DonateMin"/>.</summary>
        public static ClanError CheckDonate(string? text, ClanConfig config, out uint xu)
        {
            xu = 0;
            if (!uint.TryParse((text ?? "").Trim(), out xu) || xu < config.DonateMin) return ClanError.DonateTooSmall;
            return ClanError.None;
        }

        /// <summary>Cáo thị (hộp z40): tối đa <see cref="ClanConfig.NoticeMax"/> ký tự.</summary>
        public static ClanError CheckNotice(string? text, ClanConfig config) =>
            (text ?? "").Trim().Length > config.NoticeMax ? ClanError.NoticeTooLong : ClanError.None;

        /// <summary>Cấp tối thiểu của Cách nhận người (<c>sqbv.b2</c>).</summary>
        public static ClanError CheckMinLevel(string? text, ClanConfig config, out int level)
        {
            if (!int.TryParse((text ?? "").Trim(), out level) || level < config.MinLevelLow || level > config.MinLevelHigh) return ClanError.MinLevelRange;
            return ClanError.None;
        }

        /// <summary>Giải tán (hộp A41): phải gõ lại đúng tên sứ quân.</summary>
        public static ClanError CheckDisband(string? typed, ClanMine mine) =>
            (typed ?? "").Trim() == mine.Name ? ClanError.None : ClanError.DisbandName;

        /// <summary>Nâng cấp (hộp y39): đã cấp tối đa thì báo, không hỏi.</summary>
        public static ClanError CheckUpgrade(ClanMine mine) => mine.MaxLevel ? ClanError.MaxLevel : ClanError.None;

        /// <summary>Số trang hợp lệ cho nút <c>&lt;</c> / <c>&gt;</c>: trong 1…tổng trang.</summary>
        public static int ClampPage(int page, int pages) => page < 1 ? 1 : page > System.Math.Max(1, pages) ? System.Math.Max(1, pages) : page;
    }
}
