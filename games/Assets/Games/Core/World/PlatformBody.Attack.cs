using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        public int AttackElapsed { get; private set; }

        public int AttackBuffer { get; private set; }

        public int AttackStep => MapAttack.StepAt(AttackElapsed);

        public bool StartAttack()
        {
            switch (State)
            {
                case MoveState.Stand:
                case MoveState.Run:
                    BeginAttack();
                    return true;
                case MoveState.Ladder:
                case MoveState.GrabLadder:
                case MoveState.LeaveLadder:
                    ClearKeys();
                    return false;
                default:
                    AttackBuffer = PhysicsSpec.Buffer.AttackTicks;
                    return false;
            }
        }

        // docs/app/events/06-map-mobs.md#chém-đệm
        void BeginAttack()
        {
            AttackElapsed = 0;
            Set(MoveState.Attack);
            ClearKeys();
            ReassertSide();
        }

        void AttackAnim()
        {
            if (State != MoveState.Attack) return;
            if (AttackElapsed >= MapAttack.Ticks - 1) Set(MoveState.Stand);
            AttackElapsed++;
        }

        // docs/app/events/06-map-mobs.md#cờ-phím
        bool BufferedAttack()
        {
            if (AttackBuffer > 0) AttackBuffer--;
            if (AttackBuffer == 0 || (State != MoveState.Stand && State != MoveState.Run)) return false;
            BeginAttack();
            return true;
        }
    }
}
