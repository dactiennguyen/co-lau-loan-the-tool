using S = Games.Core.Specs.WaitSpinnerSpec;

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
            if (_acc < S.Period) return;
            _acc -= S.Period;
            if (_acc >= S.Period) _acc = 0;
            Index = (Index + 1) % S.Slots;
        }

        public int Count => S.Steps.Length;

        public (int dx, int dy, int step) Piece(int i)
        {
            int slot = (Index + i) % S.Slots;
            return (S.SlotX[slot], S.SlotY[slot], S.Steps[i]);
        }
    }
}
