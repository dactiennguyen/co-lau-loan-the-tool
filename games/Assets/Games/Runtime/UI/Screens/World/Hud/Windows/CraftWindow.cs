using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Craft;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudSmithSpec;
using SmithPortrait = Games.UI.Specs.HudSmithSpec.Portrait;
using static Games.UI.Screens.HudChrome;
using static Games.UI.Screens.SmithWindow;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ Chế tạo trang bị / cánh / Băng Kiếm của Pháp sư: <c>com.g.e.sqad</c> (cửa sổ Luyện đá) mở bằng <c>s2c/99</c> với n = 2 / 5 ô
    /// (captures/evidence-craft-0312/README.md). Tab Kết hợp: lưới nguyên liệu và chữ công thức; tab Hành trang: chọn cả chồng; nút Kết
    /// hợp gửi Craft (<see cref="ICraftService"/>: server hay nguồn giả Offline). Trạng thái ở <see cref="CraftBench"/>.
    /// Dùng chung khung, ô và tiền của Pháp sư (<see cref="SmithWindow.SmithLayout"/>, <c>using static</c>).
    /// </summary>
    sealed class CraftWindow : HudWindowBase
    {
        const string CraftName = "Craft";

        CraftBench _craft;
        ICraftService _craftService;
        int _craftTab;
        RectTransform _craftRoot;
        UiLoading _craftBusy;

        public CraftWindow(HudWindows host) : base(host) { }

        /// <summary>Cửa sổ Chế tạo đang mở (mock, test).</summary>
        internal CraftBench Bench => Current == CraftName ? _craft : null;

        CraftWindowLife _craftLife;

        /// <summary>Mở cửa sổ rỗng ở tab đầu (như <c>sqad.a(S,S,I)</c> rồi <c>show</c>).</summary>
        public void Open(CraftBench bench, ICraftService service)
        {
            RectTransform block = Begin(CraftName, false);
            DetachCraft();
            _craft = bench;
            _craftService = service;
            _craftTab = 0;
            if (service != null)
            {
                service.Crafted += OnCraftResult;
                service.Refused += OnCraftRefused;
                service.Said += HudToast;
            }
            CraftWindowLife life = block.gameObject.AddComponent<CraftWindowLife>();
            _craftLife = life;
            // Destroy của Unity chạy cuối khung: cửa sổ cũ bị huỷ sau khi cửa sổ mới đã nghe thì không được gỡ nghe của cửa sổ mới.
            life.Gone = () =>
            {
                if (ReferenceEquals(_craftLife, life)) DetachCraft();
            };
            life.Service = service;
            Image dim = UiKit.Nine(block, "Dim", Spec.Dim, Spec.DimSlice, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            UiKit.Stretch(dim.rectTransform);
            UiKit.Click(dim, Close).transition = Selectable.Transition.None;
            _craftRoot = SmithWindowNode(block);
            bench.Open(CraftHave);
            DrawCraft();
        }

        /// <summary>Túi / tiền vừa đổi (server): bỏ chồng đã hết khỏi lưới, vẽ lại nếu đang mở.</summary>
        public void Refresh()
        {
            if (Current != CraftName || _craft == null) return;
            _craft.Sync(CraftBagItem, Hud.State.Xu, Hud.State.XuLock);
            DrawCraft();
        }

        void DetachCraft()
        {
            if (_craftService != null)
            {
                _craftService.Crafted -= OnCraftResult;
                _craftService.Refused -= OnCraftRefused;
                _craftService.Said -= HudToast;
            }
            _craftService = null;
            CraftIdle();
        }

        ItemStack CraftBagItem(int slot)
        {
            HudState s = Hud.State;
            return slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
        }

        /// <summary>Số món mã <paramref name="id"/> trong túi (số "có" của chữ công thức).</summary>
        long CraftHave(uint id)
        {
            long n = 0;
            foreach (ItemStack it in Hud.State.BagItems)
                if (it != null && it.ItemId == id) n += Math.Max(1, it.Quantity);
            return n;
        }

        void DrawCraft()
        {
            if (_craftRoot == null || _craft == null) return;
            _craftRoot.ClearChildren(detach: true);
            CraftBench b = _craft;
            SmithGeo g = SmithLayout();
            float w = g.W, h = g.H;
            Image frame = UiKit.Nine(_craftRoot, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, 0, 0, w, h);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, Spec.PlateTop, plateW, plateH);
            UiKit.Txt(plate.transform, "Title", b.Title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, plateW, plateH);
            UiKit.Click(UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, g.Close), Close);
            Tab(f, SmithSpec.TabFuse, _craftTab == 0, g.Tab0, () => CraftTab(0));
            Tab(f, SmithSpec.TabBag, _craftTab == 1, g.Tab1, () => CraftTab(1));
            RectTransform stack = UiKit.Node(f, "Stack", g.Stack);
            if (_craftTab == 1)
            {
                CraftBag(stack, g);
            }
            else
            {
                int n = Math.Max(b.Slots, b.Grid.Count);
                CraftGrid(stack, g);
                Rect textRect = g.Portrait ? SmithPortrait.FuseText(n, g.ContentW) : Spec.Fuse.Text;
                Image panel = Panel(stack, "Text", textRect);
                Text t = UiKit.Txt(panel.transform, "Body", SmithRich(b.Text), TextStyle.Body(Spec.TextPanel.Size, Color.black, TextAnchor.UpperLeft).Wrapped(),
                    Spec.TextPanel.Inset, Spec.TextPanel.Top - Spec.TextPanel.Size, g.Portrait ? SmithPortrait.TextWidth(g.ContentW) : Spec.TextPanel.Width,
                    textRect.height - Spec.TextPanel.Top);
                t.verticalOverflow = VerticalWrapMode.Truncate;
                CraftStart(f, g);
            }
            HudState s = Hud.State;
            SmithMoney(f, g, 0, HudCommonSpec.Xu, Spec.Money.XuIcon, s.Xu);
            SmithMoney(f, g, 1, HudCommonSpec.XuLock, Spec.Money.XuLockIcon, s.XuLock);
            SmithMoney(f, g, 2, HudCommonSpec.Gold, Spec.Money.GoldIcon, s.Luong);
        }

        void CraftTab(int tab)
        {
            Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            _craftTab = tab;
            DrawCraft();
        }

        void CraftStart(RectTransform f, SmithGeo g)
        {
            Image bg = UiKit.Nine(f, "Start", Spec.StartUp, Spec.StartSlice, g.Start);
            UiKit.Txt(bg.transform, "Label", SmithSpec.StartFuse, TextStyle.Heading(Spec.StartFont, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.Start.width,
                Spec.Start.height).raycastTarget = false;
            Button button = UiKit.Click(bg, CraftBegin);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                pressedSprite = UiKit.Sliced(Spec.StartDown, Spec.StartSlice), disabledSprite = UiKit.Sliced(Spec.StartDisabled, Spec.StartSlice),
            };
            button.interactable = _craft.StartLit;
        }

        /// <summary>Lưới <c>sqj</c> n ô (căn giữa như <c>sqfs</c>), mỗi ô một chồng đã đặt.</summary>
        void CraftGrid(RectTransform stack, SmithGeo g)
        {
            List<CraftPlaced> grid = _craft.Grid;
            int n = Math.Max(_craft.Slots, grid.Count);
            Image panel = Panel(stack, "Grid", g.Portrait ? SmithPortrait.FuseGrid(n, g.ContentW) : Spec.Fuse.Grid);
            float left = g.Portrait ? SmithPortrait.CellLeft(n, g.ContentW) : HudCraftSpec.Cells.Left(n);
            int cols = g.Portrait ? SmithPortrait.Columns(g.ContentW) : HudCraftSpec.Cells.Columns;
            for (int i = 0; i < n; i++)
            {
                float x = left + HudCraftSpec.Cells.Step * (i % cols);
                float y = HudCraftSpec.Cells.Top + HudCraftSpec.Cells.Step * (i / cols);
                CraftPlaced p = i < grid.Count ? grid[i] : null;
                ItemStack it = p != null ? CraftBagItem(p.Slot) : null;
                SmithSlot(panel.transform, "Cell " + i, it, x, y, HudCraftSpec.Cells.Size, it != null ? () => CraftPlacedInfo(p) : (Action)null);
            }
        }

        void CraftBag(RectTransform stack, SmithGeo g)
        {
            HudState s = Hud.State;
            Panel(stack, "Bag", 0, 0, g.Stack.width, g.Stack.height);
            float inner = g.Stack.width - 2 * Spec.Bag.Inset;
            RectTransform list = Scroll(stack, "BagScroll", Spec.Bag.Inset, Spec.Bag.Inset, inner, g.Stack.height - 2 * Spec.Bag.Inset, out _);
            int open = Math.Max(0, s.BagOpen);
            int cols = g.Portrait ? SmithPortrait.BagColumns(g.ContentW) : Spec.Bag.Columns;
            int rows = (open + cols - 1) / cols;
            float x0 = (inner - (cols * Spec.Bag.Step - (Spec.Bag.Step - Spec.Bag.Size))) / 2;
            for (int i = 0; i < rows * cols; i++)
            {
                float x = x0 + Spec.Bag.Step * (i % cols), y = Spec.Bag.Top + Spec.Bag.Step * (i / cols);
                if (i >= open)
                {
                    UiKit.Img(list, "Locked " + i, HudListSpec.SlotLocked, x, y, Spec.Bag.Size, Spec.Bag.Size);
                    continue;
                }
                ItemStack shown = _craft.Shown(i, CraftBagItem(i));
                int slot = i;
                SmithSlot(list, "Bag " + i, shown, x, y, Spec.Bag.Size, shown != null ? () => CraftBagInfo(slot) : (Action)null);
            }
            ContentHeight(list, Mathf.Max(g.Stack.height - 2 * Spec.Bag.Inset, Spec.Bag.Top + Spec.Bag.Step * rows));
        }

        /// <summary>Chạm món ở Hành trang: bảng chi tiết với "Chọn" (<c>com.g.l.sqo</c> 20; "Chọn nhiều" chỉ cho đá).</summary>
        void CraftBagInfo(int slot)
        {
            ItemStack raw = CraftBagItem(slot), shown = _craft.Shown(slot, raw);
            if (shown == null) return;
            Host.ItemInfo(shown, -1, -1, new List<(string, Action)> { (SmithSpec.Pick, () => { Host.ClosePopupNamed(ItemInfoWindow.PopupName); CraftPut(slot, raw); }) });
        }

        /// <summary>Chạm chồng trong lưới: "Bỏ ra" (<c>com.g.l.sqq</c> 10; "Bắt đầu" chỉ khi có món ô trái, cửa sổ này không có).</summary>
        void CraftPlacedInfo(CraftPlaced p)
        {
            ItemStack it = p != null ? CraftBagItem(p.Slot) : null;
            if (it == null) return;
            Host.ItemInfo(it, -1, -1, new List<(string, Action)> { (SmithSpec.TakeOut, () => { Host.ClosePopupNamed(ItemInfoWindow.PopupName); CraftTakeOut(p); }) });
        }

        void CraftPut(int slot, ItemStack raw)
        {
            if (_craft == null) return;
            if (!ReferenceEquals(CraftBagItem(slot), raw)) { HudToast(CraftErrorText.Of(CraftError.ItemChanged)); return; }
            CraftRefusal refusal = _craft.Put(slot, raw, CraftBagItem, CraftHave, Hud.State.Xu, Hud.State.XuLock);
            if (refusal.Error != CraftError.None) HudToast(CraftErrorText.Of(refusal, _craft.Text));
            DrawCraft();
        }

        void CraftTakeOut(CraftPlaced p)
        {
            _craft.TakeOut(p, CraftBagItem, CraftHave, Hud.State.Xu, Hud.State.XuLock);
            DrawCraft();
        }

        /// <summary>Nút Kết hợp (<c>sqad.e(11)</c>): kiểm như game gốc, hộp bận "Đang chế tạo …", gửi Craft (một lần).</summary>
        void CraftBegin()
        {
            if (_craft == null) return;
            CraftError check = _craft.StartCheck();
            if (check == CraftError.NothingPlaced) return;
            if (check != CraftError.None) { HudToast(CraftErrorText.Of(check)); return; }
            if (_craftBusy != null) return;
            if (_craftService == null) { HudToast(RemoteWorldSource.NotConnected); return; }
            _craftBusy = UiKit.Loading(CurrentRoot, _craft.BusyText);
            _craftBusy.CloseAfter = BenchBusySpec.Timeout;
            if (!_craftService.Craft(_craft.Recipe.Id, 1))
            {
                CraftIdle();
                HudToast(RemoteWorldSource.Lost);
            }
        }

        void CraftIdle()
        {
            if (_craftBusy != null) _craftBusy.Close();
            _craftBusy = null;
        }

        void OnCraftResult(CraftResultRow r)
        {
            if (_craft == null) return;
            CraftIdle();
            _craft.Result(r);
            Hud.Refresh(); // Offline: tiền trên HUD (Online: gói nhân vật của server)
            Refresh();
        }

        void OnCraftRefused(string text)
        {
            CraftIdle();
            if (_craftService?.RefusalShown != true) HudToast(text);
        }
    }

    /// <summary>Gỡ nghe Chế tạo khi cửa sổ đóng; mỗi khung đếm hạn chờ sau Notice (<see cref="ICraftService.Tick"/>).</summary>
    sealed class CraftWindowLife : MonoBehaviour
    {
        public Action Gone;
        public ICraftService Service;

        void Update() => Service?.Tick(Time.unscaledDeltaTime);

        void OnDestroy() => Gone?.Invoke();
    }
}
