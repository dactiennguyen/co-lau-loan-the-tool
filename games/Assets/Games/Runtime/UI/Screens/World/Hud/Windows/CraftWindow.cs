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
    /// (captures/evidence-craft-0312/README.md). Lưới nguyên liệu (ô trống đầu tiên có dấu "+" mở bảng chọn nguyên liệu, chọn cả chồng; không có
    /// tab Hành trang) và chữ công thức; nút Kết
    /// hợp gửi Craft (<see cref="ICraftService"/>: server hay nguồn giả Offline), chế được thì hiện bảng chi tiết món vừa chế. Trạng thái ở
    /// <see cref="CraftBench"/>. Mở ra là nguyên liệu tự vào lưới (<see cref="CraftBench.Fill"/>); chế ra phẩm chất cao thì có băng giữa màn.
    /// Dùng chung khung, ô và tiền của Pháp sư (<see cref="SmithWindow.SmithLayout"/>, <c>using static</c>).
    /// </summary>
    sealed class CraftWindow : HudWindowBase
    {
        const string CraftName = "Craft";

        CraftBench _craft;
        ICraftService _craftService;
        /// <summary>Bảng chọn nguyên liệu đang mở (<see cref="SmithWindow.PickerBoard"/>); null khi đóng.</summary>
        GameObject _picker;
        RectTransform _craftRoot;
        UiLoading _craftBusy;

        /// <summary>Hiệu ứng chế hỏng ở ô nguyên liệu đầu; chế được thì loé sáng ở bảng món vừa chế (<see cref="ShowMade"/>).</summary>
        readonly SmithFxPlayer _fx = new SmithFxPlayer();

        /// <summary>Băng giữa màn của món phẩm chất cao vừa chế; null khi không có.</summary>
        SmithFxBanner _banner;

        public CraftWindow(HudWindows host) : base(host) { }

        /// <summary>Cửa sổ Chế tạo đang mở (mock, test).</summary>
        internal CraftBench Bench => Current == CraftName ? _craft : null;

        /// <summary>Mở cửa sổ rỗng (như <c>sqad.a(S,S,I)</c> rồi <c>show</c>).</summary>
        public void Open(CraftBench bench, ICraftService service)
        {
            RectTransform block = Begin(CraftName, false); // Begin đóng cửa sổ đang mở: OnHide của Chế tạo cũ đã gỡ nghe
            _craft = bench;
            _craftService = service;
            _fx.Clear();
            if (service != null)
            {
                service.Crafted += OnCraftResult;
                service.Refused += OnCraftRefused;
                service.Said += HudToast;
            }
            CraftWindowLife life = block.gameObject.AddComponent<CraftWindowLife>();
            life.Service = service;
            life.Frame = FxFrame;
            Image dim = UiKit.Nine(block, "Dim", Spec.Dim, Spec.DimSlice, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            UiKit.Stretch(dim.rectTransform);
            UiKit.Click(dim, Close).transition = Selectable.Transition.None;
            _craftRoot = SmithWindowNode(block);
            bench.Open(CraftHave);
            Fill();
            DrawCraft();
        }

        /// <summary>Túi / tiền vừa đổi (server): bỏ chồng đã hết khỏi lưới, vẽ lại nếu đang mở.</summary>
        public void Refresh()
        {
            if (Current != CraftName || _craft == null) return;
            _craft.Sync(CraftBagItem, Hud.State.Money.Xu);
            Fill();
            DrawCraft();
            ShowMade();
        }

        /// <summary>Số ô túi được dùng.</summary>
        int BagSlots => Math.Min(Math.Max(0, Hud.State.Items.BagOpen), Hud.State.Items.Bag.Count);

        void Fill() => _craft.Fill(BagSlots, CraftBagItem, CraftHave, Hud.State.Money.Xu);

        /// <summary>
        /// Món vừa chế đã vào túi: hiện ngay bảng chi tiết (phẩm chất, hệ, chỉ số) trên cửa sổ Chế tạo, khỏi đóng ra xem túi rồi đặt lại
        /// nguyên liệu. Còn đủ nguyên liệu và phí thì có nút "Chế tiếp". game-server/docs/rules/craft.md#xem-món-vừa-chế-client
        /// </summary>
        void ShowMade()
        {
            int slot = _craft.TakeMade(Hud.State.Items.Bag);
            if (slot < 0) return;
            ItemStack made = CraftBagItem(slot);
            PlayFx(MadeFx(made));
            MadePopup(made, slot);
        }

        /// <summary>Bảng món vừa chế (hiệu ứng theo <see cref="_fx"/>) và băng phẩm chất nằm trên.</summary>
        void MadePopup(ItemStack made, int slot)
        {
            void ClosePopup() => Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            var buttons = new List<(string, Action)>();
            if (_craft.StartCheck() == CraftError.None) buttons.Add((CraftSpec.Again, () => { ClosePopup(); CraftBegin(); }));
            buttons.Add((CraftSpec.CloseMade, ClosePopup));
            Host.ItemInfoWindow.Fx = (made, _fx.Shot, _fx.Start);
            Host.ItemInfo(made, -1, slot, buttons);
            ShowBanner(made);
        }

        static bool Cheers(ItemStack made) =>
            ItemSlotRules.HasQuality(Items.Get(made.ItemId)?.type ?? -1, made.Quality) && made.Quality >= CraftSpec.CheerFrom;

        /// <summary>Phẩm chất cao nhất có thêm vòng sóng và tiếng lên mốc, mức dưới như nâng cấp thành công, còn lại chỉ loé sáng.</summary>
        static SmithFxKind MadeFx(ItemStack made) =>
            !Cheers(made) ? SmithFxKind.Done : made.Quality >= ItemSpec.Quality.Max ? SmithFxKind.TierUp : SmithFxKind.Success;

        /// <summary>Hiệu ứng của lần chế vừa xong; tiếng đầu phát ngay, tiếng sau theo khung hình (<see cref="FxFrame"/>).</summary>
        void PlayFx(SmithFxKind kind)
        {
            HideBanner();
            _fx.Play(new SmithFxShot(kind), GameClock.UnscaledTime);
            FxSounds();
        }

        void FxSounds() => _fx.Tick(GameClock.UnscaledTime, sound => MapSounds.Play(SmithFxPlayer.SoundKey(sound)));

        /// <summary>Băng giữa màn trên bảng món vừa chế, màu theo phẩm chất (hạng của băng = số thứ tự phẩm chất: Quý lam, Sử Thi tím).</summary>
        void ShowBanner(ItemStack made)
        {
            HideBanner();
            if (Cheers(made) && CurrentRoot is RectTransform stage)
                _banner = SmithFxBanner.Show(stage, made, (int)made.Quality, CraftSpec.QualityCheer(made.Quality), _fx.Start);
        }

        void HideBanner()
        {
            if (_banner != null) UnityEngine.Object.Destroy(_banner.gameObject);
            _banner = null;
        }

        /// <summary>Mỗi khung: tiếng còn lại; băng nằm trên bảng món (bảng dựng lại khi server trả thưởng bộ) và tắt cùng bảng.</summary>
        internal void FxFrame()
        {
            FxSounds();
            if (_banner == null) return;
            if (Host.PopupOpen(ItemInfoWindow.PopupName)) _banner.transform.SetAsLastSibling();
            else HideBanner();
        }

        /// <summary>Cho ảnh mock: hiệu ứng vừa phát ở tuổi <paramref name="age"/> giây.</summary>
        internal void AgeFx(float age)
        {
            _fx.Play(_fx.Shot, GameClock.UnscaledTime - age);
            ItemStack made = _fx.Shot.Kind is SmithFxKind.Done or SmithFxKind.Success or SmithFxKind.TierUp ? Host.ItemInfoWindow.Fx.item : null;
            Host.ItemInfoWindow.Fx = (made, _fx.Shot, _fx.Start);
            DrawCraft();
            if (made != null) MadePopup(made, Hud.State.Items.Bag.IndexOf(made));
        }

        /// <summary>Đóng (nút, chạm ngoài, mở cửa sổ khác) hay HUD bị huỷ: gỡ nghe dịch vụ, đóng hộp chờ.</summary>
        protected internal override void OnHide() => DetachCraft();

        void DetachCraft()
        {
            ClosePicker();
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
            return slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
        }

        /// <summary>Số món mã <paramref name="id"/> trong túi (số "có" của chữ công thức).</summary>
        long CraftHave(uint id)
        {
            long n = 0;
            foreach (ItemStack it in Hud.State.Items.Bag)
                if (it != null && it.ItemId == id) n += Math.Max(1, it.Quantity);
            return n;
        }

        void DrawCraft()
        {
            if (_craftRoot == null || _craft == null) return;
            _craftRoot.ClearChildren(detach: true);
            CraftBench b = _craft;
            SmithGeo g = SmithLayout(modeRow: false);
            float w = g.W, h = g.H;
            Image frame = UiKit.Nine(_craftRoot, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, 0, 0, w, h);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, Spec.PlateTop, plateW, plateH);
            UiKit.Txt(plate.transform, "Title", b.Title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, plateW, plateH);
            UiKit.Click(UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, g.Close), Close);
            RectTransform stack = UiKit.Node(f, "Stack", g.Stack);
            int n = b.Cells(BagSlots, CraftBagItem);
            CraftGrid(stack, g, n);
            Rect textRect = g.Portrait ? SmithPortrait.FuseText(n, g.ContentW, g.Stack.height) : Spec.Fuse.Text;
            Image panel = Panel(stack, "Text", textRect);
            long times = b.StartLit ? b.Times(CraftHave, Hud.State.Money.Xu) : 0;
            Text t = UiKit.Txt(panel.transform, "Body", SmithRich(times > 0 ? b.Text + "\n" + CraftSpec.Times(times) : b.Text), TextStyle.Body(Spec.TextPanel.Size, Color.black, TextAnchor.UpperLeft).Wrapped(),
                Spec.TextPanel.Inset, Spec.TextPanel.Top - Spec.TextPanel.Size, g.Portrait ? SmithPortrait.TextWidth(g.ContentW) : Spec.TextPanel.Width,
                textRect.height - Spec.TextPanel.Top);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            CraftStart(f, g);
            HudState s = Hud.State;
            SmithMoney(f, g, 0, HudCommonSpec.Xu, Spec.Money.XuIcon, s.Money.Xu);
            SmithMoney(f, g, 1, HudCommonSpec.Gold, Spec.Money.GoldIcon, s.Money.Kim);
            if (_picker != null)
            {
                // Túi vừa đổi: bảng đang mở vẽ lại với số mới, giữ chỗ đang cuộn.
                Vector2 at = SmithWindow.PickerScroll(_picker);
                OpenPicker();
                if (_picker != null) SmithWindow.PickerScroll(_picker, at);
            }
        }

        void CraftStart(RectTransform f, SmithGeo g)
        {
            Image bg = UiKit.Nine(f, "Start", Spec.StartUp, Spec.StartSlice, g.Start);
            UiKit.Txt(bg.transform, "Label", CraftSpec.Start, TextStyle.Heading(Spec.StartFont, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.Start.width,
                Spec.Start.height).raycastTarget = false;
            Button button = UiKit.Click(bg, CraftBegin);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                pressedSprite = UiKit.Sliced(Spec.StartDown, Spec.StartSlice), disabledSprite = UiKit.Sliced(Spec.StartDisabled, Spec.StartSlice),
            };
            button.interactable = _craft.StartLit;
        }

        /// <summary>
        /// Lưới <c>sqj</c> n ô (căn giữa như <c>sqfs</c>), mỗi ô một chồng đã đặt; kiểu fieldset chữ "Chọn nguyên liệu", ô trống đầu tiên có dấu
        /// "+" mở bảng chọn nguyên liệu.
        /// </summary>
        void CraftGrid(RectTransform stack, SmithGeo g, int n)
        {
            List<CraftPlaced> grid = _craft.Grid;
            Rect r = g.Portrait ? SmithPortrait.FuseGrid(n, g.ContentW) : Spec.Fuse.Grid;
            Image panel = Panel(stack, "Grid", r);
            float left = g.Portrait ? SmithPortrait.CellLeft(n, g.ContentW) : HudCraftSpec.Cells.Left(n);
            int cols = g.Portrait ? SmithPortrait.Columns(g.ContentW) : HudCraftSpec.Cells.Columns;
            Image first = null;
            for (int i = 0; i < n; i++)
            {
                float x = left + HudCraftSpec.Cells.Step * (i % cols);
                float y = HudCraftSpec.Cells.Top + HudCraftSpec.Cells.Step * (i / cols);
                CraftPlaced p = i < grid.Count ? grid[i] : null;
                ItemStack it = p != null ? CraftBagItem(p.Slot) : null;
                bool plus = i == grid.Count;
                Image cell = SmithSlot(panel.transform, "Cell " + i, it != null ? InUse(it, _craft.Used(p, CraftBagItem, BagSlots)) : null, x, y, HudCraftSpec.Cells.Size,
                    it != null ? () => CraftPlacedInfo(p) : plus ? OpenPicker : (Action)null);
                if (plus) PickerPlus(cell.transform, HudCraftSpec.Cells.Size);
                if (i == 0) first = cell;
            }
            if (first != null && _fx.Shot.Kind == SmithFxKind.Fail)
                SmithFxView.Attach(panel.rectTransform, first.rectTransform, HudCraftSpec.Cells.Size, _fx.Shot, _fx.Start, inGrid: true);
            Fieldset(panel, r.size, SmithSpec.Picker.MaterialLabel);
        }

        /// <summary>Món vẽ ở ô lưới: số ở góc là số dùng cho một lần chế, không phải cả chồng.</summary>
        static ItemStack InUse(ItemStack it, int used)
        {
            ItemStack shown = it.Clone();
            shown.Quantity = used;
            return shown;
        }

        /// <summary>Bảng chọn nguyên liệu: chồng trong túi cửa sổ nhận (<see cref="CraftBench.Accepts"/>), chưa đặt; chạm thì đặt cả chồng.</summary>
        internal void OpenPicker()
        {
            ClosePicker();
            if (_craft == null) return;
            Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            // giữ món lúc dựng bảng (như bảng chọn của Pháp sư): túi đổi trước khi chạm thì CraftPut báo "món đã đổi"
            var choices = new List<(int slot, ItemStack item)>();
            var cells = new List<(string, ItemStack, bool)>();
            for (int i = 0; i < BagSlots; i++)
            {
                ItemStack raw = CraftBagItem(i);
                ItemStack shown = raw != null && _craft.Accepts(raw) ? _craft.Shown(i, raw) : null;
                if (shown == null) continue;
                choices.Add((i, raw));
                cells.Add(("Pick bag " + i, shown, false));
            }
            _picker = PickerBoard(CurrentRoot, SmithSpec.Picker.Title(SmithPick.Any), SmithSpec.Picker.Empty(SmithPick.Any), cells, at =>
            {
                ClosePicker();
                CraftPut(choices[at].slot, choices[at].item);
            }, ClosePicker);
        }

        internal bool PickerOpen => _picker != null;

        internal void ClosePicker()
        {
            if (_picker == null) return;
            DropPicker(_picker);
            _picker = null;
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
            _fx.Clear();
            CraftRefusal refusal = _craft.Put(slot, raw, CraftBagItem, CraftHave, Hud.State.Money.Xu);
            if (refusal.Error != CraftError.None) HudToast(CraftErrorText.Of(refusal, _craft.Text));
            DrawCraft();
        }

        void CraftTakeOut(CraftPlaced p)
        {
            _fx.Clear();
            _craft.TakeOut(p, CraftBagItem, CraftHave, Hud.State.Money.Xu);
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
            // Nguyên liệu chỉ đủ khi tính cả món đã khảm đá / nâng sao: đá, sao mất theo món, hỏi trước (docs/remake/bao-thach-plan.md B7).
            if (_craft.EatsGems(Hud.State.Items.Bag))
            {
                UiKit.Ask(CurrentRoot, Games.Core.Smith.SmithSpec.Gem.LostAsk, CraftSend, null, Games.Core.Items.ItemActionSpec.ConfirmYes,
                    Games.Core.Items.ItemActionSpec.ConfirmNo);
                return;
            }
            CraftSend();
        }

        /// <summary>Hộp bận "Đang chế tạo …" rồi gửi Craft (đã qua các bước kiểm của <see cref="CraftBegin"/>).</summary>
        void CraftSend()
        {
            if (_craft == null || _craftBusy != null || _craftService == null || _craft.Recipe == null) return;
            _craftBusy = UiKit.Loading(CurrentRoot, _craft.BusyText);
            _craftBusy.CloseAfter = BenchBusySpec.Timeout;
            _craft.Begin(Hud.State.Items.Bag);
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
            if (r != null && r.Successes == 0) PlayFx(SmithFxKind.Fail);
            Hud.Refresh(); // Offline: tiền trên HUD (Online: gói nhân vật của server)
            Refresh();
        }

        void OnCraftRefused(string text)
        {
            CraftIdle();
            if (_craftService?.RefusalShown != true) HudToast(text);
        }
    }

    /// <summary>
    /// Mỗi khung đếm hạn chờ trả lời của Chế tạo đang mở (<see cref="ICraftService.Tick"/>); gỡ nghe ở <see cref="CraftWindow.OnHide"/>.
    /// Hộp bận chỉ đóng khi có CraftResult, khi dịch vụ báo <see cref="ICraftService.Refused"/> (server từ chối đúng lệnh chế, quá hạn
    /// an toàn, mất kết nối), khi đóng cửa sổ, hay sau <see cref="BenchBusySpec.Timeout"/> như game gốc.
    /// </summary>
    sealed class CraftWindowLife : MonoBehaviour
    {
        public ICraftService Service;
        public Action Frame;

        void Update()
        {
            Service?.Tick(Time.unscaledDeltaTime);
            Frame?.Invoke();
        }
    }
}
