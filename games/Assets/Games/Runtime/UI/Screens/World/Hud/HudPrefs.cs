using System;
using Games.Core.Battle.Rules;

namespace Games.UI.Screens
{
    public static class HudPrefs
    {
        static string Get(string key, string def) => UiPrefs.Get(key, def);

        static void Set(string key, string value) => UiPrefs.Set(key, value);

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
            get => UiPrefs.Orientation;
            set => UiPrefs.Orientation = value;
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

        // docs/app/sound-settings.md: mục ÂM THANH của Cài đặt (bản làm lại tự thiết kế), mặc định bật cả, âm lượng 80.
        public static bool SoundOn
        {
            get => Get("sound_on", "on") == "on";
            set => Set("sound_on", value ? "on" : "off");
        }

        public static bool MusicOn
        {
            get => Get("sound_music", "on") == "on";
            set => Set("sound_music", value ? "on" : "off");
        }

        public static bool EffectsOn
        {
            get => Get("sound_effects", "on") == "on";
            set => Set("sound_effects", value ? "on" : "off");
        }

        public static int Volume
        {
            get => Games.Core.Sound.SoundLevels.ClampVolume(int.TryParse(Get("sound_volume", ""), out int v) ? v : Games.Core.Sound.SoundLevels.VolumeDefault);
            set => Set("sound_volume", Games.Core.Sound.SoundLevels.ClampVolume(value).ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        // docs/app/auto-power-saver.md: mục TREO MÁY của Cài đặt (bản làm lại tự thiết kế).
        public static bool KeepScreenOnInAuto
        {
            get => Get("auto_keep_awake", Games.Core.AutoFarm.PowerSaverSpec.DefaultKeepScreenOn ? "on" : "off") == "on";
            set => Set("auto_keep_awake", value ? "on" : "off");
        }

        /// <summary>Chỉ số trong <see cref="Games.Core.AutoFarm.PowerSaverSpec.DelayChoices"/>.</summary>
        public static int PowerSaverDelay
        {
            get => int.TryParse(Get("power_saver_delay", ""), out int v) && v >= 0 && v < Games.Core.AutoFarm.PowerSaverSpec.DelayChoices.Count
                ? v : Games.Core.AutoFarm.PowerSaverSpec.DefaultDelayIndex;
            set => Set("power_saver_delay", value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Hệ số tiếng hiệu ứng lúc này (<see cref="Games.Core.Sound.SoundLevels.Effects"/>).</summary>
        public static float EffectsLevel => Games.Core.Sound.SoundLevels.Effects(SoundOn, EffectsOn, Volume);

        /// <summary>Âm lượng nhạc nền lúc này (<see cref="Games.Core.Sound.SoundLevels.Music"/>).</summary>
        public static float MusicLevel => Games.Core.Sound.SoundLevels.Music(SoundOn, MusicOn, Volume);

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Cài đặt Tự động theo mã bản đồ (<c>sqlr.a(map, chuỗi)</c> khi Bắt đầu, <c>sqlr.f(map)</c> khi mở cửa sổ).</summary>
        public static string AutoSettings(int map) => Get("auto_map_" + map, "");

        public static void SaveAutoSettings(int map, string value) => Set("auto_map_" + map, value ?? "");

        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động
        /// <summary>Các chưởng nhân vật <paramref name="character"/> (gói SelfId) tích ở bản đồ <paramref name="map"/>, lưu ngay mỗi lần tích; null: chưa tích
        /// lần nào. Riêng từng nhân vật vì mỗi hệ một bộ chưởng.</summary>
        public static System.Collections.Generic.List<int> AutoSkills(ulong character, int map)
        {
            string text = Get(AutoSkillsKey(character, map), "");
            if (text == "") return null;
            var ids = new System.Collections.Generic.List<int>();
            foreach (string part in text.Split(','))
                if (int.TryParse(part, out int id) && id >= 0) ids.Add(id);
            return ids;
        }

        public static void SaveAutoSkills(ulong character, int map, System.Collections.Generic.List<int> ids) =>
            Set(AutoSkillsKey(character, map), ids.Count > 0 ? string.Join(",", ids) : "-1");

        static string AutoSkillsKey(ulong character, int map) => "auto_skills_" + character + "_" + map;

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác
        /// <summary>Thứ tự quân và hai ô của nó, chung mọi bản đồ (<c>auto_piece_priority</c>, <c>sqs.d()</c> 0x1a19d44, ghi mỗi
        /// lần đổi <c>sqs.a(sqs)</c> 0x1a1fbac).</summary>
        public static string AutoPiecePriority
        {
            get => Get("auto_piece_priority", "");
            set => Set("auto_piece_priority", value ?? "");
        }

        /// <summary>"Tự nhặt rương rơi trong tầm" (<c>sqlr.n()</c> 0x12aa8f8 / <c>m(Z)</c> 0x12ab40c, tệp <c>auto_pick</c>): "on" là bật,
        /// chưa có tệp là tắt.</summary>
        public static bool AutoPick
        {
            // Mặc định bật (chủ game chọn): nhặt sau mọi trận, chỉnh ở Cài đặt › NHẶT ĐỒ.
            get => Get("auto_pick", "on") == "on";
            set => Set("auto_pick", value ? "on" : "off");
        }

        // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
        /// <summary>Các loại đồ "Tự nhặt" nhặt (bit theo <c>AutoPickKind</c>: Đồ, Đá, Xu, Xu khóa, Nguyên liệu; tệp <c>auto_pick_kinds_2</c>), mặc định
        /// mọi loại. Chưa có tệp đó thì đọc <c>auto_pick_kinds</c> của bản cũ, hồi Nguyên liệu còn chung ô Đồ.</summary>
        public static int AutoPickKinds
        {
            get
            {
                if (int.TryParse(Get("auto_pick_kinds_2", ""), out int v)) return v;
                return int.TryParse(Get("auto_pick_kinds", ""), out int old)
                    ? Games.Core.AutoFarm.AutoPickKinds.FromItemWithMaterial(old)
                    : Games.Core.AutoFarm.AutoFarmSpec.Window.PickKindsDefault;
            }
            set => Set("auto_pick_kinds_2", value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Phẩm chất trang bị "Tự nhặt" nhặt (bit theo <c>AutoPickGear.Bit</c>, tệp <c>auto_pick_qualities</c>), mặc định cả bốn.</summary>
        public static int AutoPickQualities
        {
            get => int.TryParse(Get("auto_pick_qualities", ""), out int v) ? v : Games.Core.AutoFarm.AutoFarmSpec.Window.PickQualitiesDefault;
            set => Set("auto_pick_qualities", value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>Đồ nam, đồ nữ "Tự nhặt" nhặt (bit theo <c>AutoPickGear.GenderBit</c>, tệp <c>auto_pick_genders</c>), mặc định cả hai.</summary>
        public static int AutoPickGenders
        {
            get => int.TryParse(Get("auto_pick_genders", ""), out int v) ? v : Games.Core.AutoFarm.AutoFarmSpec.Window.PickGendersDefault;
            set => Set("auto_pick_genders", value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>"Tự sửa đồ hỏng sau trận" (<c>sqlr.o()</c> 0x12ab9b4 / <c>n(Z)</c> 0x12ac4c8, tệp <c>auto_repair</c>), mặc định tắt.</summary>
        public static bool AutoRepair
        {
            get => Get("auto_repair", "off") == "on";
            set => Set("auto_repair", value ? "on" : "off");
        }

        /// <summary>Mặt nạ 7 ô sửa (<c>sqlr.p()</c> 0x12aca70 / <c>e(I)</c> 0x12ad258, tệp <c>auto_repair_slots</c>, số thập phân), mặc định 127.</summary>
        public static int AutoRepairSlots
        {
            get => int.TryParse(Get("auto_repair_slots", ""), out int v) ? v : Games.Core.AutoFarm.AutoFarmSpec.Window.RepairMaskDefault;
            set => Set("auto_repair_slots", value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        // docs/app/auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục
        /// <summary>"Tự đổi nhẫn Luyện Ngục khi hỏng" của cửa sổ Tự động (phần thêm của bản làm lại, tệp <c>auto_ring</c>), mặc định tắt.</summary>
        public static bool AutoRing
        {
            get => Get("auto_ring", "off") == "on";
            set => Set("auto_ring", value ? "on" : "off");
        }

        /// <summary>"Dùng cả nhẫn chưa khóa" của ô trên (tệp <c>auto_ring_unlocked</c>), mặc định tắt: đeo vào là khoá, không bán được nữa.</summary>
        public static bool AutoRingUnlocked
        {
            get => Get("auto_ring_unlocked", "off") == "on";
            set => Set("auto_ring_unlocked", value ? "on" : "off");
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>"Dùng bình mana khi mana dưới" của cửa sổ Tự động (phần thêm của bản làm lại, tệp <c>auto_mp_potion</c>), mặc định tắt.
        /// Tự đánh đọc qua <c>AutoPlayConfig.MpPotion</c> (BattleController, HudState).</summary>
        public static bool AutoMpPotion
        {
            get => Get("auto_mp_potion", "off") == "on";
            set => Set("auto_mp_potion", value ? "on" : "off");
        }

        /// <summary>Ngưỡng % mana của ô trên (tệp <c>auto_mp_pct</c>), mặc định 30.</summary>
        public static int AutoMpPct
        {
            get => int.TryParse(Get("auto_mp_pct", ""), out int v) ? v : Games.Core.AutoFarm.AutoFarmSpec.Window.PotionEmpty;
            set => Set("auto_mp_pct", value.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        // docs/app/auto-fight-levels.md#luật-của-người-chơi
        /// <summary>Số bình máu, số bình mana tối thiểu, tối đa mỗi trận (tệp <c>auto_hp_min</c>, <c>auto_hp_max</c>, <c>auto_mp_min</c>,
        /// <c>auto_mp_max</c>), mặc định 1 và 3 (máu), 1 và 10 (mana).</summary>
        public static (int min, int max) AutoHpCount { get => PotionCount("auto_hp", AutoPlaySpec.PotionCount.DefaultMax); set => SetPotionCount("auto_hp", value); }
        public static (int min, int max) AutoMpCount { get => PotionCount("auto_mp", AutoPlaySpec.PotionCount.DefaultManaMax); set => SetPotionCount("auto_mp", value); }

        static (int min, int max) PotionCount(string key, int emptyMax) =>
            Games.Core.AutoFarm.AutoPieces.PotionCount(Get(key + "_min", ""), Get(key + "_max", ""), emptyMax);

        static void SetPotionCount(string key, (int min, int max) count)
        {
            Set(key + "_min", count.min.ToString(System.Globalization.CultureInfo.InvariantCulture));
            Set(key + "_max", count.max.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh
        /// <summary>"Farm nhanh" của mục Luyện Ngục (tệp <c>auto_fast_farm</c>), mặc định tắt.</summary>
        public static bool AutoFastFarm
        {
            get => Get("auto_fast_farm", "off") == "on";
            set => Set("auto_fast_farm", value ? "on" : "off");
        }

        /// <summary>Đã đưa số bình mana tối đa của bản game cũ lên mặc định mới (tệp <c>auto_mp_raised</c>): chỉ làm một lần, sau đó người chơi sửa thấp xuống thì giữ.</summary>
        static bool ManaRaised { get => Get("auto_mp_raised", "off") == "on"; set => Set("auto_mp_raised", value ? "on" : "off"); }

        /// <summary>Vừa chọn Farm nhanh: số bình máu, bình mana tối đa lên ít nhất <see cref="AutoPlaySpec.PotionCount.FastMax"/>.</summary>
        public static void RaiseFastCounts()
        {
            (AutoHpCount, AutoMpCount) = (Raised(AutoHpCount), Raised(AutoMpCount));
            ManaRaised = true;
            static (int, int) Raised((int min, int max) count) => (count.min, Math.Max(count.max, AutoPlaySpec.PotionCount.FastMax));
        }

        /// <summary>Bản game cũ mặc định tối đa 3 bình mana và lưu lại số đó: chưởng 50 nội lực chỉ tung được một lần rồi thôi uống. Đưa lên mặc định mới
        /// một lần. Số khác 3 là người chơi tự đặt, giữ nguyên.</summary>
        public static void RaiseOldManaCount()
        {
            if (ManaRaised) return;
            (int min, int max) mana = AutoMpCount;
            if (mana.max == AutoPlaySpec.PotionCount.OldManaMax) AutoMpCount = (mana.min, AutoPlaySpec.PotionCount.DefaultManaMax);
            ManaRaised = true;
        }

        /// <summary>Đưa số bình mỗi trận, ô bình mana và ngưỡng % mana đã lưu vào cài đặt tự đánh (ô bình máu và ngưỡng % máu lưu theo bản
        /// đồ, <c>AutoSettings</c>).</summary>
        public static void ApplyPotions(Games.Core.Battle.Rules.AutoPlayConfig play)
        {
            (play.PotionMin, play.PotionMax) = AutoHpCount;
            play.MpPotion = AutoMpPotion;
            play.MpPotionPct = AutoMpPct;
            (play.MpPotionMin, play.MpPotionMax) = AutoMpCount;
            play.FastFarm = AutoFastFarm;
        }

        public static event Action Changed;
        internal static void Notify() => Changed?.Invoke();
    }
}
