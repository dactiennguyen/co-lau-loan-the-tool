using System;
using System.Linq;
using Games.Core.Battle.Rules;
using Games.Core.Lucky;
using Games.Core.Trials;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Cửa sổ Thập Nhị Ải ở từng trạng thái (hud-trials…, trang của tầng n: hud-trials-floor-n), khung tuyệt chiêu trong trận (battle-trial:0…4), phòng và sứ quân của từng tầng (battle-tower:1…12): game-server/docs/rules/trials.md.</summary>
        sealed class MockTrials : ITrialsHandler
        {
            public bool Waiting => false;
            public void Refresh() { }
            public string Start() => "";
            public string Enter() => "";
            public string Pick(int offer, int drop) => "";
            public string Camp(bool risk) => "";
            public string GiveUp() => "";
            public string Continue(int kim) => "";
            public string Claim() => "";
        }

        /// <summary>Chiêu của 12 tầng như [trials] của world.toml: Kiếm 0, Tim 1, Âm dương 2, Đào 3, Giọt nước 4, Sao 5, Vàng 6.</summary>
        static readonly (string boss, (string blow, int percent, int guard, int counter, TrialTrick trick, int value)[] blows)[] Bosses =
        {
            ("Ngô Nhật Khánh", new[] { ("Lăng Vân Kiếm", 50, 2, 5, TrialTrick.Opening, 2) }),
            ("Kiều Thuận", new[] { ("Hồi Xuân", 35, 1, 4, TrialTrick.Heal, 8) }),
            ("Kiều Công Hãn", new[] { ("Loạn Tiễn", 55, 3, 5, TrialTrick.Volley, 6) }),
            ("Nguyễn Thủ Tiệp", new[] { ("Thiết Thuẫn", 55, 2, 6, TrialTrick.Ward, 50) }),
            ("Nguyễn Khoan", new[] { ("Hiệu Triệu", 55, 1, 5, TrialTrick.Rally, 25) }),
            ("Lý Khuê", new[] { ("Hấp Tinh", 55, 3, 4, TrialTrick.Sap, 20) }),
            ("Phạm Bạch Hổ", new[] { ("Bạch Hổ Đoạt Phách", 40, 1, 6, TrialTrick.Steal, 10) }),
            ("Nguyễn Siêu", new[] { ("Hỏa Lôi Đạn", 75, TrialGem.Zone, 6, TrialTrick.Cannon, 2) }),
            ("Trần Lãm", new[] { ("Thủy Triều", 55, 1, 4, TrialTrick.Tide, 1) }),
            ("Lữ Đường", new[] { ("Biến Trận", 95, TrialGem.Half, TrialGem.Outside, TrialTrick.Shift, 8) }),
            ("Đỗ Cảnh Thạc", new[] { ("Phá Thành Trảm", 75, 2, TrialGem.Bricks, TrialTrick.Wall, 60) }),
            ("Ngô Xương Xí", new[] { ("Vương Kiếm", 65, 2, 5, TrialTrick.Decree, 8), ("Thiên Uy", 65, TrialGem.Zone, 6, TrialTrick.Cannon, 2), ("Định Quốc", 75, 1, 4, TrialTrick.Tide, 1) }),
        };

        const int KingFury = 35, HighFury = 30;

        static int CounterNeed(int floor, TrialTrick t, int value)
        {
            int need = floor == Bosses.Length ? 10 : 6;
            return t == TrialTrick.Wall ? 4 : t == TrialTrick.Shift ? 12 : t == TrialTrick.Opening ? need - value : t == TrialTrick.Tide ? need - 2 : need;
        }

        static int GuardNeed(TrialTrick t, int value) => t == TrialTrick.Shift ? value : t == TrialTrick.Tide ? 5 : 7;

        static TrialGate Gate(int floor)
        {
            var b = Bosses[floor - 1];
            var w = new Games.Core.Net.PacketWriter().Str(b.boss).U32((uint)(103000 + 10 * (floor - 1))).U8(1).U32(20).U8((byte)(floor == Bosses.Length ? KingFury : floor > 6 ? HighFury : 0)).U8(4).U8((byte)b.blows.Length);
            foreach (var x in b.blows)
                w.Str(x.blow).U8((byte)x.percent).U8((byte)x.guard).U8((byte)x.counter).U8(0).U8((byte)x.guard).U8((byte)x.counter).U8((byte)x.trick).U8((byte)x.value).U8((byte)GuardNeed(x.trick, x.value)).U8((byte)CounterNeed(floor, x.trick, x.value));
            return new TrialGate(new Games.Core.Net.PacketReader(w.ToArray()));
        }

        static LuckyCard Stone(int level, uint n) => new LuckyCard((uint)(410 + level), "Đá cấp " + level, n, true);

        static LuckyCard Potion(uint item, string name) => new LuckyCard(item, name, 1, true);

        static TrialGift Gift(int gate, params (LuckyCard item, int min, int share)[] picks) =>
            new TrialGift(gate, Array.ConvertAll(picks, p => new TrialPick(p.item, p.min, p.share)));

        static TrialInfo MockRun(TrialState state)
        {
            TrialCard C(int id, int level = 1) => new TrialCard(id, level);
            int cleared = state == TrialState.None || state == TrialState.Ready ? 0 : state == TrialState.Won ? Bosses.Length : 3;
            var got = new[]
            {
                new TrialGot(1, Potion(9, "Kim Thạch")), new TrialGot(2, Stone(5, 2)), new TrialGot(3, Potion(910, "Búa Đục Lỗ")), new TrialGot(4, Stone(5, 3)),
                new TrialGot(5, Potion(35, "Bùa bảo vệ sơ cấp")), new TrialGot(6, Stone(6, 1)), new TrialGot(7, Potion(912, "Đá Tăng Sao")), new TrialGot(8, Stone(7, 1)),
                new TrialGot(9, Potion(36, "Bùa bảo vệ trung cấp")), new TrialGot(10, Stone(7, 2)), new TrialGot(11, Potion(717, "Khai Linh Đan")), new TrialGot(12, Stone(8, 1)),
            };
            return new TrialInfo
            {
                Open = true, State = state, Hp = state == TrialState.Fallen ? 0 : cleared == 0 ? 1000 : 640, Cleared = cleared,
                MobHp = state == TrialState.Fallen ? 430 : 1000, Continues = 2, Got = got[..(state == TrialState.Lost ? cleared - 1 : cleared)],
                Hand = cleared == 0 ? new TrialCard[0] : new[] { C(TrialCards.Riposte, 2), C(TrialCards.Vigor), C(TrialCards.Nourish, 3) },
                Offer = state == TrialState.Cards ? new[] { C(TrialCards.Blaze), C(TrialCards.Vigor, 2), C(TrialCards.Seize) } : new TrialCard[0],
                HandMax = 3, CampHeal = 30, RiskPercent = 25, OpenPercent = 100, Camps = new[] { 3, 6, 9 },
                Gates = Enumerable.Range(1, Bosses.Length).Select(Gate).ToArray(),
                Cards = new[]
                {
                    new TrialCardRule(1, 20, 30, 40, 0), new TrialCardRule(2, 20, 30, 40, 0), new TrialCardRule(3, 15, 23, 30, 0), new TrialCardRule(4, 40, 60, 80, 40),
                    new TrialCardRule(5, 30, 45, 60, 0), new TrialCardRule(6, 1, 2, 3, 0), new TrialCardRule(7, 30, 45, 60, 0), new TrialCardRule(8, 3, 5, 6, 0),
                    new TrialCardRule(9, 40, 60, 80, 15), new TrialCardRule(10, 3, 5, 6, 10), new TrialCardRule(11, 12, 18, 24, 0), new TrialCardRule(12, 30, 45, 60, 0),
                },
                CardEvery = 2, SpinPercent = 30,
                Replays = 1, DayLeft = 39572, ReceivedMs = GameClock.UtcNowMs,
                Gifts = new[]
                {
                    Gift(1, (Stone(5, 1), 1, 6000), (Potion(9, "Kim Thạch"), 1, 2000), (Potion(10, "Huyết Thạch"), 1, 2000)),
                    Gift(2, (Stone(5, 2), 2, 6000), (Potion(717, "Khai Linh Đan"), 1, 4000)),
                    Gift(3, (Stone(5, 2), 2, 6000), (Potion(910, "Búa Đục Lỗ"), 1, 4000)),
                    Gift(4, (Stone(5, 3), 3, 5000), (new LuckyCard(9, "Kim Thạch", 2, true), 2, 2500), (new LuckyCard(10, "Huyết Thạch", 2, true), 2, 2500)),
                    Gift(5, (Stone(5, 3), 3, 5000), (Potion(717, "Khai Linh Đan"), 1, 3000), (Potion(35, "Bùa bảo vệ sơ cấp"), 1, 2000)),
                    Gift(6, (Stone(6, 1), 1, 5000), (Potion(910, "Búa Đục Lỗ"), 1, 3000), (Potion(912, "Đá Tăng Sao"), 1, 2000)),
                    Gift(7, (Stone(6, 1), 1, 5000), (new LuckyCard(9, "Kim Thạch", 3, true), 3, 2500), (new LuckyCard(10, "Huyết Thạch", 3, true), 3, 2500)),
                    Gift(8, (Stone(7, 1), 1, 5000), (Potion(912, "Đá Tăng Sao"), 1, 3000), (Potion(717, "Khai Linh Đan"), 1, 2000)),
                    Gift(9, (Stone(7, 1), 1, 5000), (Potion(36, "Bùa bảo vệ trung cấp"), 1, 5000)),
                    Gift(10, (Stone(7, 2), 2, 6000), (Potion(912, "Đá Tăng Sao"), 1, 4000)),
                    Gift(11, (Stone(7, 2), 2, 6000), (Potion(717, "Khai Linh Đan"), 1, 4000)),
                    TopGift,
                },
            };
        }

        /// <summary>Tầng 12 là tầng nhiều món nhất.</summary>
        static TrialGift TopGift => Gift(12, (Stone(8, 1), 1, 4500), (new LuckyCard(912, "Đá Tăng Sao", 3, true), 3, 2500), (new LuckyCard(919, "Bình Kinh Nghiệm Nhỏ", 2, true), 2, 2000), (Potion(37, "Bùa bảo vệ cao cấp"), 1, 1000));

        /// <summary>Lùi đồng hồ đứng yên của lần chụp: hiệu ứng vừa bắt đầu được vẽ như ở giây đó.</summary>
        static void Later(WorldHud hud, float seconds)
        {
            GameClock.Freeze(GameClock.UnscaledTimeAsDouble + seconds);
            hud.TrialsUpdated();
        }

        /// <summary>Trả null: cửa sổ đã mở ở đây. "hud-trials-move-deal=300", "…-take=300", "…-up=300", "…-hit=300": động tác của thẻ ở mili giây đó.</summary>
        static string MockTrialsWindow(WorldHud hud, string part)
        {
            float at = 10;
            if (part.StartsWith("trials-move-"))
            {
                string[] move = part.Substring("trials-move-".Length).Split('=');
                at = int.Parse(move[1]) / 1000f;
                part = move[0] switch { "take" => "trials-take", "up" => "trials-take-up", "hit" => "trials-spin-hit", _ => "trials-cards" };
            }
            ITrialsHandler before = hud.TrialsHandler;
            hud.TrialsHandler = new MockTrials();
            AfterShot.Add(() =>
            {
                hud.TrialsHandler = before;
                hud.State.Trials.Info = null;
            });
            if (part.StartsWith("trials-spin") || part == "trials-next" || part == "trials-hand" || part == "trials-king" || part == "trials-camp")
            {
                // Cửa sổ dùng chung giữa các màn: về lúc chưa leo thì lần mở kế mới là vừa qua tầng và diễn lần quay.
                hud.State.Trials.Info = MockRun(TrialState.None);
                hud.Open("trials");
            }
            hud.State.Trials.Info = MockRun(part switch
            {
                "trials-ready" => TrialState.Ready,
                "trials-floor" => TrialState.Ready,
                "trials-high" => TrialState.Ready,
                "trials-next" or "trials-hand" or "trials-king" => TrialState.Ready,
                "trials-floor-1" or "trials-floor-7" or "trials-floor-8" or "trials-floor-9" or "trials-floor-10" or "trials-floor-11" => TrialState.Ready,
                "trials-onward" => TrialState.Cards,
                "trials-cards" => TrialState.Cards,
                "trials-cards2" => TrialState.Cards,
                "trials-drop" => TrialState.Cards,
                "trials-take" => TrialState.Cards,
                "trials-take-up" => TrialState.Cards,
                "trials-spin" => TrialState.Cards,
                "trials-spin-hit" => TrialState.Cards,
                "trials-spin-miss" => TrialState.Cards,
                "trials-camp" => TrialState.Camp,
                "trials-lost" => TrialState.Lost,
                "trials-won" => TrialState.Won,
                "trials-claimed" => TrialState.Won,
                "trials-fallen" => TrialState.Fallen,
                _ => TrialState.None,
            });
            TrialInfo info = hud.State.Trials.Info;
            info.Claimed = part == "trials-claimed";
            if (part == "trials-next" || part == "trials-hand" || part == "trials-king")
            {
                info.Cleared = part == "trials-king" ? 11 : 6;
                info.Hand = MockRun(TrialState.Camp).Hand;
                info.Got = MockRun(TrialState.Won).Got.Take(info.Cleared).ToArray();
                (info.Hp, info.Spin) = (640, null);
            }
            if (part == "trials-cards2") info.Offer = new[] { new TrialCard(TrialCards.BloodShield, 1), new TrialCard(TrialCards.FireBoard, 1), new TrialCard(TrialCards.Thrift, 1) };
            if (part.StartsWith("trials-spin")) info.Spin = new TrialSpin(info.Hand[part == "trials-spin-miss" ? 1 : 0], part != "trials-spin-miss");
            hud.Open("trials");
            if (part == "trials-spin-hit" || part == "trials-spin-miss") ClickDeep(hud.Windows.CurrentRoot, "Bỏ qua");
            if (part.StartsWith("trials-cards") || part == "trials-drop" || part.StartsWith("trials-take")) ClickDeep(hud.Windows.CurrentRoot, "Tiếp tục");
            if (part == "trials-next" || part == "trials-hand" || part == "trials-king" || part == "trials-camp") ClickDeep(hud.Windows.CurrentRoot, "Tiếp tục");
            if (part == "trials-hand") ClickDeep(hud.Windows.CurrentRoot, "Hand Row");
            if (part == "trials-drop" || part.StartsWith("trials-take")) Later(hud, 10); // chia xong ba lá mới chọn được
            if (part == "trials-drop") ClickDeep(hud.Windows.CurrentRoot, "Tile 0");
            if (part == "trials-take")
            {
                info.Hand = info.Hand.Take(2).ToArray();
                ClickDeep(hud.Windows.CurrentRoot, "Tile 0");
            }
            if (part == "trials-take-up") ClickDeep(hud.Windows.CurrentRoot, "Tile 1");
            if (part == "trials-spin") at = 0.5f;
            if (part.StartsWith("trials-cards") || part.StartsWith("trials-take") || part.StartsWith("trials-spin")) Later(hud, at);
            if (part == "trials-floor") ClickFloor(hud, 4);
            if (part == "trials-high") ClickFloor(hud, 12);
            if (int.TryParse(part.Substring(part.LastIndexOf('-') + 1), out int floor)) ClickFloor(hud, floor);
            if (part == "trials-guide") ClickDeep(hud.Windows.CurrentRoot, "Hướng dẫn");
            return null;
        }

        static void ClickFloor(WorldHud hud, int floor) =>
            hud.Windows.CurrentRoot.GetComponentsInChildren<UnityEngine.UI.Button>().First(b => b.name == "Floor Help" && b.transform.parent.name == "Floor " + (floor - 1)).onClick.Invoke();

        /// <summary>0 đang tụ, 1 sắp ra đòn, 2 vừa Phản, 3 lấy sức, 4 vừa trúng đòn, 5 đang ra đòn, 6 vừa nổi giận.</summary>
        static TrialCharge MockCharge(int at) => new TrialCharge
        {
            Charging = at < 2 || at > 4, Raging = at == 6, Stunned = at == 2, Double = at == 2, OpenPercent = 100,
            Event = at == 2 ? TrialEvent.Countered : at == 3 ? TrialEvent.Riposte : at == 4 ? TrialEvent.Hit : at == 6 ? TrialEvent.Fury : TrialEvent.None,
            Floor = 11, Blow = "Phá Thành Trảm", Percent = 75, Trick = TrialTrick.Wall, Value = 60, Zone = at == 0 ? 0x3c00000000UL : 0x2400000000UL, Left = at == 0 ? 4 : 1, Total = 4, Rest = at == 3 || at == 4 ? 2 : 0,
            Shield = at == 0 ? 12345 : 0, GuardKind = 2, GuardHave = at == 0 ? 0 : 5, GuardNeed = 7, CounterKind = TrialGem.Bricks, CounterHave = at == 0 ? 0 : 2, CounterNeed = 4,
            Hand = MockRun(TrialState.Camp).Hand,
        };

        static BattleTarget Boss(int floor) => new BattleTarget { MobId = "spawn0", Name = Bosses[floor - 1].boss, Level = 100, Sprite = 103000 + 10 * (floor - 1), Element = 1 };

        static BattleScreen TrialScreen(GameApp app, int stageWidth, int floor, TrialCharge first)
        {
            app.Get<BattleScreen>().AutoAssist = () => (true, null);
            AfterShot.Add(() => app.Get<BattleScreen>().AutoAssist = null);
            BattleScreen s = BattlePoses.Open(app, BattleSeed, stageWidth, Boss(floor), Games.Core.Battle.Presentation.BattleLayoutSpec.BoardScaleDefault, trial: first);
            Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput), "input");
            BattlePoses.Step(s, 40);
            return s;
        }

        static void MockTrialBattle(GameApp app, int stageWidth, int at)
        {
            BattleScreen s = TrialScreen(app, stageWidth, 11, MockCharge(0));
            s.Controller.Start.Trial = MockCharge(at);
            if (at == 5) s.Stage.Boss.Strike(MockCharge(1));
            BattlePoses.Step(s, 1);
            BattlePoses.Step(s, 15); // băng chữ đã mở hết
        }

        /// <summary>Tầng <paramref name="floor"/> lúc sứ quân đang tụ chiêu đầu của mình.</summary>
        static void MockTower(GameApp app, int stageWidth, int floor)
        {
            var b = Bosses[floor - 1].blows[0];
            ulong zone = b.trick == TrialTrick.Cannon ? 0x1818181818181818 : b.trick == TrialTrick.Tide ? 0xffffff0000000000 : b.trick == TrialTrick.Shift ? 0x0f0f0f0f0f0f0f0f : b.trick == TrialTrick.Wall ? 0x24180000UL << 8 : b.trick == TrialTrick.Steal ? 0x060600000000UL : 0;
            int need = CounterNeed(floor, b.trick, b.value);
            TrialScreen(app, stageWidth, floor, new TrialCharge
            {
                Floor = floor, Charging = true, OpenPercent = 100, Blow = b.blow, Percent = b.percent, Trick = b.trick, Value = b.value, Zone = zone, Stolen = b.trick == TrialTrick.Steal ? 20 : 0,
                Left = 3, Total = 4, GuardKind = b.guard, GuardHave = 2, GuardNeed = GuardNeed(b.trick, b.value), CounterKind = b.counter, CounterHave = need / 2, CounterNeed = need,
            });
        }
    }
}
