using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.AutoFarm;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using AutoSpec = Games.UI.Specs.HudAutoSpec;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using LevelSpec = Games.UI.Specs.HudAutoSpec.Level;
using RowSpec = Games.UI.Specs.HudAutoSpec.MobRow;
using FontSpec = Games.UI.Specs.HudAutoSpec.Font;
using LineSpec = Games.UI.Specs.HudAutoSpec.Line;
using PadSpec = Games.UI.Specs.HudAutoSpec.Pad;
using TextDy = Games.UI.Specs.HudAutoSpec.TextDy;
using Levels = Games.Core.Battle.Rules.AutoPlaySpec.Levels;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        static readonly Color AutoHeaderInk = UiColor.Of(Palette.Auto.Header), AutoRuleInk = UiColor.Of(Palette.Auto.Rule),
            AutoHintInk = UiColor.Of(Palette.Auto.Hint), AutoStatusInk = UiColor.Of(Palette.Green);

        /// <summary>Các mục để mock cuộn tới: <c>level</c> (Mức tự đánh rồi bình máu, mana), <c>bottom</c> (nhặt, sửa).</summary>
        public const string AutoScrollLevel = "level", AutoScrollBottom = "bottom";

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

        // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động
        public void Auto(string scrollTo = null)
        {
            HudState s = _hud.State;
            const float w = AutoSpec.W;
            bool portrait = StageMode.Portrait;
            (int sw, int sh) = StageSize.Current();
            float extra = portrait ? AutoSpec.Portrait.Extra(sh) : 0, scrollH = AutoSpec.ScrollH + extra;
            RectTransform f = portrait
                ? Win("Auto", "Tự động", FromStage(HudPortraitDialogSpec.Box(AutoSpec.Box.width, AutoSpec.Box.height + extra, sw, sh)))
                : Win("Auto", "Tự động", AutoSpec.Box);
            RectTransform c = Scroll(f, "Body", AutoSpec.ScrollX, AutoSpec.ScrollY, w, scrollH, out ScrollRect scroll);
            var col = new AutoColumn();
            Text Hint(string name, string text, float y, float x = 0, int lines = 1) =>
                HudUi.Para(c, name, text, FontSpec.Hint, AutoHintInk, false, TextAnchor.UpperLeft, x, y + TextDy.Hint, w - x, LineSpec.Hint(lines));
            void Header(string name, string text)
            {
                float y = col.Row(PadSpec.Header, AutoSpec.Header.H);
                HudUi.Txt(c, name, text, FontSpec.Header, AutoHeaderInk, true, TextAnchor.UpperLeft, 0, y + TextDy.Header, w, LineSpec.Header);
                Image rule = UiKit.Image(name + " Rule", c, AutoRuleInk);
                rule.raycastTarget = false;
                HudUi.Put(rule.rectTransform, 0, y + LineSpec.Header + AutoSpec.Header.RuleGap, w, AutoSpec.Header.RuleH);
            }
            _hud.AutoWindowOpened();
            long now = GameClock.UtcNowMs;
            Text line1 = HudUi.Txt(c, "Status", _hud.AutoFarm.Clock.Line1(now), FontSpec.Status, AutoStatusInk, true, TextAnchor.UpperLeft, 0,
                col.Row(PadSpec.Status, LineSpec.Status) + TextDy.Status, w, LineSpec.Status);
            Text line2 = Hint("Second", _hud.AutoFarm.Clock.Line2(now), col.Row(PadSpec.Line, LineSpec.Hint(1)));
            Hint("StopNote", "Chỉ tự dừng khi hết giờ tự động.", col.Row(PadSpec.Line, LineSpec.Hint(1)));

            Header("MobsTitle", "Quái đánh");
            Hint("MobsHint", "Quái của bản đồ đang đứng, tích để chọn.", col.Row(PadSpec.Hint, LineSpec.Hint(1)));
            float mobs = col.Row(PadSpec.Block, AutoSpec.MobsH);
            HudUi.Nine(c, "Mobs", AutoSpec.MobsPanel, AutoSpec.MobsPanelSlice, 0, mobs, w, AutoSpec.MobsH);
            // Game gốc xếp chữ này dọc từng ký tự (lỗi của bản gốc, ảnh window-1); bản làm lại giữ một dòng ngang.
            if (s.AutoMobs.Count == 0)
                Hint("NoMobs", "Bản đồ này không có quái thường.", mobs + AutoSpec.NoMobsDy, AutoSpec.NoMobsX);
            else
            {
                // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: mỗi quái một dòng [ô tích][icon hệ][hình][tên], chạm
                // chỗ nào trên dòng cũng tích / bỏ; ScrollPane riêng vừa đúng 4 dòng, lề trên dưới bằng nhau, ít dòng thì nằm giữa khung.
                const float viewH = RowSpec.ViewH;
                RectTransform list = Scroll(c, "MobList", 0, mobs + RowSpec.Pad, w, viewH, out _);
                float total = RowSpec.Step * s.AutoMobs.Count - RowSpec.Gap, first = Mathf.Max(0, (viewH - total) / 2);
                for (int i = 0; i < s.AutoMobs.Count; i++)
                    MobRow(list, s.AutoMobs[i], first + RowSpec.Step * i, w);
                ContentHeight(list, Mathf.Max(viewH, total));
            }

            float levelTop = col.Y;
            LevelRow(c, s, w, col, Header);

            // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng: không dải kỹ năng, không mục thứ tự ăn quân (người dùng
            // 04/12); hai hàng bình máu / bình mana.
            Header("PotionTitle", "Bình máu, mana");
            const float box = CommonSpec.Check.Box;
            InputField PotionRow(string name, string label, bool on, Action<bool> changed, int pctValue, float padTop)
            {
                float y = col.Row(padTop, AutoSpec.PotionRowH);
                CheckBox(c, label, on, 0, y + (AutoSpec.PotionRowH - box) / 2, changed, FontSpec.Check, box, true, LineSpec.Check, TextDy.Check,
                    AutoSpec.CheckOn, AutoSpec.CheckOff);
                // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U6, U7): chỉ nhận 0–9, đọc lúc Bắt đầu.
                InputField field = Field(c, name, "", AutoSpec.PercentMax, AutoSpec.Potions.X, y, AutoSpec.PercentW, AutoSpec.PotionRowH,
                    AutoSpec.PercentField, AutoSpec.PercentSlice);
                field.text = pctValue.ToString();
                field.characterValidation = InputField.CharacterValidation.None;
                field.onValidateInput = (text, at, ch) => AutoPieces.PotionChar(ch) ? ch : '\0';
                if (field.textComponent != null)
                {
                    if (HudUi.Art != null && HudUi.Art.heading != null) field.textComponent.font = HudUi.Art.heading;
                    field.textComponent.fontSize = Mathf.RoundToInt(AutoSpec.PercentFont * HudStageSpec.Scale);
                    field.textComponent.alignment = TextAnchor.MiddleCenter;
                    field.textComponent.rectTransform.anchoredPosition += new Vector2(0, -TextDy.Field * HudStageSpec.Scale);
                }
                HudUi.Txt(c, name + "Sign", "%", FontSpec.Check, Ink, true, TextAnchor.UpperLeft, AutoSpec.Potions.X + AutoSpec.PercentW + AutoSpec.PercentSignGap,
                    y + (AutoSpec.PotionRowH - LineSpec.Check) / 2 + TextDy.Check, w, LineSpec.Check);
                return field;
            }
            InputField pct = PotionRow("Percent", AutoSpec.Potions.Hp, s.AutoPotion, v => s.AutoPotion = v, s.AutoPotionPct, PadSpec.Block);
            InputField mpPct = PotionRow("MpPercent", AutoSpec.Potions.Mp, s.AutoMpPotion, v => s.AutoMpPotion = v, s.AutoMpPotionPct,
                AutoSpec.Potions.RowPad);

            Header("PickTitle", "Nhặt rương, sửa đồ (miễn phí)");
            const float gap = AutoSpec.PickGap;
            Hint("PickNote", "Làm sau mỗi trận tự động. Đổi là có hiệu lực ngay, không tốn thêm giờ.", col.Row(PadSpec.Block, LineSpec.Hint(1)));
            CheckBox(c, "Tự nhặt rương rơi trong tầm", s.AutoPickChest, 0, col.Row(gap, AutoSpec.CheckH), v => s.AutoPickChest = v, FontSpec.Check, box,
                true, LineSpec.Check, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U9): sql.b() 0x27cefd0, "Tự sửa" tắt thì 7 ô
            // Touchable.disabled + alpha 0,35 (cả ô lẫn chữ).
            var parts = new List<BoundCheck>();
            CheckBox(c, "Tự sửa đồ hỏng sau trận", s.AutoRepair, 0, col.Row(gap, AutoSpec.CheckH), v =>
            {
                s.AutoRepair = v;
                foreach (BoundCheck p in parts) p.Enable(v);
            }, FontSpec.Check, box, true, LineSpec.Check, TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            col.Y += gap;
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = AutoSpec.RepairX;
            float slots = col.Y;
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                BoundCheck b = BoundCheckBox(c, names[i], () => (s.AutoRepairMask & bit) != 0,
                    v => s.AutoRepairMask = v ? s.AutoRepairMask | bit : s.AutoRepairMask & ~bit,
                    px[i % AutoSpec.RepairColumns], slots + (AutoSpec.CheckH + gap) * (i / AutoSpec.RepairColumns), FontSpec.Small, true, LineSpec.Small,
                    TextDy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
                b.Enable(s.AutoRepair);
                parts.Add(b);
            }
            col.Y = slots + (AutoSpec.CheckH + gap) * AutoSpec.RepairRows;
            float contentH = col.Y;
            ContentHeight(c, contentH);
            float target = scrollTo switch
            {
                AutoScrollLevel => levelTop,
                AutoScrollBottom => contentH,
                _ => 0,
            };
            scroll.verticalNormalizedPosition = contentH > scrollH ? 1 - Mathf.Clamp01(target / (contentH - scrollH)) : 1;

            RectTransform row = HudUi.Node(f, "Buttons", 0, extra, AutoSpec.Box.width, AutoSpec.Box.height);
            void Start() => PressStart(f, s, pct, mpPct);
            int shown = -1;
            void Row()
            {
                int state = _hud.AutoFarm.Paused ? 2 : _hud.AutoFarm.Active ? 1 : 0;
                if (state == shown) return;
                shown = state;
                DestroyChildren(row);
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
                    left.spriteState = new SpriteState { disabledSprite = HudUi.Sliced(AutoSpec.StartDisabled, HudFrameSpec.Button.Slice) };
                    left.interactable = false;
                }
                ColorBtn(row, AutoSpec.StopText, CommonSpec.Button.Red, AutoSpec.StopPair, () => _hud.AutoStop(), AutoSpec.ButtonFont, TextDy.Button);
            }
            Row();
            f.gameObject.AddComponent<AutoWindowTick>().Tick = () =>
            {
                long t = GameClock.UtcNowMs;
                line1.text = _hud.AutoFarm.Clock.Line1(t);
                line2.text = _hud.AutoFarm.Clock.Line2(t);
                Row();
            };
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Qua các bước kiểm thì <c>sqg.run</c> 0x2798624 đọc ô % (<c>sqa.a(String, 30)</c>: rỗng → 30, kẹp 1…100), viết số đã
        /// kẹp lại vào ô, rồi bắt đầu và đóng cửa sổ.</summary>
        void PressStart(RectTransform f, HudState s, InputField pct, InputField mpPct)
        {
            var ids = new List<int>();
            foreach (HudState.AutoMob m in s.AutoMobs)
                if (m.Selected) ids.Add(m.Id);
            int percent = AutoPieces.PotionPct(pct != null ? pct.text : null);
            // Ô % mana đọc như ô % máu (rỗng → 30, kẹp 1…100), lưu trước khi bắt đầu để trận đầu đã dùng ngưỡng mới.
            int mp = AutoPieces.PotionPct(mpPct != null ? mpPct.text : null);
            s.AutoMpPotionPct = mp;
            if (mpPct != null) mpPct.text = mp.ToString();
            AutoSettings settings = AutoSettings.From(_hud.AutoFarm.Play, ids);
            settings.PotionPct = percent;
            string r = _hud.AutoStart(settings);
            if (r == null)
            {
                s.AutoPotionPct = percent;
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

        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động: chọn một trong hai mức. Phần thêm của bản làm lại, dựng như một mục 1.2.0
        // (tiêu đề nâu có gạch, ô tích chelthm16, lời chú xám).
        void LevelRow(RectTransform c, HudState s, float w, AutoColumn col, Action<string, string> header)
        {
            header("LevelTitle", "Mức tự đánh");
            float y = col.Row(PadSpec.Block, AutoSpec.CheckH);
            var boxes = new Image[Levels.Names.Length];
            const float box = CommonSpec.Check.Box;
            for (int i = 0; i < boxes.Length; i++)
            {
                int level = i;
                float x = LevelSpec.ChoiceX[i];
                boxes[i] = HudUi.Img(c, "LevelCheck " + i, s.AutoLevel == level ? AutoSpec.CheckOn : AutoSpec.CheckOff, x, y, box, box);
                Text label = HudUi.Txt(c, "LevelLabel " + i, Levels.Names[i], FontSpec.Check, Ink, true, TextAnchor.MiddleLeft,
                    x + box + CommonSpec.Check.LabelGap, y + box / 2 - LineSpec.Check / 2 + TextDy.Check, LevelSpec.LabelW, LineSpec.Check);
                void Pick()
                {
                    s.AutoLevel = level;
                    for (int j = 0; j < boxes.Length; j++) HudUi.SetSprite(boxes[j], s.AutoLevel == j ? AutoSpec.CheckOn : AutoSpec.CheckOff);
                }
                HudUi.Click(boxes[i], Pick);
                HudUi.Click(label, Pick).transition = Selectable.Transition.None;
            }
            HudUi.Para(c, "LevelHelp", "Thường: tự cân đổi viên, dùng kỹ năng hay uống bình, tránh nước để quái hạ mình. Thông minh: như Thường, tính " +
                "tiếp nước sau khi được đi tiếp và thử kỹ năng kỹ hơn.",
                FontSpec.Hint, AutoHintInk, false, TextAnchor.UpperLeft, 0, col.Row(PadSpec.Line, LineSpec.Hint(LevelSpec.HelpLines)) + TextDy.Hint, w,
                LineSpec.Hint(LevelSpec.HelpLines));
        }

        // docs/app/auto-fight-original.md#cửa-sổ-tự-động-theo-ý-người-dùng
        /// <summary>Một dòng quái: nền trong suốt cả dòng là nút (chạm đâu cũng tích / bỏ), trên đó ô tích, icon hệ, hình quái, tên.</summary>
        static void MobRow(RectTransform list, HudState.AutoMob m, float top, float w)
        {
            string label = $"{m.Name} (Lv.{m.Level})";
            Image row = UiKit.Image("MobRow " + label, list, new Color(1, 1, 1, 0));
            HudUi.Put(row.rectTransform, AutoSpec.MobX, top, w - 2 * AutoSpec.MobX, RowSpec.H);
            Transform r = row.transform;
            float x0 = AutoSpec.MobX;
            Image check = HudUi.Img(r, "Check " + label, m.Selected ? AutoSpec.CheckOn : AutoSpec.CheckOff, 0, RowSpec.CheckDy, AutoSpec.CheckH, AutoSpec.CheckH);
            int icon = MobLabel.ElementIcon(m.Element);
            if (icon >= 0 && icon < CommonSpec.ElementCells)
            {
                Image el = HudUi.Img(r, "Element", CommonSpec.Elements, RowSpec.ElementX - x0, (RowSpec.H - RowSpec.ElementSize) / 2, RowSpec.ElementSize,
                    RowSpec.ElementSize);
                if (HudUi.Art != null && HudUi.Art.Cell(CommonSpec.Elements, CommonSpec.ElementCells, icon) is Sprite cell) el.sprite = cell;
            }
            MobImage(r, m, RowSpec.ImageX - x0, 0, RowSpec.ImageW, RowSpec.ImageH);
            Text name = HudUi.Txt(r, "Name", label, FontSpec.Check, Ink, true, TextAnchor.MiddleLeft, RowSpec.NameX - x0,
                (RowSpec.H - LineSpec.Check) / 2 + TextDy.Check, w - RowSpec.NameX - AutoSpec.MobX, LineSpec.Check);
            name.raycastTarget = false;
            HudUi.Click(row, () =>
            {
                m.Selected = !m.Selected;
                HudUi.SetSprite(check, m.Selected ? AutoSpec.CheckOn : AutoSpec.CheckOff);
            }).transition = Selectable.Transition.None;
        }

        /// <summary>Hình quái: bước đầu của động tác 0 tấm đi (<c>sprite + 1</c>; thiếu thì tấm cục theo hệ, như hộp VS), thu vừa ô
        /// <paramref name="bw"/> × <paramref name="bh"/> theo khung bao các mảnh (giữ tỉ lệ), giữa ngang và giữa dọc.</summary>
        static void MobImage(Transform parent, HudState.AutoMob m, float x, float y, float bw, float bh)
        {
            Image holder = UiKit.Image("MobImage", parent, new Color(1, 1, 1, 0));
            holder.raycastTarget = false;
            HudUi.Put(holder.rectTransform, x, y, bw, bh);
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
    }
}
