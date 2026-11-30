namespace Games.Core.World
{
    /// <summary>Trạng thái chém (sqlp.j = 4) của <see cref="PlatformBody"/>; luật và địa chỉ ở <see cref="MapAttack"/>.</summary>
    public sealed partial class PlatformBody
    {
        /// <summary>Số tick đã chém (0 ngay khi bấm): bước vẽ là <see cref="MapAttack.StepAt"/>(AttackElapsed).</summary>
        public int AttackElapsed { get; private set; }

        /// <summary>Bước động tác chém đang vẽ (động tác <see cref="MapAttack.Motion"/>).</summary>
        public int AttackStep => MapAttack.StepAt(AttackElapsed);

        /// <summary>
        /// Bấm chém: chỉ khi đang đứng hoặc chạy trên đất (sqlp.f(4)); trên không, trên thang hay đang chém thì bỏ qua. Đổi sang
        /// trạng thái 4, giữ hướng nhìn. [Đo code + Frida: trạng thái 4, hết hoạt ảnh thì về 0, chém được lúc đứng và lúc chạy (j 1 → 4), bấm lại khi đang chém bị bỏ. Còn mở: chém trên không, trên thang]
        /// </summary>
        public bool StartAttack()
        {
            if (Flying || !Grounded) return false;
            AttackElapsed = 0;
            Set(MoveState.Attack);
            return true;
        }

        /// <summary>
        /// Một tick của trạng thái 4: sqcf.a không đi, không rơi (không có nhánh cho 4); sqlp.a_() thấy hoạt ảnh hết bảng (sqci.c_())
        /// thì sqlp.f(0). Hết bảng sau <see cref="MapAttack.Ticks"/> tick.
        /// </summary>
        void AttackTick()
        {
            AttackElapsed++;
            if (AttackElapsed >= MapAttack.Ticks) Set(MoveState.Stand);
        }
    }
}
