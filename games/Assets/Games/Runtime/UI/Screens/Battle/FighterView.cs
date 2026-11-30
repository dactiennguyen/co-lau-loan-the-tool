using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using F = Games.Core.Specs.BattleFighterSpec;

namespace Games.UI.Screens
{
    sealed class FighterView
    {
        readonly RectTransform _node;
        readonly CharacterRig _rig;
        readonly FxView _mob;
        readonly FxSheet _sheet;
        readonly SheetView _rage, _shield, _ball;
        readonly bool _right;
        int _rageTick = -1, _shieldTick = -1, _textTick = -1;
        Image _text;

        public readonly FighterMotion Motion;

        public FighterView(Transform parent, Fighter f, int x, int y, bool right, CharacterRecord look, CharacterOptionSet options)
        {
            _right = right;
            int side = right ? 1 : 0;
            _node = Bu.Node(parent, right ? "Opponent" : "Player");
            if (f.IsMob)
            {
                MapEntityArt art = MapEntityArt.Load();
                _sheet = art != null ? art.Fx(f.Sprite) : null;
                if (_sheet != null) _mob = new FxView("Mob", _node, _sheet, art.Picture(f.Sprite), Bu.S * BattleViewSpec.Open.FighterScale);
                FxAction stand = _sheet?.Action(F.Idle);
                int w = stand != null ? Mathf.RoundToInt(stand.Width * FxViewSpec.PixelScale) : (int)PhysicsSpec.Width;
                int h = stand != null ? Mathf.RoundToInt(stand.Height * FxViewSpec.PixelScale) : (int)PhysicsSpec.Height;
                Motion = new FighterMotion(true, side, right ? x - w : x, y, w, h, m => _sheet?.Action(m)?.Length ?? 1, _sheet?.Actions.Length ?? 0);
            }
            else
            {
                CharacterSheets sheets = CharacterSheets.Load();
                if (sheets != null)
                {
                    _rig = new CharacterRig(_node, sheets, MapViewSpec.PictureScale * Bu.S * BattleViewSpec.Open.FighterScale) { FacingRight = !right };
                    _rig.SetAnchor(new Vector2(0, SpriteSpec.CanvasHeight), new Vector2(SpriteSpec.CanvasWidth, SpriteSpec.CanvasHeight));
                    if (look != null) _rig.Show(look, options ?? CharacterOptionSet.Default());
                }
                Motion = new FighterMotion(false, side, right ? x - F.Player.FrameW : x, y, F.Player.FrameW, F.Player.FrameH);
            }
            _rage = new SheetView(_node.parent, "Rage", F.Fx.Rage, BattleViewSpec.SheetDivisor);
            _shield = new SheetView(_node.parent, "Shield", F.Fx.Shield, BattleViewSpec.SheetDivisor);
            _ball = new SheetView(_node.parent, "Ball", F.Ball.Sheet, BattleViewSpec.SheetDivisor);
            _rage.Hide();
            _shield.Hide();
            _ball.Hide();
            Motion.Sound += Bu.Play;
            Motion.Effect += OnEffect;
            Motion.Text += OnText;
            Place();
        }

        public bool Busy => Motion.Busy;

        public bool Leading => Motion.Leading;

        public (float x, float y, float w, float h) Box => (Motion.X, Motion.Y - Motion.H, Motion.W, Motion.H);

        public void Attack(FighterView target, int hits, int flag, bool rage) =>
            Motion.Attack(target.Motion, hits, flag == F.Flags.Miss, flag == F.Flags.Block, flag == F.Flags.Heavy, rage, flag == F.Flags.Slash);

        public void Die() => Motion.Die();

        public void Cast() => Motion.Cast();

        public void ToFront() => _node.SetAsLastSibling();

        void OnEffect(int code)
        {
            if (code == F.Fx.Rage) _rageTick = 0;
            else if (code == F.Fx.Shield) _shieldTick = 0;
        }

        void OnText(string key)
        {
            if (_text != null) Object.Destroy(_text.gameObject);
            _text = Bu.Img(_node.parent, "Text " + key, key, 0, 0);
            _textTick = 0;
        }

        public void Step()
        {
            Motion.Step();
            if (_rageTick >= 0) _rageTick++;
            if (_shieldTick >= 0) _shieldTick++;
            if (_textTick >= 0 && ++_textTick > F.Fx.TextTicks)
            {
                _textTick = -1;
                if (_text != null) Object.Destroy(_text.gameObject);
                _text = null;
            }
            Place();
        }

        void Place()
        {
            FighterMotion m = Motion;
            float cx = m.X + m.W / 2f + (_right ? F.Fx.Side : -F.Fx.Side), fy = m.Y + F.Fx.Below;
            if (_rig != null)
            {
                Bu.At(_node, m.X, m.Y);
                int motion = m.Motion;
                int[] steps = FighterMotion.PlayerSteps(motion);
                int step = motion == F.Player.StandMotion ? steps[m.Tick % steps.Length] : steps[Mathf.Min(m.Tick, steps.Length - 1)];
                _rig.Pose(motion, step);
            }
            else if (_mob != null)
            {
                Bu.At(_node, m.X, m.Y);
                FxAction a = _sheet.Action(m.State) ?? _sheet.Action(_sheet.Actions.Length - 1);
                if (a != null)
                {
                    float h = a.Height * FxViewSpec.PixelScale;
                    _mob.Root.anchoredPosition = new Vector2(0, h) * Bu.S;
                    bool flip = !_right ^ m.FacingAway;
                    _mob.Show(a, a.StepAt(m.Tick), flip);
                }
            }
            _rageTick = ShowSheet(_rage, _rageTick, F.Open.RageLastAction, cx, fy);
            _shieldTick = ShowSheet(_shield, _shieldTick, 0, cx, fy);
            if (m.BallTick >= 0) _ball.Show(F.Ball.Action, _ball.Action(F.Ball.Action)?.StepAt(m.BallTick) ?? -1, m.X, m.Y, !_right);
            else _ball.Hide();
            if (_text != null)
            {
                Vector2 size = Bu.Art != null ? Bu.Art.Size(_text.name.Substring(5)) : Vector2.zero;
                Bu.Box(_text.rectTransform, m.X + m.W / 2f - size.x / 2, m.Y - m.H + F.Fx.TextDrop - _textTick - size.y / 2, size.x, size.y);
            }
        }

        static int ShowSheet(SheetView v, int tick, int last, float x, float y)
        {
            if (tick < 0) return tick;
            int t = tick;
            for (int action = 0; action <= last; action++)
            {
                FxAction a = v.Action(action);
                if (a == null) break;
                if (t < a.Length)
                {
                    v.Show(action, a.StepAt(t), x, y);
                    return tick;
                }
                t -= a.Length;
            }
            v.Hide();
            return -1;
        }
    }
}
