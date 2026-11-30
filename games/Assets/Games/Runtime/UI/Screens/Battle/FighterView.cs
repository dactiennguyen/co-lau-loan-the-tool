using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class FighterView
    {
        const int Stand = 0, Slash = 2, Dying = 4;

        readonly RectTransform _node;
        readonly CharacterRig _rig;
        readonly FxView _mob;
        readonly FxSheet _sheet;
        readonly bool _right;
        readonly int _homeX, _homeY;
        int _x, _y, _lungeX, _lungeTicks, _slashTicks, _state;
        long _stateTick, _tick;

        public FighterView(Transform parent, Fighter f, int x, int y, bool right, CharacterRecord look, CharacterOptionSet options)
        {
            _right = right;
            _homeX = _x = x;
            _homeY = _y = y;
            _node = Bu.Node(parent, right ? "Opponent" : "Player");
            if (f.IsMob)
            {
                MapEntityArt art = MapEntityArt.Load();
                _sheet = art != null ? art.Fx(f.Sprite) : null;
                if (_sheet != null) _mob = new FxView("Mob", _node, _sheet, art.Picture(f.Sprite), Bu.S * BattleViewSpec.Open.FighterScale);
            }
            else
            {
                CharacterSheets sheets = CharacterSheets.Load();
                if (sheets != null)
                {
                    _rig = new CharacterRig(_node, sheets, MapViewSpec.PictureScale * Bu.S * BattleViewSpec.Open.FighterScale) { FacingRight = !right };
                    _rig.SetAnchor(MapViewSpec.Anchor.Left, MapViewSpec.Anchor.Right);
                    if (look != null) _rig.Show(look, options ?? CharacterOptionSet.Default());
                    _rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
                }
            }
            Place();
        }

        public bool Busy => _lungeTicks > 0 || _slashTicks > 0;

        public (float x, float y, float w, float h) Box
        {
            get
            {
                if (_mob != null && _sheet?.Action(Stand) is FxAction a)
                {
                    float w = a.Width * FxViewSpec.PixelScale, h = a.Height * FxViewSpec.PixelScale;
                    return (_x - w / 2, _y - h, w, h);
                }
                float top = _rig != null ? _rig.FrameTopAbove : PhysicsSpec.Height;
                return (_x - PhysicsSpec.Width / 2, _y - top, PhysicsSpec.Width, top);
            }
        }

        public void Lunge(int targetX)
        {
            _lungeX = targetX + (_right ? BattleViewSpec.Open.LungeGap : -BattleViewSpec.Open.LungeGap);
            _lungeTicks = BattleFlowSpec.Open.LungeTicks;
        }

        public void Die() => SetState(Dying);

        void SetState(int s)
        {
            _state = s;
            _stateTick = _tick;
        }

        public void Step()
        {
            _tick++;
            if (_lungeTicks > 0)
            {
                int step = System.Math.Max(1, System.Math.Abs(_lungeX - _x) / _lungeTicks);
                _x = _x < _lungeX ? System.Math.Min(_lungeX, _x + step) : System.Math.Max(_lungeX, _x - step);
                if (--_lungeTicks == 0)
                {
                    _slashTicks = MotionSpec.AttackSteps.Length;
                    if (_rig != null) _rig.Play(AttackSpec.Motion, MotionSpec.AttackSteps, false);
                    if (_mob != null) SetState(Slash);
                }
            }
            else if (_slashTicks > 0 && --_slashTicks == 0)
            {
                _x = _homeX;
                if (_rig != null) _rig.Play(CharacterRigSpec.Stand, MotionSpec.Stand);
                if (_mob != null && _state == Slash) SetState(Stand);
            }
            Place();
        }

        void Place()
        {
            Bu.At(_node, _x, _y);
            if (_mob == null || _sheet == null) return;
            FxAction a = _sheet.Action(_state) ?? _sheet.Action(Stand);
            if (a == null) return;
            float w = a.Width * FxViewSpec.PixelScale, h = a.Height * FxViewSpec.PixelScale;
            _mob.Root.anchoredPosition = new Vector2(-w / 2, h) * Bu.S;
            _mob.Show(a, a.StepAt(_tick - _stateTick), _right == false);
        }
    }
}
