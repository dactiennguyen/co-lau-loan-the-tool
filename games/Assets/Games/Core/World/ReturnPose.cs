using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi
    /// <summary>
    /// Dáng và hướng của nhân vật lúc vào trận, để dựng lại khi về bản đồ (<c>sqir</c> <c>c</c>, <c>d</c>; khởi như clinit). Một
    /// bộ cho cả phiên chạy game (màn bản đồ giữ): qua trận, đổi bản đồ đều nhớ.
    /// </summary>
    public sealed class ReturnPose
    {
        public MoveState Saved { get; private set; } = (MoveState)SpawnSpec.FirstState;
        public bool FacingRight { get; private set; } = SpawnSpec.FirstFacingRight;

        public void BeforeBattle(MoveState state, bool facingRight)
        {
            Saved = (int)state == SpawnSpec.JumpState ? (MoveState)SpawnSpec.JumpStateAfter : state;
            FacingRight = facingRight;
        }

        public MoveState StartState => (int)Saved == SpawnSpec.BattleState ? (MoveState)SpawnSpec.BattleStateAfter : Saved;

        public void Reset()
        {
            Saved = (MoveState)SpawnSpec.FirstState;
            FacingRight = SpawnSpec.FirstFacingRight;
        }
    }
}
