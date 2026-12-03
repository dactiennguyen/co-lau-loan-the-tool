using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;
using P = Games.Core.Specs.AutoFarmSpec.Phase;

namespace Games.EditorTools
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    public static partial class UiMock
    {
        public static readonly string[] AutoScreens =
        {
            "hud-auto-running", "hud-auto-paused", "hud-auto-battle", "hud-auto-window-running", "hud-auto-window-paused", "hud-auto-window-free",
        };

        /// <summary>Giờ giả: còn 1:02:03, đã dùng 0:30:00 / 1:00:00 miễn phí (mock <c>hud-auto-window-free</c>), không miễn phí ở các mock khác.</summary>
        static void AutoClockMock(bool running, bool free)
        {
            long now = GameClock.UtcNowMs;
            MapAutoFarm.Clock.Set(running, 3_723_000, free ? 1_800_000 : 0, free ? 3_600_000 : 0, AutoFarmSpec.DefaultLevel, now);
        }

        /// <summary>Cửa sổ Tự động so ảnh máy 1.2.0 (<c>captures/auto-original-2026-12-03</c>): giờ 7:38:49 không miễn phí, hai kỹ năng đã
        /// học (chưa chọn), bình máu tích 30 %, thứ tự quân mặc định; <c>hud-auto-mobs</c> thêm năm quái Lạc Cốc của window-5;
        /// <c>hud-auto-mobs-paused</c> (window-paused-buttons) và <c>hud-auto-mobs-stopped</c> (window-after-stop): giờ 7:30:13, Heo Tím đã
        /// tích, tạm dừng thì hàng nút Tiếp tục / Dừng.</summary>
        static void AutoWindowMock(WorldHud hud, CharacterRecord c, string name)
        {
            bool later = name == "hud-auto-mobs-paused" || name == "hud-auto-mobs-stopped";
            MapAutoFarm.Clock.Set(false, later ? 27_013_000 : 27_529_000, 0, 0, AutoFarmSpec.DefaultLevel, GameClock.UtcNowMs);
            if (name == "hud-auto-mobs-paused") AutoRunning(P.Paused, 0);
            HudState s = hud.State;
            List<Games.Core.Skills.OwnedSkill> skills = s.Skills;
            AutoPlayConfig settings = AutoPlay.Settings;
            string pieces = HudPrefs.AutoPiecePriority;
            bool rows45 = s.AutoRows45, heart = s.AutoHeartWhenLow, before = s.AutoRows45BeforeSkill, pick = s.AutoPickChest, repair = s.AutoRepair;
            int mask = s.AutoRepairMask;
            AfterShot.Add(() =>
            {
                s.Skills = skills;
                AutoPlay.Settings = settings;
                HudPrefs.AutoPiecePriority = pieces;
                s.AutoRows45 = rows45; s.AutoHeartWhenLow = heart; s.AutoRows45BeforeSkill = before;
                s.AutoPickChest = pick; s.AutoRepair = repair; s.AutoRepairMask = mask;
            });
            s.Skills = MockSkills.Build(MockSkills.Element(c), new[] { 1, 1 }, SkillTreeData.Tree);
            AutoPlay.Settings = new AutoPlayConfig { Skill = SkillTreeSpec.Auto.None, Potion = true, PotionPct = 30 };
            HudPrefs.AutoPiecePriority = AutoPieces.Write(AutoPieces.Default(), true, true, false);
            s.AutoPickChest = false; s.AutoRepair = false; s.AutoRepairMask = AutoFarmSpec.Window.RepairMaskDefault;
            if (!name.StartsWith("hud-auto-mobs")) return;
            void Mobs()
            {
                s.AutoMobs = new List<HudState.AutoMob>();
                foreach ((string n, int lv) in new[] { ("Báo Đốm", 51), ("Heo Tím", 51), ("Hổ Vằn", 53), ("Voi Mập", 56), ("Tiểu Yêu Dê", 58) })
                    s.AutoMobs.Add(new HudState.AutoMob { Name = n, Level = lv, Id = lv, Selected = later && n == "Heo Tím" });
            }
            hud.AutoOpened += Mobs;
            AfterShot.Add(() => hud.AutoOpened -= Mobs);
        }

        static void AutoRunning(int phase, int map)
        {
            MapAutoFarm.Running = new AutoSettings { Mobs = new List<int> { 100000 } };
            MapAutoFarm.Map = map;
            MapAutoFarm.Zone = 0;
            MapAutoFarm.Phase = phase;
            MapAutoFarm.Send = null;
            AfterShot.Add(() =>
            {
                MapAutoFarm.Reset(0);
                MapAutoFarm.Send = null;
            });
        }

        static async Task<bool> AutoAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name == "hud-auto-battle")
            {
                await SignIn(app, auth);
                app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
                app.Character.appearance.gender = 1;
                Vector2Int size = Size();
                BattleScreen s = BattlePoses.Open(app, BattleSeed, Games.UI.StageSize.Of(size.x, size.y).w, null, BattleLayoutSpec.BoardScaleDefault, null);
                await Task.Delay(50);
                Require(BattlePoses.StepUntil(s, f => f.State == BattleFlow.Input && f.AcceptsInput), "input");
                s.Controller.SetAuto(true);
                s.Stage.Buttons.SetAuto(true);
                AutoClockMock(true, false);
                AutoRunning(P.Battle, 1);
                s.AutoBar.Refresh();
                return true;
            }
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            bool paused = name.EndsWith("paused");
            AutoClockMock(!paused, name.EndsWith("free"));
            AutoRunning(paused ? P.Paused : P.Seeking, screen.View != null ? screen.View.Map.id : -1);
            hud.AutoBar.Refresh();
            if (name.StartsWith("hud-auto-window"))
            {
                hud.Open("auto");
                await Task.Delay(50);
                foreach (HudState.AutoMob m in hud.State.AutoMobs) m.Selected = true;
            }
            return true;
        }
    }
}
