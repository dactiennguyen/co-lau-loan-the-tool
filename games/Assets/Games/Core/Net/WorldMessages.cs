using System;
using System.Collections.Generic;

namespace Games.Core.Net
{
    /// <summary>Một con quái trên bản đồ (gói Mobs, S2C 16).</summary>
    public sealed class MobInfo
    {
        public const int Ready = 0, Fighting = 1, Dead = 2;

        public uint Spawn;
        public uint MobId;
        public string Name = "";
        public int Level;
        public int Element;
        /// <summary>Tấm hình server gửi (hình trận N, hình đi trên bản đồ N + 8); 0 là chưa biết.</summary>
        public int Sprite;
        public int X, Y;
        public int State;
    }

    /// <summary>Một bước của nhiệm vụ: nội dung và số cần.</summary>
    public sealed class QuestStepInfo
    {
        public string Text = "";
        public uint Need;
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

    /// <summary>
    /// Gói bản đồ (bước 2 của docs/remake/client-server-plan.md). Bố cục: game-server/README.md; vector byte:
    /// game-server/tests/vectors/protocol.txt. Gói Map đọc bằng <c>Games.Core.World.MapPacket</c>.
    /// </summary>
    public static class WorldMessages
    {
        /// <summary>Move (C2S 9): <c>u16 x, u16 y, u8 trạng thái, u8 hướng (0 trái, 1 phải)</c>, đơn vị server, chỗ chân.</summary>
        public static byte[] Move(int x, int y, int state, bool facingRight) =>
            new PacketWriter().U16(Clamp16(x)).U16(Clamp16(y)).U8(state).U8(facingRight ? 1 : 0).ToArray();

        /// <summary>UsePortal (C2S 10): <c>u32 mã cổng</c>.</summary>
        public static byte[] UsePortal(uint portal) => new PacketWriter().U32(portal).ToArray();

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
                    Spawn = r.U32(), MobId = r.U32(), Name = r.Str(), Level = r.U16(), Element = r.U8(), Sprite = (int)r.U32(), X = r.U16(), Y = r.U16(), State = r.U8(),
                });
            r.End();
            return list;
        }

        public static byte[] Mobs(IReadOnlyList<MobInfo> mobs)
        {
            var w = new PacketWriter().U16(mobs.Count);
            foreach (MobInfo m in mobs)
                w.U32(m.Spawn).U32(m.MobId).Str(m.Name).U16(m.Level).U8(m.Element).U32((uint)m.Sprite).U16(m.X).U16(m.Y).U8(m.State);
            return w.ToArray();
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
        /// bước</c>; mỗi bước <c>str nội dung, u32 cần</c>.</summary>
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
