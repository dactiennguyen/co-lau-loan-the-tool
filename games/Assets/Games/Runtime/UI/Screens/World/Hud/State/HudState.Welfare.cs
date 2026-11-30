using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public int luckyFlips;
        public int checkinDay = 1;
        public bool checkedIn;

        public sealed class Reward
        {
            public int itemId, icon = -1, quantity = 1;
            public string name = "";
            public bool locked = true;
        }

        public sealed class Milestone
        {
            public long id;
            public int need, state;
            public List<Reward> rewards = new List<Reward>();
            public string note = "";
        }

        public List<Milestone> levelUpMilestones = new List<Milestone>(), onlineMilestones = new List<Milestone>();
        public int onlineMinutes;
        public List<Milestone> rechargeMilestones = new List<Milestone>(), spendMilestones = new List<Milestone>();
        public int rechargeTotal, spendTotal;

        public sealed class GroupPack
        {
            public string name = "";
            public int price;
            public bool unlocked;
            public List<Reward> rewards = new List<Reward>();
            public List<Milestone> milestones = new List<Milestone>();
        }

        public List<GroupPack> groupPacks = new List<GroupPack>();
        public int groupBuyers;
        public string groupBuyUntil = "";

        public sealed class GiftCode
        {
            public string code = "", note = "";
            public bool used;
        }

        public List<GiftCode> giftCodes = new List<GiftCode>();
        public List<Reward> checkinRewards = new List<Reward>();
        public int checkinRewardIndex = -1;
        public int checkinYear = 2026, checkinMonth = 11, checkinMask, checkinDaysInMonth = 30;

        public List<Milestone> firstChargeMilestones = new List<Milestone>();
    }
}
