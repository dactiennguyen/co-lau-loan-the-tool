using System;
using System.Collections.Generic;
using UnityEngine;

namespace Games.UI.Screens
{
    /// <summary>
    /// Số liệu HUD chưa có trong <see cref="Games.Core.Auth.CharacterRecord"/>: HP, EXP, khu, nhiệm vụ, chấm đỏ, tiền, chỉ số.
    /// Trong game các số này đến từ server (s2c/9 và s2c/10 cho HP/EXP, s2c/39 nhiệm vụ, s2c/1172 khu, s2c/1215 thư); remake
    /// chưa có gói nên giữ giá trị tạm ở đây (đánh dấu "tạm") để HUD có gì để vẽ. Đổi số rồi gọi <see cref="WorldHud.Refresh"/>.
    /// </summary>
    public sealed partial class HudState
    {
        /// <summary>HP hiện tại và tối đa (s2c/9, cập nhật s2c/10 kiểu 2). Tạm: 100/100.</summary>
        public long hp = 100, maxHp = 100;
        /// <summary>Phần trăm EXP trong cấp, 0–100 (HUD = (EXP − mốc cấp) / khoảng cấp). Tạm: 0.</summary>
        public float expPercent;
        /// <summary>Thể lực (thanh vàng trong Bản thân, "9842/10000"). Tạm.</summary>
        public long stamina = 10000, maxStamina = 10000;
        public long id;
        /// <summary>Khu đang đứng (s2c/1172). Tạm: 0.</summary>
        public int zone;
        public int zoneCount = 10, zoneCapacity = 20;
        /// <summary>Số người mỗi khu (Dân số n/20); thiếu thì 0.</summary>
        public int[] zonePopulation = new int[0];
        /// <summary>Có thư chưa đọc / Phúc lợi chưa nhận: chấm đỏ trên icon (04-push.md).</summary>
        public bool mailDot, welfareDot;
        /// <summary>Có đồ hết độ bền: hiện hud_broken_equip.</summary>
        public bool brokenEquip;
        /// <summary>Nhiệm vụ chính đang theo dõi (s2c/39). Rỗng: "Chưa có nhiệm vụ".</summary>
        public string questTitle = "", questGoal = "";
        public string sideQuestTitle = "", sideQuestGoal = "";
        public long xu, xuLock, luong;
        public int potential, skillPoints;
        /// <summary>Điểm tiềm năng đã cộng: Cường Lực, Nội Lực, Thân Pháp, Thể Lực.</summary>
        public int[] attributes = { 0, 0, 0, 0 };
        /// <summary>Chỉ số (cặp tên, giá trị) cột trái rồi cột phải, như tab Chỉ số.</summary>
        public List<KeyValuePair<string, string>> stats = new List<KeyValuePair<string, string>>();
        /// <summary>Số ô túi đã mở (còn lại vẽ ổ khoá). Túi có 50 ô (10 × 5).</summary>
        public int bagOpen = 40;
        /// <summary>Ping (ms) hiện ở dòng FPS; chưa nối server thì -1 (hiện "--").</summary>
        public int ping = -1;

        /// <summary>Một thư trong Hòm thư (s2c/1215).</summary>
        public sealed class Mail
        {
            public string title = "", sender = "Hệ Thống", time = "";
            public bool read, claimed, gift;
        }

        public List<Mail> mails = new List<Mail>();

        /// <summary>Một dòng bảng Kết quả Bạch Hổ (c2s/1275): tên, cấp, sát thương.</summary>
        public sealed class BossRow
        {
            public string name = "";
            public int level;
            public long damage;
        }

        /// <summary>Kết quả Bạch Hổ: dòng trạng thái, phiên, người kết liễu, bảng theo bậc (4 bậc), dòng của mình.</summary>
        public string bossStatus = "", bossSession = "", bossKiller = "", bossMine = "", bossMineValue = "";
        public string[] bossTierInfo = { "", "", "", "" };
        public List<BossRow>[] bossTiers = { new List<BossRow>(), new List<BossRow>(), new List<BossRow>(), new List<BossRow>() };
        public int bossTier;

        /// <summary>Số lượt Lật hình may mắn còn lại.</summary>
        public int luckyFlips;
        /// <summary>Ngày điểm danh trong tháng (Phúc lợi → Điểm danh), đã điểm danh hôm nay chưa.</summary>
        public int checkinDay = 1;
        public bool checkedIn;
    }

    /// <summary>
    /// Cài đặt của người chơi, khoá như game (com.mh.sqlr): <c>move_mode</c> (joystick/dpad), <c>hud_quick_grid</c>
    /// (open/closed), <c>hud_quest_panel</c>, <c>time_of_day</c>… Lưu ở PlayerPrefs.
    /// </summary>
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

        /// <summary>Di chuyển bằng 4 nút thay vì joystick (move_mode = dpad). Mặc định joystick.</summary>
        public static bool Dpad
        {
            get => Get("move_mode", "joystick") == "dpad";
            set => Set("move_mode", value ? "dpad" : "joystick");
        }

        /// <summary>Hàng sự kiện góc phải đang mở (hud_quick_grid = open). Mặc định mở.</summary>
        public static bool QuickGridOpen
        {
            get => Get("hud_quick_grid", "open") == "open";
            set => Set("hud_quick_grid", value ? "open" : "closed");
        }

        /// <summary>Bảng nhiệm vụ đang mở (hud_quest_panel). Mặc định mở.</summary>
        public static bool QuestPanelOpen
        {
            get => Get("hud_quest_panel", "open") == "open";
            set => Set("hud_quest_panel", value ? "open" : "closed");
        }

        /// <summary>Hướng màn: 0 Ngang, 1 Dọc (chỉ lưu, remake chưa xoay màn).</summary>
        public static int Orientation
        {
            get => int.TryParse(Get("orientation", "0"), out int v) ? v : 0;
            set => Set("orientation", value.ToString());
        }

        /// <summary>time_of_day: 0 Tự động, 1 Sáng, 2 Hoàng hôn, 3 Đêm (chỉ lưu).</summary>
        public static int TimeOfDay
        {
            get => int.TryParse(Get("time_of_day", "0"), out int v) ? v : 0;
            set => Set("time_of_day", value.ToString());
        }

        /// <summary>"Hiệu ứng vũ khí người khác" (chỉ lưu). Mặc định bật.</summary>
        public static bool OtherWeaponFx
        {
            get => Get("weapon_fx_others", "1") == "1";
            set => Set("weapon_fx_others", value ? "1" : "0");
        }

        /// <summary>Cỡ bàn ghép trong trận, 50–120 %. Mặc định 100.</summary>
        public static int BoardScale
        {
            get => int.TryParse(Get("board_scale", "100"), out int v) ? v : 100;
            set => Set("board_scale", value.ToString());
        }

        /// <summary>Cỡ nhân vật trong trận, %. Mặc định 100.</summary>
        public static int CharacterScale
        {
            get => int.TryParse(Get("character_scale", "100"), out int v) ? v : 100;
            set => Set("character_scale", value.ToString());
        }

        public static event Action Changed;
        internal static void Notify() => Changed?.Invoke();
    }
}
