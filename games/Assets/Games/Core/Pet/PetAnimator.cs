using System;
using Games.Core.Art;

namespace Games.Core.Pet
{
    public sealed class PetAnimator
    {
        readonly PetSheet _sheet;
        readonly PetRandom _random;
        readonly long[] _cooldownUntil;

        public int Mode, State, Step, Hold, Loops, Gap, IdleTicks, LastVariant = -1;
        public long Ticks;
        public bool SleepBlocked;

        public PetAnimator(PetSheet sheet, PetRandom random, int start)
        {
            _sheet = sheet;
            _random = random;
            _cooldownUntil = new long[sheet.States.Count];
            ToBase(start);
            Gap = random.Range(sheet.GapMin, sheet.GapMax);
        }

        public int Frame => _sheet.FrameOf(State, Step);
        public bool Resting => Mode == PetSpec.Mode.Rest || Mode == PetSpec.Mode.Sleep;

        int NewHold()
        {
            int lo = _sheet.Hold(State, Step, true), hi = _sheet.Hold(State, Step, false);
            return Math.Max(1, _random.Range(lo, hi));
        }

        void Enter(int state, int mode)
        {
            Mode = mode;
            State = state;
            Step = 0;
            Hold = NewHold();
        }

        void ToBase(int start)
        {
            Mode = PetSpec.Mode.Base;
            State = _sheet.BaseIndex;
            int n = _sheet.States[State].Frames.Length;
            Step = ((start % n) + n) % n;
            Hold = NewHold();
        }

        bool Advance()
        {
            if (--Hold >= 1) return false;
            bool looped = false;
            if (++Step >= _sheet.States[State].Frames.Length)
            {
                Step = 0;
                looped = true;
            }
            Hold = NewHold();
            return looped;
        }

        int StateFor(int motion)
        {
            if (_sheet.Flies) return _sheet.MoveIndex;
            int s = motion == PetSpec.Motion.Jump ? _sheet.JumpIndex
                : motion == PetSpec.Motion.Fly ? _sheet.FlyIndex
                : motion == PetSpec.Motion.Hang ? _sheet.HangIndex
                : _sheet.MoveIndex;
            return s >= 0 ? s : _sheet.MoveIndex;
        }

        public void Tick(int motion, bool calm, bool grounded)
        {
            Ticks++;
            if (motion != PetSpec.Motion.Idle)
            {
                IdleTicks = 0;
                SleepBlocked = false;
                int s = StateFor(motion);
                if (Mode != PetSpec.Mode.Move || State != s) Enter(s, PetSpec.Mode.Move);
                else Advance();
                return;
            }
            if (Mode == PetSpec.Mode.Move)
            {
                ToBase(0);
                Gap = _random.Range(_sheet.GapMin, _sheet.GapMax);
            }
            IdleTicks = calm ? IdleTicks + 1 : 0;
            if (!calm && Resting)
            {
                ToBase(0);
                Gap = _random.Range(_sheet.GapMin, _sheet.GapMax);
            }
            if (Mode == PetSpec.Mode.Rest)
            {
                Advance();
                if (grounded) EnterSleep();
                return;
            }
            if (Mode == PetSpec.Mode.Variant || Mode == PetSpec.Mode.Emote || Mode == PetSpec.Mode.Sleep)
            {
                if (!Advance() || --Loops > 0) return;
                PetState done = _sheet.States[State];
                bool own = Mode != PetSpec.Mode.Emote && done.GapMin >= 0;
                ToBase(0);
                Gap = own ? _random.Range(done.GapMin, done.GapMax) : _random.Range(_sheet.GapMin, _sheet.GapMax);
                return;
            }
            Gap--;
            if (!Advance() || Gap > 0) return;
            if (TryEmote() || TrySleep(grounded)) return;
            TryVariant();
        }

        bool TryEmote()
        {
            int eligible = 0;
            foreach (int s in _sheet.Emotes)
                if (_sheet.States[s].Flavor && _cooldownUntil[s] <= Ticks) eligible++;
            if (eligible == 0) return false;
            int pick = _random.Below(eligible);
            int chosen = -1;
            foreach (int s in _sheet.Emotes)
            {
                if (!_sheet.States[s].Flavor || _cooldownUntil[s] > Ticks) continue;
                if (pick-- == 0)
                {
                    chosen = s;
                    break;
                }
            }
            PetState st = _sheet.States[chosen];
            if (_random.Unit() >= st.Chance) return false;
            _cooldownUntil[chosen] = Ticks + st.Cooldown;
            Enter(chosen, PetSpec.Mode.Emote);
            Loops = _random.Range(st.LoopsMin, st.LoopsMax);
            SleepBlocked = false;
            return true;
        }

        bool TrySleep(bool grounded)
        {
            if (_sheet.SleepIndex < 0 || IdleTicks < _sheet.SleepAfter || SleepBlocked) return false;
            double sleep = _sheet.States[_sheet.SleepIndex].Weight, total = sleep;
            foreach (int s in _sheet.Variants) total += _sheet.States[s].Weight;
            if (_random.Unit() * total >= sleep) return false;
            SleepBlocked = true;
            if (grounded) EnterSleep();
            else Mode = PetSpec.Mode.Rest;
            return true;
        }

        void EnterSleep()
        {
            PetState st = _sheet.States[_sheet.SleepIndex];
            Enter(_sheet.SleepIndex, PetSpec.Mode.Sleep);
            Loops = _random.Range(st.LoopsMin, st.LoopsMax);
        }

        void TryVariant()
        {
            if (_sheet.Variants.Count == 0) return;
            int chosen = _sheet.Variants[0];
            if (_sheet.Variants.Count >= 2)
            {
                double total = 0;
                foreach (int s in _sheet.Variants)
                    if (s != LastVariant) total += _sheet.States[s].Weight;
                double r = _random.Unit() * total;
                foreach (int s in _sheet.Variants)
                {
                    if (s == LastVariant) continue;
                    chosen = s;
                    r -= _sheet.States[s].Weight;
                    if (r <= 0) break;
                }
            }
            PetState st = _sheet.States[chosen];
            Enter(chosen, PetSpec.Mode.Variant);
            Loops = _random.Range(st.LoopsMin, st.LoopsMax);
            LastVariant = chosen;
            SleepBlocked = false;
        }
    }
}
