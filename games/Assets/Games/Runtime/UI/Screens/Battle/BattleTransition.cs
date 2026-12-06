using System;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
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
        readonly int _mobSheet;
        VsDialogView _dialog;
        BattleStart _start;
        long _lastTick = long.MinValue;
        bool _done, _switching, _rejected;

        public int Wait { get; private set; } = BattleVsSpec.ShowAfter;
        public int Ticks { get; private set; }
        public VsDialogView Dialog => _dialog;
        public BattleStart Start => _start;
        public event Action<BattleStart> Entered;
        public event Action Cancelled;

        /// <param name="immediate">
        /// Trận xếp hạng ở Đấu Trường: hộp VS dựng ngay lúc vào trận, không chờ <see cref="BattleVsSpec.ShowAfter"/> tick, và không có tiếng
        /// chém <c>atk_hit</c> (tiếng đó của nhát chém <c>sqir.a28</c>); <c>atk_vs</c> vẫn kêu ở hàm dựng hộp (<c>com.mh.sqlh.a(sqcd, sqcd, Z)</c>,
        /// docs/app/hud-windows.md#tab-đấu).
        /// </param>
        public BattleTransition(RectTransform parent, int width, int height, CharacterRecord player, CharacterOptionSet options, BattleTarget target, IBattleSource source, int mobSheet = -1,
            bool immediate = false)
        {
            _mobSheet = mobSheet;
            _parent = parent;
            _width = width;
            _height = height;
            _player = player;
            _options = options;
            _target = target;
            _source = source;
            if (!immediate) BattleSound.Play(BattleViewSpec.SoundHit);
            BattleSound.Play(BattleViewSpec.SoundVs);
            if (_source != null)
            {
                _source.Started += OnStarted;
                _source.Rejected += OnRejected;
                _source.Challenge(target, player);
            }
            if (immediate)
            {
                Wait = 0;
                _dialog = new VsDialogView(_parent, _width, _height, _player, _options, _target, _mobSheet, fullNames: true);
                _dialog.Model.Ready = _start != null;
            }
            GameTicker.Main.Add(TickPhase.Fx, Run);
        }

        void OnStarted(BattleStart s)
        {
            _start = s;
            if (_dialog != null) _dialog.Model.Ready = true;
        }

        // Online: server không mở trận (đứng xa quái, quái đang bị đánh…): hộp VS đóng như hết giờ chờ. Lời báo hiện qua Notice.
        void OnRejected(string text)
        {
            if (_start == null) _rejected = true;
        }

        void Run()
        {
            long now = GameTicker.LogicTick;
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
            // Tick có thể mở trận khác và huỷ hộp này (trận xếp hạng tới ngay sau khi thách quái bị từ chối): dừng, không thì
            // Cancelled của hộp cũ bỏ chạy trận mới.
            if (_done) return;
            if (_switching)
            {
                Finish();
                Entered?.Invoke(_start);
                return;
            }
            bool opened = false;
            if (Wait > 0 && --Wait == 0)
            {
                _dialog = new VsDialogView(_parent, _width, _height, _player, _options, _target, _mobSheet);
                _dialog.Model.Ready = _start != null;
                opened = true;
            }
            if (_rejected && _start == null)
            {
                Finish();
                Cancelled?.Invoke();
                return;
            }
            // docs/app/battle-transition.md#hộp-cập-nhật-từ-tick-sau
            if (_dialog == null || opened) return;
            _dialog.Step();
            if (_source == null && _dialog.Model.Ticks >= BattleViewSpec.DevTimeoutTicks) _dialog.Model.Expire();
            if (!_dialog.Model.Closed) return;
            if (!_dialog.Model.TimedOut && _start != null)
            {
                _switching = true;
                return;
            }
            Finish();
            Cancelled?.Invoke();
        }

        void Finish()
        {
            _done = true;
            GameTicker.Main.Remove(TickPhase.Fx, Run);
            if (_source != null)
            {
                _source.Started -= OnStarted;
                _source.Rejected -= OnRejected;
            }
            _dialog?.Destroy();
        }

        public void Dispose()
        {
            Entered = null;
            Cancelled = null;
            if (_done) return;
            Finish();
        }
    }
}
