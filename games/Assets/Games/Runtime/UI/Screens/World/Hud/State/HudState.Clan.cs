using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class Clan
        {
            public string Name = "", Leader = "";
            public int Level, Members, Capacity = 20, Flag;
            public bool Open;
        }

        public sealed class ClanGoal
        {
            public string Name = "";
            public int Icon = 1, Mine;
            public float Progress;
            public bool Done;
        }

        public sealed class ClanLog
        {
            public string Time = "", Text = "";
        }

        public sealed class ClanMember
        {
            public string Name = "", Role = "";
            public int Level, Merit;
            public bool Online;
        }

        public string ClanName = "";
        public int ClanLevel, ClanPrestige, ClanFund, ClanWeekMerit, ClanUpkeep, ClanFlag;
        public string ClanNotice = "";
        public string ClanLeader = "";
        public int ClanCapacity = 30, ClanPrestigeNext, ClanFundMax, ClanDonated, ClanDonateMax = 50;
        public int ClanRaidLeft, ClanRaidMax, ClanBossLeft, ClanBossMax;

        public List<ClanGoal> ClanGoals = new List<ClanGoal>();

        public List<ClanLog> ClanLogs = new List<ClanLog>();

        public List<ClanMember> ClanMembers = new List<ClanMember>();

        public List<Clan> Clans = new List<Clan>();
    }
}
