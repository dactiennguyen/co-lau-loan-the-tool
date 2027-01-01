using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Games.Core.Art;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudSmithSpec;
using SmithPortrait = Games.UI.Specs.HudSmithSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ Pháp sư: Nâng cấp [Thường] / [Cẩn thận], Chuyển hoá, Tách đá (<c>com.g.e.sqjf</c>) và Luyện đá (<c>com.g.e.sqad</c>)
    /// của game gốc 1.1.2 (captures/evidence-smith-0212/README.md). Trạng thái ở <see cref="SmithBench"/>; mỗi lần đặt / bỏ
    /// món thì hỏi giá Pháp sư (<see cref="ISmithService"/>: server hay nguồn giả Offline).
    /// </summary>
    sealed partial class SmithWindow : HudWindowBase
    {
        const string SmithName = "Smith";

        SmithBench _smith;
        ISmithService _smithService;
        /// <summary>Có công tắc Thường / Cẩn thận (menu NPC có cả hai dòng, <see cref="SmithMenu.HasBothUpgrades"/>).</summary>
        bool _bothUpgrades;
        RectTransform _smithRoot;
        UiLoading _smithBusy;
        float _mainFlashAt = -1, _targetFlashAt = -1;
        (int from, int to) _mainFlash, _targetFlash;
        /// <summary>Đợt "Ghép nhiều" đang chạy (Luyện đá); null khi không chạy.</summary>
        FuseBatch _batch;
        int _batchTotal;
        /// <summary>
        /// Đợt dừng vì chờ quá hạn khi còn một lần đang chờ: kết quả (hay lời từ chối) tới trong <see cref="BatchOrphanSeconds"/> là của
        /// lần đó, bỏ qua (như <see cref="RingQuickWindow.TakeOrphan"/>) để không hiện như người chơi tự Luyện đá.
        /// </summary>
        float _batchOrphanUntil = -1;
        const float BatchOrphanSeconds = 5f;

        /// <summary>
        /// Bàn và ô món của lần bấm Tự chọn đá còn chờ trả lời; null khi không chờ. Đổi Thường ↔ Cẩn thận là sang bàn mới (<see cref="SetCareful"/>): câu trả lời của bàn
        /// cũ (chọn cho tỉ lệ của chế độ kia) bỏ qua.
        /// </summary>
        (SmithBench bench, int slot)? _autoAsked;

        /// <summary>Hiệu ứng ở ô món (đập, thành công, lên mốc, thất bại, loé sáng của việc luôn thành công) và tiếng của nó.</summary>
        readonly SmithFxPlayer _fx = new SmithFxPlayer();

        /// <summary>Băng giữa màn của lần thành công gần nhất (tự huỷ khi hết).</summary>
        SmithFxBanner _banner;

        /// <summary>Món ghép ra của hiệu ứng đang chạy (băng giữa màn); null với Nâng cấp và việc luôn thành công.</summary>
        ItemStack _fxItem;

        /// <summary>Khảm: lỗ vừa nhận đá, chỗ loé sáng; −1 với việc khác.</summary>
        int _fxHole = -1;

        /// <summary>
        /// Kết quả của việc có búa đập (<see cref="SmithFxTimeline.Strikes"/>) tới khi búa chưa đập đủ hai nhát
        /// (<see cref="SmithFxSpec.StrikeSeconds"/>): giữ lại, hộp chờ vẫn mở, hết lúc đập thì mới áp (<see cref="FxAdvance"/>).
        /// </summary>
        SmithResult _heldResult;

        /// <summary>Test: giữ kết quả cả khi đồng hồ game đứng yên (bình thường chỉ giữ khi game chạy thật, không giữ ở mock và test).</summary>
        internal bool HoldResultWhenFrozen;

        public SmithWindow(HudWindows host) : base(host) { }

        /// <summary>Cửa sổ Pháp sư đang mở (mock, test).</summary>
        internal SmithBench Bench => Current == SmithName ? _smith : null;

        /// <summary>
        /// Mở cửa sổ của một nút menu Pháp sư: cửa sổ rỗng (như <c>sqjf.a(S,S,I)</c> rồi <c>show</c>). <paramref name="bothUpgrades"/>:
        /// cửa sổ Nâng cấp có công tắc đổi Thường / Cẩn thận.
        /// </summary>
        public void Open(SmithMode mode, ISmithService service, bool bothUpgrades = false)
        {
            RectTransform block = Begin(SmithName, false); // Begin đóng cửa sổ đang mở: OnHide của Pháp sư cũ đã gỡ nghe
            _smith = new SmithBench(mode, id => Items.Get(id));
            _washedAt = float.NegativeInfinity;
            _smithService = service;
            _bothUpgrades = bothUpgrades && _smith.IsUpgrade;
            _batch = null;
            _batchOrphanUntil = -1;
            _autoAsked = null;
            _fx.Clear();
            HideBanner();
            _heldResult = null;
            _mainFlashAt = _targetFlashAt = -1;
            if (service != null)
            {
                service.Quoted += OnSmithQuote;
                service.Finished += OnSmithResult;
                service.Previewed += OnSmithPreview;
                service.Refused += OnSmithRefused;
                service.AutoPicked += OnAutoPicked;
            }
            GemSpec.RulesChanged += OnGemRules;
            SmithWindowLife life = block.gameObject.AddComponent<SmithWindowLife>();
            life.Service = service;
            life.Frame = WindowFrame;
            Image dim = UiKit.Nine(block, "Dim", Spec.Dim, Spec.DimSlice, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            UiKit.Stretch(dim.rectTransform);
            UiKit.Click(dim, CloseSmith).transition = Selectable.Transition.None;
            _smithRoot = SmithWindowNode(block);
            TakeCharmLimits();
            DrawSmith();
            if (_smith.AsksWhenEmpty) SendAsk();
        }

        /// <summary>Admin đổi luật số bảo thạch khi cửa sổ Bảo thạch đang mở: bỏ báo giá cũ (phí, nguyên liệu có thể khác) và hỏi lại.</summary>
        void OnGemRules()
        {
            if (_smith == null || _smithService == null || !_smith.GemRulesChanged()) return;
            SmithAsk();
            if (Current == SmithName) DrawSmith();
        }

        /// <summary>Cửa sổ Ghép bùa lấy số bùa nhiều nhất server gửi gần nhất.</summary>
        void TakeCharmLimits() => _smith.CharmLimits = _smithService?.CharmLimits;

        /// <summary>Vẽ lại cửa sổ Pháp sư nếu đang mở.</summary>
        public void Refresh()
        {
            if (Current == SmithName) DrawSmith();
        }

        /// <summary>
        /// Dữ liệu túi / tiền vừa đổi (server, tới sau kết quả): món đang đặt ở cửa sổ Linh thú lấy lại số theo túi; món không còn ở ô túi
        /// thì bỏ ra và hỏi giá lại (<see cref="SmithBench.SyncPlaced"/>). Rồi vẽ lại.
        /// </summary>
        public void ServerUpdated()
        {
            if (Current != SmithName) return;
            if (_smith != null && _smith.SyncPlaced(SmithBagItem)) SmithAsk();
            _smith?.SyncMainStats(SmithBagItem);
            RefillAfterResult();
            _batch?.BagCaughtUp(Hud.State.Items.Bag, Hud.State.Items.BagOpen); // lần kế gửi ở BatchAdvance
            DrawSmith();
        }

        /// <summary>
        /// Đặt lại bùa (Ghép bùa) hay đá và bùa (Nâng cấp) của lần trước khi túi đã trừ phần vừa dùng, rồi hỏi giá. Gọi khi có kết quả (Offline
        /// trừ túi trước khi báo kết quả; Online gói túi tới trước kết quả) và khi gói túi tới sau kết quả; túi chưa trừ thì không làm gì.
        /// </summary>
        void RefillAfterResult()
        {
            if (_smith == null) return;
            if (_smith.Refill(Hud.State.Items.Bag, Hud.State.Items.BagOpen) && !SendAsk()) _smith.SkipAfterResult();
            if (_smith.TakeRefillNote() is string note) HudToast(note);
        }

        /// <summary>Đóng (nút, chạm ngoài, mở cửa sổ khác) hay HUD bị huỷ: gỡ nghe dịch vụ, đóng hộp chờ.</summary>
        protected internal override void OnHide() => DetachSmith();

        void DetachSmith()
        {
            if (_smithService != null)
            {
                _smithService.Quoted -= OnSmithQuote;
                _smithService.Finished -= OnSmithResult;
                _smithService.Previewed -= OnSmithPreview;
                _smithService.Refused -= OnSmithRefused;
                _smithService.AutoPicked -= OnAutoPicked;
            }
            GemSpec.RulesChanged -= OnGemRules;
            _smithService = null;
            _batch = null;
            // Pháp sư đóng: kết quả còn chờ của Ghép nhanh / Ghép nhiều tới lúc không ai nghe, cờ không được sống sang lần mở sau (nuốt nhầm
            // kết quả hay lời từ chối của việc khác, như việc bảo thạch mà hộp bận không tự đóng).
            _batchOrphanUntil = -1;
            _autoAsked = null;
            _fx.Clear();
            HideBanner();
            ClosePicker();
            _heldResult = null;
            Host.RingQuickWindow.ForgetOrphan();
            if (_smithBusy != null) _smithBusy.Close();
            _smithBusy = null;
        }

        /// <summary>Nút đóng / chạm ngoài khung (<c>sqjf.i()</c>): đồ về túi ở client, không gửi gói nào.</summary>
        void CloseSmith() => Close();

        /// <summary>Bố cục khung Pháp sư / Luyện đá / Chế tạo theo hướng (ngang: số cũ của <see cref="Spec"/>; dọc: <see cref="SmithPortrait"/>).</summary>
        internal struct SmithGeo
        {
            public bool Portrait;
            public float W, H, ContentW;
            public Rect Close, Stack, Start;
            public float MoneyX, MoneyY, MoneyW, MoneyStep;
        }

        /// <param name="modeRow">Dọc: có hàng hai nút Thường / Cẩn thận trên Stack; không thì Stack lên chỗ hàng đó (<see cref="SmithPortrait.StackNoRow"/>).</param>
        internal static SmithGeo SmithLayout(bool modeRow = true)
        {
            if (!StageMode.Portrait)
                return new SmithGeo
                {
                    W = Spec.Box.width, H = Spec.Box.height, ContentW = Spec.Stack.width, Close = Spec.Close,
                    Stack = Spec.Stack, Start = Spec.Start, MoneyX = Spec.Money.X, MoneyY = Spec.Money.Y, MoneyW = Spec.Money.W, MoneyStep = Spec.Money.Step,
                };
            (int sw, _) = StageSize.Current();
            float w = SmithPortrait.W(sw), cw = SmithPortrait.ContentW(sw), mw = SmithPortrait.MoneyW(cw);
            return new SmithGeo
            {
                Portrait = true, W = w, H = SmithPortrait.H, ContentW = cw, Close = new Rect(w - Spec.Close.width, Spec.Close.y, Spec.Close.width, Spec.Close.height),
                Stack = modeRow ? SmithPortrait.Stack(cw) : SmithPortrait.StackNoRow(cw), Start = SmithPortrait.Start(cw),
                MoneyX = SmithPortrait.MoneyX, MoneyY = SmithPortrait.MoneyY, MoneyW = mw, MoneyStep = mw + SmithPortrait.MoneyGap,
            };
        }

        /// <summary>Khung trên stage dọc thật (x, đỉnh): Dialog lấp stage, tỉ lệ 1, khung giữa phần trên hàng nút rỗng (<c>sqat.a</c> 0x28f6f60).</summary>
        internal static Rect SmithPortraitBox(int stageW, int stageH)
        {
            float w = SmithPortrait.W(stageW);
            Rect box = HudPortraitDialogSpec.Box(w, SmithPortrait.H, stageW, stageH);
            return new Rect(box.x, box.y, w, SmithPortrait.H);
        }

        internal static RectTransform SmithWindowNode(RectTransform block)
        {
            if (!StageMode.Portrait) return UiKit.Node(block, "Window", Spec.Box, Edge.C);
            (int sw, int sh) = StageSize.Current();
            return UiKit.PutPortrait(UiKit.Node("Window", block), Edge.TL, SmithPortraitBox(sw, sh));
        }

        void DrawSmith()
        {
            if (_smithRoot == null || _smith == null) return;
            _smithRoot.ClearChildren(detach: true);
            SmithBench b = _smith;
            SmithGeo g = SmithLayout(_bothUpgrades);
            float w = g.W, h = g.H;
            Image frame = UiKit.Nine(_smithRoot, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, 0, 0, w, h);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, Spec.PlateTop, plateW, plateH);
            UiKit.Txt(plate.transform, "Title", b.Title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, plateW, plateH);
            UiKit.Click(UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, g.Close), CloseSmith);
            // Không có tab Hành trang: món chọn ở bảng mở từ dấu "+" của từng ô trống (SmithWindow.Picker.cs).
            if (_bothUpgrades)
            {
                ModeButton(f, g, false);
                ModeButton(f, g, true);
            }
            RectTransform stack = UiKit.Node(f, "Stack", g.Stack);
            if (GemContent(stack, g)) { }
            else if (b.IsCharmMerge) SmithCharms(stack, g);
            else if (b.IsGrid) SmithFuse(stack, g);
            else SmithUpgrade(stack, g);
            SmithStart(f, g);
            HudState s = Hud.State;
            SmithMoney(f, g, 0, HudCommonSpec.Xu, Spec.Money.XuIcon, s.Money.Xu);
            SmithMoney(f, g, 1, HudCommonSpec.Gold, Spec.Money.GoldIcon, s.Money.Kim);
            b.ClearFlash();
            RedrawPicker();
        }

        /// <summary>Một nửa của công tắc Thường / Cẩn thận: kiểu đang dùng vàng, kiểu kia xám.</summary>
        void ModeButton(RectTransform f, SmithGeo g, bool careful)
        {
            bool on = careful == (_smith.Mode == SmithMode.Careful);
            Image bg = UiKit.Nine(f, careful ? "ModeCareful" : "ModeNormal", on ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice,
                Spec.Mode.At(careful, g.Stack.xMax));
            Text label = UiKit.Txt(bg.transform, "Label", SmithSpec.Window.Mode(careful), TextStyle.Heading(Spec.Mode.Font, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0,
                Spec.Mode.W, Spec.Mode.H);
            label.raycastTarget = false;
            if (careful)
            {
                float tw = Mathf.Min(Mathf.Ceil(label.preferredWidth), Spec.Mode.W - Spec.Mode.KimIcon - Spec.Mode.KimGap);
                float x = (Spec.Mode.W - tw - Spec.Mode.KimGap - Spec.Mode.KimIcon) / 2;
                UiKit.Put(label.rectTransform, Edge.TL, x, 0, tw, Spec.Mode.H);
                UiKit.Img(bg.transform, "Kim", HudCommonSpec.Gold, x + tw + Spec.Mode.KimGap, (Spec.Mode.H - Spec.Mode.KimIcon) / 2, Spec.Mode.KimIcon, Spec.Mode.KimIcon)
                    .raycastTarget = false;
            }
            UiKit.Click(bg, () => SetCareful(careful));
        }

        /// <summary>
        /// Đổi kiểu nâng cấp: giữ món, đá, bùa đang đặt và hỏi giá lại. Đang chờ kết quả hay chờ báo giá thì không đổi (chờ báo giá: báo
        /// "Đang chờ báo giá…"): hai kiểu cùng <see cref="SmithJob.Upgrade"/> nên báo giá của Thường về trễ sẽ bật nút Bắt đầu của Cẩn thận
        /// (tốn thêm Kim) với giá sai.
        /// </summary>
        internal void SetCareful(bool careful)
        {
            if (!_bothUpgrades || _smith == null || _smithBusy != null || _heldResult != null || careful == (_smith.Mode == SmithMode.Careful)) return;
            if (_smithService != null && _smithService.Pending > 0)
            {
                HudToast(SmithSpec.Window.ModeWait);
                return;
            }
            Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            _smith = _smith.OtherUpgrade();
            _autoAsked = null;
            _fx.Clear();
            HideBanner();
            SmithAsk();
            DrawSmith();
        }

        internal static void SmithMoney(RectTransform f, SmithGeo g, int i, string icon, Vector2 iconSize, long value)
        {
            float x = g.MoneyX + g.MoneyStep * i, y = g.MoneyY, mw = g.MoneyW;
            Image box = UiKit.Nine(f, "Money " + i, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, mw, Spec.Money.H);
            UiKit.Img(box.transform, "Icon", icon, Spec.Money.IconX, (Spec.Money.H - iconSize.y) / 2, iconSize.x, iconSize.y);
            float tx = Spec.Money.IconX + iconSize.x + Spec.Money.IconGap;
            UiKit.Txt(box.transform, "Value", Dots(value), TextStyle.Body(Spec.Money.ValueSize, Color.black, TextAnchor.MiddleLeft), tx, 0, mw - tx, Spec.Money.H);
        }

        void SmithStart(RectTransform f, SmithGeo g)
        {
            Image bg = UiKit.Nine(f, "Start", Spec.StartUp, Spec.StartSlice, g.Start);
            UiKit.Txt(bg.transform, "Label", _smith.StartLabel, TextStyle.Heading(Spec.StartFont, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.Start.width,
                Spec.Start.height).raycastTarget = false;
            Button button = UiKit.Click(bg, SmithBegin);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                pressedSprite = UiKit.Sliced(Spec.StartDown, Spec.StartSlice), disabledSprite = UiKit.Sliced(Spec.StartDisabled, Spec.StartSlice),
            };
            button.interactable = _smith.StartLit && _batch == null;
            // docs/app/hud-windows.md#phím-enter-ở-pháp-sư: Enter = Bắt đầu (sqjj.keyDown → sqjf.g()); Luyện đá (sqad) không có phím.
            if (!_smith.IsFuse)
            {
                UiEnterPress enter = bg.gameObject.AddComponent<UiEnterPress>();
                enter.Keys = GameInputSpec.SmithStart;
                enter.When = () => !Host.PopupOpen(ItemInfoWindow.PopupName);
            }
        }

        void SmithUpgrade(RectTransform stack, SmithGeo g)
        {
            SmithBench b = _smith;
            const float size = Spec.Upgrade.Slot;
            Vector2 left = b.HasRightSlot ? Spec.Upgrade.Left : Spec.Upgrade.LeftAlone;
            Rect arrowRect = Spec.Upgrade.Arrow;
            Vector2 rightPos = Spec.Upgrade.Right;
            Rect gridRect = Spec.Upgrade.Grid, textRect = Spec.Upgrade.Text;
            if (g.Portrait)
            {
                left = new Vector2(SmithPortrait.SlotLeft(g.ContentW, !b.HasRightSlot), 0);
                arrowRect = new Rect(left.x + SmithPortrait.ArrowDx, Spec.Upgrade.Arrow.y, Spec.Upgrade.Arrow.width, Spec.Upgrade.Arrow.height);
                rightPos = new Vector2(left.x + SmithPortrait.RightDx, 0);
                gridRect = SmithPortrait.UpgradeGrid(g.ContentW);
                textRect = SmithPortrait.UpgradeText(g.ContentW, g.Stack.height);
                if (_bothUpgrades)
                {
                    // Chữ "Chọn đồ" / "Chọn bùa" trên ô: màn dọc hai nút Thường / Cẩn thận nằm ngay trên Stack, hạ hàng ô cho chữ khỏi đè nút.
                    float drop = Spec.Picker.LabelGap + Spec.Picker.LabelH;
                    left.y += drop;
                    arrowRect.y += drop;
                    rightPos.y += drop;
                    gridRect.yMin += drop;
                }
            }
            // Ô trống có dấu "+" và chữ "Chọn đồ" (Chuyển hoá: "Đồ nguồn") ở trên, chạm mở bảng chọn trang bị (đồ đang mặc rồi đồ trong túi).
            bool transmute = b.Mode == SmithMode.Transmute;
            Action leftTap = b.Main != null ? () => SmithPlacedInfo(b.Main) : (Action)(() => OpenPicker(transmute ? SmithPick.Source : SmithPick.Gear));
            Image l = TopSlot(stack, "Left", b.Main?.Item, left.x, left.y, size, transmute ? SmithSpec.Picker.SourceLabel : SmithSpec.Picker.GearLabel, leftTap);
            if (b.UsesPickers) CharmSlot(stack, gridRect.width - size, left.y, size);
            if (b.Main != null) SmithFlash(l.rectTransform, true, size);
            if (b.Main != null && !transmute) SmithFxView.Attach(stack, l.rectTransform, size, _fx.Shot, _fx.Start);
            if (b.HasRightSlot)
            {
                Image arrow = UiKit.Img(stack, "Arrow", Spec.Upgrade.ArrowSheet, arrowRect);
                if (arrow.sprite != null) arrow.gameObject.AddComponent<SmithArrow>().Frames = UiKit.Strip(arrow.sprite);
                ItemStack right = b.RightItem;
                // Chuyển hoá: ô phải là đồ đích (+0), trống thì "+" mở bảng trang bị; cửa sổ khác: ô phải là món sau khi làm.
                Action tap = transmute ? (b.Target != null ? () => SmithPlacedInfo(b.Target) : (Action)(() => OpenPicker(SmithPick.Target)))
                    : right == null ? (Action)null : () => SmithInfo(right, null);
                Image r = transmute ? TopSlot(stack, "Right", right, rightPos.x, rightPos.y, size, SmithSpec.Picker.TargetLabel, tap)
                    : SmithSlot(stack, "Right", right, rightPos.x, rightPos.y, size, tap);
                if (right != null) SmithFlash(r.rectTransform, false, size);
                if (transmute) SmithFxView.Attach(stack, r.rectTransform, size, _fx.Shot, _fx.Start);
            }
            SmithGrid(stack, gridRect, b.GridSize, g);
            // Tự chọn đá (chủ game 29/12): chỉ khi server làm (server cũ không biết gói này sẽ cắt kết nối).
            bool auto = b.IsUpgrade && _smithService != null && _smithService.CanAutoStones;
            // Ngang: chữ trên nút. Dọc: ô chữ thấp (130), chừa dải dưới cho nút thì chỉ còn 3 dòng (mất dòng "Tụt về +N" hay tỉ lệ sau lời
            // kết quả), nên chữ cao hết ô, chừa bên phải cho nút.
            Image panel = !auto ? SmithText(stack, textRect, g)
                : g.Portrait ? SmithText(stack, textRect, g, right: Spec.Batch.ButtonW + Spec.Batch.Inset)
                : SmithText(stack, textRect, g, Spec.Batch.ButtonH + Spec.Batch.Inset);
            if (auto)
            {
                Button button = BatchButton(panel.rectTransform, BottomRight(textRect), SmithSpec.Auto.Button, AutoStonesPressed);
                button.gameObject.name = "AutoStones";
                button.interactable = b.Main != null && _smithBusy == null;
            }
        }

        /// <summary>Nút Tự chọn đá: server chọn đá trong túi cho tỉ lệ cao nhất của lần nâng món ở ô trái (trả lời ở <see cref="OnAutoPicked"/>).</summary>
        void AutoStonesPressed()
        {
            if (_smith == null || _smith.Main == null || _smithBusy != null || _smithService == null) return;
            _autoAsked = (_smith, _smith.Main.Slot); // ghi trước khi gửi: Offline trả lời ngay trong lúc gửi
            if (_smithService.AutoStones(_smith.Main.Slot, _smith.Mode == SmithMode.Careful)) return;
            _autoAsked = null;
            HudToast(RemoteWorldSource.Lost);
        }

        /// <summary>
        /// Các viên server chọn: đặt vào lưới (giữ bùa) rồi hỏi giá; túi không đủ cho tỉ lệ cao nhất thì báo. Bấm Bắt đầu trước khi câu trả
        /// này tới (hộp bận đang mở) thì bỏ qua: đổi lưới lúc đó làm mất kế hoạch đặt lại đá và lời kết quả. Câu trả lời của bàn khác (đã đổi
        /// Thường ↔ Cẩn thận) hay của món khác cũng bỏ qua.
        /// </summary>
        void OnAutoPicked(SmithAutoPick pick)
        {
            (SmithBench bench, int slot)? asked = _autoAsked;
            _autoAsked = null;
            if (_smith == null || asked == null || asked.Value.bench != _smith || asked.Value.slot != pick?.Item) return;
            if (_smithBusy != null || !_smith.ApplyAutoStones(pick, SmithBagItem)) return;
            SmithAsk();
            if (!pick.Best) HudToast(SmithSpec.Auto.Short(pick.Rate));
            Refresh();
        }

        void SmithFuse(RectTransform stack, SmithGeo g)
        {
            int n = Math.Max(_smith.GridSize, _smith.Grid.Count);
            // Ghép nhanh khi dọc: nút ở bên phải lưới 2 ô, để bảng chữ thấp (130) không mất 2 dòng lời của server.
            Rect gridRect = g.Portrait ? SmithPortrait.FuseGrid(n, g.ContentW) : Spec.Fuse.Grid;
            bool quick = _smith.Mode == SmithMode.RingMerge, quickInGrid = quick && g.Portrait;
            Image grid = SmithGrid(stack, gridRect, _smith.GridSize, g, quickInGrid ? Spec.Batch.ButtonW + Spec.Batch.GridInset : 0);
            Rect text = g.Portrait ? SmithPortrait.FuseText(n, g.ContentW, g.Stack.height) : Spec.Fuse.Text;
            Image panel = SmithText(stack, text, g, _smith.IsFuse || quick && !quickInGrid ? Spec.Batch.ButtonH + Spec.Batch.Inset : 0);
            if (_smith.IsFuse) BatchButton(panel.rectTransform, BottomRight(text), _batch != null ? SmithSpec.Batch.Stop : SmithSpec.Batch.Button, BatchPressed);
            else if (quickInGrid)
                BatchButton(grid.rectTransform, new Rect(gridRect.width - Spec.Batch.ButtonW - Spec.Batch.GridInset, (gridRect.height - Spec.Batch.ButtonH) / 2,
                    Spec.Batch.ButtonW, Spec.Batch.ButtonH), SmithSpec.RingQuick.Button, RingQuickPressed);
            else if (quick) BatchButton(panel.rectTransform, BottomRight(text), SmithSpec.RingQuick.Button, RingQuickPressed);
        }

        /// <summary>
        /// Ghép bùa (project đặt): danh sách bùa đã đặt, mỗi dòng một loại bùa cùng khoá (gộp các chồng của túi: ảnh, tên, khoá, tổng số bùa,
        /// nút "Bỏ" bỏ cả dòng), dưới cùng là tổng số bùa trên số nhiều nhất. Sau khi ghép, dòng của bùa vừa nhận ghi "Vừa nhận được", không có nút.
        /// </summary>
        void SmithCharms(RectTransform stack, SmithGeo g)
        {
            Rect r = g.Portrait ? SmithPortrait.CharmList(g.ContentW, g.Stack.height) : Spec.Fuse.Grid;
            Image panel = Panel(stack, "Charms", r);
            float w = r.width - 2 * Spec.Charms.Inset, footY = r.height - Spec.Charms.Inset - Spec.Charms.FootH;
            List<SmithPlaced> rows = _smith.Grid;
            // Cùng bùa, cùng khoá, cùng vai thì chung một dòng: đặt từ nhiều ô túi không thành nhiều dòng "x1".
            var groups = new List<List<SmithPlaced>>();
            foreach (SmithPlaced p in rows)
            {
                List<SmithPlaced> same = groups.Find(gr => gr[0].Item.ItemId == p.Item.ItemId && gr[0].Item.Locked == p.Item.Locked && gr[0].Role == p.Role);
                if (same != null) same.Add(p);
                else groups.Add(new List<SmithPlaced> { p });
            }
            // Dòng cuối: ô "+" mở bảng chọn bùa, tới khi đặt đủ số nhiều nhất.
            bool more = rows.Count == 0 || _smith.GridUnits < _smith.Capacity(rows[0].Item.ItemId);
            int lines = groups.Count + (more ? 1 : 0);
            RectTransform list = Scroll(panel.transform, "List", Spec.Charms.Inset, Spec.Charms.Inset, w, footY - Spec.Charms.Inset - Spec.Charms.Gap, out _);
            // Đập: mọi dòng. Hỏng: dòng đầu. Thành công: dòng bùa vừa ghép ra; bùa đã đặt lại cho lần sau thì không có dòng đó, chỉ còn băng giữa màn.
            int hit = _fx.Shot.Kind == SmithFxKind.Fail ? 0
                : groups.FindIndex(gr => gr[0].Role == SmithRole.Received && gr[0].Item.ItemId == _fxItem?.ItemId);
            for (int i = 0; i < groups.Count; i++)
            {
                Image icon = CharmRow(list, groups[i], i, w);
                if (i == hit || Striking) SmithFxView.Attach((RectTransform)icon.transform.parent, icon.rectTransform, Spec.Charms.Icon, _fx.Shot, _fx.Start, inGrid: true, strikes: groups.Count);
            }
            if (more)
            {
                Image add = CharmAddRow(list, groups.Count, w);
                if (groups.Count == 0 && hit == 0)
                    SmithFxView.Attach((RectTransform)add.transform.parent, add.rectTransform, Spec.Charms.Icon, _fx.Shot, _fx.Start, inGrid: true);
            }
            ContentHeight(list, Spec.Charms.RowStep * lines - Spec.Charms.Gap);
            if (!_smith.Empty)
                UiKit.Txt(panel.transform, "Count", SmithSpec.Window.CharmCount(_smith.GridUnits, _smith.Capacity(rows[0].Item.ItemId)),
                    TextStyle.Body(Spec.Charms.CountFont, Color.black, TextAnchor.MiddleCenter), Spec.Charms.Inset, footY, w, Spec.Charms.FootH);
            SmithText(stack, g.Portrait ? SmithPortrait.BottomText(g.ContentW, g.Stack.height) : Spec.Fuse.Text, g);
        }

        /// <summary>Dòng "+" cuối danh sách Ghép bùa: ô trống có dấu "+" và lời "Chạm để chọn bùa"; chạm cả dòng mở bảng chọn.</summary>
        /// <returns>Ô "+" của dòng (chỗ gắn hiệu ứng khi hết bùa).</returns>
        Image CharmAddRow(RectTransform list, int i, float w)
        {
            const float h = Spec.Charms.RowH;
            Image card = Card(list, "Charm Add", HudCommonSpec.RowCard, 0, Spec.Charms.RowStep * i, w, h);
            Image cell = SmithSlot(card.transform, "Icon", null, Spec.Charms.IconX, (h - Spec.Charms.Icon) / 2, Spec.Charms.Icon, null);
            cell.raycastTarget = false;
            PickerPlus(cell.transform, Spec.Charms.Icon);
            UiKit.Txt(card.transform, "Name", SmithSpec.Picker.CharmAdd, TextStyle.Body(Spec.Charms.NameFont, Ink, TextAnchor.MiddleLeft), Spec.Charms.NameX, 0,
                w - Spec.Charms.NameX, h).raycastTarget = false;
            UiKit.Click(card, () => OpenPicker(SmithPick.Any));
            return cell;
        }

        /// <summary>Một dòng Ghép bùa: các chồng <paramref name="same"/> cùng bùa, cùng khoá; số là tổng, "Bỏ" bỏ hết các chồng đó.</summary>
        /// <returns>Ô ảnh bùa của dòng (chỗ gắn hiệu ứng).</returns>
        Image CharmRow(RectTransform list, List<SmithPlaced> same, int i, float w)
        {
            const float h = Spec.Charms.RowH;
            SmithPlaced p = same[0];
            int qty = 0;
            foreach (SmithPlaced s in same) qty += s.Item.Quantity;
            bool received = p.Role == SmithRole.Received;
            Transform row = Card(list, "Charm " + i, HudCommonSpec.RowCard, 0, Spec.Charms.RowStep * i, w, h).transform;
            ItemStack icon = p.Item.Clone();
            icon.Quantity = 0; // không vẽ số ở góc ảnh: số bùa ghi riêng ở bên phải
            Image cell = SmithSlot(row, "Icon", icon, Spec.Charms.IconX, (h - Spec.Charms.Icon) / 2, Spec.Charms.Icon, () => SmithPlacedInfo(p));
            float qtyX = w - Spec.Charms.DropX - Spec.Charms.QtyW, nameW = qtyX - Spec.Charms.NameX;
            string note = received ? SmithSpec.Window.CharmReceived : p.Item.Locked ? SmithSpec.Window.CharmLocked : null;
            float noteH = note != null ? Spec.Charms.NoteH : 0;
            UiKit.Txt(row, "Name", Items.Get(p.Item.ItemId)?.name ?? "", TextStyle.Body(Spec.Charms.NameFont, Color.black, TextAnchor.MiddleLeft).Wrapped(),
                Spec.Charms.NameX, Spec.Charms.TextTop, nameW, h - 2 * Spec.Charms.TextTop - noteH);
            if (note != null)
                UiKit.Txt(row, "Note", note, TextStyle.Body(Spec.Charms.NoteFont, received ? Spec.Charms.ReceivedColor : Spec.Charms.LockedColor, TextAnchor.MiddleLeft),
                    Spec.Charms.NameX, h - Spec.Charms.TextTop - noteH, nameW, noteH);
            UiKit.Txt(row, "Quantity", "x" + qty, TextStyle.Heading(Spec.Charms.QtyFont, Color.black, TextAnchor.MiddleCenter), qtyX, 0, Spec.Charms.QtyW, h);
            if (!received)
                Btn(row, SmithSpec.Window.CharmDrop, false, w - Spec.Charms.DropX, (h - Spec.Charms.DropH) / 2, Spec.Charms.DropW, Spec.Charms.DropH,
                    () => SmithTakeOutAll(same));
            return cell;
        }

        /// <summary>Chỗ nút ở góc dưới phải bảng chữ <paramref name="r"/>.</summary>
        static Rect BottomRight(Rect r) => new Rect(r.width - Spec.Batch.ButtonW - Spec.Batch.Inset, r.height - Spec.Batch.ButtonH - Spec.Batch.Inset,
            Spec.Batch.ButtonW, Spec.Batch.ButtonH);

        /// <summary>Nút "Ghép nhiều" / "Dừng" của Luyện đá, "Ghép nhanh" của Ghép Nhẫn Luyện Ngục ở ô <paramref name="b"/> của <paramref name="panel"/>.</summary>
        Button BatchButton(RectTransform panel, Rect b, string label, Action click)
        {
            Image bg = UiKit.Nine(panel, "Batch", Spec.StartUp, Spec.StartSlice, b);
            UiKit.Txt(bg.transform, "Label", label,
                TextStyle.Heading(Spec.Batch.Font, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, b.width, b.height).raycastTarget = false;
            Button button = UiKit.Click(bg, click);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                pressedSprite = UiKit.Sliced(Spec.StartDown, Spec.StartSlice), disabledSprite = UiKit.Sliced(Spec.StartDisabled, Spec.StartSlice),
            };
            return button;
        }

        /// <summary>
        /// Lưới món đã đặt, kiểu fieldset có chữ trên viền ("Chọn đá", "Chọn vật phẩm"); ô trống đầu tiên có dấu "+" mở bảng chọn của lưới
        /// (<see cref="SmithBench.GridPick"/>). Nâng cấp (<see cref="SmithBench.UsesPickers"/>): chỉ đá, bùa ở ô riêng.
        /// </summary>
        Image SmithGrid(RectTransform stack, Rect r, int cells, SmithGeo g, float usedRight = 0)
        {
            Image panel = Panel(stack, "Grid", r);
            bool pickers = _smith.UsesPickers;
            List<SmithPlaced> grid = pickers ? _smith.Grid.FindAll(p => p.Role != SmithRole.Charm) : _smith.Grid;
            IReadOnlyList<ItemRow> coming = _smith.Coming;
            bool split = _smith.Mode == SmithMode.Split;
            if (split && coming.Count > 0) grid = coming.Select(row => new SmithPlaced { Slot = -1, Item = ComingStack(row), Role = SmithRole.Received }).ToList();
            int n = Math.Max(cells, grid.Count);
            string note = split ? SmithSpec.Window.SplitNote : _smith.Mode == SmithMode.Transmute ? SmithSpec.Window.TransmuteNote : null;
            const float size = Spec.Cells.Size, step = Spec.Cells.Step;
            int cols = Spec.Cells.EvenColumns(n, g.Portrait ? SmithPortrait.Columns(g.ContentW) : Spec.Cells.Columns);
            float left0 = g.Portrait ? SmithPortrait.CellLeft(cols, g.ContentW) : Spec.Cells.Left, top = Spec.Cells.Top;
            // Ít ô: nằm giữa khung; biết món sẽ ra thì thêm mũi tên và món đó.
            ItemStack made = !split && n <= Spec.Cells.Few && coming.Count == 1 ? ComingStack(coming[0]) : null;
            const float arrow = Spec.Upgrade.ArrowFrameSize, madeDx = Spec.Cells.ArrowGap + arrow + Spec.Cells.ArrowGap;
            if (n > 0 && n <= Spec.Cells.Few && !split)
            {
                left0 = (r.width - usedRight - (step * n - (step - size)) - (made != null ? madeDx + size : 0)) / 2;
                float tall = size + (note != null ? Spec.Cells.NoteGap + Spec.Cells.NoteH : 0);
                top = Mathf.Max(top, (r.height - tall) / 2);
            }
            var slots = new List<Image>(n);
            for (int i = 0; i < n; i++)
            {
                float x = left0 + step * (i % cols), y = top + step * (i / cols);
                SmithPlaced p = i < grid.Count ? grid[i] : null;
                bool plus = i == grid.Count && !split;
                Action tap = p != null ? p.Slot < 0 ? () => SmithInfo(p.Item, null) : () => SmithPlacedInfo(p) : plus ? () => OpenPicker(_smith.GridPick) : (Action)null;
                Image cell = SmithSlot(panel.transform, "Cell " + i, p?.Item, x, y, size, tap);
                if (plus) PickerPlus(cell.transform, size);
                slots.Add(cell);
            }
            if (made != null)
            {
                float x = left0 + step * n - (step - size) + Spec.Cells.ArrowGap;
                Arrow(panel.rectTransform, new Rect(x, top + (size - arrow) / 2, arrow, arrow));
                SmithSlot(panel.transform, "Made", made, x + arrow + Spec.Cells.ArrowGap, top, size, () => SmithInfo(made, null));
            }
            GridFx(panel.rectTransform, slots, grid.Count, size);
            if (n > 0) Fieldset(panel, r.size, SmithSpec.Picker.Grid(_smith.Mode));
            if (note != null)
            {
                // Tách đá chưa có gì để hiện: lời nằm giữa khung thay cho khung trống.
                float y = n > 0 ? top + step * ((n + cols - 1) / cols) - (step - size) + Spec.Cells.NoteGap : 0;
                UiKit.Txt(panel.transform, "Note", note, TextStyle.Body(n > 0 ? Spec.Cells.NoteSize : Spec.TextPanel.Size, n > 0 ? Muted : Ink, TextAnchor.MiddleCenter).Wrapped(),
                    Spec.TextPanel.Inset, y, r.width - 2 * Spec.TextPanel.Inset, n > 0 ? Spec.Cells.NoteH : r.height).raycastTarget = false;
            }
            return panel;
        }

        /// <summary>Búa đang đập (chờ kết quả): mọi ô món đã đặt cùng nảy.</summary>
        bool Striking => _fx.Shot.Kind == SmithFxKind.Strike;

        /// <summary>
        /// Hiệu ứng của cửa sổ chỉ có lưới: lúc đập thì <paramref name="filled"/> ô đầu có món cùng nảy, có kết quả thì ở ô món sau việc
        /// (<see cref="SmithBench.ResultCell"/>). Cửa sổ có ô trang bị riêng gắn hiệu ứng ở ô đó.
        /// </summary>
        void GridFx(RectTransform panel, List<Image> cells, int filled, float size)
        {
            if (!_smith.IsGrid || cells.Count == 0 || !_fx.Running(GameClock.UnscaledTime)) return;
            if (!Striking)
            {
                SmithFxView.Attach(panel, cells[Math.Min(_smith.ResultCell, cells.Count - 1)].rectTransform, size, _fx.Shot, _fx.Start, inGrid: true);
                return;
            }
            for (int i = 0; i < Math.Min(filled, cells.Count); i++)
                SmithFxView.Attach(panel, cells[i].rectTransform, size, _fx.Shot, _fx.Start, strikes: filled);
        }

        /// <summary>Bảng chữ bên phải; <paramref name="bottom"/> chừa chỗ dưới cùng cho nút (Luyện đá: "Ghép nhiều"), <paramref name="right"/> chừa bên phải.</summary>
        Image SmithText(RectTransform stack, Rect r, SmithGeo g, float bottom = 0, float right = 0)
        {
            Image panel = Panel(stack, "Text", r);
            Text t = UiKit.Txt(panel.transform, "Body", SmithRich(_smith.Text), TextStyle.Body(Spec.TextPanel.Size, Color.black, TextAnchor.UpperLeft).Wrapped(),
                Spec.TextPanel.Inset, Spec.TextPanel.Top - Spec.TextPanel.Size, (g.Portrait ? SmithPortrait.TextWidth(g.ContentW) : Spec.TextPanel.Width) - right,
                r.height - Spec.TextPanel.Top - bottom);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return panel;
        }

        /// <summary>Chữ của bảng phải: "|n|" đổi màu theo <see cref="SmithSpec.TextColors"/> (<c>com.a.sqd</c>, tách ở 0x6c5054); số ở
        /// màu mặc định tô theo <see cref="SmithNumbers"/>.</summary>
        internal static string SmithRich(string text)
        {
            text = NoTags(SmithNumbers.Mark(text));
            var sb = new StringBuilder();
            bool open = false;
            int pending = -1; // màu chỉ mở khi có chữ theo sau: "|0|" cuối chuỗi không để lại thẻ rỗng
            int i = 0;
            while (i < text.Length)
            {
                int end = text[i] == '|' ? text.IndexOf('|', i + 1) : -1;
                if (end > i + 1 && int.TryParse(text.Substring(i + 1, end - i - 1), out int c) && c >= 0 && c < SmithSpec.TextColors.Count)
                {
                    if (open) sb.Append("</color>");
                    open = false;
                    pending = c;
                    i = end + 1;
                    continue;
                }
                if (pending >= 0)
                {
                    sb.Append("<color=#").Append(SmithSpec.TextColors[pending].ToString("X6")).Append('>');
                    open = true;
                    pending = -1;
                }
                sb.Append(text[i]);
                i++;
            }
            if (open) sb.Append("</color>");
            return sb.ToString();
        }

        internal static Image SmithSlot(Transform parent, string name, ItemStack it, float x, float y, float size, Action click)
        {
            Image cell = UiKit.Img(parent, name, HudListSpec.SlotEmpty, x, y, size, size);
            if (it != null) ItemSlot(cell.transform, "Item", it, 0, 0, size, null);
            if (click != null) UiKit.Click(cell, click);
            return cell;
        }

        /// <summary>Server nhận cánh, cải trang đang mặc (<see cref="SmithMessages.FeatureWorn"/>); server cũ, Offline thì không.</summary>
        bool ServerTakesWorn => _smithService != null && _smithService.TakesWorn;

        /// <summary>Server nhận thêm vũ khí, áo, nón, giày, nhẫn, dây chuyền đang mặc (<see cref="SmithMessages.FeatureWornGear"/>).</summary>
        bool ServerTakesWornGear => ServerTakesWorn && _smithService.TakesWornGear;

        /// <summary>Dấu đang mặc: icon áo giáp ở góc dưới trái ô (game gốc không có).</summary>
        static void WornMark(Transform cell) => UiKit.Img(cell, "Worn", Spec.Bag.WornMark, Spec.Bag.WornMarkRect);

        /// <summary>Món ở ô <paramref name="slot"/>: ô túi, hay món đang mặc (mã <see cref="SmithWorn"/>) khi server nhận.</summary>
        ItemStack SmithBagItem(int slot)
        {
            HudState s = Hud.State;
            if (SmithWorn.IsWorn(slot)) return ServerTakesWorn ? SmithWorn.At(slot, s.Items.Bag, s.Items.Equipped, ServerTakesWornGear) : null;
            return slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
        }

        /// <summary>Chạm món trong cửa sổ: "Bỏ ra", thêm "Bắt đầu" khi có món ở ô trái (<c>com.g.l.sqq</c>).</summary>
        void SmithPlacedInfo(SmithPlaced p)
        {
            if (p == null) return;
            var buttons = new List<(string, Action)>();
            // Đổi món ở ô trang bị, ô đích, ô bảo thạch, ô bùa: mở lại bảng chọn của ô đó.
            bool transmute = _smith.Mode == SmithMode.Transmute;
            SmithPick? swap = ReferenceEquals(p, _smith.Main) && !_smith.IsGrid ? (transmute ? SmithPick.Source : SmithPick.Gear)
                : ReferenceEquals(p, _smith.Target) ? (_smith.IsInlay ? SmithPick.Other : transmute ? SmithPick.Target : SmithPick.Gear)
                : _smith.UsesPickers && p.Role == SmithRole.Charm ? SmithPick.Charm : (SmithPick?)null;
            if (swap is SmithPick pick) buttons.Add((SmithSpec.Picker.Swap, () => OpenPicker(pick)));
            buttons.Add((SmithSpec.TakeOut, () => { Host.ClosePopupNamed(ItemInfoWindow.PopupName); SmithTakeOut(p); }));
            if (_smith.Main != null)
            {
                GemSeenPrice shown = _smith.SeenPrice;
                buttons.Add((_smith.StartLabel, () =>
                {
                    Host.ClosePopupNamed(ItemInfoWindow.PopupName);
                    // Việc bảo thạch: báo giá mới tới lúc bảng này che bảng giá thì không gửi giá người chơi chưa thấy; bảng đóng, họ xem giá rồi bấm lại.
                    if (_smith != null && _smith.IsGemJob && !_smith.SeenPrice.Equals(shown))
                    {
                        HudToast(SmithSpec.Gem.PriceChanged);
                        return;
                    }
                    SmithBegin();
                }));
            }
            SmithInfo(p.Item, buttons);
        }

        void SmithInfo(ItemStack it, List<(string label, Action act)> buttons) => Host.ItemInfo(it, -1, -1, buttons ?? new List<(string, Action)>());

        void SmithPut(int slot, ItemStack raw, int qty)
        {
            if (_smith == null) return;
            if (_batch != null) { HudToast(SmithSpec.Batch.Busy); return; }
            if (!ReferenceEquals(SmithBagItem(slot), raw)) { HudToast(SmithErrorText.Of(SmithError.ItemChanged)); return; }
            SmithError error = _smith.Put(slot, raw, qty);
            DropResultFx();
            // Chuyển hoá món +0 có lỗ, sao: hộp "Không thể chuyển" (chủ game chốt A5a), lỗi khác báo nhanh.
            if (error == SmithError.TransmuteGems) UiKit.Notice(CurrentRoot, SmithErrorText.Of(error));
            else if (error != SmithError.None) HudToast(SmithErrorText.Of(error, _smith.Capacity(raw.ItemId)));
            else SmithAsk();
            DrawSmith();
        }

        void SmithTakeOut(SmithPlaced p)
        {
            if (_batch != null) { HudToast(SmithSpec.Batch.Busy); return; }
            _smith.TakeOut(p);
            DropResultFx();
            SmithAsk();
            DrawSmith();
        }

        /// <summary>Bỏ ra cả một dòng Ghép bùa (các chồng cùng bùa, cùng khoá), hỏi giá một lần.</summary>
        void SmithTakeOutAll(List<SmithPlaced> same)
        {
            if (_batch != null) { HudToast(SmithSpec.Batch.Busy); return; }
            foreach (SmithPlaced p in same) _smith.TakeOut(p);
            DropResultFx();
            SmithAsk();
            DrawSmith();
        }

        /// <summary>
        /// Hỏi giá với đúng các món đang đặt (server không giữ cửa sổ); cửa sổ trống thì về lời nhắc, có cửa sổ hỏi thêm server
        /// lời lúc trống theo luật đang chạy (<see cref="SmithBench.AsksWhenEmpty"/>).
        /// </summary>
        void SmithAsk()
        {
            if (_smith.Empty)
            {
                _smith.ShowPrompt();
                if (_smith.AsksWhenEmpty) SendAsk(); // không được thì giữ lời đang có, không báo
                return;
            }
            // Gỡ bảo thạch chưa chọn viên (vừa gỡ xong): không có gì để hỏi, giữ lời kết quả (hỏi với lỗ trống thì server trả lời lỗi đè lên).
            if (_smith.IsUnsocket && !_smith.ChosenGem.Filled) return;
            if (SendAsk()) return;
            _smith.SkipAfterResult();
            HudToast(RemoteWorldSource.Lost);
        }

        /// <summary>
        /// Gửi một lần hỏi giá; cửa sổ bảo thạch lấy số lần hỏi mới để bỏ trả lời của lựa chọn cũ (<see cref="SmithBench.Asked"/>). Lấy số trước khi
        /// gửi: Offline trả lời ngay trong lúc gửi.
        /// </summary>
        bool SendAsk()
        {
            if (_smithService == null) return false;
            _smith.Asked();
            if (_smithService.Send(_smith.Request(false))) return true;
            _smith.AskLost();
            return false;
        }

        /// <summary>Nút Bắt đầu / Kết hợp (<c>sqjf.e(11)</c>): kiểm như game gốc, hộp bận "Đang …", gửi bắt đầu.</summary>
        void SmithBegin()
        {
            if (_smith == null) return;
            if (_batch != null) { HudToast(SmithSpec.Batch.Busy); return; }
            if (_smith.NeedsChoice)
            {
                KeepAsk();
                return;
            }
            SmithError check = _smith.StartCheck();
            if (check == SmithError.NothingPlaced) return;
            if (check != SmithError.None) { HudToast(SmithErrorText.Of(check)); return; }
            if (_smithBusy != null) return;
            if (_smith.Job == SmithJob.GearWash && GameClock.UnscaledTime - _washedAt < SmithSpec.GearWashRestSeconds) return;
            if (_smithService == null) { HudToast(RemoteWorldSource.NotConnected); return; }
            // Ghép Nhẫn dùng nhẫn đã khảm đá / nâng sao làm nguyên liệu: đá, sao mất theo nhẫn, hỏi trước (docs/remake/bao-thach-plan.md B7).
            if (_smith.EatsGems)
            {
                UiKit.Ask(CurrentRoot, SmithSpec.Gem.LostAsk, SmithSend, null, ItemActionSpec.ConfirmYes, ItemActionSpec.ConfirmNo);
                return;
            }
            // Gỡ bảo thạch tốn Kim: hỏi lại như nút Tháo trước đây.
            if (_smith.IsUnsocket)
            {
                AskUnsocket();
                return;
            }
            SmithSend();
        }

        /// <summary>Hộp bận "Đang …" rồi gửi Bắt đầu với các món đang đặt (đã qua các bước kiểm của <see cref="SmithBegin"/>).</summary>
        void SmithSend()
        {
            // Hộp hỏi đang mở thì túi, báo giá có thể đã đổi: kiểm lại.
            if (_smith == null || _smithBusy != null || _batch != null || _smithService == null) return;
            // Báo giá mới tới khi hộp đang mở (admin đổi giá, túi đổi) làm nút tắt: báo như bấm Bắt đầu, đừng đóng hộp im lặng.
            SmithError check = _smith.StartCheck();
            if (check != SmithError.None)
            {
                if (check != SmithError.NothingPlaced) HudToast(SmithErrorText.Of(check));
                return;
            }
            _smithBusy = UiKit.Loading(CurrentRoot, _smith.BusyText);
            // Việc bảo thạch: chờ tới khi có trả lời hay mất kết nối (RemoteSmith không cho SmithGem quá hạn), không tự đóng rồi nhận kết quả trễ.
            _smithBusy.CloseAfter = _smith.IsGemJob ? 0 : BenchBusySpec.Timeout;
            _smith.NoteStart(Hud.State.Items.Bag, Hud.State.Items.BagOpen);
            // Bắt đầu đập trước khi gửi: Offline trả kết quả ngay trong lúc gửi.
            if (SmithFxTimeline.Strikes(_smith.Job))
            {
                HideBanner();
                _fx.Play(new SmithFxShot(SmithFxKind.Strike), GameClock.UnscaledTime);
            }
            if (!_smithService.Send(_smith.Request(true)))
            {
                _fx.Clear();
                SmithIdle();
                HudToast(RemoteWorldSource.Lost);
            }
            else if (Striking) Refresh();
        }

        /// <summary>Mỗi khung hình khi cửa sổ mở: hạn chờ của Ghép nhiều, tiếng hiệu ứng, kết quả nâng cấp đang giữ.</summary>
        void WindowFrame(float dt)
        {
            BatchAdvance(dt);
            FxAdvance();
        }

        internal void FxAdvance()
        {
            float now = GameClock.UnscaledTime;
            _fx.Tick(now, sound => MapSounds.Play(SmithFxPlayer.SoundKey(sound)));
            if (_heldResult != null && !_fx.Running(now)) ReleaseHeldResult();
        }

        /// <summary>Cho ảnh mock: hiệu ứng ở tuổi <paramref name="age"/> giây (đồng hồ mock đứng yên).</summary>
        internal void ShowFx(SmithFxShot shot, float age)
        {
            PlayFx(shot, GameClock.UnscaledTime - age);
            Refresh();
        }

        /// <summary>Cho ảnh mock: hiệu ứng vừa phát (của việc vừa làm) ở tuổi <paramref name="age"/> giây.</summary>
        internal void AgeFx(float age)
        {
            PlayFx(_fx.Shot, GameClock.UnscaledTime - age, _fxItem);
            Refresh();
        }

        /// <summary>
        /// Hiệu ứng ở ô (vẽ ở lần dựng cửa sổ kế tiếp) và, khi thành công, băng giữa màn: "+N" của Nâng cấp, hay món ghép ra <paramref name="made"/>.
        /// </summary>
        void PlayFx(SmithFxShot shot, float start, ItemStack made = null)
        {
            _fx.Play(shot, start);
            _fxItem = made;
            HideBanner();
            if (shot.Kind != SmithFxKind.Success && shot.Kind != SmithFxKind.TierUp) return;
            if (_smithRoot == null || !(_smithRoot.parent is RectTransform stage)) return;
            if (made != null) _banner = SmithFxBanner.Show(stage, made, start);
            else if (_smith.IsUpgrade) _banner = SmithFxBanner.Show(stage, Math.Max(0, shot.To), start);
        }

        /// <summary>Đặt hay bỏ món khi hiệu ứng kết quả còn chạy: thôi, để món mới không mang hiệu ứng của món cũ. Nâng cấp có ô riêng của món nên để chạy hết.</summary>
        void DropResultFx()
        {
            if (!_smith.IsUpgrade && !Striking) _fx.Clear();
        }

        void HideBanner()
        {
            if (_banner != null) UnityEngine.Object.Destroy(_banner.gameObject);
            _banner = null;
        }

        void ReleaseHeldResult()
        {
            SmithResult r = _heldResult;
            _heldResult = null;
            _fx.Clear(); // thôi đập trước: lần áp này không bị giữ lại nữa (cả khi nhả sớm vì có lời từ chối)
            if (r != null) OnSmithResult(r);
        }

        /// <summary>Kết quả tới khi búa còn đang đập (chỉ khi game chạy thật: mock và test không có khung hình nào để nhả).</summary>
        bool HoldsResult(SmithResult r) =>
            r.Job == _smith.Job && _smithBusy != null && _batch == null && Striking && _fx.Running(GameClock.UnscaledTime)
            && (HoldResultWhenFrozen || Application.isPlaying && !GameClock.Frozen);

        /// <summary>Lúc nhận kết quả Tẩy cánh / cải trang gần nhất (<see cref="SmithSpec.GearWashRestSeconds"/>).</summary>
        float _washedAt = float.NegativeInfinity;

        void SmithIdle()
        {
            if (_smithBusy != null) _smithBusy.Close();
            _smithBusy = null;
        }

        void OnSmithQuote(SmithQuote q)
        {
            // Ghép nhiều không hỏi giá: báo giá tới lúc đang chạy là của cửa sổ trống trước đó, không đè chữ tiến độ.
            if (_smith == null || Host.RingQuickOpen || _batch != null) return;
            TakeCharmLimits();
            _smith.Quote(q);
            Refresh();
            if (_smith.NeedsChoice && !_smith.ChoiceShown) KeepAsk();
        }

        GameObject _keepBox;

        /// <summary>
        /// Hộp chọn dòng giữ lại (Tẩy Linh có Định Linh Phù): tiêu đề, mỗi dòng server gửi một nút, "Hủy". Chọn thì hỏi giá lại kèm dòng
        /// đã chọn; server trả báo giá sẵn sàng với thú xem trước.
        /// </summary>
        void KeepAsk()
        {
            if (_smith == null || _keepBox != null || !_smith.NeedsChoice) return;
            _smith.ChoiceShown = true;
            var choices = new List<string>(_smith.Choices);
            Image block = UiKit.Image("Keep", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            GameObject go = _keepBox = block.gameObject;
            float w = Spec.Keep.W, h = Spec.Keep.H(choices.Count);
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            int border = DialogSpec.Notice.FrameBorder;
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, border, border, border, border, x, y, w, h, Edge.C);
            frame.raycastTarget = true;
            Transform fr = frame.transform;
            UiKit.Txt(fr, "Label", SmithSpec.Keep.Title, TextStyle.Body(Spec.Keep.Font, Color.black, TextAnchor.MiddleCenter), 0, Spec.Keep.LabelTop, w,
                Spec.Keep.LabelH);
            void Close()
            {
                UnityEngine.Object.Destroy(go);
                _keepBox = null;
            }
            float rx = (w - Spec.Keep.RowW) / 2;
            for (int i = 0; i < choices.Count; i++)
            {
                int pick = i;
                Btn(fr, choices[i], true, rx, Spec.Keep.RowY(i), Spec.Keep.RowW, Spec.Keep.RowH, () =>
                {
                    Close();
                    if (_smith == null) return;
                    _smith.ChooseKeep(pick);
                    SmithAsk();
                    DrawSmith();
                });
            }
            Btn(fr, SmithSpec.Cancel, false, (w - Spec.Keep.ButtonW) / 2, Spec.Keep.RowY(choices.Count) + Spec.Keep.RowGap, Spec.Keep.ButtonW,
                Spec.Keep.ButtonH, Close);
        }

        void OnSmithPreview(SmithPreview p)
        {
            if (_smith == null) return;
            _smith.Previewed(p);
            Refresh();
        }

        void OnSmithResult(SmithResult r)
        {
            if (_smith == null || Host.RingQuickOpen) return;
            // Kết quả còn chờ của Ghép nhanh / Ghép nhiều đã thôi chạy: chỉ đúng việc của đợt đó (kết quả bảo thạch không bao giờ là của chúng).
            if (r.Job == SmithJob.RingMerge && Host.RingQuickWindow.TakeOrphan()) return;
            if (_batch == null && r.Job == SmithJob.Fuse && TakeBatchOrphan()) return;
            if (_batch != null && _batch.Pending != null)
            {
                _batch.Finished(r.Success);
                Hud.Refresh(); // Offline: tiền trên HUD
                _batch?.BagCaughtUp(Hud.State.Items.Bag, Hud.State.Items.BagOpen); // nguồn giả Offline sửa túi trước kết quả
                Refresh();
                return;
            }
            // Việc bảo thạch: kết quả tới sau khi hết hạn chờ (hộp bận đã đóng): người chơi có thể đã đổi món, nên dọn cửa sổ (túi đã theo server)
            // và báo lời kết quả thay vì áp vào món đang đặt. Chế Tạo (hỏi giá cả khi trống) hỏi lại ngay.
            if (_smithBusy == null && _smith.IsGemJob)
            {
                string said = SmithSpec.Gem.LateResult(System.Text.RegularExpressions.Regex.Replace(r.Text ?? "", @"\|\d+\|", ""));
                _smith.DropForLateResult(said);
                HudToast(said);
                if (_smith.AsksWhenEmpty && _smithService != null) SendAsk();
                Hud.Refresh();
                Refresh();
                return;
            }
            if (HoldsResult(r))
            {
                _heldResult = r;
                return;
            }
            SmithIdle();
            int plusBefore = _smith.Main?.Item.Plus ?? -1;
            _fxHole = r.Job == SmithJob.Inlay && r.Success && _smith.Main != null ? GemSpec.FirstFreeHole(_smith.Main.Item) : -1;
            ItemRow made = r.Success && SmithFxTimeline.Strikes(r.Job) ? _smith.MadeRow(r) : null;
            _smith.Result(r, SmithStack);
            if (r.Job == SmithJob.GearWash) _washedAt = GameClock.UnscaledTime;
            if (_smith.IsUpgrade && r.Job == SmithJob.Upgrade)
                PlayFx(SmithFxTimeline.Outcome(r.Success, plusBefore, _smith.Main?.Item.Plus ?? -1), GameClock.UnscaledTime);
            else if (r.Job == _smith.Job)
                PlayFx(SmithFxTimeline.Result(r.Job, r.Success), GameClock.UnscaledTime, made != null ? SmithStack(made) : null);
            if (_smith.MainFlash.from >= 0) (_mainFlash, _mainFlashAt) = (_smith.MainFlash, GameClock.UnscaledTime);
            if (_smith.TargetFlash.from >= 0) (_targetFlash, _targetFlashAt) = (_smith.TargetFlash, GameClock.UnscaledTime);
            if (_smith.WantsPreviewAfterResult && _smith.Main != null && _smithService != null)
            {
                _smith.QuietNextQuote();
                SendAsk();
            }
            // Khai Linh, Tẩy cánh / cải trang: món và vật phẩm ở lại, hỏi còn làm tiếp được không.
            if (_smith.AsksAfterResult && !SendAsk()) _smith.SkipAfterResult();
            RefillAfterResult();
            Hud.Refresh(); // Offline: tiền trên HUD (Online: gói nhân vật của server)
            Refresh();
        }

        void OnSmithRefused(string text)
        {
            if (Host.RingQuickOpen) return; // lời từ chối của Ghép nhanh: cửa sổ đó báo
            // Kết quả đang giữ cho búa đập xong là của lần trước lời này: áp trước (mất kết nối không làm mất kết quả server đã làm).
            if (_heldResult != null) ReleaseHeldResult();
            // Opcode của yêu cầu bị từ chối (−1: không biết, server cũ / Offline). Mất kết nối (0): mọi yêu cầu đã bỏ, không còn kết quả mồ côi
            // nào sẽ tới; lời này nhả hộp bận của cửa sổ (kể cả việc bảo thạch, hộp không tự đóng).
            int op = _smithService?.RefusedOpcode ?? -1;
            // Tự chọn đá bị từ chối (không có đá, xa Pháp sư...): không có hộp bận hay báo giá nào đang chờ, chỉ báo lời.
            if (op == Opcodes.C2S.SmithAutoStones)
            {
                _autoAsked = null;
                if (_smithService?.RefusalShown != true) HudToast(text);
                return;
            }
            if (op == 0)
            {
                Host.RingQuickWindow.ForgetOrphan();
                _batchOrphanUntil = -1;
            }
            if ((op < 0 || op == Opcodes.C2S.SmithRingMerge) && Host.RingQuickWindow.TakeOrphan())
            {
                // lần Ghép nhanh còn chờ lúc bấm Đóng bị từ chối: chỉ báo lời, cửa sổ này không có việc gì đang chờ
                if (_smithService?.RefusalShown != true) HudToast(text);
                return;
            }
            if (_batch == null && (op < 0 || op == Opcodes.C2S.SmithFuse) && TakeBatchOrphan())
            {
                if (_smithService?.RefusalShown != true) HudToast(text);
                return;
            }
            if (_batch != null)
            {
                _batch.Abort();
                BatchEnd();
            }
            bool started = _smithBusy != null; // hộp bận chỉ mở khi bấm làm (Bắt đầu, Tháo)
            if (Striking) _fx.Clear(); // lần làm bị từ chối: thôi đập
            SmithIdle();
            _smith?.SkipAfterResult(); // lần hỏi giá sau kết quả bị trả bằng lời từ chối
            // Việc bảo thạch bị từ chối lúc làm (giá vừa đổi, thiếu tiền...): hỏi giá lại để nút và bảng chữ theo luật hiện tại.
            if (started && _smith != null && _smithService != null && _smith.GemRulesChanged())
            {
                SmithAsk();
                if (Current == SmithName) DrawSmith();
            }
            // Cửa sổ bảo thạch nhận ra báo giá của lần hỏi mới nhất bằng số lần hỏi (SmithQuote.Seq): lần hỏi bị từ chối, hết hạn hay mất kết nối
            // không làm lệch gì, không phải đếm.
            // Lời của server đã hiện qua Notice (RefusalShown); lời của client (hết hạn chờ trả lời) và Offline thì báo ở đây.
            if (_smithService?.RefusalShown != true) HudToast(text);
        }

        /// <summary>Món sẽ ra của báo giá: bản ghi không có ô túi (ô 0), nên không ghép với món đang ở ô đó.</summary>
        ItemStack ComingStack(ItemRow row) => SmithResultItem.From(row, null, Items);

        /// <summary>Món sau việc (<see cref="SmithResultItem.From"/>) theo món đang ở ô túi của bản ghi.</summary>
        ItemStack SmithStack(ItemRow row) => SmithResultItem.From(row, SmithBagItem(row.Slot), Items);

        void SmithFlash(RectTransform slot, bool main, float size)
        {
            float at = main ? _mainFlashAt : _targetFlashAt;
            if (at < 0) return;
            (int from, int to) = main ? _mainFlash : _targetFlash;
            SmithFlashFx.Attach(slot, from, to, at, size);
        }

        /// <summary>Hộp "Chọn nhiều" (<c>com.g.e.sqhz</c>): "Đặt X vào lưới", − số +, "Đặt" / "Hủy". <paramref name="fill"/>: số đầu là số lớn nhất đặt được.</summary>
        void SmithAskQuantity(int slot, ItemStack raw, bool fill = false)
        {
            int max = Math.Max(1, _smith.MaxMore(slot, raw));
            ItemDef d = Items.Get(raw.ItemId);
            Image block = UiKit.Image("Quantity", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            GameObject go = block.gameObject;
            const float w = Spec.Quantity.W, h = Spec.Quantity.H;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            int border = DialogSpec.Notice.FrameBorder;
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, border, border, border, border, x, y, w, h, Edge.C);
            frame.raycastTarget = true;
            Transform fr = frame.transform;
            UiKit.Txt(fr, "Label", SmithSpec.PlacePrefix + (d?.name ?? "") + SmithSpec.PlaceSuffix, TextStyle.Body(Spec.Quantity.Font, Color.black, TextAnchor.MiddleCenter).Wrapped(), 0, Spec.Quantity.LabelTop, w, Spec.Quantity.LabelH);
            float fx = (w - Spec.Quantity.FieldW) / 2;
            InputField field = Field(fr, "Value", "", max.ToString().Length, fx, Spec.Quantity.FieldTop, Spec.Quantity.FieldW, Spec.Quantity.FieldH);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.text = _smith.IsCharmMerge || fill ? max.ToString() : "1"; // Ghép bùa: đặt đủ số thì tỉ lệ cao nhất; bảng chọn đá: lấp hết chỗ trống
            Button minus = Btn(fr, "-", true, fx - Spec.Quantity.Gap - Spec.Quantity.StepW, Spec.Quantity.FieldTop, Spec.Quantity.StepW, Spec.Quantity.FieldH, null);
            Button plus = Btn(fr, "+", true, fx + Spec.Quantity.FieldW + Spec.Quantity.Gap, Spec.Quantity.FieldTop, Spec.Quantity.StepW, Spec.Quantity.FieldH, null);
            void Sync()
            {
                int v = SmithBench.ParseQuantity(field.text, max);
                minus.interactable = v > 1;
                plus.interactable = v < max;
            }
            minus.onClick.AddListener(() => { field.text = Math.Max(1, SmithBench.ParseQuantity(field.text, max) - 1).ToString(); Sync(); });
            plus.onClick.AddListener(() => { field.text = Math.Min(max, SmithBench.ParseQuantity(field.text, max) + 1).ToString(); Sync(); });
            field.onValueChanged.AddListener(_ => Sync());
            Sync();
            float bx = (w - 2 * Spec.Quantity.ButtonW - Spec.Quantity.ButtonGap) / 2;
            Button place = Btn(fr, SmithSpec.Place, true, bx, Spec.Quantity.ButtonTop, Spec.Quantity.ButtonW, Spec.Quantity.ButtonH, () =>
            {
                int v = SmithBench.ParseQuantity(field.text, max);
                if (v < 1) { HudToast(SmithSpec.BadQuantity); return; }
                UnityEngine.Object.Destroy(go);
                SmithPut(slot, raw, v);
            });
            UiKit.EnterSubmits(field, place);
            Btn(fr, SmithSpec.Cancel, false, bx + Spec.Quantity.ButtonW + Spec.Quantity.ButtonGap, Spec.Quantity.ButtonTop, Spec.Quantity.ButtonW,
                Spec.Quantity.ButtonH, () => UnityEngine.Object.Destroy(go));
        }

        // ---- Ghép nhanh (Ghép Nhẫn Luyện Ngục, project đặt: game-server/docs/rules/smith.md#ghép-nhanh-nhẫn-luyện-ngục-client) ----

        /// <summary>
        /// Nút "Ghép nhanh" (<c>sqz.i()</c> 0x2b2ec58 của game gốc 1.2.1): lưới còn nhẫn thì nhắc bỏ ra, không thì mở cửa sổ Ghép nhanh trên
        /// cửa sổ này (<see cref="RingQuickWindow"/>).
        /// </summary>
        void RingQuickPressed()
        {
            if (_smith == null) return;
            if (!_smith.Empty)
            {
                HudToast(SmithSpec.RingQuick.GridNotEmpty);
                return;
            }
            if (_smithBusy != null) return;
            Host.RingQuick(_smithService);
        }

        // ---- Ghép nhiều (Luyện đá, project đặt: game-server/docs/rules/smith.md#ghép-nhiều-client) ----

        /// <summary>Loại đá của đợt Ghép nhiều (true: đá không khoá), chọn trong hộp chọn cấp; một đợt không trộn hai loại.</summary>
        bool _batchUnlocked = true;
        static string BatchCurrency => SmithSpec.Batch.Xu;
        int[] BatchCounts() => BatchCounts(_batchUnlocked);
        int[] BatchCounts(bool unlocked) => FuseBatch.Count(Hud.State.Items.Bag, Hud.State.Items.BagOpen, unlocked);
        bool BatchCanFuse(bool unlocked) => FuseBatch.Plan(BatchCounts(unlocked), FuseBatch.MaxLevel).Steps > 0;

        /// <summary>Nút "Ghép nhiều": mở hộp chọn cấp. Đang chạy thì là "Dừng" (bấm lần hai khi vẫn chờ server thì thôi chờ).</summary>
        void BatchPressed()
        {
            if (_smith == null) return;
            if (_batch != null)
            {
                if (_batch.Stopped) _batch.Abort();
                else _batch.Stop();
                if (_batch.Idle) BatchEnd();
                else DrawSmith();
                return;
            }
            if (_smithBusy != null) return;
            bool unlocked = BatchCanFuse(true);
            if (!unlocked && !BatchCanFuse(false))
            {
                HudToast(SmithSpec.Batch.None);
                return;
            }
            // Loại đang chọn không ghép được lần nào thì mở hộp ở loại ghép được.
            if (!BatchCanFuse(_batchUnlocked)) _batchUnlocked = unlocked;
            BatchAsk();
        }

        string StoneName(int level) => Items.Get(ItemSpec.StoneFirst + level - 1)?.name ?? level.ToString();

        /// <summary>"3 Đá cấp 4, 1 Đá cấp 3": các cấp có <paramref name="sign"/> (1 nhận, −1 dùng) trong <paramref name="net"/>, cấp cao trước.</summary>
        string StoneList(int[] net, int sign)
        {
            var parts = new List<string>();
            for (int k = FuseBatch.MaxLevel; k >= 1; k--)
                if (net[k] * sign > 0) parts.Add(SmithSpec.Batch.Amount(net[k] * sign, StoneName(k)));
            return string.Join(", ", parts);
        }

        /// <summary>Chữ tính trước của hộp chọn: số lần, phí, đá nhận / dùng.</summary>
        string BatchPreview(int[] counts, int target)
        {
            FusePlan plan = FuseBatch.Plan(counts, target);
            if (plan.Steps == 0) return SmithSpec.Batch.Nothing;
            var net = new int[FuseBatch.MaxLevel + 1];
            for (int k = 1; k <= FuseBatch.MaxLevel; k++) net[k] = plan.After[k] - counts[k];
            return SmithSpec.Batch.Summary(plan.Steps, Dots(plan.Fee), BatchCurrency) + "\n" + SmithSpec.Batch.Gets(StoneList(net, 1)) + "\n"
                + SmithSpec.Batch.Used(StoneList(net, -1));
        }

        /// <summary>Hộp chọn: hai nút loại đá (không khoá / khoá), "Ghép lên tới", − Đá cấp N +, chữ tính trước, "Ghép" / "Hủy".</summary>
        void BatchAsk()
        {
            int[] counts = BatchCounts();
            int target = FuseBatch.DefaultTarget(counts);
            Image block = UiKit.Image("Batch", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            GameObject go = block.gameObject;
            const float w = Spec.Batch.W, h = Spec.Batch.H;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            int border = DialogSpec.Notice.FrameBorder;
            Image frame = UiKit.Nine(block.transform, "Box", DialogSpec.Notice.Frame, border, border, border, border, x, y, w, h, Edge.C);
            frame.raycastTarget = true;
            Transform fr = frame.transform;
            float kx = (w - 2 * Spec.Batch.KindW - Spec.Batch.KindGap) / 2;
            Button kindUnlocked = BatchKind(fr, true, kx), kindLocked = BatchKind(fr, false, kx + Spec.Batch.KindW + Spec.Batch.KindGap);
            UiKit.Txt(fr, "Label", SmithSpec.Batch.Label,
                TextStyle.Body(Spec.Batch.Font, Color.black, TextAnchor.MiddleCenter), 0, Spec.Batch.LabelTop, w, Spec.Batch.LabelH);
            float lx = (w - Spec.Batch.LevelW) / 2;
            Image levelBox = UiKit.Nine(fr, "Level", HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, lx, Spec.Batch.StepTop, Spec.Batch.LevelW, Spec.Batch.StepH);
            Text level = UiKit.Txt(levelBox.transform, "Value", "", TextStyle.Body(Spec.Batch.Font, Color.black, TextAnchor.MiddleCenter), 0, 0, Spec.Batch.LevelW,
                Spec.Batch.StepH);
            Text summary = UiKit.Txt(fr, "Summary", "", TextStyle.Body(Spec.Batch.Font, Color.black, TextAnchor.UpperLeft).Wrapped(), Spec.Batch.SummaryInset,
                Spec.Batch.SummaryTop, w - 2 * Spec.Batch.SummaryInset, Spec.Batch.SummaryH);
            summary.verticalOverflow = VerticalWrapMode.Truncate;
            Button minus = Btn(fr, "-", true, lx - Spec.Batch.Gap - Spec.Batch.StepW, Spec.Batch.StepTop, Spec.Batch.StepW, Spec.Batch.StepH, null);
            Button plus = Btn(fr, "+", true, lx + Spec.Batch.LevelW + Spec.Batch.Gap, Spec.Batch.StepTop, Spec.Batch.StepW, Spec.Batch.StepH, null);
            float bx = (w - 2 * Spec.Quantity.ButtonW - Spec.Quantity.ButtonGap) / 2;
            Button start = Btn(fr, SmithSpec.Batch.Go, true, bx, Spec.Batch.ButtonTop, Spec.Quantity.ButtonW, Spec.Quantity.ButtonH, () =>
            {
                UnityEngine.Object.Destroy(go);
                BatchBegin(target);
            });
            Btn(fr, SmithSpec.Cancel, false, bx + Spec.Quantity.ButtonW + Spec.Quantity.ButtonGap, Spec.Batch.ButtonTop, Spec.Quantity.ButtonW,
                Spec.Quantity.ButtonH, () => UnityEngine.Object.Destroy(go));
            void Sync()
            {
                BatchKindShow(kindUnlocked, _batchUnlocked);
                BatchKindShow(kindLocked, !_batchUnlocked);
                level.text = StoneName(target);
                summary.text = SmithRich(BatchPreview(counts, target));
                minus.interactable = target > FuseBatch.MinLevel;
                plus.interactable = target < FuseBatch.MaxLevel;
                start.interactable = FuseBatch.Plan(counts, target).Steps > 0;
            }
            minus.onClick.AddListener(() => { target = Math.Max(FuseBatch.MinLevel, target - 1); Sync(); });
            plus.onClick.AddListener(() => { target = Math.Min(FuseBatch.MaxLevel, target + 1); Sync(); });
            void Pick(bool unlocked)
            {
                _batchUnlocked = unlocked;
                counts = BatchCounts();
                target = FuseBatch.DefaultTarget(counts);
                Sync();
            }
            kindUnlocked.onClick.AddListener(() => Pick(true));
            kindLocked.onClick.AddListener(() => Pick(false));
            Sync();
        }

        /// <summary>Nút loại đá của hộp chọn (như nút "Dùng nhẫn" của Ghép nhanh): nút đang chọn xanh và không bấm được.</summary>
        static Button BatchKind(Transform frame, bool unlocked, float x)
        {
            Button b = Btn(frame, SmithSpec.Batch.Kind(unlocked), false, x, Spec.Batch.KindTop, Spec.Batch.KindW, Spec.Batch.KindH, null);
            ColorBlock c = b.colors;
            c.disabledColor = Color.white;
            b.colors = c;
            return b;
        }

        static void BatchKindShow(Button b, bool chosen)
        {
            b.image.sprite = UiKit.Sliced(chosen ? HudFrameSpec.Button.Blue : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice);
            b.interactable = !chosen;
        }

        /// <summary>Bắt đầu đợt: bỏ món đã đặt (ô túi sắp đổi), gửi lần đầu.</summary>
        void BatchBegin(int target)
        {
            if (_smith == null || _batch != null) return;
            if (_smithService == null) { HudToast(RemoteWorldSource.NotConnected); return; }
            int[] counts = BatchCounts();
            _batch = new FuseBatch(_batchUnlocked, target, counts);
            _batchTotal = FuseBatch.Plan(counts, target).Steps;
            _smith.ClearAll(SmithSpec.Batch.Progress(0, _batchTotal));
            BatchNext();
            DrawSmith();
        }

        /// <summary>Gửi lần kế tiếp trên túi hiện tại; hết ghép được (hay đã dừng) thì xong.</summary>
        void BatchNext()
        {
            if (_batch == null) return;
            SmithRequest q = _batch.NextRequest(Hud.State.Items.Bag, Hud.State.Items.BagOpen);
            if (q == null)
            {
                BatchEnd();
                return;
            }
            _smith.ShowText(SmithSpec.Batch.Progress(_batch.Done, Math.Max(_batchTotal, _batch.Done + 1)));
            if (_smithService == null || !_smithService.Send(q))
            {
                _batch.Abort();
                HudToast(RemoteWorldSource.Lost);
                BatchEnd();
            }
        }

        /// <summary>
        /// Mỗi khung: tới lúc (<see cref="FuseBatch.Due"/>) thì gửi lần kế; chờ server quá hạn (rớt mạng) thì dừng đợt, báo mất kết nối.
        /// </summary>
        internal void BatchAdvance(float dt)
        {
            if (_batch == null) return;
            _batch.Advance(dt);
            if (_batch.Due)
            {
                BatchNext();
                Refresh();
                return;
            }
            if (!_batch.TimedOut) return;
            _batchOrphanUntil = _batch.Pending != null ? GameClock.UnscaledTime + BatchOrphanSeconds : -1;
            _batch.Abort();
            HudToast(RemoteWorldSource.Lost);
            BatchEnd();
        }

        bool TakeBatchOrphan()
        {
            if (_batchOrphanUntil < 0) return false;
            bool fresh = GameClock.UnscaledTime <= _batchOrphanUntil;
            _batchOrphanUntil = -1;
            return fresh;
        }

        /// <summary>Hết đợt: bảng chữ ghi số lần, phí, đá nhận / dùng so với lúc bắt đầu.</summary>
        void BatchEnd()
        {
            if (_batch == null) return;
            FuseBatch b = _batch;
            _batch = null;
            int[] net = b.Net(BatchCounts());
            string head = b.Stopped && b.Done < _batchTotal ? SmithSpec.Batch.Stopped(b.Done, Dots(b.Fee), BatchCurrency)
                : SmithSpec.Batch.Done(b.Done, Dots(b.Fee), BatchCurrency);
            string text = head;
            if (b.Done > 0) text += "\n|0|" + SmithSpec.Batch.Gets(StoneList(net, 1)) + "\n" + SmithSpec.Batch.Used(StoneList(net, -1));
            _smith.ShowText(text);
            Refresh();
        }
    }

    /// <summary>
    /// Mỗi khung đếm hạn chờ trả lời của Pháp sư đang mở (<see cref="ISmithService.Tick"/>, như <see cref="CraftWindowLife"/>). Hộp bận chỉ
    /// đóng khi có kết quả, khi dịch vụ báo <see cref="ISmithService.Refused"/> (server từ chối đúng yêu cầu đang chờ, quá hạn an toàn
    /// không có trả lời, mất kết nối), khi đóng cửa sổ, hay sau <see cref="BenchBusySpec.Timeout"/> như game gốc; Notice của việc khác
    /// tới lúc chờ không đóng hộp bận.
    /// </summary>
    sealed class SmithWindowLife : MonoBehaviour
    {
        public ISmithService Service;
        /// <summary>Đếm hạn chờ server của đợt Ghép nhiều.</summary>
        public Action<float> Frame;

        void Update()
        {
            Service?.Tick(Time.unscaledDeltaTime);
            Frame?.Invoke(Time.unscaledDeltaTime);
        }
    }

    /// <summary>Mũi tên <c>sqbq</c>: khung (tick / 2) mod 11 của <c>pointer_arrow</c>, tick 40 ms.</summary>
    sealed class SmithArrow : MonoBehaviour
    {
        public Sprite[] Frames;
        Image _image;

        void Awake() => _image = GetComponent<Image>();

        void Update()
        {
            if (_image == null || Frames == null || Frames.Length == 0) return;
            long i = GameTicker.LogicTick / HudSmithSpec.Upgrade.ArrowTicksPerFrame % Frames.Length;
            if (_image.sprite != Frames[i]) _image.sprite = Frames[i];
        }
    }

    /// <summary>
    /// Hiệu ứng lên cấp của ô (<c>sqbl</c> + <c>sqd.a16</c>): quầng và khung bậc mới, phóng 1 + k·c, alpha 1 − c trong 0,48 s,
    /// hai lớp khi đổi bậc; c = thời gian / 0,48.
    /// </summary>
    sealed class SmithFlashFx : MonoBehaviour
    {
        Image[] _layers;
        float _start, _grow, _size;

        public static void Attach(RectTransform slot, int from, int to, float start, float size)
        {
            int tier = SlotFx.Tier(to);
            if (tier == 0 || GameClock.UnscaledTime - start >= HudSmithSpec.Flash.Seconds) return;
            bool changed = SlotFx.ChangesLook(from, to);
            Sprite[] blaze = SlotBlazeArt.Frames(to);
            RectTransform root = UiKit.Node(slot, "Flash", 0, 0, size, size);
            SmithFlashFx fx = root.gameObject.AddComponent<SmithFlashFx>();
            fx._start = start;
            fx._grow = changed ? HudSmithSpec.Flash.GrowTier : HudSmithSpec.Flash.Grow;
            fx._size = (blaze != null ? HudItemInfoSpec.Fx.BlazeSize : HudItemInfoSpec.Fx.Size) * size / HudItemInfoSpec.Slot.Base;
            var layers = new List<Image>();
            for (int pass = 0; pass < (changed ? 2 : 1); pass++)
            {
                if (blaze != null)
                {
                    layers.Add(Centered(UiKit.SpriteImg(root, "Blaze " + pass, blaze[0], 0, 0, 0, 0)));
                    continue;
                }
                layers.Add(Centered(UiKit.Img(root, "Glow " + pass, HudItemInfoSpec.Fx.Glow + tier, 0, 0, 0, 0)));
                layers.Add(Centered(UiKit.Img(root, "Frame " + pass, HudItemInfoSpec.Fx.Frame + tier, 0, 0, 0, 0)));
            }
            fx._layers = layers.ToArray();
            fx.Update();
        }

        static Image Centered(Image img)
        {
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            img.raycastTarget = false;
            return img;
        }

        void Update()
        {
            float c = Mathf.Min(1, (GameClock.UnscaledTime - _start) / HudSmithSpec.Flash.Seconds);
            if (c >= 1)
            {
                Destroy(gameObject);
                return;
            }
            float s = _size * (1 + _grow * c) * HudStageSpec.Scale;
            foreach (Image img in _layers)
            {
                img.rectTransform.sizeDelta = new Vector2(s, s);
                Color k = img.color;
                k.a = 1 - c;
                img.color = k;
            }
        }
    }
}
