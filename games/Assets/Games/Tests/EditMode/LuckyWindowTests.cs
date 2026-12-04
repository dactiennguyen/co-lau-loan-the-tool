using System.Linq;
using Games.Core.Lucky;
using Games.Dev;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Lật hình may mắn phía Unity: nguồn giả Offline, số của cửa sổ theo binary 1.1.2 (captures/evidence-luckyflip-0212).</summary>
    public class LuckyWindowTests
    {
        [Test]
        public void Offline_mock_spends_flips_and_pays_the_picked_cell()
        {
            var s = new HudState { Welfare = { LuckyFlips = 3 }, Money = { XuLock = 0 } };
            MockLuckyFlip.Seed(7);
            LuckyOutcome one = MockLuckyFlip.Flip(s, LuckyMessages.Single, 4, out string error);
            Assert.IsNotNull(one, error);
            Assert.AreEqual((4, LuckyBoard.Cells, 1), (one.Cell, one.Board.Length, one.Rewards.Length));
            Assert.AreEqual(one.Board[4].ItemId, one.Rewards[0].ItemId, "quà là thẻ của ô đã chọn");
            Assert.AreEqual(LuckyBoard.ReceivedText(one.Rewards), one.Text);
            int bonus = one.Rewards[0].ItemId == LuckyBoard.Ticket ? one.Rewards[0].Quantity : 0;
            Assert.AreEqual(2 + bonus, s.Welfare.LuckyFlips, "một lượt");

            s.Welfare.LuckyFlips = 9;
            Assert.IsNull(MockLuckyFlip.Flip(s, LuckyMessages.Batch, 0, out error));
            Assert.AreEqual("Cần ít nhất 10 Vé may mắn để lật x10", error);
            Assert.AreEqual(9, s.Welfare.LuckyFlips, "từ chối không mất lượt");
            s.Welfare.LuckyFlips = 0;
            Assert.IsNull(MockLuckyFlip.Flip(s, LuckyMessages.Single, 0, out error));
            Assert.AreEqual("Bạn không có Vé may mắn", error);

            s.Welfare.LuckyFlips = 10;
            MockLuckyFlip.Seed(7);
            LuckyOutcome ten = MockLuckyFlip.Flip(s, LuckyMessages.Batch, 8, out error);
            Assert.AreEqual(10, ten.Rewards.Length);
            Assert.AreEqual(ten.Board[8].ItemId, ten.Rewards[9].ItemId, "lưới của lượt cuối");
            Assert.IsTrue(ten.Rewards.All(r => r.Quantity >= 1 && r.Locked));
            MockLuckyFlip.Seed(7);
            s.Welfare.LuckyFlips = 10;
            LuckyOutcome again = MockLuckyFlip.Flip(s, LuckyMessages.Batch, 8, out error);
            Assert.AreEqual(ten.Text, again.Text, "cùng hạt cùng kết quả (mock UI)");
        }

        [Test]
        public void Window_numbers_follow_the_binary()
        {
            Assert.AreEqual(HudListSpec.SlotEmpty, HudEventsSpec.Cell, "sqfs: slot_empty rồi icon");
            Assert.AreEqual((48f, 50f, 5, 2), (HudEventsSpec.RewardCell, HudEventsSpec.RewardStep, HudEventsSpec.RewardPerRow, HudEventsSpec.RewardRows),
                "sqej: ô 48 cách 50, 5 món mỗi hàng, 2 hàng");
            Assert.AreEqual((8f, 4f, 48f), (HudEventsSpec.RewardPad, HudEventsSpec.RewardRowPad, HudEventsSpec.RewardRowH), "sqcp.f: padTop 8, hàng 48 padTop 4");
            Assert.AreEqual((6f, 455f, 0x165526u), (HudEventsSpec.ResultPad, HudEventsSpec.ResultW, HudEventsSpec.ResultInk), "sqcp.o");
            Assert.AreEqual(HudEventsSpec.Cards.y + HudEventsSpec.Cards.height, HudEventsSpec.BodyBottom);
            Assert.AreEqual(0, LuckyFocus.Offset(4));
            Assert.AreEqual(-HudEventsSpec.FocusBounce, LuckyFocus.Offset(5), "nảy 3 mỗi 5 nhịp như sqbv");
            Assert.AreEqual(0, LuckyFocus.Offset(10));
        }
    }
}
