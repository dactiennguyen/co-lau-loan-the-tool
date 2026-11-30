using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class RankTab
        {
            public int id;
            public string name = "", column = "";
        }

        public sealed class RankRow
        {
            public int rank, id, value;
            public string name = "";
            public long reachedAt;
        }

        public sealed class RankList
        {
            public List<RankRow> rows = new List<RankRow>();
            public int myRank = -1, myValue;
            public long myReachedAt;
        }

        public List<RankTab> rankTabs = new List<RankTab>
        {
            new RankTab { id = 0, name = "Cao thủ", column = "Cấp độ" },
            new RankTab { id = 1, name = "Sứ quân", column = "Cấp" },
            new RankTab { id = 2, name = "12 châu", column = "Cấp" },
            new RankTab { id = 3, name = "Cường hoá", column = "Tổng cấp" },
            new RankTab { id = 4, name = "Hỏa", column = "Cấp độ" },
            new RankTab { id = 5, name = "Lôi", column = "Cấp độ" },
            new RankTab { id = 6, name = "Thủy", column = "Cấp độ" },
        };

        public List<RankList> rankLists = new List<RankList>();
        public int rankTab;

        public static readonly string[] ChatChannels = { "Chung", "Lân cận", "Thế giới", "Sứ quân", "Riêng", "Hệ thống" };
        public const int ChatAll = 0, ChatNear = 1, ChatWorld = 2, ChatClan = 3, ChatPrivate = 4, ChatSystem = 5;

        public sealed class ChatLine
        {
            public int channel;
            public string name = "", text = "";
        }

        public List<ChatLine> chatLines = new List<ChatLine>();
        public int worldChatPrice = 1;
        public bool hideWorldChat;

        public sealed class SocialLink
        {
            public int type;
            public string name = "", url = "";
        }

        public List<SocialLink> socialLinks = new List<SocialLink>
        {
            new SocialLink { type = 1, url = "https://www.facebook.com/colauloanthe" },
            new SocialLink { type = 2, url = "https://www.facebook.com/groups/colauloanthe" },
            new SocialLink { type = 3, url = "https://colauloanthe.vn/zalo/go" },
        };

        public sealed class MarketCategory
        {
            public int id, count;
            public string name = "";
        }

        public sealed class MarketItem
        {
            public int itemId, icon = -1, price, quantity = 1, quality;
            public string name = "", seller = "", uuid = "";
            public string timeLeft = "";
        }

        public List<MarketCategory> marketCategories = new List<MarketCategory>();
        public int marketCategory, marketPage = 1, marketPages = 1;
        public List<MarketItem> marketItems = new List<MarketItem>();
        public List<MarketItem> marketSelling = new List<MarketItem>();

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
