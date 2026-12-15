using System.Collections.Generic;
using Games.Core.GiftCode;
using Games.Core.Welfare;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public WelfareState Welfare { get; } = new WelfareState();
    }

    public sealed class WelfareState
    {
        /// <summary>Chấm đỏ theo phần (bit <c>WelfareMessages.Dot*</c> của gói WelfareDots).</summary>
        public int Dots;

        public bool Dot => Dots != 0;

        /// <summary>Chấm đỏ của tab Điểm danh (điểm danh, quà mốc tháng) và tab Online (quà thăng cấp, quà online).</summary>
        public bool CheckInDot => (Dots & (WelfareMessages.DotCheckIn | WelfareMessages.DotMonth)) != 0;

        public bool OnlineDot => (Dots & (WelfareMessages.DotOnline | WelfareMessages.DotLevel)) != 0;

        public int LuckyFlips;
        public int CheckinDay = 1;
        public bool CheckedIn;

        public sealed class Reward
        {
            public int ItemId, Icon = -1, Quantity = 1;
            public string Name = "";
            public bool Locked = true;
        }

        public sealed class Milestone
        {
            public long Id;
            public int Need, State;
            public List<Reward> Rewards = new List<Reward>();
        }

        public List<Milestone> LevelUpMilestones = new List<Milestone>(), OnlineMilestones = new List<Milestone>();
        /// <summary>Mốc tháng của Điểm danh (<see cref="Milestone.Need"/> = số ngày đã điểm danh); rỗng khi chưa có bảng của server.</summary>
        public List<Milestone> MonthMilestones = new List<Milestone>();
        public int OnlineMinutes;

        public sealed class GiftCode
        {
            public string Code = "", Note = "";
            public bool Used;
        }

        public List<GiftCode> GiftCodes = new List<GiftCode>();

        /// <summary>Ô nhập mã của tab Giftcode: lời kết quả, đang chờ, khoá nút.</summary>
        public readonly GiftCodeBox Gift = new GiftCodeBox();
        public List<Reward> CheckinRewards = new List<Reward>();
        /// <summary>Hiệu ứng xoay ô quà khi điểm danh được và ô quà vừa nhận (<c>sql.f</c>…<c>sql.k</c>; docs/app/hud-windows.md#điểm-danh-xoay-ô-quà).</summary>
        public readonly CheckinSpin Spin = new CheckinSpin();
        public int CheckinYear = 2026, CheckinMonth = 11, CheckinMask, CheckinDaysInMonth = 30;

        public List<Milestone> FirstChargeMilestones = new List<Milestone>();

        /// <summary>Online: đã có WelfareInfo của server (như cờ <c>sqy.f</c> của game gốc); Offline luôn false.</summary>
        public bool Loaded;

        /// <summary>Online: nút Điểm danh, Nhận quà đang chờ trả lời.</summary>
        public readonly WelfareBox Box = new WelfareBox();
    }
}
