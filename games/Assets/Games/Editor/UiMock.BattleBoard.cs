using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Dev;
using Games.UI.Screens;
using UnityEngine;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] BattleBoardScreens =
        {
            "b03-chat:50", "b03-chat:100", "b03-chat:150", "b03-turn:50", "b03-turn:100", "b03-turn:150", "b03-wait:50", "b03-wait:100",
            "b03-wait:150", "b03-hint:50:0", "b03-hint:50:1", "b03-hint:50:2", "b03-hint:50:3", "b03-hint:100:0", "b03-hint:150:0",
            "b03-arrow:150:0", "b03-arrow:150:1", "b03-arrow:150:2", "b03-arrow:150:3", "b03-arrow-far:150:0", "b03-arrow-theirs:150:3",
            "b03-combo:50", "b03-combo:100", "b03-combo:150", "b03-flash:50:0", "b03-flash:50:13", "b03-flash:100:0", "b03-flash:150:0",
            "b03-xt-play:100", "b03-xt-play:50", "b03-xt-play:150", "b03-xt-count:100:1:1", "b03-xt-count:100:0:12",
        };

        const string Board03Line = "Xin chào cả nhà, đánh nhanh lên nào!";
        const int Board03FourSeeds = 60, Board03CountTicks = 8;

        static async Task<bool> BattleBoardAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            int scale = parts.Length > 1 && int.TryParse(parts[1], out int a) ? a : BattleLayoutSpec.BoardScaleDefault;
            int arg = parts.Length > 2 && int.TryParse(parts[2], out int b) ? b : 0;
            await SignIn(app, auth);
            app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
            app.Character.appearance.gender = 1;
            Vector2Int size = Size();
            int stageWidth = Games.UI.StageSize.Of(size.x, size.y).w;
            BattleScreen s = BattlePoses.Open(app, BattleSeed, stageWidth, null, scale);
            await Task.Delay(50);
            if (!BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput)) throw new InvalidOperationException("Trận không tới bước input");
            if (parts[0] == "b03-xt-play")
            {
                Move? four = BattlePoses.FourMove(s);
                for (int seed = 1; four == null && seed <= Board03FourSeeds; seed++)
                {
                    s = BattlePoses.Open(app, seed, stageWidth, null, scale);
                    if (BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput)) four = BattlePoses.FourMove(s);
                }
                if (four == null || !BattlePoses.PlayUntilCount(s, four.Value)) throw new InvalidOperationException("Không có nước ăn 4 cho lượt thêm");
                BattlePoses.Step(s, Board03CountTicks);
                return true;
            }
            switch (parts[0])
            {
                case "b03-chat":
                    BattlePoses.Step(s, 30);
                    Board03Poses.Say(s, Board03Line);
                    BattlePoses.Step(s, 10);
                    return true;
                case "b03-turn":
                    Board03Poses.Turn(s, 0);
                    BattlePoses.Step(s, 4);
                    return true;
                case "b03-wait":
                    Board03Poses.Waiting(s);
                    BattlePoses.Step(s, 10);
                    return true;
                case "b03-hint":
                    if (!Board03Poses.Hint(s, arg)) throw new InvalidOperationException("Không có nước theo hướng " + arg);
                    BattlePoses.Step(s, 1);
                    return true;
                case "b03-arrow":
                case "b03-arrow-far":
                case "b03-arrow-theirs":
                    Board03Poses.Arrow(s, parts[0] == "b03-arrow-theirs" ? 1 : 0, arg);
                    BattlePoses.Step(s, parts[0] == "b03-arrow-far" ? 3 : 0);
                    return true;
                case "b03-combo":
                    Board03Poses.Combo(s, 3);
                    BattlePoses.Step(s, 5);
                    return true;
                case "b03-xt-count":
                    BattlePoses.Step(s, BattleBannerSpec.TurnTicks);
                    BattlePoses.Count(s, arg, parts.Length > 3 && int.TryParse(parts[3], out int n) ? n : 1);
                    BattlePoses.Step(s, Board03CountTicks);
                    return true;
                case "b03-flash":
                    Board03Poses.Flash(s, 1);
                    BattlePoses.Step(s, arg);
                    return true;
            }
            return false;
        }
    }
}
