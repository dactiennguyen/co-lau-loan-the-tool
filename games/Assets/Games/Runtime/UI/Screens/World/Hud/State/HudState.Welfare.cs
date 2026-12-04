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
        public bool Dot;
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
            public string Note = "";
        }

        public List<Milestone> LevelUpMilestones = new List<Milestone>(), OnlineMilestones = new List<Milestone>();
        public int OnlineMinutes;
        public List<Milestone> RechargeMilestones = new List<Milestone>(), SpendMilestones = new List<Milestone>();
        public int RechargeTotal, SpendTotal;

        public sealed class GroupPack
        {
            public string Name = "";
            public int Price;
            public bool Unlocked;
            public List<Reward> Rewards = new List<Reward>();
            public List<Milestone> Milestones = new List<Milestone>();
        }

        public List<GroupPack> GroupPacks = new List<GroupPack>();
        public int GroupBuyers;
        public string GroupBuyUntil = "";

        public sealed class GiftCode
        {
            public string Code = "", Note = "";
            public bool Used;
        }

        public List<GiftCode> GiftCodes = new List<GiftCode>();

        /// <summary>Ô nhập mã của tab Giftcode: lời kết quả, đang chờ, khoá nút.</summary>
        public readonly GiftCodeBox Gift = new GiftCodeBox();
        public List<Reward> CheckinRewards = new List<Reward>();
        public int CheckinRewardIndex = -1;
        public int CheckinYear = 2026, CheckinMonth = 11, CheckinMask, CheckinDaysInMonth = 30;

        public List<Milestone> FirstChargeMilestones = new List<Milestone>();

        /// <summary>Online: đã có WelfareInfo của server (như cờ <c>sqy.f</c> của game gốc); Offline luôn false.</summary>
        public bool Loaded;

        /// <summary>Online: nút Điểm danh, Nhận quà đang chờ trả lời.</summary>
        public readonly WelfareBox Box = new WelfareBox();
    }
}
