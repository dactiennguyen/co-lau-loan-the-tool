using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Trials;

namespace Games.Core.Battle.Net
{
    /// <summary>Hiệu ứng đang có trên một bên (khối chỉ số của gói 17, 18, 23, 25).</summary>
    public sealed class BattleEffectRow
    {
        public uint Skill;
        /// <summary>0 Tấn công, 1 P.Thủ, 2 Né tránh.</summary>
        public int Stat;
        public bool Down;
        public uint Amount;
        /// <summary>Số nước còn tác dụng, gồm cả nước sắp tới.</summary>
        public int Left;
    }

    /// <summary>Khối chỉ số một bên: <c>u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u32 nộ, u8 n</c>, n hiệu ứng.</summary>
    public sealed class BattleSideInfo
    {
        public uint Hp, MaxHp, Mp, MaxMp, Rage;
        public List<BattleEffectRow> Effects = new List<BattleEffectRow>();
    }

    /// <summary>BattleStart (S2C 17).</summary>
    public sealed class BattleStartInfo
    {
        /// <summary>Mã spawn của quái (0: tỷ thí với NPC, server tự mở sau TalkNpc).</summary>
        public uint Spawn;
        public uint MobId;
        public string Name = "";
        public int Level;
        public int Element;
        /// <summary>Tấm hình trận của quái (<c>sprite</c> trong world.toml; hình đi trên bản đồ là tấm + 8); 0 là server chưa biết.</summary>
        public int Sprite;
        public BattleSideInfo Player = new BattleSideInfo(), Mob = new BattleSideInfo();
        public int TurnSeconds;
        /// <summary>0 người chơi đi trước, 1 quái.</summary>
        public int First;
        public short[] Board = new short[0];
        // docs/app/battle-screen.md#hết-giờ-lượt
        public int Kind;
        /// <summary>Gói TrialCharge ngay trước (trận Thập Nhị Ải); null: trận thường.</summary>
        public TrialCharge? Trial;
    }

    /// <summary>Phần chung của BattleTurn (18) và BattleCast (25): kết quả một lượt của một bên.</summary>
    public class BattleOutcomeInfo
    {
        public const int Over = 255;

        public int Side;
        public short[] Spawns = new short[0];
        /// <summary>Số viên đã ăn: kiếm, tim, âm dương, đào, giọt, sao, vàng.</summary>
        public int[] Cleared = new int[BattleMessages.Kinds];
        public uint Damage;
        /// <summary>Hụt; <see cref="Blocked"/>: đòn đánh thường bị cản đòn (thú cưng) chặn hết (byte hụt = 2).</summary>
        public bool Missed, Blocked, Crit, Doubled;
        public uint Heal, Mana;
        // docs/app/events/07-auto-battle.md#thêm-lượt
        public int ExtraTurns;
        /// <summary>Đối thủ của bên đi vừa hồi sinh (cánh): chữ "Hồi sinh" + âm <c>atk_revive</c> (game-server/docs/rules/battle.md#hồi-sinh).</summary>
        public bool Revived;
        public BattleSideInfo Player = new BattleSideInfo(), Mob = new BattleSideInfo();
        /// <summary>Bên đi tiếp (0, 1), <see cref="Over"/> khi hết trận.</summary>
        public int Next;
        /// <summary>Bàn mới khi hết nước đi (xếp lại), null khi không.</summary>
        public short[]? Reshuffled;
        public uint Crc;
        /// <summary>Số thứ tự gói trận (docs/app/battle-screen.md#số-thứ-tự-gói-trận): nước, kỹ năng, bình kế tiếp gửi lại số này.</summary>
        public uint Seq;
        /// <summary>Gói TrialCharge ngay trước (trận Thập Nhị Ải); null: trận thường.</summary>
        public TrialCharge? Trial;
        /// <summary><see cref="MoveResult.Unusual"/>.</summary>
        public bool Unusual;
    }

    /// <summary>BattleTurn (S2C 18): một nước đổi chỗ.</summary>
    public sealed class BattleTurnInfo : BattleOutcomeInfo
    {
        public Move Move;
    }

    /// <summary>BattleCast (S2C 25): một lần dùng kỹ năng.</summary>
    public sealed class BattleCastInfo : BattleOutcomeInfo
    {
        public const int NoBoard = 0, BreakCells = 1, FireSwords = 2;

        public uint Skill;
        public string Name = "";
        public int Level;
        public uint MpCost;
        /// <summary>0 không đụng bàn, 1 phá ô, 2 biến thành kiếm lửa.</summary>
        public int Mode;
        public int[] Cells = new int[0];
        public uint Drained, Sapped;
        public bool Weakened;
    }

    /// <summary>BattleItem (S2C 23): dùng bình trong trận; chỉ có khối người chơi. Bình tốn một lượt: còn lượt thêm thì đi tiếp
    /// (<c>RemoteBattleSession</c> tự đếm), không thì chuyển lượt.</summary>
    public sealed class BattleItemInfo
    {
        public int Side;
        public uint ItemId;
        public string Name = "";
        public uint Hp, Mp;
        public BattleSideInfo Player = new BattleSideInfo();
        public uint Seq;
    }

    /// <summary>BattleBlow (S2C 29): đòn theo đồng hồ của quái trong trận tính giờ (Bạch Hổ, Luyện Ngục).</summary>
    public sealed class BattleBlowInfo
    {
        public uint Damage;
        public bool Missed, Blocked, Crit;
        public BattleSideInfo Player = new BattleSideInfo(), Mob = new BattleSideInfo();
        /// <summary>0 người chơi đi tiếp, <see cref="BattleOutcomeInfo.Over"/> hết trận.</summary>
        public int Next;
        /// <summary>Giây tới đòn kế (0 khi hết trận).</summary>
        public int NextSeconds;
        /// <summary>Người chơi vừa hồi sinh sau đòn này.</summary>
        public bool Revived;
    }

    /// <summary>BattleEnd (S2C 20): <c>u8 kết quả, u64 EXP, u64 Xu, u8 n, n × {u32 mã, str tên, u16 số lượng}, u64 điểm thanh vàng</c>.</summary>
    public sealed class BattleEndInfo
    {
        public const int Lost = 0, Won = 1, Fled = 2;

        public int Result;
        /// <summary>EXP được nhận; Xu riêng của quái (hầu hết quái là 0; viên vàng không trả Xu mà cộng <see cref="GoldBar"/>).</summary>
        public ulong Exp, Xu;
        /// <summary>Món vừa rơi xuống đất (không vào túi; sau đó là GroundAdd).</summary>
        public List<(uint item, string name, int qty)> Drops = new List<(uint, string, int)>();
        /// <summary>Điểm thanh vàng trận này cộng (viên vàng đã phá khi thắng quái); 0 khi thua, bỏ chạy, đấu người, trận không thưởng.</summary>
        public ulong GoldBar;
    }

    /// <summary>
    /// Gói trận đấu (game-server/README.md, bảng giao thức: C2S 11, 12, 13, 22; S2C 17–20, 23, 25). Bàn 8 × 8, ô = hàng × 8 + cột,
    /// hàng 0 ở trên; mỗi viên một byte có dấu (255 = ô trống −1). Vector byte: game-server/tests/vectors/protocol.txt.
    /// </summary>
    public static class BattleMessages
    {
        public const int Kinds = 7, Cells = 64;

        /// <summary>Challenge (C2S 11): <c>u32 mã spawn</c> của con quái trong gói Mobs.</summary>
        public static byte[] Challenge(uint spawn) => new PacketWriter().U32(spawn).ToArray();

        /// <summary>BattleMove (C2S 12): <c>u8 r1, c1, r2, c2, u32 seq</c> (số thứ tự gói trận mới nhất đã nhận).</summary>
        public static byte[] BattleMove(Move m, uint seq) => new PacketWriter().U8(m.R1).U8(m.C1).U8(m.R2).U8(m.C2).U32(seq).ToArray();

        /// <summary>Flee (C2S 13): rỗng.</summary>
        public static byte[] Flee() => new byte[0];

        /// <summary>BattleSkill (C2S 22): <c>u32 mã kỹ năng, u32 seq</c>.</summary>
        public static byte[] BattleSkill(uint skill, uint seq) => new PacketWriter().U32(skill).U32(seq).ToArray();

        /// <summary>UseItem (C2S 14) trong trận: <c>u8 ô túi, u32 seq</c>.</summary>
        public static byte[] BattleUseItem(int bagSlot, uint seq) => new PacketWriter().U8(bagSlot).U32(seq).ToArray();

        public static uint Challenge(byte[] payload)
        {
            var r = new PacketReader(payload);
            uint v = r.U32();
            r.End();
            return v;
        }

        public static Move BattleMove(byte[] payload) => BattleMove(payload, out _);

        public static Move BattleMove(byte[] payload, out uint seq)
        {
            var r = new PacketReader(payload);
            var m = new Move(r.U8(), r.U8(), r.U8(), r.U8());
            seq = r.U32();
            r.End();
            return m;
        }

        public static uint BattleSkill(byte[] payload, out uint seq)
        {
            var r = new PacketReader(payload);
            uint v = r.U32();
            seq = r.U32();
            r.End();
            return v;
        }

        public static BattleStartInfo Start(byte[] payload)
        {
            var r = new PacketReader(payload);
            BattleStartInfo s = Start(r);
            r.End();
            return s;
        }

        /// <summary>Phần BattleStart đọc từ <paramref name="r"/> (cả đuôi của DuelStart), không kiểm hết gói.</summary>
        internal static BattleStartInfo Start(PacketReader r)
        {
            var s = new BattleStartInfo { Spawn = r.U32(), MobId = r.U32(), Name = r.Str(), Level = r.U16(), Element = r.U8(), Sprite = (int)r.U32() };
            s.Player = Side(r);
            s.Mob = Side(r);
            s.TurnSeconds = r.U8();
            s.First = r.U8();
            s.Board = Board(r);
            s.Kind = r.U8();
            return s;
        }

        public static BattleTurnInfo Turn(byte[] payload)
        {
            var r = new PacketReader(payload);
            var t = new BattleTurnInfo { Side = r.U8() };
            t.Move = new Move(r.U8(), r.U8(), r.U8(), r.U8());
            t.Spawns = Pieces(r, r.U16());
            ReadCleared(r, t);
            t.Damage = r.U32();
            int miss = r.U8();
            t.Missed = miss == 1;
            t.Blocked = miss == 2;
            t.Crit = r.U8() != 0;
            t.Doubled = r.U8() != 0;
            t.Heal = r.U32();
            t.Mana = r.U32();
            t.ExtraTurns = r.U8();
            t.Revived = r.U8() != 0;
            ReadTail(r, t);
            r.End();
            return t;
        }

        public static BattleCastInfo Cast(byte[] payload)
        {
            var r = new PacketReader(payload);
            var c = new BattleCastInfo { Side = r.U8(), Skill = r.U32(), Name = r.Str(), Level = r.U8(), MpCost = r.U32(), Mode = r.U8() };
            int n = r.U16();
            c.Cells = new int[n];
            for (int i = 0; i < n; i++) c.Cells[i] = r.U8();
            c.Spawns = Pieces(r, r.U16());
            ReadCleared(r, c);
            c.Damage = r.U32();
            c.Missed = r.U8() != 0;
            c.Crit = r.U8() != 0;
            c.Doubled = r.U8() != 0;
            c.Heal = r.U32();
            c.Mana = r.U32();
            c.ExtraTurns = r.U8();
            c.Drained = r.U32();
            c.Sapped = r.U32();
            c.Weakened = r.U8() != 0;
            c.Revived = r.U8() != 0;
            ReadTail(r, c);
            r.End();
            return c;
        }

        public static BattleItemInfo Item(byte[] payload)
        {
            var r = new PacketReader(payload);
            var it = new BattleItemInfo { Side = r.U8(), ItemId = r.U32(), Name = r.Str(), Hp = r.U32(), Mp = r.U32() };
            it.Player = Side(r);
            it.Seq = r.U32();
            r.End();
            return it;
        }

        public static BattleBlowInfo Blow(byte[] payload)
        {
            var r = new PacketReader(payload);
            var b = new BattleBlowInfo { Damage = r.U32() };
            int miss = r.U8();
            b.Missed = miss == 1;
            b.Blocked = miss == 2;
            b.Crit = r.U8() != 0;
            b.Player = Side(r);
            b.Mob = Side(r);
            b.Next = r.U8();
            b.NextSeconds = r.U16();
            b.Revived = r.U8() != 0;
            r.End();
            return b;
        }

        /// <summary>BattleSkip (S2C 19): <c>u8 bên</c> hết giờ, mất lượt; <c>u32 seq</c>.</summary>
        public static (int side, uint seq) Skip(byte[] payload)
        {
            var r = new PacketReader(payload);
            int side = r.U8();
            uint seq = r.U32();
            r.End();
            return (side, seq);
        }

        public static BattleEndInfo End(byte[] payload)
        {
            var r = new PacketReader(payload);
            var e = new BattleEndInfo { Result = r.U8(), Exp = r.U64(), Xu = r.U64() };
            int n = r.U8();
            for (int i = 0; i < n; i++) e.Drops.Add((r.U32(), r.Str(), r.U16()));
            e.GoldBar = r.U64();
            r.End();
            return e;
        }

        // docs/app/battle-screen.md#dữ-liệu-gói-hết-trận
        /// <summary>Phần thưởng trong gói hết trận của game gốc (<see cref="BattleReward"/>).</summary>
        public static BattleReward Reward(bool won, PacketReader r)
        {
            var w = new BattleReward { Won = won, Exp = (int)r.U32(), Money = (int)r.U32(), Bonus = (int)r.U32() };
            int n = (int)r.U32();
            w.From = new int[n];
            w.To = new int[n];
            for (int k = 0; k < n; k++)
            {
                w.From[k] = (int)r.U32();
                w.To[k] = (int)r.U32();
            }
            return w;
        }

        static BattleSideInfo Side(PacketReader r)
        {
            var s = new BattleSideInfo { Hp = r.U32(), MaxHp = r.U32(), Mp = r.U32(), MaxMp = r.U32(), Rage = r.U32() };
            int n = r.U8();
            for (int i = 0; i < n; i++)
                s.Effects.Add(new BattleEffectRow { Skill = r.U32(), Stat = r.U8(), Down = r.U8() != 0, Amount = r.U32(), Left = r.U8() });
            return s;
        }

        static void ReadCleared(PacketReader r, BattleOutcomeInfo o)
        {
            for (int i = 0; i < Kinds; i++) o.Cleared[i] = r.U16();
        }

        static void ReadTail(PacketReader r, BattleOutcomeInfo o)
        {
            o.Player = Side(r);
            o.Mob = Side(r);
            o.Next = r.U8();
            o.Reshuffled = r.U8() != 0 ? Board(r) : null;
            o.Crc = r.U32();
            o.Seq = r.U32();
        }

        static short[] Board(PacketReader r) => Pieces(r, Cells);

        // Một byte có dấu mỗi viên: 255 là ô trống (−1), như game_core::match3 đọc bằng `as i8`.
        static short[] Pieces(PacketReader r, int n)
        {
            var v = new short[n];
            for (int i = 0; i < n; i++) v[i] = (sbyte)(byte)r.U8();
            return v;
        }
    }
}
