using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Map;

namespace Games.Core.Players
{
    public sealed class MapPlayer
    {
        public int Id;
        public CharacterRecord Look = new CharacterRecord();
        public int X, Y, State;
        public int Hp, HpMax;
        public bool FacingRight;

        // docs/app/map-players.md#toạ-độ-client
        public static int Client(int server)
        {
            long n = (long)PlayerTrackSpec.Client.Num * server + PlayerTrackSpec.Client.Add;
            long q = n / PlayerTrackSpec.Client.Den;
            if (n % PlayerTrackSpec.Client.Den != 0 && n < 0) q--;
            return (int)q;
        }

        public static string PlayerLabel(MapPlayer p) => p == null || p.Look == null ? "" :
            p.Look.name + AttackSpec.Player.Level + p.Look.level + AttackSpec.Player.Hp
            + GameText.Grouped(p.Hp, AttackSpec.Player.Thousands) + AttackSpec.Player.HpMax + GameText.Grouped(p.HpMax, AttackSpec.Player.Thousands);

        public static float FeetX(float clientLeft) => clientLeft + PhysicsSpec.Width / 2;
        public static float FeetY(float clientTop) => clientTop + PhysicsSpec.Height;
    }
}
