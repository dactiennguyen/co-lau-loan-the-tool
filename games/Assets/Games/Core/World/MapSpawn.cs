using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi
    public static class MapSpawn
    {
        public static int Client(int n) => (int)Math.Ceiling(n * (double)MapSpec.ClientPerServer);

        public static (float x, float y) Feet(int x, int y) => (Client(x) + PhysicsSpec.Width / 2, Client(y) + PhysicsSpec.Height);

        public static int Server(float client)
        {
            int target = (int)Math.Round(client);
            int n = (int)Math.Floor(target / (double)MapSpec.ClientPerServer);
            while (Client(n + 1) <= target) n++;
            while (n > 0 && Client(n) > target) n--;
            return n;
        }

        public static (int x, int y) Packet(float feetX, float feetY) =>
            (Server(feetX - PhysicsSpec.Width / 2), Server(feetY - PhysicsSpec.Height));

        public static MoveState Saved { get; private set; } = (MoveState)SpawnSpec.FirstState;
        public static bool FacingRight { get; private set; } = SpawnSpec.FirstFacingRight;

        public static void BeforeBattle(MoveState state, bool facingRight)
        {
            Saved = (int)state == SpawnSpec.JumpState ? (MoveState)SpawnSpec.JumpStateAfter : state;
            FacingRight = facingRight;
        }

        public static MoveState StartState => (int)Saved == SpawnSpec.BattleState ? (MoveState)SpawnSpec.BattleStateAfter : Saved;

        public static void Reset()
        {
            Saved = (MoveState)SpawnSpec.FirstState;
            FacingRight = SpawnSpec.FirstFacingRight;
        }
    }
}
