using Games.Core.Battle;
using Games.UI.Specs;
using UnityEngine;
using Games.Core.Specs;

namespace Games.UI.Screens
{
    sealed class SparkPool
    {
        readonly HitSpark[] _sparks;
        readonly SheetView[] _views;
        readonly int _action;
        readonly System.Random _rng;

        public readonly RectTransform Root;

        public SparkPool(Transform parent, string name, int size, int action, System.Random rng)
        {
            Root = BattleUi.Node(parent, name);
            _sparks = new HitSpark[size];
            _views = new SheetView[size];
            _action = action;
            _rng = rng;
            for (int i = 0; i < size; i++)
            {
                _views[i] = new SheetView(Root, "Spark " + i, BattleFighterSpec.Spark.Sheet, BattleViewSpec.SheetDivisor);
                _views[i].Hide();
            }
        }

        public HitSpark this[int i] => _sparks[i];

        public int Size => _sparks.Length;

        public int Live
        {
            get
            {
                int n = 0;
                foreach (HitSpark s in _sparks)
                    if (s != null && !s.Done) n++;
                return n;
            }
        }

        public int Spawn((int x, int y) edge, int wait, int most)
        {
            int n = 0;
            for (int i = 0; i < _sparks.Length && n < most; i++)
            {
                if (_sparks[i] != null && !_sparks[i].Done) continue;
                _sparks[i] = HitSpark.Spawn(edge.x, edge.y, wait, _rng);
                n++;
            }
            return n;
        }

        public void Step()
        {
            foreach (HitSpark s in _sparks) s?.Step();
        }

        public void Present()
        {
            for (int i = 0; i < _sparks.Length; i++)
            {
                HitSpark s = _sparks[i];
                if (s != null && s.Visible) _views[i].ShowTick(_action, s.Frame, s.X, s.Y);
                else _views[i].Hide();
            }
        }
    }
}
