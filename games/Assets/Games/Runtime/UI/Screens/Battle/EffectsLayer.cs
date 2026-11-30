using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class EffectsLayer
    {
        sealed class Floating
        {
            public NumberView View;
            public string Text;
            public int Row, X, Y, Age, Life;
            public bool Rises;
        }

        sealed class Crystal
        {
            public SheetView View;
            public CrystalPath Path;
            public int Action;
        }

        sealed class Burst
        {
            public SheetView View;
            public float X, Y;
            public int Action, Age, Delay, Length;
        }

        sealed class Stars
        {
            public readonly List<SheetView> Views = new List<SheetView>();
            public float X, Y;
            public int Age;
        }

        readonly RectTransform _root;
        readonly System.Random _rng;
        readonly Floating[] _damage = new Floating[2];
        readonly List<Crystal> _crystals = new List<Crystal>();
        readonly List<Burst> _bursts = new List<Burst>();
        readonly List<Stars> _stars = new List<Stars>();
        Floating _combo;

        public EffectsLayer(Transform parent, System.Random rng)
        {
            _root = Bu.Node(parent, "Effects");
            _rng = rng;
        }

        public RectTransform Root => _root;

        public bool Busy
        {
            get
            {
                foreach (Crystal c in _crystals) if (!c.Path.Done) return true;
                foreach (Burst b in _bursts) if (b.Age < b.Length) return true;
                return false;
            }
        }

        public void Damage(int side, string text, int row, float centerX, float top)
        {
            Floating f = _damage[side] ??= new Floating { View = new NumberView(_root, "Damage " + side) };
            f.Text = text;
            f.Row = row;
            f.X = (int)Math.Round(centerX);
            f.Y = (int)Math.Round(top);
            f.Age = 0;
            f.Life = BattleNumberSpec.Life;
            f.Rises = true;
            f.View.Root.SetAsLastSibling();
        }

        public void Combo(int n, float x, float y)
        {
            _combo ??= new Floating { View = new NumberView(_root, "Combo") };
            _combo.Text = "x" + n;
            _combo.Row = BattleNumberSpec.RowCream;
            _combo.X = (int)Math.Round(x);
            _combo.Y = (int)Math.Round(y - BattleNumberSpec.GlyphH / 2f);
            _combo.Age = 0;
            _combo.Life = BattleParticleSpec.ComboLife;
            var s = new Stars { X = x, Y = y };
            for (int i = 0; i < BattleParticleSpec.Stars; i++)
                s.Views.Add(new SheetView(_root, "Star", BattleParticleSpec.StarSheet, BattleViewSpec.SmallSheetDivisor));
            _stars.Add(s);
        }

        public void Fly(float x, float y, float toX, float toY, int kind)
        {
            var c = new Crystal
            {
                View = new SheetView(_root, "Crystal", BattleParticleSpec.CrystalSheet, BattleViewSpec.SheetDivisor),
                Path = new CrystalPath((int)x, (int)y, (int)toX, (int)toY, _rng),
                Action = BattleParticleSpec.CrystalActionBase + Math.Max(0, kind),
            };
            _crystals.Add(c);
        }

        public void Explode(int sheet, float x, float y, int delay)
        {
            var b = new Burst { View = new SheetView(_root, "Explosion", sheet, BattleViewSpec.SheetDivisor), X = x, Y = y, Delay = delay, Action = BattleBoardSpec.Fire.ExplodeAction };
            b.Length = b.View.Action(b.Action)?.Length ?? BattleBoardSpec.Fire.Ticks;
            _bursts.Add(b);
        }

        public void Spark(int sheet, int action, float x, float y, int delay)
        {
            var b = new Burst { View = new SheetView(_root, "Spark", sheet, BattleViewSpec.SheetDivisor), X = x, Y = y, Delay = delay, Action = action };
            b.Length = b.View.Action(action)?.Length ?? 0;
            _bursts.Add(b);
        }

        public void Step()
        {
            foreach (Floating f in _damage) if (f != null && f.Age < f.Life) f.Age++;
            if (_combo != null && _combo.Age < _combo.Life) _combo.Age++;
            for (int i = _crystals.Count - 1; i >= 0; i--)
            {
                _crystals[i].Path.Step();
                if (_crystals[i].Path.Done) Drop(_crystals[i].View, () => _crystals.RemoveAt(i));
            }
            for (int i = _bursts.Count - 1; i >= 0; i--)
            {
                Burst b = _bursts[i];
                if (b.Delay > 0) b.Delay--;
                else b.Age++;
                if (b.Age >= b.Length) Drop(b.View, () => _bursts.RemoveAt(i));
            }
            for (int i = _stars.Count - 1; i >= 0; i--)
            {
                Stars s = _stars[i];
                if (++s.Age >= BattleParticleSpec.ComboLife)
                {
                    foreach (SheetView v in s.Views) UnityEngine.Object.Destroy(v.Root.gameObject);
                    _stars.RemoveAt(i);
                }
            }
        }

        static void Drop(SheetView v, Action remove)
        {
            UnityEngine.Object.Destroy(v.Root.gameObject);
            remove();
        }

        public void Present()
        {
            foreach (Floating f in _damage) Show(f);
            Show(_combo);
            foreach (Crystal c in _crystals) c.View.ShowTick(c.Action, c.Path.Age, c.Path.X, c.Path.Y, false, FxAnchorCenter);
            foreach (Burst b in _bursts)
            {
                if (b.Delay > 0) b.View.Hide();
                else b.View.ShowTick(b.Action, b.Age, b.X, b.Y);
            }
            foreach (Stars s in _stars)
            {
                float r = BattleParticleSpec.StarSpread * s.Age / (float)BattleParticleSpec.ComboLife;
                for (int k = 0; k < s.Views.Count; k++)
                {
                    double a = k * BattleParticleSpec.StarStep * Math.PI / 180;
                    s.Views[k].ShowTick(0, s.Age, s.X + (float)Math.Cos(a) * r, s.Y + (float)Math.Sin(a) * r, false, FxAnchorCenter);
                }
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
            f.View.Show(f.Text, f.Row, f.X, f.Rises ? BattleNumbers.Rise(f.Y, f.Age) : f.Y);
        }
    }
}
