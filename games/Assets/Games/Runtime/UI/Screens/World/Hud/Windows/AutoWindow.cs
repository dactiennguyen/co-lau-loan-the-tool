using System;
using System.Collections.Generic;
using Games.Core.Battle;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using AutoSpec = Games.UI.Specs.HudAutoSpec;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using PieceSpec = Games.UI.Specs.HudAutoSpec.Pieces;
using FontSpec = Games.UI.Specs.HudAutoSpec.Font;
using LineSpec = Games.UI.Specs.HudAutoSpec.Line;
using PadSpec = Games.UI.Specs.HudAutoSpec.Pad;
using Dy = Games.UI.Specs.HudAutoSpec.TextDy;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        static readonly Color AutoHeaderInk = UiColor.Of(Palette.Auto.Header), AutoRuleInk = UiColor.Of(Palette.Auto.Rule),
            AutoHintInk = UiColor.Of(Palette.Auto.Hint), AutoStatusInk = UiColor.Of(Palette.Green);

        /// <summary>Các mục để mock cuộn tới: <c>skills</c>, <c>checks</c>, <c>bottom</c> (như ảnh window-2, window-3, window-4).</summary>
        public const string AutoScrollSkills = "skills", AutoScrollChecks = "checks", AutoScrollBottom = "bottom";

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
            const float w = AutoSpec.W, scrollH = AutoSpec.ScrollH;
            RectTransform f = Win("Auto", "Tự động", AutoSpec.Box);
            RectTransform c = Scroll(f, "Body", AutoSpec.ScrollX, AutoSpec.ScrollY, w, scrollH, out ScrollRect scroll);
            var col = new AutoColumn();
            Text Hint(string name, string text, float y, float x = 0, int lines = 1) =>
                Hu.Para(c, name, text, FontSpec.Hint, AutoHintInk, false, TextAnchor.UpperLeft, x, y + Dy.Hint, w - x, LineSpec.Hint(lines));
            void Header(string name, string text)
            {
                float y = col.Row(PadSpec.Header, AutoSpec.Header.H);
                Hu.Txt(c, name, text, FontSpec.Header, AutoHeaderInk, true, TextAnchor.UpperLeft, 0, y + Dy.Header, w, LineSpec.Header);
                Image rule = UiKit.Image(name + " Rule", c, AutoRuleInk);
                rule.raycastTarget = false;
                Hu.Put(rule.rectTransform, 0, y + LineSpec.Header + AutoSpec.Header.RuleGap, w, AutoSpec.Header.RuleH);
            }
            _hud.AutoWindowOpened();
            long now = AutoBar.Now();
            Text line1 = Hu.Txt(c, "Status", MapAutoFarm.Clock.Line1(now), FontSpec.Status, AutoStatusInk, true, TextAnchor.UpperLeft, 0,
                col.Row(PadSpec.Status, LineSpec.Status) + Dy.Status, w, LineSpec.Status);
            Text line2 = Hint("Second", MapAutoFarm.Clock.Line2(now), col.Row(PadSpec.Line, LineSpec.Hint(1)));
            Hint("StopNote", "Chỉ tự dừng khi hết giờ tự động.", col.Row(PadSpec.Line, LineSpec.Hint(1)));

            Header("MobsTitle", "Quái đánh");
            Hint("MobsHint", "Quái của bản đồ đang đứng, tích để chọn.", col.Row(PadSpec.Hint, LineSpec.Hint(1)));
            float mobs = col.Row(PadSpec.Block, AutoSpec.MobsH);
            Hu.Nine(c, "Mobs", AutoSpec.MobsPanel, AutoSpec.MobsPanelSlice, 0, mobs, w, AutoSpec.MobsH);
            // Game gốc xếp chữ này dọc từng ký tự (lỗi của bản gốc, ảnh window-1); bản làm lại giữ một dòng ngang.
            if (s.AutoMobs.Count == 0)
                Hint("NoMobs", "Bản đồ này không có quái thường.", mobs + AutoSpec.NoMobsDy, AutoSpec.NoMobsX);
            else
            {
                // Mỗi quái một CheckBox (chạm ô hay chữ đều tích / bỏ), trong ScrollPane riêng: dòng thừa bị cắt và cuộn trong khung.
                const float clip = AutoSpec.MobsClip, viewH = AutoSpec.MobsH - 2 * clip;
                RectTransform list = Scroll(c, "MobList", 0, mobs + clip, w, viewH, out _);
                for (int i = 0; i < s.AutoMobs.Count; i++)
                {
                    HudState.AutoMob m = s.AutoMobs[i];
                    CheckBox(list, $"{m.Name} (Lv.{m.Level})", m.Selected, AutoSpec.MobX, AutoSpec.MobDy - clip + AutoSpec.MobStep * i,
                        v => m.Selected = v, FontSpec.Check, CommonSpec.Check.Box, true, LineSpec.Check, Dy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
                }
                ContentHeight(list, Mathf.Max(viewH, AutoSpec.MobStep * s.AutoMobs.Count));
            }

            Header("SkillTitle", "Kỹ năng và bình máu");
            Hint("SkillHint", "Kỹ năng tự dùng khi đủ nội lực, chọn 1.", col.Row(PadSpec.Hint, LineSpec.Hint(1)));
            float strip = col.Row(PadSpec.Block, AutoSpec.SkillStripH);
            Text skillNote = null;
            SkillTree tree = SkillTreeData.Tree;
            List<OwnedSkill> learned = s.AutoSkills;
            var boxes = new List<Image>();
            for (int i = 0; i < learned.Count; i++)
            {
                int id = learned[i].Id;
                string sheet = AutoSpec.SkillSheet + Mathf.Clamp(id / AutoSpec.SkillSheetDivisor, 1, AutoSpec.SkillSheetCount);
                Image icon = Hu.Img(c, "Skill " + i, sheet, AutoSpec.SkillStep * i, strip, AutoSpec.SkillSize, AutoSpec.SkillSize);
                if (Hu.Art != null && Hu.Art.Cell(sheet, AutoSpec.SkillCells, id % AutoSpec.SkillSheetDivisor) is Sprite cell) icon.sprite = cell;
                Image check = Hu.Img(c, "SkillCheck " + i, s.AutoSkill == id ? AutoSpec.CheckOn : AutoSpec.CheckOff, AutoSpec.SkillStep * i + AutoSpec.SkillCheckDx,
                    strip + AutoSpec.SkillCheckDy, AutoSpec.SkillCheckSize, AutoSpec.SkillCheckSize);
                boxes.Add(check);
                void Pick()
                {
                    s.AutoSkill = SkillRules.Toggle(s.AutoSkill, id);
                    for (int j = 0; j < boxes.Count; j++) Hu.SetSprite(boxes[j], s.AutoSkill == learned[j].Id ? AutoSpec.CheckOn : AutoSpec.CheckOff);
                    if (skillNote != null) skillNote.text = SkillRules.Note(s.Skills, tree, s.AutoSkill);
                }
                Hu.Click(icon, Pick);
                Hu.Click(check, Pick);
            }
            if (learned.Count == 0)
            {
                s.AutoSkill = SkillTreeSpec.Auto.None;
                Hint("NoSkill", SkillTreeSpec.Auto.NoneLearned, strip + AutoSpec.NoSkillDy);
            }
            skillNote = Hint("SkillNote", SkillRules.Note(s.Skills, tree, s.AutoSkill), col.Row(PadSpec.SkillNote, LineSpec.Hint(1)));
            float potion = col.Row(PadSpec.Potion, AutoSpec.PotionRowH);
            const float box = CommonSpec.Check.Box;
            CheckBox(c, "Dùng bình máu khi HP dưới", s.AutoPotion, 0, potion + (AutoSpec.PotionRowH - box) / 2, v => s.AutoPotion = v, FontSpec.Check, box, true,
                LineSpec.Check, Dy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U6, U7): chỉ nhận 0–9, đọc lúc Bắt đầu.
            InputField pct = Field(c, "Percent", "", AutoSpec.PercentMax, AutoSpec.PercentX, potion, AutoSpec.PercentW, AutoSpec.PotionRowH,
                AutoSpec.PercentField, AutoSpec.PercentSlice);
            pct.text = s.AutoPotionPct.ToString();
            pct.characterValidation = InputField.CharacterValidation.None;
            pct.onValidateInput = (text, at, ch) => AutoPieces.PotionChar(ch) ? ch : '\0';
            if (pct.textComponent != null)
            {
                if (Hu.Art != null && Hu.Art.heading != null) pct.textComponent.font = Hu.Art.heading;
                pct.textComponent.fontSize = Mathf.RoundToInt(AutoSpec.PercentFont * HudStageSpec.Scale);
                pct.textComponent.alignment = TextAnchor.MiddleCenter;
                pct.textComponent.rectTransform.anchoredPosition += new Vector2(0, -Dy.Field * HudStageSpec.Scale);
            }
            Hu.Txt(c, "PercentSign", "%", FontSpec.Check, Ink, true, TextAnchor.UpperLeft, AutoSpec.PercentX + AutoSpec.PercentW + AutoSpec.PercentSignGap,
                potion + (AutoSpec.PotionRowH - LineSpec.Check) / 2 + Dy.Check, w, LineSpec.Check);

            Header("PieceTitle", "Thứ tự ưu tiên ăn quân");
            PieceOrder(f, c, s, w, col);

            Header("PickTitle", "Nhặt rương, sửa đồ (miễn phí)");
            const float gap = AutoSpec.PickGap;
            Hint("PickNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", col.Row(PadSpec.Block, LineSpec.Hint(1)));
            CheckBox(c, "Tự nhặt rương rơi trong tầm", s.AutoPickChest, 0, col.Row(gap, AutoSpec.CheckH), v => s.AutoPickChest = v, FontSpec.Check, box,
                true, LineSpec.Check, Dy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U9): sql.b() 0x27cefd0, "Tự sửa" tắt thì 7 ô
            // Touchable.disabled + alpha 0,35 (cả ô lẫn chữ).
            var parts = new List<BoundCheck>();
            CheckBox(c, "Tự sửa đồ hỏng sau trận", s.AutoRepair, 0, col.Row(gap, AutoSpec.CheckH), v =>
            {
                s.AutoRepair = v;
                foreach (BoundCheck p in parts) p.Enable(v);
            }, FontSpec.Check, box, true, LineSpec.Check, Dy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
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
                    Dy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
                b.Enable(s.AutoRepair);
                parts.Add(b);
            }
            col.Y = slots + (AutoSpec.CheckH + gap) * AutoSpec.RepairRows;
            float contentH = col.Y;
            ContentHeight(c, contentH);
            float target = scrollTo switch
            {
                AutoScrollSkills => AutoSpec.ScrollTo.Skills,
                AutoScrollChecks => AutoSpec.ScrollTo.Checks,
                AutoScrollBottom => contentH,
                _ => 0,
            };
            scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(target / (contentH - scrollH));

            RectTransform row = Hu.Node(f, "Buttons", 0, 0, AutoSpec.Box.width, AutoSpec.Box.height);
            void Start() => PressStart(f, s, pct);
            int shown = -1;
            void Row()
            {
                int state = MapAutoFarm.Paused ? 2 : MapAutoFarm.Active ? 1 : 0;
                if (state == shown) return;
                shown = state;
                DestroyChildren(row);
                if (state == 0)
                {
                    ColorBtn(row, AutoSpec.StartText, CommonSpec.Button.Blue, AutoSpec.Start, Start, AutoSpec.ButtonFont, Dy.Button);
                    return;
                }
                Button left = ColorBtn(row, state == 2 ? AutoSpec.ResumeText : AutoSpec.StartText, CommonSpec.Button.Blue, AutoSpec.StartPair, Start,
                    AutoSpec.ButtonFont, Dy.Button);
                if (state == 1)
                {
                    left.transition = Selectable.Transition.SpriteSwap;
                    left.spriteState = new SpriteState { disabledSprite = Hu.Sliced(AutoSpec.StartDisabled, HudFrameSpec.Button.Slice) };
                    left.interactable = false;
                }
                ColorBtn(row, AutoSpec.StopText, CommonSpec.Button.Red, AutoSpec.StopPair, () => _hud.AutoStop(), AutoSpec.ButtonFont, Dy.Button);
            }
            Row();
            f.gameObject.AddComponent<AutoWindowTick>().Tick = () =>
            {
                long t = AutoBar.Now();
                line1.text = MapAutoFarm.Clock.Line1(t);
                line2.text = MapAutoFarm.Clock.Line2(t);
                Row();
            };
        }

        // docs/app/auto-fight-original.md#bấm-bắt-đầu-sqaj-0x27b12d4
        /// <summary>Qua các bước kiểm thì <c>sqg.run</c> 0x2798624 đọc ô % (<c>sqa.a(String, 30)</c>: rỗng → 30, kẹp 1…100), viết số đã
        /// kẹp lại vào ô, rồi bắt đầu và đóng cửa sổ.</summary>
        void PressStart(RectTransform f, HudState s, InputField pct)
        {
            var ids = new List<int>();
            foreach (HudState.AutoMob m in s.AutoMobs)
                if (m.Selected) ids.Add(m.Id);
            int percent = AutoPieces.PotionPct(pct != null ? pct.text : null);
            AutoSettings settings = AutoSettings.From(AutoPlay.Settings, ids);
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

        // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U1–U5, U11); 1.2.0: com.g.b.sqs
        void PieceOrder(RectTransform f, RectTransform c, HudState s, float w, AutoColumn col)
        {
            Hu.Para(c, "PieceHelp", "Quân xếp trước được ưu tiên ăn trước. Chạm một quân rồi bấm \"< Trước\" / \"Sau >\" để dời.", FontSpec.Hint,
                AutoHintInk, false, TextAnchor.UpperLeft, 0, col.Row(PadSpec.Block, LineSpec.Hint(PieceSpec.HelpLines)) + Dy.Hint, w,
                LineSpec.Hint(PieceSpec.HelpLines));
            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            int chosen = -1;
            RectTransform row = Hu.Node(c, "Pieces", 0, col.Row(PieceSpec.RowPad, PieceSpec.RowH), w, PieceSpec.RowH);
            Text state = Hu.Para(c, "PieceState", "", FontSpec.Hint, AutoHintInk, false, TextAnchor.UpperLeft, 0, col.Row(PieceSpec.StatePad, LineSpec.Hint(1)) + Dy.Hint, w,
                LineSpec.Hint(1));
            BoundCheck rows45 = null, heart = null, beforeSkill = null;
            void Draw()
            {
                DestroyChildren(row);
                for (int i = 0; i < s.AutoPieceOrder.Length; i++)
                {
                    int piece = s.AutoPieceOrder[i], k = i;
                    float x = PieceSpec.Step * i + PieceSpec.ImageDx;
                    Image img = PieceIcon.Put(row, names[piece], piece, x, 0, PieceSpec.ImageSize);
                    Hu.Click(img, () => { chosen = AutoPieces.Tap(chosen, k); Draw(); }).transition = Selectable.Transition.None;
                    if (i == chosen) SkillFocus.Make(row).At(new Rect(x, 0, PieceSpec.ImageSize, PieceSpec.ImageSize));
                    Hu.Txt(row, "N" + i, (i + 1).ToString(), FontSpec.Small, Ink, true, TextAnchor.UpperCenter, PieceSpec.Step * i, PieceSpec.NumberY + Dy.Small,
                        PieceSpec.NumberW, PieceSpec.NumberH);
                }
                state.text = AutoPieces.State(s.AutoPieceOrder, chosen, s.AutoRows45, s.AutoHeartWhenLow, names, s.AutoRows45BeforeSkill);
            }
            Draw();
            void Move(int d)
            {
                if (chosen < 0)
                {
                    UiKit.Toast(f, AutoFarmSpec.Window.PickPieceFirst);
                    return;
                }
                int to = AutoPieces.Move(s.AutoPieceOrder, chosen, d);
                if (to == chosen) return;
                chosen = to;
                s.SaveAutoPieces();
                Draw();
            }
            float by = col.Row(PieceSpec.ButtonPad, PieceSpec.ButtonH);
            float[] bx = PieceSpec.ButtonX, bw = PieceSpec.ButtonW;
            ColorBtn(c, "< Trước", CommonSpec.Button.Blue, bx[0], by, bw[0], PieceSpec.ButtonH, () => Move(-1), AutoSpec.ButtonFont, Dy.Button);
            ColorBtn(c, "Sau >", CommonSpec.Button.Blue, bx[1], by, bw[1], PieceSpec.ButtonH, () => Move(1), AutoSpec.ButtonFont, Dy.Button);
            ColorBtn(c, "Mặc định", CommonSpec.Button.Blue, bx[2], by, bw[2], PieceSpec.ButtonH, () =>
            {
                AutoPieces.Reset(s.AutoPieceOrder, out s.AutoRows45, out s.AutoHeartWhenLow, out s.AutoRows45BeforeSkill);
                chosen = -1;
                s.SaveAutoPieces();
                rows45.Sync();
                heart.Sync();
                beforeSkill.Sync();
                Draw();
            }, AutoSpec.ButtonFont, Dy.Button);
            BoundCheck Box(string label, Func<bool> get, Action<bool> set) => BoundCheckBox(c, label, get, v =>
            {
                set(v);
                s.SaveAutoPieces();
                Draw();
            }, 0, col.Row(PieceSpec.CheckPad, AutoSpec.CheckH), FontSpec.Check, true, LineSpec.Check, Dy.Check, AutoSpec.CheckOn, AutoSpec.CheckOff);
            void Note(string name, string text) =>
                Hu.Para(c, name, text, FontSpec.Hint, AutoHintInk, false, TextAnchor.UpperLeft, PieceSpec.NoteX,
                    col.Row(PieceSpec.NotePad, LineSpec.Hint(PieceSpec.NoteLines)) + Dy.Hint, w - PieceSpec.NoteX, LineSpec.Hint(PieceSpec.NoteLines));
            rows45 = Box("Ưu tiên ăn hàng 4, 5 (được thêm lượt)", () => s.AutoRows45, v => s.AutoRows45 = v);
            Note("Rows45Note", "Bỏ tích: ăn đúng theo thứ tự trên, hàng 4, 5 chỉ dùng khi hai nước bằng điểm.");
            heart = Box("HP thấp thì ưu tiên ăn tim", () => s.AutoHeartWhenLow, v => s.AutoHeartWhenLow = v);
            // docs/app/auto-fight-original.md#bản-120-cửa-sổ-tự-động: ô mới của 1.2.0 (sqs.k / sqt.m), chỉ lưu giá trị.
            beforeSkill = Box("Ăn hàng 4, 5 trước khi dùng kỹ năng", () => s.AutoRows45BeforeSkill, v => s.AutoRows45BeforeSkill = v);
            Note("BeforeSkillNote", "Kỹ năng đủ nội lực mà có nước được thêm lượt thì đi nước đó trước, dùng kỹ năng ở lượt thêm.");
        }
    }
}
