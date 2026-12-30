using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Open;
using Games.Core.Smith;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActionSpec = Games.Core.Items.ItemActionSpec;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class ItemInfoWindow : HudWindowBase
    {
        public ItemInfoWindow(HudWindows host) : base(host) { }

        /// <summary>Tên bảng chi tiết món trong cửa sổ đang mở (<see cref="HudWindows.DetailShell"/>).</summary>
        internal const string PopupName = "ItemInfo";

        /// <summary>
        /// Hiệu ứng ở ảnh món của bảng (món vừa chế, <see cref="CraftWindow"/>): chỉ vẽ khi bảng mở đúng món đó, vẽ tiếp khi bảng dựng lại lúc
        /// server trả GearBonus. Hết giờ thì tự thôi.
        /// </summary>
        internal (ItemStack item, SmithFxShot shot, float start) Fx;

        /// <summary>Ô của bảng đang mở còn giữ món có hạn đang đếm; bảng không gắn với ô nào của mình thì luôn đúng.</summary>
        internal static bool StillCounting(ItemState items, int wornKind, int bagSlot, StashState stash = null, int stashSlot = -1)
        {
            if (wornKind < 0 && bagSlot < 0 && stashSlot < 0) return true;
            ItemStack now = wornKind >= 0 ? items.Equipped[wornKind] : bagSlot < 0 ? stash?.At(stashSlot) : bagSlot < items.Bag.Count ? items.Bag[bagSlot] : null;
            return now != null && now.Term.Kind == CostumeTermKind.Until;
        }

        /// <param name="bonus">GearBonus của server (Online); null thì Online hỏi server rồi dựng lại popup khi có trả lời.</param>
        /// <param name="owner">Món của người chơi khác (bảng Thông tin): cấp, giới tính, hệ, đồ mặc của người đó thay cho của mình.</param>
        /// <param name="stashSlot">Món trong Kho đồ: ô của nó (−1: không phải).</param>
        public void Open(ItemStack it, int wornKind, int bagSlot, List<(string label, Action act)> custom = null, GearBonusRow bonus = null,
            SocialState.PlayerSheet owner = null, int stashSlot = -1)
        {
            if (CurrentRoot == null || it == null) return;
            HudState s = Hud.State;
            CharacterRecord c = owner != null ? owner.Look : Hud.Character;
            ItemDef d = Items.Get(it.ItemId) ?? new ItemDef { id = it.ItemId, name = L.F("item.info.unknown_name", ("id", it.ItemId)) };

            float ih = InfoSpec.IH;
            (GameObject popup, RectTransform f, RectTransform b, float w) = Host.DetailShell(PopupName, ih);
            // Bảng mở giữa màn: toast đang hiện (như "Bạn vừa nhận được …" sau Chế tạo) xuống sát đáy để không đè tên món.
            UiKit.LowerToasts(popup.transform);
            float iw = w - InfoSpec.FrameW;
            const float left = InfoSpec.Left, nameTop = InfoSpec.NameTop, nameH = InfoSpec.NameH, step = InfoSpec.Step;
            float width = iw - InfoSpec.Inset;

            UiKit.Img(b, "IconFrame", InfoSpec.IconFrame, (iw - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, InfoSpec.IconSize);
            Image icon = ItemSlot(b, "Icon", it, (iw - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, null);
            if (ReferenceEquals(Fx.item, it)) SmithFxView.Attach(b, icon.rectTransform, InfoSpec.IconSize, Fx.shot, Fx.start);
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
            string title = GemSpec.Title(it.ItemId, it.Named.Length > 0 ? it.Named : d.name, it.Plus);
            UiKit.Txt(b, "Name", title, TextStyle.Body(InfoSpec.NameSize, quality ? QualityOf(it.Quality) : Ink, TextAnchor.MiddleLeft), nx, nameTop, iw - nx - left, nameH);
            Image sep = UiKit.Image("Line", b, SqbPale);
            sep.raycastTarget = false;
            UiKit.Put(sep.rectTransform, left, nameTop + nameH + InfoSpec.SepGap, width, InfoSpec.SepH);

            const float lineH = InfoSpec.LineH;
            float cy = nameTop + nameH + InfoSpec.LineGap + step / 2;
            Text Line(string name, string text, Color color)
            {
                Text t = UiKit.Txt(b, name, text, TextStyle.Body(InfoSpec.LineSize, color, TextAnchor.MiddleLeft), left, cy - lineH / 2, iw - left * 2, lineH);
                cy += step;
                return t;
            }
            if (quality)
            {
                string label = L.T("item.info.quality");
                Text t = UiKit.Txt(b, "Quality", label, TextStyle.Body(InfoSpec.LineSize, TextInk, TextAnchor.MiddleLeft), left, cy - lineH / 2, InfoSpec.QualityW, lineH);
                UiKit.Txt(b, "QualityName", ItemSpec.Quality.Names[(int)it.Quality], TextStyle.Body(InfoSpec.LineSize, QualityOf(it.Quality), TextAnchor.MiddleLeft), left + TextWidth(t), cy - lineH / 2, InfoSpec.QualityW, lineH);
                cy += step;
            }
            Line("Level", L.F("item.info.level", ("level", d.level)), c != null && c.level < d.level ? GdxRed : TextInk);
            int maxDurability = it.MaxDurabilityOf(d);
            if (maxDurability >= 1)
                Line("Durability", L.F("item.info.durability", ("now", it.Durability), ("max", maxDurability)), it.Durability * 100 / maxDurability < InfoSpec.RepairWarnPercent ? GdxRed : TextInk);
            if (it.Term.Limited)
            {
                Text term = Line("Term", it.Term.Line(GameClock.UtcNowMs), it.Term.Ended ? GdxRed : AmberInk);
                if (it.Term.Kind == CostumeTermKind.Until)
                    term.gameObject.AddComponent<HudTicks>().step = () =>
                    {
                        // Server báo hết hạn và cất món về túi lúc bảng đang mở: nút của bảng trỏ vào ô cũ nên đóng bảng.
                        if (StillCounting(s.Items, wornKind, bagSlot, s.Stash, stashSlot)) term.text = it.Term.Line(GameClock.UtcNowMs);
                        else if (popup != null) UnityEngine.Object.Destroy(popup);
                    };
            }
            // Chỉ món của mình: server không gửi hạn cải trang của người khác, của món trên chợ, trong thư.
            else if (s.Items.CostumeToggle && owner == null && (wornKind >= 0 || bagSlot >= 0 || stashSlot >= 0) && d.type == CostumeSpec.ItemType) Line("Term", L.T("item.info.term_forever"), SqbTeal);
            // Chỉ số trước (quan trọng nhất), rồi sao và bảo thạch chung một dòng. Số là tổng (đã gồm đá và sao); món có đá hay sao thì
            // ghi tiếp "(của món +đá +sao)" mỗi phần một màu chữ, để biết đục lỗ khảm đá và nâng sao thêm được bao nhiêu.
            foreach (KeyValuePair<int, int> st in it.Stats)
            {
                (long own, long gem, long starPart) = GemSpec.Split(it, st.Key, st.Value);
                float y = cy - lineH / 2;
                Text t = Line("Stat", Items.StatText(st.Key, st.Value), StatInk);
                if (gem > 0 || starPart > 0) StatParts(b, own, gem, starPart, Items.StatUnit(st.Key), left + TextWidth(t) + HudGemSpec.Info.PartGap, y, lineH);
            }
            // Đá rời: bản ghi không có dòng chỉ số, chỉ số đá cấp này lấy ở GemRules của server (admin sửa).
            (int gemStat, long gemValue) = it.Stats.Count == 0 && GemSpec.IsGem(it.ItemId) ? GemSpec.Rules.StatOf(GemSpec.KindOf(it.ItemId), it.Plus) : (0, 0L);
            if (gemStat > 0) Line("Stat", Items.StatText(gemStat, (int)Math.Min(gemValue, int.MaxValue)), StatInk);
            if (it.Stars > 0 || it.Holes > 0) cy = StarGemLine(b, it, left, cy, iw);
            List<SetLine> sets = bonus != null ? ItemSets.FromBonus(bonus) : ItemSets.Lines(it, owner != null ? owner.Equipped : s.Items.Equipped, c?.element ?? 0, s.Items.GearSets, Items);
            foreach (SetLine set in sets) Line("Set", set.Text, set.Active ? SqbTeal : SqbGray);
            if (d.description.Length > 0)
            {
                Text desc = UiKit.Txt(b, "Desc", d.description, TextStyle.Body(InfoSpec.LineSize, TextInk, TextAnchor.UpperLeft).Wrapped(), left, cy - lineH / 2, iw - left * 2,
                    InfoSpec.DescH);
                cy += step * Mathf.Max(1, Mathf.CeilToInt(desc.preferredHeight / HudStageSpec.Scale / lineH));
            }
            int myGender = c != null && c.appearance != null && c.appearance.gender == 1 ? 1 : 0;
            if (d.gender <= 1 && d.gender != myGender) Line("Gender", d.gender == 0 ? L.T("item.info.gender_male") : L.T("item.info.gender_female"), GdxRed);
            // "Cần N búa để sửa chữa" chỉ khi món đã mòn; món không sửa được thì luôn báo.
            if (maxDurability > 0 && (d.hammers < 1 || it.Durability < maxDurability)) Line("Repair", ItemSlotRules.RepairLine(d.hammers), GdxRed);
            ScrollBody(b, cy, ih);

            void Done(string msg)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup);
                Hud.OpenSelf(0);
                Hud.LookChanged();
                HudToast(msg);
            }

            void Ask(string text, Action yes, string ok = null, string no = null) =>
                UiKit.Ask(CurrentRoot, text, yes, null, ok ?? ActionSpec.ConfirmYes, no ?? ActionSpec.ConfirmNo);

            void Repair()
            {
                if (UiLoading.Active) return;
                UiLoading wait = UiKit.Loading(CurrentRoot, ActionSpec.Repairing);
                wait.CloseAfter = ActionSpec.RepairWaitSeconds;
                string msg = wornKind >= 0 ? Hud.WorldSource?.Repair(s, wornKind) : Hud.WorldSource?.RepairBag(s, bagSlot);
                wait.Close();
                Done(msg);
            }

            // docs/remake/client-server-plan.md bước 6: Online thì hộp chờ com.g.e.sqjk(sqjp) tới khi server trả lời (com.g.l.sqa.b).
            void SendOpen() => SendOpenMany(1);

            // Hộp chọn số mở lâu: túi đổi giữa chừng (nhặt đồ, server gửi lại túi) mà ô đó không còn món này thì không gửi, kẻo dùng / mở nhầm món khác.
            bool StillInSlot() => bagSlot >= 0 && bagSlot < s.Items.Bag.Count && s.Items.Bag[bagSlot] is ItemStack now && now.ItemId == it.ItemId;

            void SendOpenMany(int count)
            {
                if (count > 1 && !StillInSlot())
                {
                    Done(ActionSpec.SlotChanged);
                    return;
                }
                Done(Hud.WorldSource?.Open(s, bagSlot, count));
                if (Hud.WorldSource is IWorldDataSource source && source.OpenWaiting)
                    UiTimedWait.Show(Host.HudRoot, () => !source.OpenWaiting, () => HudToast(TimedWaitSpec.TimeoutText));
            }

            void OpenItem()
            {
                if (s.Items.Choosers.ContainsKey(it.ItemId))
                {
                    Host.ChooseGear(bagSlot);
                    return;
                }
                if (s.Items.Pickers.ContainsKey(it.ItemId))
                {
                    Host.PickItem(bagSlot);
                    return;
                }
                bool listed = s.Items.OpenFees.TryGetValue(it.ItemId, out ItemState.OpenFee fee);
                int amount = listed ? fee.Fee : -1, currency = listed ? fee.Currency : -1;
                int check = ItemSlotRules.OpenCheck(amount, currency, s.Money.Xu);
                // Bản làm lại: có từ 2 món cùng mã và đủ phí cho từ 2 món thì hộp chọn số món thay cho câu hỏi "Đập 1 …".
                int have = 0;
                foreach (ItemStack b in s.Items.Bag)
                    if (b != null && b.ItemId == it.ItemId) have += b.Quantity;
                int max = OpenBatch.Max(have, amount, currency, s.Money.Xu);
                if ((check == ActionSpec.OpenFee.Enough || check == ActionSpec.OpenFee.Free) && max > 1)
                {
                    Host.Quantity.Open(d.name, have, max, amount, currency, SendOpenMany);
                    return;
                }
                switch (check)
                {
                    case ActionSpec.OpenFee.Enough:
                        Ask(ItemSlotRules.OpenAsk(d.name, amount), SendOpen,
                            ActionSpec.OpenFee.Yes, ActionSpec.OpenFee.No);
                        break;
                    case ActionSpec.OpenFee.NoXu when s.TopUp.Enabled:
                        Ask(ActionSpec.OpenFee.NoXuText, Host.TopUp, ActionSpec.OpenFee.Yes, ActionSpec.OpenFee.No);
                        break;
                    case ActionSpec.OpenFee.NoXu:
                        UiKit.Notice(CurrentRoot, ActionSpec.OpenFee.NoXuNoTopUpText);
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
                        // Chồng món cộng dồn được (x2 EXP, Bình Kinh Nghiệm...) có từ 2 cái: hỏi số món, dùng một gói UseMany.
                        if (Hud.WorldSource is IWorldDataSource src && src.CanUseMany && ItemSlotRules.UsesMany(d.type, it.Quantity))
                            Host.Quantity.Use(d.name, it.Quantity, n => Done(!StillInSlot() ? ActionSpec.SlotChanged : n > 1 ? src.UseMany(s, bagSlot, n) : src.Use(s, bagSlot)));
                        else Done(Hud.WorldSource?.Use(s, bagSlot));
                        break;
                    case ItemAction.Equip:
                        if (ItemSlotRules.BindAsk(d.name, !it.Locked) is string bind) Ask(bind, () => Done(Hud.WorldSource?.Equip(s, c, bagSlot)));
                        else Done(Hud.WorldSource?.Equip(s, c, bagSlot));
                        break;
                    case ItemAction.Unequip:
                        Done(Hud.WorldSource?.Unequip(s, c, wornKind));
                        break;
                    case ItemAction.Repair:
                        Ask(ItemSlotRules.RepairAsk(d.name, d.hammers), Repair);
                        break;
                    case ItemAction.Drop:
                        Ask(SmithSpec.Gem.WarnLoss(ItemSlotRules.DropAsk(d.name), GemSpec.HasGemsOrStars(it)), () => Done(Hud.WorldSource?.Drop(s, bagSlot)));
                        break;
                    default:
                        OpenItem();
                        break;
                }
            }

            var buttons = new List<(string label, Action act)>();
            if (wornKind >= 0 || bagSlot >= 0)
                foreach (ItemAction a in ItemSlotRules.Actions(d.type, wornKind >= 0, ItemSlotRules.CanRepair(it.Durability, maxDurability, d.hammers), it.Term.Ended))
                    buttons.Add((ItemSlotRules.Label(a), () => Act(a)));
            if (custom != null) buttons = custom;
            ButtonRow(f, w, InfoSpec.IY + ih + InfoSpec.ButtonsTop, buttons);
            AskBonus(popup, it, d, wornKind, bagSlot, stashSlot, custom, bonus);
        }

        /// <summary>
        /// Sao và bảo thạch gọn trong một dòng dưới các dòng chỉ số (chỉ số là phần quan trọng, phải thấy không cần cuộn):
        /// "★ 6/10", rồi "Bảo thạch:" và ảnh từng lỗ (viên đá có số cấp ở góc, lỗ trống là vòng: số ảnh là số lỗ, nên không ghi thêm
        /// "n/lỗ"; 10 sao + 6 lỗ vừa một dòng ở khung ngang). Không đủ chỗ thì phần bảo thạch
        /// xuống dòng. Chạm một ô hiện tên viên đá và chỉ số nó cộng (hay "Lỗ trống"), chạm sao hiện % sao cộng, bằng thông báo. Trả về
        /// tâm dòng kế tiếp.
        /// </summary>
        float StarGemLine(RectTransform b, ItemStack it, float left, float cy, float iw)
        {
            const float row = HudGemSpec.Info.Row, star = HudGemSpec.Info.Star, icon = HudGemSpec.Info.Icon;
            float right = iw - left, top = cy - InfoSpec.Step / 2, x = left;
            Text Label(string name, string text, Color color, float size = InfoSpec.LineSize)
            {
                Text t = UiKit.Txt(b, name, text, TextStyle.Body(size, color, TextAnchor.MiddleLeft), 0, 0, right - left, row);
                t.raycastTarget = false;
                return t;
            }
            if (it.Stars > 0)
            {
                string said = L.F("item.info.stars_toast", ("n", it.Stars), ("pct", GemSpec.Rules.StarPercent(it.Stars)));
                UiKit.Click(UiKit.Img(b, "Star", HudGemSpec.StarOn, x, top + (row - star) / 2, star, star), () => HudToast(said));
                x += star + HudGemSpec.Info.StarGap;
                Text stars = Label("Stars", L.F("item.info.stars", ("n", it.Stars), ("max", GemSpec.Rules.StarCap)), AmberInk, HudGemSpec.Info.StarText);
                float w = TextWidth(stars);
                UiKit.Put(stars.rectTransform, x, top, w + HudGemSpec.Info.LabelSlack, row);
                UiKit.Click(stars, () => HudToast(said));
                x += w + HudGemSpec.Info.GroupGap;
            }
            if (it.Holes > 0)
            {
                Text gems = Label("Gems", L.T("item.info.gems"), Ink);
                float w = TextWidth(gems), need = w + HudGemSpec.Info.IconGap + it.Holes * HudGemSpec.Info.IconStep;
                if (x > left && x + need > right)
                {
                    cy += row;
                    (top, x) = (cy - InfoSpec.Step / 2, left);
                }
                UiKit.Put(gems.rectTransform, x, top, w + HudGemSpec.Info.LabelSlack, row);
                x += w + HudGemSpec.Info.IconGap;
                for (int i = 0; i < it.Holes; i++, x += HudGemSpec.Info.IconStep)
                {
                    GemSocket g = GemSpec.At(it, i);
                    string name = g.Filled ? GemToast(g) : L.T("item.info.gem_empty");
                    float y = top + (row - icon) / 2;
                    if (g.Filled) ItemSlot(b, "GemIcon " + i, SmithWindow.GemIcon(g, it.Locked), x, y, icon, () => HudToast(name));
                    else UiKit.Click(UiKit.Img(b, "GemIcon " + i, HudGemSpec.HoleOpen, x, y, icon, icon), () => HudToast(name));
                }
            }
            return cy + row;
        }

        /// <summary>
        /// Phần tách của một dòng chỉ số, bắt đầu ở <paramref name="x"/>, chỉ bằng màu chữ: "(" + của món (xám) + " +đá" (xanh) + " +sao" (cam)
        /// + ")", mỗi số kèm đơn vị của chỉ số ("%" với chí mạng). Phần nào bằng 0 thì bỏ, kể cả phần của món (món gốc không có chỉ số
        /// này, chỉ đá cộng vào: "(+1%)").
        /// </summary>
        void StatParts(RectTransform b, long own, long gem, long star, string unit, float x, float y, float h)
        {
            bool first = true;
            void Add(string name, long n, Color color)
            {
                Part(name, L.F(first ? "item.info.part_first" : "item.info.part_add", ("n", n), ("unit", unit)), color);
                first = false;
            }
            void Part(string name, string text, Color color)
            {
                Text t = UiKit.Txt(b, name, text, TextStyle.Body(InfoSpec.LineSize, color, TextAnchor.MiddleLeft), x, y, HudGemSpec.Info.PartTextW, h);
                t.raycastTarget = false;
                float w = TextWidth(t) + HudGemSpec.Info.LabelSlack;
                UiKit.Put(t.rectTransform, x, y, w, h);
                x += w;
            }
            if (own > 0)
            {
                Part("PartOwn", L.F("item.info.part_own", ("n", own), ("unit", unit)), SqbGray);
                first = false;
            }
            else Part("PartOpen", L.T("item.info.part_open"), SqbGray);
            if (gem > 0) Add("PartGem", gem, SqbTeal);
            if (star > 0) Add("PartStar", star, AmberInk);
            Part("PartEnd", L.T("item.info.part_end"), SqbGray);
        }

        /// <summary>"Bảo Thạch Tấn Công cấp 3: + 6 sức tấn công" (chỉ số theo GemRules của server; bảng không có thì chỉ tên).</summary>
        string GemToast(GemSocket g)
        {
            string title = L.F("item.info.gem_title", ("name", Items.Get(GemSpec.ItemOf(g.Kind))?.name ?? GemSpec.KindName(g.Kind)), ("level", g.Level));
            (int stat, long value) = GemSpec.Rules.StatOf(g.Kind, g.Level);
            return stat > 0 ? L.F("item.info.gem_toast", ("gem", title), ("stat", Items.StatText(stat, (int)Math.Min(value, int.MaxValue)))) : title;
        }

        /// <summary>
        /// Online: hỏi server thưởng đúng hệ, bộ cùng hệ của món đang mặc, trong túi hay trong Kho đồ (ItemDetail → GearBonus,
        /// game-server/docs/rules/items.md#thưởng-đúng-hệ-và-bộ-cùng-hệ); có dòng để vẽ thì dựng lại popup với các dòng đó.
        /// Popup đã đóng thì bỏ qua trả lời.
        /// </summary>
        void AskBonus(GameObject popup, ItemStack it, ItemDef d, int wornKind, int bagSlot, int stashSlot, List<(string label, Action act)> custom, GearBonusRow bonus)
        {
            DropBonus(); // một bảng Chi tiết món một lúc: câu hỏi của bảng trước không cần nữa
            if (bonus != null || ItemCatalog.EquipKind(d.type) < 0 || !(Hud.WorldSource is IWorldDataSource source)) return;
            if (!source.AskBonus(wornKind, bagSlot, stashSlot, out int place, out int slot)) return;
            Action<GearBonusRow> arrived = null;
            arrived = row =>
            {
                if (popup == null)
                {
                    DropBonus();
                    return;
                }
                if (row.Place != place || row.Slot != slot) return;
                DropBonus();
                if (ItemSets.FromBonus(row).Count == 0) return;
                UnityEngine.Object.Destroy(popup);
                Open(it, wornKind, bagSlot, custom, row, stashSlot: stashSlot);
            };
            source.BonusArrived += arrived;
            (_bonusSource, _bonusArrived) = (source, arrived);
        }

        IWorldDataSource _bonusSource;
        Action<GearBonusRow> _bonusArrived;

        /// <summary>Gỡ nghe trả lời GearBonus của bảng đang chờ (bảng mới mở, gốc cửa sổ đóng, HUD bị huỷ).</summary>
        internal void DropBonus()
        {
            if (_bonusSource != null) _bonusSource.BonusArrived -= _bonusArrived;
            (_bonusSource, _bonusArrived) = (null, null);
        }
    }
}
