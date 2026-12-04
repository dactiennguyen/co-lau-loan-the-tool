using System.Collections.Generic;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Skills;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public sealed class AutoMob
        {
            public string Name = "";
            /// <summary>Mã loại quái gửi trong gói bắt đầu (Online: mã của server).</summary>
            public int Id;
            public int Level;
            public bool Selected;
            /// <summary>Hệ (0…5, −1 chưa biết) và tấm hình gốc của loại quái (<c>mapSprite</c> hay <c>sprite</c>), cho icon hệ và hình
            /// quái trên dòng của cửa sổ Tự động.</summary>
            public int Element = -1, Sprite;
        }

        /// <summary>Cài đặt tự chơi trong trận mà các ô của cửa sổ Tự động đọc, ghi (<see cref="AutoFarmController.Play"/> của phiên;
        /// HUD dựng riêng thì một bộ riêng).</summary>
        public AutoPlayConfig AutoConfig { get; set; } = new AutoPlayConfig();

        public List<AutoMob> AutoMobs = new List<AutoMob>();
        public List<OwnedSkill> AutoSkills => SkillRules.AutoList(Skills);
        public int AutoSkill { get => AutoConfig.Skill; set => AutoConfig.Skill = value; }
        public bool AutoPotion { get => AutoConfig.Potion; set => AutoConfig.Potion = value; }
        public int AutoPotionPct { get => AutoConfig.PotionPct; set => AutoConfig.PotionPct = value; }
        public int AutoLevel { get => AutoPlaySpec.Levels.Clamp(AutoConfig.Level); set => AutoConfig.Level = AutoPlaySpec.Levels.Clamp(value); }
        public int[] AutoPieceOrder => AutoConfig.PieceOrder;
        /// <summary>Hai ô của thứ tự quân (<c>sqs.k</c>, <c>sqs.l</c>); nạp, lưu cùng thứ tự bằng <see cref="LoadAutoPieces"/>,
        /// <see cref="SaveAutoPieces"/>.</summary>
        public bool AutoRows45 = true, AutoHeartWhenLow = true;

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động
        /// <summary>Ô "Ăn hàng 4, 5 trước khi dùng kỹ năng" của 1.2.0 (<c>sqt.m</c>, mặc định tắt, lưu <c>;s=</c> trong
        /// <c>auto_piece_priority</c>). Chỉ lưu: thuật toán tự đánh của bản làm lại chưa đọc ô này.</summary>
        public bool AutoRows45BeforeSkill;

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U8, U11): đọc, ghi thẳng prefs mỗi lần tích.
        public bool AutoPickChest { get => HudPrefs.AutoPick; set => HudPrefs.AutoPick = value; }
        public bool AutoRepair { get => HudPrefs.AutoRepair; set => HudPrefs.AutoRepair = value; }
        /// <summary>Loại đồ "Tự nhặt" nhặt (bit theo <see cref="AutoPickKind"/>), lưu prefs mỗi lần tích.</summary>
        public int AutoPickKinds { get => HudPrefs.AutoPickKinds; set => HudPrefs.AutoPickKinds = value; }
        /// <summary>Ô "Thua … trận thì dừng" của cửa sổ: nạp từ cài đặt đã lưu của bản đồ khi mở, lưu cùng cài đặt khi Bắt đầu.</summary>
        public int AutoLossLimit = AutoFarmSpec.Loop.LossLimitDefault;

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Ô "Dùng bình mana khi mana dưới" và ngưỡng %: lưu prefs (<c>auto_mp_potion</c>, <c>auto_mp_pct</c>) và đưa ngay vào
        /// <see cref="AutoConfig"/> cho tự đánh trong trận.</summary>
        public bool AutoMpPotion
        {
            get => HudPrefs.AutoMpPotion;
            set { HudPrefs.AutoMpPotion = value; AutoConfig.MpPotion = value; }
        }
        public int AutoMpPotionPct
        {
            get => HudPrefs.AutoMpPct;
            set { HudPrefs.AutoMpPct = value; AutoConfig.MpPotionPct = value; }
        }
        public int AutoRepairMask { get => HudPrefs.AutoRepairSlots; set => HudPrefs.AutoRepairSlots = value; }

        /// <summary><c>sqs.e()</c> 0x1a1f368: nạp thứ tự quân và hai ô từ <c>auto_piece_priority</c> (chung mọi bản đồ).</summary>
        public void LoadAutoPieces() => AutoPieces.Read(HudPrefs.AutoPiecePriority, AutoPieceOrder, out AutoRows45, out AutoHeartWhenLow,
            out AutoRows45BeforeSkill);

        /// <summary><c>sqs.a(sqs)</c> 0x1a1fbac: lưu ngay mỗi lần đổi thứ tự hay một trong hai ô.</summary>
        public void SaveAutoPieces() => HudPrefs.AutoPiecePriority = AutoPieces.Write(AutoPieceOrder, AutoRows45, AutoHeartWhenLow,
            AutoRows45BeforeSkill);
    }
}
