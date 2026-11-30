using System;
using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public long hp = 100, maxHp = 100;
        public float expPercent;
        public long stamina = 10000, maxStamina = 10000;
        public long id;
        public int zone;
        public int zoneCount = 10, zoneCapacity = 20;
        public int[] zonePopulation = new int[0];
        public bool mailDot, welfareDot;
        public bool brokenEquip;
        public string questTitle = "", questGoal = "";
        public string sideQuestTitle = "", sideQuestGoal = "";
        public long xu, xuLock, luong;
        public int potential, skillPoints;
        public int[] attributes = { 0, 0, 0, 0 };
        public List<KeyValuePair<string, string>> stats = new List<KeyValuePair<string, string>>();
        public int bagOpen = 40;
        public int ping = -1;

        public sealed class Mail
        {
            public string title = "", sender = "Hệ Thống", time = "";
            public bool read, claimed, gift;
        }

        public List<Mail> mails = new List<Mail>();

        public sealed class BossRow
        {
            public string name = "";
            public int level;
            public long damage;
        }

        public string bossStatus = "", bossSession = "", bossKiller = "", bossMine = "", bossMineValue = "";
        public string[] bossTierInfo = { "", "", "", "" };
        public List<BossRow>[] bossTiers = { new List<BossRow>(), new List<BossRow>(), new List<BossRow>(), new List<BossRow>() };
        public int bossTier;

        public int luckyFlips;
        public int checkinDay = 1;
        public bool checkedIn;
    }

    public static class HudPrefs
    {
        static string Get(string key, string def)
        {
            try { return PlayerPrefs.GetString("cllt." + key, def); } catch { return def; }
        }

        static void Set(string key, string value)
        {
            try { PlayerPrefs.SetString("cllt." + key, value); PlayerPrefs.Save(); } catch { }
        }

        public static bool Dpad
        {
            get => Get("move_mode", "joystick") == "dpad";
            set => Set("move_mode", value ? "dpad" : "joystick");
        }

        public static bool QuickGridOpen
        {
            get => Get("hud_quick_grid", "open") == "open";
            set => Set("hud_quick_grid", value ? "open" : "closed");
        }

        public static bool QuestPanelOpen
        {
            get => Get("hud_quest_panel", "open") == "open";
            set => Set("hud_quest_panel", value ? "open" : "closed");
        }

        public static int Orientation
        {
            get => int.TryParse(Get("orientation", "0"), out int v) ? v : 0;
            set => Set("orientation", value.ToString());
        }

        public static int TimeOfDay
        {
            get => int.TryParse(Get("time_of_day", "0"), out int v) ? v : 0;
            set => Set("time_of_day", value.ToString());
        }

        public static bool OtherWeaponFx
        {
            get => Get("weapon_fx_others", "1") == "1";
            set => Set("weapon_fx_others", value ? "1" : "0");
        }

        public static int BoardScale
        {
            get => int.TryParse(Get("board_scale", "100"), out int v) ? v : 100;
            set => Set("board_scale", value.ToString());
        }

        public static int CharacterScale
        {
            get => int.TryParse(Get("character_scale", "100"), out int v) ? v : 100;
            set => Set("character_scale", value.ToString());
        }

        public static event Action Changed;
        internal static void Notify() => Changed?.Invoke();
    }
}
