using System;
using UnityEngine;

namespace Games.UI.Screens
{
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

        public static int NoticeScale
        {
            get => int.TryParse(Get("notice_scale", "100"), out int v) ? v : 100;
            set => Set("notice_scale", value.ToString());
        }

        public static bool CritVibrate
        {
            get => Get("crit_vibrate", "off") == "on";
            set => Set("crit_vibrate", value ? "on" : "off");
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Cài đặt Tự động theo mã bản đồ (<c>sqlr.a(map, chuỗi)</c> khi Bắt đầu, <c>sqlr.f(map)</c> khi mở cửa sổ).</summary>
        public static string AutoSettings(int map) => Get("auto_map_" + map, "");

        public static void SaveAutoSettings(int map, string value) => Set("auto_map_" + map, value ?? "");

        public static event Action Changed;
        internal static void Notify() => Changed?.Invoke();
    }
}
