using System;
using System.Linq;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] NpcScreens = { "npc-m1", "npc-mobs", "npc-phone", "npc-talk:102", "npc-talk:104" };

        static async Task<bool> NpcAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name == "npc-m1") return await WorldAt(app, auth, "M1+cx=0+cy=604+x=240+y=672+gender=1");
            if (name == "npc-mobs") return await WorldAt(app, auth, "M1+cx=1900+cy=520+x=2400+y=600+gender=1");
            if (name == "npc-phone") return await WorldAt(app, auth, "M1+cx=0+cy=230+x=110+y=320+gender=1");
            if (name.StartsWith("npc-world:")) return await WorldAt(app, auth, name.Substring(10));
            if (!name.StartsWith("npc-talk:") || !uint.TryParse(name.Substring(9), out uint id)) return false;
            (int type, uint id, string name, int x, int y) place = M1Places.FirstOrDefault(p => p.type == MapPlace.Npc && p.id == id);
            if (place.id == 0) throw new ArgumentException("M1 không có NPC " + id);
            int cx = Math.Max(0, (int)(place.x * MapSpec.ClientPerServer) - 480), cy = 604;
            await WorldAt(app, auth, $"M1+cx={cx}+cy={cy}+x={place.x + 40}+y={place.y}+gender=1");
            await Task.Delay(100);
            WorldScreen screen = app.Get<WorldScreen>();
            Transform npc = FindDeep(screen.Root, "Npc " + id) ?? throw new InvalidOperationException("Không thấy Npc " + id);
            Click(Find<Button>(npc, "Hit"));
            if (FindDeep(screen.Root, "NpcDialog") is not Transform dialog || !dialog.gameObject.activeSelf)
                throw new InvalidOperationException("Chạm NPC không mở hộp thoại");
            return true;
        }
    }
}
