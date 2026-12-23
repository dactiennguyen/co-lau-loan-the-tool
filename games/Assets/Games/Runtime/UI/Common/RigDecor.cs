using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Map;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI
{
    sealed class RigDecor
    {
        sealed class Layer
        {
            public FxView View;
            public FxSheet Sheet;
            public Texture2D Image;
            public readonly FxCounter Clock = new FxCounter();
        }

        readonly RectTransform _canvas;
        readonly float _unit;
        RectTransform _auraRoot;
        Layer _wing;
        readonly List<Layer> _aura = new List<Layer>();
        int _wingMeta, _auraType, _motion, _state;
        bool _right, _battle, _wingHidden, _placed;
        long _tick = long.MinValue;

        public RigDecor(RectTransform canvas, float zoom)
        {
            _canvas = canvas;
            _unit = zoom / FxViewSpec.PixelScale;
        }

        public bool HasWing => _wing != null;
        public int WingAction => _wing?.Clock.Action != null ? _wing.Clock.Action.Id : WingSpec.Hidden;
        public int WingStep => _wing != null && _wing.View.Root.gameObject.activeSelf ? _wing.Clock.Step : -1;
        public int WingEntry => _wing != null ? _wing.Clock.Entry : -1;
        public int AuraCount => _aura.Count;

        public void Set(CharacterLook look)
        {
            CharacterExtraArt art = CharacterExtraArt.Load();
            if (look.WingMeta != _wingMeta)
            {
                _wingMeta = look.WingMeta;
                if (_wing != null) Free(_wing.View.Root.gameObject);
                _wing = Make(art, _wingMeta, "Wing", _canvas);
                _wing?.View.Root.SetSiblingIndex(0);
                _placed = false;
                if (_battle) Battle(_state);
                else Motion(_motion);
            }
            if (look.Aura != _auraType)
            {
                _auraType = look.Aura;
                foreach (Layer l in _aura) Free(l.View.Root.gameObject);
                _aura.Clear();
                foreach (int meta in look.AuraMetas())
                {
                    _auraRoot ??= UiKit.Node("Aura", _canvas);
                    Layer l = Make(art, meta, "Aura " + meta, _auraRoot);
                    if (l == null) continue;
                    l.Clock.Set(l.Sheet.Actions.Length > 0 ? l.Sheet.Actions[0] : null);
                    _aura.Add(l);
                }
                if (_auraRoot != null) _auraRoot.SetAsLastSibling();
                PlaceAura();
            }
            Draw();
        }

        Layer Make(CharacterExtraArt art, int meta, string name, RectTransform parent)
        {
            if (meta <= 0 || art == null) return null;
            FxSheet sheet = art.Fx(meta, out Texture2D image);
            if (sheet == null || image == null) return null;
            return new Layer { Sheet = sheet, Image = image, View = new FxView(name, parent, sheet, image, _unit) };
        }

        /// <summary>Khung cánh đang vẽ (mảnh đặt từ góc trên-trái khung nhân vật, không lật); false khi không có cánh hay cánh ẩn.
        /// <paramref name="key"/> đổi khi hình cánh đổi.</summary>
        public bool WingFrame(out FxSheet sheet, out Texture2D image, out FxPiece[] pieces, out long key)
        {
            (sheet, image, pieces, key) = (null, null, null, 0);
            if (_wing == null || _wingHidden || _wing.Image == null || !_wing.View.Root.gameObject.activeSelf) return false;
            FxAction action = _wing.Clock.Action;
            int step = _wing.Clock.Step;
            if (action == null || step < 0 || step >= action.Steps.Length) return false;
            (sheet, image, pieces) = (_wing.Sheet, _wing.Image, action.Steps[step]);
            key = ((long)_wingMeta << 32) | ((long)(action.Id & 0xFFFF) << 16) | (uint)(step & 0xFFFF);
            return true;
        }

        public void Motion(int motion)
        {
            if (_battle || (_placed && motion == _motion)) return;
            _motion = motion;
            if (_wing == null) return;
            _placed = true;
            int action = WingSpec.Action(motion);
            _wingHidden = action == WingSpec.Hidden;
            Select(_wingHidden ? WingSpec.Base : action);
            Draw();
        }

        public void Battle(int state)
        {
            _battle = true;
            _state = state;
            if (_wing == null) return;
            _placed = true;
            _wingHidden = false;
            Select(WingSpec.BattleAction(state));
            Draw();
        }

        void Select(int action)
        {
            _wing.Clock.Set(_wing.Sheet.Action(WingSpec.Base));
            _wing.Clock.Set(_wing.Sheet.Action(action));
        }

        public void Step()
        {
            if (!_battle) return;
            _wing?.Clock.Tick();
            foreach (Layer l in _aura) l.Clock.Tick();
            Draw();
        }

        public void Facing(bool right)
        {
            _right = right;
            PlaceAura();
        }

        void PlaceAura()
        {
            if (_auraRoot == null) return;
            (int x, int y) = DecorLayout.AuraOffset(_right, (int)CharacterRigSpec.SheetScale);
            float px = _right ? SpriteSpec.CanvasWidth - x : x;
            float zoom = _unit * FxViewSpec.PixelScale;
            _auraRoot.anchorMin = _auraRoot.anchorMax = _auraRoot.pivot = new Vector2(0, 1);
            _auraRoot.sizeDelta = Vector2.zero;
            _auraRoot.anchoredPosition = new Vector2(px, -y) * zoom;
            _auraRoot.localScale = new Vector3(_right ? -1 : 1, 1, 1);
        }

        public void Tick(double seconds)
        {
            if (_battle) return;
            long tick = (long)System.Math.Floor(seconds / PhysicsSpec.Tick);
            if (_tick == long.MinValue) _tick = tick;
            if (tick <= _tick) return;
            long steps = System.Math.Min(tick - _tick, CharacterRigSpec.MaxDecorTicks);
            _tick = tick;
            for (long i = 0; i < steps; i++)
            {
                if (!_wingHidden) _wing?.Clock.Tick();
                foreach (Layer l in _aura) l.Clock.Tick();
            }
            Draw();
        }

        void Draw()
        {
            if (_wing != null)
            {
                bool shown = _wing.Clock.Action != null && !_wingHidden;
                _wing.View.Root.gameObject.SetActive(shown);
                if (shown) _wing.View.Show(_wing.Clock.Action, _wing.Clock.Step, false);
            }
            foreach (Layer l in _aura)
                if (l.Clock.Action != null) l.View.Show(l.Clock.Action, l.Clock.Step, false);
        }

        static void Free(Object o)
        {
            if (Application.isPlaying) Object.Destroy(o);
            else Object.DestroyImmediate(o);
        }

        public void Release()
        {
            _wing = null;
            _aura.Clear();
        }
    }
}
