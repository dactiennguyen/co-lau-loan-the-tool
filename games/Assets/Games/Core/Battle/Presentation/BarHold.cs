namespace Games.Core.Battle.Presentation
{
    public sealed class BarHold
    {
        public int Side { get; private set; }
        public int Ticks { get; private set; }

        public static int Merge(int held, int ticks) => held == 0 ? ticks : held < ticks ? (held + ticks) >> 1 : held;

        public void Struck(int side, int ticks)
        {
            Side = side;
            Ticks = Merge(Ticks, ticks);
        }

        public void Bars(int ticks) => Ticks = Merge(Ticks, ticks);

        public bool Consume(int side)
        {
            if (side != Side || Ticks < 1) return false;
            Ticks--;
            return true;
        }
    }
}
