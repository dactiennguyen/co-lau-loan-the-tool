using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Pet;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class FighterView
    {
        readonly RectTransform _group, _node;
        readonly CharacterRig _rig;
        readonly FxView _mob;
        readonly FxSheet _sheet;
        readonly SheetView _rage, _shield, _ball;
        readonly RawImage[] _rageFront = new RawImage[BattleFighterSpec.Rage.Front.Count];
        readonly LegacyImages _slash;
        readonly Image _shadow;
        readonly (int w, int h, int shift) _shadowBox;
        readonly RectTransform _petNode;
        readonly PetView _petView;
        readonly BattlePet _pet;
        readonly bool _right;
        int _rageTick = -1, _shieldTick = -1, _slashTick = -1;
        float _slashX, _slashY;
        Image _text;
        readonly FighterText _say = new FighterText();
        readonly MobThrow _throw;
        readonly List<(RectTransform node, FxView view)> _throwViews = new List<(RectTransform, FxView)>();

        public readonly FighterMotion Motion;

        /// <param name="throws">Lớp vẽ hiệu ứng quái ném (trên cả hai nhân vật, dưới số sát thương); null thì vẽ trong nhóm của mình.</param>
        public FighterView(Transform parent, Fighter f, int x, int y, bool right, CharacterRecord look, CharacterOptionSet options,
            System.Random rng = null, Transform throws = null)
        {
            _right = right;
            int side = right ? 1 : 0;
            _group = UiKit.Node(parent, right ? "Opponent" : "Player");
            _rage = new SheetView(_group, "Rage", BattleFighterSpec.Fx.Rage, BattleFighterSpec.Fx.SheetDivisor);
            if (!f.IsMob)
            {
                _shadow = UiKit.Img(_group, "Shadow", UiArt.Battle, BattleFighterSpec.Shadow.Key, 0, 0);
                Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(BattleFighterSpec.Shadow.Key) : Vector2.zero;
                _shadowBox = BattleGeometry.Shadow((int)size.x, (int)size.y, side);
                (_petNode, _petView, _pet) = MakePet(look, side);
            }
            _node = UiKit.Node(_group, "Body");
            if (f.IsMob)
            {
                MapEntityArt art = MapEntityArt.Load();
                _sheet = art != null ? art.Fx(f.Sprite) : null;
                if (_sheet != null) _mob = new FxView("Mob", _node, _sheet, art.Picture(f.Sprite), HudStageSpec.Scale);
                FxAction stand = _sheet?.Action(BattleFighterSpec.Idle);
                int w = stand != null ? Mathf.RoundToInt(stand.Width * FxViewSpec.PixelScale) : (int)PhysicsSpec.Width;
                int h = stand != null ? Mathf.RoundToInt(stand.Height * FxViewSpec.PixelScale) : (int)PhysicsSpec.Height;
                Motion = new FighterMotion(true, side, right ? x - w : x, y, w, h, m => _sheet?.Action(m)?.Length ?? 1, _sheet?.Actions.Length ?? 0,
                    m => _sheet?.Action(m)?.Loop ?? true);
                if (_mob != null && MobThrow.Usable(_sheet))
                {
                    _throw = new MobThrow(MobThrow.BurstTicks(_sheet));
                    MakeThrowViews(throws != null ? throws : _group, art.Picture(f.Sprite), right);
                    Motion.Throw += OnThrow;
                }
            }
            else
            {
                CharacterSheets sheets = CharacterSheets.Load();
                if (sheets != null)
                {
                    _rig = new CharacterRig(_node, sheets, MapViewSpec.PictureScale * HudStageSpec.Scale) { FacingRight = !right };
                    _rig.SetAnchor(new Vector2(0, SpriteSpec.CanvasHeight), new Vector2(SpriteSpec.CanvasWidth, SpriteSpec.CanvasHeight));
                    if (look != null) _rig.Show(look, options ?? CharacterOptionSet.Default());
                    _rig.BattleState(BattleFighterSpec.Idle);
                }
                Motion = new FighterMotion(false, side, right ? x - BattleFighterSpec.Player.FrameW : x, y, BattleFighterSpec.Player.FrameW, BattleFighterSpec.Player.FrameH,
                    rand: rng != null ? new System.Func<int, int>(rng.Next) : null);
                Motion.StateSet += state => _rig?.BattleState(state);
                if (_pet != null) Motion.StateSet += _pet.OwnerState;
            }
            Motion.Roars = FighterMotion.RoarsFor(f.Name);
            _ball = new SheetView(_group, "Ball", BattleFighterSpec.Ball.Sheet, BattleFighterSpec.Fx.SheetDivisor);
            RectTransform front = UiKit.Node(_group, "Rage Front");
            Texture2D rage = BattleArt.Load() != null ? BattleArt.Load().Picture(BattleFighterSpec.Fx.Rage) : null;
            for (int i = 0; i < _rageFront.Length; i++)
            {
                RawImage img = UiKit.Node("Frame " + i, front).gameObject.AddComponent<RawImage>();
                img.texture = rage;
                img.raycastTarget = false;
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0, 1);
                img.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                img.gameObject.SetActive(false);
                _rageFront[i] = img;
            }
            _slash = new LegacyImages(_group, "Slash Mark");
            _shield = new SheetView(_group, "Shield", BattleFighterSpec.Fx.Shield, BattleFighterSpec.Fx.SheetDivisor);
            _rage.Hide();
            _shield.Hide();
            _ball.Hide();
            Motion.Sound += BattleSound.Play;
            Motion.Effect += OnEffect;
            Motion.Text += key => OnText(key, false);
            PlacePet();
            Place();
        }

        // docs/app/battle-fighters.md#thú-cưng-trong-trận-commhzsqc
        (RectTransform, PetView, BattlePet) MakePet(CharacterRecord look, int side)
        {
            if (look == null || !PetSpec.Valid(look.pet)) return (null, null, null);
            RectTransform node = UiKit.Node(_group, "Pet");
            var view = new PetView(node, look.pet, HudStageSpec.Scale, 0);
            if (view.Model == null || !view.Drawn)
            {
                Object.Destroy(node.gameObject);
                return (null, null, null);
            }
            return (node, view, new BattlePet(view.Model, side, look.wing != WingSpec.None));
        }

        // docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6
        void MakeThrowViews(Transform parent, Texture2D picture, bool right)
        {
            RectTransform layer = UiKit.Node(parent, right ? "Opponent Throws" : "Player Throws");
            for (int i = 0; i < BattleFighterSpec.Throw.Pool; i++)
            {
                RectTransform node = UiKit.Node(layer, "Throw " + i);
                var view = new FxView("Fx", node, _sheet, picture, HudStageSpec.Scale);
                node.gameObject.SetActive(false);
                _throwViews.Add((node, view));
            }
        }

        // Bản làm lại (khác game gốc, 18/12): điểm ném là tâm hộp quái lúc bắt đầu vòng vung.
        void OnThrow(int flight, bool burst)
        {
            FighterMotion m = Motion;
            (float x, float y) = MobThrow.Center(m.X, m.Y, m.W, m.H, BattleGeometry.FighterScale(HudPrefs.CharacterScale));
            _throw.Launch(x, y, flight, burst);
        }

        void PlacePet() => _pet?.Place(BattlePet.OwnerPoint(Motion.HomeX, Motion.W), Motion.HomeY);

        public bool Busy => Motion.Busy;

        public bool Leading => Motion.Leading;

        public (float x, float y, float w, float h) Box => (Motion.X, Motion.Y - Motion.H, Motion.W, Motion.H);

        public CharacterRig Rig => _rig;

        public void Attack(FighterView target, int hits, int flag, bool rage)
        {
            // docs/app/character-sprites.md#thú-cưng-làm-lại-thêm: the pet joins a normal hit that lands (remake-only); armed
            // before Motion.Attack because its dash raises StateSet at once.
            if (flag != BattleFighterSpec.Flags.Miss) _pet?.StrikeWith();
            Motion.Attack(target.Motion, hits - BattleFighterSpec.Spark.Trim, flag == BattleFighterSpec.Flags.Miss, flag == BattleFighterSpec.Flags.Block, flag == BattleFighterSpec.Flags.Heavy, rage, flag == BattleFighterSpec.Flags.Slash);
        }

        /// <summary>Remake-only event emote for this fighter's pet (<see cref="PetSpec.Cue"/>).</summary>
        public void PetCue(string cue) => _pet?.Cue(cue);

        public void Rehome(int x, int y)
        {
            int home = _right ? x - Motion.W : x;
            Motion.Shift(home - Motion.HomeX, y - Motion.HomeY);
            PlacePet();
            Place();
        }

        public void Say(string key) => OnText(key, true);

        public void Die() => Motion.Die();

        public void Cast() => Motion.Cast();

        public void ToFront() => _group.SetAsLastSibling();

        void OnEffect(int code)
        {
            if (code == BattleFighterSpec.Fx.Rage) _rageTick = 0;
            else if (code == BattleFighterSpec.Flags.Slash)
            {
                _slashTick = 0;
                _slashX = Motion.X + Motion.W / 2f + (_right ? BattleFighterSpec.Fx.Side : -BattleFighterSpec.Fx.Side);
                _slashY = Motion.Y + BattleFighterSpec.Fx.Below;
            }
            else if (code == BattleFighterSpec.Fx.Shield) _shieldTick = 0;
        }

        // docs/app/battle-screen.md#chữ-nổi-sát-thương-hồi-máu
        void OnText(string key, bool replace)
        {
            (int x, int y) = FighterText.Anchor(Motion.X, Motion.Y - Motion.H, Motion.W);
            if (!_say.Set(key, x, y, replace)) return;
            if (_text != null) Object.Destroy(_text.gameObject);
            _text = UiKit.Img(_group, "Text " + key, UiArt.Battle, key, 0, 0);
            _text.transform.SetSiblingIndex(_slash.Root.GetSiblingIndex());
        }

        public void Step()
        {
            _throw?.Step();
            Motion.Step();
            _pet?.Step();
            _rig?.DecorStep();
            if (_rageTick >= 0) _rageTick++;
            if (_slashTick >= 0 && ++_slashTick >= BattleFighterSpec.SlashMark.Ticks.Count) _slashTick = -1;
            if (_shieldTick >= 0) _shieldTick++;
            _say.Step();
            if (!_say.Showing && _text != null)
            {
                Object.Destroy(_text.gameObject);
                _text = null;
            }
            Place();
        }

        public (int action, int entry) Rage => _rageTick >= 1 && _rage.Valid
            ? FighterMotion.RageAt(_rageTick - 1, a => _rage.Action(a)?.Length ?? 0)
            : (-1, -1);

        void Place()
        {
            FighterMotion m = Motion;
            float cx = m.X + m.W / 2f + (_right ? BattleFighterSpec.Fx.Side : -BattleFighterSpec.Fx.Side), fy = m.Y + BattleFighterSpec.Fx.Below;
            if (_shadow != null)
            {
                float k = BattleGeometry.FighterScale(HudPrefs.CharacterScale), w = _shadowBox.w * k;
                UiKit.Box(_shadow.rectTransform, m.X + m.W / 2f + (_shadowBox.shift - _shadowBox.w / 2) * k, m.Y + (m.HomeY - BattleFighterSpec.Shadow.Drop - m.Y) * k, w,
                    _shadowBox.h * k);
                ShowPet(m, k);
            }
            if (_rig != null)
            {
                Grow(m);
                int motion = m.Motion;
                IReadOnlyList<int> steps = FighterMotion.PlayerSteps(motion);
                int step = motion == BattleFighterSpec.Player.StandMotion ? steps[m.Tick % steps.Count] : steps[Mathf.Min(m.Tick, steps.Count - 1)];
                _rig.Pose(motion, step);
            }
            else if (_mob != null)
            {
                Grow(m);
                FxAction a = _sheet.Action(m.State) ?? _sheet.Action(_sheet.Actions.Length - 1);
                if (a != null)
                {
                    float h = a.Height * FxViewSpec.PixelScale;
                    _mob.Root.anchoredPosition = new Vector2(0, h) * HudStageSpec.Scale;
                    bool flip = !_right ^ m.FacingAway;
                    _mob.Show(a, a.StepAt(m.Tick), flip);
                }
            }
            ShowThrows(m);
            ShowRage(cx, fy);
            _shieldTick = ShowSheet(_shield, _shieldTick, 0, cx, fy);
            _slash.Begin();
            if (_slashTick >= 0)
            {
                IReadOnlyList<int> f = BattleFighterSpec.SlashMark.Frames[BattleFighterSpec.SlashMark.Ticks[_slashTick]];
                _slash.Draw(BattleFighterSpec.SlashMark.Image.ToString(), new Rect(f[0], f[1], f[2], f[3]), 0, _slashX - BattleFighterSpec.SlashMark.W / 2f + f[4], _slashY - BattleFighterSpec.SlashMark.H + f[5],
                    SkillFxSpec.AnchorTopLeft);
            }
            _slash.End();
            FxAction ball = _ball.Action(BattleFighterSpec.Ball.Action);
            if (m.BallTick >= 0 && ball != null)
            {
                (int bx, int by) = FighterMotion.BallAt(m.X, m.Y - m.H, m.W, ball.Width / BattleFighterSpec.Fx.SheetDivisor, !_right);
                _ball.Show(BattleFighterSpec.Ball.Action, ball.StepAt(m.BallTick), bx, by, !_right, SkillFxSpec.AnchorTopLeft);
            }
            else _ball.Hide();
            if (_text != null)
            {
                Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(_text.name.Substring(5)) : Vector2.zero;
                UiKit.Box(_text.rectTransform, _say.X - size.x / 2, _say.DrawY - size.y / 2, size.x, size.y);
            }
        }

        // docs/app/battle-fighters.md#quái-ném-hiệu-ứng-động-tác-5-và-6
        void ShowThrows(FighterMotion m)
        {
            if (_throw == null) return;
            float k = BattleGeometry.FighterScale(HudPrefs.CharacterScale);
            FighterMotion target = m.Opponent;
            bool flip = !_right;
            for (int i = 0; i < _throwViews.Count; i++)
            {
                (RectTransform node, FxView view) = _throwViews[i];
                MobThrow.Shot shot = i < _throw.Shots.Count ? _throw.Shots[i] : null;
                FxAction a = shot == null ? null : _sheet.Action(shot.Flying ? BattleFighterSpec.Throw.FlightAction : BattleFighterSpec.Throw.BurstAction);
                int step = a == null ? -1 : a.StepAt(shot.Flying ? shot.Age : shot.BurstTick);
                if (step < 0)
                {
                    node.gameObject.SetActive(false);
                    continue;
                }
                (float tx, float ty) = target != null ? MobThrow.Center(target.X, target.Y, target.W, target.H, k) : (shot.FromX, shot.FromY);
                (float x, float y) = shot.Flying ? MobThrow.At(shot, tx, ty) : (tx, ty);
                node.gameObject.SetActive(true);
                node.localScale = new Vector3(k, k, 1);
                UiKit.At(node, x, y);
                float w = a.Width * FxViewSpec.PixelScale, h = a.Height * FxViewSpec.PixelScale;
                view.Place(-w / 2f, -h / 2f);
                view.Show(a, step, flip);
            }
        }

        void ShowPet(FighterMotion m, float k)
        {
            if (_pet == null) return;
            float cx = m.X + m.W / 2f;
            UiKit.At(_petNode, cx, m.Y);
            _petNode.localScale = new Vector3(k, k, 1);
            _petView.Render(1);
            _petView.Place(_pet.Pet.DrawX(1) - cx, _pet.Pet.DrawY(1) - m.Y);
        }

        void ShowRage(float x, float y)
        {
            (int action, int entry) = Rage;
            if (_rageTick >= 1 && action < 0) _rageTick = -1;
            if (action < 0) _rage.Hide();
            else _rage.Show(action, _rage.Action(action).StepAt(entry), x, y);
            FxAction source = _rage.Action(BattleFighterSpec.Rage.FrontFrameAction);
            bool shown = action >= 0 && FighterMotion.RageFront(action, entry) && source != null && source.Steps.Length > 0 && source.Steps[0].Length > 0 &&
                _rageFront[0].texture != null;
            for (int i = 0; i < _rageFront.Length; i++)
            {
                _rageFront[i].gameObject.SetActive(shown);
                if (!shown) continue;
                FxFrame f = _rage.Sheet.Frames[source.Steps[0][0].Frame];
                IReadOnlyList<int> spot = BattleFighterSpec.Rage.Front[i];
                Texture tex = _rageFront[i].texture;
                float w = f.Width / (float)BattleFighterSpec.Fx.SheetDivisor, h = f.Height / (float)BattleFighterSpec.Fx.SheetDivisor;
                bool turned = spot[2] == BattleFighterSpec.Rage.TransRot90;
                float tw = turned ? h : w, th = turned ? w : h;
                (float sx, float sy) = FighterMotion.RageSpot(x, y, spot, f.Height / BattleFighterSpec.Fx.SheetDivisor);
                (float left, float top) = FighterMotion.RageFrontTopLeft(sx, sy, w, h, spot[3], turned);
                RectTransform rt = _rageFront[i].rectTransform;
                rt.sizeDelta = new Vector2(w, h) * HudStageSpec.Scale;
                rt.anchoredPosition = new Vector2(left + tw / 2, -(top + th / 2)) * HudStageSpec.Scale;
                rt.localEulerAngles = new Vector3(0, 0, turned ? -90 : 0);
                _rageFront[i].uvRect = new Rect(f.X / (float)tex.width, 1 - (f.Y + f.Height) / (float)tex.height, f.Width / (float)tex.width, f.Height / (float)tex.height);
            }
        }

        void Grow(FighterMotion m)
        {
            float k = BattleGeometry.FighterScale(HudPrefs.CharacterScale);
            _node.localScale = new Vector3(k, k, 1);
            UiKit.At(_node, m.X + m.W / 2f * (1 - k), m.Y);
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
