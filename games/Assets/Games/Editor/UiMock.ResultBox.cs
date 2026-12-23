using System.Threading.Tasks;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Dev;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        const int ResultBoxLevelUpExp = 296, ResultBoxWingPet = 130000;

        // docs/app/battle-ui.md#hộp-kết-quả-sau-trận-commhsqdn
        static async Task<bool> ResultBoxAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            if (parts.Length < 2) return false;
            int arg = parts.Length > 2 && int.TryParse(parts[2], out int a) ? a : 0;
            switch (parts[1])
            {
                case "win":
                case "lose":
                case "up":
                {
                    await WorldAt(app, auth, BattleWorld);
                    await Task.Delay(100);
                    WorldScreen screen = app.Get<WorldScreen>();
                    OfflineReward.BeforeExp = parts[1] == "up" ? ResultBoxLevelUpExp : OfflineRewardSpec.Exp;
                    BattleReward reward = OfflineReward.For(parts[1] != "lose");
                    OfflineReward.BeforeExp = OfflineRewardSpec.Exp;
                    (int w, int h) = Games.UI.StageSize.Of(Size().x, Size().y);
                    var view = new ResultDialogView(screen.Root, reward, w, h, false);
                    screen.AttachResult(view);
                    AfterShot.Add(view.Close);
                    view.Step(arg);
                    if (parts.Length > 3 && parts[3] == "pressed") screen.Hud.ActionButton.Press(true);
                    return true;
                }
                case "pet":
                case "pet-wing":
                {
                    await SignIn(app, auth);
                    app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1, pet = arg > 0 ? arg : PetSpec.First };
                    app.Character.appearance.gender = 1;
                    if (parts[1] == "pet-wing") app.Character.wing = ResultBoxWingPet;
                    int stageWidth = Games.UI.StageSize.Of(Size().x, Size().y).w;
                    BattleScreen s = BattlePoses.Open(app, BattleSeed, stageWidth, null, BattleLayoutSpec.BoardScaleDefault);
                    await Task.Delay(50);
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput), "input");
                    BattlePoses.Step(s, 40);
                    return true;
                }
            }
            return false;
        }
    }
}
