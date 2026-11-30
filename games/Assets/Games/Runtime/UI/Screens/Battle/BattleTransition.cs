using System;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class BattleTransition
    {
        readonly RectTransform _parent;
        readonly int _width, _height;
        readonly CharacterRecord _player;
        readonly CharacterOptionSet _options;
        readonly BattleTarget _target;
        readonly IBattleSource _source;
        VsDialogView _dialog;
        BattleStart _start;
        long _lastTick = long.MinValue;
        bool _done;

        public int Wait { get; private set; } = BattleVsSpec.ShowAfter;
        public int Ticks { get; private set; }
        public VsDialogView Dialog => _dialog;
        public BattleStart Start => _start;
        public event Action<BattleStart> Entered;
        public event Action Cancelled;

        public BattleTransition(RectTransform parent, int width, int height, CharacterRecord player, CharacterOptionSet options, BattleTarget target, IBattleSource source)
        {
            _parent = parent;
            _width = width;
            _height = height;
            _player = player;
            _options = options;
            _target = target;
            _source = source;
            Bu.Play(BattleViewSpec.SoundHit);
            Bu.Play(BattleViewSpec.SoundVs);
            if (_source != null)
            {
                _source.Started += OnStarted;
                _source.Challenge(target, player);
            }
            GameTicker.Main.Add(TickPhase.Fx, Run);
        }

        void OnStarted(BattleStart s)
        {
            _start = s;
            if (_dialog != null) _dialog.Model.Ready = true;
        }

        void Run()
        {
            long now = GameTicker.Main.Tick;
            if (_lastTick == long.MinValue) _lastTick = now;
            long steps = Math.Min(now - _lastTick, BattleFlowSpec.MaxStepsPerFrame);
            _lastTick = now;
            for (long i = 0; i < steps && !_done; i++) Step();
            _dialog?.Present();
        }

        public void Step()
        {
            if (_done) return;
            Ticks++;
            _source?.Tick();
            if (Wait > 0 && --Wait == 0)
            {
                _dialog = new VsDialogView(_parent, _width, _height, _player, _options, _target);
                _dialog.Model.Ready = _start != null;
            }
            if (_dialog == null) return;
            _dialog.Step();
            if (_source == null && _dialog.Model.Ticks >= BattleViewSpec.DevTimeoutTicks) _dialog.Model.Expire();
            if (!_dialog.Model.Closed) return;
            Finish();
            if (_dialog.Model.TimedOut || _start == null) Cancelled?.Invoke();
            else Entered?.Invoke(_start);
        }

        void Finish()
        {
            _done = true;
            GameTicker.Main.Remove(TickPhase.Fx, Run);
            if (_source != null) _source.Started -= OnStarted;
            _dialog?.Destroy();
        }

        public void Dispose()
        {
            if (_done) return;
            Finish();
        }
    }
}
