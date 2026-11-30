using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        public int AttackElapsed { get; private set; }

        public int AttackBuffer { get; private set; }

        public long KeysCleared { get; private set; }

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
                    AttackBuffer = 0;
                    KeysCleared++;
                    return false;
                default:
                    AttackBuffer = PhysicsSpec.Buffer.AttackTicks;
                    return false;
            }
        }

        void BeginAttack()
        {
            AttackElapsed = 0;
            AttackBuffer = 0;
            KeysCleared++;
            _upLatch = false;
            Set(MoveState.Attack);
        }

        void AttackAnim()
        {
            if (State != MoveState.Attack) return;
            if (AttackElapsed >= MapAttack.Ticks - 1) Set(MoveState.Stand);
            AttackElapsed++;
        }

        bool BufferedAttack()
        {
            if (AttackBuffer > 0) AttackBuffer--;
            if (AttackBuffer == 0) return false;
            bool landed = State == MoveState.Land && StateTicks + 1 >= PhysicsSpec.LandTicks;
            if (State != MoveState.Stand && State != MoveState.Run && !landed) return false;
            BeginAttack();
            return true;
        }
    }
}
