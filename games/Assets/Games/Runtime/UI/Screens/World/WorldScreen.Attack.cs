namespace Games.UI.Screens
{
    /// <summary>
    /// Nút chém trên màn bản đồ (MapView.Attack.cs, docs/app/events/06-map-mobs.md#tấn-công). Trúng quái thì game gửi c2s/15
    /// (mobId, cờ 1), server trả s2c/22 sau ~2,5 s và mở màn trận (màn VS rồi bàn cờ). Client chưa có màn trận: dừng ở đây với
    /// thông báo "Vào trận", quái đứng yên trong lúc đó rồi đi tiếp.
    /// </summary>
    public sealed partial class WorldScreen
    {
        /// <summary>Thời gian thông báo và giữ quái đứng (giây), bằng thời gian toast mặc định.</summary>
        const float FightNotice = 2f;

        /// <summary>MOCK (UiMock "attack:"): bấm chém rồi chạy <paramref name="ticks"/> tick, dừng ở bước đó để chụp. False khi không chém được.</summary>
        public bool PoseAttack(int ticks) => view != null && view.PoseAttack(ticks);

        /// <summary>MOCK (UiMock "jump:N"): nhảy rồi dừng sau N tick để chụp tư thế.</summary>
        public Games.Core.World.MoveState PoseJump(int ticks)
        {
            if (view == null) return Games.Core.World.MoveState.Stand;
            // Dừng vật lý sau khi đặt tư thế (như camera đặt tay): Update không cho nhân vật rơi tiếp trước lúc chụp.
            free = true;
            return view.PoseJump(ticks);
        }

        /// <summary>MOCK (UiMock "attack-target"): như bấm nút đổi mục tiêu một lần; trả chỉ số quái được chọn (−1 khi không có).</summary>
        public int MockSwitchTarget() => view != null ? view.SwitchTarget() : -1;

        string shownTarget;

        /// <summary>Thẻ mục tiêu góc trên-trái theo mục tiêu đang chọn (WorldHud.ShowTarget, chữ như sqlp.L).</summary>
        void SyncTarget()
        {
            string text = view?.TargetLabel ?? "";
            if (text == shownTarget) return;
            shownTarget = text;
            hud.ShowTarget(text);
        }

        void OnFight(int mob)
        {
            // HOOK trận: nối server thì gửi c2s/15 (mobId của quái, 1) ở đây và chờ s2c/22 (05-battle.md#c2s-15).
            Toast("Vào trận", FightNotice);
            view?.EndFightAfter(FightNotice);
        }
    }
}
