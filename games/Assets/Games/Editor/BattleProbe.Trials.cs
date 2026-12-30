using System;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Character;
using Games.Core.Trials;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class BattleProbe
    {
        /// <summary>Bộ cấp 101 của nam: nón, áo, kiếm, nhẫn, giày, dây chuyền.</summary>
        static readonly int[] TrialGear = { 93, 192, 303, 390, 695, 715 };

        static async Task<Probe> NewClimber()
        {
            Probe p = await NewCharacter("C", level: 124, map: 1, x: 1167, y: 672, items: new (int, int)[0]);
            foreach (int item in TrialGear)
                await _admin.Request("POST", $"players/{p.Id}/items", Json.Object(("item", item), ("qty", 1), ("plus", 7), ("quality", 1)));
            return p;
        }

        /// <summary>
        /// Thập Nhị Ải (server phải bật <c>[trials] enabled</c>, PROBE_DATA): nói chuyện với NPC 111, bấm Xuất trận, Vào ải, trong trận bấm "Tự
        /// leo" rồi để máy đi hết lượt. Kiểm: cửa sổ mở lại sau mỗi trận, khung tuyệt chiêu hiện, lượt leo tới lúc hết.
        /// </summary>
        static async Task TrialRun(GameApp app, WorldScreen world)
        {
            RemoteCharacter ch = app.Services.RemoteCharacter;
            foreach (int item in TrialGear)
            {
                ItemRow row = ch.Bag.FirstOrDefault(r => r.ItemId == item);
                if (row != null) ch.Equip(row.Slot);
            }
            int points = (int)ch.Info.Potential;
            ch.AddPoints(0, points / 2);
            ch.AddPoints(3, points / 2);
            for (int round = 0; round < 6; round++)
            {
                foreach (SkillRow s in ch.Skills.Where(s => s.Level < s.MaxLevel).ToList()) ch.LearnSkill((int)s.Id);
                await Task.Delay(700);
            }

            MapEntityLayer entities = world.View.Entities;
            entities.Talk(entities.Npcs.First(n => n.Place.id == 111));
            await Until(() => TextButton(app, "Thập Nhị Ải") != null, 15, "dòng Thập Nhị Ải");
            await Shot(app, "ai-npc");
            Tap(TextButton(app, "Thập Nhị Ải"));
            RemoteTrials trials = app.Services.Trials;
            await Until(() => world.Hud.TrialsOpen && trials.Info != null, 15, "cửa sổ Thập Nhị Ải");
            await Shot(app, "ai-cua-so");
            Tap(TextButton(app, "Xuất trận"));
            await Until(() => trials.Info.State == TrialState.Ready && !trials.Waiting, 10, "xuất trận");
            await Task.Delay(700);
            Tap(TextButton(app, "Vào ải 1"));

            int fights = 0;
            bool reopened = true, panel = true;
            while (trials.Info.State != TrialState.Lost && trials.Info.State != TrialState.Won)
            {
                TrialInfo before = trials.Info;
                await Until(() => Shown<BattleScreen>(app) || trials.Info.State == TrialState.Lost, 40, "trận ải kế");
                await Task.Delay(4000);
                Transform battle = app.Get<BattleScreen>().Root;
                if (fights++ == 0)
                {
                    await Shot(app, "ai-tran");
                    Down(battle.GetComponentsInChildren<UiDown>().First(d => d.name == BattleViewSpec.Buttons.Assist).gameObject);
                    await Task.Delay(500);
                    Verdict("trials: nút Tự leo trong trận bật được " + (trials.Climber.On ? "PASS" : "FAIL"));
                }
                panel &= battle.GetComponentsInChildren<Text>().Any(t => t.text == "Đỡ" || t.text.Contains("Sứ quân"));
                double until = EditorApplication.timeSinceStartup + 25;
                await Until(() => EditorApplication.timeSinceStartup > until || !Shown<BattleScreen>(app), 30, "giữa trận");
                if (Shown<BattleScreen>(app)) await Shot(app, $"ai-tran-{fights}-giua");
                await Until(() => Shown<WorldScreen>(app) && !Shown<BattleScreen>(app), 900, "hết trận ải");
                bool open = await Within(() => world.Hud.TrialsOpen, 8);
                reopened &= open;
                await Task.Delay(600);
                await Shot(app, $"ai-sau-{fights}");
                Log($"Ải {fights}: {trials.Info.State}, qua {trials.Info.Cleared}, máu {trials.Info.Hp}‰, thẻ {trials.Info.Hand.Count}, Tự leo {trials.Climber.On}");
            }
            Verdict("trials: khung tuyệt chiêu hiện trong mọi trận " + (panel ? "PASS" : "FAIL"));
            Verdict("trials: cửa sổ mở lại sau mỗi trận " + (reopened ? "PASS" : "FAIL"));
            Verdict($"trials: lượt leo hết ở {trials.Info.State}, qua {trials.Info.Cleared}/{trials.Info.Gates.Count} ải, {fights} trận " + (fights > 1 ? "PASS" : "FAIL"));
        }

        /// <summary>Vật bấm được có chữ <paramref name="text"/> đang hiện; null khi chưa có.</summary>
        static GameObject TextButton(GameApp app, string text) =>
            app.GetComponentsInChildren<Text>().FirstOrDefault(t => t.gameObject.activeInHierarchy && t.text == text)?.gameObject;
    }
}
