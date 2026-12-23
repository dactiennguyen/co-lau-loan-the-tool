using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Arena;
using Games.Core.Auth;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Đấu Trường xếp hạng (docs/app/hud-windows.md#tab-đấu), so với ảnh DT5 <c>captures/arena-2026-12-05/</c>: tab "Đấu" của bảng nhiệm vụ
        /// <c>arena-p20</c> (đóng, trước phiên), <c>arena-p22</c> (đang mở), <c>arena-queued</c> (<c>auto/202752.jpg</c>, trong hàng chờ),
        /// <c>arena-p76</c> (đóng, sau phiên), <c>arena-loading</c>, <c>arena-under</c> (dưới cấp 30, đang mở); hộp VS của trận xếp hạng
        /// <c>arena-vs</c> (<c>p45</c>); Danh sách trận có khiên <c>arena-matches</c> (<c>p53</c>); BXH Đấu Trường <c>arena-ranking</c> (<c>p52-bxh151</c>).
        /// Màn dọc: chạy lại với <c>CLLT_MOCK_SIZE=1080x2307</c>.
        /// </summary>
        public static readonly string[] ArenaScreens =
        {
            "arena-p20", "arena-p22", "arena-queued", "arena-p76", "arena-loading", "arena-under", "arena-vs", "arena-vs-title", "arena-matches", "arena-ranking",
        };

        // Thứ Bảy 05/12/2026 20:00 giờ Việt Nam; phiên 45 phút.
        const long ArenaSat20 = 1796475600000, ArenaMinute = 60_000;

        static ArenaStatus ArenaP22() => new ArenaStatus
        {
            Bracket = ArenaBracket.Lv101, Points = 1000, Rank = 1, Today = 0, DailyNeeded = 3, Week = 7, WeeklyNeeded = 15, OpenMs = ArenaSat20,
            CloseMs = ArenaSat20 + 45 * ArenaMinute,
        };

        static async Task<bool> ArenaAt(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M29+gender=1");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "tiheo1";
            c.level = 124;
            c.element = 2;
            HudState s = hud.State;
            s.Character.Hp = 4856; s.Character.MaxHp = 4856; s.Character.ExpPercent = 93.8f; s.Frame.Ping = 29;
            s.Quest.Title = "Lôi Đài Quan"; s.Quest.Goal = "";
            hud.CloseAll();
            hud.SetQuickRowOpen(true, true);

            long now = ArenaSat20;
            ArenaStatus status = null;
            switch (name)
            {
                case "arena-p20":
                    status = ArenaP22();
                    now = ArenaSat20 - 2 * ArenaMinute;
                    break;
                case "arena-p22":
                case "arena-vs":
                case "arena-vs-title":
                    status = ArenaP22();
                    now = ArenaSat20 + 9 * ArenaMinute + 14_000; // "còn 35:46"
                    break;
                case "arena-queued":
                    now = ArenaSat20 + 27 * ArenaMinute + 52_000; // auto/202752.jpg: "còn 17:08", "Tìm đối thủ... 0:08"
                    status = new ArenaStatus
                    {
                        InQueue = true, QueuedSecs = 0, ReceivedMs = now - 8_000, OpenNow = true, Bracket = ArenaBracket.Lv101, Points = 1490, Rank = 14, Today = 3, DailyNeeded = 3,
                        Week = 12, WeeklyNeeded = 15, OpenMs = ArenaSat20, CloseMs = ArenaSat20 + 45 * ArenaMinute,
                    };
                    break;
                case "arena-p76":
                    now = ArenaSat20 + 46 * ArenaMinute;
                    status = new ArenaStatus
                    {
                        Bracket = ArenaBracket.Lv101, Points = 983, Rank = 16, Today = 6, DailyNeeded = 3, Week = 13, WeeklyNeeded = 15, OpenMs = ArenaSat20 + 2 * 1440 * ArenaMinute,
                        CloseMs = ArenaSat20 + 2 * 1440 * ArenaMinute + 45 * ArenaMinute,
                    };
                    break;
                case "arena-under":
                    status = ArenaP22();
                    status.Bracket = ArenaBracket.None;
                    status.Rank = 0;
                    status.Points = 0;
                    now = ArenaSat20 + 9 * ArenaMinute + 14_000;
                    break;
                case "arena-matches":
                case "arena-ranking":
                    now = ArenaSat20 + 30 * ArenaMinute + 55_000; // p53 "còn 14:05"
                    status = new ArenaStatus
                    {
                        Bracket = ArenaBracket.Lv101, Points = 983, Rank = 16, Today = 3, DailyNeeded = 3, Week = 13, WeeklyNeeded = 15, OpenMs = ArenaSat20,
                        CloseMs = ArenaSat20 + 45 * ArenaMinute,
                    };
                    break;
            }
            long clock = now;
            s.Arena.Clock = () => clock;
            s.Arena.Status = status;
            AfterShot.Add(() => s.Arena.Clock = () => GameClock.UtcNowMs);
            hud.Refresh();
            ClickDeep(screen.Root, Games.Core.Text.L.T("quest.hud.tab_arena"));
            hud.ArenaUpdated();

            if (name == "arena-matches") hud.ArenaMatchesListed(true, ArenaMockMatches);
            else if (name == "arena-ranking") ArenaMockRanking(hud);
            else if (name == "arena-vs" || name == "arena-vs-title") ArenaMockVs(app, screen, hud, name == "arena-vs-title");
            return true;
        }

        /// <summary>Sáu dòng của ảnh <c>p53</c>: khiên theo bậc của trận (cấp 50 bậc 1, 62–96 bậc 2, 104–115 bậc 3).</summary>
        static readonly ArenaMatch[] ArenaMockMatches =
        {
            new ArenaMatch { Id = 1, AId = 11, AName = "toppk5x", ALevel = 50, BId = 12, BName = "AaaEmRa", BLevel = 50, Seconds = 402, Ranked = true, Bracket = ArenaBracket.Lv30 },
            new ArenaMatch { Id = 2, AId = 13, AName = "Babyciu9xyz", ALevel = 62, BId = 14, BName = "DiepPham", BLevel = 69, Seconds = 142, Ranked = true, Bracket = ArenaBracket.Lv51 },
            new ArenaMatch { Id = 3, AId = 15, AName = "Tieubaoanh", ALevel = 114, BId = 16, BName = "BachY", BLevel = 104, Seconds = 122, Ranked = true, Bracket = ArenaBracket.Lv101 },
            new ArenaMatch { Id = 4, AId = 17, AName = "SauVoLe", ALevel = 92, BId = 18, BName = "Ngapoke", BLevel = 96, Seconds = 82, Ranked = true, Bracket = ArenaBracket.Lv51 },
            new ArenaMatch { Id = 5, AId = 19, AName = "Chanzz", ALevel = 115, BId = 20, BName = "BeKhoeBeTuoi", BLevel = 103, Seconds = 72, Ranked = true, Bracket = ArenaBracket.Lv101 },
            new ArenaMatch { Id = 6, AId = 21, AName = "HACKVC", ALevel = 94, BId = 22, BName = "DepZaiKhoaito", BLevel = 92, Seconds = 62, Ranked = true, Bracket = ArenaBracket.Lv51 },
            new ArenaMatch { Id = 7, AId = 23, AName = "NguoiChoiA", ALevel = 60, BId = 24, BName = "NguoiChoiB", BLevel = 61, Seconds = 30 },
        };

        /// <summary>BXH Đấu Trường như <c>p52-bxh151</c>: bốn tab 7–10, tab "Đấu 151+" ba dòng, chưa có tên mình.</summary>
        static void ArenaMockRanking(WorldHud hud)
        {
            RankingState r = hud.State.Ranking;
            r.Arena = true;
            r.Tabs = new List<RankingState.RankTab>
            {
                new RankingState.RankTab { Id = 7, Name = "Đấu 30+", Column = "Điểm" }, new RankingState.RankTab { Id = 8, Name = "Đấu 51+", Column = "Điểm" },
                new RankingState.RankTab { Id = 9, Name = "Đấu 101+", Column = "Điểm" }, new RankingState.RankTab { Id = 10, Name = "Đấu 151+", Column = "Điểm" },
            };
            r.Lists = new List<RankingState.RankList>();
            for (int i = 0; i < 4; i++) r.Lists.Add(new RankingState.RankList());
            RankingState.RankList top = r.Lists[3];
            top.Rows.Add(new RankingState.RankRow { Rank = 1, Id = 1, Name = "ToiDaiDot", Value = 1012, ReachedAt = ArenaSat20 + 26 * ArenaMinute });
            top.Rows.Add(new RankingState.RankRow { Rank = 2, Id = 2, Name = "BimBim", Value = 988, ReachedAt = ArenaSat20 - 3 * 1440 * ArenaMinute + 9 * ArenaMinute });
            top.Rows.Add(new RankingState.RankRow { Rank = 3, Id = 3, Name = "Tester", Value = 988, ReachedAt = ArenaSat20 + 26 * ArenaMinute });
            hud.OpenArenaRanking(10);
            AfterShot.Add(() =>
            {
                r.Arena = false;
                r.Tabs = RankingState.DefaultTabs();
                r.TabIndex = 0;
            });
        }

        /// <summary>Hộp VS của trận xếp hạng (<c>p45</c>: đối thủ "o0oBaoThano0o" cấp 150 ở tấm trên, mình ở tấm dưới, HUD vẫn hiện, tên đủ)
        /// sau 5 tick (đã trượt xong).</summary>
        static void ArenaMockVs(GameApp app, WorldScreen screen, WorldHud hud, bool titles = false)
        {
            CharacterRecord foe = BattlePoses.Rival();
            foe.name = "o0oBaoThano0o";
            foe.level = 150;
            // arena-vs-title: dòng 3 là tên danh hiệu đang đeo (giao thức 13, docs/app/hud-windows.md): đối thủ 723, mình 726.
            if (titles)
            {
                foe.title = 723;
                app.Character.title = 726;
            }
            var target = new BattleTarget { MobId = "duel1", Name = foe.name, Level = foe.level, Element = foe.element, Button = false, Rival = foe };
            // HUD vẫn hiện, tên đủ như p45 (WorldAttack.StartTransition với immediate).
            (int w, int h) = StageSize.Current();
            var vs = new VsDialogView(screen.Root, w, h, app.Character, app.CharacterOptions, target, fullNames: true);
            for (int i = 0; i < 5; i++) vs.Step();
            vs.Present();
            AfterShot.Add(vs.Destroy);
        }
    }
}
