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
            "hud-auto-running", "hud-auto-paused", "hud-auto-battle", "hud-auto-battle-stop", "hud-auto-battle-settings", "hud-auto-battle-off", "hud-auto-battle-assisting", "hud-auto-battle-paused", "hud-auto-battle-assist", "hud-auto-battle-resume", "hud-auto-window-running", "hud-auto-window-paused", "hud-auto-window-free",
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
        /// tích 30 %, bình mana tắt 30 %. <c>hud-auto</c> không có quái; <c>hud-auto-mobs</c>, <c>hud-auto-skill</c>,
        /// <c>hud-auto-bottom</c> có năm quái Lạc Cốc (M5) lấy từ <c>MapEntities.json</c> (tên, cấp, hệ lửa / sét / nước, tấm hình);
        /// <c>hud-auto-mobs-paused</c> và <c>hud-auto-mobs-stopped</c>: giờ 7:30:13, Heo Tím đã tích, tạm dừng thì Tiếp tục / Dừng.
        /// <c>hud-auto-bottom-open</c>: đã tích Tự sửa và Tự đổi nhẫn (hiện bảy ô sửa, ô nhẫn chưa khoá; Tự nhặt nằm ở Cài đặt › NHẶT ĐỒ); <c>hud-auto-unlimited</c>: máy chủ
        /// không tính giờ (không có dòng giờ); <c>hud-auto-mana</c>: như <c>hud-auto-bottom</c>, đã tích ô bình mana (hiện số bình mỗi trận), mục Luyện Ngục chọn Farm nhanh.</summary>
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
            bool mp = s.Auto.MpPotion, fast = s.Auto.FastFarm;
            int kinds = s.Auto.PickKinds;
            int mpPct = s.Auto.MpPotionPct;
            (int min, int max) hpCount = s.Auto.PotionCount, mpCount = s.Auto.MpPotionCount;
            AfterShot.Add(() =>
            {
                s.Auto.FastFarm = fast; s.Auto.MpPotion = mp; s.Auto.MpPotionPct = mpPct; s.Auto.PotionCount = hpCount; s.Auto.MpPotionCount = mpCount;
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
            s.Auto.PotionCount = (AutoPlaySpec.PotionCount.DefaultMin, AutoPlaySpec.PotionCount.DefaultMax);
            s.Auto.MpPotionCount = (AutoPlaySpec.PotionCount.DefaultMin, AutoPlaySpec.PotionCount.DefaultManaMax);
            s.Auto.FastFarm = s.Auto.MpPotion = name == "hud-auto-mana"; s.Auto.MpPotionPct = AutoFarmSpec.Window.PotionEmpty;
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

        /// <summary>Đi hết một vòng trên màn thật, sai bước nào thì mock báo lỗi. <paramref name="assist"/>: đánh tay, bấm Đánh hộ, máy đánh xong
        /// trận, về bản đồ thì thôi. Không thì: tự động đang tạm dừng, vào trận đánh tay, bấm Tiếp tục trên thanh, xong trận thì chạy tiếp.</summary>
        static async Task<bool> AutoRoundAt(GameApp app, LocalAuthService auth, bool assist)
        {
            await WorldAt(app, auth, BattleWorld);
            await Task.Delay(100);
            WorldScreen w = app.Get<WorldScreen>();
            int map = w.View.Map.id;
            string saved = HudPrefs.AutoSettings(map);
            AutoFarmController farm = app.AutoFarm;
            AfterShot.Add(() =>
            {
                HudPrefs.SaveAutoSettings(map, saved);
                farm.Reset(0);
                Games.Dev.MockAuto.Reset();
            });
            HudPrefs.SaveAutoSettings(map, new AutoSettings { Mobs = new List<int> { 100000 } }.Write());
            if (!assist)
            {
                farm.Begin(AutoSettings.Parse(HudPrefs.AutoSettings(map)), map, 0);
                Require(farm.Pause(), "pause");
            }
            AutoFarmPhase before = farm.Phase;
            w.View.Fight(0);
            Require(w.Transition != null, "transition");
            for (int i = 0; i < 1000 && w.Transition != null; i++) w.Transition.Step();
            BattleScreen b = app.Get<BattleScreen>();
            Require(b.Controller != null && !b.Controller.Flow.AutoActive, "manual battle");
            if (assist) FindDeep(b.Root, Games.UI.Specs.BattleViewSpec.Buttons.Assist).GetComponent<UiDown>().OnPointerDown(null);
            else b.AutoBar.ResumeInBattle();
            Require(b.Controller.Flow.AutoActive && farm.Busy == !assist, "auto on");
            for (int i = 0; i < 30000 && b.Controller != null; i++) b.StepOnce();
            Require(b.Controller == null, "battle over");
            Require(farm.Phase == (assist ? before : AutoFarmPhase.AfterBattle), "after battle " + farm.Phase);
            farm.AfterBattleDone(GameClock.UtcNowMs);
            Require(farm.Phase == (assist ? before : AutoFarmPhase.Seeking), "map auto " + farm.Phase);
            await Task.Delay(100);
            return true;
        }

        static async Task<bool> AutoAt(GameApp app, LocalAuthService auth, string name)
        {
            // hud-auto-battle-stop: đã bấm "Dừng sau trận" trên thanh (thanh hiện "Hết trận sẽ dừng | Hủy").
            // hud-auto-battle-off: đánh tay, có nút Đánh hộ; hud-auto-battle-paused: tự động đang tạm dừng, thanh có Tiếp tục.
            bool off = name == "hud-auto-battle-off", pausedIn = name == "hud-auto-battle-paused";
            if (name == "hud-auto-battle-resume" || name == "hud-auto-battle-assist") return await AutoRoundAt(app, auth, name.EndsWith("assist"));
            if (name == "hud-auto-battle" || name == "hud-auto-battle-stop" || name == "hud-auto-battle-settings" || name == "hud-auto-battle-assisting" || off || pausedIn)
            {
                await SignIn(app, auth);
                app.Character = new CharacterRecord { name = "testchar", level = 15, serverId = app.Server.id, element = 1 };
                app.Character.appearance.gender = 1;
                Vector2Int size = Size();
                BattleScreen battle = app.Get<BattleScreen>();
                battle.AutoAssist = battle.AutoJoin = () => (true, null);
                AfterShot.Add(() => battle.AutoAssist = battle.AutoJoin = null);
                BattleScreen s = BattlePoses.Open(app, BattleSeed, Games.UI.StageSize.Of(size.x, size.y).w, null, BattleLayoutSpec.BoardScaleDefault, null);
                await Task.Delay(50);
                Require(BattlePoses.StepUntil(s, f => f.State == BattleState.Input && f.AcceptsInput), "input");
                if (off) return true;
                if (name == "hud-auto-battle-assisting")
                {
                    FindDeep(s.Root, Games.UI.Specs.BattleViewSpec.Buttons.Assist).GetComponent<UiDown>().OnPointerDown(null);
                    s.AutoBar.Refresh();
                    return true;
                }
                AutoClockMock(app, !pausedIn, false, pausedIn);
                AutoRunning(app, pausedIn ? AutoFarmPhase.Paused : AutoFarmPhase.Battle, 1);
                if (!pausedIn)
                {
                    s.Controller.SetAuto(true);
                    s.Stage.Buttons.SetAuto(true);
                }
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
