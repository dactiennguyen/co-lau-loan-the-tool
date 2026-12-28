using System;
using System.Linq;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Open;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActionSpec = Games.Core.Items.ItemActionSpec;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using Spec = Games.UI.Specs.HudChooseGearSpec;
using PickSpec = Games.UI.Specs.HudPickItemSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Menu loại đồ của hộp chọn loại (game-server/docs/rules/open.md#hộp-chọn-loại-đồ): mỗi loại có trong hộp một nút, bấm thì hỏi lại rồi
    /// gửi; món trong loại đó server bốc. Đóng menu thì hộp còn nguyên.
    /// </summary>
    sealed class ChooseGearWindow : HudWindowBase
    {
        public const string Name = "ChooseGear";

        /// <summary>Thứ tự nút theo loại món (<see cref="ItemSpec.TypeNames"/>): Nón, Áo, Vũ khí, Nhẫn, Giày, Dây chuyền.</summary>
        static readonly int[] TypeOrder = { 0, 1, 2, 3, 8, 9 };

        public ChooseGearWindow(HudWindows host) : base(host) { }

        internal void Open(int slot)
        {
            HudState s = Hud.State;
            ItemStack held = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (held == null || !s.Items.Choosers.TryGetValue(held.ItemId, out int[] kinds)) return;
            int box = held.ItemId;
            int[] types = TypeOrder.Where(t => kinds.Contains(ItemCatalog.EquipKind(t))).ToArray();
            float h = Spec.Height(types.Length);
            (int sw, int sh) = StageMode.Portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            Rect at = HudPortraitDialogSpec.Box(Spec.W, h, sw, sh);
            RectTransform f = Dialog(Name, L.F("item.choose.title", ("item", Items.Name(box))), StageMode.Portrait ? FromStage(at) : at);
            AfterCloseButton(f, () => Hud.OpenSelf(0));
            UiKit.Txt(f, "Note", L.T("item.choose.note"), TextStyle.Body(HudFontSpec.Size16, TextInk, TextAnchor.MiddleCenter), Spec.Note);
            for (int i = 0; i < types.Length; i++)
            {
                int type = types[i];
                Card(f, type, Spec.Card.At(i, types.Length), () => Confirm(slot, box, type));
            }
        }

        static void Card(RectTransform f, int type, Rect r, Action click)
        {
            int kind = ItemCatalog.EquipKind(type);
            Image card = UiKit.Nine(f, "Kind " + kind, CommonSpec.RowCard, CommonSpec.RowCardSlice, r.x, r.y, r.width, r.height);
            UiKit.Click(card, click);
            Image icon = UiKit.Img(card.transform, "Icon", HudSelfSpec.Equip.Placeholders, (r.width - Spec.Card.IconSize) / 2, Spec.Card.IconTop, Spec.Card.IconSize, Spec.Card.IconSize);
            icon.raycastTarget = false;
            if (HudArt.Current != null && HudArt.Current.Cell(HudSelfSpec.Equip.Placeholders, HudSelfSpec.Equip.PlaceholderCells, kind) is Sprite cell) icon.sprite = cell;
            UiKit.Txt(card.transform, "Name", ItemCatalog.TypeName(type), TextStyle.Body(HudFontSpec.Size16, TextInk, TextAnchor.MiddleCenter), 0, Spec.Card.NameTop, r.width, Spec.Card.NameH);
        }

        void Confirm(int slot, int box, int type)
        {
            string ask = L.F("item.choose.ask", ("box", Items.Name(box)), ("kind", ItemCatalog.TypeName(type)));
            string fee = Fee(Hud.State, box);
            if (fee.Length > 0) ask += "\n" + fee;
            UiKit.Ask(CurrentRoot, ask, () => Hud.Unlocked(() => Take(slot, box, type)), null, ActionSpec.ConfirmYes, ActionSpec.ConfirmNo);
        }

        /// <summary>Dòng phí của hộp, kể cả phí Kim; "" khi không có phí.</summary>
        internal static string Fee(HudState s, int box)
        {
            if (!s.Items.OpenFees.TryGetValue(box, out ItemState.OpenFee fee) || fee.Fee < 1) return "";
            return fee.Currency == OpenFeeRow.Kim
                ? L.F("item.open_many.fee", ("fee", Dots(fee.Fee)), ("currency", L.T("common.currency.kim")))
                : OpenBatch.FeeLine(fee.Fee, fee.Currency, 1);
        }

        /// <summary>Gửi loại đã chọn rồi về túi đồ; kết quả hay lời từ chối (túi đầy, thiếu phí) tới bằng thông báo của server.</summary>
        void Take(int slot, int box, int type)
        {
            IWorldDataSource source = Hud.WorldSource;
            string error = source == null ? Offline : source.Choose(Hud.State, slot, box, ItemCatalog.EquipKind(type));
            Hud.OpenSelf(0);
            HudToast(error);
            if (source != null && source.OpenWaiting) UiTimedWait.Show(Host.HudRoot, () => !source.OpenWaiting, () => HudToast(TimedWaitSpec.TimeoutText));
        }
    }

    /// <summary>
    /// Cửa sổ hộp chọn món (game-server/docs/rules/open.md#hộp-chọn-món): mỗi món trong hộp một ô (icon, tên, hạn dùng hay số lượng), chạm thì
    /// hỏi lại rồi gửi, nhận đúng món đó. Đóng cửa sổ thì hộp còn nguyên.
    /// </summary>
    sealed class PickItemWindow : HudWindowBase
    {
        public const string Name = "PickItem";

        public PickItemWindow(HudWindows host) : base(host) { }

        internal void Open(int slot)
        {
            HudState s = Hud.State;
            ItemStack held = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (held == null || !s.Items.Pickers.TryGetValue(held.ItemId, out ItemState.PickGift[] gifts)) return;
            int box = held.ItemId;
            int n = Math.Min(gifts.Length, PickSpec.Cols * 3);
            (int sw, int sh) = StageMode.Portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            Rect at = HudPortraitDialogSpec.Box(PickSpec.W, PickSpec.Height(n), sw, sh);
            RectTransform f = Dialog(Name, L.F("item.pick.title", ("item", Items.Name(box))), StageMode.Portrait ? FromStage(at) : at);
            AfterCloseButton(f, () => Hud.OpenSelf(0));
            UiKit.Txt(f, "Note", L.T("item.pick.note"), TextStyle.Body(HudFontSpec.Size16, TextInk, TextAnchor.MiddleCenter), PickSpec.Note);
            for (int i = 0; i < n; i++)
            {
                ItemState.PickGift g = gifts[i];
                Card(f, g, PickSpec.Card.At(i, n), () => Confirm(slot, box, g));
            }
        }

        /// <summary>Tên món kèm hạn dùng ("(7 ngày)") hay số lượng ("2–3") khi có.</summary>
        internal static string Label(ItemState.PickGift g)
        {
            string name = Items.Name(g.Item);
            if (g.Days > 0) return name + " (" + L.F("item.pick.days", ("days", g.Days)) + ")";
            if (g.Max > 1) return name + " ×" + (g.Min == g.Max ? g.Min.ToString() : L.F("item.pick.qty", ("min", g.Min), ("max", g.Max)));
            return name;
        }

        static void Card(RectTransform f, ItemState.PickGift g, Rect r, Action click)
        {
            Image card = UiKit.Nine(f, "Item " + g.Item, CommonSpec.RowCard, CommonSpec.RowCardSlice, r.x, r.y, r.width, r.height);
            UiKit.Click(card, click);
            int icon = Items.Get(g.Item) is ItemDef d ? d.icon : -1;
            Image img = ItemIcon(card.transform, "Icon", icon, (r.width - PickSpec.Card.IconSize) / 2, PickSpec.Card.IconTop, PickSpec.Card.IconSize);
            img.raycastTarget = false;
            Text t = UiKit.Txt(card.transform, "Name", Label(g), TextStyle.Body(HudFontSpec.Size13, TextInk, TextAnchor.UpperCenter).Wrapped(),
                PickSpec.Card.NamePad, PickSpec.Card.NameTop, r.width - 2 * PickSpec.Card.NamePad, PickSpec.Card.NameH);
            t.raycastTarget = false;
            // Tên dài kèm hạn dùng (cải trang 7 ngày) ra ba dòng: thu chữ cho vừa ô thay vì tràn sang ô dưới.
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(t.fontSize * PickSpec.Card.FitMin));
        }

        void Confirm(int slot, int box, ItemState.PickGift g)
        {
            string ask = L.F("item.pick.ask", ("box", Items.Name(box)), ("item", Label(g)));
            string fee = ChooseGearWindow.Fee(Hud.State, box);
            if (fee.Length > 0) ask += "\n" + fee;
            UiKit.Ask(CurrentRoot, ask, () => Hud.Unlocked(() => Take(slot, box, g.Item)), null, ActionSpec.ConfirmYes, ActionSpec.ConfirmNo);
        }

        /// <summary>Gửi món đã chọn rồi về túi đồ; kết quả hay lời từ chối (túi đầy, thiếu phí) tới bằng thông báo của server.</summary>
        void Take(int slot, int box, int item)
        {
            IWorldDataSource source = Hud.WorldSource;
            string error = source == null ? Offline : source.Pick(Hud.State, slot, box, item);
            Hud.OpenSelf(0);
            HudToast(error);
            if (source != null && source.OpenWaiting) UiTimedWait.Show(Host.HudRoot, () => !source.OpenWaiting, () => HudToast(TimedWaitSpec.TimeoutText));
        }
    }
}
