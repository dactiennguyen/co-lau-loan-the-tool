using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.AutoFarm;
using Games.Core.Battle.Rules;
using Games.Core.Common;
using Games.Core.Map;
using Games.Core.Skills;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using AutoSpec = Games.UI.Specs.HudAutoSpec;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using SkillSpec = Games.UI.Specs.HudAutoSpec.Skill;
using SkillTab = Games.UI.Specs.HudSkillTabSpec;
using RowSpec = Games.UI.Specs.HudAutoSpec.MobRow;
using FontSpec = Games.UI.Specs.HudAutoSpec.Font;
using LineSpec = Games.UI.Specs.HudAutoSpec.Line;
using PadSpec = Games.UI.Specs.HudAutoSpec.Pad;
using TextDy = Games.UI.Specs.HudAutoSpec.TextDy;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class AutoWindow : HudWindowBase
    {
        public AutoWindow(HudWindows host) : base(host) { }

        /// <summary>Các ô "Tự sửa" theo bit của <c>AutoState.RepairMask</c> (cửa sổ Tự động): tên loại trang bị.</summary>
        static readonly IReadOnlyList<string> RepairParts = new TextList("item.type.hat", "item.type.armor", "item.type.weapon", "item.type.ring",
            "item.type.wings", "item.type.shoes", "item.type.necklace");

        static readonly Color AutoHeaderInk = UiColor.Of(Palette.Auto.Header), AutoRuleInk = UiColor.Of(Palette.Auto.Rule),
            AutoHintInk = UiColor.Of(Palette.Auto.Hint), AutoStatusInk = UiColor.Of(Palette.Green),
            AutoWarnInk = UiColor.Of(Palette.Red);

        /// <summary>Các mục để mock cuộn tới: <c>skill</c> (Chưởng tự đánh dùng rồi bình máu, mana), <c>bottom</c> (nhặt, sửa).</summary>
        public const string ScrollSkill = "skill", ScrollBottom = "bottom";

        /// <summary>Con trỏ y của cột (Table một cột của scene2d): mỗi hàng cộng <c>padTop</c> rồi cao của hàng.</summary>
        sealed class AutoColumn
        {
            public float Y;

            public float Row(float padTop, float h)
            {
                Y += padTop;
                float top = Y;
                Y += h;
                return top;
            }
        }

        /// <summary>
        /// Một khối hàng liền nhau của cột (docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng): <c>Clip</c> đặt ở chỗ khối
        /// sau khi xếp, <c>Inner</c> giữ các hàng ở toạ độ cột lúc dựng. Khối ẩn được thì trượt xuống / thu lên (<see cref="UiSlide"/>,
        /// cắt bằng RectMask2D trong lúc trượt), các khối dưới dời theo.
        /// </summary>
        sealed class AutoSection
        {
            public RectTransform Clip, Inner;
            public RectMask2D Mask;
            public float Top, Height, Placed;
            public Func<bool> Shown;
            public UiSlide Slide;
        }

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động
        public void Open(string scrollTo = null)
        {
            HudState s = Hud.State;
            const float w = AutoSpec.W;
            bool portrait = StageMode.Portrait;
            (int sw, int sh) = StageSize.Current();
            float extra = portrait ? AutoSpec.Portrait.Extra(sh) : 0, scrollH = AutoSpec.ScrollH + extra;
            RectTransform f = portrait
                ? Win("Auto", L.T("auto.window.title"), FromStage(HudPortraitDialogSpec.Box(AutoSpec.Box.width, AutoSpec.Box.height + extra, sw, sh)))
                : Win("Auto", L.T("auto.window.title"), AutoSpec.Box);
            RectTransform c = Scroll(f, "Body", AutoSpec.ScrollX, AutoSpec.ScrollY, w, scrollH, out ScrollRect scroll);
            var col = new AutoColumn();
            var sections = new List<AutoSection>();
            RectTransform cur = c;
            void Section(string name, Func<bool> shown = null)
            {
                if (sections.Count > 0) sections[sections.Count - 1].Height = col.Y - sections[sections.Count - 1].Top;
                RectTransform clip = UiKit.Node(c, name, 0, col.Y, w, 0);
                RectMask2D mask = clip.gameObject.AddComponent<RectMask2D>();
                mask.enabled = false;
                RectTransform inner = UiKit.Node(clip, name + " Rows", 0, -col.Y, w, 0);
                sections.Add(new AutoSection
                {
                    Clip = clip, Inner = inner, Mask = mask, Top = col.Y, Shown = shown, Slide = new UiSlide(shown == null || shown()),
                });
                cur = inner;
            }
            Text Hint(string name, string text, float y, float x = 0, int lines = 1) =>
                UiKit.Txt(cur, name, text, TextStyle.Body(FontSpec.Hint, AutoHintInk, TextAnchor.UpperLeft).Wrapped(), x, y + TextDy.Hint, w - x, LineSpec.Hint(lines));
            void Header(string name, string text)
            {
                float y = col.Row(PadSpec.Header, AutoSpec.Header.H);
                UiKit.Txt(cur, name, text, TextStyle.Heading(FontSpec.Header, AutoHeaderInk, TextAnchor.UpperLeft), 0, y + TextDy.Header, w, LineSpec.Header);
                Image rule = UiKit.Image(name + " Rule", cur, AutoRuleInk);
                rule.raycastTarget = false;
                UiKit.Put(rule.rectTransform, 0, y + LineSpec.Header + AutoSpec.Header.RuleGap, w, AutoSpec.Header.RuleH);
            }
            // Ô số như ô % (khung-12, chữ cỡ 18 giữa ô), chỉ nhận chữ số.
            InputField NumberField(string name, int max, float x, float y, float fw, float fh, int value)
            {
                InputField field = Field(cur, name, "", max, x, y, fw, fh, AutoSpec.PercentField, AutoSpec.PercentSlice);
                field.text = value.ToString();
                field.characterValidation = InputField.CharacterValidation.None;
                field.onValidateInput = (text, at, ch) => AutoPieces.PotionChar(ch) ? ch : '\0';
                if (field.textComponent != null)
                {
                    if (HudArt.Current != null && HudArt.Current.heading != null) field.textComponent.font = HudArt.Current.heading;
                    field.textComponent.fontSize = Mathf.RoundToInt(AutoSpec.PercentFont * HudStageSpec.Scale);
                    field.textComponent.alignment = TextAnchor.MiddleCenter;
                    field.textComponent.rectTransform.anchoredPosition += new Vector2(0, -TextDy.Field * HudStageSpec.Scale);
                }
                return field;
            }
            Hud.AutoWindowOpened();
            long now = GameClock.UtcNowMs;
            AutoClock clock = Hud.AutoFarm.Clock;
            // Giờ không giới hạn: không có dòng giờ còn lại, không có dòng mua thêm giờ.
            Section("ClockRows", () => !clock.Unlimited);
            Text line1 = UiKit.Txt(cur, "Status", clock.Line1(now), TextStyle.Heading(FontSpec.Status, AutoStatusInk, TextAnchor.UpperLeft), 0,
                col.Row(PadSpec.Status, LineSpec.Status) + TextDy.Status, w, LineSpec.Status);
            Text line2 = Hint("Second", clock.Line2(now), col.Row(PadSpec.Line, LineSpec.Hint(1)));

            Section("MainRows");
            float lossY = col.Row(PadSpec.Status, AutoSpec.Loss.RowH);
            float lossTextY = lossY + (AutoSpec.Loss.RowH - LineSpec.Check) / 2 + TextDy.Check;
            Text lossBefore = UiKit.Txt(cur, "LossBefore", AutoSpec.Loss.Before, TextStyle.Heading(FontSpec.Check, Ink, TextAnchor.UpperLeft), 0, lossTextY, w,
                LineSpec.Check);
            float lossX = Mathf.Ceil(TextWidth(lossBefore)) + AutoSpec.Loss.Gap;
            InputField loss = NumberField("LossLimit", AutoSpec.Loss.MaxChars, lossX, lossY, AutoSpec.Loss.FieldW, AutoSpec.Loss.RowH, s.Auto.LossLimit);
            float afterX = lossX + AutoSpec.Loss.FieldW + AutoSpec.Loss.Gap;
            UiKit.Txt(cur, "LossAfter", AutoSpec.Loss.After, TextStyle.Heading(FontSpec.Check, Ink, TextAnchor.UpperLeft), afterX, lossTextY, w - afterX,
                LineSpec.Check);

            Header("MobsTitle", L.T("auto.window.mobs_title"));
            Hint("MobsHint", L.T("auto.window.mobs_hint"), col.Row(PadSpec.Hint, LineSpec.Hint(1)));
            float mobs = col.Row(PadSpec.Block, AutoSpec.MobsH);
            UiKit.Nine(cur, "Mobs", AutoSpec.MobsPanel, AutoSpec.MobsPanelSlice, 0, mobs, w, AutoSpec.MobsH);
            // Game gốc xếp chữ này dọc từng ký tự (lỗi của bản gốc, ảnh window-1); bản làm lại giữ một dòng ngang.
            if (s.Auto.Mobs.Count == 0)
                Hint("NoMobs", L.T("auto.window.no_mobs"), mobs + AutoSpec.NoMobsDy, AutoSpec.NoMobsX);
            else
            {
                // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: mỗi quái một dòng [ô tích][icon hệ][hình][tên], chạm
                // chỗ nào trên dòng cũng tích / bỏ; ScrollPane riêng vừa đúng 4 dòng, lề trên dưới bằng nhau, ít dòng thì nằm giữa khung.
                const float viewH = RowSpec.ViewH;
                RectTransform list = Scroll(cur, "MobList", 0, mobs + RowSpec.Pad, w, viewH, out _);
                float total = RowSpec.Step * s.Auto.Mobs.Count - RowSpec.Gap, first = Mathf.Max(0, (viewH - total) / 2);
                var checks = new List<Image>();
                void Pick(AutoState.AutoMob m)
                {
                    s.Auto.PickMob(m);
                    for (int i = 0; i < checks.Count; i++) UiKit.SetSprite(checks[i], s.Auto.Mobs[i].Selected ? AutoSpec.CheckOn : AutoSpec.CheckOff);
                }
                for (int i = 0; i < s.Auto.Mobs.Count; i++)
                    checks.Add(MobRow(list, s.Auto.Mobs[i], first + RowSpec.Step * i, w, Pick));
                ContentHeight(list, Mathf.Max(viewH, total));
            }

            float skillTop = col.Y;
            Action skillNote = SkillRow(cur, s, w, col, Header);

            // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: không mục thứ tự ăn quân (người dùng 04/12); hai hàng
            // bình máu / bình mana.
            Header("PotionTitle", L.T("auto.window.potion_title"));
            const float box = CommonSpec.Check.Box;
            // Ô bình mana và hai ô của mục Luyện Ngục đổi theo nhau.
            var manaBoxes = new List<BoundCheck>();
            void SyncMana() => manaBoxes.ForEach(k => k.Sync());
            InputField PotionRow(string name, string label, Func<bool> on, Action<bool> changed, int pctValue, float padTop)
            {
                float y = col.Row(padTop, AutoSpec.PotionRowH);
                manaBoxes.Add(BoundCheckBox(cur, label, on, v => { changed(v); SyncMana(); skillNote(); }, 0, y + (AutoSpec.PotionRowH - box) / 2, FontSpec.Check, true,
                    LineSpec.Check, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff));
                // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U6, U7): chỉ nhận 0–9, đọc lúc Bắt đầu.
                InputField field = NumberField(name, AutoSpec.PercentMax, AutoSpec.Potions.X, y, AutoSpec.PercentW, AutoSpec.PotionRowH, pctValue);
                UiKit.Txt(cur, name + "Sign", "%", TextStyle.Heading(FontSpec.Check, Ink, TextAnchor.UpperLeft), AutoSpec.Potions.X + AutoSpec.PercentW + AutoSpec.PercentSignGap,
                    y + (AutoSpec.PotionRowH - LineSpec.Check) / 2 + TextDy.Check, w, LineSpec.Check);
                return field;
            }
            // docs/app/auto-fight-levels.md#luật-của-người-chơi: số bình mỗi trận, trượt ra dưới hàng của bình đó khi tích ô.
            (InputField min, InputField max) CountRow(string name, int emptyMax, Func<bool> shown, (int min, int max) count, Action<(int min, int max)> save)
            {
                Section(name + "CountRow", shown);
                float y = col.Row(AutoSpec.Potions.RowPad, AutoSpec.PotionRowH), x = AutoSpec.Potions.CountX;
                InputField CountField(string field, string label, int value)
                {
                    Text text = UiKit.Txt(cur, field + "Label", label, TextStyle.Heading(FontSpec.Check, Ink, TextAnchor.UpperLeft), x,
                        y + (AutoSpec.PotionRowH - LineSpec.Check) / 2 + TextDy.Check, w - x, LineSpec.Check);
                    x += Mathf.Ceil(TextWidth(text)) + AutoSpec.Potions.CountGap;
                    InputField input = NumberField(field, AutoSpec.Potions.CountChars, x, y, AutoSpec.Potions.CountW, AutoSpec.PotionRowH, value);
                    x += AutoSpec.Potions.CountW + AutoSpec.Potions.CountGap;
                    return input;
                }
                (InputField min, InputField max) fields = (CountField(name + "Min", AutoSpec.Potions.Min, count.min), CountField(name + "Max", AutoSpec.Potions.Max, count.max));
                // Gõ xong là lưu: Đánh hộ dùng số này mà không cần bấm Bắt đầu.
                fields.min.onEndEdit.AddListener(_ => save(ReadCount(fields, emptyMax)));
                fields.max.onEndEdit.AddListener(_ => save(ReadCount(fields, emptyMax)));
                return fields;
            }
            InputField pct = PotionRow("Percent", AutoSpec.Potions.Hp, () => s.Auto.Potion, v => s.Auto.Potion = v, s.Auto.PotionPct, PadSpec.Block);
            (InputField min, InputField max) hpCount = CountRow("Hp", AutoPlaySpec.PotionCount.DefaultMax, () => s.Auto.Potion, s.Auto.PotionCount, v => s.Auto.PotionCount = v);
            Section("MpRow");
            InputField mpPct = PotionRow("MpPercent", AutoSpec.Potions.Mp, () => s.Auto.MpPotion, v => s.Auto.MpPotion = v, s.Auto.MpPotionPct,
                AutoSpec.Potions.RowPad);
            (InputField min, InputField max) mpCount = CountRow("Mp", AutoPlaySpec.PotionCount.DefaultManaMax, () => s.Auto.MpPotion, s.Auto.MpPotionCount, v => s.Auto.MpPotionCount = v);

            // docs/app/auto-fight-levels.md#luyện-ngục-farm-nhanh: chọn một trong hai. Farm nhanh cần ô bình mana: chọn thì tích luôn ô đó, bỏ ô đó thì về Thông minh.
            Section("TimedRows");
            Header("TimedTitle", AutoSpec.Timed.Title);
            void PickTimed(bool fast)
            {
                s.Auto.FastFarm = fast;
                ShowCount(hpCount, s.Auto.PotionCount);
                ShowCount(mpCount, s.Auto.MpPotionCount);
                SyncMana();
                skillNote();
            }
            BoundCheck Choice(string label, bool fast, float padTop) => BoundCheckBox(cur, label, () => s.Auto.FastFarm == fast, _ => PickTimed(fast), 0,
                col.Row(padTop, AutoSpec.CheckH), FontSpec.Check, true, LineSpec.Check, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            const float gap = AutoSpec.PickGap;
            float[] px = AutoSpec.RepairX;
            Hint("TimedNote", AutoSpec.Timed.Note, col.Row(PadSpec.Block, LineSpec.Hint(1)));
            manaBoxes.Add(Choice(AutoSpec.Timed.Smart, false, gap));
            Hint("SmartNote", AutoSpec.Timed.SmartNote, col.Row(PadSpec.Line, LineSpec.Hint(1)), px[0]);
            manaBoxes.Add(Choice(AutoSpec.Timed.Fast, true, gap));
            Hint("FastNote", AutoSpec.Timed.FastNote, col.Row(PadSpec.Line, LineSpec.Hint(AutoSpec.Timed.FastNoteLines)), px[0], AutoSpec.Timed.FastNoteLines);

            // docs/app/auto-fight-original.md#tự-đổi-nhẫn-luyện-ngục: ô "Dùng cả nhẫn chưa khóa" chỉ hiện khi tích ô đổi nhẫn.
            Section("RingRow");
            CheckBox(cur, L.T("auto.window.ring"), s.Auto.SwapRing, 0, col.Row(AutoSpec.Timed.RingPad, AutoSpec.CheckH), v => s.Auto.SwapRing = v, FontSpec.Check, box, true,
                LineSpec.Check, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            Hint("RingNote", L.T("auto.window.ring_note"), col.Row(PadSpec.Line, LineSpec.Hint(1)), px[0]);
            Section("RingUnlockedRow", () => s.Auto.SwapRing);
            CheckBox(cur, L.T("auto.window.ring_unlocked"), s.Auto.SwapUnlockedRing, px[0], col.Row(gap, AutoSpec.CheckH),
                v => s.Auto.SwapUnlockedRing = v, FontSpec.Small, box, true, LineSpec.Small, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);

            Section("RepairHead");
            // Nhặt rương chuyển sang Cài đặt › NHẶT ĐỒ (chủ game chọn: nhặt sau mọi trận, đánh tay lẫn tự động); ở đây còn sửa đồ.
            Header("RepairTitle", L.T("auto.window.repair_title"));
            Hint("RepairNote", L.T("auto.window.pick_note"), col.Row(PadSpec.Block, LineSpec.Hint(1)));

            Section("RepairRow");
            CheckBox(cur, L.T("auto.window.repair"), s.Auto.Repair, 0, col.Row(gap, AutoSpec.CheckH), v => s.Auto.Repair = v, FontSpec.Check, box, true,
                LineSpec.Check, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);

            // Bảy ô sửa đồ: chỉ hiện khi tích "Tự sửa" (1.2.0 để mờ, U9; bản làm lại ẩn hẳn theo ý người dùng).
            Section("RepairSlotRows", () => s.Auto.Repair);
            col.Y += gap;
            IReadOnlyList<string> names = RepairParts;
            float slots = col.Y;
            for (int i = 0; i < names.Count; i++)
            {
                int bit = 1 << i;
                BoundCheckBox(cur, names[i], () => (s.Auto.RepairMask & bit) != 0,
                    v => s.Auto.RepairMask = v ? s.Auto.RepairMask | bit : s.Auto.RepairMask & ~bit,
                    px[i % AutoSpec.RepairColumns], slots + (AutoSpec.CheckH + gap) * (i / AutoSpec.RepairColumns), FontSpec.Small, true, LineSpec.Small,
                    TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            }
            col.Y = slots + (AutoSpec.CheckH + gap) * AutoSpec.RepairRows;
            sections[sections.Count - 1].Height = col.Y - sections[sections.Count - 1].Top;

            float contentH = 0;
            void Layout()
            {
                float y = 0;
                foreach (AutoSection x in sections)
                {
                    float open = x.Slide.Open, h = x.Height * open;
                    x.Placed = y;
                    x.Clip.gameObject.SetActive(open > 0);
                    x.Mask.enabled = x.Slide.Moving;
                    UiKit.Put(x.Clip, 0, y, w, h);
                    // Lúc thu lên các hàng trượt lên theo (phần dưới của khối ra trước), không chỉ bị cắt.
                    UiKit.Put(x.Inner, 0, -x.Top - (1 - open) * x.Height, w, 0);
                    y += h;
                }
                contentH = y;
                ContentHeight(c, contentH);
            }
            Layout();
            float Placed(float y)
            {
                for (int i = sections.Count - 1; i >= 0; i--)
                    if (y >= sections[i].Top) return sections[i].Placed + Mathf.Min(y - sections[i].Top, sections[i].Height * sections[i].Slide.Open);
                return y;
            }
            float target = scrollTo switch
            {
                ScrollSkill => Placed(skillTop),
                ScrollBottom => contentH,
                _ => 0,
            };
            scroll.verticalNormalizedPosition = contentH > scrollH ? 1 - Mathf.Clamp01(target / (contentH - scrollH)) : 1;

            RectTransform row = UiKit.Node(f, "Buttons", 0, extra, AutoSpec.Box.width, AutoSpec.Box.height);
            void Start() => PressStart(f, s, pct, mpPct, hpCount, mpCount, loss);
            int shown = -1;
            void Row()
            {
                int state = Hud.AutoFarm.Paused ? 2 : Hud.AutoFarm.Active ? 1 : 0;
                if (state == shown) return;
                shown = state;
                row.ClearChildren();
                if (state == 0)
                {
                    ColorBtn(row, AutoSpec.StartText, CommonSpec.Button.Blue, AutoSpec.Start, Start, AutoSpec.ButtonFont, TextDy.Button);
                    return;
                }
                Button left = ColorBtn(row, state == 2 ? AutoSpec.ResumeText : AutoSpec.StartText, CommonSpec.Button.Blue, AutoSpec.StartPair, Start,
                    AutoSpec.ButtonFont, TextDy.Button);
                if (state == 1)
                {
                    left.transition = Selectable.Transition.SpriteSwap;
                    left.spriteState = new SpriteState { disabledSprite = UiKit.Sliced(AutoSpec.StartDisabled, HudFrameSpec.Button.Slice) };
                    left.interactable = false;
                }
                ColorBtn(row, AutoSpec.StopText, CommonSpec.Button.Red, AutoSpec.StopPair, () => Hud.AutoStop(), AutoSpec.ButtonFont, TextDy.Button);
            }
            Row();
            f.gameObject.AddComponent<AutoWindowTick>().Tick = () =>
            {
                long t = GameClock.UtcNowMs;
                line1.text = clock.Line1(t);
                line2.text = clock.Line2(t);
                bool moved = false;
                foreach (AutoSection x in sections)
                    if (x.Shown != null)
                        moved |= x.Slide.Step(x.Shown(), GameClock.UnscaledDeltaTime, AutoSpec.SlideSeconds, GameClock.Frozen || x == sections[0]);
                if (moved) Layout();
                Row();
            };
        }

        /// <summary>Đọc hai ô số bình mỗi trận (ô tối đa để trống: <paramref name="emptyMax"/>), viết lại số đã kẹp.</summary>
        static (int min, int max) ReadCount((InputField min, InputField max) fields, int emptyMax)
        {
            (int min, int max) count = AutoPieces.PotionCount(fields.min.text, fields.max.text, emptyMax);
            ShowCount(fields, count);
            return count;
        }

        static void ShowCount((InputField min, InputField max) fields, (int min, int max) count)
        {
            fields.min.text = count.min.ToString();
            fields.max.text = count.max.ToString();
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Qua các bước kiểm thì <c>sqg.run</c> 0x2798624 đọc ô % (<c>sqa.a(String, 30)</c>: rỗng → 30, bản làm lại 50; kẹp 1…100), viết số đã
        /// kẹp lại vào ô, rồi bắt đầu và đóng cửa sổ. Ô thua đọc như vậy (rỗng → 10, kẹp 0…999).</summary>
        void PressStart(RectTransform f, HudState s, InputField pct, InputField mpPct, (InputField min, InputField max) hpCount,
            (InputField min, InputField max) mpCount, InputField loss)
        {
            var ids = new List<int>();
            foreach (AutoState.AutoMob m in s.Auto.Mobs)
                if (m.Selected) ids.Add(m.Id);
            int percent = AutoPieces.PotionPct(pct != null ? pct.text : null, AutoFarmSpec.Window.HpEmpty);
            // Ô % mana đọc như ô % máu nhưng rỗng → 30, lưu trước khi bắt đầu để trận đầu đã dùng ngưỡng mới.
            int mp = AutoPieces.PotionPct(mpPct != null ? mpPct.text : null);
            s.Auto.MpPotionPct = mp;
            if (mpPct != null) mpPct.text = mp.ToString();
            // Các ô số bình đọc cùng lúc (rỗng → máu 1 và 3, mana 1 và 10; tối đa không dưới tối thiểu), viết lại số đã kẹp.
            s.Auto.PotionCount = ReadCount(hpCount, AutoPlaySpec.PotionCount.DefaultMax);
            s.Auto.MpPotionCount = ReadCount(mpCount, AutoPlaySpec.PotionCount.DefaultManaMax);
            int lossLimit = AutoSettings.ReadLossLimit(loss != null ? loss.text : null);
            s.Auto.LossLimit = lossLimit;
            if (loss != null) loss.text = lossLimit.ToString();
            AutoSettings settings = AutoSettings.From(Hud.AutoFarm.Play, ids);
            settings.PotionPct = percent;
            settings.LossLimit = lossLimit;
            string r = Hud.AutoStart(settings);
            if (r == null)
            {
                s.Auto.PotionPct = percent;
                if (pct != null) pct.text = percent.ToString();
                Close();
            }
            else if (r.Length > 0) UiKit.Toast(f, r);
        }

        /// <summary>Hàng nút, hai dòng giờ dựng lại mỗi khung hình (<c>sqa.act</c> 0x27b648c gọi <c>k()</c>).</summary>
        sealed class AutoWindowTick : MonoBehaviour
        {
            public Action Tick;

            void Update() => Tick?.Invoke();
        }

        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động: chưởng tự đánh dùng (người dùng 06/12, tích nhiều từ 11/12), dựng như dải kỹ năng
        // 1.2.0: icon các kỹ năng đã học, ô tích dưới icon, tích nhiều được, chạm lại thì bỏ; dòng dưới nói các chưởng đã tích.
        /// <summary>Trả việc viết lại dòng ghi chú (đổi theo mục Luyện Ngục).</summary>
        Action SkillRow(RectTransform c, HudState s, float w, AutoColumn col, Action<string, string> header)
        {
            header("SkillTitle", SkillSpec.Title);
            TextStyle hint = TextStyle.Body(FontSpec.Hint, AutoHintInk, TextAnchor.UpperLeft).Wrapped();
            UiKit.Txt(c, "SkillHint", SkillSpec.Hint, hint, 0, col.Row(PadSpec.Hint, LineSpec.Hint(2)) + TextDy.Hint, w, LineSpec.Hint(2));
            List<OwnedSkill> learned = s.Auto.Skills;
            if (learned.Count == 0)
            {
                s.Auto.PickedSkills.Clear();
                UiKit.Txt(c, "NoSkill", SkillTreeSpec.Auto.NoneLearned, hint, 0, col.Row(PadSpec.Block, LineSpec.Hint(1)) + TextDy.Hint, w, LineSpec.Hint(1));
                return () => { };
            }
            // Chưởng đã tích nhưng không còn học (tẩy điểm kỹ năng): bỏ tích, để dòng ghi chú đếm đúng và học lại không tự tích.
            s.Auto.PickedSkills.RemoveAll(id => !learned.Exists(o => o.Id == id));
            bool NoPump() => s.Auto.FastFarm && s.Auto.NoPumpPicked;
            string Note()
            {
                List<int> picked = s.Auto.PickedSkills;
                if (NoPump()) return SkillSpec.NoPump;
                return picked.Count == 0 ? SkillSpec.None
                    : picked.Count == 1 ? SkillRules.Note(learned, SkillTreeData.Tree, picked[0]) : SkillSpec.Many(picked.Count);
            }
            float strip = col.Row(PadSpec.Block, SkillSpec.StripH);
            var boxes = new List<Image>();
            Text note = null;
            void Write()
            {
                note.text = Note();
                note.color = NoPump() ? AutoWarnInk : AutoHintInk;
            }
            for (int i = 0; i < learned.Count; i++)
            {
                int id = learned[i].Id;
                float x = SkillSpec.Step * i;
                Image icon = UiKit.Img(c, "Skill " + id, "", x, strip, SkillSpec.Size, SkillSpec.Size);
                string key = SkillTab.IconPrefix + id / SkillSpec.Divisor;
                icon.sprite = BattleArt.Load() != null ? BattleArt.Load().Cell(key, SkillTab.IconStrip, 1, id % SkillSpec.Divisor, 0) : null;
                icon.color = icon.sprite != null ? Color.white : HudColorSpec.MissingSprite;
                Image check = UiKit.Img(c, "SkillCheck " + id, s.Auto.PickedSkills.Contains(id) ? AutoSpec.CheckOn : AutoSpec.CheckOff, x + SkillSpec.CheckDx,
                    strip + SkillSpec.CheckDy, SkillSpec.CheckSize, SkillSpec.CheckSize);
                boxes.Add(check);
                void Pick()
                {
                    s.Auto.PickSkill(id);
                    for (int j = 0; j < boxes.Count; j++) UiKit.SetSprite(boxes[j], s.Auto.PickedSkills.Contains(learned[j].Id) ? AutoSpec.CheckOn : AutoSpec.CheckOff);
                    Write();
                }
                UiKit.Click(icon, Pick).transition = Selectable.Transition.None;
                UiKit.Click(check, Pick).transition = Selectable.Transition.None;
            }
            note = UiKit.Txt(c, "SkillNote", Note(), hint, 0, col.Row(PadSpec.Line, LineSpec.Hint(1)) + TextDy.Hint, w, LineSpec.Hint(1));
            Write();
            return Write;
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Một dòng quái: nền trong suốt cả dòng là nút (chạm đâu cũng chọn / bỏ, qua <paramref name="pick"/>), trên đó ô tích,
        /// icon hệ, hình quái, tên. Trả ô tích để cửa sổ vẽ lại khi chọn loại khác.</summary>
        static Image MobRow(RectTransform list, AutoState.AutoMob m, float top, float w, Action<AutoState.AutoMob> pick)
        {
            string label = $"{m.Name} (Lv.{m.Level})";
            Image row = UiKit.Image("MobRow " + label, list, new Color(1, 1, 1, 0));
            UiKit.Put(row.rectTransform, AutoSpec.MobX, top, w - 2 * AutoSpec.MobX, RowSpec.H);
            Transform r = row.transform;
            float x0 = AutoSpec.MobX;
            Image check = UiKit.Img(r, "Check " + label, m.Selected ? AutoSpec.CheckOn : AutoSpec.CheckOff, 0, RowSpec.CheckDy, AutoSpec.CheckH, AutoSpec.CheckH);
            int icon = MobLabel.ElementIcon(m.Element);
            if (icon >= 0 && icon < CommonSpec.ElementCells)
            {
                Image el = UiKit.Img(r, "Element", CommonSpec.Elements, RowSpec.ElementX - x0, (RowSpec.H - RowSpec.ElementSize) / 2, RowSpec.ElementSize,
                    RowSpec.ElementSize);
                if (HudArt.Current != null && HudArt.Current.Cell(CommonSpec.Elements, CommonSpec.ElementCells, icon) is Sprite cell) el.sprite = cell;
            }
            MobImage(r, m, RowSpec.ImageX - x0, 0, RowSpec.ImageW, RowSpec.ImageH);
            Text name = UiKit.Txt(r, "Name", label, TextStyle.Heading(FontSpec.Check, Ink, TextAnchor.MiddleLeft), RowSpec.NameX - x0,
                (RowSpec.H - LineSpec.Check) / 2 + TextDy.Check, w - RowSpec.NameX - AutoSpec.MobX, LineSpec.Check);
            name.raycastTarget = false;
            UiKit.Click(row, () => pick(m)).transition = Selectable.Transition.None;
            return check;
        }

        /// <summary>Hình quái: bước đầu của động tác 0 tấm đi (<c>sprite + 1</c>; thiếu thì tấm cục theo hệ, như hộp VS), thu vừa ô
        /// <paramref name="bw"/> × <paramref name="bh"/> theo khung bao các mảnh (giữ tỉ lệ), giữa ngang và giữa dọc.</summary>
        static void MobImage(Transform parent, AutoState.AutoMob m, float x, float y, float bw, float bh)
        {
            Image holder = UiKit.Image("MobImage", parent, new Color(1, 1, 1, 0));
            holder.raycastTarget = false;
            UiKit.Put(holder.rectTransform, x, y, bw, bh);
            MapEntityArt art = MapEntityArt.Load();
            if (art == null || m.Sprite <= 0 && m.Element < 0) return;
            int sheet = m.Sprite + MapEntityViewSpec.Mob.WalkSheetOffset;
            FxSheet fx = m.Sprite > 0 ? art.Fx(sheet) : null;
            if (fx == null) fx = art.Fx(sheet = MobLabel.BlobSheet(m.Element));
            FxAction a = fx?.Action(0);
            Texture2D tex = art.Picture(sheet);
            if (a == null || tex == null || a.Steps.Length == 0) return;
            int step = Math.Max(0, a.StepAt(0));
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (FxPiece p in a.Steps[step])
            {
                FxFrame fr = fx.Frames[p.Frame];
                if (fr.Width == 0 || fr.Height == 0) continue;
                x0 = Mathf.Min(x0, p.Dx); y0 = Mathf.Min(y0, p.Dy);
                x1 = Mathf.Max(x1, p.Dx + fr.Width); y1 = Mathf.Max(y1, p.Dy + fr.Height);
            }
            if (x1 <= x0 || y1 <= y0) return;
            // FxView vẽ mảnh ở (Dx, −Dy) · PixelScale · unit (điểm canvas); chọn unit để khung bao vừa ô (đơn vị stage).
            float k = Mathf.Min(bw / (x1 - x0), bh / (y1 - y0)) / FxViewSpec.PixelScale;
            float unit = k * HudStageSpec.Scale, px = FxViewSpec.PixelScale * k;
            var view = new FxView("Mob", holder.rectTransform, fx, tex, unit);
            view.Show(a, step, false);
            float left = (bw - (x1 - x0) * px) / 2 - x0 * px, top = (bh - (y1 - y0) * px) / 2 - y0 * px;
            view.Root.anchoredPosition = new Vector2(left, -top) * HudStageSpec.Scale;
        }

        /// <summary>Ô tích đọc giá trị từ ngoài (<see cref="Sync"/> sau khi giá trị đổi không qua ô, như <c>setChecked</c> của scene2d),
        /// tắt được như <c>Touchable.disabled</c> + alpha cả ô lẫn chữ.</summary>
        sealed class BoundCheck
        {
            public Image Box;
            public Text Label;
            public Func<bool> Get;
            public string On = CommonSpec.Check.On, Off = CommonSpec.Check.Off;

            public void Sync() => UiKit.SetSprite(Box, Get() ? On : Off);

            // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U9): sql.b() 0x27cefd0. Chữ mờ hai lần
            // (0,35 · 0,35): ảnh window-3/4 cho chữ "Nón" đậm nhất 217 trên nền 245, đúng 0,1225 của mực 0b1b59; ô ảnh đúng 0,35.
            public void Enable(bool on)
            {
                float a = on ? 1 : HudColorSpec.DisabledAlpha;
                Box.color = new Color(Box.color.r, Box.color.g, Box.color.b, a);
                Box.raycastTarget = on;
                if (Label == null) return;
                Label.color = new Color(Label.color.r, Label.color.g, Label.color.b, a * a);
                Label.raycastTarget = on;
            }
        }

        static BoundCheck BoundCheckBox(Transform parent, string label, Func<bool> get, Action<bool> set, float x, float y,
            float size = CommonSpec.Check.FontSize, bool bold = false, float labelH = CommonSpec.Check.LabelH, float labelDy = 0,
            string onArt = CommonSpec.Check.On, string offArt = CommonSpec.Check.Off)
        {
            const float box = CommonSpec.Check.Box;
            var k = new BoundCheck { Get = get, On = onArt, Off = offArt };
            k.Box = UiKit.Img(parent, "Check " + label, get() ? onArt : offArt, x, y, box, box);
            k.Label = UiKit.Txt(parent, "CheckLabel " + label, label, new TextStyle(size, Ink, bold, TextAnchor.MiddleLeft),
                x + box + CommonSpec.Check.LabelGap, y + box / 2 - labelH / 2 + labelDy, CommonSpec.Check.LabelW, labelH);
            void Toggle()
            {
                set(!get());
                k.Sync();
            }
            UiKit.Click(k.Box, Toggle);
            UiKit.Click(k.Label, Toggle).transition = Selectable.Transition.None;
            return k;
        }
    }
}
