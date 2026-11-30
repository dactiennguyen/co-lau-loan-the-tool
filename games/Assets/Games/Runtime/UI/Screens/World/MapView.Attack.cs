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
        /// <summary>Quái đang trong trận (đứng yên), −1 khi không có.</summary>
        public int Fighting { get; private set; } = -1;
        int fightingSpeed;
        /// <summary>Mục tiêu do chạm (bỏ khi hết chạm) hay do nút đổi mục tiêu (giữ).</summary>
        bool touchTarget;
        float fightUntil = float.PositiveInfinity;
        Image focus;

        List<MobWalker> Walkers()
        {
            var list = new List<MobWalker>();
            if (Entities != null) foreach (MapEntityLayer.MobView m in Entities.Mobs) list.Add(m.Walker);
            return list;
        }

        /// <summary>
        /// Bấm chém (phím FIRE −5). Không chém được (trên không, trên thang, đang chém) thì false. Hộp đánh sqlp.n trước mặt chạm
        /// quái thì quái đó thành mục tiêu và vào trận ngay lúc bấm; không chạm thì chỉ chém (video 30/11). [Suy luận: lúc gửi c2s/15
        /// so với hoạt ảnh chưa đo, không thử trận vì tài khoản bị cấm EXP]
        /// </summary>
        public bool Attack()
        {
            if (Body == null || Fighting >= 0 || !Body.StartAttack()) return false;
            ShowAttackPose();
            int hit = MapAttack.Target(Body.X, Body.Y, Body.FacingRight, Walkers(), Target);
            if (hit >= 0)
            {
                Target = hit;
                StartFight(hit);
            }
            PlaceFocus();
            return true;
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

        /// <summary>Nút đổi mục tiêu: quái kế tiếp (thứ tự mảng) trong khung camera (<see cref="MapAttack.NextTarget"/>).</summary>
        public int SwitchTarget()
        {
            Vector2 view = viewport.rect.size / Scale;
            Target = MapAttack.NextTarget(Walkers(), Target, Camera.x, Camera.y, view.x, view.y);
            touchTarget = false;
            PlaceFocus();
            return Target;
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
        /// Mỗi khung: hitbox thân chạm quái thì chọn nó (game 1.1.1: "chạm quái chỉ chọn nó"; điện thoại 30/11: chạm Gà Điên thì có
        /// dấu iconfocus trên nhãn và thẻ "Gà Điên lv1" góc trên-trái, đi ra xa ~30 đơn vị thì cả hai mất). Mục tiêu chọn bằng nút
        /// đổi mục tiêu thì giữ. [Đo: chọn khi chạm, bỏ khi hết chạm; so bằng hitbox thân m: Suy luận]
        /// </summary>
        void UpdateTarget()
        {
            if (Fighting >= 0 && Time.unscaledTime >= fightUntil) EndFight();
            if (Body != null && Entities != null && Fighting < 0)
            {
                int touch = MapAttack.Target(MapAttack.Body(Body.X, Body.Y), Walkers(), Target);
                if (touch >= 0) { Target = touch; touchTarget = true; }
                else if (touchTarget) { Target = -1; touchTarget = false; }
            }
            PlaceFocus();
        }

        /// <summary>
        /// Dấu iconfocus (ảnh 65 × 47, bản ×2 → 32,5 × 23,5 đơn vị; đo trên ảnh 30/11 s11.png ~67 × 45 điểm ảnh = 31 × 21) giữa ngang
        /// hộp nhãn, đỉnh nhọn cách đỉnh nhãn ~9 đơn vị (s11: 19 điểm ảnh). Dấu nhấp nhô lên xuống (s0: 37 điểm ảnh = 17 đơn vị), nhịp
        /// chưa đo: Unity vẽ đứng yên ở chỗ s11. Code vẽ trong sqkf.a_(g, x, y) (0x104e4a0, đọc sqh.q ở 0x1050464). [Đo ảnh; nhịp
        /// nhấp nhô: chưa đo]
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
            float left = w.CenterX - AttackArt.FocusSize.x / 2, top = w.B - MobLabel.Height - AttackArt.FocusGap - AttackArt.FocusSize.y;
            focus.rectTransform.anchoredPosition = new Vector2(left, -top) * Scale;
        }
    }
}
