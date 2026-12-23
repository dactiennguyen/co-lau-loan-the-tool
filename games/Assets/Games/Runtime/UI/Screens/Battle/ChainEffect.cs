using System;
using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Skills;
using UnityEngine;
using ChainFx = Games.Core.Battle.Presentation.SkillFxSpec.Chain;

namespace Games.UI.Screens
{
    sealed class ChainEffect : ISkillFx
    {
        readonly RectTransform _pivot;
        readonly List<SheetView> _sparks = new List<SheetView>();
        readonly LegacyImages _bolt;
        readonly int[] _xs, _ys;
        readonly float _px, _py;
        readonly ChainClock _clock;
        readonly List<ChainPiece> _pieces = new List<ChainPiece>();

        public bool Running => _clock.Running;

        public ChainEffect(Transform parent, SkillSpawn s)
        {
            _pivot = UiKit.Node(parent, "Skill " + s.Sheet);
            _pivot.localScale = new Vector3(s.Scale, s.Scale, 1);
            UiKit.At(_pivot, s.PivotX, s.PivotY);
            _px = s.PivotX;
            _py = s.PivotY;
            _xs = s.Xs;
            _ys = s.Ys;
            _clock = new ChainClock(_xs.Length, s.Delay);
            int sheet = s.Sheet * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix;
            for (int i = 0; i < _xs.Length; i++) _sparks.Add(new SheetView(_pivot, "Spark", sheet, SkillFxSpec.SheetDivisor));
            _bolt = new LegacyImages(_pivot, "Bolt");
            if (!SkillFxSpec.Open.ChainSparksFirst) _bolt.Root.SetAsFirstSibling();
        }

        public void Step() => _clock.Step();

        public void Present()
        {
            for (int i = 0; i < _sparks.Count; i++)
            {
                if (!Running || i >= _clock.Shown) _sparks[i].Hide();
                else _sparks[i].ShowTick(0, _clock.SparkTick, _xs[i] - _px, _ys[i] - _py, false, SkillFxSpec.AnchorCenter);
            }
            _bolt.Begin();
            if (Running)
            {
                _pieces.Clear();
                for (int i = 0; i < Math.Max(_clock.Shown - 1, 0); i++) SkillChain.Walk(_xs[i], _ys[i], _xs[i + 1], _ys[i + 1], _pieces);
                Vector2 diag = BattleArt.Load() != null ? BattleArt.Load().Size(ChainFx.Diagonal) : Vector2.zero, straight = BattleArt.Load() != null ? BattleArt.Load().Size(ChainFx.Straight) : Vector2.zero;
                float hd = (int)diag.x >> 1, hs = (int)straight.x >> 1;
                foreach (ChainPiece p in _pieces)
                {
                    Rect r = p.Diagonal ? new Rect(_clock.Phase * hd, 0, hd, diag.y) : new Rect(_clock.Phase * hs, 0, hs, straight.y);
                    _bolt.Draw(p.Diagonal ? ChainFx.Diagonal : ChainFx.Straight, r, p.Transform, p.X - _px, p.Y - _py, p.Anchor);
                }
            }
            _bolt.End();
        }

        public void Destroy() => UnityEngine.Object.Destroy(_pivot.gameObject);
    }
}
