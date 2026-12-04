using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Common;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>Hướng dẫn tân thủ, so với ảnh điện thoại captures/pn1-2026-12-02/t01–t09 (nhân vật cấp 1, Nhiệm vụ tân thủ).</summary>
        public static readonly string[] NewbieScreens =
        {
            "newbie-welcome", "newbie-controls", "newbie-quest", "newbie-menu", "newbie-button", "newbie-tile", "newbie-gauge", "newbie-stats",
            "newbie-skills",
            // Nhiệm vụ 3 (Những Việc Đầu Tiên), nhân vật hệ Hỏa cấp 2: bước 2 cộng tiềm năng, bước 3 dùng điểm kỹ năng.
            "newbie3-gauge", "newbie3-tab", "newbie3-plus", "newbie3-addone", "newbie3-wrong", "newbie3-close", "newbie3-skilltab",
            "newbie3-first", "newbie3-upgrade",
        };

        static readonly string[] NewbieGoals = { "Mở bảng thông tin hướng dẫn", "Mở bảng thông tin nhân vật", "Mở bảng thông tin nhân vật", "Mở bảng thông tin nhân vật" };

        static async Task<bool> NewbieAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name.StartsWith("newbie3-")) return await Newbie3At(app, auth, name);
            await WorldAt(app, auth, "M1");
            WorldScreen screen = app.Get<WorldScreen>();
            const BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Instance;
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", priv).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "phamnguyen";
            c.level = 1;
            HudState s = hud.State;
            s.Character.Hp = 40; s.Character.MaxHp = 40; s.Character.ExpPercent = 0; s.Zone.Current = 1; s.Frame.Ping = 29;
            int step = name == "newbie-gauge" ? 1 : name == "newbie-stats" ? 2 : name == "newbie-skills" ? 3 : 0;
            int intro = name switch { "newbie-controls" => 0, "newbie-quest" => 1, "newbie-menu" => 2, _ => 3 };
            s.Quest.Id = 1; s.Quest.StepIndex = step; s.Quest.Progress = 0;
            s.Quest.Name = s.Quest.Title = "Nhiệm vụ tân thủ";
            s.Quest.Goal = NewbieGoals[step];
            hud.CloseAll();
            hud.SetQuickRowOpen(true, true);
            hud.Refresh();
            object guide = typeof(WorldHud).GetField("_guide", priv).GetValue(hud); // WorldHudGuide
            guide.GetType().GetField("_welcomed", priv).SetValue(guide, name != "newbie-welcome");
            guide.GetType().GetField("_intro", priv).SetValue(guide, intro);
            switch (name)
            {
                case "newbie-tile": hud.Open("menu"); break;
                case "newbie-stats": hud.Open("self"); break;
                case "newbie-skills": hud.Open("self-stats"); break;
            }
            hud.TickGuide();
            return true;
        }

        static async Task<bool> Newbie3At(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M1");
            WorldScreen screen = app.Get<WorldScreen>();
            const BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Instance;
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", priv).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "phamnguyen";
            c.level = 2;
            c.element = 1;
            HudState s = hud.State;
            s.Character.Hp = 60; s.Character.MaxHp = 60; s.Character.ExpPercent = 10; s.Zone.Current = 1; s.Frame.Ping = 29;
            bool skill = name == "newbie3-close" || name == "newbie3-skilltab" || name == "newbie3-first" || name == "newbie3-upgrade";
            s.Quest.Id = 3; s.Quest.StepIndex = skill ? 3 : 2; s.Quest.Progress = 0;
            s.Quest.Name = s.Quest.Title = "Những Việc Đầu Tiên";
            s.Quest.Goal = skill ? "Sử dụng điểm kỹ năng" : "Nâng điểm tiềm năng";
            s.Character.Potential = skill ? 4 : 5;
            s.Character.SkillPoints = 1;
            s.Skills.Clear();
            hud.CloseAll();
            hud.SetQuickRowOpen(true, true);
            hud.Refresh();
            object guide = typeof(WorldHud).GetField("_guide", priv).GetValue(hud); // WorldHudGuide
            guide.GetType().GetField("_welcomed", priv).SetValue(guide, true);
            guide.GetType().GetField("_intro", priv).SetValue(guide, 3);
            object windows = typeof(WorldHud).GetField("_windows", priv).GetValue(hud);
            void AddPoint(int stat) => windows.GetType().GetMethod("AddPoint").Invoke(windows, new object[] { stat });
            switch (name)
            {
                case "newbie3-tab": hud.Open("self"); break;
                case "newbie3-plus": hud.Open("self-stats"); break;
                case "newbie3-addone": hud.Open("self-stats"); AddPoint(0); break;
                case "newbie3-wrong": hud.Open("self-stats"); AddPoint(2); break;
                case "newbie3-close": hud.Open("self-stats"); AddPoint(0); break;
                case "newbie3-skilltab": hud.Open("self-stats"); break;
                case "newbie3-first": hud.Open("self-skills"); break;
                case "newbie3-upgrade":
                {
                    hud.Open("self-skills");
                    object self = windows.GetType().GetField("_self", priv).GetValue(windows); // SelfWindow
                    var repick = (System.Action<int>)self.GetType().GetField("_repickSkill", priv).GetValue(self);
                    repick?.Invoke(Games.UI.SkillTreeData.Tree.Tree(c.element)[0].Id);
                    break;
                }
            }
            hud.TickGuide();
            return true;
        }
    }
}
