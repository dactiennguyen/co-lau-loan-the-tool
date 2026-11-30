using Games.Core.Specs;
using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        public event Action<int> FightStarted;

        public int Target { get; private set; } = -1;
        public MapEntityLayer.NpcView TargetNpc { get; private set; }
        public string TargetLabel
        {
            get
            {
                if (TargetNpc != null) return TargetNpc.Place.name;
                if (Entities == null || Target < 0 || Target >= Entities.Mobs.Count) return "";
                MapEntityArt.Mob k = Entities.Mobs[Target].Kind;
                return k != null ? k.name + " lv" + k.level : "";
            }
        }
        public int Fighting { get; private set; } = -1;
        int fightingSpeed;
        bool manualTarget;
        (float left, float top, float width, float height) attackBox;
        float fightUntil = float.PositiveInfinity;
        Image focus;

        List<MobWalker> Walkers()
        {
            var list = new List<MobWalker>();
            if (Entities != null) foreach (MapEntityLayer.MobView m in Entities.Mobs) list.Add(m.Walker);
            return list;
        }

        public bool Attack()
        {
            if (Body == null || Fighting >= 0 || !Body.StartAttack()) return false;
            attackBox = MapAttack.Box(Body.X, Body.Y, Body.FacingRight);
            ShowAttackPose();
            CheckAttackHit();
            PlaceFocus();
            return true;
        }

        void CheckAttackHit()
        {
            if (Body == null || Body.State != MoveState.Attack || Fighting >= 0 || Entities == null) return;
            int hit = MapAttack.Target(attackBox, Walkers());
            if (hit < 0) return;
            Target = hit;
            StartFight(hit);
        }

        public bool PoseAttack(int ticks)
        {
            if (Body == null || !Body.StartAttack()) return false;
            for (int i = 0; i < System.Math.Min(ticks, MapAttack.Ticks - 1); i++) Body.Step(0, false);
            ShowAttackPose();
            return true;
        }

        public MoveState PoseJump(int ticks)
        {
            if (Body == null) return MoveState.Stand;
            Body.Step(0, 0, true);
            for (int i = 0; i < ticks; i++) Body.Step(0, false);
            Feet = new Vector2(Body.X, Body.Y);
            if (hero == null) return Body.State;
            hero.FacingRight = Body.FacingRight;
            int Pick(int[] table) => table[System.Math.Min(System.Math.Max(Body.StateTicks, 0), table.Length - 1)];
            switch (Body.State)
            {
                case MoveState.Jump: hero.Play(MotionSpec.JumpMotion, CharacterMotion.Single(Pick(MotionSpec.JumpUp)), false); break;
                case MoveState.Fall: hero.Play(MotionSpec.FallMotion, CharacterMotion.Single(Pick(MotionSpec.FallDown)), false); break;
                case MoveState.Land: hero.Play(MotionSpec.FallMotion, MotionSpec.Landing, false); break;
            }
            Layout();
            return Body.State;
        }

        void ShowAttackPose()
        {
            if (hero == null || Body == null) return;
            hero.FacingRight = Body.FacingRight;
            hero.Play(AttackSpec.Motion, CharacterMotion.Single(Body.AttackStep), false);
        }

        public int SwitchTarget()
        {
            Vector2 view = viewport.rect.size / HudStageSpec.Scale;
            var candidates = new List<(float x, float y)>();
            var npcs = new List<MapEntityLayer.NpcView>();
            if (Entities != null)
                foreach (MapEntityLayer.NpcView n in Entities.Npcs)
                    if (n.Place.type == MapPlace.Npc) { npcs.Add(n); candidates.Add(MapAttack.NpcSwitchPoint(n.Place)); }
            List<MobWalker> mobs = Walkers();
            foreach (MobWalker w in mobs) candidates.Add((w.A, w.B));
            int current = TargetNpc != null ? npcs.IndexOf(TargetNpc) : Target >= 0 ? npcs.Count + Target : -1;
            int next = MapAttack.NextTarget(candidates, current, Camera.x, Camera.y, view.x, view.y);
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetNpc = next >= 0 && next < npcs.Count ? npcs[next] : null;
            Target = next >= npcs.Count ? next - npcs.Count : -1;
            if (TargetNpc != null) TargetNpc.Selected = true;
            manualTarget = next >= 0;
            PlaceFocus();
            return next;
        }

        void StartFight(int index)
        {
            MobWalker w = Entities.Mobs[index].Walker;
            Fighting = index;
            fightingSpeed = w.Speed;
            w.Speed = 0;
            FightStarted?.Invoke(index);
        }

        public void EndFightAfter(float seconds) => fightUntil = Time.unscaledTime + seconds;

        public void EndFight()
        {
            fightUntil = float.PositiveInfinity;
            if (Fighting < 0 || Entities == null || Fighting >= Entities.Mobs.Count) { Fighting = -1; return; }
            Entities.Mobs[Fighting].Walker.Speed = fightingSpeed;
            Fighting = -1;
        }

        void UpdateTarget()
        {
            if (Fighting >= 0 && Time.unscaledTime >= fightUntil) EndFight();
            CheckAttackHit();
            if (Body != null && Entities != null && Fighting < 0 && !manualTarget)
                Target = MapAttack.AutoSelect(Body.X - PhysicsSpec.Width / 2, Body.Y - PhysicsSpec.Height, Walkers(), Target);
            PlaceFocus();
        }

        void PlaceFocus()
        {
            bool show = Entities != null && Target >= 0 && Target < Entities.Mobs.Count;
            if (!show)
            {
                if (focus != null) focus.enabled = false;
                return;
            }
            if (focus == null)
            {
                AttackArt art = AttackArt.Load();
                if (art == null || art.focus == null) return;
                focus = UiKit.Image("Focus", world, Color.white);
                focus.sprite = art.focus;
                focus.raycastTarget = false;
                focus.rectTransform.anchorMin = focus.rectTransform.anchorMax = focus.rectTransform.pivot = new Vector2(0, 1);
                focus.rectTransform.sizeDelta = AttackViewSpec.FocusSize * HudStageSpec.Scale;
            }
            focus.enabled = true;
            focus.rectTransform.SetAsLastSibling();
            MobWalker w = Entities.Mobs[Target].Walker;
            float labelTop = w.B + MobSpec.Label.LabelOffset - MobSpec.Label.Height / 2 + MapEntitySpec.Drop;
            float left = w.CenterX - AttackViewSpec.FocusSize.x / 2, top = labelTop - AttackViewSpec.FocusGap - AttackViewSpec.FocusSize.y;
            focus.rectTransform.anchoredPosition = new Vector2(left, -top) * HudStageSpec.Scale;
        }
    }
}
