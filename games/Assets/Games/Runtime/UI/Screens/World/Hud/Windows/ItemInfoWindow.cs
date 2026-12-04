using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActionSpec = Games.Core.Items.ItemActionSpec;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        /// <param name="bonus">GearBonus của server (Online); null thì Online hỏi server rồi dựng lại popup khi có trả lời.</param>
        public void ItemInfo(ItemStack it, int wornKind, int bagSlot, List<(string label, Action act)> custom = null, GearBonusRow bonus = null)
        {
            if (_current == null || it == null) return;
            HudState s = _hud.State;
            CharacterRecord c = _hud.Character;
            ItemDef d = Items.Get(it.ItemId) ?? new ItemDef { id = it.ItemId, name = L.F("item.info.unknown_name", ("id", it.ItemId)) };

            float ih = InfoSpec.IH;
            (GameObject popup, RectTransform f, RectTransform b, float w) = DetailShell("ItemInfo", ih);
            float iw = w - InfoSpec.FrameW;
            const float left = InfoSpec.Left, nameTop = InfoSpec.NameTop, nameH = InfoSpec.NameH, step = InfoSpec.Step;
            float width = iw - InfoSpec.Inset;

            UiKit.Img(b, "IconFrame", InfoSpec.IconFrame, (iw - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, InfoSpec.IconSize);
            ItemSlot(b, "Icon", it, (iw - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, null);
            float nx = left;
            int element = ItemSlotRules.Element(it.Element, d.elementBits);
            if (element >= 1)
            {
                int ei = ItemSlotRules.ElementCell(element);
                Image el = UiKit.Img(b, "Element", HudCommonSpec.Elements, left, nameTop + InfoSpec.ElementDy, InfoSpec.ElementSize, InfoSpec.ElementSize);
                if (HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, ei) is Sprite cell) el.sprite = cell;
                nx = InfoSpec.ElementNameX;
            }
            bool quality = ItemSlotRules.HasQuality(d.type, it.Quality);
            string title = ItemSlotRules.Title(d.name, it.Plus);
            UiKit.Txt(b, "Name", title, TextStyle.Body(InfoSpec.NameSize, quality ? QualityOf(it.Quality) : Ink, TextAnchor.MiddleLeft), nx, nameTop, iw - nx - left, nameH);
            Image sep = UiKit.Image("Line", b, SqbPale);
            sep.raycastTarget = false;
            UiKit.Put(sep.rectTransform, left, nameTop + nameH + InfoSpec.SepGap, width, InfoSpec.SepH);

            const float lineH = InfoSpec.LineH;
            float cy = nameTop + nameH + InfoSpec.LineGap + step / 2;
            void Line(string name, string text, Color color)
            {
                UiKit.Txt(b, name, text, TextStyle.Body(InfoSpec.LineSize, color, TextAnchor.MiddleLeft), left, cy - lineH / 2, iw - left * 2, lineH);
                cy += step;
            }
            if (quality)
            {
                string label = L.T("item.info.quality");
                Text t = UiKit.Txt(b, "Quality", label, TextStyle.Body(InfoSpec.LineSize, TextInk, TextAnchor.MiddleLeft), left, cy - lineH / 2, InfoSpec.QualityW, lineH);
                UiKit.Txt(b, "QualityName", ItemSpec.Quality.Names[(int)it.Quality], TextStyle.Body(InfoSpec.LineSize, QualityOf(it.Quality), TextAnchor.MiddleLeft), left + t.preferredWidth / HudStageSpec.Scale, cy - lineH / 2, InfoSpec.QualityW, lineH);
                cy += step;
            }
            Line("Level", L.F("item.info.level", ("level", d.level)), c != null && c.level < d.level ? GdxRed : TextInk);
            int maxDurability = it.MaxDurabilityOf(d);
            if (maxDurability >= 1)
                Line("Durability", L.F("item.info.durability", ("now", it.Durability), ("max", maxDurability)), it.Durability * 100 / maxDurability < InfoSpec.RepairWarnPercent ? GdxRed : TextInk);
            foreach (KeyValuePair<int, int> st in it.Stats) Line("Stat", Items.StatText(st.Key, st.Value), StatInk);
            List<SetLine> sets = bonus != null ? ItemSets.FromBonus(bonus) : ItemSets.Lines(it, s.Equipped, c?.element ?? 0, s.GearSets, Items);
            foreach (SetLine set in sets) Line("Set", set.Text, set.Active ? SqbTeal : SqbGray);
            if (d.description.Length > 0)
            {
                Text desc = UiKit.Txt(b, "Desc", d.description, TextStyle.Body(InfoSpec.LineSize, TextInk, TextAnchor.UpperLeft).Wrapped(), left, cy - lineH / 2, iw - left * 2,
                    InfoSpec.DescH);
                cy += step * Mathf.Max(1, Mathf.CeilToInt(desc.preferredHeight / HudStageSpec.Scale / lineH));
            }
            int myGender = c != null && c.appearance != null && c.appearance.gender == 1 ? 1 : 0;
            if (d.gender <= 1 && d.gender != myGender) Line("Gender", d.gender == 0 ? L.T("item.info.gender_male") : L.T("item.info.gender_female"), GdxRed);
            if (maxDurability > 0) Line("Repair", ItemSlotRules.RepairLine(d.hammers), GdxRed);
            ScrollBody(b, cy, ih);

            void Done(string msg)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup);
                _hud.OpenSelf(0);
                _hud.LookChanged();
                HudToast(msg);
            }

            void Ask(string text, Action yes, string ok = null, string no = null) =>
                UiKit.Ask(_current.transform, text, yes, null, ok ?? ActionSpec.ConfirmYes, no ?? ActionSpec.ConfirmNo);

            void Repair()
            {
                if (UiLoading.Active) return;
                UiLoading wait = UiKit.Loading(_current.transform, ActionSpec.Repairing);
                wait.CloseAfter = ActionSpec.RepairWaitSeconds;
                string msg = wornKind >= 0 ? _hud.WorldSource?.Repair(s, wornKind) : _hud.WorldSource?.RepairBag(s, bagSlot);
                wait.Close();
                Done(msg);
            }

            // docs/remake/client-server-plan.md bước 6: Online thì hộp chờ com.g.e.sqjk(sqjp) tới khi server trả lời (com.g.l.sqa.b).
            void SendOpen()
            {
                Done(_hud.WorldSource?.Open(s, bagSlot));
                if (_hud.WorldSource is RemoteWorldSource remote && remote.OpenWaiting)
                    UiTimedWait.Show(_hudRoot, () => !remote.OpenWaiting, () => HudToast(TimedWaitSpec.TimeoutText));
            }

            void OpenItem()
            {
                bool listed = s.OpenFees.TryGetValue(it.ItemId, out HudState.OpenFee fee);
                int amount = listed ? fee.Fee : -1, currency = listed ? fee.Currency : -1;
                switch (ItemSlotRules.OpenCheck(amount, currency, s.Xu, s.XuLock))
                {
                    case ActionSpec.OpenFee.Enough:
                        Ask(ItemSlotRules.OpenAsk(d.name, amount, currency), SendOpen,
                            ActionSpec.OpenFee.Yes, ActionSpec.OpenFee.No);
                        break;
                    case ActionSpec.OpenFee.NoXuLock:
                        UiKit.Notice(_current.transform, ActionSpec.Open, ActionSpec.OpenFee.NoXuLockText);
                        break;
                    case ActionSpec.OpenFee.NoXu when s.TopUpEnabled:
                        Ask(ActionSpec.OpenFee.NoXuText, TopUp, ActionSpec.OpenFee.Yes, ActionSpec.OpenFee.No);
                        break;
                    case ActionSpec.OpenFee.NoXu:
                        UiKit.Notice(_current.transform, ActionSpec.Open, ActionSpec.OpenFee.NoXuNoTopUpText);
                        break;
                    default:
                        SendOpen();
                        break;
                }
            }

            void Act(ItemAction a)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup);
                switch (a)
                {
                    case ItemAction.Use:
                        Done(_hud.WorldSource?.Use(s, bagSlot));
                        break;
                    case ItemAction.Equip:
                        if (ItemSlotRules.BindAsk(d.name, !it.Locked) is string bind) Ask(bind, () => Done(_hud.WorldSource?.Equip(s, c, bagSlot)));
                        else Done(_hud.WorldSource?.Equip(s, c, bagSlot));
                        break;
                    case ItemAction.Unequip:
                        Done(_hud.WorldSource?.Unequip(s, c, wornKind));
                        break;
                    case ItemAction.Repair:
                        Ask(ItemSlotRules.RepairAsk(d.name, d.hammers), Repair);
                        break;
                    case ItemAction.Drop:
                        Ask(ItemSlotRules.DropAsk(d.name), () => Done(_hud.WorldSource?.Drop(s, bagSlot)));
                        break;
                    default:
                        OpenItem();
                        break;
                }
            }

            var buttons = new List<(string label, Action act)>();
            if (wornKind >= 0 || bagSlot >= 0)
                foreach (ItemAction a in ItemSlotRules.Actions(d.type, wornKind >= 0, ItemSlotRules.CanRepair(it.Durability, maxDurability, d.hammers)))
                    buttons.Add((ItemSlotRules.Label(a), () => Act(a)));
            if (custom != null) buttons = custom;
            ButtonRow(f, w, InfoSpec.IY + ih + InfoSpec.ButtonsTop, buttons);
            AskBonus(popup, it, d, wornKind, bagSlot, custom, bonus);
        }

        /// <summary>
        /// Online: hỏi server thưởng đúng hệ, bộ cùng hệ của món đang mặc hay trong túi (ItemDetail → GearBonus,
        /// game-server/docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ); có dòng để vẽ thì dựng lại popup với các dòng đó.
        /// Popup đã đóng thì bỏ qua trả lời.
        /// </summary>
        void AskBonus(GameObject popup, ItemStack it, ItemDef d, int wornKind, int bagSlot, List<(string label, Action act)> custom, GearBonusRow bonus)
        {
            if (bonus != null || ItemCatalog.EquipKind(d.type) < 0 || !(_hud.WorldSource is RemoteWorldSource remote)) return;
            if (!remote.AskBonus(wornKind, bagSlot, out int place, out int slot)) return;
            Action<GearBonusRow> arrived = null;
            arrived = row =>
            {
                if (popup == null)
                {
                    remote.BonusArrived -= arrived;
                    return;
                }
                if (row.Place != place || row.Slot != slot) return;
                remote.BonusArrived -= arrived;
                if (ItemSets.FromBonus(row).Count == 0) return;
                UnityEngine.Object.Destroy(popup);
                ItemInfo(it, wornKind, bagSlot, custom, row);
            };
            remote.BonusArrived += arrived;
        }

        internal static float DetailWidth(bool phone, int stageWidth) =>
            phone ? Mathf.Min(InfoSpec.IW, (int)(stageWidth * InfoSpec.PhoneWidthShare)) : InfoSpec.IW;

        (GameObject popup, RectTransform frame, RectTransform inner, float w) DetailShell(string name, float ih)
        {
            Transform old = _current.transform.Find(name);
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image(name, _current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            UiKit.Click(block, () => ClosePopup(popup)).transition = Selectable.Transition.None;
            float iw = DetailWidth(Application.isMobilePlatform, StageSize.Current().w);
            float w = iw + InfoSpec.FrameW, h = ih + InfoSpec.FrameH;
            float x = (HudStageSpec.Width - w) / 2, y = (InfoSpec.AreaH - h) / 2;
            Image frame = UiKit.Nine(block.transform, "Frame", HudFrameSpec.Panel.Plain, InfoSpec.FrameSlice, x, y, w, h);
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                UiKit.PutPortrait(frame.rectTransform, Edge.TL, DetailPortraitBox(w, h, sw, sh));
            }
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            Image inner = UiKit.Nine(f, "Detail", HudFrameSpec.Panel.Key, InfoSpec.InnerSlice, InfoSpec.IX, InfoSpec.IY, iw, ih);
            Image close = UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, w - InfoSpec.CloseInset, InfoSpec.CloseY, InfoSpec.CloseSize, InfoSpec.CloseSize);
            UiKit.Click(close, () => ClosePopup(popup));
            return (popup, f, inner.rectTransform, w);
        }

        /// <summary>
        /// Bảng chi tiết khi dọc (<c>sqcl</c> 1.1.2, cũng là bảng chi tiết Chợ trời <c>com.g.a.sqb</c> và Cộng điểm <c>com.g.e.sqa</c>):
        /// <c>sqcl.a(FF)</c> 0x2a3a3ec / <c>sqa.a(FF)</c> 0x283571c gọi <c>sqat.a(Window, Stage, bảng)</c> 0x28f6634 → Dialog lấp stage,
        /// thu min(1, W/w, H/h) (= 1 với 400 ở 500), khung giữa phần trên hàng nút rỗng 6 (<see cref="HudPortraitDialogSpec"/>). Cỡ bảng không
        /// đổi theo hướng (<c>sqcl</c>, <c>com.g.a.sqe</c>, <c>sqb</c> không đọc <c>sqo.g</c>).
        /// </summary>
        internal static Rect DetailPortraitBox(float w, float h, int stageW, int stageH)
        {
            Rect box = HudPortraitDialogSpec.Box(w, h, stageW, stageH);
            return new Rect(box.x, box.y, w, h);
        }

        static void ButtonRow(RectTransform f, float w, float by, List<(string label, Action act)> buttons)
        {
            const float bh = InfoSpec.ButtonH, gap = InfoSpec.ButtonGap;
            var widths = new List<float>();
            foreach ((string label, Action act) bt in buttons)
            {
                Text probe = UiKit.Txt(f, "Probe", bt.label, TextStyle.Body(InfoSpec.ProbeSize, Color.white, TextAnchor.MiddleCenter), 0, 0, InfoSpec.ProbeBox, InfoSpec.ProbeBox);
                widths.Add(probe.preferredWidth / HudStageSpec.Scale + InfoSpec.ButtonPad);
                UnityEngine.Object.DestroyImmediate(probe.gameObject);
            }
            float total = gap * Mathf.Max(0, buttons.Count - 1);
            foreach (float buttonW in widths) total += buttonW;
            float bx = (w - total) / 2;
            for (int i = 0; i < buttons.Count; i++)
            {
                Image bg = UiKit.Nine(f, buttons[i].label, HudFrameSpec.Button.Blue, InfoSpec.ButtonSlice, bx, by, widths[i], bh);
                UiKit.Txt(bg.transform, "Label", buttons[i].label, TextStyle.Heading(InfoSpec.ButtonSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke)), 0, 0, widths[i], bh);
                UiKit.Click(bg, buttons[i].act);
                bx += widths[i] + gap;
            }
        }

        static void ScrollBody(RectTransform body, float contentH, float viewH)
        {
            RectTransform view = UiKit.Node("Scroll", body);
            UiKit.Stretch(view);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, Mathf.Max(viewH, contentH) * HudStageSpec.Scale);
            var kids = new List<Transform>();
            for (int i = 0; i < body.childCount; i++)
                if (body.GetChild(i) != view) kids.Add(body.GetChild(i));
            foreach (Transform t in kids) t.SetParent(content, false);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
        }
    }
}
