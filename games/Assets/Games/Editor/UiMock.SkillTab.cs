using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Skills;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] SkillTabScreens =
        {
            "selfskill", "selfskill-pick", "selfskill-upgrade", "selfskill-points", "selfskill-need", "autoskill", "autoskill-many", "autoskill-none", "dialogskill",
            "selfskill-maxed", "selfskill-wait",
        };

        static async Task<bool> SkillTabAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name == "dialogskill") return await SkillDialogAt(app, auth);
            bool auto = name.StartsWith("autoskill");
            foreach (UiToast t in UnityEngine.Object.FindObjectsOfType<UiToast>()) UnityEngine.Object.Destroy(t.gameObject);
            await HudAt(app, auth, auto ? "hud-auto" : "hud-self-skills");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            HudState s = hud.State;
            CharacterRecord c = app.Character;
            int element = MockSkills.Element(c);
            int[] phone = { 20, 10, 2, 10, 2, 0, 14, 2, 0 };
            s.Skills = MockSkills.Build(element, name == "autoskill-none" ? new int[SkillTreeSpec.Slots] : auto ? OfflineBattleSpec.Learned.Levels : phone, SkillTreeData.Tree);
            s.Character.SkillPoints = name == "selfskill" ? 0 : name == "selfskill-points" ? 0 : 50;
            AutoPlayConfig play = app.AutoFarm.Play, settings = play.Copy();
            AfterShot.Add(() => play.Set(settings));
            // autoskill: tích một chưởng (đầu hệ); autoskill-many: tích ba chưởng đã học đầu tiên (tích nhiều từ 11/12).
            List<int> picked = name == "autoskill" ? new List<int> { element * BattleSkillSpec.Stride }
                : name == "autoskill-many" ? SkillRules.AutoList(s.Skills).Take(3).Select(o => o.Id).ToList() : new List<int>();
            play.Set(new AutoPlayConfig { Skills = picked });
            hud.CloseAll();
            if (!hud.Open(auto ? "auto-level" : "self-skills")) throw new ArgumentException("WorldHud.Open không mở được");
            if (auto) return true;
            int pick = name switch
            {
                "selfskill-pick" or "selfskill-upgrade" or "selfskill-points" or "selfskill-wait" => 3,
                "selfskill-need" => 5,
                "selfskill-maxed" => 0,
                _ => -1,
            };
            await Task.Delay(50);
            if (pick >= 0) TapDeep(screen.Root, "Icon " + (element * BattleSkillSpec.Stride + pick));
            if (name == "selfskill-upgrade" || name == "selfskill-points" || name == "selfskill-wait")
            {
                await Task.Delay(50);
                ClickDeep(screen.Root, SkillTreeSpec.Detail.Upgrade);
                if (name == "selfskill-wait")
                    foreach (UnityEngine.MonoBehaviour w in UnityEngine.Object.FindObjectsOfType<UnityEngine.MonoBehaviour>())
                        if (w.GetType().Name == "SkillWait") w.enabled = false;
            }
            return SkillTabScreens.Contains(name);
        }

        static void TapDeep(UnityEngine.Transform root, string name)
        {
            UnityEngine.Transform t = FindDeep(root, name) ?? throw new InvalidOperationException($"Không thấy {name} dưới {root.name}");
            UnityEngine.EventSystems.ExecuteEvents.Execute(t.gameObject,
                new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left },
                UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }

        static async Task<bool> SkillDialogAt(GameApp app, LocalAuthService auth)
        {
            await SignIn(app, auth);
            app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
            app.Character.appearance.gender = 1;
            UnityEngine.Vector2Int size = Size();
            int stageWidth = Games.UI.StageSize.Of(size.x, size.y).w;
            bool buff = OfflineBattle.BuffPlayer;
            OfflineBattle.BuffPlayer = false;
            MockSkills.Current = MockSkills.Build(1, OfflineBattleSpec.Learned.Levels, SkillTreeData.Tree);
            BattleScreen s = BattlePoses.Open(app, BattleSeed, stageWidth);
            OfflineBattle.BuffPlayer = buff;
            await Task.Delay(50);
            Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput), "input");
            BattlePoses.Skills(s, 60);
            Require(BattlePoses.Flow(s).AcceptsInput, "lượt mình");
            BattlePoses.Step(s, 1);
            return true;
        }
    }
}
