using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public ClanState Clan { get; } = new ClanState();
    }

    public sealed class ClanState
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

        public string Name = "";
        public int Level, Prestige, Fund, WeekMerit, Upkeep, Flag;
        public string Notice = "";
        public string Leader = "";
        public int Capacity = 30, PrestigeNext, FundMax, Donated, DonateMax = 50;
        public int RaidLeft, RaidMax, BossLeft, BossMax;

        public List<ClanGoal> Goals = new List<ClanGoal>();

        public List<ClanLog> Logs = new List<ClanLog>();

        public List<ClanMember> Members = new List<ClanMember>();

        public List<Clan> Clans = new List<Clan>();
    }
}
