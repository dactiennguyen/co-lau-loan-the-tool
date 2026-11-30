using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Specs;
using UnityEngine;
using K = Games.Core.Specs.BattleSkillSpec;

namespace Games.UI.Screens
{
    sealed class SkillCaster
    {
        readonly RectTransform _layer;
        readonly BattleStage _stage;
        readonly System.Random _rng;
        readonly List<ISkillFx> _live = new List<ISkillFx>();
        readonly List<(int wait, int side)> _hits = new List<(int, int)>();

        public SkillCaster(Transform parent, BattleStage stage, System.Random rng)
        {
            _layer = Bu.Node(parent, "Skills");
            _stage = stage;
            _rng = rng;
            Icons = new BuffIcons(parent, stage);
        }

        public BuffIcons Icons { get; }

        public bool Busy => _live.Count > 0 || _hits.Count > 0;

        public SkillStage Stage()
        {
            var s = new SkillStage { BoardX = _stage.Board.X, BoardY = _stage.Board.Y, Zoom = _stage.Board.Zoom, ScreenWidth = _stage.Width };
            for (int side = 0; side < 2; side++)
            {
                (float x, float y, float w, float h) = _stage.Fighter(side).Box;
                s.Boxes[side] = new SkillBox(Mathf.RoundToInt(x), Mathf.RoundToInt(y), Mathf.RoundToInt(w), Mathf.RoundToInt(h),
                    Games.UI.Specs.BattleViewSpec.Open.FighterScale);
            }
            return s;
        }

        public SkillPlan Cast(MoveResult r, int element = -1)
        {
            SkillStage s = Stage();
            if (element > 0) s.Boxes[r.Side].Element = element;
            SkillPlan plan = SkillScript.Plan(r.Skill, r.Side, s, r.Targets, r.Cells, _rng.Next);
            foreach (SkillSpawn spawn in plan.Spawns) _live.Add(Make(spawn));
            foreach (SkillHit hit in plan.Hits)
                if (hit.Kind == SkillHitKind.Struck) _hits.Add((hit.Delay, hit.Side));
            foreach (SkillIcon icon in plan.Icons) Icons.Add(icon.Side, icon.Type, icon.Up);
            if (plan.Sword != null) _live.Add(new SwordEffect(_layer, plan.Sword, _stage.Effects, _rng));
            Flush();
            return plan;
        }

        ISkillFx Make(SkillSpawn s)
        {
            switch (s.Fx)
            {
                case SkillFx.Chain:
                    return new ChainEffect(_layer, s);
                case SkillFx.Orbs:
                    return new OrbEffect(_layer, s, _rng);
                default:
                    int burst = s.Sheet == 4005 ? 2 : 0;
                    return new SkillEffect(_layer, s, _stage.Width, (x, y, d) => _stage.Effects.Explode(BattleBoardSpec.Fire.Sheets[burst], x, y, d));
            }
        }

        void Flush()
        {
            for (int i = _hits.Count - 1; i >= 0; i--)
            {
                if (_hits[i].wait > 0) continue;
                Sparks(_hits[i].side);
                _hits.RemoveAt(i);
            }
        }

        void Sparks(int side)
        {
            (float x, float y, float w, float h) = _stage.Fighter(side).Box;
            float cx = x + w / 2, cy = y + h / 2;
            for (int i = 0; i < K.Hit.MaxSparks; i++)
                _stage.Effects.Spark(K.Hit.Sheet, K.Hit.Action, cx + _rng.Next(K.Hit.SpreadX) - K.Hit.SpreadX / 2f,
                    cy + (_rng.Next(2 * K.Hit.SpreadY) - K.Hit.SpreadY) / 2f, _rng.Next(K.Hit.DelayRandom));
        }

        public void Step()
        {
            for (int i = 0; i < _hits.Count; i++) _hits[i] = (_hits[i].wait - 1, _hits[i].side);
            Flush();
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                _live[i].Step();
                if (_live[i].Running) continue;
                _live[i].Destroy();
                _live.RemoveAt(i);
            }
            Icons.Step();
        }

        public void Present()
        {
            foreach (ISkillFx e in _live) e.Present();
            Icons.Present();
        }
    }
}
