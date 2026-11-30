namespace Games.Core.World
{
    public sealed partial class PlatformBody
    {
        public int AttackElapsed { get; private set; }

        public int AttackStep => MapAttack.StepAt(AttackElapsed);

        public bool StartAttack()
        {
            if (Flying || !Grounded) return false;
            AttackElapsed = 0;
            Set(MoveState.Attack);
            return true;
        }

        void AttackTick()
        {
            AttackElapsed++;
            if (AttackElapsed >= MapAttack.Ticks) Set(MoveState.Stand);
        }
    }
}
