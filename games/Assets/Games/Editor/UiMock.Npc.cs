using System;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Map;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] NpcScreens = { "npc-m1", "npc-mobs", "npc-phone", "npc-talk:102", "npc-talk:103", "npc-talk:104", "npc-talk:106",
            "npc-talk:111", "npc-talk:161", "npc-sub:102", "npc-path:161:2", "npc-path:161:3", "npc-path:161:4", "npc-path:161:5", "npc-path:161:2-0", "npc-path:161:2-0-3" };

        // Menu con server dựng (docs/rules/npc-menu.md): nút chữ, không có icon.
        static readonly System.Collections.Generic.Dictionary<uint, (string option, string text, string[] rows)> SubMenus =
            new System.Collections.Generic.Dictionary<uint, (string, string, string[])>
            {
                [102] = ("Đổi Kim", "Con muốn đổi bao nhiêu Kim?", new[] { "1 Kim → 1.000 Xu", "10 Kim → 10.000 Xu", "50 Kim → 50.000 Xu", "100 Kim → 100.000 Xu", "Đóng" }),
            };

        static async Task<bool> NpcAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name == "npc-m1") return await WorldAt(app, auth, "M1+cx=0+cy=604+x=240+y=672+gender=1");
            if (name == "npc-mobs") return await WorldAt(app, auth, "M1+cx=1900+cy=520+x=2400+y=600+gender=1");
            if (name == "npc-phone") return await WorldAt(app, auth, "M1+cx=0+cy=230+x=110+y=320+gender=1");
            if (name.StartsWith("npc-world:")) return await WorldAt(app, auth, name.Substring(10));
            if (name.StartsWith("npc-sub:") && uint.TryParse(name.Substring(8), out uint subId))
            {
                if (!await NpcAt(app, auth, "npc-talk:" + subId)) return false;
                (string option, string text, string[] labels) = SubMenus[subId];
                var rows = labels.Select((l, i) => new NpcRow((byte)i, l)).ToArray();
                WorldScreen ws = app.Get<WorldScreen>();
                var view = (MapView)typeof(WorldScreen).GetField("_view", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ws);
                MapEntityLayer.NpcView npcView = view.Entities.Npcs.First(n => n.Place.id == subId);
                // Bấm nút dẫn vào trước: menu tới sau là menu con, có mũi tên quay lại.
                Text entry = FindDeep(ws.Root, "NpcDialog").GetComponentsInChildren<Text>().First(t => t.text == option);
                Click(entry.GetComponentInParent<Button>());
                view.Entities.ShowSay(subId, npcView.Place.name, text, rows);
                return true;
            }
            // npc-path:<npc>:<i>-<j>…: mở hộp thoại rồi bấm lần lượt nút thứ i, j (npc-path:161:2 = Pháp sư → Chế tạo; npc-path:161:2-0-3 = Chế tạo → Trang bị → Nhẫn, menu bậc).
            if (name.StartsWith("npc-path:"))
            {
                string[] parts = name.Split(':');
                if (parts.Length != 3 || !await NpcAt(app, auth, "npc-talk:" + parts[1])) return false;
                WorldScreen pathScreen = app.Get<WorldScreen>();
                foreach (string option in parts[2].Split('-'))
                {
                    Transform button = FindDeep(pathScreen.Root, "Option " + option) ?? throw new InvalidOperationException("Không thấy nút " + option);
                    Click(button.GetComponent<Button>());
                    await Task.Delay(300);
                }
                return true;
            }
            if (!name.StartsWith("npc-talk:") || !uint.TryParse(name.Substring(9), out uint id)) return false;
            (int type, uint id, string name, int x, int y) place = M1Places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == id);
            if (place.id == 0) throw new ArgumentException("M1 không có NPC " + id);
            int cx = Math.Max(0, (int)(place.x * MapSpec.ClientPerServer) - 480), cy = 604;
            await WorldAt(app, auth, $"M1+cx={cx}+cy={cy}+x={place.x + 40}+y={place.y}+gender=1");
            await Task.Delay(100);
            WorldScreen screen = app.Get<WorldScreen>();
            Transform npc = FindDeep(screen.Root, "Npc " + id) ?? throw new InvalidOperationException("Không thấy Npc " + id);
            // Chạm lần đầu chỉ chọn NPC (MapEntities.TapBody); lần hai đi qua TargetAct (xét tầm), nên mở thẳng bằng Talk như khi đã đứng cạnh.
            if (FindDeep(npc, "Hit")?.GetComponent<Button>() is Button hit) Click(hit);
            if (FindDeep(screen.Root, "NpcDialog") is not Transform first || !first.gameObject.activeSelf)
            {
                var mv = (MapView)typeof(WorldScreen).GetField("_view", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(screen);
                mv.Entities.Talk(mv.Entities.Npcs.First(n => n.Place.id == id));
            }
            if (FindDeep(screen.Root, "NpcDialog") is not Transform dialog || !dialog.gameObject.activeSelf)
                throw new InvalidOperationException("Chạm NPC không mở hộp thoại");
            return true;
        }
    }
}
