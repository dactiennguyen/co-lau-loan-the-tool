using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed class SkillCaster
    {
        readonly RectTransform _layer, _swordBursts, _swordSlashes;
        readonly BattleStage _stage;
        readonly System.Random _rng;
        readonly List<ISkillFx> _live = new List<ISkillFx>();
        readonly List<(int wait, int side, int count, int ticks, bool rush)> _hits = new List<(int, int, int, int, bool)>();

        public SkillCaster(Transform parent, BattleStage stage, System.Random rng, RectTransform icons)
        {
            _layer = BattleUi.Node(parent, "Skills");
            _swordBursts = BattleUi.Node(parent, "Sword Bursts");
            _swordSlashes = BattleUi.Node(parent, "Sword Slashes");
            _stage = stage;
            _rng = rng;
            Icons = new BuffIcons(icons, stage);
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
                    BattleGeometry.FighterScale(HudPrefs.CharacterScale));
            }
            return s;
        }

        public SkillPlan Cast(MoveResult r, Element element = Element.None)
        {
            SkillStage s = Stage();
            if (element > Element.None) s.Boxes[r.Side].Element = (int)element;
            SkillPlan plan = SkillScript.Plan(r.Skill, r.Side, s, r.Targets, r.Cells, _rng.Next, r.SkillArg);
            foreach (SkillSpawn spawn in plan.Spawns) _live.Add(Make(spawn));
            foreach (SkillHit hit in plan.Hits)
            {
                if (hit.Kind == SkillHitKind.Struck) _hits.Add((hit.Delay, hit.Side, hit.Count, hit.Ticks, hit.Rush));
                else if (hit.Kind == SkillHitKind.Bars) _stage.Hold.Bars(hit.Ticks);
                else if (hit.Kind == SkillHitKind.Recoil) _stage.ManaBurst(hit.Side);
            }
            foreach (SkillIcon icon in plan.Icons) Icons.Add(icon.Side, icon.Type, icon.Up);
            if (plan.Sword != null) _live.Add(new SwordEffect(_swordSlashes, _swordBursts, plan.Sword, _stage.Effects, _rng));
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
            for (int i = 0; i < _hits.Count;)
            {
                if (_hits[i].wait > 0)
                {
                    i++;
                    continue;
                }
                (int _, int side, int count, int ticks, bool rush) = _hits[i];
                _stage.Struck(side, count, ticks, rush);
                if (rush) _stage.Fighter(1 - side).Attack(_stage.Fighter(side), count, 0, false);
                _hits.RemoveAt(i);
            }
        }

        public void Step()
        {
            for (int i = 0; i < _hits.Count; i++) _hits[i] = (_hits[i].wait - 1, _hits[i].side, _hits[i].count, _hits[i].ticks, _hits[i].rush);
            Flush();
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                _live[i].Step();
                if (_live[i].Running) continue;
                _live[i].Destroy();
                _live.RemoveAt(i);
            }
        }

        // docs/app/battle-screen.md#hết-trận-dòng-thời-gian
        public void ClearEnd()
        {
            for (int i = _live.Count - 1; i >= 0; i--)
            {
                if (_live[i] is SwordEffect) continue;
                _live[i].Destroy();
                _live.RemoveAt(i);
            }
        }

        internal int Live => _live.Count;

        public void Present()
        {
            foreach (ISkillFx e in _live) e.Present();
            Icons.Present();
        }
    }
}
