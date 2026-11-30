using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Dev;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] BattleScreens =
        {
            "battle-vs", "battle", "battle:50", "battle-swap:1", "battle-swap:2", "battle-clear:3", "battle-fall:2", "battle-mobturn",
            "battle-number", "battle-win", "battle-lose", "battle-turn", "battle-skills", "battle-cast:12", "battle-cast:24", "battle-roundtrip",
        };

        const int BattleSeed = 7;
        const string BattleWorld = "M1+cx=0+cy=230+x=110+y=320+gender=1";

        static async Task<bool> BattleAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            int arg = parts.Length > 1 && int.TryParse(parts[1], out int a) ? a : 0;
            if (parts[0] == "battle-vs")
            {
                await WorldAt(app, auth, BattleWorld);
                await Task.Delay(100);
                if (!BattlePoses.Fight(app.Get<WorldScreen>(), 0, arg > 0 ? arg : 30)) throw new InvalidOperationException("Không vào được hộp đối đầu");
                return true;
            }
            if (parts[0] == "battle-roundtrip")
            {
                await WorldAt(app, auth, BattleWorld);
                await Task.Delay(100);
                string problem = BattlePoses.RoundTrip(app, app.Get<WorldScreen>(), 0, 30000);
                if (problem != null) throw new InvalidOperationException(problem);
                await Task.Delay(100);
                return true;
            }
            await SignIn(app, auth);
            app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
            app.Character.appearance.gender = 1;
            int scaleBefore = HudPrefs.BoardScale;
            HudPrefs.BoardScale = parts[0] == "battle" && arg > 0 ? arg : 100;
            BattleScreen s;
            Vector2Int size = Size();
            int stageWidth = Mathf.RoundToInt(Games.UI.Specs.HudStageSpec.Height * size.x / (float)size.y);
            try { s = BattlePoses.Open(app, BattleSeed, stageWidth); }
            finally { HudPrefs.BoardScale = scaleBefore; }
            await Task.Delay(50);
            bool Input(BattleFlow f) => f.State == BattleFlow.Input && f.AcceptsInput;
            switch (parts[0])
            {
                case "battle":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 40);
                    break;
                case "battle-turn":
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Turn), "turn");
                    BattlePoses.Step(s, 4);
                    break;
                case "battle-swap":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-clear":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Clear), "clear");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-fall":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Drop), "drop");
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-mobturn":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.PlayerMove(s), "move");
                    Require(BattlePoses.StepUntil(s, f => f.Side == 1 && f.Pause == 10), "mob glide");
                    BattlePoses.Step(s, 0);
                    break;
                case "battle-number":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Damage(s, 0, 35);
                    BattlePoses.Step(s, 8);
                    break;
                case "battle-win":
                case "battle-lose":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.End(s, parts[0] == "battle-win");
                    BattlePoses.Step(s, 10);
                    break;
                case "battle-skills":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Skills(s, 60);
                    break;
                case "battle-cast":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    Require(BattlePoses.Cast(s, 60), "cast");
                    Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Skill), "skill");
                    BattlePoses.Step(s, arg);
                    break;
                default:
                    return false;
            }
            return true;
        }

        static void Require(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Trận không tới bước " + what);
        }
    }
}
