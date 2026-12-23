using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.ClanWar;
using Games.Core.Common;
using Games.Core.Social;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Tranh Bá Sứ Quân ở chiến trường M32 (docs/remake/clan-war-plan.md): khung trên bản đồ <c>clanwar-loading</c> (chưa có ClanWarState),
        /// <c>clanwar-open</c> (Chuẩn bị), <c>clanwar-boss</c> (Săn Boss, sứ quân hạng 2), <c>clanwar-slaughter</c> (Tàn Sát, Liên Trảm 3),
        /// <c>clanwar-streak</c> (Liên Trảm 7, đã có điểm thưởng), <c>clanwar-protected</c> (vừa thua, bảo vệ 12 giây), <c>clanwar-over</c>;
        /// cửa sổ xếp hạng <c>clanwar-ranking-boss</c> (sứ quân mình hạng 2, tô sáng), <c>clanwar-ranking-pk</c> (sứ quân mình hạng 3),
        /// <c>clanwar-ranking-loading</c>; menu người chơi <c>clanwar-menu</c> (Tàn Sát, Khiêu chiến sáng), <c>clanwar-menu-boss</c> (Săn Boss,
        /// Khiêu chiến xám); màu tên <c>clanwar-names</c> (người cùng sứ quân xanh, khác sứ quân đỏ). Màn dọc: chạy lại với
        /// <c>CLLT_MOCK_SIZE=1080x2307</c>. <c>clanwar-boss-mob</c>: Đại Thú Vương (quái 49020, hình 102430, cờ boss) tên vàng.
        /// </summary>
        public static readonly string[] ClanWarScreens =
        {
            "clanwar-loading", "clanwar-open", "clanwar-boss", "clanwar-slaughter", "clanwar-streak", "clanwar-protected", "clanwar-over",
            "clanwar-ranking-boss", "clanwar-ranking-pk", "clanwar-ranking-loading", "clanwar-menu", "clanwar-menu-boss", "clanwar-names",
            "clanwar-boss-mob",
        };

        // Chủ Nhật 06/12/2026 20:00 giờ Việt Nam.
        const long ClanWarSun20 = ArenaSat20 + 1440 * ArenaMinute;

        static async Task<bool> ClanWarAt(GameApp app, LocalAuthService auth, string name)
        {
            bool names = name == "clanwar-names", bossMob = name == "clanwar-boss-mob";
            // clanwar-names, clanwar-boss-mob: nhân vật đứng ở nền dưới (y=530) cùng chỗ người chơi giả, Đại Thú Vương.
            await WorldAt(app, auth, names ? "M32+gender=1+tag=3+players=4+pclan=1+y=530" : bossMob ? "M32+gender=1+tag=3+y=530" : "M32+gender=1+tag=3");
            if (names)
            {
                // Người chơi giả tới ở nhịp sau.
                for (int i = 0; i < 20 && Games.Dev.WorldPoses.PlayerCount(app.Get<WorldScreen>()) == 0; i++) await Task.Delay(100);
                if (Games.Dev.WorldPoses.PlayerCount(app.Get<WorldScreen>()) == 0) throw new System.InvalidOperationException("Không có người chơi giả");
            }
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "tiheo1";
            c.level = 124;
            c.element = 2;
            HudState s = hud.State;
            s.Character.Hp = 4856; s.Character.MaxHp = 4856; s.Character.ExpPercent = 93.8f; s.Frame.Ping = 29;
            hud.CloseAll();
            hud.SetQuickRowOpen(true, true);

            long now = ClanWarSun20 + 12 * ArenaMinute + 25_000;
            ClanWarStatus status = ClanWarMockStatus(ClanWarPhase.Boss, now);
            switch (name)
            {
                case "clanwar-loading":
                    status = null;
                    break;
                case "clanwar-open":
                    now = ClanWarSun20 - 4 * ArenaMinute;
                    status = ClanWarMockStatus(ClanWarPhase.Open, now);
                    status.ClanDamage = 0;
                    status.MyDamage = 0;
                    status.ClanBossRank = 0;
                    break;
                case "clanwar-slaughter":
                case "clanwar-streak":
                case "clanwar-protected":
                case "clanwar-menu":
                case "clanwar-names":
                case "clanwar-ranking-pk":
                    now = ClanWarSun20 + 41 * ArenaMinute;
                    status = ClanWarMockStatus(ClanWarPhase.Slaughter, now);
                    if (name == "clanwar-streak") status.Streak = 7;
                    if (name == "clanwar-protected")
                    {
                        status.Streak = 0;
                        status.ProtectedUntilMs = (ulong)(now + 12_000);
                    }
                    break;
                case "clanwar-over":
                    now = ClanWarSun20 + 61 * ArenaMinute;
                    status = ClanWarMockStatus(ClanWarPhase.Over, now);
                    status.Streak = 0;
                    break;
            }
            long clock = now;
            ClanWarPanelState war = s.ClanWar;
            war.Clock = () => clock;
            // Đi qua gói như Online: ClanWarState viết rồi đọc lại; ClanWarBoard đọc rồi gắn sứ quân của mình (mã 1 "SuQuanA", mock tag=3)
            // bằng ClanWarRules.Own như WorldScreen.ApplyClanWar.
            if (status == null) war.Status = null;
            else
            {
                // Giờ server đi gói riêng (ClanWarClock): ghép lại như RemoteClanWar.
                ClanWarStatus read = ClanWarMessages.State(ClanWarMessages.State(status), now);
                read.ServerNowMs = ClanWarMessages.Clock(ClanWarMessages.Clock(status.ServerNowMs));
                war.Status = read;
            }
            (ClanWarBoard boss, ClanWarBoard pk) = ClanWarMessages.Board(ClanWarMessages.Board(ClanWarMockBoss(), ClanWarMockPk()));
            bool loading = name == "clanwar-ranking-loading";
            war.Boards[0] = loading ? null : ClanWarRules.Own(boss, ClanWarMockMine, "SuQuanA");
            war.Boards[1] = loading ? null : ClanWarRules.Own(pk, ClanWarMockMine, "SuQuanA");
            AfterShot.Add(() =>
            {
                war.Clock = () => GameClock.UtcNowMs;
                war.Status = null;
                war.Boards[0] = war.Boards[1] = null;
            });
            screen.ShowClanWarZone(); // hộp khu "Tranh Bá · Khu 3" theo trạng thái giả, như WorldScreen.ApplyClanWar
            AfterShot.Add(screen.ShowClanWarZone);
            hud.Refresh();
            hud.ClanWarUpdated();

            if (bossMob)
            {
                await Task.Delay(100);
                screen.View.Entities.SetServerMobs(new[]
                {
                    new Games.Core.Map.MobInfo
                    {
                        Spawn = 49020, MobId = ClanWarSpec.BossMobId, Name = "Đại Thú Vương", Level = 150, Element = 0, Sprite = 102430, Boss = true,
                        X = 330, Y = 544, State = Games.Core.Map.MobState.Ready,
                    },
                });
            }
            switch (name)
            {
                case "clanwar-ranking-boss":
                case "clanwar-ranking-pk":
                case "clanwar-ranking-loading":
                    hud.OpenClanWarRanking();
                    break;
                case "clanwar-menu":
                case "clanwar-menu-boss":
                {
                    var other = new CharacterRecord { name = "BachHoKiem", level = 118, element = 3 };
                    hud.ShowSelected(other, 7420, 8120);
                    AfterShot.Add(() => hud.ShowSelected(null, 0, 0));
                    hud.OpenPlayerMenu(new PlayerMenuTarget
                    {
                        Id = 1001, Name = other.name, Level = other.level, MapId = ClanWarSpec.Map, MyLevel = c.level,
                    }, null);
                    break;
                }
            }
            return true;
        }

        static ClanWarStatus ClanWarMockStatus(ClanWarPhase phase, long now) => new ClanWarStatus
        {
            Phase = phase,
            PhaseEndMs = (ulong)(phase == ClanWarPhase.Open ? ClanWarSun20 : phase == ClanWarPhase.Boss ? ClanWarSun20 + 30 * ArenaMinute
                : phase == ClanWarPhase.Slaughter ? ClanWarSun20 + 60 * ArenaMinute : ClanWarSun20 + 7 * 1440 * ArenaMinute - 5 * ArenaMinute),
            OpenAtMs = (ulong)(ClanWarSun20 - 5 * ArenaMinute), BossAtMs = (ulong)ClanWarSun20, SlaughterAtMs = (ulong)(ClanWarSun20 + 30 * ArenaMinute),
            EndAtMs = (ulong)(ClanWarSun20 + 60 * ArenaMinute),
            Inside = true, Zone = 3,
            ClanId = ClanWarMockMine, ClanDamage = 12_345_678, MyDamage = 1_234_567, ClanBossRank = 2,
            ClanPoints = 236, MyPoints = 48, ClanPkRank = 3, Streak = 3, Wins = 5, Losses = 1,
            // Giờ server của gói = giờ của ảnh chụp (đồng hồ đứng của khung): lệch giờ 0.
            ServerNowMs = (ulong)now,
        };

        /// <summary>Sứ quân của mình trong mock: mã 1 "SuQuanA" (cùng thẻ sứ quân của <c>tag=N</c> trong <see cref="WorldAt"/>).</summary>
        const ulong ClanWarMockMine = 1;

        static readonly string[] ClanWarMockClans =
        {
            "BachHoDuong", "SuQuanA", "LongTuyen", "ThienHaDeNhat", "DaiViet", "HoangGia", "ThanLong", "PhongVan", "NgocLan", "KimNguu", "TieuDao",
        };

        /// <summary>Bảng Sát Thương Boss (đang diễn ra): 11 sứ quân, sứ quân mình hạng 2 với 12.345.678 như khung.</summary>
        static ClanWarBoard ClanWarMockBoss()
        {
            var b = new ClanWarBoard { Kind = ClanWarBoardKind.Boss, Live = true, MyRank = 2, MyValue = 12_345_678 };
            ulong v = 15_820_400;
            for (int i = 0; i < ClanWarMockClans.Length; i++)
            {
                ulong id = i == 1 ? ClanWarMockMine : (ulong)(100 + i);
                ulong value = i == 1 ? 12_345_678 : v;
                b.Rows.Add(new ClanWarRow { Rank = i + 1, ClanId = id, Name = ClanWarMockClans[i], Flag = i % 8, Value = value });
                v = value * 7 / 10;
            }
            return b;
        }

        /// <summary>Bảng Chiến PK: 6 sứ quân, sứ quân mình hạng 3 với 236 điểm như khung.</summary>
        static ClanWarBoard ClanWarMockPk()
        {
            var b = new ClanWarBoard { Kind = ClanWarBoardKind.Pk, Live = true, MyRank = 3, MyValue = 236 };
            uint[] points = { 412, 380, 236, 154, 90, 12 };
            for (int i = 0; i < points.Length; i++)
            {
                bool mine = i == 2;
                b.Rows.Add(new ClanWarRow
                {
                    Rank = i + 1, ClanId = mine ? ClanWarMockMine : (ulong)(200 + i), Name = mine ? "SuQuanA" : ClanWarMockClans[(i + 2) % ClanWarMockClans.Length],
                    Flag = i % 8, Value = points[i],
                });
            }
            return b;
        }
    }
}
