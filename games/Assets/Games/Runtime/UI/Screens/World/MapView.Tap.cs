using Games.Core.Map;
using UnityEngine;

namespace Games.UI.Screens
{
    sealed partial class MapView
    {
        // docs/app/player-menu-ui.md#chạm-bản-đồ
        /// <summary>
        /// Chạm bản đồ tại <paramref name="stage"/> (toạ độ sân khấu, y xuống) theo đúng thứ tự <c>sqis.g(II)</c> 0x1021a58, thứ đầu tiên
        /// trúng thì dừng: biểu tượng nói chuyện trên NPC đang chọn (xét tầm như nút chém) → người chơi khác (chỉ chọn) → hộp bản ghi
        /// NPC (chưa chọn thì chọn, đã chọn thì xét tầm) → hòm đồ rơi (chưa chọn thì chọn, đã chọn thì hỏi nhặt hoặc đi tới) → quái
        /// (chỉ chọn, con trúng sau cùng). Không trúng gì thì thôi.
        /// </summary>
        public void TapAt(Vector2 stage)
        {
            Vector2 world = Camera + stage;
            int x = Mathf.FloorToInt(world.x), y = Mathf.FloorToInt(world.y);
            if (TargetNpc != null && TargetNpc.SelectHitAt(x, y) && TargetAct()) return;
            int player = PlayerAt(x, y);
            if (player >= 0)
            {
                SelectPlayer(player);
                return;
            }
            if (Entities != null)
                foreach (MapEntityLayer.NpcView n in Entities.Npcs)
                    if (n.Place.type == MapPlace.Npc && MapAttack.NpcTapHits(x, y, n.Place))
                    {
                        Entities.TapBody(n);
                        return;
                    }
            foreach (DropView d in _drops)
                if (DropTappable(d.Drop) && MapAttack.DropTapHits(x, y, d.Drop.X, d.Drop.Y, d.Drop.Width, d.Drop.Height))
                {
                    TapDrop(d.Drop);
                    return;
                }
            if (Entities == null) return;
            int mob = MapAttack.MobAt(x, y, Walkers(), MobShown);
            if (mob >= 0) SelectMob(mob, null);
        }

        // sqhk.a(d) 0xe0af24: byte a = 1 từ lúc tạo, F tắt khi hết giờ, còn trong mảng. Nằm yên vẫn chạm được; nháy giây cuối
        // (Visible) chỉ là vẽ.
        static bool DropTappable(GroundDrop d) => !d.Gone;
    }
}
