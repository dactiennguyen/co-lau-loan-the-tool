using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Specs;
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
        public int TargetPlayer { get; private set; } = -1;
        public string TargetLabel
        {
            get
            {
                if (TargetPlayer >= 0) return MapAttack.PlayerLabel(Roster?.Find(TargetPlayer));
                if (TargetNpc != null) return TargetNpc.Place.name;
                if (!MobShown(Target)) return "";
                MapEntityArt.Mob k = Entities.Mobs[Target].Kind;
                return k != null ? k.name + " lv" + k.level : "";
            }
        }
        public int Fighting { get; private set; } = -1;
        int _fightingSpeed;
        bool _manualTarget;
        (float left, float top, float width, float height) _attackBox;
        float _fightUntil = float.PositiveInfinity;
        Image _focus;

        static readonly MobWalker Offscreen = new MobWalker { A = -100000, B = -100000, C = 1, D = 1 };

        List<MobWalker> Walkers()
        {
            var list = new List<MobWalker>();
            // Quái server báo chưa hồi sinh (ẩn): giữ chỗ trong danh sách để chỉ số khớp Entities.Mobs, nhưng ở ngoài bản đồ.
            if (Entities != null)
                foreach (MapEntityLayer.MobView m in Entities.Mobs)
                    list.Add(m.Node.gameObject.activeSelf ? m.Walker : Offscreen);
            return list;
        }

        public bool Attack()
        {
            if (Body == null || Fighting >= 0 || !Body.StartAttack()) return false;
            _attackBox = MapAttack.Box(Body.X, Body.Y, Body.FacingRight);
            _boxSteps = Body.Steps;
            ShowAttackPose();
            PlaceFocus();
            return true;
        }

        long _boxSteps = -1;

        void CheckAttackHit()
        {
            if (Body == null || Body.State != MoveState.Attack || Fighting >= 0) return;
            if (Body.AttackElapsed == 0 && _boxSteps != Body.Steps)
            {
                _attackBox = MapAttack.Box(Body.X, Body.Y, Body.FacingRight);
                _boxSteps = Body.Steps;
            }
            if (Entities == null) return;
            int hit = MapAttack.Target(_attackBox, Walkers());
            if (hit < 0) return;
            Target = hit;
            StartFight(hit);
        }

        internal CharacterRig Hero => _hero;

        internal void ShowAttackPose()
        {
            if (_hero == null || Body == null) return;
            _hero.FacingRight = Body.FacingRight;
            _hero.Hold(AttackSpec.Motion, Body.AttackStep);
        }

        public int SwitchTarget()
        {
            Vector2 view = _viewport.rect.size / HudStageSpec.Scale;
            var candidates = new List<(float x, float y)>();
            var players = new List<int>();
            if (Roster != null && Players != null)
                foreach (MapPlayer p in Roster.List)
                    if (Players.Players.TryGetValue(p.Id, out PlayerView v)) { players.Add(p.Id); candidates.Add(MapAttack.PlayerSwitchPoint(v.Feet.x, v.Feet.y)); }
            var npcs = new List<MapEntityLayer.NpcView>();
            if (Entities != null)
                foreach (MapEntityLayer.NpcView n in Entities.Npcs)
                    if (n.Place.type == MapPlace.Npc) { npcs.Add(n); candidates.Add(MapAttack.NpcSwitchPoint(n.Place)); }
            List<MobWalker> mobs = Walkers();
            foreach (MobWalker w in mobs) candidates.Add((w.A, w.B));
            int pc = players.Count, nc = pc + npcs.Count;
            int current = TargetPlayer >= 0 ? players.IndexOf(TargetPlayer) : TargetNpc != null ? pc + npcs.IndexOf(TargetNpc) : Target >= 0 ? nc + Target : -1;
            int next = MapAttack.NextTarget(candidates, current, Camera.x, Camera.y, view.x, view.y);
            if (TargetNpc != null) TargetNpc.Selected = false;
            TargetPlayer = next >= 0 && next < pc ? players[next] : -1;
            TargetNpc = next >= pc && next < nc ? npcs[next - pc] : null;
            Target = next >= nc ? next - nc : -1;
            if (TargetNpc != null) TargetNpc.Selected = true;
            _manualTarget = next >= 0;
            PlaceFocus();
            return next;
        }

        internal void Fight(int index)
        {
            if (Entities == null || index < 0 || index >= Entities.Mobs.Count || Fighting >= 0) return;
            Target = index;
            StartFight(index);
        }

        void StartFight(int index)
        {
            MobWalker w = Entities.Mobs[index].Walker;
            Fighting = index;
            _fightingSpeed = w.Speed;
            w.Speed = 0;
            Entities.Mobs[index].Fighting = true;
            FightStarted?.Invoke(index);
        }

        public void EndFightAfter(float seconds) => _fightUntil = GameClock.UnscaledTime + seconds;

        public void EndFight()
        {
            _fightUntil = float.PositiveInfinity;
            if (Fighting < 0 || Entities == null || Fighting >= Entities.Mobs.Count) { Fighting = -1; return; }
            Entities.Mobs[Fighting].Walker.Speed = _fightingSpeed;
            Entities.Mobs[Fighting].Fighting = false;
            Fighting = -1;
        }

        void UpdateTarget()
        {
            if (Fighting >= 0 && GameClock.UnscaledTime >= _fightUntil) EndFight();
            if (Body != null && Entities != null && Fighting < 0 && !_manualTarget)
                Target = MapAttack.AutoSelect(Body.X - PhysicsSpec.Width / 2, Body.Y - PhysicsSpec.Height, Walkers(), Target);
            PlaceFocus();
        }

        bool MobShown(int index) =>
            Entities != null && index >= 0 && index < Entities.Mobs.Count && Entities.Mobs[index].Node.gameObject.activeSelf;

        /// <summary>
        /// Gói Mobs của server (chế độ Online): cập nhật quái rồi tìm lại con đang nhắm và con đang đánh theo mã spawn (danh
        /// sách có thể bớt con nên chỉ số đổi). Con đang nhắm bị ẩn (chưa hồi sinh) thì bỏ nhắm.
        /// </summary>
        public void SetServerMobs(IReadOnlyList<Games.Core.Net.MobInfo> mobs)
        {
            if (Entities == null) return;
            uint target = Target >= 0 && Target < Entities.Mobs.Count ? Entities.Mobs[Target].Spawn : 0;
            uint fighting = Fighting >= 0 && Fighting < Entities.Mobs.Count ? Entities.Mobs[Fighting].Spawn : 0;
            Entities.SetServerMobs(mobs, fighting);
            Target = IndexOfSpawn(target);
            Fighting = fighting != 0 ? IndexOfSpawn(fighting) : Fighting;
            if (!MobShown(Target))
            {
                Target = -1;
                _manualTarget = false;
            }
            PlaceFocus();
        }

        int IndexOfSpawn(uint spawn)
        {
            if (spawn == 0 || Entities == null) return -1;
            for (int i = 0; i < Entities.Mobs.Count; i++)
                if (Entities.Mobs[i].Spawn == spawn) return i;
            return -1;
        }

        void PlaceFocus()
        {
            bool show = MobShown(Target);
            if (!show)
            {
                if (_focus != null) _focus.enabled = false;
                return;
            }
            if (_focus == null)
            {
                var art = AttackArt.Load();
                if (art == null || art.focus == null) return;
                _focus = UiKit.Image("Focus", _world, Color.white);
                _focus.sprite = art.focus;
                _focus.raycastTarget = false;
                _focus.rectTransform.anchorMin = _focus.rectTransform.anchorMax = _focus.rectTransform.pivot = new Vector2(0, 1);
                _focus.rectTransform.sizeDelta = AttackViewSpec.FocusSize * HudStageSpec.Scale;
            }
            _focus.enabled = true;
            _focus.rectTransform.SetAsLastSibling();
            MobWalker w = Entities.Mobs[Target].Walker;
            float labelTop = w.B + MobSpec.Label.LabelOffset - MobSpec.Label.Height / 2 + MapEntitySpec.Drop;
            float left = w.CenterX - AttackViewSpec.FocusSize.x / 2, top = labelTop - AttackViewSpec.FocusGap - AttackViewSpec.FocusSize.y;
            _focus.rectTransform.anchoredPosition = new Vector2(left, -top) * HudStageSpec.Scale;
        }
    }
}
