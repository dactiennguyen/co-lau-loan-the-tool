using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.World;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Nút chém và mục tiêu trên bản đồ (<see cref="MapAttack"/>; docs/app/events/06-map-mobs.md#tấn-công): bấm chém thì nhân vật
    /// chạy động tác 2 (trạng thái 4) tại chỗ; hộp đánh chạm quái thì đó là trận: quái dừng (sqkf.m ≠ 0, kf.b(1)) và báo
    /// <see cref="FightStarted"/>, chỗ game gửi c2s/15 (mobId, 1) rồi chờ s2c/22. Quái đang chọn có dấu iconfocus trên nhãn.
    /// </summary>
    sealed partial class MapView
    {
        /// <summary>Chém trúng quái (chỉ số trong <see cref="MapEntityLayer.Mobs"/>): chỗ gửi c2s/15 và mở màn trận.</summary>
        public event Action<int> FightStarted;

        /// <summary>Quái đang chọn (sqlp.I), −1 khi chưa chọn.</summary>
        public int Target { get; private set; } = -1;
        /// <summary>NPC đang chọn (sqlp.H) bằng nút đổi mục tiêu, null khi không có.</summary>
        public MapEntityLayer.NpcView TargetNpc { get; private set; }
        /// <summary>Chữ thẻ mục tiêu như sqlp.L (sqlp.j() 0x1279d7c): quái "tên lv cấp", NPC tên, không có thì rỗng.</summary>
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
        /// <summary>Quái đang trong trận (đứng yên), −1 khi không có.</summary>
        public int Fighting { get; private set; } = -1;
        int fightingSpeed;
        /// <summary>Mục tiêu chọn bằng nút đổi mục tiêu: giữ, không để tự chọn bỏ (cách game bỏ chọn món này: Còn mở).</summary>
        bool manualTarget;
        /// <summary>Hộp đánh sqlp.n đặt lúc bấm chém (giữ nguyên suốt 9 tick, Frida 30/11).</summary>
        (float left, float top, float width, float height) attackBox;
        float fightUntil = float.PositiveInfinity;
        Image focus;

        List<MobWalker> Walkers()
        {
            var list = new List<MobWalker>();
            if (Entities != null) foreach (MapEntityLayer.MobView m in Entities.Mobs) list.Add(m.Walker);
            return list;
        }

        /// <summary>
        /// Bấm chém (phím FIRE −5). Không chém được (trên không, trên thang, đang chém) thì false; bấm lại trong lúc chém bị bỏ qua
        /// (Frida 30/11 press2.out: bấm ở tick 3 không có lần chém thứ hai). Đang chạy thì dừng và chém ngay (j 1 → 4). Hộp đánh đặt
        /// trước mặt lúc bấm; mỗi tick của lần chém, quái nào chạm hộp thì vào trận (<see cref="CheckAttackHit"/>).
        /// </summary>
        public bool Attack()
        {
            if (Body == null || Fighting >= 0 || !Body.StartAttack()) return false;
            attackBox = MapAttack.Box(Body.X, Body.Y, Body.FacingRight);
            ShowAttackPose();
            CheckAttackHit();
            PlaceFocus();
            return true;
        }

        /// <summary>
        /// Mỗi tick của trạng thái 4, sqir.e_() so hộp đánh với hitbox từng quái rồi thách đấu con được chọn (Frida 30/11 gate1.out:
        /// sqpm.a gọi mỗi ~40 ms suốt lần chém). Nên quái đi vào hộp giữa chừng cũng vào trận.
        /// </summary>
        void CheckAttackHit()
        {
            if (Body == null || Body.State != MoveState.Attack || Fighting >= 0 || Entities == null) return;
            int hit = MapAttack.Target(attackBox, Walkers());
            if (hit < 0) return;
            Target = hit;
            StartFight(hit);
        }

        /// <summary>Chém rồi chạy <paramref name="ticks"/> tick (tối đa hết bảng − 1) và vẽ bước đó: dùng cho ảnh mock.</summary>
        public bool PoseAttack(int ticks)
        {
            if (Body == null || !Body.StartAttack()) return false;
            for (int i = 0; i < System.Math.Min(ticks, MapAttack.Ticks - 1); i++) Body.Step(0, false);
            ShowAttackPose();
            return true;
        }

        /// <summary>
        /// MOCK (UiMock "jump:N"): bấm nhảy rồi chạy <paramref name="ticks"/> tick và vẽ tư thế của tick đó (nhảy động tác 3,
        /// rơi và chạm đất động tác 4, bước theo số tick đã ở trạng thái như bảng JumpUp / FallDown). Trả trạng thái lúc chụp.
        /// </summary>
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
                case MoveState.Jump: hero.Play(CharacterMotion.JumpMotion, CharacterMotion.Single(Pick(CharacterMotion.JumpUp)), false); break;
                case MoveState.Fall: hero.Play(CharacterMotion.FallMotion, CharacterMotion.Single(Pick(CharacterMotion.FallDown)), false); break;
                case MoveState.Land: hero.Play(CharacterMotion.FallMotion, CharacterMotion.Landing, false); break;
            }
            Layout();
            return Body.State;
        }

        void ShowAttackPose()
        {
            if (hero == null || Body == null) return;
            hero.FacingRight = Body.FacingRight;
            hero.Play(MapAttack.Motion, CharacterMotion.Single(Body.AttackStep), false);
        }

        /// <summary>
        /// Nút đổi mục tiêu (sqlp.i(), <see cref="MapAttack.NextTarget"/>): NPC (sqjn.a == 2) rồi quái, món kế tiếp trong khung camera
        /// thu vào 10. Toạ độ NPC là sqjn.d, e = góc trên-trái hộp chỗ đứng của s2c/11 đổi sang client (<see cref="MapAttack.NpcSwitchPoint"/>);
        /// quái là A, B. Game còn xét người chơi khác (trước NPC) và đồ rơi (sau quái); Unity chưa có hai loại này.
        /// </summary>
        public int SwitchTarget()
        {
            Vector2 view = viewport.rect.size / Scale;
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
            // sqkg.a: kf.b() ≠ 0 thì quái chỉ kẹp trong bản đồ, không đi (kf.b(1) ở 0xf24870). Tốc độ 0 làm đúng việc đó.
            w.Speed = 0;
            FightStarted?.Invoke(index);
        }

        /// <summary>Offline không có trận: thả quái sau <paramref name="seconds"/> giây (WorldScreen gọi sau thông báo "Vào trận").</summary>
        public void EndFightAfter(float seconds) => fightUntil = Time.unscaledTime + seconds;

        /// <summary>Hết trận (offline: sau thông báo): quái đi tiếp với tốc độ cũ.</summary>
        public void EndFight()
        {
            fightUntil = float.PositiveInfinity;
            if (Fighting < 0 || Entities == null || Fighting >= Entities.Mobs.Count) { Fighting = -1; return; }
            Entities.Mobs[Fighting].Walker.Speed = fightingSpeed;
            Fighting = -1;
        }

        /// <summary>
        /// Mỗi khung: tự chọn quái gần (sqlp.o(), <see cref="MapAttack.AutoSelect"/>) và kiểm tra trúng đòn khi đang chém.
        /// </summary>
        void UpdateTarget()
        {
            if (Fighting >= 0 && Time.unscaledTime >= fightUntil) EndFight();
            CheckAttackHit();
            if (Body != null && Entities != null && Fighting < 0 && !manualTarget)
                Target = MapAttack.AutoSelect(Body.X - PlatformBody.Width / 2, Body.Y - PlatformBody.Height, Walkers(), Target);
            PlaceFocus();
        }

        /// <summary>
        /// Dấu iconfocus (ảnh 65 × 47, bản ×2 → 32,5 × 23,5 đơn vị; đo trên ảnh 30/11 s11.png ~67 × 45 điểm ảnh = 31 × 21) giữa ngang
        /// hộp nhãn, đỉnh nhọn cách đỉnh nhãn ~9 đơn vị (s11: 19 điểm ảnh). Dấu nhấp nhô lên xuống (s0: 37 điểm ảnh = 17 đơn vị), nhịp
        /// chưa đo: Unity vẽ đứng yên ở chỗ s11. Code vẽ trong sqkf.a_(g, x, y) (0x104e4a0, đọc sqh.q ở 0x1050464). [Đo ảnh. Còn mở: toạ
        /// độ trong code và nhịp nhấp nhô, xem docs/app/events/06-map-mobs.md#tấn-công]
        /// </summary>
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
                focus.rectTransform.sizeDelta = AttackArt.FocusSize * Scale;
            }
            focus.enabled = true;
            focus.rectTransform.SetAsLastSibling();
            MobWalker w = Entities.Mobs[Target].Walker;
            // Đỉnh nhãn như MobLabel.Box (B + J − O/2), cộng MapEntityDraw.Drop vì dấu nằm ở world, không trong nút Mobs (đã hạ 7).
            float labelTop = w.B + MobLabel.LabelOffset - MobLabel.Height / 2 + MapEntityDraw.Drop;
            float left = w.CenterX - AttackArt.FocusSize.x / 2, top = labelTop - AttackArt.FocusGap - AttackArt.FocusSize.y;
            focus.rectTransform.anchoredPosition = new Vector2(left, -top) * Scale;
        }
    }
}
