using Games.Core.Lucky;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Lật hình may mắn (cửa sổ Sự kiện, game-server/docs/rules/lucky.md): <c>hud-events-pick</c> đã chọn ô 4 (thẻ úp, dấu chọn),
        /// <c>hud-events-result</c> sau Chọn ô 4 (lưới, một quà, chữ kết quả), <c>hud-events-x10</c> sau Lật x10 (hai hàng quà, cửa sổ
        /// lớn thêm). Lưới bốc bằng nguồn giả <see cref="MockLuckyFlip"/> với hạt cố định. Thưởng mốc (giờ cố định 09:00 02/12/2026 giờ
        /// Việt Nam, đợt 7 ngày): <c>hud-events-milestones</c> đã lật 23 lượt, mốc 20 đã gửi, chạm rương mốc 50 (khung hiện quà);
        /// <c>hud-events-milestones-next</c> như thế nhưng chưa chọn ô, chưa chạm rương (khung hiện quà mốc kế, 50 lượt);
        /// <c>hud-events-milestones-gift</c> như <c>-next</c> rồi chạm ô quà đầu tiên (bảng chi tiết món mở);
        /// <c>hud-events-milestones-many</c> trường hợp dày: 20 mốc (100 → 2.000 lượt, đã lật 1.234), mỗi mốc 10 món;
        /// <c>hud-events-milestones-x10</c> từ 15 lượt bấm Lật x10, vượt mốc 20 (dòng "Đạt mốc 20 lượt…" màu xanh trong khung chi tiết, chữ kết quả giữ một phần "Bạn nhận được").
        /// </summary>
        static void LuckyAt(WorldHud hud, string part)
        {
            HudState s = hud.State;
            s.Welfare.LuckyFlips = 11;
            s.Lucky.Reset();
            s.Lucky.SetEvent(LuckyBoard.MilestoneEvent.None);
            bool fresh = part == "events-milestones-next" || part == "events-milestones-many" || part == "events-milestones-gift";
            if (!fresh) s.Lucky.Select(4);
            const long start = 1_796_176_800_000, day = 86_400_000;
            if (part == "events-milestones")
            {
                s.Lucky.SetEvent(MockLuckyFlip.Event(start, start + 7 * day, 23, new[] { true, false, false }));
                s.Lucky.SelectChest(1);
            }
            else if (part == "events-milestones-next" || part == "events-milestones-gift")
                s.Lucky.SetEvent(MockLuckyFlip.Event(start, start + 7 * day, 23, new[] { true, false, false }));
            else if (part == "events-milestones-many")
                s.Lucky.SetEvent(ManyMilestones(start, start + 7 * day));
            else if (part == "events-milestones-x10")
                s.Lucky.SetEvent(MockLuckyFlip.Event(start, start + 7 * day, 15, new[] { false, false, false }));
            if (part != "events-pick" && part != "events-milestones" && !fresh)
            {
                MockLuckyFlip.Seed(1189);
                int mode = part == "events-x10" || part == "events-milestones-x10" ? LuckyMessages.Batch : LuckyMessages.Single;
                LuckyOutcome o = MockLuckyFlip.Flip(s, mode, 4, out string error);
                if (o == null) throw new System.InvalidOperationException(error);
                s.Lucky.Result(true, o.Cell, o.Board, o.Rewards, o.Text);
            }
            hud.RefreshLucky();
            // Chạm ô quà đầu tiên của mốc đang hiện: bảng chi tiết món (Host.ItemInfo) mở trên cửa sổ.
            if (part == "events-milestones-gift") ClickDeep(FindDeep(hud.Windows.CurrentRoot, "Gift 0"), "Hit");
        }

        /// <summary>20 mốc, mỗi mốc 10 món (tên dài), đã lật 1.234 lượt: các mốc tới 1.200 đã gửi.</summary>
        static LuckyBoard.MilestoneEvent ManyMilestones(long startMs, long endMs)
        {
            int[] ids = { 41, 415, 416, 417, 0, 1, 2, 7, 35, LuckyBoard.Ticket };
            var list = new System.Collections.Generic.List<LuckyBoard.Milestone>();
            for (int i = 0; i < 20; i++)
            {
                var items = new System.Collections.Generic.List<LuckyBoard.Card>();
                for (int k = 0; k < ids.Length; k++)
                    items.Add(new LuckyBoard.Card(ids[k], ItemArt.Catalog?.Get(ids[k])?.name ?? ids[k].ToString(), k == 0 ? 20000 : k + 1, ids[k] != 41));
                int need = 100 * (i + 1);
                list.Add(new LuckyBoard.Milestone(i + 1, need, need <= 1234, items));
            }
            return new LuckyBoard.MilestoneEvent(LuckyEventState.Running, startMs, endMs, 1234, list);
        }
    }
}
