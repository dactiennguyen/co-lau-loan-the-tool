using System;
using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Skills;

namespace Games.UI.Screens
{
    sealed partial class SkillEffect
    {
        readonly List<ShockPiece> _shock = new List<ShockPiece>();
        FxFrames _frames;
        int[] _reach;

        void PresentShock(int step)
        {
            _view.Hide();
            _shock.Clear();
            ShockBolt.Build(step, (int)_x, (int)_y, _reach[Math.Min(Math.Max(_tick, 0), _reach.Length - 1)], _flip, _shock);
            _frames.Begin();
            foreach (ShockPiece p in _shock) _frames.Draw(p.Frame, p.X - _px, p.Y - _py, p.Clip, _flip, _anchor);
            _frames.End();
        }

        void StartMore(SkillSpawn s)
        {
            switch (_family)
            {
                case SkillFx.Phoenix:
                    _delay = 0;
                    _speed = 1;
                    Play(0);
                    _x = s.X1 - BoxW(0);
                    _y = s.Y1 - BoxH(0);
                    _targetY = s.Y2 - BoxH(0);
                    _anchor = Act(0)?.Anchor ?? SkillFxSpec.AnchorTopLeft;
                    break;
                case SkillFx.Shock:
                    _delay = 0;
                    _flip = !(s.X2 > s.X1);
                    _anchor = s.X2 > s.X1 ? SkillFxSpec.AnchorLeftMiddle : SkillFxSpec.AnchorRightMiddle;
                    Play(0);
                    _tick = -1;
                    _reach = ShockBolt.Reach(s.X1, s.X2);
                    _frames = new FxFrames(_pivot, "Shock", _view.Sheet, BattleArt.Load() != null ? BattleArt.Load().Picture(s.Sheet * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix) : null, SkillFxSpec.SheetDivisor);
                    break;
                case SkillFx.Bolt:
                {
                    bool right = s.X1 < s.X2;
                    _flip = !right;
                    _anchor = right ? SkillFxSpec.AnchorRightMiddle : SkillFxSpec.AnchorLeftMiddle;
                    _x = s.X1 + (right ? SkillFxSpec.BoltOffset : -SkillFxSpec.BoltOffset);
                    _speed = Math.Min(SkillFxSpec.BoltSpeedMax, (int)(Math.Abs(_x - s.X2) / SkillFxSpec.BoltSpeedDiv));
                    Play(_delay >= 1 ? SkillFxSpec.BoltWaitAction : 0);
                    break;
                }
                case SkillFx.Pillar:
                    _anchor = SkillFxSpec.AnchorBottomCenter;
                    Play(_delay > 0 ? 1 : 0);
                    if (_delay <= 0) _tick = -1;
                    break;
                case SkillFx.Poison:
                {
                    _delay = 0;
                    bool right = s.X1 < s.X2;
                    _flip = !right;
                    _anchor = right ? SkillFxSpec.AnchorRightMiddle : SkillFxSpec.AnchorLeftMiddle;
                    _x = s.X1 + (right ? SkillFxSpec.PoisonOffset : -SkillFxSpec.PoisonOffset);
                    _speed = (int)(Math.Abs(s.X2 - _x) / SkillFxSpec.PoisonSpeedDiv);
                    Play(0);
                    _tick = -1;
                    break;
                }
            }
        }

        void StepMore()
        {
            switch (_family)
            {
                case SkillFx.Phoenix:
                    if (_action == 0)
                    {
                        if (Ended) Play(1);
                    }
                    else
                    {
                        _speed += SkillFxSpec.PhoenixAccel;
                        _y = Toward(_y, _targetY, _speed);
                        if (_y == _targetY) Running = false;
                    }
                    break;
                case SkillFx.Shock:
                    if (_tick >= 0 && Ended) Running = false;
                    break;
                case SkillFx.Bolt:
                    if (_action == SkillFxSpec.BoltWaitAction)
                    {
                        if (_delay >= 1 && --_delay == 0) Play(0);
                    }
                    else if (_action == 0)
                    {
                        _x = Toward(_x, _targetX, _speed);
                        if (_x == _targetX) Play(1);
                    }
                    else if (Ended) Running = false;
                    break;
                case SkillFx.Pillar:
                    if (_delay >= 1)
                    {
                        if (--_delay == 0) Play(0);
                    }
                    else if (Ended) Running = false;
                    break;
                case SkillFx.Poison:
                    if (_action == 0)
                    {
                        _x = Toward(_x, _targetX, _speed);
                        if (_x == _targetX) Play(1);
                    }
                    else if (Ended) Running = false;
                    break;
            }
        }
    }
}
