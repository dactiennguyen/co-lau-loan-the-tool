using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SelfSpec = Games.UI.Specs.HudSelfSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Self(int tab)
        {
            CharacterRecord c = _hud.Character;
            HudState s = _hud.State;
            RectTransform f = Dialog("Self", "Bản thân", SelfSpec.Box, SelfSpec.Grow);
            _selfTab = tab;
            _addPointStat = -1;

            Panel(f, "Left", SelfSpec.LeftPanel);
            int[] codes = CharacterOptionSpec.ElementIds;
            int element = c == null ? 0 : c.element == codes[0] ? 0 : c.element == codes[1] ? 1 : c.element == codes[2] ? 2 : 3;
            Image icon = Hu.Img(f, "Element", HudCommonSpec.Elements, SelfSpec.ElementRect);
            if (Hu.Art != null && Hu.Art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
            Label(f, "Name", c != null ? c.name : "", SelfSpec.NameSize, Ink, true, TextAnchor.MiddleLeft, SelfSpec.Name);
            Label(f, "Id", "ID: " + s.Id, SelfSpec.IdSize, Ink, true, TextAnchor.MiddleLeft, SelfSpec.Id);
            Image copy = Hu.Img(f, "Copy", HudCommonSpec.Copy, SelfSpec.CopyRect);
            Hu.Click(copy, () => { GUIUtility.systemCopyBuffer = s.Id.ToString(); UiKit.Toast(f, "Đã sao chép ID"); });
            WornItems(f, s);
            RectTransform stand = Hu.Node(f, "Character", SelfSpec.CharacterFoot);
            CharacterRig rig = null;
            if (c != null && CharacterSheets.Load() != null)
            {
                rig = new CharacterRig(stand, CharacterSheets.Load(), SelfSpec.CharacterScale * HudStageSpec.Scale) { FacingRight = true };
                rig.Show(c, _hud.Options);
            }
            StatBar(f, "Hp", SelfSpec.Bar.HpIcon, SelfSpec.Bar.HpIconSize, SelfSpec.Bar.HpFill, SelfSpec.Bar.HpY,
                s.MaxHp > 0 ? (float)s.Hp / s.MaxHp : 0, $"{s.Hp}/{s.MaxHp}");
            StatBar(f, "Exp", SelfSpec.Bar.ExpIcon, SelfSpec.Bar.ExpIconSize, HudCommonSpec.BarExp, SelfSpec.Bar.ExpY,
                s.ExpPercent / 100f, HudInfo.Percent(s.ExpPercent));
            StatBar(f, "Stamina", SelfSpec.Bar.StaminaIcon, SelfSpec.Bar.StaminaIconSize, SelfSpec.Bar.StaminaFill, SelfSpec.Bar.StaminaY,
                s.MaxStamina > 0 ? (float)s.Stamina / s.MaxStamina : 0, $"{s.Stamina}/{s.MaxStamina}");
            Image hide = Hu.Img(f, "HideHat", c != null && c.hideHat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off, SelfSpec.HideHat.Box);
            Label(f, "HideHatLabel", "Ẩn Nón", SelfSpec.HideHat.LabelSize, Ink, true, TextAnchor.MiddleLeft, SelfSpec.HideHat.Label);
            Hu.Click(hide, () =>
            {
                if (c == null) return;
                c.hideHat = !c.hideHat;
                Hu.SetSprite(hide, c.hideHat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
                rig?.Show(c, _hud.Options);
                _hud.LookChanged();
            });

            Money(f, "Xu", HudCommonSpec.Xu, SelfSpec.Money.XuX, SelfSpec.Money.XuW, s.Xu, true);
            Money(f, "XuLock", HudCommonSpec.XuLock, SelfSpec.Money.XuLockX, SelfSpec.Money.XuLockW, s.XuLock, true);
            Money(f, "Luong", HudCommonSpec.Gold, SelfSpec.Money.GoldX, SelfSpec.Money.GoldW, s.Luong, false);

            string[] names = { "Trang bị", "Chỉ số", "Kỹ năng" };
            var tabs = new Image[names.Length];
            var pages = new RectTransform[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                pages[i] = Hu.Node(f, names[i] + " Page", SelfSpec.Page);
                tabs[i] = Tab(f, names[i], i == tab, SelfSpec.TabX + SelfSpec.TabStep * i, SelfSpec.TabY, SelfSpec.TabW, SelfSpec.TabH, () =>
                {
                    _selfTab = k;
                    for (int j = 0; j < names.Length; j++) { SetTab(tabs[j], j == k); pages[j].gameObject.SetActive(j == k); }
                });
            }
            BagPage(pages[0], s);
            BagItems(pages[0], s);
            StatsPage(pages[1], s);
            SkillsPage(pages[2], s);
            for (int j = 0; j < names.Length; j++) pages[j].gameObject.SetActive(j == tab);
        }

        static void EquipSlot(RectTransform f, int kind, float x, float y)
        {
            Image slot = Hu.Img(f, "Equip " + kind, SelfSpec.Equip.Placeholders, x, y, SelfSpec.Equip.Size, SelfSpec.Equip.Size);
            if (Hu.Art != null && Hu.Art.Cell(SelfSpec.Equip.Placeholders, SelfSpec.Equip.PlaceholderCells, kind) is Sprite cell) slot.sprite = cell;
        }

        static void EmptySlot(Transform parent, string name, float x, float y, float size) => Hu.Img(parent, name, HudListSpec.SlotEmpty, x, y, size, size);

        static void StatBar(RectTransform f, string name, string iconKey, Vector2 iconSize, string fillKey, float y, float ratio, string text)
        {
            float iw = iconSize.x, ih = iconSize.y;
            const float x = SelfSpec.Bar.X, w = SelfSpec.Bar.W, h = SelfSpec.Bar.H;
            Hu.Img(f, name + " Icon", iconKey, SelfSpec.Bar.IconCenterX - iw / 2, y + SelfSpec.Bar.IconCenterDy - ih / 2, iw, ih);
            Hu.Img(f, name + " Trough", HudCommonSpec.Trough, x, y - SelfSpec.Bar.TroughRaise, w, SelfSpec.Bar.TroughH);
            Image fill = Hu.Img(f, name + " Fill", fillKey, x, y, w, h);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(ratio);
            Hu.Txt(f, name + " Text", text, SelfSpec.Bar.TextSize, Color.white, true, TextAnchor.MiddleCenter, x, y, w, h, Edge.TL, HudFontSpec.Outline, Color.black);
        }

        void Money(RectTransform f, string name, string iconKey, float x, float w, long value, bool plus)
        {
            const float y = SelfSpec.Money.Y, h = SelfSpec.Money.H;
            Hu.Nine(f, name, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, w, h);
            Vector2 size = iconKey.EndsWith(SelfSpec.Money.GoldSuffix) ? SelfSpec.Money.GoldIcon
                : iconKey.EndsWith(SelfSpec.Money.XuLockSuffix) ? SelfSpec.Money.XuLockIcon : SelfSpec.Money.XuIcon;
            size *= SelfSpec.Money.IconScale;
            Hu.Img(f, name + " Icon", iconKey, x + SelfSpec.Money.IconCenterDx - size.x / 2, SelfSpec.Money.IconCenterY - size.y / 2, size.x, size.y);
            Label(f, name + " Value", Dots(value), SelfSpec.Money.ValueSize, Color.black, false,
                TextAnchor.MiddleLeft, x + SelfSpec.Money.ValueDx, y, w - SelfSpec.Money.ValuePad, h);
            if (plus)
                Hu.Click(Hu.Img(f, name + " Plus", SelfSpec.Money.Plus, x + w - SelfSpec.Money.PlusInset, SelfSpec.Money.PlusY,
                    SelfSpec.Money.PlusSize, SelfSpec.Money.PlusSize), TopUp);
        }

        void WornItems(RectTransform f, HudState s)
        {
            for (int i = 0; i < SelfSpec.Equip.Left.Length; i++)
            {
                float y = SelfSpec.Equip.Top + SelfSpec.Equip.Step * i;
                WornItem(f, s, SelfSpec.Equip.Left[i], SelfSpec.Equip.LeftX, y);
                WornItem(f, s, SelfSpec.Equip.Right[i], SelfSpec.Equip.RightX, y);
            }
        }

        void WornItem(RectTransform f, HudState s, int kind, float x, float y)
        {
            ItemStack it = kind < s.Equipped.Length ? s.Equipped[kind] : null;
            if (it == null)
            {
                EquipSlot(f, kind, x, y);
                return;
            }
            EmptySlot(f, "Equip " + kind, x, y, SelfSpec.Equip.Size);
            bool title = kind == ItemCatalog.EquipKind(ItemActionSpec.TitleType);
            ItemSlot(f, "Worn " + kind, it, x, y, SelfSpec.Equip.Size, () => { if (title) Titles(); else ItemInfo(it, kind, -1); });
        }

        void BagPage(RectTransform page, HudState s)
        {
            Panel(page, "Bag", SelfSpec.PagePanel);
            RectTransform grid = Scroll(page, "BagGrid", SelfSpec.Bag.ViewX, SelfSpec.Bag.ViewY, SelfSpec.Bag.ViewW, SelfSpec.Bag.ViewH, out _);
            float x0 = SelfSpec.Bag.X - SelfSpec.Bag.ViewX, y0 = SelfSpec.Bag.Y - SelfSpec.Bag.ViewY;
            int rows = ItemSlotRules.Rows(s.BagOpen, SelfSpec.Bag.Cols);
            ContentHeight(grid, Mathf.Max(SelfSpec.Bag.ViewH, y0 + SelfSpec.Bag.Step * rows));
            for (int i = 0; i < rows * SelfSpec.Bag.Cols; i++)
            {
                float x = x0 + SelfSpec.Bag.Step * (i % SelfSpec.Bag.Cols), y = y0 + SelfSpec.Bag.Step * (i / SelfSpec.Bag.Cols);
                if (ItemSlotRules.Locked(i, s.BagOpen))
                {
                    Hu.Img(grid, "Locked " + i, HudListSpec.SlotLocked, x, y, SelfSpec.Bag.Cell, SelfSpec.Bag.Cell);
                    continue;
                }
                EmptySlot(grid, "Cell " + i, x, y, SelfSpec.Bag.Cell);
                ItemStack it = i < s.BagItems.Count ? s.BagItems[i] : null;
                if (it == null) continue;
                int slot = i;
                ItemSlot(grid, "Item " + i, it, x, y, SelfSpec.Bag.Cell, () => ItemInfo(it, -1, slot));
            }
            Btn(page, "Sắp xếp", true, SelfSpec.Bag.SortButton, null);
        }

        void BagItems(RectTransform page, HudState s)
        {
            Transform sort = page.Find("Sắp xếp");
            if (sort != null && sort.GetComponent<Button>() is Button b)
                b.onClick.AddListener(() => { WorldData.Source?.Sort(s); _hud.OpenSelf(0); });
        }

        void StatsPage(RectTransform page, HudState s)
        {
            Panel(page, "Stats", SelfSpec.PagePanel);
            Label(page, "PotentialTitle", "ĐIỂM TIỀM NĂNG", SelfSpec.Stats.TitleSize, Ink, false, TextAnchor.MiddleLeft, SelfSpec.Stats.PotentialTitle);
            Label(page, "Potential", s.Potential.ToString(), SelfSpec.Stats.TitleSize, Ink, false, TextAnchor.MiddleRight, SelfSpec.Stats.Potential);
            string[] attrs = AttributeSpec.Names;
            int element = _hud.Character != null ? _hud.Character.element : AttributeSpec.None;
            const float cardH = SelfSpec.Stats.CardH, size = SelfSpec.Stats.TextSize;
            for (int i = 0; i < attrs.Length; i++)
            {
                float x = i % 2 == 0 ? SelfSpec.Stats.LeftX : SelfSpec.Stats.RightX, y = i < 2 ? SelfSpec.Stats.TopY : SelfSpec.Stats.BottomY,
                    w = i % 2 == 0 ? SelfSpec.Stats.LeftW : SelfSpec.Stats.RightW;
                Card(page, attrs[i], HudCommonSpec.RowCard, x, y, w, cardH);
                Label(page, attrs[i] + " Name", attrs[i], size, AttributeRules.IsMain(element, i) ? GdxRed : Color.black, false,
                    TextAnchor.MiddleLeft, x + SelfSpec.Stats.NameDx, y, SelfSpec.Stats.NameW, cardH);
                Label(page, attrs[i] + " Value", s.Attributes.Length > i ? s.Attributes[i].ToString() : "0", size, Color.black, false, TextAnchor.MiddleRight,
                    x + w - SelfSpec.Stats.ValueInset, y, SelfSpec.Stats.ValueW, cardH);
                int stat = i;
                Hu.Click(Hu.Img(page, attrs[i] + " Plus", HudCommonSpec.IconPlus, x + w - SelfSpec.Stats.PlusInset, y + SelfSpec.Stats.PlusDy,
                    SelfSpec.Stats.PlusSize, SelfSpec.Stats.PlusSize), () => AddPoint(stat));
            }
            Hu.Img(page, "Line1", SelfSpec.Stats.Line, SelfSpec.Stats.LineRect);
            Label(page, "StatsTitle", "CHỈ SỐ", SelfSpec.Stats.TitleSize, Ink, false, TextAnchor.MiddleLeft, SelfSpec.Stats.StatsTitle);
            List<KeyValuePair<string, string>> stats = s.Stats.Count > 0 ? s.Stats : HudSelfSpec.Stats.Defaults;
            int half = (stats.Count + 1) / 2;
            for (int i = 0; i < stats.Count; i++)
            {
                bool right = i >= half;
                int row = right ? i - half : i;
                float y = SelfSpec.Stats.RowTop + SelfSpec.Stats.RowStep * row, x = right ? SelfSpec.Stats.RowRightX : SelfSpec.Stats.RowLeftX,
                    vx = right ? SelfSpec.Stats.ValueRightX : SelfSpec.Stats.ValueLeftX;
                Label(page, stats[i].Key, stats[i].Key, size, Color.black, false,
                    TextAnchor.MiddleLeft, x, y, SelfSpec.Stats.RowNameW, SelfSpec.Stats.RowH);
                Label(page, stats[i].Key + " Value", stats[i].Value, size, Color.black, true, TextAnchor.MiddleRight, vx, y,
                    SelfSpec.Stats.RowValueW, SelfSpec.Stats.RowH);
            }
        }

        void SkillsPage(RectTransform page, HudState s)
        {
            Panel(page, "Tree", SelfSpec.Skills.Tree);
            Panel(page, "Detail", SelfSpec.Skills.Detail);
            Label(page, "Points", "Điểm kỹ năng: " + s.SkillPoints, SelfSpec.Skills.TextSize, Color.black, false,
                TextAnchor.MiddleLeft, SelfSpec.Skills.Points);
            Label(page, "Hint", "Chọn kỹ năng để xem chi tiết.", SelfSpec.Skills.TextSize, Color.black, false, TextAnchor.MiddleCenter, SelfSpec.Skills.Hint);
            Color gold = UiColor.Of(HudColorSpec.SkillLink);
            void Line(float x, float y, float w, float h)
            {
                Image l = UiKit.Image("Link", page, gold);
                l.raycastTarget = false;
                Hu.Put(l.rectTransform, x, y, w, h);
            }
            float[] cols = SelfSpec.Skills.Cols;
            foreach (Rect r in SelfSpec.Skills.Links) Line(r.x, r.y, r.width, r.height);
            float[][] rows = SelfSpec.Skills.Rows;
            const float link = SelfSpec.Skills.LinkW, slotSize = SelfSpec.Skills.SlotSize;
            Color slotColor = UiColor.Of(HudColorSpec.SkillSlot);
            for (int ci = 0; ci < cols.Length; ci++)
                for (int ri = 0; ri < rows[ci].Length; ri++)
                {
                    float cy = rows[ci][ri];
                    if (ri < rows[ci].Length - 1) Line(cols[ci] - link / 2, cy + slotSize / 2, link, rows[ci][ri + 1] - cy - slotSize);
                    Image slot = UiKit.Image("Skill " + ci + ri, page, slotColor);
                    slot.raycastTarget = false;
                    Hu.Put(slot.rectTransform, cols[ci] - slotSize / 2, cy - slotSize / 2, slotSize, slotSize);
                }
        }
    }
}
