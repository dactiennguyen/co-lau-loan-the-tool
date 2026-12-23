using System;
using Games.Core.Net;

namespace Games.Core.Daily
{
    /// <summary>
    /// Một gói DailyQuest (S2C 61; như <c>s2c/1195</c> của game gốc, docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày):
    /// <see cref="Kind"/> 0 không giữ nhiệm vụ; 1 nhiệm vụ đang giữ (<see cref="Id"/>, <see cref="Name"/>, <see cref="Text"/>,
    /// <see cref="Progress"/>, <see cref="Target"/>); 2 vừa trả (<see cref="Name"/>, <see cref="Rewards"/>); 3 tiến độ vừa đổi
    /// (<see cref="Progress"/>, <see cref="Target"/>).
    /// </summary>
    public sealed class DailyNews
    {
        public const int KindNone = 0, KindQuest = 1, KindDone = 2, KindProgress = 3;

        public int Kind;
        public uint Id;
        public string Name = "";
        /// <summary>Mẫu, <c>%d</c> là chỗ của "tiến độ/mục tiêu" ("Sử dụng %d vật phẩm trong trận đấu").</summary>
        public string Text = "";
        public uint Progress, Target;
        public string[] Rewards = Array.Empty<string>();

        /// <summary>Dòng mục tiêu như tab Phụ của game gốc: "Sử dụng 0/3 vật phẩm trong trận đấu".</summary>
        public static string Goal(string text, uint progress, uint target) =>
            (text ?? "").Replace("%d", progress + "/" + target);
    }

    /// <summary>Gói nhiệm vụ hằng ngày (game-server/docs/rules/daily.md). Vector byte: game-server/tests/vectors/protocol.txt.</summary>
    public static class DailyMessages
    {
        public static DailyNews Quest(byte[] payload)
        {
            var r = new PacketReader(payload);
            var n = new DailyNews { Kind = r.U8() };
            switch (n.Kind)
            {
                case DailyNews.KindNone:
                    break;
                case DailyNews.KindQuest:
                    n.Id = r.U32();
                    n.Name = r.Str();
                    n.Text = r.Str();
                    n.Progress = r.U32();
                    n.Target = r.U32();
                    break;
                case DailyNews.KindDone:
                    n.Name = r.Str();
                    n.Rewards = new string[r.U8()];
                    for (int i = 0; i < n.Rewards.Length; i++) n.Rewards[i] = r.Str();
                    break;
                case DailyNews.KindProgress:
                    n.Progress = r.U32();
                    n.Target = r.U32();
                    break;
                default:
                    throw new FormatException("DailyQuest loại " + n.Kind);
            }
            r.End();
            return n;
        }

        public static byte[] Quest(DailyNews n)
        {
            var w = new PacketWriter().U8(n.Kind);
            switch (n.Kind)
            {
                case DailyNews.KindQuest:
                    w.U32(n.Id).Str(n.Name).Str(n.Text).U32(n.Progress).U32(n.Target);
                    break;
                case DailyNews.KindDone:
                    w.Str(n.Name).U8(n.Rewards.Length);
                    foreach (string s in n.Rewards) w.Str(s);
                    break;
                case DailyNews.KindProgress:
                    w.U32(n.Progress).U32(n.Target);
                    break;
            }
            return w.ToArray();
        }
    }
}
