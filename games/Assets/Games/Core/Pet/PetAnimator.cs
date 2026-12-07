using System;
using Games.Core.Art;

namespace Games.Core.Pet
{
    public sealed class PetAnimator
    {
        readonly PetSheet _sheet;
        readonly PetRandom _random;
        // Remake-only stream (docs/app/character-sprites.md#thú-cưng-làm-lại-thêm): cues and actions never draw from _random,
        // so a pet no cue reaches runs exactly the native sequence.
        readonly PetRandom _cue;
        readonly long[] _cooldownUntil;
        bool _own;

        public int Mode, State, Step, Hold, Loops, Gap, IdleTicks, LastVariant = -1;
        public long Ticks;
        public bool SleepBlocked;

        /// <summary>
        /// Remake-only (docs/app/character-sprites.md#thú-cưng-làm-lại-thêm): emotes named in <see cref="PetSpec.Cue.EventOnly"/>
        /// never play at idle. Off by default so a bare animator runs the native 1.1.2 sequence; every pet shown in the game turns it on.
        /// </summary>
        public bool Reactive;

        bool IdleEmote(int s)
        {
            PetState st = _sheet.States[s];
            if (!st.Flavor) return false;
            return !Reactive || Array.IndexOf(PetSpec.Cue.EventOnly, st.Name) < 0;
        }

        public PetAnimator(PetSheet sheet, PetRandom random, int start, PetRandom? cue = null)
        {
            _sheet = sheet;
            _random = random;
            _cue = cue ?? PetRandom.Mix(start ^ PetSpec.Cue.Salt, sheet.Id);
            _cooldownUntil = new long[sheet.States.Count];
            ToBase(start);
            Gap = random.Range(sheet.GapMin, sheet.GapMax);
        }

        public int Frame => _sheet.FrameOf(State, Step);
        public bool Resting => Mode == PetSpec.Mode.Rest || Mode == PetSpec.Mode.Sleep;

        PetRandom Rng => _own ? _cue : _random;

        int NewHold()
        {
            int lo = _sheet.Hold(State, Step, true), hi = _sheet.Hold(State, Step, false);
            return Math.Max(1, Rng.Range(lo, hi));
        }

        void Enter(int state, int mode, bool own = false)
        {
            _own = own;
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
                Gap = own ? Rng.Range(done.GapMin, done.GapMax) : Rng.Range(_sheet.GapMin, _sheet.GapMax);
                _own = false;
                return;
            }
            Gap--;
            if (!Advance() || Gap > 0) return;
            if (TryEmote() || TrySleep(grounded)) return;
            TryVariant();
        }

        /// <summary>
        /// Remake-only event emote (<c>on</c> = <paramref name="cue"/>, never fired by 1.1.2): one eligible emote out of cooldown,
        /// picked evenly, then <c>chance</c>, like the idle_flavor pick but from the remake stream. A <see cref="PetSpec.Cue.Fixed"/>
        /// event plays its own emote instead. A moving pet ignores it
        /// (movement would cut it the same tick); a resting or sleeping pet wakes for it.
        /// </summary>
        public bool Cue(string cue)
        {
            if (Mode == PetSpec.Mode.Move || Mode == PetSpec.Mode.Act) return false;
            if (PetSpec.Cue.Fixed.TryGetValue(cue, out string[] names)) return CueFixed(names);
            int eligible = 0;
            foreach (int s in _sheet.Emotes)
                if (_sheet.Answers(s, cue) && _cooldownUntil[s] <= Ticks) eligible++;
            if (eligible == 0) return false;
            int pick = _cue.Below(eligible);
            int chosen = -1;
            foreach (int s in _sheet.Emotes)
            {
                if (!_sheet.Answers(s, cue) || _cooldownUntil[s] > Ticks) continue;
                if (pick-- == 0)
                {
                    chosen = s;
                    break;
                }
            }
            PetState st = _sheet.States[chosen];
            if (_cue.Unit() >= st.Chance) return false;
            _cooldownUntil[chosen] = Ticks + st.Cooldown;
            Enter(chosen, PetSpec.Mode.Emote, true);
            Loops = _cue.Range(st.LoopsMin, st.LoopsMax);
            SleepBlocked = false;
            return true;
        }

        /// <summary>
        /// Remake-only: may the pet join its owner's attack now? The <c>attack</c> state's <c>chance</c> and <c>cooldown</c>
        /// (none when the file omits it) gate it; a pet without that state always may.
        /// </summary>
        public bool MayStrike()
        {
            int s = _sheet.AttackIndex;
            if (s < 0) return true;
            PetState st = _sheet.States[s];
            if (_cooldownUntil[s] > Ticks || _cue.Unit() >= st.Chance) return false;
            _cooldownUntil[s] = Ticks + (st.CooldownSet ? st.Cooldown : 0);
            return true;
        }

        /// <summary>Loops of the attack state for one strike (1 without the state).</summary>
        public int StrikeLoops() => _sheet.AttackIndex < 0 ? 1 : Math.Max(1, _cue.Range(_sheet.States[_sheet.AttackIndex].LoopsMin, _sheet.States[_sheet.AttackIndex].LoopsMax));

        /// <summary>
        /// Remake-only action tick (play, lunge, strike): shows <paramref name="state"/>, holds from the remake stream.
        /// True when the state just finished a loop.
        /// </summary>
        public bool Act(int state)
        {
            Ticks++;
            IdleTicks = 0;
            if (Mode == PetSpec.Mode.Act && State == state) return Advance();
            Enter(state, PetSpec.Mode.Act, true);
            return false;
        }

        /// <summary>Ends an action: back to base step 0 with a new gap, both from the remake stream.</summary>
        public void Release()
        {
            if (Mode != PetSpec.Mode.Act) return;
            _own = true;
            ToBase(0);
            Gap = _cue.Range(_sheet.GapMin, _sheet.GapMax);
            _own = false;
            SleepBlocked = false;
        }

        // A fixed event: one of its named emotes, picked evenly, always (no chance, no cooldown); not restarted while it plays.
        bool CueFixed(string[] names)
        {
            if (Mode == PetSpec.Mode.Emote && Array.IndexOf(names, _sheet.States[State].Name) >= 0) return false;
            int eligible = 0;
            foreach (int s in _sheet.Emotes)
                if (Array.IndexOf(names, _sheet.States[s].Name) >= 0) eligible++;
            if (eligible == 0) return false;
            int pick = _cue.Below(eligible), chosen = -1;
            foreach (int s in _sheet.Emotes)
                if (Array.IndexOf(names, _sheet.States[s].Name) >= 0 && pick-- == 0)
                {
                    chosen = s;
                    break;
                }
            PetState st = _sheet.States[chosen];
            _cooldownUntil[chosen] = Ticks + st.Cooldown;
            Enter(chosen, PetSpec.Mode.Emote, true);
            Loops = _cue.Range(st.LoopsMin, st.LoopsMax);
            SleepBlocked = false;
            return true;
        }

        bool TryEmote()
        {
            int eligible = 0;
            foreach (int s in _sheet.Emotes)
                if (IdleEmote(s) && _cooldownUntil[s] <= Ticks) eligible++;
            if (eligible == 0) return false;
            int pick = _random.Below(eligible);
            int chosen = -1;
            foreach (int s in _sheet.Emotes)
            {
                if (!IdleEmote(s) || _cooldownUntil[s] > Ticks) continue;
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
