using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Trials;

namespace Games.Core.Battle.Rules
{
    /// <summary>Một kỹ năng của người đánh trong trận: mã và cấp (cấp 0: có ô nhưng chưa học).</summary>
    public readonly struct FighterSkill
    {
        public readonly int Id, Level;

        public FighterSkill(int id, int level)
        {
            Id = id;
            Level = level;
        }
    }

    public sealed class Fighter
    {
        public string Id = "", Name = "";
        public int Level = 1;
        public int Hp, HpMax, Mana, ManaMax, Power, PowerMax;
        public bool IsMob;
        public int Sprite;
        /// <summary>Hệ; <see cref="Common.Element.None"/> khi chưa biết.</summary>
        public Element Element;
        public int Iq;
        public int HpBonus;
        public FighterSkill[] Skills = new FighterSkill[0];
        public CharacterRecord? Look;

        public bool PowerFull => PowerMax > 0 && Power >= PowerMax;

        /// <summary>Cấp của kỹ năng <paramref name="id"/> (ô đầu tiên có mã đó); 0 khi không có.</summary>
        public int SkillLevel(int id)
        {
            foreach (FighterSkill s in Skills)
                if (s.Id == id) return s.Level;
            return 0;
        }

        public Fighter Clone()
        {
            var f = (Fighter)MemberwiseClone();
            f.Skills = (FighterSkill[])Skills.Clone();
            return f;
        }
    }

    public sealed class BattleTarget
    {
        public string MobId = "";
        public string Name = "";
        public int Level = 1;
        public int Sprite;
        public int Element = -1;
        public int Iq;
        public bool Boss;
        public bool Button = true;
        /// <summary>Mã spawn của con quái trong gói Mobs (chế độ Online; 0 ở Offline và khi tỷ thí với NPC).</summary>
        public uint Spawn;
        /// <summary>Đối thủ là người chơi (Khiêu chiến ở Đấu Trường): ngoại hình và đồ để vẽ; null khi là quái, NPC.</summary>
        public CharacterRecord? Rival;
        /// <summary>Tầng của Vượt Tháp, từ 1: hiện thay cho cấp (người chơi không cần biết cấp của sứ quân); 0: trận khác.</summary>
        public int Floor;
    }

    public sealed class BattleItem
    {
        public int Slot, ItemId, Quantity;
        public bool Potion;
    }

    /// <summary>Thanh mà chùm hạt của bình bay tới; số là mã viên tim, âm dương, đào mà <c>sqnc.f</c> trả.</summary>
    // docs/app/battle-screen.md#dùng-bình-trong-trận
    public enum PotionBar
    {
        None = 0,
        Hp = 1,
        Mana = 2,
        Power = 3,
    }

    public static class PotionBars
    {
        /// <summary>Thanh của bình theo thứ nó hồi: mã vật phẩm bản làm lại khác game gốc nên không tra bảng mã của <c>sqnc.f</c>.</summary>
        public static PotionBar Of(int hpGained, int manaGained) =>
            hpGained > 0 ? PotionBar.Hp : manaGained > 0 ? PotionBar.Mana : PotionBar.None;
    }

    public sealed class BattleStart
    {
        public string Uuid = "";
        public Fighter Player = new Fighter(), Opponent = new Fighter();
        public readonly List<BattleItem> Items = new List<BattleItem>();
        public short[] Board = new short[0];
        public int TurnSeconds;
        /// <summary>Xem trận vào giữa lượt: số giây còn lại của lượt đang đánh (WatchStart); 0 là đủ <see cref="TurnSeconds"/>.</summary>
        public int TurnLeft;
        public bool PlayerFirst = true;
        public bool AutoFight;
        public int Kind;
        /// <summary>Bản đồ đang đứng lúc vào trận (0: không biết), client đặt, chọn nền trận (docs/app/battle-screen.md#nền-theo-bản-đồ-remake).</summary>
        public int Map;
        /// <summary>Trận Thập Nhị Ải: tuyệt chiêu của sứ quân lúc này (đổi sau mỗi kết quả đã diễn); null: trận thường.</summary>
        public TrialCharge? Trial;

        public Fighter Side(int side) => side == 0 ? Player : Opponent;
    }

    public struct UnitChange
    {
        public const int Same = -1;
        public string Id;
        public int Damage, Hp, Mana, Power;
        public bool Revive;

        public UnitChange(string id, int damage, int hp, int mana, int power)
        {
            Id = id; Damage = damage; Hp = hp; Mana = mana; Power = power; Revive = false;
        }
    }

    public sealed class MoveResult
    {
        public const int NoArg = -1;
        public int Seq;
        public int Side;
        public Move Move;
        public short[] Refill = new short[0];
        public short[]? Reshuffle;
        public readonly List<UnitChange> Units = new List<UnitChange>();
        public int ColorFlag;
        public int Skill;
        public int SkillArg = NoArg;
        public int Item = -1;
        /// <summary>Kết quả dùng bình (của bên nào cũng vậy): áp xong thì trận dừng ở <see cref="BattleState.Item"/>.</summary>
        public bool ItemUsed;
        public PotionBar ItemBar;
        public readonly List<int> Targets = new List<int>();
        public readonly List<int> Cells = new List<int>();
        public bool Fire;
        // docs/app/events/07-auto-battle.md#thêm-lượt
        public int ExtraTurns;
        public bool ExtraTurn => ExtraTurns > 0;
        public bool End;
        /// <summary>Đòn theo đồng hồ của quái trong trận tính giờ (BattleBlow): không có nước, không đổi lượt; <see cref="NextMs"/> là
        /// thời gian tới đòn kế.</summary>
        public bool Blow;
        public int NextMs;
        /// <summary>Hết trận không qua nước nào (chế độ Online: boss thế giới bị hạ hay tẩu thoát giữa trận, server chỉ gửi BattleEnd):
        /// không có bàn, không có lượt; <c>BattleFlow</c> bỏ nước đang chờ và kết thúc ngay khi bàn đứng yên.</summary>
        public bool Aborted;
        public bool Won;
        public BattleReward? Reward;
        /// <summary>Bên đi tiếp theo gói server (chế độ Online, <c>RemoteBattleSession</c>); −1 khi không có (Offline, hết trận).</summary>
        public int NextSide = -1;
        /// <summary>Trận Thập Nhị Ải: tuyệt chiêu sau kết quả này; null: trận thường.</summary>
        public TrialCharge? Trial;
        /// <summary>Sát thương của kết quả này không nói được một kiếm hay một chưởng đáng bao nhiêu (đang gấp đôi, hay là tuyệt chiêu của
        /// sứ quân): tự đánh không học từ nó.</summary>
        public bool Unusual;
        /// <summary>CRC32 bàn của server sau nước này (gói BattleTurn/BattleCast, chế độ Online); null khi không có.</summary>
        public uint? Crc;
        public int ArrivedTick;
    }
}
