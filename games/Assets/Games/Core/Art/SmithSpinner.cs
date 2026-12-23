namespace Games.Core.Art
{
    /// <summary>
    /// Nhịp của hình búa đập đe <c>com.g.t.sqz</c> (<see cref="SmithSpinnerSpec"/>): đếm nhịp như <c>sqdf.a(delta, 0.04)</c>,
    /// trả vị trí trong bảng nhịp của búa và của đốm lửa (−1 khi không vẽ đốm lửa).
    /// </summary>
    public sealed class SmithSpinner
    {
        float _acc;

        /// <summary>Số lần <c>sqbj.a_()</c> đã chạy.</summary>
        public int Tick { get; private set; }

        public void Advance(float seconds)
        {
            if (seconds <= 0) return;
            _acc += seconds;
            if (_acc < SmithSpinnerSpec.Period) return;
            _acc -= SmithSpinnerSpec.Period;
            if (_acc >= SmithSpinnerSpec.Period) _acc = 0;
            Tick++;
        }

        int Cycle => SmithSpinnerSpec.TicksPerStep * SmithSpinnerSpec.HammerLength;

        /// <summary>Vị trí trong bảng nhịp động tác búa (<c>sqfa.o</c>).</summary>
        public int Hammer => Tick / SmithSpinnerSpec.TicksPerStep % SmithSpinnerSpec.HammerLength;

        /// <summary>Vị trí trong bảng nhịp đốm lửa, −1 khi chưa có hay chưa tới lúc vẽ.</summary>
        public int Spark
        {
            get
            {
                int t = Tick % Cycle - SmithSpinnerSpec.SparkFirstTick;
                return t >= 0 && t < SmithSpinnerSpec.SparkLength * SmithSpinnerSpec.TicksPerStep ? t / SmithSpinnerSpec.TicksPerStep : -1;
            }
        }

        /// <summary>Góc trên trái đốm lửa so với góc búa: <c>sqbj.a(W, w)</c> = W − w − w/2, <c>sqbj.b(H, h)</c> = (H − h)/2 + 5.</summary>
        public static (int x, int y) SparkOrigin(int hammerW, int hammerH, int sparkW, int sparkH) =>
            (hammerW - sparkW - sparkW / 2, (hammerH - sparkH) / 2 + SmithSpinnerSpec.SparkDown);
    }
}
