using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.AutoFarm;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Skills;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using UnityEngine;
using FarmPhase = Games.Core.AutoFarm.AutoFarmSpec.Phase;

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
        static void AutoClockMock(GameApp app, bool running, bool free)
        {
            long now = GameClock.UtcNowMs;
            app.AutoFarm.Clock.Set(running, 3_723_000, free ? 1_800_000 : 0, free ? 3_600_000 : 0, AutoFarmSpec.DefaultLevel, now);
        }

        /// <summary>Cửa sổ Tự động (docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng): giờ 7:38:49 không miễn phí, bình máu
        /// tích 30 %, bình mana tắt 30 %, mức mặc định. <c>hud-auto</c> không có quái; <c>hud-auto-mobs</c>, <c>hud-auto-level</c>,
        /// <c>hud-auto-bottom</c> có năm quái Lạc Cốc (M5) lấy từ <c>MapEntities.json</c> (tên, cấp, hệ lửa / sét / nước, tấm hình);
        /// <c>hud-auto-mobs-paused</c> và <c>hud-auto-mobs-stopped</c>: giờ 7:30:13, Heo Tím đã tích, tạm dừng thì Tiếp tục / Dừng.
        /// <c>hud-auto-bottom-open</c>: đã tích Tự nhặt và Tự sửa (hiện bốn ô loại đồ, bảy ô sửa); <c>hud-auto-unlimited</c>: máy chủ
        /// không tính giờ (không có dòng giờ).</summary>
        static void AutoWindowMock(GameApp app, WorldHud hud, CharacterRecord c, string name)
        {
            bool later = name == "hud-auto-mobs-paused" || name == "hud-auto-mobs-stopped";
            app.AutoFarm.Clock.Set(false, later ? 27_013_000 : 27_529_000, 0, 0, AutoFarmSpec.DefaultLevel, GameClock.UtcNowMs);
            if (name == "hud-auto-mobs-paused") AutoRunning(app, FarmPhase.Paused, 0);
            HudState s = hud.State;
            List<Games.Core.Skills.OwnedSkill> skills = s.Skills;
            AutoPlayConfig play = app.AutoFarm.Play, settings = play.Copy();
            string pieces = HudPrefs.AutoPiecePriority;
            bool rows45 = s.AutoRows45, heart = s.AutoHeartWhenLow, before = s.AutoRows45BeforeSkill, pick = s.AutoPickChest, repair = s.AutoRepair;
            int mask = s.AutoRepairMask;
            bool mp = s.AutoMpPotion;
            int kinds = s.AutoPickKinds;
            int mpPct = s.AutoMpPotionPct;
            AfterShot.Add(() =>
            {
                s.AutoMpPotion = mp; s.AutoMpPotionPct = mpPct;
                s.Skills = skills;
                play.Set(settings);
                HudPrefs.AutoPiecePriority = pieces;
                s.AutoRows45 = rows45; s.AutoHeartWhenLow = heart; s.AutoRows45BeforeSkill = before;
                s.AutoPickChest = pick; s.AutoRepair = repair; s.AutoRepairMask = mask; s.AutoPickKinds = kinds;
            });
            s.Skills = MockSkills.Build(MockSkills.Element(c), new[] { 1, 1 }, SkillTreeData.Tree);
            play.Set(new AutoPlayConfig { Skill = SkillTreeSpec.Auto.None, Potion = true, PotionPct = 30 });
            HudPrefs.AutoPiecePriority = AutoPieces.Write(AutoPieces.Default(), true, true, false);
            bool open = name == "hud-auto-bottom-open";
            s.AutoPickChest = open; s.AutoRepair = open; s.AutoRepairMask = AutoFarmSpec.Window.RepairMaskDefault;
            s.AutoPickKinds = AutoFarmSpec.Window.PickKindsDefault & ~AutoPickKinds.Bit(AutoPickKind.Stone);
            if (name == "hud-auto-unlimited") app.AutoFarm.Clock.Set(false, 0, 0, 0, AutoFarmSpec.DefaultLevel, GameClock.UtcNowMs, true);
            s.AutoMpPotion = false; s.AutoMpPotionPct = AutoFarmSpec.Window.PotionEmpty;
            if (name == "hud-auto") return;
            void Mobs()
            {
                s.AutoMobs = new List<HudState.AutoMob>();
                MapEntityArt.MapMobs map = MapEntityArt.Load()?.FindMap(5);
                if (map == null) return;
                foreach (MapEntityArt.Mob k in map.mobs)
                    s.AutoMobs.Add(new HudState.AutoMob
                    {
                        Name = k.name, Level = k.level, Id = k.sprite, Element = k.element, Sprite = k.mapSprite > 0 ? k.mapSprite : k.sprite,
                        Selected = later && k.name == "Heo Tím",
                    });
            }
            hud.AutoOpened += Mobs;
            AfterShot.Add(() => hud.AutoOpened -= Mobs);
        }

        static void AutoRunning(GameApp app, int phase, int map)
        {
            AutoFarmController farm = app.AutoFarm;
            farm.Running = new AutoSettings { Mobs = new List<int> { 100000 } };
            farm.Map = map;
            farm.Zone = 0;
            farm.Phase = phase;
            app.Screens.Find<WorldScreen>()?.UnlinkAutoSend();
            AfterShot.Add(() =>
            {
                farm.Reset(0);
                app.Screens.Find<WorldScreen>()?.UnlinkAutoSend();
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
                AutoClockMock(app, true, false);
                AutoRunning(app, FarmPhase.Battle, 1);
                s.AutoBar.Refresh();
                return true;
            }
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            bool paused = name.EndsWith("paused");
            AutoClockMock(app, !paused, name.EndsWith("free"));
            AutoRunning(app, paused ? FarmPhase.Paused : FarmPhase.Seeking, screen.View != null ? screen.View.Map.id : -1);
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
