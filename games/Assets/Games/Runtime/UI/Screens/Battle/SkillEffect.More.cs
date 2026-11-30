using System;
using Games.Core.Battle;
using X = Games.Core.Specs.SkillFxSpec;

namespace Games.UI.Screens
{
    sealed partial class SkillEffect
    {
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
                        if (_delay >= 1 && --_delay == 0)
                        {
                            Play(0);
                            return false;
                        }
                    }
                    else if (_action == 0)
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
                case SkillFx.Pillar:
                    if (_delay >= 1)
                    {
                        if (--_delay == 0)
                        {
                            Play(0);
                            return false;
                        }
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
