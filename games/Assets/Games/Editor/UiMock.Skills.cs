using System;
using System.Linq;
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
        public static string[] SkillScreens() =>
            SkillPoses.Codes.Select(c => "skill:" + c).Concat(new[] { "skill-buffs", "skill-mob:2000:18" }).ToArray();

        static async Task<bool> SkillAt(GameApp app, LocalAuthService auth, string name)
        {
            string[] parts = name.Split(':');
            int Arg(int i, int fallback) => parts.Length > i && int.TryParse(parts[i], out int v) ? v : fallback;
            await SignIn(app, auth);
            app.Character = new CharacterRecord { name = "NhanVat", level = 15, serverId = app.Server.id, element = 1 };
            app.Character.appearance.gender = 1;
            Vector2Int size = Size();
            int stageWidth = Mathf.RoundToInt(Games.UI.Specs.HudStageSpec.Height * size.x / (float)size.y);
            BattleScreen s = BattlePoses.Open(app, BattleSeed, stageWidth);
            await Task.Delay(50);
            Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Input && f.AcceptsInput), "input");
            BattlePoses.Step(s, 30);
            if (parts[0] == "skill-buffs")
            {
                SkillPoses.Buffs(s);
                BattlePoses.Step(s, Arg(1, 14));
                return true;
            }
            int code = Arg(1, 1000);
            int index = Array.IndexOf(SkillPoses.Codes, code);
            if (index < 0) throw new InvalidOperationException("Không có kỹ năng " + code);
            SkillPoses.Cast(s, code, parts[0] == "skill-mob" ? 1 : Arg(3, 0));
            BattlePoses.Step(s, Arg(2, SkillPoses.Ticks[index]));
            return true;
        }
    }
}
