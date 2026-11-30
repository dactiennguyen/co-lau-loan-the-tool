using System;
using Games.Core.Art;
using Games.Core.Specs;
using UnityEngine;
using K = Games.Core.Specs.BattleSkillSpec;

namespace Games.UI.Screens
{
    sealed class SkillEffect
    {
        public enum Family { Projectile, Ring, Drop, Still, Lion, Palm }

        readonly RectTransform _pivot;
        readonly SheetView _view;
        readonly Family _family;
        readonly int _code;
        readonly Action<float, float, int> _burst;
        int _action, _tick, _delay, _anchor;
        float _a, _b, _p, _q, _vx, _vy, _accel, _speed;
        bool _flip;
        readonly float _px, _py;

        public bool Running { get; private set; }

        public SkillEffect(Transform parent, int code, Family family, float scale, float pivotX, float pivotY, Action<float, float, int> burst)
        {
            _code = code;
            _family = family;
            _burst = burst;
            _pivot = Bu.Node(parent, "Skill " + code);
            _pivot.localScale = new Vector3(scale, scale, 1);
            Bu.At(_pivot, pivotX, pivotY);
            _px = _p = pivotX;
            _py = _q = pivotY;
            _view = new SheetView(_pivot, "Sheet", code * K.Stride + K.SheetSuffix, K.Open.SheetDivisor);
            _view.Hide();
        }

        FxAction Act(int id) => _view.Sheet?.Action(id);

        float BoxW(int id) => (Act(id)?.Width ?? 0) / (float)K.Open.SheetDivisor;
        float BoxH(int id) => (Act(id)?.Height ?? 0) / (float)K.Open.SheetDivisor;

        void Play(int action)
        {
            if (action != _action) _tick = 0;
            _action = action;
        }

        bool Ended => Act(_action) == null || _tick >= Act(_action).Length - 1;

        static float Speed(float a, float b, int n) => Math.Abs(b - a) > n ? (int)(Math.Abs(b - a) / n) : 1;

        static float Toward(float a, float b, float v) => a < b ? Math.Min(b, a + v) : Math.Max(b, a - v);

        public void Projectile(float x1, float y1, float x2, float y2, int delay)
        {
            Running = true;
            _a = x1;
            _b = y1;
            _p = x2;
            _q = y2;
            _flip = x1 < x2;
            _vx = Speed(x1, x2, K.Flight);
            _vy = Speed(y1, y2, K.Flight);
            _delay = delay;
            _anchor = Act(0)?.Anchor ?? K.AnchorBottomCenter;
            Play(0);
        }

        public void At(float x, float y, int delay, bool flip = false, int anchor = -1)
        {
            Running = true;
            _a = x;
            _b = y;
            _delay = delay;
            _flip = flip;
            _anchor = anchor >= 0 ? anchor : Act(0)?.Anchor ?? 0;
            switch (_family)
            {
                case Family.Ring:
                    Play(delay > 0 ? 0 : 1);
                    break;
                case Family.Drop:
                    Play(delay >= 1 ? 1 : 0);
                    _a = x - BoxW(_action) / 2;
                    _b = y - BoxH(_action);
                    _anchor = 0;
                    break;
                case Family.Lion:
                    _delay = 0;
                    Play(1);
                    break;
                default:
                    Play(0);
                    break;
            }
        }

        public void Palm(float x1, float y1, float tx, int wait)
        {
            Running = true;
            _a = x1 - K.PalmBack;
            _b = y1;
            _flip = !(_a < tx);
            _p = _flip ? tx - K.PalmFlip : tx;
            _anchor = K.AnchorLeftMiddle;
            _delay = wait;
            _speed = 0;
            _accel = 0;
            Play(1);
        }

        public void Step()
        {
            if (!Running) return;
            switch (_family)
            {
                case Family.Projectile:
                    if (_delay >= 1) { _delay--; return; }
                    if (_action == 0)
                    {
                        _a = Toward(_a, _p, _vx);
                        _b = Toward(_b, _q, _vy);
                        if (_a == _p && _b == _q)
                        {
                            _anchor = K.AnchorCenter;
                            Play(1);
                            return;
                        }
                    }
                    else if (Ended) Running = false;
                    break;
                case Family.Ring:
                case Family.Drop:
                    if (_delay >= 1)
                    {
                        if (--_delay == 0) Play(_family == Family.Ring ? 1 : 0);
                        break;
                    }
                    if (Ended) Running = false;
                    break;
                case Family.Still:
                    if (_delay >= 1) { _delay--; return; }
                    if (Ended) Running = false;
                    break;
                case Family.Lion:
                    if (_action == 1 && _tick == K.LionBurstTick) Bursts(_a, _b, K.LionRowFirst);
                    if (_action == 1 && Ended) Running = false;
                    break;
                case Family.Palm:
                    if (_action == 1)
                    {
                        _accel++;
                        _speed += _accel;
                        _a = Toward(_a, _p, _speed);
                        if (_a == _p)
                        {
                            Bursts(_p, _b, K.PalmRowFirst);
                            Play(0);
                            return;
                        }
                    }
                    else if (_delay >= 1) _delay--;
                    else Running = false;
                    break;
            }
            _tick++;
        }

        void Bursts(float x, float y, int first)
        {
            var rng = new System.Random(_code + (int)x);
            for (int k = 0; k < K.Bursts; k++)
            {
                float by = y + first - K.BurstRow * k + rng.Next(K.BurstJitterY);
                _burst?.Invoke(x - K.BurstSpread + rng.Next(K.BurstJitterX), by, rng.Next(K.BurstDelay));
                _burst?.Invoke(x + K.BurstSpread + rng.Next(K.BurstJitterX), by, rng.Next(K.BurstDelay));
            }
        }

        public void Present()
        {
            if (!Running || (_family != Family.Ring && _family != Family.Drop && _delay > 0) || Act(_action) == null)
            {
                _view.Hide();
                return;
            }
            int step = Act(_action).StepAt(_tick);
            _view.Show(_action, step, _a - _px, _b - _py, _flip, _anchor);
        }

        public void Destroy() => UnityEngine.Object.Destroy(_pivot.gameObject);
    }
}
