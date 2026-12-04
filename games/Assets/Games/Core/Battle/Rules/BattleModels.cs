using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Match3;

namespace Games.Core.Battle.Rules
{
    public sealed class Fighter
    {
        public string Id = "", Name = "";
        public int Level = 1;
        public int Hp, HpMax, Mana, ManaMax, Power, PowerMax;
        public bool IsMob;
        public int Sprite;
        public int Element = -1;
        public int Iq;
        public int HpBonus;
        public int[] Skills = new int[0];
        public int[] SkillLevels = new int[0];
        public CharacterRecord Look;

        public bool PowerFull => PowerMax > 0 && Power >= PowerMax;

        public int SkillLevel(int id)
        {
            int i = Array.IndexOf(Skills, id);
            return i >= 0 && i < SkillLevels.Length ? SkillLevels[i] : 0;
        }

        public Fighter Clone()
        {
            var f = (Fighter)MemberwiseClone();
            f.Skills = (int[])Skills.Clone();
            f.SkillLevels = (int[])SkillLevels.Clone();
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
    }

    public sealed class BattleItem
    {
        public int Slot, ItemId, Quantity;
        public bool Potion;
    }

    public sealed class BattleStart
    {
        public string Uuid = "";
        public Fighter Player = new Fighter(), Opponent = new Fighter();
        public readonly List<BattleItem> Items = new List<BattleItem>();
        public short[] Board = new short[0];
        public int TurnSeconds;
        public bool PlayerFirst = true;
        public bool AutoFight;
        public int Kind;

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
        public short[] Reshuffle;
        public readonly List<UnitChange> Units = new List<UnitChange>();
        public int ColorFlag;
        public int Skill;
        public int SkillArg = NoArg;
        public int Item = -1;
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
        public BattleReward Reward;
        /// <summary>Bên đi tiếp theo gói server (chế độ Online, <c>RemoteBattle</c>); −1 khi không có (Offline, hết trận).</summary>
        public int NextSide = -1;
        /// <summary>CRC32 bàn của server sau nước này (gói BattleTurn/BattleCast, chế độ Online); null khi không có.</summary>
        public uint? Crc;
        public int ArrivedTick;
    }
}
