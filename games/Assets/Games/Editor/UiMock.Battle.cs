using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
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
            "battle-bag", "battle-bag:1", "battle-bag-use", "battle-settings", "battle-chat", "battle-wfx:15:4", "battle-wfx:16:2", "battle-wfx:6:1",
            "battle-attack:2", "battle-attack:14", "battle-attack:40", "battle-mobattack:3", "battle-mobattack:5", "battle-miss:6",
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
            if (parts[0] == "battle-wfx")
            {
                app.Character.weapon = BattleWfxWeapon;
                app.Character.weaponLevel = arg;
                app.Character.weaponElement = parts.Length > 2 && int.TryParse(parts[2], out int el) ? el : 0;
            }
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
                case "battle-bag":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Bag(s, BattleBagHp);
                    if (arg > 0) ClickBagSlot(arg);
                    break;
                case "battle-bag-use":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Bag(s, BattleBagHp);
                    ClickBagSlot(0);
                    BattlePoses.Step(s, 12);
                    break;
                case "battle-settings":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Settings(s);
                    break;
                case "battle-chat":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Chat(s);
                    break;
                case "battle-attack":
                case "battle-mobattack":
                case "battle-miss":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 30);
                    BattlePoses.Attack(s, parts[0] == "battle-attack" ? 0 : 1, parts[0] == "battle-miss" ? BattleFighterSpec.Flags.Miss : 0);
                    BattlePoses.Step(s, arg);
                    break;
                case "battle-wfx":
                    Require(BattlePoses.StepUntil(s, Input), "input");
                    BattlePoses.Step(s, 40);
                    break;
                default:
                    return false;
            }
            return true;
        }

        const int BattleWfxWeapon = 83100, BattleBagHp = 40;

        static void ClickBagSlot(int index)
        {
            GameObject dialog = GameObject.Find("Bag Dialog") ?? throw new InvalidOperationException("Không thấy hộp Túi đồ");
            Transform pane = dialog.transform.Find("Pane");
            int seen = 0;
            foreach (Transform child in pane)
            {
                if (!child.name.StartsWith("Slot ")) continue;
                if (seen++ == index)
                {
                    Click(child.GetComponent<UnityEngine.UI.Button>());
                    return;
                }
            }
            throw new InvalidOperationException("Không thấy ô " + index);
        }

        static void Require(bool ok, string what)
        {
            if (!ok) throw new InvalidOperationException("Trận không tới bước " + what);
        }
    }
}
