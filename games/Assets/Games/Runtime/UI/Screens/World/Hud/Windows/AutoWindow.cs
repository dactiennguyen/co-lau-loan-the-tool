using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using AutoSpec = Games.UI.Specs.HudAutoSpec;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using PieceSpec = Games.UI.Specs.HudAutoSpec.Pieces;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Auto(bool bottom = false)
        {
            HudState s = hud.State;
            const float W = AutoSpec.W, scrollH = AutoSpec.ScrollH;
            RectTransform f = Win("Auto", "Tự động", AutoSpec.Box);
            RectTransform c = Scroll(f, "Body", AutoSpec.ScrollX, AutoSpec.ScrollY, W, scrollH, out ScrollRect scroll);
            Text L(string name, string text, float y, float x = 0, float h = AutoSpec.TextH, bool wrap = false) =>
                wrap ? Hu.Para(c, name, text, HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, x, y, W - x, h)
                     : Hu.Txt(c, name, text, HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, x, y, W - x, h);
            int sec = Mathf.Max(0, s.autoSeconds);
            L("Status", $"Giờ tự động còn: {sec / 3600}:{sec % 3600 / 60:00}:{sec % 60:00}", AutoSpec.StatusY);
            L("Second", s.autoFreeUsed >= 0 ? $"Miễn phí hôm nay: {s.autoFreeUsed} / {s.autoFreeMax} (đặt lại lúc 0:00)"
                : "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", AutoSpec.SecondY);
            L("MobsTitle", "Chọn quái đánh (bản đồ đang đứng):", AutoSpec.MobsTitleY);
            Panel(c, "Mobs", 0, AutoSpec.MobsY, W, AutoSpec.MobsH);
            if (s.autoMobs.Count == 0)
                Hu.Txt(c, "NoMobs", "Bản đồ này không có quái thường.", HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, AutoSpec.NoMobsX,
                    AutoSpec.NoMobsY, W - AutoSpec.NoMobsPad, AutoSpec.TextH);
            for (int i = 0; i < s.autoMobs.Count; i++)
            {
                HudState.AutoMob m = s.autoMobs[i];
                CheckBox(c, $"{m.name} (Lv.{m.level})", m.selected, AutoSpec.MobX, AutoSpec.MobTop + AutoSpec.MobStep * i, v => m.selected = v);
            }
            L("SkillTitle", "Kỹ năng tự dùng khi đủ nội lực (chọn 1):", AutoSpec.SkillTitleY);
            Text skillNote = null;
            var boxes = new List<Image>();
            for (int i = 0; i < s.autoSkillIds.Count; i++)
            {
                int k = i, id = s.autoSkillIds[i];
                string sheet = AutoSpec.SkillSheet + Mathf.Clamp(id / AutoSpec.SkillSheetDivisor, 1, AutoSpec.SkillSheetCount);
                Image icon = Hu.Img(c, "Skill " + i, sheet, AutoSpec.SkillStep * i, AutoSpec.SkillY, AutoSpec.SkillSize, AutoSpec.SkillSize);
                if (Hu.Art != null && Hu.Art.Cell(sheet, AutoSpec.SkillCells, id % AutoSpec.SkillSheetDivisor) is Sprite cell) icon.sprite = cell;
                Image box = Hu.Img(c, "SkillCheck " + i, s.autoSkill == i ? CommonSpec.Check.On : CommonSpec.Check.Off, AutoSpec.SkillStep * i + AutoSpec.SkillCheckDx,
                    AutoSpec.SkillCheckY, AutoSpec.SkillCheckSize, AutoSpec.SkillCheckSize);
                boxes.Add(box);
                void Pick()
                {
                    s.autoSkill = s.autoSkill == k ? -1 : k;
                    for (int j = 0; j < boxes.Count; j++) Hu.SetSprite(boxes[j], s.autoSkill == j ? CommonSpec.Check.On : CommonSpec.Check.Off);
                    if (skillNote != null) skillNote.text = SkillNote(s.autoSkill);
                }
                Hu.Click(icon, Pick);
                Hu.Click(box, Pick);
            }
            if (s.autoSkillIds.Count == 0) L("NoSkill", "Chưa học kỹ năng nào.", AutoSpec.NoSkillY);
            skillNote = L("SkillNote", SkillNote(s.autoSkill), AutoSpec.SkillNoteY);
            CheckBox(c, "Dùng bình máu khi HP dưới", s.autoPotion, 0, AutoSpec.PotionY, v => s.autoPotion = v);
            InputField pct = TextField(c, "Percent", "", AutoSpec.PercentMax, AutoSpec.Percent);
            pct.text = s.autoPotionPct.ToString();
            pct.characterValidation = InputField.CharacterValidation.Integer;
            L("PercentSign", "%", AutoSpec.PercentSignY, AutoSpec.PercentSignX, AutoSpec.TextH);
            L("PieceTitle", "Thứ tự ưu tiên ăn quân:", AutoSpec.PieceTitleY);
            PieceOrder(c, s, W);
            L("StopNote", "Chỉ tự dừng khi hết giờ tự động.", AutoSpec.StopNoteY);
            L("PickTitle", "Nhặt rương, sửa đồ (miễn phí):", AutoSpec.PickTitleY);
            L("PickNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", AutoSpec.PickNoteY, 0, AutoSpec.PickNoteH, true);
            CheckBox(c, "Tự nhặt rương rơi trong tầm", s.autoPickChest, 0, AutoSpec.PickChestY, v => s.autoPickChest = v);
            var parts = new List<Image>();
            CheckBox(c, "Tự sửa đồ hỏng sau trận", s.autoRepair, 0, AutoSpec.RepairY, v =>
            {
                s.autoRepair = v;
                foreach (Image p in parts) p.color = new Color(1, 1, 1, v ? 1 : HudColorSpec.DisabledAlpha);
            });
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = AutoSpec.RepairX;
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                Image b = CheckBox(c, names[i], (s.autoRepairMask & bit) != 0, px[i % AutoSpec.RepairColumns],
                    AutoSpec.RepairTop + AutoSpec.RepairStep * (i / AutoSpec.RepairColumns),
                    v => s.autoRepairMask = v ? s.autoRepairMask | bit : s.autoRepairMask & ~bit);
                b.color = new Color(1, 1, 1, s.autoRepair ? 1 : HudColorSpec.DisabledAlpha);
                parts.Add(b);
            }
            ContentHeight(c, AutoSpec.RepairTop + AutoSpec.RepairStep * AutoSpec.RepairRows + AutoSpec.ContentPad);
            if (bottom) scroll.verticalNormalizedPosition = 0;

            ColorBtn(f, s.autoRunning ? "Dừng" : "Bắt đầu", s.autoRunning ? CommonSpec.Button.Red : CommonSpec.Button.Blue, AutoSpec.Start, () =>
            {
                bool any = false;
                foreach (HudState.AutoMob m in s.autoMobs) any |= m.selected;
                UiKit.Toast(f, any ? "Chưa nối máy chủ" : "Hãy chọn ít nhất một loại quái.");
            });
        }

        static string SkillNote(int skill) =>
            skill < 0 ? "Không dùng kỹ năng (chạm vào một kỹ năng để chọn)." : "Đã chọn: kỹ năng " + (skill + 1);

        void PieceOrder(RectTransform c, HudState s, float W)
        {
            Hu.Para(c, "PieceHelp", "Quân xếp trước được ưu tiên ăn trước. Chạm một quân rồi bấm \"< Trước\" / \"Sau >\" để dời.", HudFontSpec.Size14,
                Ink, false, TextAnchor.UpperLeft, 0, PieceSpec.HelpY, W, PieceSpec.HelpH);
            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            int chosen = -1;
            RectTransform row = Hu.Node(c, "Pieces", 0, PieceSpec.RowY, W, PieceSpec.RowH);
            Text state = Hu.Txt(c, "PieceState", "", HudFontSpec.Size14, Ink, false, TextAnchor.UpperLeft, 0, PieceSpec.StateY, W, PieceSpec.StateH);
            void Draw()
            {
                DestroyChildren(row);
                for (int i = 0; i < s.autoPieceOrder.Length; i++)
                {
                    int piece = s.autoPieceOrder[i], k = i;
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
                for (int i = 0; i < s.autoPieceOrder.Length; i++) def &= s.autoPieceOrder[i] == i;
                state.text = chosen >= 0 ? $"Đang chọn: {names[s.autoPieceOrder[chosen]]} (hạng {chosen + 1})."
                    : def ? "Đang dùng thứ tự mặc định." : "Đang dùng thứ tự tự đặt.";
            }
            Draw();
            void Move(int d)
            {
                if (chosen < 0) return;
                int to = chosen + d;
                if (to < 0 || to >= s.autoPieceOrder.Length) return;
                (s.autoPieceOrder[chosen], s.autoPieceOrder[to]) = (s.autoPieceOrder[to], s.autoPieceOrder[chosen]);
                chosen = to;
                Draw();
            }
            ColorBtn(c, "< Trước", CommonSpec.Button.Blue, PieceSpec.Prev, () => Move(-1));
            ColorBtn(c, "Sau >", CommonSpec.Button.Blue, PieceSpec.Next, () => Move(1));
            ColorBtn(c, "Mặc định", CommonSpec.Button.Blue, PieceSpec.Default, () => { for (int i = 0; i < s.autoPieceOrder.Length; i++) s.autoPieceOrder[i] = i; chosen = -1; Draw(); });
            CheckBox(c, "Ưu tiên ăn hàng 4, 5 (được thêm lượt)", s.autoRows45, 0, PieceSpec.Rows45Y, v => s.autoRows45 = v);
            Hu.Para(c, "Rows45Note", "Bỏ tích: ăn đúng theo thứ tự trên, hàng 4, 5 chỉ dùng khi hai nước bằng điểm.", HudFontSpec.Size14, Ink, false,
                TextAnchor.UpperLeft, PieceSpec.Rows45NoteX, PieceSpec.Rows45NoteY, W - PieceSpec.Rows45NoteX, PieceSpec.Rows45NoteH);
            CheckBox(c, "HP thấp thì ưu tiên ăn tim", s.autoHeartWhenLow, 0, PieceSpec.HeartY, v => s.autoHeartWhenLow = v);
        }
    }
}
