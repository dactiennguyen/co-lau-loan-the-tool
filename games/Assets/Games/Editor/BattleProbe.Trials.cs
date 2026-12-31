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
        /// Thập Nhị Ải (server phải bật <c>[trials] enabled</c>, PROBE_DATA): nói chuyện với NPC 111, bấm Bắt đầu, Vào ải, trong trận bấm "Đánh hộ",
        /// hết trận thì tự đi tiếp tới lúc hết lượt. Kiểm: cửa sổ mở lại sau mỗi trận, khung tuyệt chiêu hiện, lượt leo tới lúc hết.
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
            await Until(() => TextButton(app, "Vượt Tháp") != null, 15, "dòng Thập Nhị Ải");
            await Shot(app, "ai-npc");
            Tap(TextButton(app, "Vượt Tháp"));
            RemoteTrials trials = app.Services.Trials;
            await Until(() => world.Hud.TrialsOpen && trials.Info != null, 15, "cửa sổ Thập Nhị Ải");
            await Shot(app, "ai-cua-so");
            Tap(TextButton(app, "Bắt đầu"));
            await Until(() => trials.Info.State == TrialState.Ready && !trials.Waiting, 10, "xuất trận");

            int fights = 0;
            bool reopened = true, panel = true;
            while (trials.Info.State != TrialState.Lost && trials.Info.State != TrialState.Won)
            {
                if (trials.Info.State != TrialState.Fallen) await EnterNext(app, trials);
                else
                {
                    trials.Send(TrialMessages.GiveUp());
                    await Until(() => trials.Info.Done, 10, "kết thúc");
                    break;
                }
                await Until(() => Shown<BattleScreen>(app) || trials.Info.State == TrialState.Lost, 40, "trận ải kế");
                await Task.Delay(4000);
                Transform battle = app.Get<BattleScreen>().Root;
                if (fights++ == 0) await Shot(app, "ai-tran");
                Down(battle.GetComponentsInChildren<UiDown>().First(d => d.name == BattleViewSpec.Buttons.Assist).gameObject);
                await Task.Delay(500);
                if (fights == 1)
                {
                    Verdict("trials: nút Đánh hộ trong trận bật được " + (app.Get<BattleScreen>().MachineFights ? "PASS" : "FAIL"));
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
                Log($"Ải {fights}: {trials.Info.State}, qua {trials.Info.Cleared}, máu {trials.Info.Hp}‰, thẻ {trials.Info.Hand.Count}");
            }
            Verdict("trials: khung tuyệt chiêu hiện trong mọi trận " + (panel ? "PASS" : "FAIL"));
            Verdict("trials: cửa sổ mở lại sau mỗi trận " + (reopened ? "PASS" : "FAIL"));
            Verdict($"trials: lượt leo hết ở {trials.Info.State}, qua {trials.Info.Cleared}/{trials.Info.Gates.Count} ải, {fights} trận " + (fights > 1 ? "PASS" : "FAIL"));
        }

        /// <summary>Bấm như người chơi tới khi vào ải kế: leo tiếp, lấy thẻ đầu (tay đầy thì thôi), nghỉ quân, vào tầng.</summary>
        static async Task EnterNext(GameApp app, RemoteTrials trials)
        {
            while (trials.Info.State != TrialState.Ready)
            {
                await Task.Delay(700);
                TrialInfo at = trials.Info;
                trials.Send(at.State == TrialState.Camp ? TrialMessages.Camp(false) : TrialMessages.Pick(at.HandFull ? -1 : 0, -1));
                await Until(() => trials.Info != at && !trials.Waiting, 10, "chọn xong");
            }
            await Task.Delay(700);
            Tap(TextButton(app, $"Vào tầng {trials.Info.Cleared + 1}"));
        }

        /// <summary>Vật bấm được có chữ <paramref name="text"/> đang hiện; null khi chưa có.</summary>
        static GameObject TextButton(GameApp app, string text) =>
            app.GetComponentsInChildren<Text>().FirstOrDefault(t => t.gameObject.activeInHierarchy && t.text == text)?.gameObject;
    }
}
