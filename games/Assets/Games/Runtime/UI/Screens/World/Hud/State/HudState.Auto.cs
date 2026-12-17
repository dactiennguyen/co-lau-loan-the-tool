using System;
using System.Collections.Generic;
using Games.Core.Ai;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Skills;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public AutoState Auto { get; }
    }

    public sealed class AutoState
    {
        readonly HudState _owner;

        public AutoState(HudState owner)
        {
            _owner = owner;
        }

        /// <summary>Chạm dòng quái <paramref name="mob"/>: chọn loại đó và bỏ các loại khác (chỉ đánh một loại, chủ game 09/12; game gốc
        /// cho tích nhiều loại); chạm lại loại đang chọn thì bỏ chọn.</summary>
        public void PickMob(AutoMob mob)
        {
            bool on = !mob.Selected;
            foreach (AutoMob m in Mobs) m.Selected = on && m == mob;
        }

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
        public AutoPlayConfig Config { get; set; } = new AutoPlayConfig();

        public List<AutoMob> Mobs = new List<AutoMob>();
        public List<OwnedSkill> Skills => SkillRules.AutoList(_owner.Skills);
        /// <summary>Mã các chưởng tích ở mục "Chưởng tự đánh dùng" (<see cref="AutoPlayConfig.Skills"/>), theo thứ tự đã học.</summary>
        public List<int> PickedSkills => Config.Skills;

        /// <summary>Vừa tích hay bỏ một chưởng: màn bản đồ lưu ngay cho nhân vật này.</summary>
        public Action SkillsPicked;

        /// <summary>Có tích chưởng mà không chưởng nào Farm nhanh bơm để tung được (chỉ chưởng hồi máu, tăng chỉ số).</summary>
        public bool NoPumpPicked => Config.Skills.Count > 0 && !Config.Skills.Exists(id =>
            ManaPlan.Pumps(AutoActions.Effect(SkillTreeData.Tree, id, SkillRules.Level(Skills, id))));

        /// <summary>Chạm icon hay ô tích của chưởng <paramref name="id"/>: tích thêm (tích nhiều được, chủ game 11/12), chạm lại thì bỏ.
        /// Danh sách giữ thứ tự của các chưởng đã học.</summary>
        public void PickSkill(int id)
        {
            List<OwnedSkill> learned = Skills;
            if (!Config.Skills.Remove(id))
            {
                Config.Skills.Add(id);
                Config.Skills.Sort((a, b) => Rank(a).CompareTo(Rank(b)));
            }
            SkillsPicked?.Invoke();
            int Rank(int skill)
            {
                int i = learned.FindIndex(o => o.Id == skill);
                return i < 0 ? int.MaxValue : i;
            }
        }
        public bool Potion { get => Config.Potion; set => Config.Potion = value; }
        public int PotionPct { get => Config.PotionPct; set => Config.PotionPct = value; }
        public int[] PieceOrder => Config.PieceOrder;
        /// <summary>Hai ô của thứ tự quân (<c>sqs.k</c>, <c>sqs.l</c>); nạp, lưu cùng thứ tự bằng <see cref="LoadPieces"/>,
        /// <see cref="SavePieces"/>.</summary>
        public bool Rows45 = true, HeartWhenLow = true;

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động
        /// <summary>Ô "Ăn hàng 4, 5 trước khi dùng kỹ năng" của 1.2.0 (<c>sqt.m</c>, mặc định tắt, lưu <c>;s=</c> trong
        /// <c>auto_piece_priority</c>). Chỉ lưu: thuật toán tự đánh của bản làm lại chưa đọc ô này.</summary>
        public bool Rows45BeforeSkill;

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U8, U11): đọc, ghi thẳng prefs mỗi lần tích.
        public bool PickChest { get => HudPrefs.AutoPick; set => HudPrefs.AutoPick = value; }
        public bool Repair { get => HudPrefs.AutoRepair; set => HudPrefs.AutoRepair = value; }
        /// <summary>Ô "Tự đổi nhẫn Luyện Ngục khi hỏng" và ô con "Dùng cả nhẫn chưa khóa" (<see cref="AutoRing"/>), lưu prefs mỗi lần tích.</summary>
        public bool SwapRing { get => HudPrefs.AutoRing; set => HudPrefs.AutoRing = value; }
        public bool SwapUnlockedRing { get => HudPrefs.AutoRingUnlocked; set => HudPrefs.AutoRingUnlocked = value; }
        /// <summary>Loại đồ "Tự nhặt" nhặt (bit theo <see cref="AutoPickKind"/>), lưu prefs mỗi lần tích.</summary>
        public int PickKinds { get => HudPrefs.AutoPickKinds; set => HudPrefs.AutoPickKinds = value; }
        /// <summary>Lọc trang bị trong ô Đồ (<see cref="AutoPickGear"/>): phẩm chất và đồ nam, đồ nữ đang tích; lưu prefs mỗi lần tích.</summary>
        public int PickQualities { get => HudPrefs.AutoPickQualities; set => HudPrefs.AutoPickQualities = value; }
        public int PickGenders { get => HudPrefs.AutoPickGenders; set => HudPrefs.AutoPickGenders = value; }
        /// <summary>Ô "Thua … trận thì dừng" của cửa sổ: nạp từ cài đặt đã lưu của bản đồ khi mở, lưu cùng cài đặt khi Bắt đầu.</summary>
        public int LossLimit = AutoFarmSpec.Loop.LossLimitDefault;

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Ô "Dùng bình mana khi mana dưới" và ngưỡng %: lưu prefs (<c>auto_mp_potion</c>, <c>auto_mp_pct</c>) và đưa ngay vào
        /// <see cref="Config"/> cho tự đánh trong trận.</summary>
        public bool MpPotion
        {
            get => HudPrefs.AutoMpPotion;
            set { HudPrefs.AutoMpPotion = value; Config.MpPotion = value; }
        }
        public int MpPotionPct
        {
            get => HudPrefs.AutoMpPct;
            set { HudPrefs.AutoMpPct = value; Config.MpPotionPct = value; }
        }
        /// <summary>Số bình máu tối thiểu, tối đa mỗi trận (prefs <c>auto_hp_min</c>, <c>auto_hp_max</c>), đưa ngay vào <see cref="Config"/>.</summary>
        public (int min, int max) PotionCount
        {
            get => HudPrefs.AutoHpCount;
            set { HudPrefs.AutoHpCount = value; (Config.PotionMin, Config.PotionMax) = value; }
        }
        /// <summary>Số bình mana tối thiểu, tối đa mỗi trận (prefs <c>auto_mp_min</c>, <c>auto_mp_max</c>), đưa ngay vào <see cref="Config"/>.</summary>
        public (int min, int max) MpPotionCount
        {
            get => HudPrefs.AutoMpCount;
            set { HudPrefs.AutoMpCount = value; (Config.MpPotionMin, Config.MpPotionMax) = value; }
        }
        /// <summary>Mục "Luyện Ngục": Farm nhanh (prefs <c>auto_fast_farm</c>) hay Thông minh, đưa ngay vào <see cref="Config"/>. Chọn Farm nhanh thì
        /// tích luôn ô bình mana và đưa số bình máu, bình mana tối đa lên ít nhất <see cref="AutoPlaySpec.PotionCount.FastMax"/>; bỏ tích ô đó thì mục này về Thông minh.</summary>
        public bool FastFarm
        {
            get => HudPrefs.AutoFastFarm && MpPotion;
            set
            {
                HudPrefs.AutoFastFarm = value;
                Config.FastFarm = value;
                if (!value) return;
                MpPotion = true;
                MpPotionCount = Raised(MpPotionCount);
                PotionCount = Raised(PotionCount);
                (int, int) Raised((int min, int max) count) => (count.min, Math.Max(count.max, AutoPlaySpec.PotionCount.FastMax));
            }
        }
        public int RepairMask { get => HudPrefs.AutoRepairSlots; set => HudPrefs.AutoRepairSlots = value; }

        /// <summary><c>sqs.e()</c> 0x1a1f368: nạp thứ tự quân và hai ô từ <c>auto_piece_priority</c> (chung mọi bản đồ).</summary>
        public void LoadPieces() => AutoPieces.Read(HudPrefs.AutoPiecePriority, PieceOrder, out Rows45, out HeartWhenLow,
            out Rows45BeforeSkill);

        /// <summary><c>sqs.a(sqs)</c> 0x1a1fbac: lưu ngay mỗi lần đổi thứ tự hay một trong hai ô.</summary>
        public void SavePieces() => HudPrefs.AutoPiecePriority = AutoPieces.Write(PieceOrder, Rows45, HeartWhenLow,
            Rows45BeforeSkill);
    }
}
