using System.Collections.Generic;
using Games.Core.Battle;
using UnityEngine;
using K = Games.Core.Specs.BattleSkillSpec;
using O = Games.Core.Specs.SkillFxSpec.Orbs;
using X = Games.Core.Specs.SkillFxSpec;

namespace Games.UI.Screens
{
    sealed class OrbEffect : ISkillFx
    {
        readonly RectTransform _pivot;
        readonly List<SheetView> _views = new List<SheetView>();
        readonly OrbSwarm _swarm;
        readonly float _px, _py;
        readonly System.Random _rng;

        public bool Running => _swarm.Running;

        public OrbEffect(Transform parent, SkillSpawn s, System.Random rng)
        {
            _rng = rng;
            _pivot = Bu.Node(parent, "Skill " + s.Sheet);
            _pivot.localScale = new Vector3(s.Scale, s.Scale, 1);
            Bu.At(_pivot, s.PivotX, s.PivotY);
            _px = s.PivotX;
            _py = s.PivotY;
            int sheet = s.Sheet * K.Stride + K.SheetSuffix;
            SheetView probe = null;
            for (int i = 0; i < System.Math.Min(O.Max, s.Xs.Length); i++)
            {
                var v = new SheetView(_pivot, "Orb", sheet, X.SheetDivisor);
                v.Hide();
                _views.Add(v);
                probe ??= v;
            }
            int popLength = probe?.Action(O.Pop)?.Length ?? 0;
            _swarm = new OrbSwarm(s.Xs, s.Ys, s.X2, s.Y2, tick => tick >= popLength - 1);
        }

        public void Step() => _swarm.Step(_rng.Next, () => _rng.Next(int.MinValue, int.MaxValue));

        public void Present()
        {
            for (int i = 0; i < _views.Count; i++)
            {
                OrbSwarm.Orb o = _swarm.Orbs[i];
                if (!Running || !o.Visible) _views[i].Hide();
                else _views[i].ShowTick(o.Action, o.Tick, o.X - _px, o.Y - _py, false, X.AnchorCenter);
            }
        }

        public void Destroy() => Object.Destroy(_pivot.gameObject);
    }
}
