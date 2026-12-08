using System;
using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    interface IBurst
    {
        bool Drawing { get; }
        void MoveTo(float x, float y);
        void Remove();
    }

    sealed class EffectsLayer
    {
        sealed class Floating
        {
            public NumberView View;
            public string Text;
            public int Row, X, Y, Age, Life;
            public Func<(int x, int top, int w)> Source;
        }

        sealed class Crystal
        {
            public SheetView View;
            public CrystalFlight Path;
            public int Action;
        }

        sealed class GemSpray
        {
            public readonly List<SheetView> Views = new List<SheetView>();
            public GemBurst Burst;
            public int Action;
        }

        internal sealed class Burst : IBurst
        {
            public SheetView View;
            public float X, Y;
            public int Action, Age, Delay, Length;
            public System.Action Removed;

            public bool Drawing => Delay == 0 && Age < Length;

            public void MoveTo(float x, float y)
            {
                X = x;
                Y = y;
            }

            public void Remove() => Removed?.Invoke();
        }

        sealed class Stars
        {
            public readonly List<SheetView> Views = new List<SheetView>();
            public NumberView Label;
            public string Text;
            public float X, Y;
            public int Age, Combo;
        }

        readonly RectTransform _root, _numbers;
        readonly System.Random _rng;
        readonly Floating[] _damage = new Floating[2];
        readonly List<Crystal> _crystals = new List<Crystal>();
        readonly List<GemSpray> _sprays = new List<GemSpray>();
        readonly List<Burst> _bursts = new List<Burst>();
        readonly List<Stars> _stars = new List<Stars>();
        readonly List<Stars> _idleStars = new List<Stars>();

        public EffectsLayer(Transform parent, System.Random rng)
        {
            _root = UiKit.Node(parent, "Effects");
            _numbers = UiKit.Node(parent, "Numbers");
            _rng = rng;
        }

        public RectTransform Root => _root;

        public RectTransform Numbers => _numbers;

        public bool Busy
        {
            get
            {
                foreach (Crystal c in _crystals) if (!c.Path.Done) return true;
                foreach (GemSpray p in _sprays) if (!p.Burst.Done) return true;
                foreach (Burst b in _bursts) if (b.Age < b.Length) return true;
                return false;
            }
        }

        // docs/app/battle-screen.md#chữ-nổi-sát-thương-hồi-máu
        public void Damage(int side, string text, int row, Func<(int x, int top, int w)> source)
        {
            Floating f = _damage[side] ??= new Floating { View = new NumberView(_numbers, "Damage " + side) };
            f.Text = text;
            f.Row = row;
            f.Source = source;
            f.Age = 0;
            f.Life = BattleNumberSpec.Life;
            f.View.Root.SetAsLastSibling();
        }

        // docs/app/battle-screen.md#combo-xn
        public void Combo(int n, float x, float y)
        {
            Stars s;
            if (_idleStars.Count > 0)
            {
                s = _idleStars[_idleStars.Count - 1];
                _idleStars.RemoveAt(_idleStars.Count - 1);
            }
            else
            {
                s = new Stars { Label = new NumberView(_root, "Combo") };
                for (int i = 0; i < BattleParticleSpec.Stars; i++)
                    s.Views.Add(new SheetView(_root, "Star", BattleParticleSpec.StarSheet, BattleViewSpec.SmallSheetDivisor));
            }
            s.X = x;
            s.Y = y;
            s.Combo = n;
            s.Age = 0;
            s.Text = "x" + n;
            _stars.Add(s);
        }

        internal IEnumerable<(string text, float x, float y)> Combos
        {
            get
            {
                foreach (Stars s in _stars) yield return (s.Text, s.X, s.Y);
            }
        }

        public void Fly(float x, float y, float toX, float toY, int stageWidth)
        {
            var c = new Crystal
            {
                View = new SheetView(_root, "Crystal", BattleParticleSpec.CrystalSheet, BattleViewSpec.SheetDivisor),
                Path = new CrystalFlight((int)x, (int)y, (int)toX, (int)toY, stageWidth, _rng.Next),
                Action = Gem.Action(0),
            };
            c.View.Hide();
            _crystals.Add(c);
        }

        public void Spray(float x, float y, GemTarget box, int sheetIndex, int delay = BattleParticleSpec.Burst.Delay)
        {
            var p = new GemSpray { Burst = new GemBurst((int)x, (int)y, box, _rng.Next, () => _rng.Next(int.MinValue, int.MaxValue), delay), Action = Gem.Action(sheetIndex) };
            for (int i = 0; i < p.Burst.Bits.Length; i++)
            {
                var v = new SheetView(_root, "Gem Bit", BattleParticleSpec.CrystalSheet, BattleViewSpec.SheetDivisor);
                v.Hide();
                p.Views.Add(v);
            }
            _sprays.Add(p);
        }

        public IBurst Explode(int sheet, float x, float y, int delay, Transform parent = null)
        {
            var b = new Burst { View = new SheetView(parent != null ? parent : _root, "Explosion", sheet, BattleViewSpec.SheetDivisor), X = x, Y = y, Delay = delay, Action = BattleBoardSpec.Fire.ExplodeAction };
            b.Length = b.View.Action(b.Action)?.Length ?? BattleBoardSpec.Fire.Ticks;
            b.Removed = () =>
            {
                if (_bursts.Remove(b)) UnityEngine.Object.Destroy(b.View.Root.gameObject);
            };
            _bursts.Add(b);
            return b;
        }

        internal IEnumerable<(int delay, int age)> BurstStates
        {
            get
            {
                foreach (Burst b in _bursts) yield return (b.Delay, b.Age);
            }
        }

        public void Spark(int sheet, int action, float x, float y, int delay)
        {
            var b = new Burst { View = new SheetView(_root, "Spark", sheet, BattleViewSpec.SheetDivisor), X = x, Y = y, Delay = delay, Action = action };
            b.Length = b.View.Action(action)?.Length ?? 0;
            _bursts.Add(b);
        }

        // docs/app/battle-screen.md#nhịp-bước-của-hình-sqjv
        public void StepTick()
        {
            foreach (Floating f in _damage) if (f != null && f.Age < f.Life) f.Age++;
            for (int i = _stars.Count - 1; i >= 0; i--)
            {
                Stars s = _stars[i];
                if (!ComboStars.Alive(++s.Age, s.Combo)) Retire(i);
            }
        }

        public void Step()
        {
            for (int i = _crystals.Count - 1; i >= 0; i--)
            {
                _crystals[i].Path.Tick();
                if (_crystals[i].Path.Done) Drop(_crystals[i].View, () => _crystals.RemoveAt(i));
            }
            for (int i = _sprays.Count - 1; i >= 0; i--)
            {
                _sprays[i].Burst.Tick();
                if (!_sprays[i].Burst.Done) continue;
                foreach (SheetView v in _sprays[i].Views) UnityEngine.Object.Destroy(v.Root.gameObject);
                _sprays.RemoveAt(i);
            }
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                Burst b = _bursts[i];
                if (b.Delay > 0)
                {
                    if (--b.Delay == 0) b.Age++;
                }
                else b.Age++;
                if (b.Age >= b.Length) Drop(b.View, () => _bursts.RemoveAt(i));
            }
        }

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        public void ClearEnd()
        {
            foreach (Crystal c in _crystals) UnityEngine.Object.Destroy(c.View.Root.gameObject);
            _crystals.Clear();
            foreach (GemSpray p in _sprays)
                foreach (SheetView v in p.Views) UnityEngine.Object.Destroy(v.Root.gameObject);
            _sprays.Clear();
            for (int i = _stars.Count - 1; i >= 0; i--) Retire(i);
        }

        void Retire(int i)
        {
            Stars s = _stars[i];
            foreach (SheetView v in s.Views) v.Hide();
            s.Label.Hide();
            _stars.RemoveAt(i);
            _idleStars.Add(s);
        }

        internal int Live => _crystals.Count + _sprays.Count + _stars.Count;

        static void Drop(SheetView v, Action remove)
        {
            UnityEngine.Object.Destroy(v.Root.gameObject);
            remove();
        }

        public void Present()
        {
            foreach (Floating f in _damage) Show(f);
            foreach (Crystal c in _crystals) c.View.Show(c.Action, c.Path.Frame, c.Path.X, c.Path.Y, false, FxAnchorCenter);
            foreach (GemSpray p in _sprays)
                for (int k = 0; k < p.Views.Count; k++)
                {
                    GemBurst.Bit b = p.Burst.Bits[k];
                    if (!p.Burst.Shown || !b.Visible) p.Views[k].Hide();
                    else p.Views[k].ShowTick(p.Action, b.Phase + b.Age, b.X, b.Y, false, FxAnchorCenter);
                }
            foreach (Burst b in _bursts)
            {
                if (b.Delay > 0) b.View.Hide();
                else b.View.ShowTick(b.Action, b.Age, b.X, b.Y);
            }
            foreach (Stars s in _stars)
            {
                float r = ComboStars.Radius(s.Age);
                for (int k = 0; k < s.Views.Count; k++)
                {
                    double a = k * BattleParticleSpec.StarStep * Math.PI / 180;
                    s.Views[k].ShowTick(0, s.Age, s.X + (float)Math.Cos(a) * r, s.Y + (float)Math.Sin(a) * r, false, FxAnchorCenter);
                }
                if (ComboStars.LabelShown(s.Age, s.Combo))
                {
                    s.Label.Root.SetAsLastSibling();
                    s.Label.Show(s.Text, BattleNumberSpec.RowCream, s.X, ComboStars.LabelTop((int)s.Y, s.Age));
                }
                else s.Label.Hide();
            }
        }

        const int FxAnchorCenter = BattleParticleSpec.Center;

        static void Show(Floating f)
        {
            if (f == null) return;
            if (f.Age >= f.Life)
            {
                f.View.Hide();
                return;
            }
            if (f.Source == null)
            {
                f.View.Show(f.Text, f.Row, f.X, f.Y);
                return;
            }
            (int x, int top, int w) = f.Source();
            (int ax, int ay) = BattleNumbers.Anchor(x, top, w, f.Age);
            f.View.Show(f.Text, f.Row, ax, ay);
        }
    }
}
