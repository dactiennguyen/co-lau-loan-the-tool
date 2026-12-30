using System;
using Games.Core.Battle.Rules;
using Games.Core.Trials;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Cửa sổ Thập Nhị Ải ở từng trạng thái (hud-trials…), khung tuyệt chiêu trong trận (battle-trial:0…4): docs/remake/thap-nhi-ai-plan.md.</summary>
        sealed class MockTrials : ITrialsHandler
        {
            public bool Waiting => false;
            public string Start() => "";
            public string Enter() => "";
            public string Pick(int offer, int drop) => "";
            public string Camp(bool risk) => "";
            public string GiveUp() => "";
            public void Climb(bool on) { }
        }

        static TrialGate Gate(string name, string blow, int percent, int guard, int counter, int guard2 = -1, int counter2 = -1) =>
            new TrialGate(new Games.Core.Net.PacketReader(new Games.Core.Net.PacketWriter().Str(name).U32(101060).U8(1).Str(blow).U8(percent).U8(guard).U8(counter)
                .U8(guard2 < 0 ? 0 : 2).U8(Math.Max(0, guard2)).U8(Math.Max(0, counter2)).ToArray()));

        static TrialInfo MockRun(TrialState state)
        {
            TrialCard C(int id, int level = 1) => new TrialCard(id, level);
            int cleared = state == TrialState.None || state == TrialState.Ready ? 0 : state == TrialState.Won ? 6 : 3;
            return new TrialInfo
            {
                Open = true, State = state, Hp = cleared == 0 ? 1000 : 640, Cleared = cleared,
                Hand = cleared == 0 ? new TrialCard[0] : new[] { C(TrialCards.Nourish, 2), C(TrialCards.Vigor), C(TrialCards.Breaker) },
                Offer = state == TrialState.Cards ? new[] { C(TrialCards.FireAttack), C(TrialCards.LastStand), C(TrialCards.Vigor, 2) } : new TrialCard[0],
                HandMax = 3, CampHeal = 30, RiskPercent = 25, ChargeTurns = 4, GuardNeed = 7, CounterNeed = 6, OpenPercent = 100, Camps = new[] { 3 },
                Gates = new[]
                {
                    Gate("Kiều Công Hãn", "Loạn Tiễn", 55, 3, 5), Gate("Lữ Đường", "Biến Trận", 55, 2, 5, 1, 4), Gate("Đỗ Cảnh Thạc", "Phá Thành Trảm", 65, 2, 6),
                    Gate("Kiều Công Hãn", "Loạn Tiễn", 60, 3, 5), Gate("Lữ Đường", "Biến Trận", 60, 2, 5, 1, 4), Gate("Đỗ Cảnh Thạc", "Phá Thành Trảm", 70, 2, 6),
                },
                Cards = new[]
                {
                    new TrialCardRule(1, 25, 37, 0), new TrialCardRule(2, 20, 30, 0), new TrialCardRule(3, 25, 37, 0), new TrialCardRule(4, 50, 75, 30),
                    new TrialCardRule(5, 50, 75, 0), new TrialCardRule(6, 50, 75, 0),
                },
            };
        }

        /// <summary>Trả null: cửa sổ đã mở ở đây.</summary>
        static string MockTrialsWindow(WorldHud hud, string part)
        {
            ITrialsHandler before = hud.TrialsHandler;
            hud.TrialsHandler = new MockTrials();
            AfterShot.Add(() =>
            {
                hud.TrialsHandler = before;
                hud.State.Trials.Info = null;
            });
            hud.State.Trials.Info = MockRun(part switch
            {
                "trials-ready" => TrialState.Ready,
                "trials-cards" => TrialState.Cards,
                "trials-drop" => TrialState.Cards,
                "trials-camp" => TrialState.Camp,
                "trials-lost" => TrialState.Lost,
                "trials-won" => TrialState.Won,
                _ => TrialState.None,
            });
            hud.Open("trials");
            if (part == "trials-drop") ClickDeep(hud.Windows.CurrentRoot, "Tile 0");
            return null;
        }

        /// <summary>0 đang tụ, 1 sắp ra đòn, 2 vừa Phản, 3 lấy sức, 4 vừa trúng đòn.</summary>
        static TrialCharge MockCharge(int at) => new TrialCharge
        {
            Charging = at < 2, Stunned = at == 2, Double = at == 2,
            Event = at == 2 ? TrialEvent.Countered : at == 4 ? TrialEvent.Hit : TrialEvent.None,
            Blow = "Phá Thành Trảm", Percent = 65, Left = at == 0 ? 4 : 1, Total = 4, Rest = at >= 3 ? 2 : 0,
            GuardKind = 2, GuardHave = at == 0 ? 0 : 5, GuardNeed = 7, CounterKind = 6, CounterHave = at == 0 ? 100 : 450, CounterNeed = 600,
            Hand = MockRun(TrialState.Camp).Hand,
        };

        static BattleTarget TrialTarget => new BattleTarget { MobId = "spawn0", Name = "Đỗ Cảnh Thạc", Level = 100, Sprite = 101050, Element = 1 };

        static void MockTrialBattle(GameApp app, int stageWidth, int at)
        {
            app.Get<BattleScreen>().AutoAssist = () => (true, null);
            AfterShot.Add(() => app.Get<BattleScreen>().AutoAssist = null);
            BattleScreen s = BattlePoses.Open(app, BattleSeed, stageWidth, TrialTarget, Games.Core.Battle.Presentation.BattleLayoutSpec.BoardScaleDefault, trial: MockCharge(0));
            Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput), "input");
            BattlePoses.Step(s, 40);
            s.Controller.Start.Trial = MockCharge(at);
            BattlePoses.Step(s, 1);
        }
    }
}
