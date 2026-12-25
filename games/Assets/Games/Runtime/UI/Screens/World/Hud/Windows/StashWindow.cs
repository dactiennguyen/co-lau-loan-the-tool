using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Items;
using Games.Core.Smith;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudStashSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Kho đồ của NPC Ngọc Nga, như <c>com.g.u.sqa</c> của game gốc 1.2.1 (docs/app/hud-windows.md#kho-đồ): hai lưới Kho đồ và Hành
    /// trang, chạm món để Lấy ra / Cất vào, nút Sắp xếp cho kho. Server giữ đồ: mỗi lệnh gửi qua <see cref="IStashHandler"/>, hộp chờ
    /// tới khi có trả lời, rồi các ô đổi tại chỗ (giữ chỗ cuộn).
    /// </summary>
    sealed class StashWindow : HudWindowBase
    {
        public const string Name = "Stash";

        public StashWindow(HudWindows host) : base(host) { }

        readonly HudQuantityBox _quantity = new HudQuantityBox();
        readonly List<HudRun> _cells = new List<HudRun>();
        Text _stashCount, _bagCount;
        SelfWindow.SkillFocus _stashFocus, _bagFocus;
        int _capacity, _bagOpen;

        HudState S => Hud.State;

        public void Open()
        {
            Spec.Layout lay = Spec.Layout.Now;
            (int sw, int sh) = StageMode.Portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            Rect box = HudPortraitDialogSpec.Box(lay.W, lay.H, sw, sh);
            RectTransform f = Dialog(Name, L.T("stash.window.title"), StageMode.Portrait ? FromStage(box) : box);
            _cells.Clear();
            (_capacity, _bagOpen) = (S.Stash.Slots.Length, S.Items.BagOpen);
            _stashCount = Pane(f, "Stash", L.T("stash.window.title"), lay.Stash, _capacity, S.Stash.At, TapStash, out _stashFocus);
            _bagCount = Pane(f, "Bag", L.T("stash.window.bag"), lay.Bag, _bagOpen, BagAt, TapBag, out _bagFocus);
            Btn(f, L.T("self.bag.sort"), true, lay.Sort, Sort);
            PinLockRow.Build(f, Hud, lay.Lock);
            Counts();
        }

        /// <returns>chữ số ô đã dùng của khung.</returns>
        Text Pane(RectTransform f, string name, string title, Spec.Pane p, int open, Func<int, ItemStack> at, Action<int, Rect, Rect> tap, out SelfWindow.SkillFocus focus)
        {
            UiKit.Txt(f, name + "Title", title, TextStyle.Heading(Spec.LabelSize, Ink, TextAnchor.MiddleLeft), p.Title);
            Text count = UiKit.Txt(f, name + "Count", "", TextStyle.Heading(Spec.LabelSize, GroupInk, TextAnchor.MiddleRight), p.Count);
            Panel(f, name + "Panel", p.Panel);
            RectTransform grid = SlotScroll(f, name + "Grid", p.View);
            int rows = ItemSlotRules.Rows(open, p.Cols);
            float contentH = Mathf.Max(p.View.height, p.CellY + Spec.Step * rows);
            ContentHeight(grid, contentH);
            var clip = new Rect(0, 0, p.View.width, contentH);
            for (int i = 0; i < rows * p.Cols; i++)
            {
                int slot = i;
                var box = new Rect(p.CellX + Spec.Step * (i % p.Cols), p.CellY + Spec.Step * (i / p.Cols), Spec.Cell, Spec.Cell);
                if (ItemSlotRules.Locked(i, open))
                {
                    UiKit.Img(grid, "Locked " + i, HudListSpec.SlotLocked, box);
                    continue;
                }
                _cells.Add(new HudRun(grid, () => ItemSlotKey(at(slot)), () =>
                {
                    EmptySlot(grid, "Cell " + slot, box.x, box.y, Spec.Cell);
                    if (at(slot) is ItemStack it) ItemSlot(grid, "Item " + slot, it, box.x, box.y, Spec.Cell, () => tap(slot, box, clip));
                }));
            }
            focus = SelfWindow.SkillFocus.Make(grid);
            return count;
        }

        ItemStack BagAt(int slot) => slot >= 0 && slot < S.Items.Bag.Count ? S.Items.Bag[slot] : null;

        void Counts()
        {
            _stashCount.text = L.F("stash.text.count", ("used", S.Stash.Used), ("capacity", _capacity));
            _bagCount.text = L.F("stash.text.count", ("used", S.Items.Bag.Count(it => it != null)), ("capacity", _bagOpen));
        }

        /// <summary>Gói Stash, Bag… vừa tới: đổi đúng các ô khác trước; sức chứa đổi thì dựng lại (giữ chỗ cuộn).</summary>
        public void ServerUpdated()
        {
            if (Current != Name) return;
            if (_capacity != S.Stash.Slots.Length || _bagOpen != S.Items.BagOpen)
            {
                Host.KeepScroll(Open);
                return;
            }
            bool changed = false;
            foreach (HudRun cell in _cells) changed |= cell.Refresh();
            if (!changed) return;
            _stashFocus.Hide();
            _bagFocus.Hide();
            Counts();
        }

        void TapStash(int slot, Rect box, Rect clip)
        {
            _bagFocus.Hide();
            _stashFocus.At(box, clip);
            ItemStack it = S.Stash.At(slot);
            string label = L.T("stash.button.withdraw");
            Host.ItemInfo(it, -1, -1, new List<(string label, Action act)>
                { (label, () => Hud.Unlocked(() => Move(it, label, () => S.Stash.At(slot), n => Hud.StashHandler.Withdraw(it, slot, n)))) }, stashSlot: slot);
        }

        void TapBag(int slot, Rect box, Rect clip)
        {
            _stashFocus.Hide();
            _bagFocus.At(box, clip);
            ItemStack it = BagAt(slot);
            string label = L.T("stash.button.deposit");
            Host.ItemInfo(it, -1, slot, new List<(string label, Action act)>
                { (label, () => Move(it, label, () => BagAt(slot), n => Hud.StashHandler.Deposit(it, slot, n))) });
        }

        /// <summary>Nút Lấy ra / Cất vào: ô đã thành món khác thì báo, không gửi nhầm; chồng trên 1 hỏi số lượng.</summary>
        void Move(ItemStack it, string label, Func<ItemStack> now, Func<int, string> send)
        {
            Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            void Go(int quantity)
            {
                if (SameItem(it, now())) Send(() => send(quantity));
                else HudToast(L.T("stash.notice.changed"));
            }
            if (it.Quantity > 1 && SameItem(it, now())) _quantity.Open(CurrentRoot, it, label, label, Go);
            else Go(1);
        }

        void Sort()
        {
            if (S.Stash.Used == 0) HudToast(L.T("stash.notice.empty"));
            else Send(() => Hud.StashHandler.Sort());
        }

        void Send(Func<string> send)
        {
            if (Hud.StashHandler == null)
            {
                HudToast(Offline);
                return;
            }
            string error = send();
            if (!string.IsNullOrEmpty(error)) HudToast(error);
            else if (Hud.StashHandler.Waiting)
                UiTimedWait.Show(Host.HudRoot, () => Hud.StashHandler == null || !Hud.StashHandler.Waiting, () => HudToast(TimedWaitSpec.TimeoutText));
        }

        /// <summary>Ô còn đúng món người chơi đã chạm (như game gốc so lại trước khi gửi).</summary>
        internal static bool SameItem(ItemStack a, ItemStack b) =>
            a != null && b != null && a.ItemId == b.ItemId && a.Quantity == b.Quantity && a.Locked == b.Locked && a.Plus == b.Plus && a.Element == b.Element
            && a.Quality == b.Quality && a.Stats.SequenceEqual(b.Stats) && GemSpec.SameGems(a, b);
    }
}
