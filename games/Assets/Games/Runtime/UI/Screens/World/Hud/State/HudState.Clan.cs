using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class Clan
        {
            public string name = "", leader = "";
            public int level, members, capacity = 20, flag;
            public bool open;
        }

        public sealed class ClanGoal
        {
            public string name = "";
            public int icon = 1, mine;
            public float progress;
            public bool done;
        }

        public sealed class ClanLog
        {
            public string time = "", text = "";
        }

        public sealed class ClanMember
        {
            public string name = "", role = "";
            public int level, merit;
            public bool online;
        }

        public string clanName = "";
        public int clanLevel, clanPrestige, clanFund, clanWeekMerit, clanUpkeep, clanFlag;
        public string clanNotice = "";
        public string clanLeader = "";
        public int clanCapacity = 30, clanPrestigeNext, clanFundMax, clanDonated, clanDonateMax = 50;
        public int clanRaidLeft, clanRaidMax, clanBossLeft, clanBossMax;

        public List<ClanGoal> clanGoals = new List<ClanGoal>();

        public List<ClanLog> clanLogs = new List<ClanLog>();

        public List<ClanMember> clanMembers = new List<ClanMember>();

        public List<Clan> clans = new List<Clan>();
    }
}
