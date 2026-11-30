using Games.Core.Auth;
using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed class MapPlayer
    {
        public int Id;
        public CharacterRecord Look = new CharacterRecord();
        public int X, Y, State;
        public int Hp, HpMax;
        public bool FacingRight;

        public static float FeetX(float serverLeft) => serverLeft * MapSpec.ClientPerServer + PhysicsSpec.Width / 2;
        public static float FeetY(float serverTop) => serverTop * MapSpec.ClientPerServer + PhysicsSpec.Height;
    }
}
