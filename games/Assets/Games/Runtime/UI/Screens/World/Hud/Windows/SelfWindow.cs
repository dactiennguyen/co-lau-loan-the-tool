using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Skills;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using SelfSpec = Games.UI.Specs.HudSelfSpec;
using SkillTab = Games.UI.Specs.HudSkillTabSpec;
using SelfPortrait = Games.UI.Specs.HudSelfSpec.Portrait;
using PortraitStats = Games.UI.Specs.HudSelfSpec.Portrait.Stats;
using TreePortrait = Games.UI.Specs.HudSkillTabSpec.Portrait;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Self(int tab)
        {
            CharacterRecord c = _hud.Character;
            HudState s = _hud.State;
            bool portrait = StageMode.Portrait;
            RectTransform f;
            if (portrait)
            {
                (int sw, int sh) = StageSize.Current();
                f = Dialog("Self", L.T("self.window.title"), FromStage(HudPortraitDialogSpec.Box(SelfPortrait.W, SelfPortrait.H, sw, sh)));
            }
            else f = Dialog("Self", L.T("self.window.title"), SelfSpec.Box, SelfSpec.Grow);
            _selfTab = tab;
            if (!_selfRebuild)
            {
                _hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Character);
                OpenedTab(tab);
            }
            _addPointStat = -1;
            _skillPick = -1;
            _repickSkill = null;

            Panel(f, "Left", portrait ? SelfPortrait.Panel : SelfSpec.LeftPanel);
            IReadOnlyList<int> codes = CharacterOptionSpec.ElementIds;
            int element = c == null ? 0 : c.element == codes[0] ? 0 : c.element == codes[1] ? 1 : c.element == codes[2] ? 2 : 3;
            Image icon = HudUi.Img(f, "Element", HudCommonSpec.Elements, portrait ? SelfPortrait.ElementRect : SelfSpec.ElementRect);
            if (HudUi.Art != null && HudUi.Art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
            Rect nameRect = portrait ? SelfPortrait.Name : SelfSpec.Name;
            Text nameText = Label(f, "Name", c != null ? c.name : "", portrait ? SelfPortrait.NameSize : SelfSpec.NameSize, Ink, true, TextAnchor.MiddleLeft, nameRect);
            nameText.text = Ellipsize(nameText, nameText.text, nameRect.width);
            Text idText = Label(f, "Id", "ID: " + s.Id, portrait ? SelfPortrait.IdSize : SelfSpec.IdSize, Ink, true, TextAnchor.MiddleLeft,
                portrait ? SelfPortrait.Id : SelfSpec.Id);
            if (portrait) idText.text = Ellipsize(idText, idText.text, SelfPortrait.Id.width);
            Image copy = HudUi.Img(f, "Copy", HudCommonSpec.Copy, portrait ? SelfPortrait.CopyRect : SelfSpec.CopyRect);
            HudUi.Click(copy, () => { GUIUtility.systemCopyBuffer = s.Id.ToString(); UiKit.Toast(f, L.T("self.toast.id_copied")); });
            _equipFocus = SkillFocus.Make(f);
            WornItems(f, s);
            RectTransform stand = HudUi.Node(f, "Character", portrait ? SelfPortrait.CharacterFoot : SelfSpec.CharacterFoot);
            CharacterRig rig = null;
            if (c != null && CharacterSheets.Load() != null)
            {
                rig = new CharacterRig(stand, CharacterSheets.Load(), SelfSpec.CharacterScale * HudStageSpec.Scale) { FacingRight = true };
                rig.Show(c, _hud.Options);
            }
            StatBar(f, "Hp", SelfSpec.Bar.HpIcon, portrait ? SelfPortrait.Bar.HpIconSize : SelfSpec.Bar.HpIconSize, SelfSpec.Bar.HpFill, 0,
                s.MaxHp > 0 ? (float)s.Hp / s.MaxHp : 0, $"{s.Hp}/{s.MaxHp}");
            StatBar(f, "Exp", SelfSpec.Bar.ExpIcon, portrait ? SelfPortrait.Bar.ExpIconSize : SelfSpec.Bar.ExpIconSize, HudCommonSpec.BarExp, 1,
                s.ExpPercent / 100f, HudInfo.Percent(s.ExpPercent));
            StatBar(f, "Stamina", SelfSpec.Bar.StaminaIcon, portrait ? SelfPortrait.Bar.StaminaIconSize : SelfSpec.Bar.StaminaIconSize, SelfSpec.Bar.StaminaFill, 2,
                s.MaxStamina > 0 ? (float)s.Stamina / s.MaxStamina : 0, $"{s.Stamina}/{s.MaxStamina}");
            Image hide = HudUi.Img(f, "HideHat", c != null && c.hideHat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off,
                portrait ? SelfPortrait.HideHat.Box : SelfSpec.HideHat.Box);
            Label(f, "HideHatLabel", L.T("self.hide_hat"), portrait ? SelfPortrait.HideHat.LabelSize : SelfSpec.HideHat.LabelSize, Ink, true, TextAnchor.MiddleLeft,
                portrait ? SelfPortrait.HideHat.Label : SelfSpec.HideHat.Label);
            HudUi.Click(hide, () =>
            {
                if (c == null) return;
                c.hideHat = !c.hideHat;
                _hud.WorldSource?.HideHat(c);
                HudUi.SetSprite(hide, c.hideHat ? HudCommonSpec.Check.On : HudCommonSpec.Check.Off);
                rig?.Show(c, _hud.Options);
                _hud.LookChanged();
            });

            Money(f, "Xu", HudCommonSpec.Xu, SelfSpec.Money.XuIcon, 0, s.Xu, s.TopUpEnabled);
            Money(f, "XuLock", HudCommonSpec.XuLock, SelfSpec.Money.XuLockIcon, 1, s.XuLock, s.TopUpEnabled);
            Money(f, "Luong", HudCommonSpec.Gold, SelfSpec.Money.GoldIcon, 2, s.Luong, false);

            string[] names = { L.T("self.tab.gear"), L.T("self.tab.stats"), L.T("self.tab.skills") };
            var tabs = new Image[names.Length];
            var pages = new RectTransform[names.Length];
            int shown = tab;
            Action enterSkills = null;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                pages[i] = HudUi.Node(f, names[i] + " Page", portrait ? new Rect(0, 0, SelfPortrait.W, SelfPortrait.H) : SelfSpec.Page);
                Rect tabRect = portrait
                    ? new Rect(SelfPortrait.TabX + SelfPortrait.TabStep * i, SelfPortrait.TabY, SelfPortrait.TabW, SelfPortrait.TabH)
                    : new Rect(SelfSpec.TabX + SelfSpec.TabStep * i, SelfSpec.TabY, SelfSpec.TabW, SelfSpec.TabH);
                tabs[i] = Tab(f, names[i], i == tab, tabRect, () =>
                {
                    if (k == shown) return;
                    shown = k;
                    _selfTab = k;
                    OpenedTab(k);
                    for (int j = 0; j < names.Length; j++) { SetTab(tabs[j], j == k); pages[j].gameObject.SetActive(j == k); }
                    if (k == SkillsTab) enterSkills?.Invoke();
                });
            }
            BagPage(pages[0], s);
            BagItems(pages[0], s);
            StatsPage(pages[1], s);
            enterSkills = SkillsPage(pages[SkillsTab], s);
            for (int j = 0; j < names.Length; j++) pages[j].gameObject.SetActive(j == tab);
        }

        SkillFocus _bagFocus, _equipFocus;

        const int StatsTab = 1;
        const int SkillsTab = 2;

        /// <summary>Tab Chỉ số, Kỹ năng: bước 3, 4 của Nhiệm vụ tân thủ (OpenPanel).</summary>
        void OpenedTab(int tab)
        {
            if (tab == StatsTab) _hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Stats);
            else if (tab == SkillsTab) _hud.WorldSource?.OpenedPanel(Games.Core.Quest.Panels.Skills);
        }

        static float EquipSize => StageMode.Portrait ? SelfPortrait.Equip.Size : SelfSpec.Equip.Size;

        static void EquipSlot(RectTransform f, int kind, float x, float y)
        {
            Image slot = HudUi.Img(f, "Equip " + kind, SelfSpec.Equip.Placeholders, x, y, EquipSize, EquipSize);
            if (HudUi.Art != null && HudUi.Art.Cell(SelfSpec.Equip.Placeholders, SelfSpec.Equip.PlaceholderCells, kind) is Sprite cell) slot.sprite = cell;
        }

        static void EmptySlot(Transform parent, string name, float x, float y, float size) => HudUi.Img(parent, name, HudListSpec.SlotEmpty, x, y, size, size);

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        static void StatBar(RectTransform f, string name, string iconKey, Vector2 iconSize, string fillKey, int row, float ratio, string text)
        {
            bool p = StageMode.Portrait;
            float x = p ? SelfPortrait.Bar.X : SelfSpec.Bar.X, w = p ? SelfPortrait.Bar.W : SelfSpec.Bar.W, h = p ? SelfPortrait.Bar.H : SelfSpec.Bar.H;
            float troughH = p ? SelfPortrait.Bar.TroughH : SelfSpec.Bar.TroughH;
            float trough = p ? SelfPortrait.Bar.HpTroughY + SelfPortrait.Bar.Step * row : SelfSpec.Bar.HpTroughY + SelfSpec.Bar.Step * row;
            float y = trough + (p ? SelfPortrait.Bar.FillDy : SelfSpec.Bar.FillDy);
            HudUi.Img(f, name + " Icon", iconKey, p ? SelfPortrait.Bar.IconX : SelfSpec.Bar.IconX, trough + troughH - iconSize.y, iconSize.x, iconSize.y);
            HudUi.Img(f, name + " Trough", HudCommonSpec.Trough, x, trough, w, troughH);
            Image fill = HudUi.Img(f, name + " Fill", fillKey, x, y, w, h);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = Mathf.Clamp01(ratio);
            HudUi.Txt(f, name + " Text", text, p ? SelfPortrait.Bar.TextSize : SelfSpec.Bar.TextSize, Color.white, true, TextAnchor.MiddleCenter, x, y, w,
                p ? SelfPortrait.Bar.TextH : SelfSpec.Bar.TextH, Edge.TL,
                HudFontSpec.Outline, Color.black);
        }

        // docs/app/hud-windows.md#bản-thân-bố-cục-theo-dump-và-giả-lập
        void Money(RectTransform f, string name, string iconKey, Vector2 icon, int slot, long value, bool plus)
        {
            bool p = StageMode.Portrait;
            float k = p ? 1 : SelfSpec.BatchScale, y = p ? SelfPortrait.Money.Y : SelfSpec.Money.Y, h = p ? SelfPortrait.Money.BoxH : SelfSpec.Money.H;
            float w = p ? SelfPortrait.Money.W : SelfSpec.Money.W;
            float x = p ? SelfPortrait.Money.X + SelfPortrait.Money.Step * slot : SelfSpec.Money.X + SelfSpec.Money.Step * slot;
            HudUi.Nine(f, name, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, w, h);
            float iconTop = y + (SelfSpec.Money.BoxBatchH - (int)(SelfSpec.Money.BoxBatchH - icon.y) / 2 - icon.y) * k;
            HudUi.Img(f, name + " Icon", iconKey, x + SelfSpec.Money.IconDx * k, iconTop, icon.x * k, icon.y * k);
            float vx = (SelfSpec.Money.IconDx + icon.x + SelfSpec.Money.ValueGap) * k;
            Label(f, name + " Value", Dots(value), p ? SelfPortrait.Money.ValueSize : SelfSpec.Money.ValueSize, Color.black, false,
                TextAnchor.MiddleLeft, x + vx, y + SelfSpec.Money.ValueDy * k, w - vx, SelfSpec.Money.ValueBox * k);
            if (!plus) return;
            // Gốc ngang vẽ ảnh + cao hơn tâm ô 6 (đỉnh ô − 2) và thò ra mép phải 6; người dùng 04/12 muốn nằm gọn giữa ô.
            float hitY = p ? y + SelfPortrait.Money.HitDy : y + SelfSpec.Money.HitDy * k;
            Image hit = HudUi.Img(f, name + " Plus Hit", "", x + w - SelfSpec.Money.HitRight * k, hitY,
                SelfSpec.Money.HitSize * k, SelfSpec.Money.HitSize * k);
            hit.color = new Color(0, 0, 0, 0);
            float plusY = p ? hitY + SelfPortrait.Money.PlusInHit : hitY + SelfSpec.Money.PlusInHit * k;
            Image img = HudUi.Img(f, name + " Plus", SelfSpec.Money.Plus, x + w - SelfSpec.Money.PlusRight * k, plusY,
                SelfSpec.Money.PlusSize * k, SelfSpec.Money.PlusSize * k);
            img.raycastTarget = false;
            HudUi.Click(hit, TopUp);
        }

        static string Ellipsize(Text t, string s, float width)
        {
            if (string.IsNullOrEmpty(s) || Fits(t, s, width)) return s;
            for (int n = s.Length - 1; n > 0; n--)
                if (Fits(t, s.Substring(0, n) + SelfSpec.Ellipsis, width)) return s.Substring(0, n) + SelfSpec.Ellipsis;
            return SelfSpec.Ellipsis;
        }

        static bool Fits(Text t, string s, float width)
        {
            TextGenerationSettings settings = t.GetGenerationSettings(new Vector2(float.MaxValue, 0));
            return t.cachedTextGeneratorForLayout.GetPreferredWidth(s, settings) / t.pixelsPerUnit <= width * HudStageSpec.Scale;
        }

        void WornItems(RectTransform f, HudState s)
        {
            bool p = StageMode.Portrait;
            for (int i = 0; i < SelfSpec.Equip.Left.Length; i++)
            {
                float y = p ? SelfPortrait.Equip.Top + SelfPortrait.Equip.Step * i : SelfSpec.Equip.Top + SelfSpec.Equip.Step * i;
                WornItem(f, s, SelfSpec.Equip.Left[i], p ? SelfPortrait.Equip.LeftX : SelfSpec.Equip.LeftX, y);
                WornItem(f, s, SelfSpec.Equip.Right[i], p ? SelfPortrait.Equip.RightX : SelfSpec.Equip.RightX, y);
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
            EmptySlot(f, "Equip " + kind, x, y, EquipSize);
            bool title = kind == ItemCatalog.EquipKind(ItemActionSpec.TitleType);
            var box = new Rect(x, y, EquipSize, EquipSize);
            ItemSlot(f, "Worn " + kind, it, x, y, EquipSize, () =>
            {
                _bagFocus?.Hide();
                _equipFocus?.At(box);
                if (title) Titles();
                else ItemInfo(it, kind, -1);
            });
        }

        void BagPage(RectTransform page, HudState s)
        {
            bool p = StageMode.Portrait;
            Panel(page, "Bag", p ? SelfPortrait.PagePanel : SelfSpec.PagePanel);
            float viewX = p ? SelfPortrait.Bag.ViewX : SelfSpec.Bag.ViewX, viewY = p ? SelfPortrait.Bag.ViewY : SelfSpec.Bag.ViewY;
            float viewW = p ? SelfPortrait.Bag.ViewW : SelfSpec.Bag.ViewW, viewH = p ? SelfPortrait.Bag.ViewH : SelfSpec.Bag.ViewH;
            float cell = p ? SelfPortrait.Equip.Size : SelfSpec.Bag.Cell, step = p ? SelfPortrait.Equip.Step : SelfSpec.Bag.Step;
            int cols = p ? SelfPortrait.Bag.Cols : SelfSpec.Bag.Cols;
            RectTransform grid = Scroll(page, "BagGrid", viewX, viewY, viewW, viewH, out _);
            float x0 = (p ? SelfPortrait.Bag.X : SelfSpec.Bag.X) - viewX, y0 = (p ? SelfPortrait.Bag.Y : SelfSpec.Bag.Y) - viewY;
            int rows = ItemSlotRules.Rows(s.BagOpen, cols);
            float contentH = Mathf.Max(viewH, y0 + step * rows);
            ContentHeight(grid, contentH);
            var clip = new Rect(0, 0, viewW, contentH);
            for (int i = 0; i < rows * cols; i++)
            {
                float x = x0 + step * (i % cols), y = y0 + step * (i / cols);
                if (ItemSlotRules.Locked(i, s.BagOpen))
                {
                    HudUi.Img(grid, "Locked " + i, HudListSpec.SlotLocked, x, y, cell, cell);
                    continue;
                }
                EmptySlot(grid, "Cell " + i, x, y, cell);
                ItemStack it = i < s.BagItems.Count ? s.BagItems[i] : null;
                if (it == null) continue;
                int slot = i;
                var box = new Rect(x, y, cell, cell);
                ItemSlot(grid, "Item " + i, it, x, y, cell, () =>
                {
                    _equipFocus?.Hide();
                    _bagFocus?.At(box, clip);
                    ItemInfo(it, -1, slot);
                });
            }
            _bagFocus = SkillFocus.Make(grid);
            Pressed(Btn(page, L.T("self.bag.sort"), true, p ? SelfPortrait.Bag.SortButton : SelfSpec.Bag.SortButton, null));
        }

        void BagItems(RectTransform page, HudState s)
        {
            Transform sort = page.Find(L.T("self.bag.sort"));
            if (sort != null && sort.GetComponent<Button>() is Button b)
                b.onClick.AddListener(() => { _hud.WorldSource?.Sort(s); _hud.OpenSelf(0); });
        }

        void StatsPage(RectTransform page, HudState s)
        {
            if (StageMode.Portrait)
            {
                StatsPagePortrait(page, s);
                return;
            }
            Panel(page, "Stats", SelfSpec.PagePanel);
            Label(page, "PotentialTitle", L.T("self.stats.potential_title"), SelfSpec.Stats.TitleSize, Ink, false, TextAnchor.MiddleLeft, SelfSpec.Stats.PotentialTitle);
            Label(page, "Potential", s.Potential.ToString(), SelfSpec.Stats.TitleSize, Ink, false, TextAnchor.MiddleRight, SelfSpec.Stats.Potential);
            IReadOnlyList<string> attrs = AttributeSpec.Names;
            int element = _hud.Character != null ? _hud.Character.element : AttributeSpec.None;
            const float cardH = SelfSpec.Stats.CardH, size = SelfSpec.Stats.TextSize;
            for (int i = 0; i < attrs.Count; i++)
            {
                float x = i % 2 == 0 ? SelfSpec.Stats.LeftX : SelfSpec.Stats.RightX, y = i < 2 ? SelfSpec.Stats.TopY : SelfSpec.Stats.BottomY,
                    w = i % 2 == 0 ? SelfSpec.Stats.LeftW : SelfSpec.Stats.RightW;
                Card(page, attrs[i], HudCommonSpec.RowCard, x, y, w, cardH);
                Label(page, attrs[i] + " Name", attrs[i], size, AttributeRules.IsMain(element, i) ? GdxRed : Color.black, false,
                    TextAnchor.MiddleLeft, x + SelfSpec.Stats.NameDx, y, SelfSpec.Stats.NameW, cardH);
                Label(page, attrs[i] + " Value", s.Attributes.Length > i ? s.Attributes[i].ToString() : "0", size, Color.black, false, TextAnchor.MiddleRight,
                    x + w - SelfSpec.Stats.ValueInset, y, SelfSpec.Stats.ValueW, cardH);
                int stat = i;
                HudUi.Click(HudUi.Img(page, attrs[i] + " Plus", HudCommonSpec.IconPlus, x + w - SelfSpec.Stats.PlusInset, y + SelfSpec.Stats.PlusDy,
                    SelfSpec.Stats.PlusSize, SelfSpec.Stats.PlusSize), () => AddPoint(stat));
            }
            HudUi.Img(page, "Line1", SelfSpec.Stats.Line, SelfSpec.Stats.LineRect);
            Label(page, "StatsTitle", L.T("self.stats.title"), SelfSpec.Stats.TitleSize, Ink, false, TextAnchor.MiddleLeft, SelfSpec.Stats.StatsTitle);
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

        // docs/remake/portrait-mode.md#cửa-sổ: sqax.draw 0x36dc9f0 giả lập ở rộng 432 (HudSelfSpec.Portrait.Stats); chữ vẽ từ đỉnh, cao sqd.b() = 20.
        void StatsPagePortrait(RectTransform page, HudState s)
        {
            Panel(page, "Stats", SelfPortrait.PagePanel);
            Label(page, "PotentialTitle", L.T("self.stats.potential_title"), PortraitStats.TitleSize, Ink, false, TextAnchor.MiddleLeft, PortraitStats.PotentialTitle);
            Label(page, "Potential", s.Potential.ToString(), PortraitStats.TitleSize, Ink, false, TextAnchor.MiddleRight, PortraitStats.Potential);
            IReadOnlyList<string> attrs = AttributeSpec.Names;
            int element = _hud.Character != null ? _hud.Character.element : AttributeSpec.None;
            for (int i = 0; i < attrs.Count; i++)
            {
                float x = i % 2 == 0 ? PortraitStats.X : PortraitStats.CardRightX, y = PortraitStats.CardTopY + (i < 2 ? 0 : PortraitStats.CardStep);
                Card(page, attrs[i], HudCommonSpec.RowCard, x, y, PortraitStats.CardW, PortraitStats.CardH);
                Label(page, attrs[i] + " Name", attrs[i], PortraitStats.TextSize, AttributeRules.IsMain(element, i) ? GdxRed : Color.black, false,
                    TextAnchor.MiddleLeft, x + PortraitStats.NameDx, y + PortraitStats.TextDy, PortraitStats.RowNameW, PortraitStats.LineH);
                Label(page, attrs[i] + " Value", s.Attributes.Length > i ? s.Attributes[i].ToString() : "0", PortraitStats.TextSize, Color.black, false,
                    TextAnchor.MiddleRight, x + PortraitStats.ValueRight - PortraitStats.RowValueW, y + PortraitStats.TextDy, PortraitStats.RowValueW, PortraitStats.LineH);
                int stat = i;
                HudUi.Click(HudUi.Img(page, attrs[i] + " Plus", HudCommonSpec.IconPlus, x + PortraitStats.PlusDx, y + PortraitStats.PlusDy, PortraitStats.PlusSize, PortraitStats.PlusSize), () => AddPoint(stat));
            }
            HudUi.Img(page, "Line1", SelfSpec.Stats.Line, PortraitStats.LineRect);
            Label(page, "StatsTitle", L.T("self.stats.title"), PortraitStats.TitleSize, Ink, false, TextAnchor.MiddleLeft, PortraitStats.StatsTitle);
            List<KeyValuePair<string, string>> stats = s.Stats.Count > 0 ? s.Stats : HudSelfSpec.Stats.Defaults;
            int half = (stats.Count + 1) / 2;
            for (int i = 0; i < stats.Count; i++)
            {
                bool right = i >= half;
                int row = right ? i - half : i;
                float y = PortraitStats.RowTop + PortraitStats.RowStep * row, x = right ? PortraitStats.RowRightX : PortraitStats.RowLeftX, vr = right ? PortraitStats.ValueRightRight : PortraitStats.ValueLeftRight;
                Label(page, stats[i].Key, stats[i].Key, PortraitStats.TextSize, Color.black, false, TextAnchor.MiddleLeft, x, y, PortraitStats.RowNameW, PortraitStats.LineH);
                Label(page, stats[i].Key + " Value", stats[i].Value, PortraitStats.TextSize, Color.black, true, TextAnchor.MiddleRight, vr - PortraitStats.RowValueW, y,
                    PortraitStats.RowValueW, PortraitStats.LineH);
            }
        }

        static void Pressed(Button b)
        {
            Sprite down = HudUi.Sliced(SkillTab.ButtonPressed, HudFrameSpec.Button.Slice);
            if (b == null || down == null) return;
            b.transition = Selectable.Transition.SpriteSwap;
            b.spriteState = new SpriteState { pressedSprite = down };
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        Action SkillsPage(RectTransform page, HudState s)
        {
            bool portrait = StageMode.Portrait;
            float ks = portrait ? 1 : SkillTab.BatchScale;
            Rect textRect = portrait ? SelfPortrait.Skills.Text : SkillTab.Text;
            Panel(page, "Tree", portrait ? SelfPortrait.Skills.Tree : SelfSpec.Skills.Tree);
            Panel(page, "Detail", portrait ? SelfPortrait.Skills.Detail : SelfSpec.Skills.Detail);
            Text points = Label(page, "Points", "", SelfSpec.Skills.TextSize, Color.black, false, TextAnchor.MiddleLeft,
                portrait ? SelfPortrait.Skills.Points : SelfSpec.Skills.Points);
            CharacterRecord c = _hud.Character;
            int element = c != null && BattleSkillSpec.Elements.IndexOf((Element)c.element) >= 0 ? c.element : (int)BattleSkillSpec.Elements[0];
            List<SkillDef> tree = SkillTreeData.Tree.Tree(element);
            var state = new SkillTabState();
            int[] levels = SkillRules.Levels(tree, s.Skills);

            RectTransform view = Scroll(page, "TreeView", portrait ? SelfPortrait.Skills.View : SkillTab.View, out ScrollRect treeScroll);
            SkillTreeView treeView = null;

            RectTransform text = Scroll(page, "DetailText", textRect, out _);
            Text hint = Label(page, "Hint", SkillTreeSpec.Detail.Hint, SelfSpec.Skills.TextSize, Color.black, false, TextAnchor.MiddleCenter,
                portrait ? SelfPortrait.Skills.Hint : SelfSpec.Skills.Hint);
            Button upgrade = Btn(page, SkillTreeSpec.Detail.Upgrade, true, portrait ? SelfPortrait.Skills.Upgrade : SkillTab.Upgrade, Upgrade);
            Pressed(upgrade);
            treeView = new SkillTreeView(view, tree, element, treeScroll, Pick, portrait);

            void DrawTree()
            {
                levels = SkillRules.Levels(tree, s.Skills);
                points.text = SkillTreeSpec.Detail.Points + Dots(s.SkillPoints);
                treeView.Draw(levels);
            }

            void DrawDetail()
            {
                int sel = state.Selected;
                hint.gameObject.SetActive(sel < 0);
                Clear(text);
                if (sel < 0)
                {
                    ContentHeight(text, textRect.height);
                    return;
                }
                List<DetailLine> lines = SkillRules.DetailLines(tree[sel], levels[sel], tree);
                var rows = new Text[lines.Count];
                var wrapped = new int[lines.Count];
                for (int n = 0; n < lines.Count; n++)
                {
                    DetailLine l = lines[n];
                    rows[n] = HudUi.Para(text, "Line " + n, l.Text, l.Size, UiColor.Of((uint)l.Color), false, TextAnchor.UpperLeft, 0, 0, textRect.width, l.Height * ks);
                    rows[n].verticalOverflow = VerticalWrapMode.Overflow;
                    rows[n].lineSpacing = l.Height * ks / (l.Size * SkillTab.LineFactor);
                    wrapped[n] = WrappedLines(rows[n], textRect.width);
                }
                int[] tops = SkillRules.DetailTops(lines, wrapped, out int bottom);
                for (int n = 0; n < lines.Count; n++)
                    HudUi.Put(rows[n].rectTransform, 0, tops[n] * ks, textRect.width, lines[n].Height * wrapped[n] * ks);
                ContentHeight(text, Mathf.Max(textRect.height, bottom * ks));
            }

            void Pick(int k)
            {
                state.Pick(k, tree, levels);
                _skillPick = tree[k].Id;
                upgrade.gameObject.SetActive(state.UpgradeShown);
                DrawDetail();
            }

            void Enter()
            {
                state.Enter();
                _skillPick = -1;
                treeView.Unselect();
                upgrade.gameObject.SetActive(state.UpgradeShown);
                DrawTree();
                DrawDetail();
            }

            void Upgrade()
            {
                int sel = state.Selected;
                if (sel < 0) return;
                int code = SkillRules.Check(tree, levels, sel, c != null ? c.level : 0, s.SkillPoints);
                if (code != SkillTreeSpec.Check.Ok)
                {
                    HudToast(SkillRules.Message(code, tree, levels, sel));
                    return;
                }
                int id = tree[sel].Id;
                SkillWait.Open(_hudRoot, () => _hud.WorldSource?.UpgradeSkill(s, id, SkillTreeSpec.Check.UpgradeCount), reply =>
                {
                    HudToast(reply);
                    if (view == null) return;
                    DrawTree();
                    DrawDetail();
                });
            }

            Enter();
            _repickSkill = id =>
            {
                int k = tree.FindIndex(d => d.Id == id);
                if (k < 0) return;
                treeView.Select(k);
                Pick(k);
            };
            return Enter;
        }

        static int WrappedLines(Text t, float width)
        {
            TextGenerationSettings settings = t.GetGenerationSettings(new Vector2(width * HudStageSpec.Scale, 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            TextGenerator gen = t.cachedTextGeneratorForLayout;
            gen.Populate(t.text, settings);
            return Mathf.Max(1, gen.lineCount);
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        internal sealed class SkillTreeView
        {
            readonly List<SkillDef> _tree;
            readonly int _element;
            readonly Image[] _icons;
            readonly Text[] _marks;
            readonly int[] _slots;
            readonly bool _compact;
            internal readonly SkillFocus Focus;

            Rect SlotRect(int i) => _compact ? TreePortrait.SlotRect(i) : SkillTab.SlotRect(i);

            /// <param name="compact">Cây thu 0,72 khi dọc (sqfb z &lt; 1): không ảnh nền, đường vẽ bằng ba lớp màu, x các cột thu lại.</param>
            public SkillTreeView(Transform view, List<SkillDef> tree, int element, ScrollRect scroll, Action<int> picked, bool compact = false)
            {
                _tree = tree;
                _element = element;
                _compact = compact;
                _icons = new Image[tree.Count];
                _marks = new Text[tree.Count];
                _slots = new int[tree.Count];
                if (compact) Connectors(view);
                else HudUi.Img(view, "TreeBg", SkillTab.TreeBg, SkillTab.Background);
                for (int i = 0; i < SkillTab.SlotTable.Length; i++)
                {
                    int k = SkillRules.IndexOf(tree, element * BattleSkillSpec.Stride + i);
                    if (k < 0) continue;
                    _slots[k] = i;
                    _icons[k] = HudUi.Img(view, "Icon " + tree[k].Id, "", SlotRect(i));
                    _marks[k] = HudUi.Txt(_icons[k].transform, "Level", "", compact ? SkillTab.LevelSize : SkillTab.LevelSize * SkillTab.BatchScale, Color.white, true,
                        TextAnchor.LowerRight, compact ? TreePortrait.Level : SkillTab.Level, Edge.TL, HudFontSpec.Outline, Color.black);
                    SkillTap.On(_icons[k], scroll, () =>
                    {
                        Select(k);
                        picked?.Invoke(k);
                    });
                }
                Focus = SkillFocus.Make(view);
            }

            internal Image Icon(int k) => k >= 0 && k < _icons.Length ? _icons[k] : null;

            // docs/remake/portrait-mode.md#cửa-sổ: sqfb.a(Batch, W/2, H, alpha) 0x38dfd4c (giả lập z 0,72, W 190, H 282).
            static void Connectors(Transform view)
            {
                Color[] inks = { UiColor.Of(TreePortrait.ColorOuter), UiColor.Of(TreePortrait.ColorMid), UiColor.Of(TreePortrait.ColorInner) };
                int n = 0;
                void Fill(Rect[] rects)
                {
                    for (int i = 0; i < rects.Length; i++)
                    {
                        Image line = UiKit.Image("Line " + n++, view, inks[i]);
                        line.raycastTarget = false;
                        HudUi.Put(line.rectTransform, rects[i]);
                    }
                }
                foreach (Vector3Int v in TreePortrait.Vertical) Fill(TreePortrait.VerticalRects(v.x, v.y, v.z));
                foreach (Vector3Int h in TreePortrait.Horizontal) Fill(TreePortrait.HorizontalRects(h.x, h.y, h.z));
                foreach (Vector3Int a in TreePortrait.Arrows)
                {
                    Fill(TreePortrait.VerticalRects(a.x, a.z + (int)TreePortrait.ShaftGap, a.y));
                    Image head = HudUi.Img(view, "Arrow " + n++, "", TreePortrait.ArrowRect(a.x, a.z));
                    head.sprite = HudUi.Art != null ? HudUi.Art.Region(SkillTab.TreeBg, TreePortrait.ArrowSrc) : null;
                    head.color = head.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    head.raycastTarget = false;
                }
            }

            public void Select(int k) => Focus.At(SlotRect(_slots[k]));

            public void Unselect() => Focus.Hide();

            public void Draw(int[] levels)
            {
                for (int k = 0; k < _tree.Count; k++)
                {
                    if (_icons[k] == null) continue;
                    string key = SkillTab.IconPrefix + _element + (levels[k] >= 1 ? "" : SkillTab.GreySuffix);
                    _icons[k].sprite = BattleUi.Art != null ? BattleUi.Art.Cell(key, SkillTab.IconStrip, 1, _slots[k], 0) : null;
                    _icons[k].color = _icons[k].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    _marks[k].text = levels[k] >= 1 ? levels[k].ToString(System.Globalization.CultureInfo.InvariantCulture) : "";
                }
            }
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        internal sealed class SkillTap : MonoBehaviour, IPointerClickHandler
        {
            public ScrollRect Scroll;
            public Action Tap;

            public static SkillTap On(Image image, ScrollRect scroll, Action tap)
            {
                image.raycastTarget = true;
                SkillTap t = image.gameObject.AddComponent<SkillTap>();
                t.Scroll = scroll;
                t.Tap = tap;
                return t;
            }

            public void OnPointerClick(PointerEventData e)
            {
                bool flinging = Scroll != null && Scroll.velocity.sqrMagnitude > 0;
                if (SkillRules.AcceptTap(e != null && e.dragging, flinging)) Tap?.Invoke();
            }
        }

        // docs/app/hud-windows.md#dấu-chọn-ô-comgtsqbv-đọc-tĩnh-một-phần
        internal sealed class SkillFocus : MonoBehaviour
        {
            readonly Image[] _corners = new Image[4];
            Rect _box;

            public static SkillFocus Make(Transform parent)
            {
                RectTransform root = HudUi.Node(parent, "Focus", 0, 0, SkillTab.Slot, SkillTab.Slot);
                SkillFocus f = root.gameObject.AddComponent<SkillFocus>();
                Vector2 size = BattleUi.Art != null ? BattleUi.Art.Size(SkillTab.Focus) : Vector2.zero;
                float src = SkillTab.FocusSrc * size.x / SkillTab.FocusImage;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? 0 : size.x - src, sy = i < 2 ? 0 : size.y - src;
                    f._corners[i] = HudUi.Img(root, "Corner " + i, "", 0, 0, SkillTab.FocusSize, SkillTab.FocusSize);
                    f._corners[i].sprite = BattleUi.Art != null ? BattleUi.Art.Region(SkillTab.Focus, new Rect(sx, sy, src, src)) : null;
                    f._corners[i].color = f._corners[i].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    f._corners[i].raycastTarget = false;
                }
                root.gameObject.SetActive(false);
                return f;
            }

            public static float Offset(long tick) => (Math.Max(0, tick) / SkillTab.FocusTicks) % 2 == 1 ? -SkillTab.FocusBounce : 0;

            Rect _clip = Unclipped;
            static readonly Rect Unclipped = Rect.MinMaxRect(float.MinValue, float.MinValue, float.MaxValue, float.MaxValue);

            public static Rect Corners(Rect box, Rect clip, float off, float size) => Rect.MinMaxRect(
                Mathf.Max(box.xMin + off, clip.xMin), Mathf.Max(box.yMin + off, clip.yMin),
                Mathf.Min(box.xMax - (size + off), clip.xMax - size), Mathf.Min(box.yMax - (size + off), clip.yMax - size));

            public void At(Rect box) => At(box, Unclipped);

            public void At(Rect box, Rect clip)
            {
                _box = box;
                _clip = clip;
                gameObject.SetActive(true);
                transform.SetAsLastSibling();
                Place();
            }

            internal Rect Box => _box;

            public void Hide() => gameObject.SetActive(false);

            void Update() => Place();

            void Place()
            {
                Rect c = Corners(_box, _clip, Offset(GameTicker.LogicTick), SkillTab.FocusSize);
                HudUi.Put((RectTransform)transform, _box.x, _box.y, _box.width, _box.height);
                for (int i = 0; i < 4; i++)
                    HudUi.Put(_corners[i].rectTransform, (i % 2 == 0 ? c.xMin : c.xMax) - _box.x, (i < 2 ? c.yMin : c.yMax) - _box.y,
                        SkillTab.FocusSize, SkillTab.FocusSize);
            }
        }

        // docs/app/checklist/09-skill-tab-layout.md#sửa-bước-4
        internal sealed class SkillWait : MonoBehaviour
        {
            Func<string> _send;
            Action<string> _reply;
            bool _done;
            readonly WaitSpinner _spinner = new WaitSpinner();
            readonly List<FxView> _stars = new List<FxView>();
            FxAction _action;
            float _centre;

            internal WaitSpinner Spinner => _spinner;

            public static SkillWait Open(Transform parent, Func<string> send, Action<string> reply)
            {
                Image block = UiKit.Image("Waiting", UiKit.Overlay(parent), new Color(0, 0, 0, 0));
                UiKit.Stretch(block.rectTransform);
                block.raycastTarget = true;
                block.gameObject.AddComponent<UiModal>();
                Text label = HudUi.Txt(block.transform, "Label", SkillTreeSpec.Detail.Waiting, SkillTab.Wait.LabelSize, UiColor.Of(SkillTab.Wait.LabelColor), true,
                    TextAnchor.MiddleCenter, 0, 0, SkillTab.Wait.LabelW, SkillTab.Wait.LabelSize);
                const float labelH = SkillTab.Wait.LabelH;
                const float pad = SkillTab.Wait.Pad + SkillTab.Wait.TablePad;
                float w = Mathf.Max(SkillTab.Wait.Spinner, SkillTab.Wait.LabelW) + 2 * pad;
                float h = SkillTab.Wait.Spinner + SkillTab.Wait.LabelGap + labelH + 2 * pad;
                float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
                Image frame = HudUi.Nine(block.transform, "Box", SkillTab.Wait.Frame, SkillTab.Wait.Slice, x, y, w, h, Edge.C);
                frame.transform.SetAsFirstSibling();
                RectTransform spinner = HudUi.Node(block.transform, "Spinner", x + (w - SkillTab.Wait.Spinner) / 2, y + pad, SkillTab.Wait.Spinner, SkillTab.Wait.Spinner, Edge.C);
                HudUi.Put(label.rectTransform, Edge.C, x + (w - SkillTab.Wait.LabelW) / 2, y + pad + SkillTab.Wait.Spinner + SkillTab.Wait.LabelGap, SkillTab.Wait.LabelW, labelH);
                SkillWait wait = block.gameObject.AddComponent<SkillWait>();
                wait._send = send;
                wait._reply = reply;
                wait.BuildSpinner(spinner);
                return wait;
            }

            void BuildSpinner(RectTransform node)
            {
                FxSheet sheet = BattleUi.Art != null ? BattleUi.Art.Fx(WaitSpinnerSpec.Sheet) : null;
                Texture2D tex = BattleUi.Art != null ? BattleUi.Art.Picture(WaitSpinnerSpec.Sheet) : null;
                _action = sheet?.Action(WaitSpinnerSpec.Action);
                _centre = Mathf.Floor(SkillTab.Wait.Spinner / 2);
                if (_action == null || tex == null) return;
                for (int i = 0; i < _spinner.Count; i++) _stars.Add(new FxView("Star " + i, node, sheet, tex, HudStageSpec.Scale));
                ShowSpinner();
            }

            public void ShowSpinner()
            {
                for (int i = 0; i < _stars.Count; i++)
                {
                    (int dx, int dy, int step) = _spinner.Piece(i);
                    (int ox, int oy) = _action.Origin((int)_centre + dx, (int)_centre + dy, MapEntitySpec.Npc.SheetDivisor);
                    _stars[i].Show(_action, step, false);
                    _stars[i].Place(ox, oy);
                }
            }

            internal bool Done => _done;

            void Update()
            {
                _spinner.Advance(GameClock.UnscaledDeltaTime);
                ShowSpinner();
                Step();
            }

            public void Step()
            {
                if (_done) return;
                _done = true;
                string answer;
                try { answer = _send?.Invoke(); }
                finally
                {
                    if (Application.isPlaying) Destroy(gameObject);
                    else DestroyImmediate(gameObject);
                }
                _reply?.Invoke(answer);
            }
        }
    }
}
