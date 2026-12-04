using System;
using System.Collections.Generic;
using System.Text;
using Games.Core.Art;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudSmithSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ Pháp sư: Nâng cấp [Thường] / [Cẩn thận], Chuyển hoá, Tách đá (<c>com.g.e.sqjf</c>) và Luyện đá (<c>com.g.e.sqad</c>)
    /// của game gốc 1.1.2 (captures/evidence-smith-0212/README.md). Trạng thái ở <see cref="SmithBench"/>; mỗi lần đặt / bỏ
    /// món thì hỏi giá Pháp sư (<see cref="ISmithService"/>: server hay nguồn giả Offline).
    /// </summary>
    sealed partial class HudWindows
    {
        const string SmithName = "Smith";

        SmithBench _smith;
        SmithWindowLife _smithLife;
        ISmithService _smithService;
        int _smithTab;
        RectTransform _smithRoot;
        UiLoading _smithBusy;
        float _mainFlashAt = -1, _targetFlashAt = -1;
        (int from, int to) _mainFlash, _targetFlash;

        /// <summary>Cửa sổ Pháp sư đang mở (mock, test).</summary>
        internal SmithBench SmithBench => Current == SmithName ? _smith : null;

        /// <summary>Mở cửa sổ của một nút menu Pháp sư: cửa sổ rỗng, tab đầu (như <c>sqjf.a(S,S,I)</c> rồi <c>show</c>).</summary>
        public void Smith(SmithMode mode, ISmithService service)
        {
            RectTransform block = Begin(SmithName, false);
            DetachSmith();
            _smith = new SmithBench(mode, id => Items.Get(id));
            _smithService = service;
            _smithTab = 0;
            _mainFlashAt = _targetFlashAt = -1;
            if (service != null)
            {
                service.Quoted += OnSmithQuote;
                service.Finished += OnSmithResult;
                service.Previewed += OnSmithPreview;
                service.Refused += OnSmithRefused;
            }
            SmithWindowLife life = block.gameObject.AddComponent<SmithWindowLife>();
            _smithLife = life;
            life.Gone = () =>
            {
                if (ReferenceEquals(_smithLife, life)) DetachSmith(); // cửa sổ cũ huỷ cuối khung không gỡ nghe của cửa sổ mới
            };
            Image dim = Hu.Nine(block, "Dim", Spec.Dim, Spec.DimSlice, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            UiKit.Stretch(dim.rectTransform);
            Hu.Click(dim, CloseSmith).transition = Selectable.Transition.None;
            _smithRoot = Hu.Node(block, "Window", Spec.Box, Edge.C);
            DrawSmith();
            if (_smith.AsksWhenEmpty) service?.Send(_smith.Request(false));
        }

        /// <summary>Dữ liệu túi / tiền vừa đổi (server): vẽ lại cửa sổ Pháp sư nếu đang mở.</summary>
        public void RefreshSmith()
        {
            if (Current == SmithName) DrawSmith();
        }

        void DetachSmith()
        {
            if (_smithService != null)
            {
                _smithService.Quoted -= OnSmithQuote;
                _smithService.Finished -= OnSmithResult;
                _smithService.Previewed -= OnSmithPreview;
                _smithService.Refused -= OnSmithRefused;
            }
            _smithService = null;
            if (_smithBusy != null) _smithBusy.Close();
            _smithBusy = null;
        }

        /// <summary>Nút đóng / chạm ngoài khung (<c>sqjf.i()</c>): đồ về túi ở client, không gửi gói nào.</summary>
        void CloseSmith() => Close();

        void DrawSmith()
        {
            if (_smithRoot == null || _smith == null) return;
            Clear(_smithRoot);
            SmithBench b = _smith;
            float w = Spec.Box.width, h = Spec.Box.height;
            Image frame = Hu.Nine(_smithRoot, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, 0, 0, w, h);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = Hu.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, Spec.PlateTop, plateW, plateH);
            Hu.Txt(plate.transform, "Title", b.Title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, plateW, plateH, Edge.TL,
                HudFontSpec.Outline, Color.black);
            Hu.Click(Hu.Img(f, "Close", HudFrameSpec.Dialog.Close, Spec.Close), CloseSmith);
            Tab(f, b.TabLabel, _smithTab == 0, Spec.Tab0, () => SmithTab(0));
            Tab(f, SmithSpec.TabBag, _smithTab == 1, Spec.Tab1, () => SmithTab(1));
            RectTransform stack = Hu.Node(f, "Stack", Spec.Stack);
            if (_smithTab == 1) SmithBag(stack);
            else if (b.IsGrid) SmithFuse(stack);
            else SmithUpgrade(stack);
            if (_smithTab == 0) SmithStart(f);
            HudState s = _hud.State;
            SmithMoney(f, 0, HudCommonSpec.Xu, Spec.Money.XuIcon, s.Xu);
            SmithMoney(f, 1, HudCommonSpec.XuLock, Spec.Money.XuLockIcon, s.XuLock);
            SmithMoney(f, 2, HudCommonSpec.Gold, Spec.Money.GoldIcon, s.Luong);
            b.ClearFlash();
        }

        void SmithTab(int tab)
        {
            ClosePopupNamed("ItemInfo");
            _smithTab = tab;
            DrawSmith();
        }

        void SmithMoney(RectTransform f, int i, string icon, Vector2 iconSize, long value)
        {
            float x = Spec.Money.X + Spec.Money.Step * i, y = Spec.Money.Y;
            Image box = Hu.Nine(f, "Money " + i, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, Spec.Money.W, Spec.Money.H);
            Hu.Img(box.transform, "Icon", icon, Spec.Money.IconX, (Spec.Money.H - iconSize.y) / 2, iconSize.x, iconSize.y);
            float tx = Spec.Money.IconX + iconSize.x + Spec.Money.IconGap;
            Hu.Txt(box.transform, "Value", Dots(value), Spec.Money.ValueSize, Color.black, false, TextAnchor.MiddleLeft, tx, 0, Spec.Money.W - tx, Spec.Money.H);
        }

        void SmithStart(RectTransform f)
        {
            Image bg = Hu.Nine(f, "Start", Spec.StartUp, Spec.StartSlice, Spec.Start);
            Hu.Txt(bg.transform, "Label", _smith.StartLabel, Spec.StartFont, Color.white, true, TextAnchor.MiddleCenter, 0, 0, Spec.Start.width,
                Spec.Start.height, Edge.TL, HudFontSpec.Outline, Color.black).raycastTarget = false;
            Button button = Hu.Click(bg, SmithBegin);
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                pressedSprite = Hu.Sliced(Spec.StartDown, Spec.StartSlice), disabledSprite = Hu.Sliced(Spec.StartDisabled, Spec.StartSlice),
            };
            button.interactable = _smith.StartLit;
        }

        void SmithUpgrade(RectTransform stack)
        {
            SmithBench b = _smith;
            const float size = Spec.Upgrade.Slot;
            Vector2 left = b.HasRightSlot ? Spec.Upgrade.Left : Spec.Upgrade.LeftAlone;
            Image l = SmithSlot(stack, "Left", b.Main?.Item, left.x, left.y, size, b.Main != null ? () => SmithPlacedInfo(b.Main) : (Action)null);
            if (b.Main != null) SmithFlash(l.rectTransform, true, size);
            if (b.HasRightSlot)
            {
                Image arrow = Hu.Img(stack, "Arrow", Spec.Upgrade.ArrowSheet, Spec.Upgrade.Arrow);
                if (arrow.sprite != null) arrow.gameObject.AddComponent<SmithArrow>().Frames = UiKit.Strip(arrow.sprite);
                ItemStack right = b.RightItem;
                Action tap = right == null ? (Action)null
                    : b.Mode == SmithMode.Transmute ? () => SmithPlacedInfo(b.Target) : (Action)(() => SmithInfo(right, null));
                Image r = SmithSlot(stack, "Right", right, Spec.Upgrade.Right.x, Spec.Upgrade.Right.y, size, tap);
                if (right != null) SmithFlash(r.rectTransform, false, size);
            }
            SmithGrid(stack, Spec.Upgrade.Grid, b.GridSize);
            SmithText(stack, Spec.Upgrade.Text);
        }

        void SmithFuse(RectTransform stack)
        {
            SmithGrid(stack, Spec.Fuse.Grid, _smith.GridSize);
            SmithText(stack, Spec.Fuse.Text);
        }

        void SmithGrid(RectTransform stack, Rect r, int cells)
        {
            Image panel = Panel(stack, "Grid", r);
            List<SmithPlaced> grid = _smith.Grid;
            int n = Math.Max(cells, grid.Count);
            for (int i = 0; i < n; i++)
            {
                float x = Spec.Cells.Left + Spec.Cells.Step * (i % Spec.Cells.Columns), y = Spec.Cells.Top + Spec.Cells.Step * (i / Spec.Cells.Columns);
                SmithPlaced p = i < grid.Count ? grid[i] : null;
                SmithSlot(panel.transform, "Cell " + i, p?.Item, x, y, Spec.Cells.Size, p != null ? () => SmithPlacedInfo(p) : (Action)null);
            }
        }

        void SmithText(RectTransform stack, Rect r)
        {
            Image panel = Panel(stack, "Text", r);
            Text t = Hu.Para(panel.transform, "Body", SmithRich(_smith.Text), Spec.TextPanel.Size, Color.black, false, TextAnchor.UpperLeft,
                Spec.TextPanel.Inset, Spec.TextPanel.Top - Spec.TextPanel.Size, Spec.TextPanel.Width, r.height - Spec.TextPanel.Top);
            t.verticalOverflow = VerticalWrapMode.Truncate;
        }

        /// <summary>Chữ của bảng phải: "|n|" đổi màu theo <see cref="SmithSpec.TextColors"/> (<c>com.a.sqd</c>, tách ở 0x6c5054).</summary>
        internal static string SmithRich(string text)
        {
            text = NoTags(text);
            var sb = new StringBuilder();
            bool open = false;
            int i = 0;
            while (i < text.Length)
            {
                int end = text[i] == '|' ? text.IndexOf('|', i + 1) : -1;
                if (end > i + 1 && int.TryParse(text.Substring(i + 1, end - i - 1), out int c) && c >= 0 && c < SmithSpec.TextColors.Length)
                {
                    if (open) sb.Append("</color>");
                    sb.Append("<color=#").Append(SmithSpec.TextColors[c].ToString("X6")).Append('>');
                    open = true;
                    i = end + 1;
                    continue;
                }
                sb.Append(text[i]);
                i++;
            }
            if (open) sb.Append("</color>");
            return sb.ToString();
        }

        Image SmithSlot(Transform parent, string name, ItemStack it, float x, float y, float size, Action click)
        {
            Image cell = Hu.Img(parent, name, HudListSpec.SlotEmpty, x, y, size, size);
            if (it != null) ItemSlot(cell.transform, "Item", it, 0, 0, size, null);
            if (click != null) Hu.Click(cell, click);
            return cell;
        }

        void SmithBag(RectTransform stack)
        {
            HudState s = _hud.State;
            Panel(stack, "Bag", 0, 0, Spec.Stack.width, Spec.Stack.height);
            float inner = Spec.Stack.width - 2 * Spec.Bag.Inset;
            RectTransform list = Scroll(stack, "BagScroll", Spec.Bag.Inset, Spec.Bag.Inset, inner, Spec.Stack.height - 2 * Spec.Bag.Inset, out _);
            int open = Math.Max(0, s.BagOpen);
            int rows = (open + Spec.Bag.Columns - 1) / Spec.Bag.Columns;
            float x0 = (inner - (Spec.Bag.Columns * Spec.Bag.Step - (Spec.Bag.Step - Spec.Bag.Size))) / 2;
            for (int i = 0; i < rows * Spec.Bag.Columns; i++)
            {
                float x = x0 + Spec.Bag.Step * (i % Spec.Bag.Columns), y = Spec.Bag.Top + Spec.Bag.Step * (i / Spec.Bag.Columns);
                if (i >= open)
                {
                    Hu.Img(list, "Locked " + i, HudListSpec.SlotLocked, x, y, Spec.Bag.Size, Spec.Bag.Size);
                    continue;
                }
                ItemStack raw = i < s.BagItems.Count ? s.BagItems[i] : null;
                ItemStack shown = _smith.Shown(i, raw);
                int slot = i;
                SmithSlot(list, "Bag " + i, shown, x, y, Spec.Bag.Size, shown != null ? () => SmithBagInfo(slot) : (Action)null);
            }
            ContentHeight(list, Mathf.Max(Spec.Stack.height - 2 * Spec.Bag.Inset, Spec.Bag.Top + Spec.Bag.Step * rows));
        }

        ItemStack SmithBagItem(int slot)
        {
            HudState s = _hud.State;
            return slot >= 0 && slot < s.BagItems.Count ? s.BagItems[slot] : null;
        }

        /// <summary>Chạm món ở Hành trang: bảng chi tiết với "Chọn" (+ "Chọn nhiều" cho đá) (<c>com.g.l.sqo</c>).</summary>
        void SmithBagInfo(int slot)
        {
            ItemStack raw = SmithBagItem(slot), shown = _smith.Shown(slot, raw);
            if (shown == null) return;
            var buttons = new List<(string, Action)> { (SmithSpec.Pick, () => { ClosePopupNamed("ItemInfo"); SmithPut(slot, raw, 1); }) };
            if (_smith.CanPickMany(slot, raw))
                buttons.Add((SmithSpec.PickMany, () => { ClosePopupNamed("ItemInfo"); SmithAskQuantity(slot, raw); }));
            SmithInfo(shown, buttons);
        }

        /// <summary>Chạm món trong cửa sổ: "Bỏ ra", thêm "Bắt đầu" khi có món ở ô trái (<c>com.g.l.sqq</c>).</summary>
        void SmithPlacedInfo(SmithPlaced p)
        {
            if (p == null) return;
            var buttons = new List<(string, Action)> { (SmithSpec.TakeOut, () => { ClosePopupNamed("ItemInfo"); SmithTakeOut(p); }) };
            if (_smith.Main != null) buttons.Add((SmithSpec.Begin, () => { ClosePopupNamed("ItemInfo"); SmithBegin(); }));
            SmithInfo(p.Item, buttons);
        }

        void SmithInfo(ItemStack it, List<(string label, Action act)> buttons) => ItemInfo(it, -1, -1, buttons ?? new List<(string, Action)>());

        void ClosePopupNamed(string name)
        {
            Transform t = _current != null ? _current.transform.Find(name) : null;
            if (t != null) UnityEngine.Object.Destroy(t.gameObject);
        }

        void SmithPut(int slot, ItemStack raw, int qty)
        {
            if (_smith == null) return;
            if (!ReferenceEquals(SmithBagItem(slot), raw)) { HudToast(SmithSpec.ItemChanged); return; }
            string error = _smith.Put(slot, raw, qty);
            if (error != null) HudToast(error);
            else SmithAsk();
            DrawSmith();
        }

        void SmithTakeOut(SmithPlaced p)
        {
            _smith.TakeOut(p);
            SmithAsk();
            DrawSmith();
        }

        /// <summary>
        /// Hỏi giá với đúng các món đang đặt (server không giữ cửa sổ); cửa sổ trống thì về lời nhắc, cửa sổ Linh thú hỏi thêm server
        /// lời lúc trống theo luật đang chạy (<see cref="SmithBench.AsksWhenEmpty"/>).
        /// </summary>
        void SmithAsk()
        {
            if (_smith.Empty)
            {
                _smith.ShowPrompt();
                if (_smith.AsksWhenEmpty) _smithService?.Send(_smith.Request(false)); // không được thì giữ lời đang có, không báo
                return;
            }
            if (_smithService == null || !_smithService.Send(_smith.Request(false))) HudToast(RemoteWorldSource.Lost);
        }

        /// <summary>Nút Bắt đầu / Kết hợp (<c>sqjf.e(11)</c>): kiểm như game gốc, hộp bận "Đang …", gửi bắt đầu.</summary>
        void SmithBegin()
        {
            if (_smith == null) return;
            string check = _smith.StartCheck();
            if (check == "") return;
            if (check != null) { HudToast(check); return; }
            if (_smithBusy != null) return;
            if (_smithService == null) { HudToast(RemoteWorldSource.NotConnected); return; }
            _smithBusy = UiKit.Loading(_current.transform, _smith.BusyText);
            _smithBusy.CloseAfter = SmithSpec.BusyTimeout;
            if (!_smithService.Send(_smith.Request(true)))
            {
                SmithIdle();
                HudToast(RemoteWorldSource.Lost);
            }
        }

        void SmithIdle()
        {
            if (_smithBusy != null) _smithBusy.Close();
            _smithBusy = null;
        }

        void OnSmithQuote(SmithQuote q)
        {
            if (_smith == null) return;
            _smith.Quote(q);
            RefreshSmith();
        }

        void OnSmithPreview(SmithPreview p)
        {
            if (_smith == null) return;
            _smith.Previewed(p);
            RefreshSmith();
        }

        void OnSmithResult(SmithResult r)
        {
            if (_smith == null) return;
            SmithIdle();
            _smith.Result(r, SmithStack);
            if (_smith.MainFlash.from >= 0) (_mainFlash, _mainFlashAt) = (_smith.MainFlash, GameClock.UnscaledTime);
            if (_smith.TargetFlash.from >= 0) (_targetFlash, _targetFlashAt) = (_smith.TargetFlash, GameClock.UnscaledTime);
            if (_smith.WantsPreviewAfterResult && _smith.Main != null && _smithService != null)
            {
                _smith.QuietNextQuote();
                _smithService.Send(_smith.Request(false));
            }
            _hud.Refresh(); // Offline: tiền trên HUD (Online: gói nhân vật của server)
            RefreshSmith();
        }

        void OnSmithRefused(string text)
        {
            SmithIdle();
            if (!(_smithService is RemoteSmith)) HudToast(text); // Online: Notice đã hiện qua RemoteWorld
        }

        /// <summary>Món sau việc: bản trong túi nếu đã có (Offline), không thì dựng từ bản ghi server (Online, túi về sau).</summary>
        ItemStack SmithStack(ItemRow row)
        {
            ItemStack bag = SmithBagItem(row.Slot);
            int id = RemoteWorldSource.ClientItemId(row.ItemId);
            if (bag != null && bag.ItemId == id && bag.Plus == row.Plus && bag.Quantity == row.Quantity) return bag.Clone();
            ItemStack it = bag != null && bag.ItemId == id ? bag.Clone() : new ItemStack { ItemId = id };
            it.Quantity = Math.Max(1, row.Quantity);
            it.Locked = row.Locked;
            it.Plus = row.Plus;
            it.Element = row.Element;
            it.Quality = Items.Get(id)?.IsEquipment == true ? row.Quality : ItemSpec.Quality.None;
            // Bản ghi của server mang chỉ số ở cấp mới (Online); bản ghi không có chỉ số thì giữ của món trong túi.
            if (row.Stats != null && row.Stats.Count > 0) it.Stats = new List<KeyValuePair<int, int>>(row.Stats);
            return it;
        }

        void SmithFlash(RectTransform slot, bool main, float size)
        {
            float at = main ? _mainFlashAt : _targetFlashAt;
            if (at < 0) return;
            (int from, int to) = main ? _mainFlash : _targetFlash;
            SmithFlashFx.Attach(slot, from, to, at, size);
        }

        /// <summary>Hộp "Chọn nhiều" (<c>com.g.e.sqhz</c>): "Đặt X vào lưới", − số +, "Đặt" / "Hủy".</summary>
        void SmithAskQuantity(int slot, ItemStack raw)
        {
            int max = Math.Max(1, _smith.MaxMore(slot, raw));
            ItemDef d = Items.Get(raw.ItemId);
            Image block = UiKit.Image("Quantity", _current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            block.gameObject.AddComponent<UiModal>();
            GameObject go = block.gameObject;
            const float w = Spec.Quantity.W, h = Spec.Quantity.H;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            int border = DialogSpec.Notice.FrameBorder;
            Image frame = Hu.Nine(block.transform, "Box", DialogSpec.Notice.Frame, border, border, border, border, x, y, w, h, Edge.C);
            frame.raycastTarget = true;
            Transform fr = frame.transform;
            Hu.Para(fr, "Label", SmithSpec.PlacePrefix + (d?.name ?? "") + SmithSpec.PlaceSuffix, Spec.Quantity.Font, Color.black, false,
                TextAnchor.MiddleCenter, 0, Spec.Quantity.LabelTop, w, Spec.Quantity.LabelH);
            float fx = (w - Spec.Quantity.FieldW) / 2;
            InputField field = Field(fr, "Value", "", max.ToString().Length, fx, Spec.Quantity.FieldTop, Spec.Quantity.FieldW, Spec.Quantity.FieldH);
            field.contentType = InputField.ContentType.IntegerNumber;
            field.text = "1";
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
            Btn(fr, SmithSpec.Place, true, bx, Spec.Quantity.ButtonTop, Spec.Quantity.ButtonW, Spec.Quantity.ButtonH, () =>
            {
                int v = SmithBench.ParseQuantity(field.text, max);
                if (v < 1) { HudToast(SmithSpec.BadQuantity); return; }
                UnityEngine.Object.Destroy(go);
                SmithPut(slot, raw, v);
            });
            Btn(fr, SmithSpec.Cancel, false, bx + Spec.Quantity.ButtonW + Spec.Quantity.ButtonGap, Spec.Quantity.ButtonTop, Spec.Quantity.ButtonW,
                Spec.Quantity.ButtonH, () => UnityEngine.Object.Destroy(go));
        }
    }

    /// <summary>Gỡ nghe Pháp sư khi cửa sổ bị đóng bằng bất kỳ đường nào (<see cref="HudWindows.Close"/>).</summary>
    sealed class SmithWindowLife : MonoBehaviour
    {
        public Action Gone;
        void OnDestroy() => Gone?.Invoke();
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
            bool changed = SlotFx.Tier(from) != tier;
            RectTransform root = Hu.Node(slot, "Flash", 0, 0, size, size);
            SmithFlashFx fx = root.gameObject.AddComponent<SmithFlashFx>();
            fx._start = start;
            fx._grow = changed ? HudSmithSpec.Flash.GrowTier : HudSmithSpec.Flash.Grow;
            fx._size = HudItemInfoSpec.Fx.Size * size / HudItemInfoSpec.Slot.Base;
            var layers = new List<Image>();
            for (int pass = 0; pass < (changed ? 2 : 1); pass++)
            {
                layers.Add(Centered(root, "Glow " + pass, HudItemInfoSpec.Fx.Glow + tier));
                layers.Add(Centered(root, "Frame " + pass, HudItemInfoSpec.Fx.Frame + tier));
            }
            fx._layers = layers.ToArray();
            fx.Update();
        }

        static Image Centered(RectTransform root, string name, string key)
        {
            Image img = Hu.Img(root, name, key, 0, 0, 0, 0);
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
