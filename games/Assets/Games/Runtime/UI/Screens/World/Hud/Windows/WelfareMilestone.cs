using Games.Core.Items;
using Games.Core.Text;
using Games.Core.Welfare;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudCheckinSpec.Milestone;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    // docs/app/hud-windows.md#quà-mốc-tháng: chạm rương Mốc tháng của tab Điểm danh mở hộp "Mốc N ngày" (com.g.e.sqaa).
    sealed partial class WelfareWindow
    {
        /// <summary>Tên hộp quà mốc tháng trong cửa sổ Phúc lợi (test, mock).</summary>
        internal const string MilestoneName = "Milestone";

        /// <summary>Vùng chạm trong suốt trên rương và chữ của mốc <paramref name="days"/> ngày.</summary>
        void MilestoneHit(RectTransform page, HudState s, int days, Rect chest, float monthTop)
        {
            Image hit = UiKit.Image("Mark Hit " + days, page, new Color(0, 0, 0, 0));
            UiKit.Put(hit.rectTransform, Spec.Hit(chest, monthTop));
            UiKit.Click(hit, () =>
            {
                // Chưa có bảng của server (cờ sqy.f): không mở, như game gốc.
                WelfareState.Milestone m = s.Welfare.MonthMilestones.Find(x => x.Need == days);
                if (m != null) OpenMilestone(m);
            }).transition = Selectable.Transition.None;
        }

        /// <summary>Ô quà <paramref name="i"/>, chạm thì mở bảng chi tiết món như trong túi.</summary>
        void GiftCellInfo(Transform parent, int i, WelfareState.Reward r, bool dim, float x, float y, float size)
        {
            GiftCell(parent, "Reward " + i, r, dim, x, y, size);
            Image tap = UiKit.Image("Reward Hit " + i, parent, new Color(0, 0, 0, 0));
            UiKit.Put(tap.rectTransform, x, y, size, size);
            var shown = new ItemStack { ItemId = r.ItemId, Quantity = r.Quantity, Locked = r.Locked };
            UiKit.Click(tap, () => Host.ItemInfo(shown, -1, -1)).transition = Selectable.Transition.None;
        }

        /// <summary>Hộp quà của một mốc: dải ô quà (chạm ô xem chi tiết món; đã nhận thì mờ) và dòng trạng thái. Chỉ để xem: server tự trao
        /// lúc điểm danh đủ ngày, hộp không gửi gói. Chạm ngoài khung hay nút đóng thì đóng.</summary>
        void OpenMilestone(WelfareState.Milestone m)
        {
            if (CurrentRoot == null) return;
            bool claimed = m.State == WelfareMessages.Claimed;
            int n = m.Rewards.Count;
            Image block = UiKit.Image(MilestoneName, CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            void Shut() => Host.ClosePopup(popup);
            UiKit.Click(block, Shut).transition = Selectable.Transition.None;
            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(Spec.LabelW, Spec.PaneH(n));
            BagDialog.Shell(block.transform, L.F("welfare.checkin.milestone_title", ("days", m.Need)), box, Shut);
            RectTransform pane = UiKit.Node(block.transform, "Pane", box.Pane, Edge.C);
            for (int i = 0; i < n; i++)
            {
                WelfareState.Reward r = m.Rewards[i];
                Vector2 at = Spec.CellAt(i, n);
                GiftCellInfo(pane, i, r, claimed, at.x, at.y, Spec.Cell);
            }
            string state = claimed ? L.T("welfare.checkin.milestone_claimed") : L.F("welfare.checkin.milestone_auto", ("days", m.Need));
            UiKit.Txt(pane, "State", state, TextStyle.Body(Spec.LabelSize, claimed ? UiColor.Of(Spec.ClaimedInk) : HudColorSpec.Gdx.DarkGray, TextAnchor.MiddleCenter),
                0, Spec.LabelTop(n), Spec.LabelW, Spec.LabelH);
        }
    }
}
