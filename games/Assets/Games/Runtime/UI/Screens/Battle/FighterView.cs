using System.Collections.Generic;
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
        readonly LegacyImages _slash;
        readonly RectTransform _sparkRoot;
        readonly Image _shadow;
        readonly float _shadowH;
        readonly List<(HitSpark spark, SheetView view)> _sparks = new List<(HitSpark, SheetView)>();
        readonly System.Random _rng;
        readonly bool _right;
        int _rageTick = -1, _shieldTick = -1, _textTick = -1, _slashTick = -1;
        float _slashX, _slashY;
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
                if (_sheet != null) _mob = new FxView("Mob", _node, _sheet, art.Picture(f.Sprite), Bu.S);
                FxAction stand = _sheet?.Action(F.Idle);
                int w = stand != null ? Mathf.RoundToInt(stand.Width * FxViewSpec.PixelScale) : (int)PhysicsSpec.Width;
                int h = stand != null ? Mathf.RoundToInt(stand.Height * FxViewSpec.PixelScale) : (int)PhysicsSpec.Height;
                Motion = new FighterMotion(true, side, right ? x - w : x, y, w, h, m => _sheet?.Action(m)?.Length ?? 1, _sheet?.Actions.Length ?? 0);
            }
            else
            {
                _shadow = Bu.Img(parent, "Shadow", F.Shadow.Key, 0, 0);
                _shadow.transform.SetAsFirstSibling();
                Vector2 art = Bu.Art != null ? Bu.Art.Size(F.Shadow.Key) : Vector2.zero;
                _shadowH = art.x > 0 ? F.Shadow.W * art.y / art.x : 0;
                CharacterSheets sheets = CharacterSheets.Load();
                if (sheets != null)
                {
                    _rig = new CharacterRig(_node, sheets, MapViewSpec.PictureScale * Bu.S) { FacingRight = !right };
                    _rig.SetAnchor(new Vector2(0, SpriteSpec.CanvasHeight), new Vector2(SpriteSpec.CanvasWidth, SpriteSpec.CanvasHeight));
                    if (look != null) _rig.Show(look, options ?? CharacterOptionSet.Default());
                }
                Motion = new FighterMotion(false, side, right ? x - F.Player.FrameW : x, y, F.Player.FrameW, F.Player.FrameH);
            }
            _rng = new System.Random(side + 1);
            _sparkRoot = Bu.Node(_node.parent.parent, right ? "Opponent Sparks" : "Player Sparks");
            _rage = new SheetView(_node.parent, "Rage", F.Fx.Rage, BattleViewSpec.SheetDivisor);
            _slash = new LegacyImages(_node.parent, "Slash Mark");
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
            Motion.Attack(target.Motion, hits - F.Spark.Trim, flag == F.Flags.Miss, flag == F.Flags.Block, flag == F.Flags.Heavy, rage, flag == F.Flags.Slash);

        public void Struck(int hits, (float x, float y) hpBar)
        {
            float edge = hpBar.x + (_right ? -BattleLayoutSpec.Side.HpW : BattleLayoutSpec.Side.HpW) / 2f;
            for (int i = 0; i < F.Spark.Count; i++)
            {
                var view = new SheetView(_sparkRoot, "Spark", F.Spark.Sheet, BattleViewSpec.SheetDivisor);
                view.Hide();
                _sparks.Add((HitSpark.Spawn(Mathf.RoundToInt(edge), Mathf.RoundToInt(hpBar.y), hits - F.Spark.Trim, _rng), view));
            }
        }

        public void Rehome(int x, int y)
        {
            int home = _right ? x - Motion.W : x;
            Motion.Shift(home - Motion.HomeX, y - Motion.HomeY);
            Place();
        }

        public void Say(string key) => OnText(key);

        public void Die() => Motion.Die();

        public void Cast() => Motion.Cast();

        public void ToFront() => _node.SetAsLastSibling();

        void OnEffect(int code)
        {
            if (code == F.Fx.Rage) _rageTick = 0;
            else if (code == F.Flags.Slash)
            {
                _slashTick = 0;
                _slashX = Motion.X + Motion.W / 2f + (_right ? F.Fx.Side : -F.Fx.Side);
                _slashY = Motion.Y + F.Fx.Below;
            }
            else if (code == F.Fx.Shield) _shieldTick = 0;
        }

        void OnText(string key)
        {
            if (_text != null) Object.Destroy(_text.gameObject);
            _text = Bu.Img(_node.parent, "Text " + key, key, 0, 0);
            _text.transform.SetSiblingIndex(_slash.Root.GetSiblingIndex());
            _textTick = 0;
        }

        public void Step()
        {
            Motion.Step();
            for (int i = _sparks.Count - 1; i >= 0; i--)
            {
                _sparks[i].spark.Step();
                if (!_sparks[i].spark.Done) continue;
                Object.Destroy(_sparks[i].view.Root.gameObject);
                _sparks.RemoveAt(i);
            }
            if (_rageTick >= 0) _rageTick++;
            if (_slashTick >= 0 && ++_slashTick >= F.SlashMark.Ticks.Length) _slashTick = -1;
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
            if (_shadow != null) Bu.Box(_shadow.rectTransform, m.X + m.W / 2f - F.Shadow.W / 2f, m.HomeY - F.Shadow.Drop, F.Shadow.W, _shadowH);
            if (_rig != null)
            {
                Grow(m);
                int motion = m.Motion;
                int[] steps = FighterMotion.PlayerSteps(motion);
                int step = motion == F.Player.StandMotion ? steps[m.Tick % steps.Length] : steps[Mathf.Min(m.Tick, steps.Length - 1)];
                _rig.Pose(motion, step);
            }
            else if (_mob != null)
            {
                Grow(m);
                FxAction a = _sheet.Action(m.State) ?? _sheet.Action(_sheet.Actions.Length - 1);
                if (a != null)
                {
                    float h = a.Height * FxViewSpec.PixelScale;
                    _mob.Root.anchoredPosition = new Vector2(0, h) * Bu.S;
                    bool flip = !_right ^ m.FacingAway;
                    _mob.Show(a, a.StepAt(m.Tick), flip);
                }
            }
            foreach ((HitSpark spark, SheetView view) in _sparks)
            {
                if (spark.Visible) view.ShowTick(F.Spark.Action, spark.Frame, spark.X, spark.Y);
                else view.Hide();
            }
            _rageTick = ShowSheet(_rage, _rageTick, F.Open.RageLastAction, cx, fy);
            _shieldTick = ShowSheet(_shield, _shieldTick, 0, cx, fy);
            _slash.Begin();
            if (_slashTick >= 0)
            {
                int[] f = F.SlashMark.Frames[F.SlashMark.Ticks[_slashTick]];
                _slash.Draw(F.SlashMark.Image.ToString(), new Rect(f[0], f[1], f[2], f[3]), 0, _slashX - F.SlashMark.W / 2f + f[4], _slashY - F.SlashMark.H + f[5],
                    SkillFxSpec.AnchorTopLeft);
            }
            _slash.End();
            if (m.BallTick >= 0) _ball.Show(F.Ball.Action, _ball.Action(F.Ball.Action)?.StepAt(m.BallTick) ?? -1, m.X, m.Y, !_right);
            else _ball.Hide();
            if (_text != null)
            {
                Vector2 size = Bu.Art != null ? Bu.Art.Size(_text.name.Substring(5)) : Vector2.zero;
                Bu.Box(_text.rectTransform, m.X + m.W / 2f - size.x / 2, m.Y - m.H + F.Fx.TextDrop - _textTick - size.y / 2, size.x, size.y);
            }
        }

        void Grow(FighterMotion m)
        {
            float k = BattleGeometry.FighterScale(HudPrefs.CharacterScale);
            _node.localScale = new Vector3(k, k, 1);
            Bu.At(_node, m.X + m.W / 2f * (1 - k), m.Y);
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
