using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Skills;
using UnityEngine;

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
        float _x, _y, _targetX, _targetY, _vx, _vy, _accel, _speed, _burstX;
        bool _flip;

        public bool Running { get; private set; }

        public SkillEffect(Transform parent, SkillSpawn s, int screenWidth, Func<float, float, int, IBurst> burst)
        {
            _code = s.Sheet;
            _family = s.Fx;
            _burst = burst;
            _pivot = BattleUi.Node(parent, "Skill " + s.Sheet);
            _pivot.localScale = new Vector3(s.Scale, s.Scale, 1);
            BattleUi.At(_pivot, s.PivotX, s.PivotY);
            _px = s.PivotX;
            _py = s.PivotY;
            _view = new SheetView(_pivot, "Sheet", s.Sheet * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix, SkillFxSpec.SheetDivisor);
            _view.Hide();
            Start(s, screenWidth);
        }

        FxAction Act(int id) => _view.Sheet?.Action(id);

        int BoxW(int id) => (Act(id)?.Width ?? 0) / SkillFxSpec.SheetDivisor;
        int BoxH(int id) => (Act(id)?.Height ?? 0) / SkillFxSpec.SheetDivisor;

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
            _x = s.X1;
            _y = s.Y1;
            _targetX = s.X2;
            _targetY = s.Y2;
            _delay = s.Delay;
            _action = -1;
            switch (_family)
            {
                case SkillFx.Projectile:
                    _flip = s.X1 < s.X2;
                    _vx = Speed(s.X1, s.X2, BattleSkillSpec.Flight);
                    _vy = Speed(s.Y1, s.Y2, BattleSkillSpec.Flight);
                    _anchor = Act(0)?.Anchor ?? SkillFxSpec.AnchorBottomCenter;
                    Play(0);
                    break;
                case SkillFx.Ring:
                    _anchor = SkillFxSpec.AnchorCenter;
                    Play(_delay > 0 ? 0 : 1);
                    break;
                case SkillFx.Drop:
                    Play(_delay >= 1 ? 1 : 0);
                    _x = s.X1 - (BoxW(_action) >> 1);
                    _y = s.Y1 - BoxH(_action);
                    _anchor = SkillFxSpec.AnchorTopLeft;
                    break;
                case SkillFx.Still:
                    _delay = 0;
                    _flip = _code == SkillFxSpec.IceSheet && s.X2 < screenWidth / 2f;
                    _anchor = SkillFxSpec.AnchorBottomCenter;
                    Play(0);
                    _tick = -1;
                    break;
                case SkillFx.Lion:
                {
                    _delay = 0;
                    bool left = s.X2 < screenWidth / 2f;
                    _flip = left;
                    _anchor = left ? BattleSkillSpec.AnchorBottomLeft : BattleSkillSpec.AnchorBottomRight;
                    _x = left ? s.X2 - BattleSkillSpec.LionOffset : s.X2 + BattleSkillSpec.LionOffset;
                    _y = s.Y2;
                    _targetX = s.X2;
                    Play(1);
                    break;
                }
                case SkillFx.Palm:
                    _x = s.X1 - BattleSkillSpec.PalmBack;
                    _flip = !(_x < s.X2);
                    _targetX = _flip ? s.X2 - BattleSkillSpec.PalmFlip : s.X2;
                    _burstX = s.X2;
                    _anchor = SkillFxSpec.AnchorLeftMiddle;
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
                        _x = Toward(_x, _targetX, _vx);
                        _y = Toward(_y, _targetY, _vy);
                        if (_x == _targetX && _y == _targetY)
                        {
                            if (_code == SkillFxSpec.ColumnSheet)
                            {
                                _flip = false;
                                _anchor = SkillFxSpec.OwnAnchor;
                            }
                            else _anchor = SkillFxSpec.AnchorCenter;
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
                    if (_action == 1 && _tick == BattleSkillSpec.LionBurstTick) Bursts(_targetX, _y, BattleSkillSpec.LionRowFirst);
                    if (_action == 1 && Ended) Running = false;
                    break;
                case SkillFx.Palm:
                    if (_action == 1)
                    {
                        _accel++;
                        _speed += _accel;
                        _x = Toward(_x, _targetX, _speed);
                        if (_x != _targetX) break;
                        Bursts(_burstX, _y, BattleSkillSpec.PalmRowFirst);
                        Play(0);
                    }
                    if (_delay >= 1)
                    {
                        if (--_delay == 0) Play(1);
                    }
                    else Running = false;
                    break;
                default:
                    StepMore();
                    break;
            }
            _tick++;
        }

        void Bursts(float x, float y, int first)
        {
            System.Random rng = _rng ??= new System.Random(_code + (int)x);
            int slot = 0;
            for (int k = 0; k < BattleSkillSpec.Bursts; k++)
            {
                float row = y + first - BattleSkillSpec.BurstRow * k;
                foreach (int side in new[] { -1, 1 })
                {
                    int jx = rng.Next(int.MinValue, int.MaxValue) % BattleSkillSpec.BurstJitterX, jy = rng.Next(int.MinValue, int.MaxValue) % BattleSkillSpec.BurstJitterY;
                    Place(slot++, x + side * BattleSkillSpec.BurstSpread + jx, row + jy, rng.Next(BattleSkillSpec.BurstDelay));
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
            _view.Show(_action, step, _x - _px, _y - _py, _flip, _anchor);
        }

        public void Destroy() => UnityEngine.Object.Destroy(_pivot.gameObject);
    }
}
