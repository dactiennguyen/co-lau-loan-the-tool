using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle;
using UnityEngine;
using K = Games.Core.Specs.BattleSkillSpec;
using X = Games.Core.Specs.SkillFxSpec;

namespace Games.UI.Screens
{
    interface ISkillFx
    {
        bool Running { get; }
        void Step();
        void Present();
        void Destroy();
    }

    sealed partial class SkillEffect : ISkillFx
    {
        readonly RectTransform _pivot;
        readonly SheetView _view;
        readonly SkillFx _family;
        readonly int _code;
        readonly Func<float, float, int, IBurst> _burst;
        readonly List<IBurst> _placed = new List<IBurst>();
        System.Random _rng;
        readonly float _px, _py;
        int _action, _tick, _delay, _anchor;
        float _a, _b, _p, _q, _vx, _vy, _accel, _speed, _g;
        bool _flip;

        public bool Running { get; private set; }

        public SkillEffect(Transform parent, SkillSpawn s, int screenWidth, Func<float, float, int, IBurst> burst)
        {
            _code = s.Sheet;
            _family = s.Fx;
            _burst = burst;
            _pivot = Bu.Node(parent, "Skill " + s.Sheet);
            _pivot.localScale = new Vector3(s.Scale, s.Scale, 1);
            Bu.At(_pivot, s.PivotX, s.PivotY);
            _px = s.PivotX;
            _py = s.PivotY;
            _view = new SheetView(_pivot, "Sheet", s.Sheet * K.Stride + K.SheetSuffix, X.SheetDivisor);
            _view.Hide();
            Start(s, screenWidth);
        }

        FxAction Act(int id) => _view.Sheet?.Action(id);

        float BoxW(int id) => (Act(id)?.Width ?? 0) / (float)X.SheetDivisor;
        float BoxH(int id) => (Act(id)?.Height ?? 0) / (float)X.SheetDivisor;

        void Play(int action)
        {
            if (action != _action) _tick = 0;
            _action = action;
        }

        bool Ended => Act(_action) == null || _tick >= Act(_action).Length - 1;

        static float Speed(float a, float b, int n) => Math.Abs(b - a) > n ? (int)(Math.Abs(b - a) / n) : 1;

        static float Toward(float a, float b, float v) => a < b ? Math.Min(b, a + v) : Math.Max(b, a - v);

        void Start(SkillSpawn s, int screenWidth)
        {
            Running = true;
            _a = s.X1;
            _b = s.Y1;
            _p = s.X2;
            _q = s.Y2;
            _delay = s.Delay;
            _action = -1;
            switch (_family)
            {
                case SkillFx.Projectile:
                    _flip = s.X1 < s.X2;
                    _vx = Speed(s.X1, s.X2, K.Flight);
                    _vy = Speed(s.Y1, s.Y2, K.Flight);
                    _anchor = Act(0)?.Anchor ?? X.AnchorBottomCenter;
                    Play(0);
                    break;
                case SkillFx.Ring:
                    _anchor = X.AnchorCenter;
                    Play(_delay > 0 ? 0 : 1);
                    break;
                case SkillFx.Drop:
                    Play(_delay >= 1 ? 1 : 0);
                    _a = s.X1 - BoxW(_action) / 2;
                    _b = s.Y1 - BoxH(_action);
                    _anchor = X.AnchorTopLeft;
                    break;
                case SkillFx.Still:
                    _delay = 0;
                    _flip = _code == X.IceSheet && s.X2 < screenWidth / 2f;
                    _anchor = X.AnchorBottomCenter;
                    Play(0);
                    _tick = -1;
                    break;
                case SkillFx.Lion:
                {
                    _delay = 0;
                    bool left = s.X2 < screenWidth / 2f;
                    _flip = left;
                    _anchor = left ? K.AnchorBottomLeft : K.AnchorBottomRight;
                    _a = left ? s.X2 - K.LionOffset : s.X2 + K.LionOffset;
                    _b = s.Y2;
                    _p = s.X2;
                    Play(1);
                    break;
                }
                case SkillFx.Palm:
                    _a = s.X1 - K.PalmBack;
                    _flip = !(_a < s.X2);
                    _p = _flip ? s.X2 - K.PalmFlip : s.X2;
                    _g = s.X2;
                    _anchor = X.AnchorLeftMiddle;
                    _speed = 0;
                    _accel = 0;
                    Play(1);
                    break;
                default:
                    StartMore(s);
                    break;
            }
        }

        public void Step()
        {
            if (!Running) return;
            switch (_family)
            {
                case SkillFx.Projectile:
                    if (_delay >= 1) { _delay--; return; }
                    if (_action == 0)
                    {
                        _a = Toward(_a, _p, _vx);
                        _b = Toward(_b, _q, _vy);
                        if (_a == _p && _b == _q)
                        {
                            if (_code == X.ColumnSheet)
                            {
                                _flip = false;
                                _anchor = X.OwnAnchor;
                            }
                            else _anchor = X.AnchorCenter;
                            Play(1);
                        }
                    }
                    else if (Ended) Running = false;
                    break;
                case SkillFx.Ring:
                    if (_delay >= 1)
                    {
                        if (--_delay == 0) Play(1);
                        break;
                    }
                    if (Ended) Running = false;
                    break;
                case SkillFx.Drop:
                    if (_delay >= 1) _delay--;
                    else if (_action == 1) Play(0);
                    else if (Ended) Running = false;
                    break;
                case SkillFx.Still:
                    if (Ended) Running = false;
                    break;
                case SkillFx.Lion:
                    if (_action == 1 && _tick == K.LionBurstTick) Bursts(_p, _b, K.LionRowFirst);
                    if (_action == 1 && Ended) Running = false;
                    break;
                case SkillFx.Palm:
                    if (_action == 1)
                    {
                        _accel++;
                        _speed += _accel;
                        _a = Toward(_a, _p, _speed);
                        if (_a != _p) break;
                        Bursts(_g, _b, K.PalmRowFirst);
                        Play(0);
                    }
                    if (_delay >= 1)
                    {
                        if (--_delay == 0) Play(1);
                    }
                    else Running = false;
                    break;
                default:
                    if (!StepMore()) return;
                    break;
            }
            _tick++;
        }

        void Bursts(float x, float y, int first)
        {
            System.Random rng = _rng ??= new System.Random(_code + (int)x);
            int slot = 0;
            for (int k = 0; k < K.Bursts; k++)
            {
                float row = y + first - K.BurstRow * k;
                foreach (int side in new[] { -1, 1 })
                {
                    int jx = rng.Next(int.MinValue, int.MaxValue) % K.BurstJitterX, jy = rng.Next(int.MinValue, int.MaxValue) % K.BurstJitterY;
                    Place(slot++, x + side * K.BurstSpread + jx, row + jy, rng.Next(K.BurstDelay));
                }
            }
        }

        // docs/app/battle-skills.md#vụ-nổ-phụ-sqke
        void Place(int slot, float x, float y, int wait)
        {
            IBurst old = slot < _placed.Count ? _placed[slot] : null;
            if (wait == 0 && old != null && old.Drawing)
            {
                old.MoveTo(x, y);
                return;
            }
            old?.Remove();
            IBurst fresh = _burst?.Invoke(x, y, wait);
            if (slot < _placed.Count) _placed[slot] = fresh;
            else _placed.Add(fresh);
        }

        internal System.Random Rng { set => _rng = value; }

        internal IReadOnlyList<IBurst> Placed => _placed;

        bool Hidden => !Running || Act(_action) == null
            || (_delay > 0 && _family == SkillFx.Projectile);

        internal int ShownAction => Hidden ? -1 : _action;

        internal int ShownStep => Hidden ? -1 : Act(_action).StepAt(_tick);

        public void Present()
        {
            if (Hidden)
            {
                _view.Hide();
                _frames?.Hide();
                return;
            }
            int step = Act(_action).StepAt(_tick);
            if (_family == SkillFx.Shock)
            {
                PresentShock(step);
                return;
            }
            _view.Show(_action, step, _a - _px, _b - _py, _flip, _anchor);
        }

        public void Destroy() => UnityEngine.Object.Destroy(_pivot.gameObject);
    }
}
