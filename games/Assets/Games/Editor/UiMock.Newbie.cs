using System.Reflection;
using System.Threading.Tasks;
using Games.Core.Auth;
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
        };

        static readonly string[] NewbieGoals = { "Mở bảng thông tin hướng dẫn", "Mở bảng thông tin nhân vật", "Mở bảng thông tin nhân vật", "Mở bảng thông tin nhân vật" };

        static async Task<bool> NewbieAt(GameApp app, LocalAuthService auth, string name)
        {
            await WorldAt(app, auth, "M1");
            WorldScreen screen = app.Get<WorldScreen>();
            const BindingFlags priv = BindingFlags.NonPublic | BindingFlags.Instance;
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", priv).GetValue(screen);
            CharacterRecord c = app.Character;
            c.name = "phamnguyen";
            c.level = 1;
            HudState s = hud.State;
            s.Hp = 40; s.MaxHp = 40; s.ExpPercent = 0; s.Zone = 1; s.Ping = 29;
            int step = name == "newbie-gauge" ? 1 : name == "newbie-stats" ? 2 : name == "newbie-skills" ? 3 : 0;
            int intro = name switch { "newbie-controls" => 0, "newbie-quest" => 1, "newbie-menu" => 2, _ => 3 };
            s.QuestId = 1; s.QuestStepIndex = step; s.QuestProgress = 0;
            s.QuestName = s.QuestTitle = "Nhiệm vụ tân thủ";
            s.QuestGoal = NewbieGoals[step];
            hud.CloseAll();
            hud.SetQuickRowOpen(true, true);
            hud.Refresh();
            typeof(WorldHud).GetField("_guideWelcomed", priv).SetValue(hud, name != "newbie-welcome");
            typeof(WorldHud).GetField("_guideIntro", priv).SetValue(hud, intro);
            switch (name)
            {
                case "newbie-tile": hud.Open("menu"); break;
                case "newbie-stats": hud.Open("self"); break;
                case "newbie-skills": hud.Open("self-stats"); break;
            }
            hud.TickGuide();
            return true;
        }
    }
}
