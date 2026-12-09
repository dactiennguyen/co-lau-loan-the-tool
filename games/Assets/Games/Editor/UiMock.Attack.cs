using System;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static readonly string[] AttackScreens =
            { "attack:0", "attack:2", "attack:4", "attack:6", "attack:8", "attack-target", "attack-player", "attack-player:hp" };

        const string AttackWorld = "M1+cx=0+cy=604+x=240+y=672+gender=1";

        public static readonly string[] AttackEnterScreens =
        {
            "attack-enter:0", "attack-enter:2", "attack-enter:4", "attack-enter:8", "attack-enter:10", "attack-enter:11", "attack-enter:12",
            "attack-enter:13", "attack-enter:15", "attack-enter:18", "attack-enter:21", "attack-enter:33", "attack-enter:62", "attack-enter:63",
            "attack-enter:64", "attack-enter:65", "attack-enter:70",
        };

        const string AttackEnterWorld = "M1+cx=0+cy=230+x=110+y=320+gender=1";

        const string MoveWorld = "M1+x=240+y=672+gender=1";

        public static readonly string[] MoveScreens =
        {
            "move:0:rj", "move:4:rj", "move:8:rj", "move:12:rj", "move:16:rj", "move:20:rj", "move:24:rj", "move:28:rj", "move:32:rj",
            "move:36:rj", "move:40:rj", "move:44:rj", "move:48:rj", "move:56:rj", "move:64:rj",
            "move:30:u:M1+x=240+y=672+gender=1+wing=130000", "move:30:ru:M1+x=240+y=672+gender=1+wing=130000",
            "move:30:u:M1+x=240+y=672+gender=1",
        };

        static async Task<bool> AttackAt(GameApp app, LocalAuthService auth, string name)
        {
            if (name.StartsWith("attack-enter:"))
            {
                if (!int.TryParse(name.Substring("attack-enter:".Length), out int t) || t < 0) return false;
                await WorldAt(app, auth, AttackEnterWorld);
                await Task.Delay(100);
                if (!BattlePoses.Enter(app, app.Get<WorldScreen>(), 0, t)) throw new InvalidOperationException("Không chém vào quái được");
                return true;
            }
            if (name == "attack-player" || name == "attack-player:hp")
            {
                // Chọn người chơi khác (NguoiChoiC lv88, máu 12.345/15.020): ô chọn góc trên trái và dòng mục tiêu hiện máu. Bản ":hp" đổi
                // máu như sau gói PlayerHp (feed sửa người đang hiện tại chỗ): ô chọn tự cập nhật.
                await WorldAt(app, auth, AttackWorld + "+players=3");
                await Task.Delay(100);
                Games.Core.Players.MapPlayer p = WorldPoses.SelectMockPlayer(app.Get<WorldScreen>(), 2);
                if (p == null) throw new InvalidOperationException("Không có người chơi để chọn");
                await Task.Delay(100);
                if (name.EndsWith(":hp"))
                {
                    (p.Hp, p.HpMax) = (15_020, 15_500);
                    await Task.Delay(100);
                }
                return true;
            }
            if (name.StartsWith("attack-target"))
            {
                string spec = name.Length > "attack-target:".Length ? name.Substring("attack-target:".Length) : "M1+cx=0+cy=230+x=110+y=320+gender=1";
                await WorldAt(app, auth, spec);
                await Task.Delay(100);
                if (WorldPoses.SwitchTarget(app.Get<WorldScreen>()) < 0) throw new InvalidOperationException("Không có quái trong khung để chọn");
                await Task.Delay(100);
                return true;
            }
            if (name.StartsWith("move:"))
            {
                string[] m = name.Split(new[] { ':' }, 4);
                if (m.Length < 3 || !int.TryParse(m[1], out int frames) || frames < 0) return false;
                await WorldAt(app, auth, m.Length == 4 ? m[3] : MoveWorld);
                await Task.Delay(100);
                if (!MovePoses.Drive(app.Get<WorldScreen>(), frames, m[2])) throw new InvalidOperationException("Không có nhân vật để đi");
                await Task.Delay(50);
                return true;
            }
            string[] parts = name.Split(new[] { ':' }, 3);
            if (parts.Length < 2 || !int.TryParse(parts[1], out int ticks) || ticks < 0) return false;
            if (parts[0] == "jump")
            {
                await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);
                await Task.Delay(100);
                WorldPoses.Jump(app.Get<WorldScreen>(), ticks);
                await Task.Delay(50);
                return true;
            }
            await WorldAt(app, auth, parts.Length == 3 ? parts[2] : AttackWorld);
            await Task.Delay(100);
            if (!WorldPoses.Attack(app.Get<WorldScreen>(), ticks)) throw new InvalidOperationException("Không chém được (nhân vật không đứng trên đất?)");
            return true;
        }
    }
}
