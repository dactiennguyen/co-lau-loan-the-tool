using System;
using System.Collections.Generic;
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
    /// </summary>
    public static class MockLuckyFlip
    {
        public const int Batch = 10;

        /// <summary>(trọng số, mã client, ít nhất, nhiều nhất): như <c>[lucky_flip].prizes</c> của server (mã 10001, 10002 → 1, 2).</summary>
        public static readonly (int weight, int item, int min, int max)[] Prizes =
        {
            (300, 41, 1000, 3000), (150, 0, 3, 5), (150, 1, 3, 5), (100, 2, 2, 3), (120, 415, 1, 2),
            (60, 416, 1, 1), (20, 417, 1, 1), (40, 7, 1, 1), (30, 35, 1, 1), (30, LuckyBoard.Ticket, 1, 1),
        };

        static System.Random _rng = new System.Random(1189);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => OfflineMocks.Registered.Lucky = Flip;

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
                if (c.ItemId == 41) s.Money.XuLock += c.Quantity;
                if (c.ItemId == LuckyBoard.Ticket) s.Welfare.LuckyFlips += c.Quantity;
            }
            return new LuckyOutcome { Cell = cell, Board = board, Rewards = rewards.ToArray(), Text = LuckyBoard.ReceivedText(rewards) };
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
