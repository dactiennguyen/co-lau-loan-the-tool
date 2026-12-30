using System;
using System.Collections.Generic;
using Games.Core.Net;

namespace Games.Core.Map
{
    /// <summary>Trạng thái một con quái trong gói Mobs (S2C 16), số đúng byte trên gói.</summary>
    public enum MobState
    {
        Ready = 0,
        Fighting = 1,
        Dead = 2,
    }

    /// <summary>Một con quái trên bản đồ (gói Mobs, S2C 16).</summary>
    public sealed class MobInfo
    {

        public uint Spawn;
        public uint MobId;
        public string Name = "";
        public int Level;
        public int Element;
        /// <summary>Tấm hình server gửi (hình trận N, hình đi trên bản đồ N + 8); 0 là chưa biết.</summary>
        public int Sprite;
        public int X, Y;
        public MobState State;
        /// <summary>Boss theo gói MobBosses (không nằm trong byte của Mobs); null khi server chưa gửi gói đó (server cũ).</summary>
        public bool? Boss;
    }

    /// <summary>Một bước của nhiệm vụ: nội dung, số cần (gói Quests); chỗ (mã NPC của bước, −1 khi không có), loại đích và
    /// đích tìm đường (gói QuestGoals, gộp bằng <see cref="WorldMessages.ApplyGoals"/>).</summary>
    public sealed class QuestStepInfo
    {
        /// <summary>Gói ghi <c>ffffffff</c> cho bước không có NPC, như <c>npcId = -1</c> của s2c/39 game gốc.</summary>
        public const uint NoPlace = uint.MaxValue;

        public string Text = "";
        public uint Need;
        // docs/app/quest-pathfind.md#dấu-hỏi-online
        public long Place = -1;
        // docs/app/quest-pathfind.md#loại-đích
        public byte Kind;
        public uint Target = NoPlace;
        // docs/app/quest-pathfind.md#qua-cổng-sang-bản-đồ-khác
        /// <summary>Các bản đồ có đích của bước (<c>sqpo.h</c>, gói QuestMaps); rỗng thì bước không tự tìm đường được (<c>sqz.a</c>).</summary>
        public int[] Maps = Array.Empty<int>();
    }

    /// <summary>Nhiệm vụ đang làm (gói Quests, S2C 10). <see cref="Step"/> bằng số bước là chờ nhận thưởng.</summary>
    public sealed class QuestInfo
    {
        public uint Id;
        public string Name = "";
        public string Description = "";
        public int Step;
        public uint Progress;
        public List<QuestStepInfo> Steps = new List<QuestStepInfo>();
    }

    /// <summary>Một nút của hộp thoại NPC (gói NpcSay): mã dòng gửi lại trong NpcChoose và chữ trên nút.</summary>
    public readonly struct NpcRow : IEquatable<NpcRow>
    {
        public readonly byte Id;
        public readonly string Label;

        public NpcRow(byte id, string label)
        {
            Id = id;
            Label = label ?? "";
        }

        public bool Equals(NpcRow o) => Id == o.Id && Label == o.Label;
        public override bool Equals(object o) => o is NpcRow r && Equals(r);
        public override int GetHashCode() => Id * 397 ^ Label.GetHashCode();
        public override string ToString() => Id + " " + Label;
    }

    /// <summary>Một dòng của Bản đồ thế giới (gói WorldMap): cấp yêu cầu, khoá với nhân vật này.</summary>
    public readonly struct WorldMapRow
    {
        public readonly int Level;
        public readonly bool Locked;

        public WorldMapRow(int level, bool locked)
        {
            Level = level;
            Locked = locked;
        }
    }

    /// <summary>Gói WorldMap đã giải (docs/app/map-travel.md). <see cref="Current"/> −1: bản đồ đang đứng không có trên Bản đồ thế giới.</summary>
    public sealed class WorldMapInfo
    {
        public const int NoRow = 255;
        public bool Open;
        public int Current = -1;
        public readonly List<WorldMapRow> Rows = new List<WorldMapRow>();
    }

    /// <summary>
    /// Gói bản đồ (bước 2 của docs/remake/client-server-plan.md). Bố cục: game-server/README.md; vector byte:
    /// game-server/tests/vectors/protocol.txt. Gói Map đọc bằng <c>Games.Core.Map.MapPacket</c>.
    /// </summary>
    public static class WorldMessages
    {
        /// <summary>Mã dòng "quay lại" của NpcChoose (server: <c>npc_menu::BACK</c>): về menu cha, không trùng nút nào. Server cũ chỉ đóng hộp thoại.</summary>
        public const byte NpcBack = byte.MaxValue;

        /// <summary>Move (C2S 9): <c>u16 x, u16 y, u8 trạng thái, u8 hướng (0 trái, 1 phải)</c>, đơn vị server, chỗ chân.</summary>
        public static byte[] Move(int x, int y, int state, bool facingRight) =>
            new PacketWriter().U16(Clamp16(x)).U16(Clamp16(y)).U8(state).U8(facingRight ? 1 : 0).ToArray();

        /// <summary>UsePortal (C2S 10): <c>u32 mã cổng</c>.</summary>
        public static byte[] UsePortal(uint portal) => new PacketWriter().U32(portal).ToArray();

        /// <summary>EnterRegion (C2S 27): <c>u8 dòng</c> của Bản đồ thế giới (0 là bản đồ 1).</summary>
        public static byte[] EnterRegion(int row) => new PacketWriter().U8(row).ToArray();

        /// <summary>WorldMap (S2C 28): <c>u8 mở, u8 dòng đang đứng (255 không có), u8 n, n × {u16 cấp, u8 khoá}</c>.</summary>
        public static WorldMapInfo WorldMap(byte[] payload)
        {
            var r = new PacketReader(payload);
            var info = new WorldMapInfo { Open = r.U8() == 1 };
            int current = r.U8();
            info.Current = current == WorldMapInfo.NoRow ? -1 : current;
            int n = r.U8();
            for (int i = 0; i < n; i++) info.Rows.Add(new WorldMapRow(r.U16(), r.U8() == 1));
            r.End();
            return info;
        }

        public static byte[] WorldMap(WorldMapInfo info)
        {
            var w = new PacketWriter().U8(info.Open ? 1 : 0).U8(info.Current < 0 ? WorldMapInfo.NoRow : info.Current).U8(info.Rows.Count);
            foreach (WorldMapRow row in info.Rows) w.U16(row.Level).U8(row.Locked ? 1 : 0);
            return w.ToArray();
        }

        /// <summary>TalkNpc (C2S 8): <c>u32 mã NPC</c>.</summary>
        public static byte[] TalkNpc(uint npc) => new PacketWriter().U32(npc).ToArray();

        /// <summary>NpcChoose (C2S 23): <c>u32 mã NPC, u8 mã dòng</c> của nút vừa bấm trong hộp thoại đang mở.</summary>
        public static byte[] NpcChoose(uint npc, byte row) => new PacketWriter().U32(npc).U8(row).ToArray();

        /// <summary>Position (S2C 15): <c>u16 x, u16 y</c>, vị trí server giữ khi Move bị từ chối.</summary>
        public static (int x, int y) Position(byte[] payload)
        {
            var r = new PacketReader(payload);
            int x = r.U16(), y = r.U16();
            r.End();
            return (x, y);
        }

        public static byte[] Position(int x, int y) => new PacketWriter().U16(x).U16(y).ToArray();

        /// <summary>Mobs (S2C 16): <c>u16 n</c>; mỗi con <c>u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ, u32 tấm hình, u16 x, u16 y,
        /// u8 trạng thái</c>.</summary>
        public static List<MobInfo> Mobs(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var list = new List<MobInfo>(n);
            for (int i = 0; i < n; i++)
                list.Add(new MobInfo
                {
                    Spawn = r.U32(), MobId = r.U32(), Name = r.Str(), Level = r.U16(), Element = r.U8(), Sprite = (int)r.U32(), X = r.U16(), Y = r.U16(), State = (MobState)r.U8(),
                });
            r.End();
            return list;
        }

        public static byte[] Mobs(IReadOnlyList<MobInfo> mobs)
        {
            var w = new PacketWriter().U16(mobs.Count);
            foreach (MobInfo m in mobs)
                w.U32(m.Spawn).U32(m.MobId).Str(m.Name).U16(m.Level).U8(m.Element).U32((uint)m.Sprite).U16(m.X).U16(m.Y).U8((int)m.State);
            return w.ToArray();
        }

        /// <summary>MobBosses (S2C 32): <c>u16 n, n × u32 mã quái</c>.</summary>
        public static uint[] MobBosses(byte[] payload)
        {
            var r = new PacketReader(payload);
            var ids = new uint[r.U16()];
            for (int i = 0; i < ids.Length; i++) ids[i] = r.U32();
            r.End();
            return ids;
        }

        public static byte[] MobBosses(IReadOnlyList<uint> ids)
        {
            var w = new PacketWriter().U16(ids.Count);
            foreach (uint id in ids) w.U32(id);
            return w.ToArray();
        }

        /// <summary>Gắn cờ boss vào từng con theo mã quái của gói MobBosses; <paramref name="bosses"/> null thì để chưa biết.</summary>
        public static void ApplyBosses(IReadOnlyList<MobInfo> mobs, ICollection<uint>? bosses)
        {
            foreach (MobInfo m in mobs) m.Boss = bosses == null ? (bool?)null : bosses.Contains(m.MobId);
        }

        /// <summary>NpcSay (S2C 11): <c>u32 mã NPC, str tên NPC, str lời, u8 n, n × {u8 mã dòng, str chữ trên nút}</c>.</summary>
        public static (uint npc, string name, string text, NpcRow[] rows) NpcSay(byte[] payload)
        {
            var r = new PacketReader(payload);
            (uint npc, string name, string text) = (r.U32(), r.Str(), r.Str());
            var rows = new NpcRow[r.U8()];
            for (int i = 0; i < rows.Length; i++) rows[i] = new NpcRow((byte)r.U8(), r.Str());
            r.End();
            return (npc, name, text, rows);
        }

        public static byte[] NpcSay(uint npc, string name, string text, IReadOnlyList<NpcRow> rows)
        {
            var w = new PacketWriter().U32(npc).Str(name).Str(text).U8(rows.Count);
            foreach (NpcRow row in rows) w.U8(row.Id).Str(row.Label);
            return w.ToArray();
        }

        /// <summary>Quests (S2C 10): <c>u16 n</c>; mỗi nhiệm vụ <c>u32 mã, str tên, str mô tả, u8 bước, u32 tiến độ, u8 số
        /// bước</c>; mỗi bước <c>str nội dung, u32 cần</c>. Chỗ, loại đích, đích của bước tới riêng bằng
        /// <see cref="QuestGoals(byte[])"/> (bố cục Quests giữ nguyên cho client cũ).</summary>
        public static List<QuestInfo> Quests(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var list = new List<QuestInfo>(n);
            for (int i = 0; i < n; i++)
            {
                var q = new QuestInfo { Id = r.U32(), Name = r.Str(), Description = r.Str(), Step = r.U8(), Progress = r.U32() };
                int steps = r.U8();
                for (int j = 0; j < steps; j++) q.Steps.Add(new QuestStepInfo { Text = r.Str(), Need = r.U32() });
                list.Add(q);
            }
            r.End();
            return list;
        }

        public static byte[] Quests(IReadOnlyList<QuestInfo> quests)
        {
            var w = new PacketWriter().U16(quests.Count);
            foreach (QuestInfo q in quests)
            {
                w.U32(q.Id).Str(q.Name).Str(q.Description).U8(q.Step).U32(q.Progress).U8(q.Steps.Count);
                foreach (QuestStepInfo s in q.Steps) w.Str(s.Text).U32(s.Need);
            }
            return w.ToArray();
        }

        /// <summary>
        /// QuestGoals (S2C 27, server gửi ngay sau mỗi Quests): <c>u16 n</c>; mỗi nhiệm vụ <c>u32 mã, u8 số bước</c>; mỗi bước
        /// <c>u32 chỗ</c> (mã NPC, <c>ffffffff</c> khi không có), <c>u8 loại đích, u32 đích</c>. Trả về các bước dạng
        /// <see cref="QuestStepInfo"/> chỉ có Place/Kind/Target (docs/app/quest-pathfind.md#dấu-hỏi-online).
        /// </summary>
        public static Dictionary<uint, QuestStepInfo[]> QuestGoals(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var map = new Dictionary<uint, QuestStepInfo[]>(n);
            for (int i = 0; i < n; i++)
            {
                uint id = r.U32();
                var steps = new QuestStepInfo[r.U8()];
                for (int j = 0; j < steps.Length; j++)
                {
                    uint place = r.U32();
                    steps[j] = new QuestStepInfo { Place = place == QuestStepInfo.NoPlace ? -1 : place, Kind = (byte)r.U8(), Target = r.U32() };
                }
                map[id] = steps;
            }
            r.End();
            return map;
        }

        /// <summary>Mã hoá QuestGoals từ chỗ/loại/đích các bước của từng nhiệm vụ (test, server giả).</summary>
        public static byte[] QuestGoals(IReadOnlyList<QuestInfo> quests)
        {
            var w = new PacketWriter().U16(quests.Count);
            foreach (QuestInfo q in quests)
            {
                w.U32(q.Id).U8(q.Steps.Count);
                foreach (QuestStepInfo s in q.Steps) w.U32(s.Place < 0 ? QuestStepInfo.NoPlace : (uint)s.Place).U8(s.Kind).U32(s.Target);
            }
            return w.ToArray();
        }

        /// <summary>
        /// Gộp QuestGoals vào các bước theo mã nhiệm vụ và chỉ số bước. Đích của một nhiệm vụ chỉ phụ thuộc bản định nghĩa nên
        /// gói goals tới trước hay sau Quests đều gộp được; nhiệm vụ hay bước không có trong goals thì Place = −1, Kind = 0.
        /// </summary>
        public static void ApplyGoals(IReadOnlyList<QuestInfo> quests, IReadOnlyDictionary<uint, QuestStepInfo[]>? goals)
        {
            foreach (QuestInfo q in quests)
            {
                QuestStepInfo[]? g = null;
                goals?.TryGetValue(q.Id, out g);
                for (int j = 0; j < q.Steps.Count; j++)
                {
                    QuestStepInfo s = q.Steps[j];
                    bool has = g != null && j < g.Length;
                    s.Place = has ? g![j].Place : -1;
                    s.Kind = has ? g![j].Kind : (byte)0;
                    s.Target = has ? g![j].Target : QuestStepInfo.NoPlace;
                }
            }
        }

        /// <summary>
        /// QuestMaps (S2C 31, server gửi ngay sau mỗi QuestGoals): <c>u16 n</c>; mỗi nhiệm vụ <c>u32 mã, u8 số bước</c>; mỗi bước
        /// <c>u8 m, m × u16 bản đồ</c> (<c>sqpo.h</c> của s2c/39 game gốc, mã bản đồ của remake).
        /// </summary>
        public static Dictionary<uint, int[][]> QuestMaps(byte[] payload)
        {
            var r = new PacketReader(payload);
            int n = r.U16();
            var map = new Dictionary<uint, int[][]>(n);
            for (int i = 0; i < n; i++)
            {
                uint id = r.U32();
                var steps = new int[r.U8()][];
                for (int j = 0; j < steps.Length; j++)
                {
                    var maps = new int[r.U8()];
                    for (int k = 0; k < maps.Length; k++) maps[k] = r.U16();
                    steps[j] = maps;
                }
                map[id] = steps;
            }
            r.End();
            return map;
        }

        /// <summary>Mã hoá QuestMaps từ <see cref="QuestStepInfo.Maps"/> của từng nhiệm vụ (test, server giả).</summary>
        public static byte[] QuestMaps(IReadOnlyList<QuestInfo> quests)
        {
            var w = new PacketWriter().U16(quests.Count);
            foreach (QuestInfo q in quests)
            {
                w.U32(q.Id).U8(q.Steps.Count);
                foreach (QuestStepInfo s in q.Steps)
                {
                    w.U8(s.Maps.Length);
                    foreach (int m in s.Maps) w.U16(m);
                }
            }
            return w.ToArray();
        }

        /// <summary>Gộp QuestMaps vào các bước như <see cref="ApplyGoals"/>; không có thì bước không có bản đồ nào.</summary>
        public static void ApplyMaps(IReadOnlyList<QuestInfo> quests, IReadOnlyDictionary<uint, int[][]>? maps)
        {
            foreach (QuestInfo q in quests)
            {
                int[][]? m = null;
                maps?.TryGetValue(q.Id, out m);
                for (int j = 0; j < q.Steps.Count; j++)
                    q.Steps[j].Maps = m != null && j < m.Length ? m[j] : Array.Empty<int>();
            }
        }

        /// <summary>QuestDone (S2C 12): <c>u32 mã, str tên, u8 n, n × str phần thưởng</c>.</summary>
        public static (uint id, string name, string[] rewards) QuestDone(byte[] payload)
        {
            var r = new PacketReader(payload);
            uint id = r.U32();
            string name = r.Str();
            var rewards = new string[r.U8()];
            for (int i = 0; i < rewards.Length; i++) rewards[i] = r.Str();
            r.End();
            return (id, name, rewards);
        }

        public static byte[] QuestDone(uint id, string name, string[] rewards)
        {
            var w = new PacketWriter().U32(id).Str(name).U8(rewards.Length);
            foreach (string s in rewards) w.Str(s);
            return w.ToArray();
        }

        /// <summary>Notice (S2C 13): <c>str thông báo</c>.</summary>
        public static string Notice(byte[] payload) => SessionMessages.Reason(payload);

        static int Clamp16(int v) => Math.Max(0, Math.Min(ushort.MaxValue, v));
    }
}
