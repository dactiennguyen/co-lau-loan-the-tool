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

namespace Games.EditorTools
{
    // docs/app/auto-fight-original.md#thanh-hud-comgbsqj
    public static partial class UiMock
    {
        public static readonly string[] AutoScreens =
        {
            "hud-auto-running", "hud-auto-paused", "hud-auto-battle", "hud-auto-battle-stop", "hud-auto-battle-settings", "hud-auto-window-running", "hud-auto-window-paused", "hud-auto-window-free",
            "hud-auto-saver", "hud-auto-quit",
        };

        /// <summary>Giờ giả: còn 1:02:03, đã dùng 0:30:00 / 1:00:00 miễn phí (mock <c>hud-auto-window-free</c>), không miễn phí ở các mock khác.
        /// <c>hud-auto-running</c>, <c>hud-auto-paused</c>: không tính giờ như world.toml (thanh không có giờ).</summary>
        static void AutoClockMock(GameApp app, bool running, bool free, bool unlimited = false)
        {
            long now = GameClock.UtcNowMs;
            app.AutoFarm.Clock.Set(running, 3_723_000, free ? 1_800_000 : 0, free ? 3_600_000 : 0, AutoFarmSpec.DefaultLevel, now, unlimited);
        }

        /// <summary>Cửa sổ Tự động (docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng): giờ 7:38:49 không miễn phí, bình máu
        /// tích 30 %, bình mana tắt 30 %, mức mặc định. <c>hud-auto</c> không có quái; <c>hud-auto-mobs</c>, <c>hud-auto-level</c>,
        /// <c>hud-auto-bottom</c> có năm quái Lạc Cốc (M5) lấy từ <c>MapEntities.json</c> (tên, cấp, hệ lửa / sét / nước, tấm hình);
        /// <c>hud-auto-mobs-paused</c> và <c>hud-auto-mobs-stopped</c>: giờ 7:30:13, Heo Tím đã tích, tạm dừng thì Tiếp tục / Dừng.
        /// <c>hud-auto-bottom-open</c>: đã tích Tự sửa và Tự đổi nhẫn (hiện bảy ô sửa, ô nhẫn chưa khoá; Tự nhặt nằm ở Cài đặt › NHẶT ĐỒ); <c>hud-auto-unlimited</c>: máy chủ
        /// không tính giờ (không có dòng giờ); <c>hud-auto-mana</c>: như <c>hud-auto-bottom</c>, đã tích ô bình mana (hiện số bình mỗi trận).</summary>
        static void AutoWindowMock(GameApp app, WorldHud hud, CharacterRecord c, string name)
        {
            bool later = name == "hud-auto-mobs-paused" || name == "hud-auto-mobs-stopped";
            app.AutoFarm.Clock.Set(false, later ? 27_013_000 : 27_529_000, 0, 0, AutoFarmSpec.DefaultLevel, GameClock.UtcNowMs);
            if (name == "hud-auto-mobs-paused") AutoRunning(app, AutoFarmPhase.Paused, 0);
            HudState s = hud.State;
            List<Games.Core.Skills.OwnedSkill> skills = s.Skills;
            AutoPlayConfig play = app.AutoFarm.Play, settings = play.Copy();
            string pieces = HudPrefs.AutoPiecePriority;
            bool rows45 = s.Auto.Rows45, heart = s.Auto.HeartWhenLow, before = s.Auto.Rows45BeforeSkill, pick = s.Auto.PickChest, repair = s.Auto.Repair;
            int mask = s.Auto.RepairMask;
            bool ring = s.Auto.SwapRing, unlockedRing = s.Auto.SwapUnlockedRing;
            bool mp = s.Auto.MpPotion;
            int kinds = s.Auto.PickKinds;
            int mpPct = s.Auto.MpPotionPct;
            (int min, int max) hpCount = s.Auto.PotionCount, mpCount = s.Auto.MpPotionCount;
            AfterShot.Add(() =>
            {
                s.Auto.MpPotion = mp; s.Auto.MpPotionPct = mpPct; s.Auto.PotionCount = hpCount; s.Auto.MpPotionCount = mpCount;
                s.Skills = skills;
                play.Set(settings);
                HudPrefs.AutoPiecePriority = pieces;
                s.Auto.Rows45 = rows45; s.Auto.HeartWhenLow = heart; s.Auto.Rows45BeforeSkill = before;
                s.Auto.PickChest = pick; s.Auto.Repair = repair; s.Auto.RepairMask = mask; s.Auto.PickKinds = kinds;
                s.Auto.SwapRing = ring; s.Auto.SwapUnlockedRing = unlockedRing;
            });
            s.Skills = MockSkills.Build(MockSkills.Element(c), new[] { 1, 1 }, SkillTreeData.Tree);
            play.Set(new AutoPlayConfig { Potion = true, PotionPct = 30 });
            HudPrefs.AutoPiecePriority = AutoPieces.Write(AutoPieces.Default(), true, true, false);
            bool open = name == "hud-auto-bottom-open";
            s.Auto.PickChest = open; s.Auto.Repair = open; s.Auto.RepairMask = AutoFarmSpec.Window.RepairMaskDefault;
            s.Auto.SwapRing = open; s.Auto.SwapUnlockedRing = false;
            s.Auto.PickKinds = AutoFarmSpec.Window.PickKindsDefault & ~AutoPickKinds.Bit(AutoPickKind.Stone);
            if (name == "hud-auto-unlimited") app.AutoFarm.Clock.Set(false, 0, 0, 0, AutoFarmSpec.DefaultLevel, GameClock.UtcNowMs, true);
            s.Auto.MpPotion = name == "hud-auto-mana"; s.Auto.MpPotionPct = AutoFarmSpec.Window.PotionEmpty;
            s.Auto.PotionCount = s.Auto.MpPotionCount = (AutoPlaySpec.PotionCount.DefaultMin, AutoPlaySpec.PotionCount.DefaultMax);
            if (name == "hud-auto") return;
            void Mobs()
            {
                s.Auto.Mobs = new List<AutoState.AutoMob>();
                MapEntityArt.MapMobs map = MapEntityArt.Load()?.FindMap(5);
                if (map == null) return;
                foreach (MapEntityArt.Mob k in map.mobs)
                    s.Auto.Mobs.Add(new AutoState.AutoMob
                    {
                        Name = k.name, Level = k.level, Id = k.sprite, Element = k.element, Sprite = k.mapSprite > 0 ? k.mapSprite : k.sprite,
                        Selected = later && k.name == "Heo Tím",
                    });
            }
            hud.AutoOpened += Mobs;
            AfterShot.Add(() => hud.AutoOpened -= Mobs);
        }

        static void AutoRunning(GameApp app, AutoFarmPhase phase, int map)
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

        /// <summary>Màn treo máy (docs/app/auto-power-saver.md): đang tự động, đã đánh 12 trận thua 1, quá thời gian không chạm.</summary>
        static void PowerSaverMock(GameApp app)
        {
            AutoFarmController farm = app.AutoFarm;
            long now = GameClock.UtcNowMs;
            for (int i = 0; i < 12; i++)
            {
                farm.Phase = AutoFarmPhase.Seeking;
                farm.EnteredBattle();
                farm.LeftBattle(i == 4, now);
            }
            farm.Phase = AutoFarmPhase.Seeking;
            app.PowerSaver.Tick(0, now, false);
            app.PowerSaver.Tick(0, now + 3_600_000, false);
            AfterShot.Add(() =>
            {
                app.PowerSaver.Unlock();
                app.PowerSaver.Tick(0, now, false);
            });
        }

        static async Task<bool> AutoAt(GameApp app, LocalAuthService auth, string name)
        {
            // hud-auto-battle-stop: đã bấm "Dừng sau trận" trên thanh (thanh hiện "Hết trận sẽ dừng | Hủy").
            if (name == "hud-auto-battle" || name == "hud-auto-battle-stop" || name == "hud-auto-battle-settings")
            {
                await SignIn(app, auth);
                app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
                app.Character.appearance.gender = 1;
                Vector2Int size = Size();
                BattleScreen s = BattlePoses.Open(app, BattleSeed, Games.UI.StageSize.Of(size.x, size.y).w, null, BattleLayoutSpec.BoardScaleDefault, null);
                await Task.Delay(50);
                Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput), "input");
                s.Controller.SetAuto(true);
                s.Stage.Buttons.SetAuto(true);
                AutoClockMock(app, true, false);
                AutoRunning(app, AutoFarmPhase.Battle, 1);
                if (name == "hud-auto-battle-stop") app.AutoFarm.TapBar(true, true, 1, 0, GameClock.UtcNowMs);
                if (name == "hud-auto-battle-settings") s.ShowSettings();
                s.AutoBar.Refresh();
                return true;
            }
            await HudAt(app, auth, "hud");
            WorldScreen screen = app.Get<WorldScreen>();
            var hud = (WorldHud)typeof(WorldScreen).GetField("_hud", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
            bool paused = name.EndsWith("paused");
            AutoClockMock(app, !paused, name.EndsWith("free"), name is "hud-auto-running" or "hud-auto-paused");
            AutoRunning(app, paused ? AutoFarmPhase.Paused : AutoFarmPhase.Seeking, screen.View != null ? screen.View.Map.id : -1);
            hud.AutoBar.Refresh();
            if (name == "hud-auto-saver") PowerSaverMock(app);
            if (name == "hud-auto-quit")
            {
                // docs/app/auto-power-saver.md#máy-tính-bấm-x-khi-đang-tự-động: bấm X trên máy tính khi đang tự động.
                var prompt = new QuitPrompt(app.AutoFarm, app.Get<WorldScreen>().Root, true, null, null, null);
                prompt.OnWantsToQuit();
                AfterShot.Add(() => UnityEngine.Object.DestroyImmediate(prompt.Dialog));
            }
            if (name.StartsWith("hud-auto-window"))
            {
                hud.Open("auto");
                await Task.Delay(50);
                foreach (AutoState.AutoMob m in hud.State.Auto.Mobs) m.Selected = true;
            }
            return true;
        }
    }
}
