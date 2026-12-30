using System;
using System.Collections.Generic;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudSmithSpec;
using SmithPortrait = Games.UI.Specs.HudSmithSpec.Portrait;
using GemUi = Games.UI.Specs.HudGemSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Các cửa sổ bảo thạch trong khung Pháp sư (docs/remake/bao-thach-plan.md): Đục lỗ, Nâng sao, Khảm, Gỡ, Chế Tạo Bảo Thạch, Dung hợp.
    /// Khung, bảng chữ, dải tiền, nút Bắt đầu, bảng chọn mở từ dấu "+" dùng chung với các cửa sổ khác; ở đây chỉ vẽ phần nội dung.
    /// </summary>
    sealed partial class SmithWindow
    {
        /// <summary>Vẽ nội dung cửa sổ bảo thạch; false khi cửa sổ đang mở không phải của bảo thạch.</summary>
        bool GemContent(RectTransform stack, SmithGeo g)
        {
            SmithBench b = _smith;
            if (!b.IsGearStep && !b.IsInlay && !b.IsUnsocket && !b.IsGemCraft && !b.IsGemFuse) return false;
            RectTransform area = GemArea(stack, g);
            if (b.IsGearStep) GearStep(stack, area, g);
            else if (b.IsInlay) Inlay(area, g);
            else if (b.IsUnsocket) Unsocket(area, g);
            else if (b.IsGemCraft) GemCraft(area, g);
            else GemFuse(area, g);
            SmithText(stack, g.Portrait ? SmithPortrait.UpgradeText(g.ContentW, g.Stack.height) : Spec.Upgrade.Text, g);
            return true;
        }

        /// <summary>
        /// Vùng nội dung <see cref="GemUi.AreaW"/> × <see cref="GemUi.AreaH"/>: ngang là cột trái của Stack (bảng chữ bên phải); dọc nằm giữa bề
        /// ngang, bảng chữ xuống dưới như tab Nâng cấp dọc.
        /// </summary>
        static RectTransform GemArea(RectTransform stack, SmithGeo g) =>
            g.Portrait ? UiKit.Node(stack, "GemArea", Mathf.Max(0, (g.ContentW - GemUi.AreaW) / 2), 0, GemUi.AreaW, GemUi.AreaH) : stack;

        /// <summary>Mũi tên động của Pháp sư ở <paramref name="r"/>.</summary>
        static void Arrow(RectTransform parent, Rect r)
        {
            Image arrow = UiKit.Img(parent, "Arrow", Spec.Upgrade.ArrowSheet, r);
            if (arrow.sprite != null) arrow.gameObject.AddComponent<SmithArrow>().Frames = UiKit.Strip(arrow.sprite);
        }

        /// <summary>Đánh dấu lỗ / sao sẽ làm ở lần tới: bốn góc nhỏ nảy vào trong, ôm ô như dấu chọn của Túi đồ và hộp Kỹ năng
        /// (cả ảnh slot-focus kéo giãn ra ô to thì góc dày gấp đôi và có nền xanh).</summary>
        static void Focus(Transform parent, float x, float y, float size) => BagDialog.FocusCorners.Make(parent, size).At(x, y);

        /// <summary>Đục lỗ, Nâng sao: hai ô món như Nâng cấp, hàng lỗ / sao của món, lưới búa / vật phẩm nâng sao, bảng chữ.</summary>
        void GearStep(RectTransform stack, RectTransform area, SmithGeo g)
        {
            SmithBench b = _smith;
            const float size = Spec.Upgrade.Slot;
            Image left = GearSlot(area, "Left", Spec.Upgrade.Left.x, size);
            Arrow(area, Spec.Upgrade.Arrow);
            ItemStack right = b.RightItem;
            SmithSlot(area, "Right", right, Spec.Upgrade.Right.x, Spec.Upgrade.Right.y, size, right != null ? () => SmithInfo(right, null) : (Action)null);
            Image strip = Panel(area, "Strip", GemUi.Step.Strip);
            if (b.Main == null) NoGearHint(strip.transform, GemUi.Step.Strip.size, b.Mode == SmithMode.StarUp ? SmithSpec.Gem.PickGearStars : SmithSpec.Gem.PickGearHoles);
            else if (b.Mode == SmithMode.StarUp) StarStrip(strip.transform, b.Main.Item);
            else HoleStrip(strip.transform, b.Main.Item);
            // Dọc: lưới hết bề ngang Stack (SmithGrid xếp cột theo bề ngang đó).
            Rect grid = GemUi.Step.Grid;
            SmithGrid(stack, g.Portrait ? new Rect(0, grid.y, g.ContentW, grid.height) : grid, b.GridSize, g);
            if (b.Main != null) SmithFxView.Attach(area, left.rectTransform, size, _fx.Shot, _fx.Start);
        }

        /// <summary>Hàng 6 lỗ của món <paramref name="it"/>: lỗ có đá vẽ đá, lỗ kế tiếp có khung vàng.</summary>
        static void HoleStrip(Transform strip, ItemStack it)
        {
            const float hole = GemUi.Step.Hole, step = GemUi.Step.HoleStep;
            float x0 = (GemUi.Step.Strip.width - (GemSpec.MaxHoles * step - (step - hole))) / 2, y = (GemUi.Step.Strip.height - hole) / 2;
            int holes = it?.Holes ?? 0;
            for (int i = 0; i < GemSpec.MaxHoles; i++)
            {
                float x = x0 + step * i;
                GemSocket gem = it != null ? GemSpec.At(it, i) : GemSocket.Empty;
                HoleMark(strip, "Hole " + i, gem, i < holes, it?.Locked ?? false, x, y, hole);
                if (it != null && i == holes) Focus(strip, x, y, hole);
            }
        }

        /// <summary>Một lỗ: đá đã khảm (ảnh của viên đá), lỗ trống (vòng vàng) hay lỗ chưa đục (đĩa đá xám).</summary>
        static void HoleMark(Transform parent, string name, GemSocket gem, bool open, bool locked, float x, float y, float size)
        {
            if (gem.Filled)
            {
                ItemSlot(parent, name, GemIcon(gem, locked), x, y, size, null);
                return;
            }
            UiKit.Img(parent, name, open ? GemUi.HoleOpen : GemUi.HoleShut, x, y, size, size).raycastTarget = false;
        }

        /// <summary>Viên trong lỗ để vẽ ô: không có số lượng ở góc (một lỗ một viên).</summary>
        internal static ItemStack GemIcon(GemSocket gem, bool locked)
        {
            ItemStack it = GemSpec.StackOf(gem, locked);
            it.Quantity = 0;
            return it;
        }

        /// <summary>Hàng 10 sao của món <paramref name="it"/>: sao đã nâng sáng, sao kế tiếp có khung vàng.</summary>
        static void StarStrip(Transform strip, ItemStack it)
        {
            const float star = GemUi.Step.Star, step = GemUi.Step.StarStep;
            float x0 = (GemUi.Step.Strip.width - (GemSpec.MaxStars * step - (step - star))) / 2, y = (GemUi.Step.Strip.height - star) / 2;
            int stars = it?.Stars ?? 0;
            for (int i = 0; i < GemSpec.MaxStars; i++)
            {
                float x = x0 + step * i;
                UiKit.Img(strip, "Star " + i, i < stars ? GemUi.StarOn : GemUi.StarOff, x, y, star, star).raycastTarget = false;
                if (it != null && i == stars) Focus(strip, x - GemUi.Step.StarFocusPad, y - GemUi.Step.StarFocusPad, star + 2 * GemUi.Step.StarFocusPad);
            }
        }

        /// <summary>
        /// Khảm: ô đá (trái) → ô trang bị (phải); chưa có trang bị thì "+" của ô đá mở bảng trang bị trước (đá chỉ đặt được sau trang bị);
        /// bảng 6 lỗ của trang bị với tên đá và cấp; chạm viên đã khảm để xem (gỡ đá ở cửa sổ Gỡ bảo thạch). Lỗ sẽ khảm (lỗ trống đầu tiên) có khung vàng khi đã chọn đá.
        /// </summary>
        void Inlay(RectTransform area, SmithGeo g)
        {
            SmithBench b = _smith;
            const float size = Spec.Upgrade.Slot;
            TopSlot(area, "Gem", b.Target?.Item, Spec.Upgrade.Left.x, Spec.Upgrade.Left.y, size, SmithSpec.Picker.GemLabel,
                b.Target != null ? () => SmithPlacedInfo(b.Target) : (Action)(() => OpenPicker(b.Main == null ? SmithPick.Gear : SmithPick.Other)));
            Arrow(area, Spec.Upgrade.Arrow);
            Image slot = GearSlot(area, "Gear", Spec.Upgrade.Right.x, size);
            Image panel = Panel(area, "Sockets", GemUi.Inlay.Sockets);
            ItemStack gear = b.Main?.Item;
            if (gear == null)
            {
                NoGearHint(panel.transform, GemUi.Inlay.Sockets.size, SmithSpec.Gem.PickGearHoles);
                return;
            }
            int next = b.Target != null ? GemSpec.FirstFreeHole(gear) : -1;
            Image filled = null;
            for (int i = 0; i < GemSpec.MaxHoles; i++)
            {
                Image socket = InlaySocket(panel.transform, gear, i, i == next, SocketInfo);
                if (i == _fxHole) filled = socket;
            }
            // Loé sáng ở lỗ vừa nhận đá; không biết lỗ nào (hay việc hỏng) thì ở ô trang bị.
            if (filled != null) SmithFxView.Attach(panel.rectTransform, filled.rectTransform, GemUi.Inlay.Cell, _fx.Shot, _fx.Start, inGrid: true);
            else SmithFxView.Attach(area, slot.rectTransform, size, _fx.Shot, _fx.Start);
        }

        /// <summary>
        /// Gỡ bảo thạch: ô trang bị (trái) → ô viên sẽ nhận lại (phải; sau khi gỡ là viên vừa nhận); bảng 6 lỗ như Khảm, chạm viên đã khảm để
        /// chọn viên gỡ (khung vàng). Phí Kim, lời "đá gỡ ra bị khoá" do server trả ở bảng chữ.
        /// </summary>
        void Unsocket(RectTransform area, SmithGeo g)
        {
            SmithBench b = _smith;
            const float size = Spec.Upgrade.Slot;
            GearSlot(area, "Gear", Spec.Upgrade.Left.x, size);
            Arrow(area, Spec.Upgrade.Arrow);
            SmithPlaced got = b.Grid.Find(x => x.Role == SmithRole.Received);
            GemSocket chosen = b.ChosenGem;
            ItemStack right = got?.Item ?? (chosen.Filled ? GemIcon(chosen, true) : null);
            Image gem = SmithSlot(area, "Gem", right, Spec.Upgrade.Right.x, Spec.Upgrade.Right.y, size, right != null ? () => SmithInfo(right, null) : (Action)null);
            SmithFxView.Attach(area, gem.rectTransform, size, _fx.Shot, _fx.Start);
            Image panel = Panel(area, "Sockets", GemUi.Inlay.Sockets);
            ItemStack gear = b.Main?.Item;
            if (gear == null)
            {
                NoGearHint(panel.transform, GemUi.Inlay.Sockets.size, SmithSpec.Gem.PickGearHoles);
                return;
            }
            for (int i = 0; i < GemSpec.MaxHoles; i++) InlaySocket(panel.transform, gear, i, chosen.Filled && i == b.Hole, ChooseHole);
        }

        /// <summary>
        /// Chỗ hàng lỗ / sao khi chưa đặt trang bị: một dòng chữ mờ thay cho 6 lỗ "Chưa đục" (trông như món không có lỗ nào), project đặt.
        /// </summary>
        static void NoGearHint(Transform panel, Vector2 size, string text) =>
            UiKit.Txt(panel, "NoGear", text, TextStyle.Body(GemUi.Craft.HintSize, Muted, TextAnchor.MiddleCenter).Wrapped(), 0, 0, size.x, size.y).raycastTarget = false;

        /// <summary>Ô trang bị (<see cref="SmithBench.Main"/>) ở <paramref name="x"/>: trống thì "+" và chữ "Chọn đồ", chạm mở bảng trang bị.</summary>
        Image GearSlot(RectTransform area, string name, float x, float size)
        {
            SmithBench b = _smith;
            return TopSlot(area, name, b.Main?.Item, x, Spec.Upgrade.Left.y, size, SmithSpec.Picker.GearLabel,
                b.Main != null ? () => SmithPlacedInfo(b.Main) : (Action)(() => OpenPicker(SmithPick.Gear)));
        }

        /// <summary>Gỡ bảo thạch: chạm viên ở lỗ <paramref name="hole"/> để chọn rồi hỏi giá.</summary>
        void ChooseHole(int hole)
        {
            if (_smith == null || !_smith.ChooseHole(hole)) return;
            DropResultFx();
            SmithAsk();
            DrawSmith();
        }

        /// <summary>Một lỗ của bảng Khảm / Gỡ; chạm viên đã khảm gọi <paramref name="tap"/> với số lỗ.</summary>
        Image InlaySocket(Transform panel, ItemStack gear, int hole, bool focus, Action<int> tap)
        {
            const float cell = GemUi.Inlay.Cell, colW = GemUi.Inlay.ColW;
            float left = (GemUi.Inlay.Sockets.width - GemUi.Inlay.Columns * colW) / 2;
            float cx = left + colW * (hole % GemUi.Inlay.Columns), y = GemUi.Inlay.RowTop + GemUi.Inlay.RowStep * (hole / GemUi.Inlay.Columns);
            float x = cx + (colW - cell) / 2;
            bool open = gear != null && hole < gear.Holes;
            GemSocket gem = gear != null ? GemSpec.At(gear, hole) : GemSocket.Empty;
            Action onTap = gem.Filled ? () => tap(hole) : (Action)null;
            Image slot = SmithSlot(panel, "Socket " + hole, gem.Filled ? GemIcon(gem, gear.Locked) : null, x, y, cell, onTap);
            if (!gem.Filled)
            {
                const float mark = GemUi.Inlay.Mark;
                Image m = UiKit.Img(slot.transform, "Mark", open ? GemUi.HoleOpen : GemUi.HoleShut, (cell - mark) / 2, (cell - mark) / 2, mark, mark);
                m.raycastTarget = false;
            }
            if (focus) Focus(panel, x, y, cell);
            string name = gem.Filled ? GemSpec.KindName(gem.Kind) : open ? SmithSpec.Gem.HoleEmpty : SmithSpec.Gem.HoleShut;
            Color ink = gem.Filled ? Ink : open ? TextInk : Muted;
            float ty = y + cell + GemUi.Inlay.LabelGap;
            UiKit.Txt(panel, "Name " + hole, name, TextStyle.Body(GemUi.Inlay.NameSize, ink, TextAnchor.MiddleCenter), cx, ty, colW, GemUi.Inlay.NameH).raycastTarget = false;
            if (gem.Filled)
                UiKit.Txt(panel, "Level " + hole, SmithSpec.Gem.Level(gem.Level), TextStyle.Body(GemUi.Inlay.LevelSize, StatInk, TextAnchor.MiddleCenter), cx,
                    ty + GemUi.Inlay.NameH, colW, GemUi.Inlay.NameH).raycastTarget = false;
            return slot;
        }

        /// <summary>Khảm: chạm viên đã khảm hiện bảng chi tiết viên đá (không nút: gỡ ở cửa sổ Gỡ bảo thạch).</summary>
        void SocketInfo(int hole)
        {
            SmithBench b = _smith;
            if (b?.Main == null) return;
            GemSocket gem = GemSpec.At(b.Main.Item, hole);
            if (gem.Filled) SmithInfo(GemSpec.StackOf(gem, b.Main.Item.Locked), null);
        }

        /// <summary>
        /// Bắt đầu của Gỡ bảo thạch: hỏi lại trước khi trừ Kim, nói rõ viên nào, số Kim của báo giá đang hiện và đá gỡ ra bị khoá. Đồng ý thì gửi
        /// (<see cref="SmithSend"/> kiểm lại báo giá: giá đổi trong lúc hộp mở thì nút đã tắt, không gửi).
        /// </summary>
        void AskUnsocket()
        {
            GemSocket gem = _smith.ChosenGem;
            string name = Items.Get(GemSpec.ItemOf(gem.Kind))?.name ?? GemSpec.KindName(gem.Kind);
            string ask = SmithSpec.Gem.RemoveAsk(name, gem.Level, (long)_smith.SeenPrice.Kim);
            UiKit.Ask(CurrentRoot, ask, SmithSend, null, ItemActionSpec.ConfirmYes, ItemActionSpec.ConfirmNo);
        }

        /// <summary>
        /// Chế Tạo Bảo Thạch: Huyết Thạch + Kim Thạch (số trong túi theo loại nguyên liệu đang chọn) → ô kết quả ("?" tới khi chế xong); hàng chọn
        /// cấp (−, +); hàng chọn nguyên liệu khoá / không khoá; lời "ra ngẫu nhiên". Số cần, phí do server trả ở bảng chữ.
        /// </summary>
        void GemCraft(RectTransform area, SmithGeo g)
        {
            SmithBench b = _smith;
            Image panel = Panel(area, "Craft", GemUi.Craft.Panel);
            Transform p = panel.transform;
            const float slot = GemUi.Craft.Slot, top = GemUi.Craft.SlotTop;
            CraftStone(p, GemSpec.HuyetThach, GemUi.Craft.BloodX);
            UiKit.Txt(p, "Plus", "+", TextStyle.Heading(GemUi.Craft.PlusSize, Ink, TextAnchor.MiddleCenter), GemUi.Craft.BloodX + slot, top, GemUi.Craft.GoldX - GemUi.Craft.BloodX - slot, slot)
                .raycastTarget = false;
            CraftStone(p, GemSpec.KimThach, GemUi.Craft.GoldX);
            Arrow((RectTransform)p, new Rect(GemUi.Craft.ArrowX, top + GemUi.Craft.ArrowDy, Spec.Upgrade.Arrow.width, Spec.Upgrade.Arrow.height));
            SmithPlaced got = b.Grid.Find(x => x.Role == SmithRole.Received);
            Image result = SmithSlot(p, "Result", got?.Item, GemUi.Craft.ResultX, top, slot, got != null ? () => SmithInfo(got.Item, null) : (Action)null);
            if (got == null)
                UiKit.Txt(result.transform, "Question", "?", TextStyle.Heading(GemUi.Craft.QuestionSize, Muted, TextAnchor.MiddleCenter), 0, 0, slot, slot).raycastTarget = false;
            UiKit.Txt(p, "ResultName", SmithSpec.Gem.Level(b.CraftLevel), TextStyle.Body(GemUi.Craft.NameSize, StatInk, TextAnchor.MiddleCenter),
                GemUi.Craft.ResultX - slot / 2, GemUi.Craft.NameTop, slot * 2, GemUi.Craft.NameH).raycastTarget = false;
            SmithFxView.Attach((RectTransform)p, result.rectTransform, slot, _fx.Shot, _fx.Start, inGrid: true);

            float w = GemUi.Craft.Panel.width, rowH = GemUi.Craft.RowH, x = GemUi.Craft.LabelX + GemUi.Craft.LabelW;
            UiKit.Txt(p, "LevelLabel", SmithSpec.Gem.CraftLevel, TextStyle.Body(GemUi.Craft.LabelSize, Ink, TextAnchor.MiddleLeft), GemUi.Craft.LabelX,
                GemUi.Craft.LevelTop, GemUi.Craft.LabelW, rowH);
            Button minus = Btn(p, "−", false, x, GemUi.Craft.LevelTop, GemUi.Craft.StepW, rowH, () => CraftLevel(b.CraftLevel - 1));
            minus.interactable = b.CraftLevel > 1;
            x += GemUi.Craft.StepW;
            Image box = UiKit.Nine(p, "LevelBox", HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, GemUi.Craft.LevelTop, GemUi.Craft.ValueW, rowH);
            UiKit.Txt(box.transform, "Value", b.CraftLevel.ToString(), TextStyle.Heading(GemUi.Craft.ValueSize, Ink, TextAnchor.MiddleCenter), 0, 0, GemUi.Craft.ValueW, rowH);
            x += GemUi.Craft.ValueW;
            Button plus = Btn(p, "+", false, x, GemUi.Craft.LevelTop, GemUi.Craft.StepW, rowH, () => CraftLevel(b.CraftLevel + 1));
            plus.interactable = b.CraftLevel < b.CraftMaxLevel;

            UiKit.Txt(p, "UseLabel", SmithSpec.Gem.CraftUse, TextStyle.Body(GemUi.Craft.LabelSize, Ink, TextAnchor.MiddleLeft), GemUi.Craft.LabelX,
                GemUi.Craft.UseTop, GemUi.Craft.LabelW, rowH);
            float tx = GemUi.Craft.LabelX + GemUi.Craft.LabelW;
            FitLabel(Btn(p, SmithSpec.Gem.CraftLocked, b.CraftLocked, tx, GemUi.Craft.UseTop, GemUi.Craft.ToggleW, rowH, () => CraftLocked(true)));
            FitLabel(Btn(p, SmithSpec.Gem.CraftUnlocked, !b.CraftLocked, tx + GemUi.Craft.ToggleW + GemUi.Craft.ToggleGap, GemUi.Craft.UseTop, GemUi.Craft.ToggleW, rowH,
                () => CraftLocked(false)));
            UiKit.Txt(p, "Hint", SmithSpec.Gem.CraftRandom, TextStyle.Body(GemUi.Craft.HintSize, Muted, TextAnchor.MiddleCenter).Wrapped(), 0, GemUi.Craft.HintTop, w,
                GemUi.Craft.HintH).raycastTarget = false;
        }

        /// <summary>Chữ nút thu nhỏ cho vừa nút hẹp.</summary>
        static void FitLabel(Button b)
        {
            Text t = b.GetComponentInChildren<Text>();
            if (t == null) return;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = Mathf.Max(1, Mathf.RoundToInt(t.fontSize * GemUi.Craft.FitMin));
        }

        /// <summary>Ô nguyên liệu: số trong túi (khoá + không khoá khi dùng nguyên liệu khoá, chỉ không khoá khi không).</summary>
        void CraftStone(Transform p, int itemId, float x)
        {
            int have = 0;
            bool anyLocked = false;
            HudState s = Hud.State;
            for (int i = 0; i < Math.Min(s.Items.BagOpen, s.Items.Bag.Count); i++)
            {
                ItemStack it = s.Items.Bag[i];
                if (it == null || it.ItemId != itemId || it.Locked && !_smith.CraftLocked) continue;
                have += it.Quantity;
                anyLocked |= it.Locked;
            }
            var shown = new ItemStack { ItemId = itemId, Quantity = have, Locked = anyLocked };
            Image cell = SmithSlot(p, "Stone " + itemId, shown, x, GemUi.Craft.SlotTop, GemUi.Craft.Slot, () => SmithInfo(shown, null));
            if (have == 0) cell.gameObject.AddComponent<CanvasGroup>().alpha = GemUi.Craft.EmptyAlpha;
            UiKit.Txt(p, "StoneName " + itemId, Items.Get(itemId)?.name ?? "", TextStyle.Body(GemUi.Craft.NameSize, TextInk, TextAnchor.MiddleCenter),
                x - GemUi.Craft.Slot / 2, GemUi.Craft.NameTop, GemUi.Craft.Slot * 2, GemUi.Craft.NameH).raycastTarget = false;
        }

        void CraftLevel(int level)
        {
            DropResultFx();
            if (_smith.SetCraftLevel(level)) SmithAsk();
            DrawSmith();
        }

        void CraftLocked(bool locked)
        {
            DropResultFx();
            if (_smith.SetCraftLocked(locked)) SmithAsk();
            DrawSmith();
        }

        /// <summary>Dung hợp: 4 ô đá → ô kết quả (viên cấp trên, hay viên nhận được sau khi dung hợp); lời dặn dưới hàng ô; bảng chữ có tỉ lệ.</summary>
        void GemFuse(RectTransform area, SmithGeo g)
        {
            SmithBench b = _smith;
            Image panel = Panel(area, "Fuse", GemUi.Fuse.Panel);
            Transform p = panel.transform;
            const float slot = GemUi.Fuse.Slot;
            List<SmithPlaced> stones = b.Grid.FindAll(x => x.Role == SmithRole.Stone);
            for (int i = 0; i < GemSpec.FuseSlots; i++)
            {
                SmithPlaced placed = i < stones.Count ? stones[i] : null;
                bool plus = i == stones.Count; // ô trống đầu tiên: "+" mở bảng chọn bảo thạch
                Image cell = SmithSlot(p, "Cell " + i, placed?.Item, GemUi.Fuse.Left + GemUi.Fuse.SlotStep * i, GemUi.Fuse.Top, slot,
                    placed != null ? () => SmithPlacedInfo(placed) : plus ? () => OpenPicker(SmithPick.Any) : (Action)null);
                if (plus) PickerPlus(cell.transform, slot);
                if (placed != null && Striking) SmithFxView.Attach((RectTransform)p, cell.rectTransform, slot, _fx.Shot, _fx.Start, strikes: stones.Count);
            }
            Arrow((RectTransform)p, new Rect(GemUi.Fuse.ArrowX, GemUi.Fuse.Top + GemUi.Fuse.ArrowDy, Spec.Upgrade.Arrow.width, Spec.Upgrade.Arrow.height));
            SmithPlaced got = b.Grid.Find(x => x.Role == SmithRole.Received);
            ItemStack result = got?.Item ?? b.FuseResult;
            Image made = SmithSlot(p, "Result", result, GemUi.Fuse.ResultX, GemUi.Fuse.Top, slot, result != null ? () => SmithInfo(result, null) : (Action)null);
            if (!Striking) SmithFxView.Attach((RectTransform)p, made.rectTransform, slot, _fx.Shot, _fx.Start);
            UiKit.Txt(p, "Hint", SmithSpec.Gem.FuseHint, TextStyle.Body(GemUi.Fuse.HintSize, Muted, TextAnchor.UpperCenter).Wrapped(), 0, GemUi.Fuse.HintTop,
                GemUi.Fuse.Panel.width, GemUi.Fuse.HintH).raycastTarget = false;
        }
    }
}
