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
        public static readonly string[] NpcScreens = { "npc-m1", "npc-mobs", "npc-phone", "npc-talk:102", "npc-talk:104", "npc-sub:161", "npc-sub:103", "npc-path:161:5", "npc-path:161:4" };

        // Menu con như server gửi (s2c/57 của game gốc, captures n1-2026-11-01): Pháp sư → Nâng cấp, Bà Tư Hạnh → Nón.
        static readonly System.Collections.Generic.Dictionary<uint, (string text, string[] rows)> SubMenus =
            new System.Collections.Generic.Dictionary<uint, (string, string[])>
            {
                [161] = ("Cậu muốn ta giúp việc gì.", new[] { "Nâng cấp [Thường]", "Nâng cấp [Cẩn thận]", "Chuyển hoá trang bị" }),
                [103] = ("Nếu con cần mua trang phục hãy tới tìm ta.", new[] { "Nón Nam\n[Xu]", "Nón Nữ\n[Xu]" }),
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
                (string text, string[] labels) = SubMenus[subId];
                var rows = labels.Select((l, i) => new NpcRow((byte)i, l)).ToArray();
                WorldScreen ws = app.Get<WorldScreen>();
                var view = (MapView)typeof(WorldScreen).GetField("_view", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(ws);
                MapEntityLayer.NpcView npcView = view.Entities.Npcs.First(n => n.Place.id == subId);
                view.Entities.ShowSay(subId, npcView.Place.name, text, rows);
                return true;
            }
            // npc-path:<npc>:<i>-<j>…: mở hộp thoại rồi bấm lần lượt nút thứ i, j (npc-path:161:5 = Pháp sư → Chế tạo, 7 nút; npc-path:161:4 = Bảo thạch, 5 nút).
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
