using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.AutoFarm;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Ranking;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Games.Tests
{
    /// <summary>
    /// Đấu Trường xếp hạng phía client (docs/app/hud-windows.md#tab-đấu; game-server/docs/rules/arena.md#đấu-trường-xếp-hạng): luật chữ và
    /// đồng hồ của tab "Đấu" (số giả lập <c>sqei.draw</c>, <c>com.mh.u.sqb</c> 1.2.0), hàng tab của bảng nhiệm vụ (<c>com.g.v.sqek</c>),
    /// <see cref="RemoteArenaRanked"/>, khiên dòng Danh sách trận, BXH Đấu Trường.
    /// </summary>
    public class ArenaRankedTests
    {
        // Thứ Bảy 05/12/2026 20:00 và thứ Hai 07/12/2026 20:00 giờ Việt Nam (vector "s2c ArenaStatus", "s2c ArenaStatus(closed)").
        const long Sat20 = 1796475600000, Mon20 = 1796648400000, Minute = 60_000;

        static string T(string key) => Games.Core.Text.L.T(key);

        /// <summary>Gói như ảnh DT5 <c>p76</c>: bậc 3, 983 điểm, hạng 16, 6 trận hôm nay, 13/15 tuần, phiên kế thứ Hai 20:00–20:45.</summary>
        static ArenaStatus P76() => new ArenaStatus
        {
            Bracket = ArenaBracket.Lv101, Points = 983, Rank = 16, Today = 6, DailyNeeded = 3, Week = 13, WeeklyNeeded = 15, OpenMs = Mon20, CloseMs = Mon20 + 45 * Minute,
        };

        [Test]
        public void States_follow_the_device_clock()
        {
            ArenaStatus s = P76();
            Assert.AreEqual(ArenaTabState.Loading, ArenaTab.StateOf(null, Sat20));
            Assert.AreEqual(ArenaTabState.Closed, ArenaTab.StateOf(s, Sat20 + 46 * Minute));
            Assert.AreEqual(ArenaTabState.Open, ArenaTab.StateOf(s, Mon20), "giờ mở ≤ giờ máy");
            Assert.AreEqual(ArenaTabState.Closed, ArenaTab.StateOf(s, s.CloseMs), "giờ máy < giờ đóng");
            s.InQueue = true;
            Assert.AreEqual(ArenaTabState.Queued, ArenaTab.StateOf(s, Mon20 + Minute));
            s.Bracket = ArenaBracket.None;
            Assert.AreEqual(ArenaTabState.UnderLevel, ArenaTab.StateOf(s, Mon20 + Minute));
            Assert.IsFalse(ArenaTab.HasButton(ArenaTabState.UnderLevel));
            Assert.IsFalse(ArenaTab.HasButton(ArenaTabState.Closed));
            Assert.IsTrue(ArenaTab.HasButton(ArenaTabState.Open) && ArenaTab.HasButton(ArenaTabState.Queued));
        }

        /// <summary>Giả lập: "còn" làm tròn lên, "Tìm đối thủ..." cắt phần lẻ; phút không đệm, từ một giờ là h:mm:ss.</summary>
        /// <summary>
        /// Giờ máy lệch: server báo đang mở mà giờ máy trước giờ mở (máy chậm 10 phút) thì tab vẫn mở, có nút, "còn" đếm từ giờ mở; máy
        /// nhanh quá giờ đóng thì đếm từ ngay trước giờ đóng; server báo đóng mà giờ máy trong phiên kế thì vẫn đóng. Giờ máy khớp cờ
        /// thì không chỉnh (như game gốc).
        /// </summary>
        [Test]
        public void A_skewed_device_clock_follows_the_open_flag()
        {
            long close = Mon20 + 45 * Minute;
            var slow = new ArenaStatus { Bracket = ArenaBracket.Lv101, OpenMs = Mon20, CloseMs = close, OpenNow = true, ReceivedMs = Mon20 - 10 * Minute };
            Assert.AreEqual(10 * Minute, ArenaTab.ClockOffset(slow));
            Assert.AreEqual(ArenaTabState.Open, ArenaTab.StateOf(slow, slow.ReceivedMs));
            Assert.IsTrue(ArenaTab.HasButton(ArenaTab.StateOf(slow, slow.ReceivedMs)));
            Assert.AreEqual(45 * 60, ArenaTab.LeftSeconds(slow, slow.ReceivedMs));
            Assert.AreEqual(44 * 60, ArenaTab.LeftSeconds(slow, slow.ReceivedMs + Minute), "đếm theo giờ máy trôi từ lúc nhận");
            Assert.AreEqual(ArenaTabState.Closed, ArenaTab.StateOf(slow, slow.ReceivedMs + 45 * Minute), "hết phiên theo đồng hồ đã chỉnh");

            var fast = new ArenaStatus { Bracket = ArenaBracket.Lv101, OpenMs = Mon20, CloseMs = close, OpenNow = true, ReceivedMs = close + 5 * Minute };
            Assert.AreEqual(ArenaTabState.Open, ArenaTab.StateOf(fast, fast.ReceivedMs));
            Assert.AreEqual(1, ArenaTab.LeftSeconds(fast, fast.ReceivedMs));

            var shut = new ArenaStatus { Bracket = ArenaBracket.Lv101, OpenMs = Mon20, CloseMs = close, OpenNow = false, ReceivedMs = Mon20 + Minute };
            Assert.AreEqual(ArenaTabState.Closed, ArenaTab.StateOf(shut, shut.ReceivedMs), "máy nhanh vào phiên kế: vẫn đóng");
            Assert.AreEqual(ArenaTabState.Open, ArenaTab.StateOf(shut, shut.ReceivedMs + 2 * Minute), "tới giờ mở theo đồng hồ đã chỉnh");

            var right = new ArenaStatus { Bracket = ArenaBracket.Lv101, OpenMs = Mon20, CloseMs = close, OpenNow = true, ReceivedMs = Mon20 + Minute };
            Assert.AreEqual(0, ArenaTab.ClockOffset(right), "giờ máy khớp cờ: không chỉnh");
            Assert.AreEqual(0, ArenaTab.ClockOffset(new ArenaStatus { OpenNow = true, ReceivedMs = 5 }), "chưa có lịch");
        }

        [Test]
        public void Clocks_round_like_the_emulated_draw()
        {
            var s = new ArenaStatus { Bracket = ArenaBracket.Lv101, OpenMs = 0, CloseMs = 10_000_000 };
            string Left(long ms) => ArenaTab.RightText(s, s.CloseMs - ms);
            Assert.AreEqual("còn 5:03", Left(303_000));
            Assert.AreEqual("còn 0:59", Left(59_000));
            Assert.AreEqual("còn 0:02", Left(1_500));
            Assert.AreEqual("còn 0:01", Left(999));
            Assert.AreEqual("còn 0:01", Left(600));
            Assert.AreEqual("còn 35:47", Left(2_146_500));
            Assert.AreEqual("còn 2:30:30", Left(9_030_000));

            string Queued(uint secs, long since)
            {
                var q = new ArenaStatus { InQueue = true, QueuedSecs = secs, Bracket = ArenaBracket.Lv101, OpenMs = 0, CloseMs = long.MaxValue, OpenNow = true, ReceivedMs = 1_000_000 };
                return ArenaTab.BottomText(q, q.ReceivedMs + since);
            }
            Assert.AreEqual("Tìm đối thủ... 0:00", Queued(0, 0));
            Assert.AreEqual("Tìm đối thủ... 0:00", Queued(0, 999));
            Assert.AreEqual("Tìm đối thủ... 0:01", Queued(0, 1_000));
            Assert.AreEqual("Tìm đối thủ... 0:09", Queued(9, 500));
            Assert.AreEqual("Tìm đối thủ... 10:05", Queued(605, 0));
            Assert.AreEqual("Tìm đối thủ... 1:00:00", Queued(3600, 0));
            Assert.AreEqual("Tìm đối thủ... 59:59", Queued(3599, 999));
        }

        [Test]
        public void Texts_of_the_closed_tab_match_p76()
        {
            ArenaStatus s = P76();
            long now = Sat20 + 46 * Minute;
            Assert.AreEqual("Đấu Trường đóng", ArenaTab.Title(s, now, true));
            Assert.AreEqual("Đã đóng", ArenaTab.Title(s, now, false));
            Assert.AreEqual("mở lúc 20:00", ArenaTab.RightText(s, now));
            Assert.AreEqual("Bậc 101-150, hạng 16", ArenaTab.BracketText(s, true));
            Assert.AreEqual("983 điểm", ArenaTab.PointsText(s.Points));
            Assert.AreEqual(3, ArenaTab.PipsOn(s), "clamp(6, 0, 3)");
            Assert.AreEqual(3, ArenaTab.Pips(s));
            var more = P76();
            more.DailyNeeded = 4;
            Assert.AreEqual((4, 4), (ArenaTab.Pips(more), ArenaTab.PipsOn(more)), "số chấm theo server");
            more.DailyNeeded = 9;
            Assert.AreEqual(ArenaRankedSpec.MaxPips, ArenaTab.Pips(more));
            more.DailyNeeded = 0;
            Assert.AreEqual(3, ArenaTab.Pips(more), "0: như game gốc");
            Assert.IsFalse(ArenaTab.WeekFits(56, 98, 234, 4), "thêm chấm thì bản dài cần chỗ hơn");
            Assert.AreEqual(2, ArenaTab.ShieldIndex(s.Bracket), "ld_rank_3");
            Assert.AreEqual("Tuần 13/15 trận", ArenaTab.WeekText(s, true));
            Assert.AreEqual("Tuần 13/15", ArenaTab.WeekText(s, false));
            Assert.IsFalse(ArenaTab.WeekDone(s));
            Assert.AreEqual("Phiên kế: thứ Hai, 07/12", ArenaTab.BottomText(s, now));

            s.OpenMs = Sat20 + 24 * 60 * Minute;
            Assert.AreEqual("Phiên kế: ngày mai", ArenaTab.BottomText(s, now));
            s.OpenMs = Sat20 + 60 * Minute;
            Assert.AreEqual("Phiên kế: hôm nay", ArenaTab.BottomText(s, now));
            s.Rank = 0;
            Assert.AreEqual("Bậc 101-150, chưa xếp hạng", ArenaTab.BracketText(s, true));
            Assert.AreEqual("Bậc 101-150", ArenaTab.BracketText(s, false));
            s.Bracket = (ArenaBracket)9;
            Assert.AreEqual("Bậc ?", ArenaTab.BracketText(s, false));
            Assert.AreEqual(-1, ArenaTab.ShieldIndex((ArenaBracket)9));
            Assert.AreEqual(("1.000", "1.234.567", "999"), (ArenaTab.Group(1000), ArenaTab.Group(1234567), ArenaTab.Group(999)));
        }

        [Test]
        public void Open_queued_and_under_level_lines()
        {
            var s = new ArenaStatus { Bracket = ArenaBracket.Lv101, Points = 1490, Rank = 14, DailyNeeded = 3, WeeklyNeeded = 15, OpenMs = Sat20, CloseMs = Sat20 + 45 * Minute };
            long now = Sat20 + 9 * Minute + 14_000; // còn 35:46 như p22
            Assert.AreEqual("Đấu Trường đang mở", ArenaTab.Title(s, now, true));
            Assert.AreEqual("Đang mở", ArenaTab.Title(s, now, false));
            Assert.AreEqual("còn 35:46", ArenaTab.RightText(s, now));
            Assert.AreEqual("3 trận / ngày nhận thưởng", ArenaTab.BottomText(s, now));
            s.Week = 15;
            Assert.IsTrue(ArenaTab.WeekDone(s), "đủ tuần: chữ xanh");
            s.Bracket = ArenaBracket.None;
            Assert.AreEqual("", ArenaTab.BottomText(s, now), "dưới cấp lúc mở: dòng dưới trống, không nút");
            Assert.AreEqual("Phiên kế: thứ Hai, 07/12", ArenaTab.BottomText(new ArenaStatus { OpenMs = Mon20, CloseMs = Mon20 + 45 * Minute }, now));
        }

        /// <summary>Chữ ký vẽ lại của tab "Đấu": cùng số thì bằng nhau (không vẽ lại), đổi giây còn / giây chờ / điểm thì khác; chưa có
        /// trạng thái là một chữ ký riêng.</summary>
        [Test]
        public void Tab_redraw_signature_compares_numbers()
        {
            ArenaStatus s = P76();
            long now = Mon20 + 10 * Minute;
            Assert.IsTrue(new HudQuestArena.Signature(s, now).Equals(new HudQuestArena.Signature(s, now + 400)), "cùng giây");
            Assert.IsFalse(new HudQuestArena.Signature(s, now).Equals(new HudQuestArena.Signature(s, now + 1000)), "còn m:ss đổi");
            Assert.IsFalse(new HudQuestArena.Signature(null, now).Equals(new HudQuestArena.Signature(s, now)));
            Assert.IsTrue(new HudQuestArena.Signature(null, now).Equals(new HudQuestArena.Signature(null, now + 5000)));
            ArenaStatus more = P76();
            more.Points = 990;
            Assert.IsFalse(new HudQuestArena.Signature(s, now).Equals(new HudQuestArena.Signature(more, now)));
            // Ngoài phiên: chỉ đổi khi sang ngày (dòng "Phiên kế: hôm nay / ngày mai").
            long closed = Mon20 - 60 * Minute;
            Assert.IsTrue(new HudQuestArena.Signature(s, closed).Equals(new HudQuestArena.Signature(s, closed + 5 * Minute)));
        }

        /// <summary>Lịch trống (giờ mở = giờ đóng = 0): báo chưa có lịch, không "mở lúc 07:00" / "Phiên kế: thứ Năm, 01/01", không nút
        /// Báo danh [Suy luận].</summary>
        [Test]
        public void No_schedule_shows_no_time_and_no_button()
        {
            var s = new ArenaStatus { Bracket = ArenaBracket.Lv101, Points = 1000, DailyNeeded = 3, WeeklyNeeded = 15, OpenMs = 0, CloseMs = 0 };
            long now = Sat20;
            Assert.IsTrue(ArenaTab.NoSchedule(s));
            Assert.AreEqual(ArenaTabState.Closed, ArenaTab.StateOf(s, now));
            Assert.IsFalse(ArenaTab.HasButton(ArenaTab.StateOf(s, now)), "không nút Báo danh");
            Assert.AreEqual("Đấu Trường đóng", ArenaTab.Title(s, now, true));
            Assert.AreEqual("", ArenaTab.RightText(s, now));
            Assert.AreEqual("Chưa có lịch mở Đấu Trường", ArenaTab.BottomText(s, now));
            s.Bracket = ArenaBracket.None;
            Assert.AreEqual("Chưa có lịch mở Đấu Trường", ArenaTab.BottomText(s, now), "dưới cấp cũng vậy");
            s.InQueue = true;
            Assert.IsFalse(ArenaTab.HasButton(ArenaTab.StateOf(s, now)));
            // Chỉ một trong hai bằng 0 vẫn là lịch (không đoán).
            Assert.IsFalse(ArenaTab.NoSchedule(new ArenaStatus { OpenMs = Mon20, CloseMs = 0 }));
        }

        /// <summary>Ngưỡng dài/ngắn của giả lập (bề rộng thân 234; số đo của p76 theo mô hình GlyphLayout).</summary>
        [Test]
        public void Long_or_short_texts_follow_the_emulated_thresholds()
        {
            Assert.IsTrue(ArenaTab.TitleFits(129, 83, 234), "p76: \"Đấu Trường đóng\" + \"mở lúc 20:00\"");
            Assert.IsFalse(ArenaTab.TitleFits(129, 86, 234));
            Assert.IsFalse(ArenaTab.BracketFits(139, 60, 234), "p76: hạng có rồi nên hai bản như nhau");
            Assert.IsTrue(ArenaTab.BracketFits(128, 60, 234));
            Assert.IsTrue(ArenaTab.WeekFits(56, 98, 234));
            Assert.IsFalse(ArenaTab.WeekFits(56, 99, 234));
            Assert.IsFalse(ArenaTab.WeekFits(56, 104, 234), "p76: \"Tuần 13/15\"");
            Assert.IsTrue(ArenaTab.WeekFits(40, 114, 234));
            Assert.IsFalse(ArenaTab.WeekFits(40, 115, 234));
        }

        /// <summary>Giả lập <c>com.g.v.sqek</c> 1.2.0: 3 tab ở 260 / 240 là (30, 55), (89, 48), (141, 93) như p20/p22; 2 tab (30, 75), (109, 72)
        /// như p05; ở 220 tab cuối đổi "Đấu".</summary>
        [Test]
        public void Quest_tab_bar_widths_follow_sqek()
        {
            float[] three = { 35, 22, 73 };
            foreach (float panel in new[] { 260f, 240f })
            {
                (float[] x, float[] w, bool shortLast) = HudQuestSpec.TabBar.Layout(three, 25, panel);
                CollectionAssert.AreEqual(new[] { 30f, 89f, 141f }, x);
                CollectionAssert.AreEqual(new[] { 55f, 48f, 93f }, w);
                Assert.IsFalse(shortLast);
            }
            (float[] x2, float[] w2, bool s2) = HudQuestSpec.TabBar.Layout(new float[] { 35, 22 }, 0, 260);
            CollectionAssert.AreEqual(new[] { 30f, 109f }, x2);
            CollectionAssert.AreEqual(new[] { 75f, 72f }, w2);
            Assert.IsFalse(s2);
            (float[] x3, float[] w3, bool s3) = HudQuestSpec.TabBar.Layout(three, 25, 220);
            Assert.IsTrue(s3);
            CollectionAssert.AreEqual(new[] { 55f, 48f, 48f }, w3);
            CollectionAssert.AreEqual(new[] { 30f, 89f, 141f }, x3);
        }

        [Test]
        public void Match_rows_show_the_shield_of_their_kind()
        {
            Assert.AreEqual("unclassified/ld_kind_free", HudArenaMatchesSpec.Row.KindOf(false, ArenaBracket.None));
            Assert.AreEqual("unclassified/ld_kind_free", HudArenaMatchesSpec.Row.KindOf(false, ArenaBracket.Lv101));
            Assert.AreEqual("unclassified/ld_rank_1", HudArenaMatchesSpec.Row.KindOf(true, ArenaBracket.Lv30));
            Assert.AreEqual("unclassified/ld_rank_4", HudArenaMatchesSpec.Row.KindOf(true, ArenaBracket.Lv151));
            Assert.IsNull(HudArenaMatchesSpec.Row.KindOf(true, ArenaBracket.None), "xếp hạng bậc lạ: không khiên");
            Assert.IsNull(HudArenaMatchesSpec.Row.KindOf(true, (ArenaBracket)5));
        }

        [Test]
        public void Remote_arena_keeps_the_status_and_hands_the_match_to_its_duel()
        {
            var router = new PacketRouter();
            var sent = new List<int>();
            var arena = new RemoteArenaRanked(router, (op, data) =>
            {
                sent.Add(op);
                Assert.IsEmpty(data);
                return true;
            });
            long now = 5_000;
            arena.Now = () => now;
            int changed = 0;
            arena.StatusChanged += _ => changed++;

            Assert.IsTrue(arena.RequestStatus());
            Assert.IsTrue(arena.LeaveQueue());
            Assert.IsTrue(arena.Signup());
            CollectionAssert.AreEqual(new[] { Opcodes.C2S.ArenaStatus, Opcodes.C2S.ArenaLeaveQueue, Opcodes.C2S.ArenaSignup }, sent);

            Assert.IsNull(arena.Status);
            router.Dispatch(new Frame(Opcodes.S2C.ArenaStatus, ArenaRankedMessages.Status(P76())));
            Assert.AreEqual((1, 983u, 5_000L), (changed, arena.Status.Points, arena.Status.ReceivedMs), "giờ nhận = giờ máy lúc đọc (sqa.j)");

            var found = new ArenaMatchFound { Bracket = ArenaBracket.Lv101, Foe = { Id = 1001, Name = "Kiếm Khách", Level = 12 }, FoePoints = 1274, MyPoints = 995 };
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, ArenaRankedMessages.MatchFound(found)));
            Assert.AreEqual(1274u, arena.TakeMatch(1001).FoePoints);
            Assert.IsNull(arena.TakeMatch(1001), "lấy một lần");
            // Gói cũ không theo sang trận khác: DuelStart với người khác quên nó, kể cả khi sau đó gặp lại đúng đối thủ cũ.
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, ArenaRankedMessages.MatchFound(found)));
            Assert.IsNull(arena.TakeMatch(1002), "DuelStart của người khác: khiêu chiến tự do");
            Assert.IsNull(arena.TakeMatch(1001), "đã quên ở DuelStart trước");
            // Rời M29 cũng quên.
            router.Dispatch(new Frame(Opcodes.S2C.ArenaMatchFound, ArenaRankedMessages.MatchFound(found)));
            arena.ForgetMatch();
            Assert.IsNull(arena.TakeMatch(1001), "rời M29: quên");

            arena.Reset();
            Assert.IsNull(arena.Status);
        }

        [Test]
        public void Arena_board_opens_with_only_the_four_arena_tabs()
        {
            var router = new PacketRouter();
            var sent = new List<int>();
            var ranking = new RemoteRanking(router, (op, data) =>
            {
                sent.Add(op);
                return true;
            });
            var opened = new List<int>();
            ranking.ArenaOpened += opened.Add;
            router.Dispatch(new Frame(Opcodes.S2C.RankingTabs, RankingMessages.Tabs(new[]
            {
                new RankingTab { Id = 0, Name = "Cao thủ", Column = "Cấp độ" }, new RankingTab { Id = 3, Name = "Cường hoá", Column = "Tổng cấp" },
            })));
            router.Dispatch(new Frame(Opcodes.S2C.RankingList, RankingMessages.List(new RankingBoard { Tab = 0 })));
            Assert.IsEmpty(opened, "BXH chung (nút cúp) không mở BXH Đấu Trường");

            RankingTab[] arenaTabs =
            {
                new RankingTab { Id = 7, Name = "Đấu 30+", Column = "Điểm" }, new RankingTab { Id = 8, Name = "Đấu 51+", Column = "Điểm" },
                new RankingTab { Id = 9, Name = "Đấu 101+", Column = "Điểm" }, new RankingTab { Id = 10, Name = "Đấu 151+", Column = "Điểm" },
            };
            router.Dispatch(new Frame(Opcodes.S2C.RankingTabs, RankingMessages.Tabs(arenaTabs)));
            Assert.AreEqual(2, ranking.Tabs.Count, "tab chung giữ nguyên");
            Assert.AreEqual(4, ranking.ArenaTabs.Count);
            router.Dispatch(new Frame(Opcodes.S2C.RankingList, RankingMessages.List(new RankingBoard { Tab = 9 })));
            CollectionAssert.AreEqual(new[] { 9 }, opened);
            router.Dispatch(new Frame(Opcodes.S2C.RankingList, RankingMessages.List(new RankingBoard { Tab = 8 })));
            CollectionAssert.AreEqual(new[] { 9 }, opened, "bấm tab sau đó không mở lại");

            var s = new RankingState { Arena = true };
            HudRanking.Apply(s, ranking);
            CollectionAssert.AreEqual(new[] { 7, 8, 9, 10 }, s.Tabs.ConvertAll(t => t.Id));
            s.Arena = false;
            HudRanking.Apply(s, ranking);
            CollectionAssert.AreEqual(new[] { 0, 3 }, s.Tabs.ConvertAll(t => t.Id), "nút cúp: tab chung");
            ranking.Reset();
            s.Tabs = new List<RankingState.RankTab> { new RankingState.RankTab { Id = 9 } };
            HudRanking.Apply(s, ranking);
            Assert.AreEqual(7, s.Tabs.Count, "chưa có tab chung của server: tab của client");
            Assert.IsEmpty(sent);
        }

        /// <summary>Chữ dưới cấp: một dòng khi vừa, không thì ngắt ở khoảng trắng cuối còn vừa, phần còn lại xuống dòng 2.</summary>
        [Test]
        public void Under_level_line_wraps_inside_the_body()
        {
            System.Func<string, float> w = t => t.Length * 8f;
            const string text = "Đạt cấp 30 để báo danh Đấu trường";
            Assert.AreEqual((text, ""), ArenaTab.Wrap(text, w, text.Length * 8f));
            Assert.AreEqual(("Đạt cấp 30 để báo danh", "Đấu trường"), ArenaTab.Wrap(text, w, 200));
            Assert.AreEqual(("Đạt", "cấp 30 để báo danh Đấu trường"), ArenaTab.Wrap(text, w, 30));
            Assert.AreEqual(("Dài", ""), ArenaTab.Wrap("Dài", w, 1), "không có khoảng trắng: để nguyên");
        }

        /// <summary>Hàng tab BXH Đấu Trường mở ở tab thứ tư: cuộn cho tab đó nằm trọn (như p52), ba tab đầu không cuộn.</summary>
        [Test]
        public void Arena_board_scrolls_the_picked_tab_into_view()
        {
            float view = HudRankingSpec.Tabs.width, w = HudRankingSpec.TabW, gap = HudRankingSpec.TabGap;
            float total = 4 * w + 3 * gap;
            Assert.Greater(total, view, "bốn tab rộng hơn hàng");
            Assert.AreEqual(0f, HudChrome.TabScroll(4, 0, w, gap, view));
            Assert.AreEqual(0f, HudChrome.TabScroll(4, 2, w, gap, view), "tab 101+ đã thấy trọn");
            Assert.AreEqual(total - view, HudChrome.TabScroll(4, 3, w, gap, view), 1e-3f, "tab 151+ sát mép phải");
            Assert.AreEqual(0f, HudChrome.TabScroll(2, 1, w, gap, view), "hàng ngắn không cuộn");
        }

        /// <summary>Bảng nhiệm vụ trên một HUD thật: tab "Đấu trường" chỉ ở M29, đủ các trạng thái, nút Báo danh / Rời hàng.</summary>
        [Test]
        public void Quest_panel_shows_the_arena_tab_only_in_M29()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            bool saved = HudPrefs.QuestPanelOpen;
            try
            {
                HudPrefs.QuestPanelOpen = true;
                var root = new GameObject("Hud", typeof(RectTransform));
                root.transform.SetParent(canvas.transform, false);
                var hud = new WorldHud((RectTransform)root.transform, null);
                var calls = new List<string>();
                hud.ArenaSignup += () => calls.Add("signup");
                hud.ArenaLeave += () => calls.Add("leave");
                long now = Sat20 + 9 * Minute;
                hud.State.Arena.Clock = () => now;
                var me = new CharacterRecord { name = "Tôi", level = 124 };

                hud.Show(me, new MapData { id = 1 });
                Transform arenaTab = Find(root.transform, T("quest.hud.tab_arena"));
                Assert.IsFalse(arenaTab.gameObject.activeSelf, "ngoài M29: hai tab");
                hud.Show(me, new MapData { id = ArenaSpec.Map });
                Assert.IsTrue(arenaTab.gameObject.activeSelf);

                arenaTab.GetComponent<Button>().onClick.Invoke();
                Transform body = Find(root.transform, "Arena");
                Assert.IsTrue(body.gameObject.activeSelf);
                Assert.AreEqual(T("arena.ranked.tab.loading_title"), TextOf(body, "Title"));
                Assert.AreEqual(T("common.text.loading"), TextOf(body, "Note"));
                Assert.IsFalse(Find(body, "Button").gameObject.activeSelf);

                hud.State.Arena.Status = new ArenaStatus
                {
                    Bracket = ArenaBracket.Lv101, Points = 1490, Rank = 14, Today = 1, DailyNeeded = 3, Week = 12, WeeklyNeeded = 15, OpenMs = Sat20, CloseMs = Sat20 + 45 * Minute,
                    OpenNow = true,
                };
                hud.ArenaUpdated();
                Assert.AreEqual("còn 36:00", TextOf(body, "Right"));
                Assert.AreEqual("1.490 điểm", TextOf(body, "Points"));
                Assert.IsTrue(Find(body, "Shield 3").gameObject.activeSelf);
                Assert.IsTrue(Find(body, "Pip 0 On").gameObject.activeSelf && Find(body, "Pip 1 Off").gameObject.activeSelf);
                Assert.AreEqual(T("arena.ranked.tab.signup"), TextOf(body, "Label"));
                Find(body, "Button").GetComponent<Button>().onClick.Invoke();

                now += 1_000;
                hud.TickArena();
                Assert.AreEqual("còn 35:59", TextOf(body, "Right"), "đồng hồ tự đếm mỗi khung");

                hud.State.Arena.Status.InQueue = true;
                hud.State.Arena.Status.QueuedSecs = 12;
                hud.State.Arena.Status.ReceivedMs = now - 5_000;
                hud.ArenaUpdated();
                Assert.AreEqual("Tìm đối thủ... 0:17", TextOf(body, "Bottom"));
                Assert.AreEqual(T("arena.ranked.tab.leave"), TextOf(body, "Label"));
                Find(body, "Button").GetComponent<Button>().onClick.Invoke();
                CollectionAssert.AreEqual(new[] { "signup", "leave" }, calls);

                hud.State.Arena.Status.Bracket = ArenaBracket.None;
                hud.ArenaUpdated();
                // Dài hơn thân bảng thì ngắt sang dòng 2 (ArenaTab.Wrap); ghép lại vẫn đủ câu.
                Transform note2 = Find(body, "Note 2");
                string under = TextOf(body, "Note") + (note2.gameObject.activeSelf ? " " + note2.GetComponent<Text>().text : "");
                Assert.AreEqual(Games.Core.Text.L.F("arena.ranked.tab.under_level", ("level", 30)), under);
                Assert.IsFalse(Find(body, "Button").gameObject.activeSelf);
                Assert.IsFalse(Find(body, "Points").gameObject.activeSelf);

                hud.Show(me, new MapData { id = 1 });
                Assert.IsFalse(arenaTab.gameObject.activeSelf);
                Assert.IsFalse(body.gameObject.activeSelf, "rời M29: về tab Chính");
            }
            finally
            {
                HudPrefs.QuestPanelOpen = saved;
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>Trận xếp hạng: hộp VS dựng ngay (không chờ 10 tick), trượt 3 tick, giữ 20; trận thường vẫn chờ.</summary>
        [Test]
        public void Ranked_duel_opens_the_vs_card_at_once()
        {
            var canvas = new GameObject("Canvas", typeof(Canvas), typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var target = new Games.Core.Battle.Rules.BattleTarget { Name = "o0oBaoThano0o", Level = 150, Button = false, Rival = new CharacterRecord { name = "o0oBaoThano0o", level = 150 } };
                var me = new CharacterRecord { name = "tiheo1", level = 124 };
                var ranked = new BattleTransition((RectTransform)canvas.transform, 1068, 500, me, null, target, null, -1, true);
                var plain = new BattleTransition((RectTransform)canvas.transform, 1068, 500, me, null, target, null);
                try
                {
                    Assert.IsNotNull(ranked.Dialog, "dựng ngay lúc vào trận");
                    Assert.AreEqual(0, ranked.Wait);
                    // Tên đủ như p45, không cắt "...".
                    Transform top = Find(ranked.Dialog.Root, "Top Content");
                    Assert.AreEqual("o0oBaoThano0o", TextOf(top, "Name"));
                    Assert.IsNull(plain.Dialog);
                    Assert.AreEqual(Games.Core.Battle.Presentation.BattleVsSpec.ShowAfter, plain.Wait);
                    ranked.Step();
                    Assert.AreEqual(1, ranked.Dialog.Model.Ticks, "bước từ tick đầu");
                    for (int i = 0; i < 2; i++) ranked.Step();
                    Assert.AreEqual(0, ranked.Dialog.Model.Slide, "trượt xong sau 3 tick");
                }
                finally
                {
                    ranked.Dispose();
                    plain.Dispose();
                }
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(canvas);
            }
        }

        /// <summary>
        /// Trận xếp hạng tới lúc cửa sổ HUD đang mở và hộp VS khiêu chiến khác còn trên màn: đóng cửa sổ, bỏ hộp VS cũ không Flee
        /// (Flee lúc đó là bỏ trận xếp hạng), mở hộp VS xếp hạng ngay, không giữ (đồng hồ lượt của server đã chạy).
        /// </summary>
        [Test]
        public void Ranked_duel_closes_windows_and_opens_at_once()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            var host = new GameObject("Host", typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                world.Root.gameObject.SetActive(true);
                world.Enter(offline.bytes);
                var source = new CountingSource();
                world.TestBattleSource = source;

                var free = new DuelStartInfo { Id = 6, Foe = { Id = 1002, Name = "Bình", Level = 40 } };
                world.Attack.OfferDuel(free, false, false);
                Assert.IsNotNull(world.Transition, "hộp VS khiêu chiến tự do");
                BattleTransition first = world.Transition;
                Assert.IsTrue(world.Hud.Open("settings"));
                Assert.IsTrue(world.Hud.WindowOpen);

                var ranked = new DuelStartInfo { Id = 7, Foe = { Id = 1001, Name = "Kiếm Khách", Level = 40 } };
                world.Attack.OfferDuel(ranked, true, true);
                Assert.IsFalse(world.Hud.WindowOpen, "cửa sổ đóng");
                Assert.IsNotNull(world.Transition);
                Assert.AreNotSame(first, world.Transition, "hộp VS xếp hạng thay hộp cũ");
                Assert.IsNull(world.Attack.HeldDuel, "không giữ");
                Assert.AreEqual(0, source.Surrenders, "không Flee");
                Assert.AreEqual(2, source.Challenges, "hộp VS xếp hạng nhận trận ngay");

                world.Attack.OfferDuel(ranked, true, true);
                Assert.AreEqual(2, source.Challenges, "mời lại cùng trận: giữ hộp đang mở");
                world.Attack.DropTransition();
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>
        /// Trận bị kéo vào ở Tàn Sát của Tranh Bá (docs/remake/clan-war-plan.md mục 13): người bị đánh đang mở cửa sổ, đang có hộp VS khiêu
        /// chiến khác thì đóng hết, vào trận ngay không Flee; chưa có nguồn trận thì giữ chờ mở, không Flee.
        /// </summary>
        [Test]
        public void Forced_duel_closes_windows_and_opens_at_once()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            var host = new GameObject("Host", typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                world.Root.gameObject.SetActive(true);
                world.Enter(offline.bytes);
                var source = new CountingSource();
                world.TestBattleSource = source;

                var free = new DuelStartInfo { Id = 6, Foe = { Id = 1002, Name = "Bình", Level = 40 } };
                world.Attack.OfferDuel(free, false, false);
                BattleTransition first = world.Transition;
                Assert.IsNotNull(first);
                Assert.IsTrue(world.Hud.Open("settings"));

                var forced = new DuelStartInfo { Id = 8, Foe = { Id = 1003, Name = "Sát Thủ", Level = 60 } };
                world.Attack.OfferDuel(forced, false, true);
                Assert.IsFalse(world.Hud.WindowOpen, "cửa sổ đóng");
                Assert.IsNotNull(world.Transition);
                Assert.AreNotSame(first, world.Transition, "hộp VS của trận bị kéo vào thay hộp cũ");
                Assert.IsNull(world.Attack.HeldDuel);
                Assert.AreEqual(0, source.Surrenders, "không Flee");
                Assert.AreEqual(2, source.Challenges, "nhận trận ngay");
                world.Attack.DropTransition();

                world.TestBattleSource = null;
                var later = new DuelStartInfo { Id = 9, Foe = { Id = 1004, Name = "Đao Khách", Level = 60 } };
                world.Attack.OfferDuel(later, false, true);
                Assert.AreSame(later, world.Attack.HeldDuel, "chưa có nguồn trận: giữ");
                Assert.AreEqual(0, source.Surrenders);
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(host);
            }
        }

        /// <summary>
        /// Tự động đang chạy mà bị kéo vào trận ở Tàn Sát (docs/remake/clan-war-plan.md mục 9): hộp VS quái tự động vừa mở bị thay thì không
        /// tính là thách đấu hỏng (ba lần hỏng liền là dừng tự động), và hộp VS của trận bị kéo vào được đánh dấu để lúc vào trận máy đánh hộ
        /// ở bước nào của tự động cũng được. Trận xếp hạng thay hộp VS quái vẫn tính hỏng như cũ; khiêu chiến tự do không đánh dấu.
        /// </summary>
        [Test]
        public void Forced_duel_over_a_mob_vs_box_is_not_a_failed_auto_challenge()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            var host = new GameObject("Host", typeof(RectTransform));
            LogAssert.ignoreFailingMessages = true;
            try
            {
                var world = new WorldScreen();
                world.Create(null, host.transform);
                world.Root.gameObject.SetActive(true);
                world.Enter(offline.bytes);
                world.TestBattleSource = new CountingSource();
                IReadOnlyList<MapEntityLayer.MobView> mobs = world.View?.Entities?.Mobs;
                Assume.That(mobs != null && mobs.Count > 0 && mobs[0].Kind != null, "bản đồ chơi thử có quái");
                AutoFarmController farm = world.AutoFarm;
                farm.Begin(new AutoSettings { Mobs = new List<int> { 1 } }, world.View.Map.id, 0);

                farm.Phase = AutoFarmPhase.Challenging;
                world.Attack.OnFight(0);
                Assert.IsNotNull(world.Transition, "hộp VS quái");
                Assert.IsFalse(world.Attack.TransitionForced);
                var forced = new DuelStartInfo { Id = 8, Foe = { Id = 1003, Name = "Sát Thủ", Level = 60 } };
                world.Attack.OfferDuel(forced, false, true);
                Assert.IsTrue(world.Attack.TransitionForced, "hộp VS của trận bị kéo vào");
                Assert.AreEqual((0, AutoFarmPhase.Seeking), (farm.ChallengeFails, farm.Phase), "không tính hỏng, về tìm quái");
                Assert.IsTrue(farm.EnteredBattle(world.Attack.TransitionForced), "vào trận: máy đánh");
                farm.LeftBattle(false, world.AutoNow);
                Assert.IsTrue(farm.EnteredBattle(world.Attack.TransitionForced), "trận bị kéo vào kế tiếp tới lúc còn nhặt đồ: máy vẫn đánh");
                world.Attack.DropTransition();
                Assert.IsFalse(world.Attack.TransitionForced);

                farm.Phase = AutoFarmPhase.Challenging;
                world.Attack.OnFight(0);
                Assert.IsNotNull(world.Transition);
                var ranked = new DuelStartInfo { Id = 7, Foe = { Id = 1001, Name = "Kiếm Khách", Level = 40 } };
                world.Attack.OfferDuel(ranked, true, true);
                Assert.AreEqual((1, AutoFarmPhase.Seeking), (farm.ChallengeFails, farm.Phase), "trận xếp hạng thay hộp VS quái: tính hỏng như cũ");
                Assert.IsFalse(world.Attack.TransitionForced, "xếp hạng không phải trận bị kéo vào");
                world.Attack.DropTransition();

                var free = new DuelStartInfo { Id = 6, Foe = { Id = 1002, Name = "Bình", Level = 40 } };
                world.Attack.OfferDuel(free, false, false);
                Assert.IsNotNull(world.Transition);
                Assert.IsFalse(world.Attack.TransitionForced, "khiêu chiến tự do");
                world.Attack.DropTransition();
            }
            finally
            {
                LogAssert.ignoreFailingMessages = false;
                Object.DestroyImmediate(host);
            }
        }

        sealed class CountingSource : IBattleSource
        {
            public int Challenges, Surrenders;
#pragma warning disable 67
            public event System.Action<Games.Core.Battle.Rules.BattleStart> Started;
            public event System.Action<bool> Turn;
            public event System.Action<Games.Core.Battle.Rules.MoveResult> Moved;
            public event System.Action<string> Rejected;
            public event System.Action TurnLost;
            public event System.Action<string, int> Heard { add { } remove { } }
#pragma warning restore 67
            public void Challenge(Games.Core.Battle.Rules.BattleTarget target, CharacterRecord player) => Challenges++;
            public void Join() { }
            public bool Swap(Games.Core.Match3.Move move) => true;
            public bool UseSkill(int skill) => true;
            public bool UseItem(int slot) => true;
            public void Say(string text) { }
            public void RequestMobMove() { }
            public void Surrender() => Surrenders++;
            public void StopAuto(int first, int second) { }
            public void Tick() { }
            public bool Behind => false;
        }

        static string TextOf(Transform root, string name) => Find(root, name).GetComponent<Text>().text;

        static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t)
                if (Find(c, name) is Transform hit) return hit;
            return null;
        }
    }
}
