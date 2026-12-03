using System.Collections.Generic;
using Games.Core.Skills;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using AutoSpec = Games.UI.Specs.HudAutoSpec;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using PieceSpec = Games.UI.Specs.HudAutoSpec.Pieces;
using LevelSpec = Games.UI.Specs.HudAutoSpec.Level;
using Levels = Games.Core.Specs.AutoAiSpec.Levels;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Auto(bool bottom = false, bool level = false)
        {
            HudState s = _hud.State;
            const float w = AutoSpec.W, scrollH = AutoSpec.ScrollH;
            RectTransform f = Win("Auto", "Tự động", AutoSpec.Box);
            RectTransform c = Scroll(f, "Body", AutoSpec.ScrollX, AutoSpec.ScrollY, w, scrollH, out ScrollRect scroll);
            Text L(string name, string text, float y, float x = 0, float h = AutoSpec.TextH, bool wrap = false) =>
                wrap ? Hu.Para(c, name, text, HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, x, y, w - x, h)
                     : Hu.Txt(c, name, text, HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, x, y, w - x, h);
            int sec = Mathf.Max(0, s.AutoSeconds);
            L("Status", $"Giờ tự động còn: {sec / 3600}:{sec % 3600 / 60:00}:{sec % 60:00}", AutoSpec.StatusY);
            L("Second", s.AutoFreeUsed >= 0 ? $"Miễn phí hôm nay: {s.AutoFreeUsed} / {s.AutoFreeMax} (đặt lại lúc 0:00)"
                : "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", AutoSpec.SecondY);
            L("MobsTitle", "Chọn quái đánh (bản đồ đang đứng):", AutoSpec.MobsTitleY);
            Panel(c, "Mobs", 0, AutoSpec.MobsY, w, AutoSpec.MobsH);
            if (s.AutoMobs.Count == 0)
                Hu.Txt(c, "NoMobs", "Bản đồ này không có quái thường.", HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, AutoSpec.NoMobsX,
                    AutoSpec.NoMobsY, w - AutoSpec.NoMobsPad, AutoSpec.TextH);
            for (int i = 0; i < s.AutoMobs.Count; i++)
            {
                HudState.AutoMob m = s.AutoMobs[i];
                CheckBox(c, $"{m.Name} (Lv.{m.Level})", m.Selected, AutoSpec.MobX, AutoSpec.MobTop + AutoSpec.MobStep * i, v => m.Selected = v);
            }
            L("SkillTitle", "Kỹ năng tự dùng khi đủ nội lực (chọn 1):", AutoSpec.SkillTitleY);
            Text skillNote = null;
            SkillTree tree = SkillTreeData.Tree;
            List<OwnedSkill> learned = s.AutoSkills;
            var boxes = new List<Image>();
            for (int i = 0; i < learned.Count; i++)
            {
                int id = learned[i].Id;
                string sheet = AutoSpec.SkillSheet + Mathf.Clamp(id / AutoSpec.SkillSheetDivisor, 1, AutoSpec.SkillSheetCount);
                Image icon = Hu.Img(c, "Skill " + i, sheet, AutoSpec.SkillStep * i, AutoSpec.SkillY, AutoSpec.SkillSize, AutoSpec.SkillSize);
                if (Hu.Art != null && Hu.Art.Cell(sheet, AutoSpec.SkillCells, id % AutoSpec.SkillSheetDivisor) is Sprite cell) icon.sprite = cell;
                Image box = Hu.Img(c, "SkillCheck " + i, s.AutoSkill == id ? CommonSpec.Check.On : CommonSpec.Check.Off, AutoSpec.SkillStep * i + AutoSpec.SkillCheckDx,
                    AutoSpec.SkillCheckY, AutoSpec.SkillCheckSize, AutoSpec.SkillCheckSize);
                boxes.Add(box);
                void Pick()
                {
                    s.AutoSkill = SkillRules.Toggle(s.AutoSkill, id);
                    for (int j = 0; j < boxes.Count; j++) Hu.SetSprite(boxes[j], s.AutoSkill == learned[j].Id ? CommonSpec.Check.On : CommonSpec.Check.Off);
                    if (skillNote != null) skillNote.text = SkillRules.Note(s.Skills, tree, s.AutoSkill);
                }
                Hu.Click(icon, Pick);
                Hu.Click(box, Pick);
            }
            if (learned.Count == 0)
            {
                s.AutoSkill = SkillTreeSpec.Auto.None;
                L("NoSkill", SkillTreeSpec.Auto.NoneLearned, AutoSpec.NoSkillY);
            }
            skillNote = L("SkillNote", SkillRules.Note(s.Skills, tree, s.AutoSkill), AutoSpec.SkillNoteY);
            CheckBox(c, "Dùng bình máu khi HP dưới", s.AutoPotion, 0, AutoSpec.PotionY, v => s.AutoPotion = v);
            InputField pct = TextField(c, "Percent", "", AutoSpec.PercentMax, AutoSpec.Percent);
            pct.text = s.AutoPotionPct.ToString();
            pct.characterValidation = InputField.CharacterValidation.Integer;
            pct.onEndEdit.AddListener(v =>
            {
                if (int.TryParse(v, out int n)) s.AutoPotionPct = n;
            });
            L("PercentSign", "%", AutoSpec.PercentSignY, AutoSpec.PercentSignX, AutoSpec.TextH);
            L("PieceTitle", "Thứ tự ưu tiên ăn quân:", AutoSpec.PieceTitleY);
            PieceOrder(c, s, w);
            LevelRow(c, s, w);
            const float sh = LevelSpec.Shift;
            L("StopNote", "Chỉ tự dừng khi hết giờ tự động.", AutoSpec.StopNoteY + sh);
            L("PickTitle", "Nhặt rương, sửa đồ (miễn phí):", AutoSpec.PickTitleY + sh);
            L("PickNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", AutoSpec.PickNoteY + sh, 0, AutoSpec.PickNoteH, true);
            CheckBox(c, "Tự nhặt rương rơi trong tầm", s.AutoPickChest, 0, AutoSpec.PickChestY + sh, v => s.AutoPickChest = v);
            var parts = new List<Image>();
            CheckBox(c, "Tự sửa đồ hỏng sau trận", s.AutoRepair, 0, AutoSpec.RepairY + sh, v =>
            {
                s.AutoRepair = v;
                foreach (Image p in parts) p.color = new Color(1, 1, 1, v ? 1 : HudColorSpec.DisabledAlpha);
            });
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = AutoSpec.RepairX;
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                Image b = CheckBox(c, names[i], (s.AutoRepairMask & bit) != 0, px[i % AutoSpec.RepairColumns],
                    AutoSpec.RepairTop + sh + AutoSpec.RepairStep * (i / AutoSpec.RepairColumns),
                    v => s.AutoRepairMask = v ? s.AutoRepairMask | bit : s.AutoRepairMask & ~bit);
                b.color = new Color(1, 1, 1, s.AutoRepair ? 1 : HudColorSpec.DisabledAlpha);
                parts.Add(b);
            }
            float contentH = AutoSpec.RepairTop + sh + AutoSpec.RepairStep * AutoSpec.RepairRows + AutoSpec.ContentPad;
            ContentHeight(c, contentH);
            if (bottom) scroll.verticalNormalizedPosition = 0;
            else if (level) scroll.verticalNormalizedPosition = 1 - Mathf.Clamp01(LevelSpec.ScrollTo / (contentH - scrollH));

            ColorBtn(f, s.AutoRunning ? "Dừng" : "Bắt đầu", s.AutoRunning ? CommonSpec.Button.Red : CommonSpec.Button.Blue, AutoSpec.Start, () =>
            {
                bool any = false;
                foreach (HudState.AutoMob m in s.AutoMobs) any |= m.Selected;
                UiKit.Toast(f, any ? "Chưa nối máy chủ" : "Hãy chọn ít nhất một loại quái.");
            });
        }

        // docs/app/auto-fight-levels.md#cửa-sổ-tự-động: chọn một trong ba mức, như ô tích của dải kỹ năng.
        void LevelRow(RectTransform c, HudState s, float w)
        {
            Hu.Txt(c, "LevelTitle", "Mức tự đánh:", HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, 0, LevelSpec.TitleY, w, AutoSpec.TextH);
            var boxes = new Image[Levels.Names.Length];
            const float box = CommonSpec.Check.Box;
            for (int i = 0; i < boxes.Length; i++)
            {
                int level = i;
                float x = LevelSpec.ChoiceX[i];
                boxes[i] = Hu.Img(c, "LevelCheck " + i, s.AutoLevel == level ? CommonSpec.Check.On : CommonSpec.Check.Off, x, LevelSpec.ChoiceY, box, box);
                Text label = Hu.Txt(c, "LevelLabel " + i, Levels.Names[i], HudFontSpec.Size14, Ink, false, TextAnchor.MiddleLeft,
                    x + box + CommonSpec.Check.LabelGap, LevelSpec.ChoiceY + box / 2 - CommonSpec.Check.LabelH / 2, LevelSpec.LabelW, CommonSpec.Check.LabelH);
                void Pick()
                {
                    s.AutoLevel = level;
                    for (int j = 0; j < boxes.Length; j++) Hu.SetSprite(boxes[j], s.AutoLevel == j ? CommonSpec.Check.On : CommonSpec.Check.Off);
                }
                Hu.Click(boxes[i], Pick);
                Hu.Click(label, Pick).transition = Selectable.Transition.None;
            }
            Hu.Para(c, "LevelHelp", "Thường: chọn nước lợi nhất ngay lượt này. Khá: tính cả nước quái đáp lại, tránh nước để quái hạ mình hay được đi tiếp. " +
                "Giỏi: đoán quái đi thế nào, tính tiếp khi được thêm lượt, tự cân dùng kỹ năng hay đổi viên. Thường, Khá dùng kỹ năng ngay khi đủ nội lực. Thứ tự ăn quân ở trên chỉ dùng khi hai nước bằng điểm.",
                HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, 0, LevelSpec.HintY, w, LevelSpec.HintH);
        }

        void PieceOrder(RectTransform c, HudState s, float w)
        {
            Hu.Para(c, "PieceHelp", "Quân xếp trước được ưu tiên ăn trước. Chạm một quân rồi bấm \"< Trước\" / \"Sau >\" để dời.", HudFontSpec.Size14,
                Ink, false, TextAnchor.UpperLeft, 0, PieceSpec.HelpY, w, PieceSpec.HelpH);
            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            int chosen = -1;
            RectTransform row = Hu.Node(c, "Pieces", 0, PieceSpec.RowY, w, PieceSpec.RowH);
            Text state = Hu.Txt(c, "PieceState", "", HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, 0, PieceSpec.StateY, w, PieceSpec.StateH);
            void Draw()
            {
                DestroyChildren(row);
                for (int i = 0; i < s.AutoPieceOrder.Length; i++)
                {
                    int piece = s.AutoPieceOrder[i], k = i;
                    if (i == chosen)
                        Hu.Nine(row, "Focus", CommonSpec.RowCardSelected, CommonSpec.RowCardSlice, PieceSpec.Step * i + PieceSpec.FocusDx, PieceSpec.FocusY,
                            PieceSpec.FocusSize, PieceSpec.FocusSize);
                    string key = PieceSpec.Prefix + piece;
                    Image img = Hu.Img(row, names[piece], key, PieceSpec.Step * i + PieceSpec.ImageDx, 0, PieceSpec.ImageSize, PieceSpec.ImageSize);
                    if (Hu.Art != null && Hu.Art.Cell(key, PieceSpec.Cells, 0) is Sprite cell) img.sprite = cell;
                    Hu.Click(img, () => { chosen = k; Draw(); });
                    Hu.Txt(row, "N" + i, (i + 1).ToString(), HudFontSpec.Size14, Ink, false, TextAnchor.UpperCenter, PieceSpec.Step * i, PieceSpec.NumberY,
                        PieceSpec.NumberW, PieceSpec.NumberH);
                }
                bool def = true;
                for (int i = 0; i < s.AutoPieceOrder.Length; i++) def &= s.AutoPieceOrder[i] == i;
                state.text = chosen >= 0 ? $"Đang chọn: {names[s.AutoPieceOrder[chosen]]} (hạng {chosen + 1})."
                    : def ? "Đang dùng thứ tự mặc định." : "Đang dùng thứ tự tự đặt.";
            }
            Draw();
            void Move(int d)
            {
                if (chosen < 0) return;
                int to = chosen + d;
                if (to < 0 || to >= s.AutoPieceOrder.Length) return;
                (s.AutoPieceOrder[chosen], s.AutoPieceOrder[to]) = (s.AutoPieceOrder[to], s.AutoPieceOrder[chosen]);
                chosen = to;
                Draw();
            }
            ColorBtn(c, "< Trước", CommonSpec.Button.Blue, PieceSpec.Prev, () => Move(-1));
            ColorBtn(c, "Sau >", CommonSpec.Button.Blue, PieceSpec.Next, () => Move(1));
            ColorBtn(c, "Mặc định", CommonSpec.Button.Blue, PieceSpec.Default, () => { for (int i = 0; i < s.AutoPieceOrder.Length; i++) s.AutoPieceOrder[i] = i; chosen = -1; Draw(); });
            CheckBox(c, "Ưu tiên ăn hàng 4, 5 (được thêm lượt)", s.AutoRows45, 0, PieceSpec.Rows45Y, v => s.AutoRows45 = v);
            Hu.Para(c, "Rows45Note", "Bỏ tích: ăn đúng theo thứ tự trên, hàng 4, 5 chỉ dùng khi hai nước bằng điểm.", HudFontSpec.Size14, Ink, false,
                TextAnchor.UpperLeft, PieceSpec.Rows45NoteX, PieceSpec.Rows45NoteY, w - PieceSpec.Rows45NoteX, PieceSpec.Rows45NoteH);
            CheckBox(c, "HP thấp thì ưu tiên ăn tim", s.AutoHeartWhenLow, 0, PieceSpec.HeartY, v => s.AutoHeartWhenLow = v);
        }
    }
}
