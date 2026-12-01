using System;
using System.Collections.Generic;
using Games.Core.Battle;
using K = Games.Core.Specs.BattleSkillSpec;
using X = Games.Core.Specs.SkillFxSpec;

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
            ShockBolt.Build(step, (int)_a, (int)_b, _reach[Math.Min(Math.Max(_tick, 0), _reach.Length - 1)], _flip, _shock);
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
                    _a = s.X1 - BoxW(0);
                    _b = s.Y1 - BoxH(0);
                    _q = s.Y2 - BoxH(0);
                    _anchor = Act(0)?.Anchor ?? X.AnchorTopLeft;
                    break;
                case SkillFx.Shock:
                    _delay = 0;
                    _flip = !(s.X2 > s.X1);
                    _anchor = s.X2 > s.X1 ? X.AnchorLeftMiddle : X.AnchorRightMiddle;
                    Play(0);
                    _tick = -1;
                    _reach = ShockBolt.Reach(s.X1, s.X2);
                    _frames = new FxFrames(_pivot, "Shock", _view.Sheet, Bu.Art != null ? Bu.Art.Picture(s.Sheet * K.Stride + K.SheetSuffix) : null, X.SheetDivisor);
                    break;
                case SkillFx.Bolt:
                {
                    bool right = s.X1 < s.X2;
                    _flip = !right;
                    _anchor = right ? X.AnchorRightMiddle : X.AnchorLeftMiddle;
                    _a = s.X1 + (right ? X.BoltOffset : -X.BoltOffset);
                    _speed = Math.Min(X.BoltSpeedMax, (int)(Math.Abs(_a - s.X2) / X.BoltSpeedDiv));
                    Play(_delay >= 1 ? X.BoltWaitAction : 0);
                    break;
                }
                case SkillFx.Pillar:
                    _anchor = X.AnchorBottomCenter;
                    Play(_delay > 0 ? 1 : 0);
                    if (_delay <= 0) _tick = -1;
                    break;
                case SkillFx.Poison:
                {
                    _delay = 0;
                    bool right = s.X1 < s.X2;
                    _flip = !right;
                    _anchor = right ? X.AnchorRightMiddle : X.AnchorLeftMiddle;
                    _a = s.X1 + (right ? X.PoisonOffset : -X.PoisonOffset);
                    _speed = (int)(Math.Abs(s.X2 - _a) / X.PoisonSpeedDiv);
                    Play(0);
                    break;
                }
            }
        }

        bool StepMore()
        {
            switch (_family)
            {
                case SkillFx.Phoenix:
                    if (_action == 0)
                    {
                        if (Ended)
                        {
                            Play(1);
                            return false;
                        }
                    }
                    else
                    {
                        _speed += X.PhoenixAccel;
                        _b = Toward(_b, _q, _speed);
                        if (_b == _q) Running = false;
                    }
                    return true;
                case SkillFx.Shock:
                    if (_tick >= 0 && Ended) Running = false;
                    return true;
                case SkillFx.Bolt:
                    if (_action == X.BoltWaitAction)
                    {
                        if (_delay >= 1 && --_delay == 0) Play(0);
                    }
                    else if (_action == 0)
                    {
                        _a = Toward(_a, _p, _speed);
                        if (_a == _p) Play(1);
                    }
                    else if (Ended) Running = false;
                    return true;
                case SkillFx.Pillar:
                    if (_delay >= 1)
                    {
                        if (--_delay == 0) Play(0);
                    }
                    else if (Ended) Running = false;
                    return true;
                case SkillFx.Poison:
                    if (_action == 0)
                    {
                        _a = Toward(_a, _p, _speed);
                        if (_a == _p)
                        {
                            Play(1);
                            return false;
                        }
                    }
                    else if (Ended) Running = false;
                    return true;
            }
            return true;
        }
    }
}
