using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.Dev
{
    /// <summary>
    /// Lật hình may mắn của chế độ Offline: lật ngay trên máy theo luật đặt tạm của server (game-server/docs/rules/lucky.md,
    /// <c>[lucky_flip]</c> của data/world.toml): mỗi lượt trừ một lượt của <see cref="WelfareState.LuckyFlips"/>, 9 ô bốc độc lập theo
    /// trọng số, quà là thẻ của ô đã chọn; Lật x10 cần đủ 10 lượt và lật 10 lần trên cùng ô. Bảng quà là số của project, CÒN MỞ.
    /// Thưởng mốc giả (<see cref="OpenEvent"/>): một đợt 7 ngày quanh giờ máy với mốc 20, 50, 100 lượt; mỗi lượt lật được đếm vào đợt,
    /// vượt mốc thì "gửi thư" (đánh dấu đã gửi) và thêm dòng "Đạt mốc N lượt…" vào chữ kết quả như server. Trạng thái đợt nằm ở
    /// <see cref="HudState.Lucky"/>.
    /// </summary>
    public static class MockLuckyFlip
    {
        public const int Batch = 10;

        /// <summary>(trọng số, mã client, ít nhất, nhiều nhất): như <c>[lucky_flip].prizes</c> của server (mã 10001, 10002 → 1, 2).</summary>
        public static readonly (int weight, int item, int min, int max)[] Prizes =
        {
            (300, ItemSpec.Xu, 1000, 3000), (150, 0, 3, 5), (150, 1, 3, 5), (100, 2, 2, 3), (120, 415, 1, 2),
            (60, 416, 1, 1), (20, 417, 1, 1), (40, 7, 1, 1), (30, 35, 1, 1), (30, LuckyBoard.Ticket, 1, 1),
        };

        static System.Random _rng = new System.Random(1189);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            OfflineMocks.Registered.Lucky = Flip;
            OfflineMocks.Registered.LuckyEvent = OpenEvent;
        }

        /// <summary>Mốc giả: (số lượt cần, các món (mã client, số lượng)).</summary>
        public static readonly (int need, (int item, int qty)[] items)[] Milestones =
        {
            (20, new[] { (ItemSpec.Xu, 5000), (415, 2) }),
            (50, new[] { (416, 2), (LuckyBoard.Ticket, 5) }),
            (100, new[] { (417, 1), (7, 2) }),
        };

        /// <summary>Mở cửa sổ: chưa có đợt thì đặt đợt giả đang diễn ra (bắt đầu hôm qua, còn 6 ngày), chưa lật lượt nào.</summary>
        public static void OpenEvent(HudState s)
        {
            if (s.Lucky.Event.Shown) return;
            long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), day = 86_400_000L;
            s.Lucky.SetEvent(Event(now - day, now + 6 * day, 0, new bool[Milestones.Length]));
        }

        /// <summary>Đợt giả với số lượt <paramref name="flips"/> và cờ đã gửi của từng mốc.</summary>
        public static LuckyBoard.MilestoneEvent Event(long startMs, long endMs, int flips, bool[] sent)
        {
            var list = new List<LuckyBoard.Milestone>();
            for (int i = 0; i < Milestones.Length; i++)
            {
                var items = new List<LuckyBoard.Card>();
                foreach ((int item, int qty) in Milestones[i].items)
                    items.Add(new LuckyBoard.Card(item, ItemArt.Catalog?.Get(item)?.name ?? item.ToString(), qty, item != ItemSpec.Xu));
                list.Add(new LuckyBoard.Milestone(i + 1, Milestones[i].need, sent[i], items));
            }
            return new LuckyBoard.MilestoneEvent(LuckyEventState.Running, startMs, endMs, flips, list);
        }

        /// <summary>Đếm <paramref name="flips"/> lượt vào đợt giả; trả các dòng "Đạt mốc N lượt…" của mốc vừa vượt.</summary>
        static List<string> Count(HudState s, int flips)
        {
            var lines = new List<string>();
            LuckyBoard.MilestoneEvent e = s.Lucky.Event;
            if (e.State != LuckyEventState.Running) return lines;
            int total = e.Flips + flips;
            var sent = new bool[e.Milestones.Count];
            for (int i = 0; i < sent.Length; i++)
            {
                LuckyBoard.Milestone m = e.Milestones[i];
                sent[i] = m.Sent || total >= m.Need;
                if (sent[i] && !m.Sent) lines.Add(LuckyBoard.MailedLine(m.Need));
            }
            var list = new List<LuckyBoard.Milestone>();
            for (int i = 0; i < sent.Length; i++)
                list.Add(new LuckyBoard.Milestone(e.Milestones[i].Id, e.Milestones[i].Need, sent[i], e.Milestones[i].Items));
            s.Lucky.SetEvent(new LuckyBoard.MilestoneEvent(e.State, e.StartMs, e.EndMs, total, list));
            return lines;
        }

        /// <summary>Đặt lại bộ sinh (mock UI, test: cùng hạt cùng lưới).</summary>
        public static void Seed(int seed) => _rng = new System.Random(seed);

        public static LuckyOutcome Flip(HudState s, int mode, int cell, out string error)
        {
            error = "";
            int want = mode == LuckyMessages.Batch ? Batch : 1;
            if (cell < 0 || cell >= LuckyBoard.Cells)
            {
                error = LuckyBoard.Pick;
                return null;
            }
            if (s.Welfare.LuckyFlips < want)
            {
                error = want == 1 ? "Bạn không có Vé may mắn" : $"Cần ít nhất {want} Vé may mắn để lật x{want}";
                return null;
            }
            var rewards = new List<LuckyBoard.Card>();
            LuckyBoard.Card[] board = null;
            for (int i = 0; i < want; i++)
            {
                board = Deal();
                rewards.Add(board[cell]);
            }
            s.Welfare.LuckyFlips -= want;
            foreach (LuckyBoard.Card c in rewards)
            {
                if (c.ItemId == ItemSpec.Xu) s.Money.Xu += c.Quantity;
                if (c.ItemId == LuckyBoard.Ticket) s.Welfare.LuckyFlips += c.Quantity;
            }
            string text = LuckyBoard.ReceivedText(rewards);
            foreach (string line in Count(s, want)) text += "\n" + line;
            return new LuckyOutcome { Cell = cell, Board = board, Rewards = rewards.ToArray(), Text = text };
        }

        static LuckyBoard.Card[] Deal()
        {
            int total = 0;
            foreach (var p in Prizes) total += p.weight;
            var cards = new LuckyBoard.Card[LuckyBoard.Cells];
            for (int i = 0; i < cards.Length; i++)
            {
                int left = _rng.Next(total);
                var pick = Prizes[0];
                foreach (var p in Prizes)
                {
                    if (left < p.weight)
                    {
                        pick = p;
                        break;
                    }
                    left -= p.weight;
                }
                int qty = pick.min + _rng.Next(pick.max - pick.min + 1);
                string name = ItemArt.Catalog?.Get(pick.item)?.name ?? pick.item.ToString();
                cards[i] = new LuckyBoard.Card(pick.item, name, qty, true);
            }
            return cards;
        }
    }
}
