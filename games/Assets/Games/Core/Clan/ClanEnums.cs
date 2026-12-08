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
        /// <summary>Chi tiết một sứ quân (<c>sqx.a(I)</c>, giao thức 10).</summary>
        Detail = 2,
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
        /// <summary>Xin vào ải (<c>19</c>); server chỉ trả "Hãy vào ải qua doanh trại." như game gốc (vào ải là dòng NPC Tiên Phong Trại).</summary>
        RaidEnter = 25,
        /// <summary>Thẻ Binh pháp của bảng Hậu cần (<c>1a</c>).</summary>
        Tactics = 26,
        /// <summary>Nghiên cứu một Binh pháp (<c>1b id</c>).</summary>
        Research = 27,
        /// <summary>Thẻ Quân nhu (<c>1c</c>).</summary>
        Supplies = 28,
        /// <summary>Mua một mục Quân nhu (<c>1d mục số_lượng</c>).</summary>
        Buy = 29,
        /// <summary>Khởi binh, đổi châu hay huỷ khởi binh (<c>0x1e u8 châu</c>, <c>sqe.run</c>): châu 1–12, 0 là huỷ.</summary>
        SiegeDeclare = 30,
        /// <summary>Xin bảng Tranh hùng 12 châu (<c>0x1f</c>, <c>sqx.k()</c>).</summary>
        SiegeBoard = 31,
    }

    /// <summary>Loại của gói s2c 250 Clan.</summary>
    public enum ClanKind
    {
        Mine = 0,
        List = 1,
        Detail = 2,
        Applications = 6,
        Members = 11,
        Logs = 22,
        Activity = 23,
        Tactics = 26,
        /// <summary>Thẻ Binh pháp sau khi nghiên cứu (cùng bố cục với <see cref="Tactics"/>).</summary>
        Research = 27,
        Supplies = 28,
        /// <summary>Thẻ Quân nhu sau khi mua (cùng bố cục với <see cref="Supplies"/>).</summary>
        Buy = 29,
        /// <summary>Bảng Tranh hùng 12 châu (<c>sqa</c> + <c>sqb</c> của game gốc, thêm số của bản làm lại; giao thức 13).</summary>
        SiegeBoard = 31,
        Config = 100,
        Invite = 102,
        /// <summary>Lượt đánh phỉ đang diễn ra của sứ quân mình (<c>sqz</c>, lệnh <c>0x67</c>): lúc khởi binh, thách đấu, hạ một con, vào ải, kết thúc.</summary>
        Raid = 103,
        /// <summary>Server bảo mở bảng Hậu cần ở một thẻ (NPC Hậu Cần Trại; game gốc s2c/1265 lệnh <c>0x68</c>).</summary>
        OpenLogistics = 104,
    }

    /// <summary>Thẻ của bảng Hậu cần (<c>com.g.r.sqcl</c>), đúng byte <c>p</c> của lệnh <c>0x68</c>: 1 là Quân nhu, khác là Binh pháp.</summary>
    public enum LogisticsTab
    {
        Tactics = 0,
        Supplies = 1,
    }

    /// <summary>Dòng 2 của một hàng Binh pháp (<c>sqac.d(ah, lv)</c>).</summary>
    public enum TacticLine
    {
        /// <summary>"Mở ở sứ quân cấp d".</summary>
        Locked,
        /// <summary>"Đã đạt cấp tối đa".</summary>
        Max,
        /// <summary>"Lên cấp b+1: e Xu quân lương".</summary>
        Next,
    }

    /// <summary>Trạng thái của một mục Quân nhu (<c>sqac.a(sqab, J)</c>), xét theo thứ tự này; <see cref="Ready"/> thì nút Mua bật.</summary>
    public enum SupplyStatus
    {
        Ready,
        /// <summary>"Cần sứ quân cấp f để mở mục này" (server gửi mục chưa mở).</summary>
        Locked,
        /// <summary>"Đã đủ giới hạn tuần".</summary>
        WeekLimit,
        /// <summary>"Không đủ quân công, cần c".</summary>
        NeedMerit,
    }

    /// <summary>Chữ trong hộp khu trên HUD (<c>sqai.a(sqm, map, zone, name)</c>).</summary>
    public enum ZoneLabel
    {
        /// <summary>Bản đồ thường: số khu.</summary>
        Zone,
        /// <summary>Doanh trại: tên sứ quân của mình ("Doanh trại" khi chưa có tên).</summary>
        Camp,
        /// <summary>Bản đồ khác không đổi khu được: "Ải".</summary>
        Pass,
    }

    /// <summary>Mục tiêu tuần (<c>sqac.b</c>); server hiện chỉ có <see cref="MobWins"/>.</summary>
    public enum ClanGoalKind
    {
        MobWins = 1,
        Activity = 2,
        Raid = 3,
    }

    /// <summary>Loại lượt đánh phỉ (<c>sqz.f</c>, <c>sqac.c(f)</c>: 1 = "Phỉ tướng", số khác = "Tiễu phỉ").</summary>
    public enum ClanRaidKind
    {
        Bandits = 0,
        Warlord = 1,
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

    /// <summary>Giai đoạn của tuần Công thành (byte <c>phase</c> của gói SiegeBoard; game gốc không gửi).</summary>
    public enum SiegePhase
    {
        /// <summary>Thứ Hai đến thứ Bảy: khởi binh được.</summary>
        Declare = 0,
        /// <summary>Chủ nhật trước giờ Công thành: đã chốt danh sách.</summary>
        Waiting = 1,
        Running = 2,
        Ended = 3,
    }

    /// <summary>Nút của bảng 12 châu (<c>sqc.a(sqa, châu, Z, Z, I)</c> 0x22c06bc): 0 không có nút, 1 Khởi binh, 2 Đổi sang châu này,
    /// 3 Huỷ khởi binh.</summary>
    public enum SiegeAction
    {
        None = 0,
        Declare = 1,
        Switch = 2,
        Cancel = 3,
    }
}
