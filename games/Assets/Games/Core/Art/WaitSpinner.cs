using Games.Core.Specs;

namespace Games.Core.Art
{
    // docs/app/checklist/09-skill-tab-layout.md#ô-quay-sqbt
    public sealed class WaitSpinner
    {
        float _acc;

        public int Index { get; private set; }

        public void Advance(float seconds)
        {
            if (seconds <= 0) return;
            _acc += seconds;
            if (_acc < WaitSpinnerSpec.Period) return;
            _acc -= WaitSpinnerSpec.Period;
            if (_acc >= WaitSpinnerSpec.Period) _acc = 0;
            Index = (Index + 1) % WaitSpinnerSpec.Slots;
        }

        public int Count => WaitSpinnerSpec.Steps.Length;

        public (int dx, int dy, int step) Piece(int i)
        {
            int slot = (Index + i) % WaitSpinnerSpec.Slots;
            return (WaitSpinnerSpec.SlotX[slot], WaitSpinnerSpec.SlotY[slot], WaitSpinnerSpec.Steps[i]);
        }
    }
}
