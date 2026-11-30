using System;
using System.Collections.Generic;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ActivitySpec = Games.UI.Specs.HudClanSpec.Activity;
using AutoSpec = Games.UI.Specs.HudAutoSpec;
using CardSpec = Games.UI.Specs.HudTopUpSpec.Card;
using ClanListSpec = Games.UI.Specs.HudClanSpec.List;
using ClanLogSpec = Games.UI.Specs.HudClanSpec.Log;
using FriendRowSpec = Games.UI.Specs.HudFriendsSpec.Row;
using GroupA = Games.UI.Specs.HudGroupASpec;
using MembersSpec = Games.UI.Specs.HudClanSpec.Members;
using OverviewSpec = Games.UI.Specs.HudClanSpec.Overview;
using PieceSpec = Games.UI.Specs.HudAutoSpec.Pieces;
using PopupSpec = Games.UI.Specs.HudFriendsSpec.Popup;
using TitlesSpec = Games.UI.Specs.HudTitlesSpec;
using TopUpSpec = Games.UI.Specs.HudTopUpSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        static readonly Color NavyA = UiColor.Of(Palette.Navy);
        static readonly Color SlateA = UiColor.Of(HudColors.Slate);
        static readonly Color GreyA = UiColor.Of(HudColors.Muted);
        static readonly Color MissingInk = UiColor.Of(HudColors.Muted);
        static readonly Color StatusInk = UiColor.Of(HudColors.Muted);
        static readonly Color DescInk = UiColor.Of(HudColors.Slate);
        static readonly Color SourceInk = UiColor.Of(HudColors.Amber);
        static readonly Color OwnedInk = UiColor.Of(HudColors.OwnedGreen), ExpireInk = UiColor.Of(HudColors.Amber), DarkInk = UiColor.Of(HudColors.Slate);
        static readonly Color GreenA = UiColor.Of(HudColors.GdxForest);
        static readonly Color MemberInk = UiColor.Of(HudColors.Amber);
        static readonly Color GoalDoneInk = UiColor.Of(HudColors.OwnedGreen);
        static readonly Color LightGrayA = UiColor.Of(HudColors.GdxLightGray);
        static readonly Color RedA = UiColor.Of(Palette.NameRed);
        static readonly Color NapBrown = UiColor.Of(HudColors.GiftInk), NapPlate = UiColor.Of(HudColors.GiftCardInk), NapNote = UiColor.Of(HudColors.GiftAccent);

        RectTransform Win(string name, string title, float left, float top, float w, float h, float scale = 1)
        {
            RectTransform c = Dialog(name, title, left, top, w, h);
            if (scale != 1) c.parent.localScale = new Vector3(scale, scale, 1);
            return c;
        }

        RectTransform Win(string name, string title, Rect box, float scale = 1) => Win(name, title, box.x, box.y, box.width, box.height, scale);

        static Text TA(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            float x, float y, float w, float h) => Hu.Txt(parent, name, text, size, color, bold, align, x, y, w, h);

        static Text TA(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align, Rect r) =>
            Hu.Txt(parent, name, text, size, color, bold, align, r.x, r.y, r.width, r.height);

        static Button BtnA(Transform parent, string label, string style, float x, float y, float w, float h, Action click, float size = GroupA.Button.FontSize)
        {
            string key = GroupA.Button.Prefix + style;
            Image bg = Hu.Nine(parent, label, key, GroupA.Button.Slice, x, y, w, h);
            Color stroke = Color.black;
            Hu.Txt(bg.transform, "Label", label, size, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL, HudFontSpec.Outline, stroke);
            return Hu.Click(bg, click);
        }

        static Button BtnA(Transform parent, string label, string style, Rect r, Action click, float size = GroupA.Button.FontSize) =>
            BtnA(parent, label, style, r.x, r.y, r.width, r.height, click, size);

        static Image CheckA(Transform parent, string label, bool on, float x, float y, Action<bool> changed, float size = GroupA.Check.FontSize,
            float box = GroupA.Check.Box)
        {
            Image b = Hu.Img(parent, "Check " + label, on ? GroupA.Check.On : GroupA.Check.Off, x, y, box, box);
            Text t = string.IsNullOrEmpty(label) ? null
                : Hu.Txt(parent, "CheckLabel " + label, label, size, NavyA, false, TextAnchor.MiddleLeft, x + box + GroupA.Check.LabelGap,
                    y + box / 2 - GroupA.Check.LabelH / 2, GroupA.Check.LabelW, GroupA.Check.LabelH);
            bool state = on;
            void Toggle()
            {
                state = !state;
                Hu.SetSprite(b, state ? GroupA.Check.On : GroupA.Check.Off);
                changed?.Invoke(state);
            }
            Hu.Click(b, Toggle);
            if (t != null) Hu.Click(t, Toggle).transition = Selectable.Transition.None;
            return b;
        }

        static InputField FieldA(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h)
        {
            const string bg = GroupA.Field.Background;
            var style = new InputStyle
            {
                sprite = Hu.Sliced(bg, GroupA.Field.Slice),
                pixelsPerUnitMultiplier = HudArt.Density(bg) / Hu.S,
                font = Hu.Art != null ? Hu.Art.body : null,
                fontSize = Mathf.RoundToInt(GroupA.Field.FontSize * Hu.S),
                text = Ink,
                placeholder = UiColor.Of(HudColors.InputPlaceholder),
                caret = Ink,
                padding = new Vector2(GroupA.Field.PadX * Hu.S, GroupA.Field.PadY * Hu.S),
                transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            Hu.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        static InputField FieldA(Transform parent, string name, string placeholder, int max, Rect r) =>
            FieldA(parent, name, placeholder, max, r.x, r.y, r.width, r.height);

        static void ClearA(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        static float WidthA(Text t) => t.preferredWidth / Hu.S;

        public static string ExpiryText(long ms)
        {
            if (ms == 0) return "Vĩnh viễn";
            if (ms < 0) return "Đã hết hạn";
            if (ms < GroupA.Time.MinuteMs) return "Còn dưới 1 phút";
            long d = ms / GroupA.Time.DayMs, h = ms % GroupA.Time.DayMs / GroupA.Time.HourMs, m = ms % GroupA.Time.HourMs / GroupA.Time.MinuteMs;
            if (d > 0) return h > 0 ? $"Còn {d} ngày {h} giờ" : $"Còn {d} ngày";
            if (h > 0) return m > 0 ? $"Còn {h} giờ {m} phút" : $"Còn {h} giờ";
            return $"Còn {m} phút";
        }

        public void TopUp()
        {
            HudState s = hud.State;
            RectTransform root = Begin("TopUp", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = Hu.Node(fit, "Window", 0, 0, Hu.W0, Hu.H0, Edge.C);
            Image frame = Hu.Nine(w, "Frame", TopUpSpec.Frame, TopUpSpec.FrameSlice, TopUpSpec.FrameBox);
            frame.raycastTarget = true;
            Image plate = Hu.Img(w, "TitlePlate", TopUpSpec.Plate, TopUpSpec.PlateBox);
            Hu.Txt(plate.transform, "Title", "Nạp Lượng", TopUpSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, TopUpSpec.Title, Edge.TL,
                HudFontSpec.Outline, Color.black);
            Hu.Click(Hu.Img(w, "Close", TopUpSpec.Close, TopUpSpec.CloseBox), Close);

            Image have = Hu.Img(w, "HaveLabel", TopUpSpec.HaveLabel, TopUpSpec.HaveLabelBox);
            Hu.Txt(w, "HaveText", "Lượng hiện có:", HudFontSpec.Size16, NapBrown, false, TextAnchor.UpperCenter, TopUpSpec.HaveText);
            Text value = Hu.Txt(w, "Have", Dots(s.luong), HudFontSpec.Size18, NapNote, false, TextAnchor.UpperLeft, TopUpSpec.HaveValue);
            Hu.Img(w, "HaveIcon", GroupA.Gold, TopUpSpec.HaveIconX + WidthA(value) + TopUpSpec.HaveIconGap, TopUpSpec.HaveIconY,
                TopUpSpec.GoldW, TopUpSpec.GoldH);
            string note = s.topUpPending > 0 ? s.topUpPending + " giao dịch đang xử lý, Lượng sẽ về hộp thư."
                : "Lượng được gửi vào hộp thư sau khi thanh toán.";
            Hu.Txt(w, "Note", note, HudFontSpec.Size16, NapNote, false, TextAnchor.MiddleRight, TopUpSpec.Note);

            const float tx = TopUpSpec.TroughX, ty = TopUpSpec.TroughY, tw = TopUpSpec.TroughW, th = TopUpSpec.TroughH;
            Hu.Nine(w, "Trough", TopUpSpec.Trough, TopUpSpec.TroughSlice, tx, ty, tw, th);
            if (!s.topUpOpen || s.topUpPacks.Count == 0)
            {
                Hu.Txt(w, "Closed", s.topUpOpen ? "Đang tải danh sách gói..." : "Cửa hàng nạp tạm đóng, vui lòng quay lại sau.", HudFontSpec.Size16,
                    NapBrown, true, TextAnchor.MiddleCenter, tx, ty + th / 2 - TopUpSpec.ClosedH / 2, tw, TopUpSpec.ClosedH);
                return;
            }
            int n = s.topUpPacks.Count;
            for (int i = 0; i < n; i++)
                TopUpCard(w, s.topUpPacks[i], i, TopUpSpec.SlotX + TopUpSpec.SlotStep * i, TopUpSpec.SlotY, TopUpSpec.SlotW, TopUpSpec.SlotH);
        }

        static void TopUpCard(RectTransform page, HudState.TopUpPack p, int i, float slotX, float slotY, float slotW, float slotH)
        {
            float x = slotX + CardSpec.InsetX, y = slotY + CardSpec.InsetY, w = slotW - CardSpec.ShrinkW, h = slotH - CardSpec.ShrinkH;
            string key = p.bought ? CardSpec.Off : p.hot ? CardSpec.Hot : CardSpec.Normal;
            Image card = Hu.Nine(page, "Card " + i, key, CardSpec.Slice, x, y, w, h);
            Hu.Click(card, null);
            Transform c = card.transform;
            bool hot = p.hot && !p.bought;
            float ox = slotX - x, oy = slotY - y;
            Hu.Txt(c, "Title", p.title, HudFontSpec.Size14, hot ? Color.white : NapPlate, false, TextAnchor.UpperCenter, ox, oy + CardSpec.TitleY, slotW,
                CardSpec.TitleH);
            float pileW = Mathf.Min(w - CardSpec.PilePad, CardSpec.PileW), pileH = pileW * CardSpec.PileH / CardSpec.PileW;
            Hu.Img(c, "Pile", CardSpec.PilePrefix + Mathf.Clamp(i + 1, 1, CardSpec.PileCount), (w - pileW) / 2, CardSpec.PileCenterY - pileH / 2, pileW, pileH);
            Text amount = Hu.Txt(c, "Amount", p.luong.ToString(), HudFontSpec.Size18, hot ? Color.white : NapBrown, false, TextAnchor.UpperLeft, 0,
                oy + CardSpec.AmountY, CardSpec.AmountW, CardSpec.AmountH);
            float aw = WidthA(amount), gx = ox + (slotW - (aw + CardSpec.AmountGap + TopUpSpec.GoldW)) / 2;
            Hu.Put(amount.rectTransform, gx, oy + CardSpec.AmountY, aw + CardSpec.AmountGap, CardSpec.AmountH);
            Hu.Img(c, "AmountIcon", GroupA.Gold, gx + aw + CardSpec.AmountGap, oy + CardSpec.AmountIconY, TopUpSpec.GoldW, TopUpSpec.GoldH);
            if (p.bonus > 0)
            {
                float bw = Mathf.Min(w - CardSpec.BonusPad, CardSpec.BonusMaxW);
                Image bonus = Hu.Img(c, "Bonus", CardSpec.Bonus, (w - bw) / 2, CardSpec.BonusY, bw, CardSpec.BonusH);
                Hu.Txt(bonus.transform, "Text", "Tặng thêm " + p.bonus, HudFontSpec.Size13, Color.white, true, TextAnchor.MiddleCenter, 0, 0, bw,
                    CardSpec.BonusH, Edge.TL, HudFontSpec.Outline, Color.black);
            }
            string price = p.bought ? "Đã mua" : string.IsNullOrEmpty(p.price) ? "Chưa có giá" : p.price;
            float bwid = Mathf.Min(CardSpec.PriceMaxW, w - CardSpec.PricePad);
            Image btn = Hu.Nine(c, "Price", p.bought ? CardSpec.PriceOff : CardSpec.PriceOn, GroupA.Button.Slice, (w - bwid) / 2, CardSpec.PriceY, bwid,
                CardSpec.PriceH);
            Hu.Txt(c, "PriceText", price, HudFontSpec.Size16, Color.white, true, TextAnchor.UpperCenter, ox, oy + CardSpec.PriceTextY, slotW,
                CardSpec.PriceTextH, Edge.TL, HudFontSpec.Outline, Color.black);
            if (hot)
            {
                Image ribbon = Hu.Img(c, "Ribbon", CardSpec.Ribbon, CardSpec.RibbonBox);
                Hu.Txt(ribbon.transform, "Text", "HOT", HudFontSpec.Size13, Color.white, true, TextAnchor.MiddleCenter, CardSpec.RibbonText, Edge.TL,
                    HudFontSpec.Outline, Color.black);
            }
        }

        public void Auto(bool bottom = false)
        {
            HudState s = hud.State;
            const float W = AutoSpec.W, scrollH = AutoSpec.ScrollH;
            RectTransform f = Win("Auto", "Tự động", AutoSpec.Box);
            RectTransform c = Scroll(f, "Body", AutoSpec.ScrollX, AutoSpec.ScrollY, W, scrollH, out ScrollRect scroll);
            Text L(string name, string text, float y, float x = 0, float h = AutoSpec.TextH, bool wrap = false) =>
                wrap ? Hu.Para(c, name, text, HudFontSpec.Size14, NavyA, false, TextAnchor.UpperLeft, x, y, W - x, h)
                     : Hu.Txt(c, name, text, HudFontSpec.Size14, NavyA, false, TextAnchor.UpperLeft, x, y, W - x, h);
            int sec = Mathf.Max(0, s.autoSeconds);
            L("Status", $"Giờ tự động còn: {sec / 3600}:{sec % 3600 / 60:00}:{sec % 60:00}", AutoSpec.StatusY);
            L("Second", s.autoFreeUsed >= 0 ? $"Miễn phí hôm nay: {s.autoFreeUsed} / {s.autoFreeMax} (đặt lại lúc 0:00)"
                : "Mua thêm giờ: Bùa Tự Động 1 giờ ở cửa hàng Lượng.", AutoSpec.SecondY);
            L("MobsTitle", "Chọn quái đánh (bản đồ đang đứng):", AutoSpec.MobsTitleY);
            Panel(c, "Mobs", 0, AutoSpec.MobsY, W, AutoSpec.MobsH);
            if (s.autoMobs.Count == 0)
                Hu.Txt(c, "NoMobs", "Bản đồ này không có quái thường.", HudFontSpec.Size14, NavyA, false, TextAnchor.UpperLeft, AutoSpec.NoMobsX,
                    AutoSpec.NoMobsY, W - AutoSpec.NoMobsPad, AutoSpec.TextH);
            for (int i = 0; i < s.autoMobs.Count; i++)
            {
                HudState.AutoMob m = s.autoMobs[i];
                CheckA(c, $"{m.name} (Lv.{m.level})", m.selected, AutoSpec.MobX, AutoSpec.MobTop + AutoSpec.MobStep * i, v => m.selected = v);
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
                Image box = Hu.Img(c, "SkillCheck " + i, s.autoSkill == i ? GroupA.Check.On : GroupA.Check.Off, AutoSpec.SkillStep * i + AutoSpec.SkillCheckDx,
                    AutoSpec.SkillCheckY, AutoSpec.SkillCheckSize, AutoSpec.SkillCheckSize);
                boxes.Add(box);
                void Pick()
                {
                    s.autoSkill = s.autoSkill == k ? -1 : k;
                    for (int j = 0; j < boxes.Count; j++) Hu.SetSprite(boxes[j], s.autoSkill == j ? GroupA.Check.On : GroupA.Check.Off);
                    if (skillNote != null) skillNote.text = SkillNote(s.autoSkill);
                }
                Hu.Click(icon, Pick);
                Hu.Click(box, Pick);
            }
            if (s.autoSkillIds.Count == 0) L("NoSkill", "Chưa học kỹ năng nào.", AutoSpec.NoSkillY);
            skillNote = L("SkillNote", SkillNote(s.autoSkill), AutoSpec.SkillNoteY);
            CheckA(c, "Dùng bình máu khi HP dưới", s.autoPotion, 0, AutoSpec.PotionY, v => s.autoPotion = v);
            InputField pct = FieldA(c, "Percent", "", AutoSpec.PercentMax, AutoSpec.Percent);
            pct.text = s.autoPotionPct.ToString();
            pct.characterValidation = InputField.CharacterValidation.Integer;
            L("PercentSign", "%", AutoSpec.PercentSignY, AutoSpec.PercentSignX, AutoSpec.TextH);
            L("PieceTitle", "Thứ tự ưu tiên ăn quân:", AutoSpec.PieceTitleY);
            PieceOrder(c, s, W);
            L("StopNote", "Chỉ tự dừng khi hết giờ tự động.", AutoSpec.StopNoteY);
            L("PickTitle", "Nhặt rương, sửa đồ (miễn phí):", AutoSpec.PickTitleY);
            L("PickNote", "Tích là có hiệu lực ngay, không cần bấm Bắt đầu và không tốn giờ tự động.", AutoSpec.PickNoteY, 0, AutoSpec.PickNoteH, true);
            CheckA(c, "Tự nhặt rương rơi trong tầm", s.autoPickChest, 0, AutoSpec.PickChestY, v => s.autoPickChest = v);
            var parts = new List<Image>();
            CheckA(c, "Tự sửa đồ hỏng sau trận", s.autoRepair, 0, AutoSpec.RepairY, v =>
            {
                s.autoRepair = v;
                foreach (Image p in parts) p.color = new Color(1, 1, 1, v ? 1 : HudColors.DisabledAlpha);
            });
            string[] names = { "Nón", "Áo", "Vũ khí", "Nhẫn", "Cánh", "Giày", "Dây chuyền" };
            float[] px = AutoSpec.RepairX;
            for (int i = 0; i < names.Length; i++)
            {
                int bit = 1 << i;
                Image b = CheckA(c, names[i], (s.autoRepairMask & bit) != 0, px[i % AutoSpec.RepairColumns],
                    AutoSpec.RepairTop + AutoSpec.RepairStep * (i / AutoSpec.RepairColumns),
                    v => s.autoRepairMask = v ? s.autoRepairMask | bit : s.autoRepairMask & ~bit);
                b.color = new Color(1, 1, 1, s.autoRepair ? 1 : HudColors.DisabledAlpha);
                parts.Add(b);
            }
            ContentHeight(c, AutoSpec.RepairTop + AutoSpec.RepairStep * AutoSpec.RepairRows + AutoSpec.ContentPad);
            if (bottom) scroll.verticalNormalizedPosition = 0;

            BtnA(f, s.autoRunning ? "Dừng" : "Bắt đầu", s.autoRunning ? GroupA.Button.Red : GroupA.Button.Blue, AutoSpec.Start, () =>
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
                NavyA, false, TextAnchor.UpperLeft, 0, PieceSpec.HelpY, W, PieceSpec.HelpH);
            string[] names = { "Thanh kiếm", "Trái tim", "Âm dương", "Trái đào", "Giọt nước", "Ngôi sao", "Thỏi vàng" };
            int chosen = -1;
            RectTransform row = Hu.Node(c, "Pieces", 0, PieceSpec.RowY, W, PieceSpec.RowH);
            Text state = Hu.Txt(c, "PieceState", "", HudFontSpec.Size14, NavyA, false, TextAnchor.UpperLeft, 0, PieceSpec.StateY, W, PieceSpec.StateH);
            void Draw()
            {
                ClearA(row);
                for (int i = 0; i < s.autoPieceOrder.Length; i++)
                {
                    int piece = s.autoPieceOrder[i], k = i;
                    if (i == chosen)
                        Hu.Nine(row, "Focus", GroupA.RowCardSelected, GroupA.RowCardSlice, PieceSpec.Step * i + PieceSpec.FocusDx, PieceSpec.FocusY,
                            PieceSpec.FocusSize, PieceSpec.FocusSize);
                    string key = PieceSpec.Prefix + piece;
                    Image img = Hu.Img(row, names[piece], key, PieceSpec.Step * i + PieceSpec.ImageDx, 0, PieceSpec.ImageSize, PieceSpec.ImageSize);
                    if (Hu.Art != null && Hu.Art.Cell(key, PieceSpec.Cells, 0) is Sprite cell) img.sprite = cell;
                    Hu.Click(img, () => { chosen = k; Draw(); });
                    Hu.Txt(row, "N" + i, (i + 1).ToString(), HudFontSpec.Size14, NavyA, false, TextAnchor.UpperCenter, PieceSpec.Step * i, PieceSpec.NumberY,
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
            BtnA(c, "< Trước", GroupA.Button.Blue, PieceSpec.Prev, () => Move(-1));
            BtnA(c, "Sau >", GroupA.Button.Blue, PieceSpec.Next, () => Move(1));
            BtnA(c, "Mặc định", GroupA.Button.Blue, PieceSpec.Default, () => { for (int i = 0; i < s.autoPieceOrder.Length; i++) s.autoPieceOrder[i] = i; chosen = -1; Draw(); });
            CheckA(c, "Ưu tiên ăn hàng 4, 5 (được thêm lượt)", s.autoRows45, 0, PieceSpec.Rows45Y, v => s.autoRows45 = v);
            Hu.Para(c, "Rows45Note", "Bỏ tích: ăn đúng theo thứ tự trên, hàng 4, 5 chỉ dùng khi hai nước bằng điểm.", HudFontSpec.Size14, NavyA, false,
                TextAnchor.UpperLeft, PieceSpec.Rows45NoteX, PieceSpec.Rows45NoteY, W - PieceSpec.Rows45NoteX, PieceSpec.Rows45NoteH);
            CheckA(c, "HP thấp thì ưu tiên ăn tim", s.autoHeartWhenLow, 0, PieceSpec.HeartY, v => s.autoHeartWhenLow = v);
        }

        static readonly Dictionary<int, Sprite> titleArt = new Dictionary<int, Sprite>();

        static Sprite TitleArt(int graphic, out Vector2 size)
        {
            size = TitlesSpec.ArtSize.TryGetValue(graphic, out Vector2 v) ? v : Vector2.zero;
            if (titleArt.TryGetValue(graphic, out Sprite s)) return s;
            Sprite src = Hu.Art != null ? Hu.Art.Get(TitlesSpec.ArtPrefix + graphic) : null;
            if (src == null || size == Vector2.zero) return null;
            Rect r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x, r.y + r.height - size.y, size.x, size.y), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            titleArt[graphic] = s;
            return s;
        }

        public void Titles()
        {
            HudState s = hud.State;
            const float sc = TitlesSpec.Scale;
            RectTransform f = Win("Titles", "Sổ danh hiệu", TitlesSpec.Box, sc);
            string[] groups = { "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa" };
            float[] tx = TitlesSpec.TabX, tw = TitlesSpec.TabW;
            var tabs = new Image[groups.Length];
            Panel(f, "List", TitlesSpec.List);
            RectTransform list = Scroll(f, "Rows", TitlesSpec.List, out _);
            RectTransform right = Hu.Node(f, "Right", TitlesSpec.Right);
            int selected = -1;
            var shown = new List<HudState.TitleEntry>();

            void ShowGroup(int g)
            {
                for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == g);
                shown.Clear();
                foreach (HudState.TitleEntry e in s.titles) if (e.group == g) shown.Add(e);
                selected = shown.Count > 0 ? 0 : -1;
                for (int i = 0; i < shown.Count; i++) if (shown[i].itemId == s.titleWorn) selected = i;
                DrawList();
                DrawDetail();
            }

            void DrawList()
            {
                ClearA(list);
                if (shown.Count == 0)
                    TA(list, "Empty", "Chưa có danh hiệu nào trong nhóm này.", HudFontSpec.Size14, StatusInk, false, TextAnchor.MiddleCenter, TitlesSpec.Empty);
                for (int i = 0; i < shown.Count; i++)
                {
                    HudState.TitleEntry e = shown[i];
                    int k = i;
                    Image row = Hu.Nine(list, "Row " + i, i == selected ? GroupA.RowCardSelected : GroupA.RowCardDim, GroupA.RowCardSlice,
                        TitlesSpec.RowX, TitlesSpec.RowTop + TitlesSpec.RowStep * i, TitlesSpec.RowW, TitlesSpec.RowH);
                    Hu.Click(row, () => { selected = k; DrawList(); DrawDetail(); }).transition = Selectable.Transition.None;
                    var info = TitleInfo(e);
                    Image icon = ItemIconA(row.transform, "Icon", info.icon, TitlesSpec.IconX, TitlesSpec.IconY, TitlesSpec.IconSize);
                    if (!e.owned) icon.color = TitlesSpec.LockedIcon;
                    TA(row.transform, "Name", info.name, HudFontSpec.Size16, e.owned ? DarkInk : MissingInk, false, TextAnchor.UpperLeft, TitlesSpec.RowName);
                    TA(row.transform, "State", TitleState(e, s.titleWorn), HudFontSpec.Size14, TitleColor(e), false, TextAnchor.UpperLeft, TitlesSpec.RowState);
                }
                ContentHeight(list, Mathf.Max(TitlesSpec.ListMinH, TitlesSpec.RowTop + TitlesSpec.RowStep * shown.Count + TitlesSpec.RowBottomPad));
            }

            void DrawDetail()
            {
                ClearA(right);
                Panel(right, "Detail", TitlesSpec.Detail);
                if (selected < 0) return;
                HudState.TitleEntry e = shown[selected];
                var info = TitleInfo(e);
                if (TitleArt(info.graphic, out Vector2 size) is Sprite art)
                {
                    Image img = UiKit.Image("Art", right, Color.white, art);
                    img.raycastTarget = false;
                    float aw = size.x * TitlesSpec.ArtScale, ah = size.y * TitlesSpec.ArtScale;
                    Hu.Put(img.rectTransform, TitlesSpec.ArtX + (TitlesSpec.ArtW - aw) / 2, TitlesSpec.ArtY + (TitlesSpec.ArtH - ah) / 2, aw, ah);
                }
                TA(right, "Name", info.name, HudFontSpec.Size18, e.owned ? DarkInk : MissingInk, false, TextAnchor.UpperCenter, TitlesSpec.Name);
                TA(right, "State", TitleState(e, s.titleWorn), HudFontSpec.Size14, TitleColor(e), false, TextAnchor.UpperCenter, TitlesSpec.State);
                string body = (string.IsNullOrEmpty(info.desc) ? "" : info.desc + "\n") +
                    "<color=#" + ColorUtility.ToHtmlStringRGB(SourceInk) + ">Cách lấy: " + e.source + "</color>";
                Text desc = Hu.Para(right, "Desc", body, HudFontSpec.Size14, DescInk, false, TextAnchor.UpperLeft, TitlesSpec.Desc);
                desc.lineSpacing = TitlesSpec.DescLineHeight / (HudFontSpec.Size14 * GroupA.LineFactor);
                bool worn = e.itemId == s.titleWorn;
                if (e.owned && e.expiresMs >= 0)
                    BtnA(right, worn ? "Tháo" : "Đeo", worn ? GroupA.Button.Red : GroupA.Button.Yellow,
                        TitlesSpec.WearX + (TitlesSpec.WearBoxW - TitlesSpec.WearW) / 2, TitlesSpec.WearY, TitlesSpec.WearW, TitlesSpec.WearH, () =>
                    {
                        s.titleWorn = worn ? -1 : e.itemId;
                        DrawList();
                        DrawDetail();
                    });
            }

            for (int i = 0; i < groups.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, groups[i], i == 0, tx[i], TitlesSpec.TabY, tw[i], TitlesSpec.TabH, () => ShowGroup(k));
            }
            ShowGroup(0);
        }

        static (string name, string desc, int graphic, int icon) TitleInfo(HudState.TitleEntry e)
        {
            Games.Core.Items.ItemDef d = string.IsNullOrEmpty(e.name) || string.IsNullOrEmpty(e.desc) || e.graphic < 0 || e.icon < 0
                ? ItemArt.Catalog.Get(e.itemId) : null;
            string name = !string.IsNullOrEmpty(e.name) ? e.name : !string.IsNullOrEmpty(d?.name) ? d.name : "Danh hiệu #" + e.itemId;
            return (name, !string.IsNullOrEmpty(e.desc) ? e.desc : d?.description ?? "", e.graphic >= 0 ? e.graphic : d?.graphic ?? -1,
                e.icon >= 0 ? e.icon : d?.icon ?? -1);
        }

        static Image ItemIconA(Transform parent, string name, int icon, float x, float y, float size)
        {
            Image img = Hu.Img(parent, name, GroupA.ItemIconPrefix + icon, x, y, size, size);
            if (img.sprite == null && ItemArt.Icon(icon) is Sprite sp) { img.sprite = sp; img.color = Color.white; }
            return img;
        }

        static string TitleState(HudState.TitleEntry e, int worn)
        {
            if (!e.owned) return "Chưa có";
            string left = ExpiryText(e.expiresMs);
            return e.itemId == worn ? "Đang đeo · " + left : left;
        }

        static Color TitleColor(HudState.TitleEntry e) =>
            !e.owned ? StatusInk : e.expiresMs < 0 ? MissingInk
            : e.expiresMs > 0 && e.expiresMs < TitlesSpec.ExpireWarnDays * GroupA.Time.DayMs ? ExpireInk : OwnedInk;

        public void Quests(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Quests", "Nhiệm vụ", HudQuestsSpec.Box);
            var tabs = new Image[2];
            RectTransform page = Hu.Node(f, "Page", HudQuestsSpec.Page);
            void Show(int k)
            {
                for (int j = 0; j < 2; j++) SetTab(tabs[j], j == k);
                ClearA(page);
                Panel(page, "Detail", HudQuestsSpec.Detail);
                if (k == 1 || s.questSteps.Count == 0)
                {
                    TA(page, "Empty", "Chưa có thông tin nhiệm vụ.", HudFontSpec.Size16, Color.black, false, TextAnchor.MiddleCenter, HudQuestsSpec.Empty);
                    return;
                }
                RectTransform body = Scroll(page, "Body", HudQuestsSpec.Detail, out _);
                TA(body, "Name", s.questName, HudFontSpec.Size18, RedA, false, TextAnchor.UpperCenter, HudQuestsSpec.Name);
                float y = HudQuestsSpec.StepTop;
                for (int i = 0; i < s.questSteps.Count; i++)
                {
                    HudState.QuestStep st = s.questSteps[i];
                    bool done = i < s.questStep, now = i == s.questStep;
                    string count = st.required > 1 ? $" ({(done ? st.required : now ? s.questProgress : 0)}/{st.required})" : "";
                    Color col = now ? GreenA : done ? LightGrayA : Color.black;
                    TA(body, "Step " + i, "- " + st.text + count, HudFontSpec.Size16, col, false, TextAnchor.UpperLeft, HudQuestsSpec.StepX, y,
                        HudQuestsSpec.StepW, HudQuestsSpec.StepH);
                    y += HudQuestsSpec.StepH;
                }
                Text desc = Hu.Para(body, "Desc", s.questDescription, HudFontSpec.Size16, Color.black, false, TextAnchor.UpperLeft, HudQuestsSpec.StepX, y,
                    HudQuestsSpec.StepW, HudQuestsSpec.DescH);
                desc.lineSpacing = HudQuestsSpec.DescLineHeight / (HudFontSpec.Size16 * GroupA.LineFactor);
                y += Mathf.Ceil(desc.preferredHeight / Hu.S) + HudQuestsSpec.BottomPad;
                ContentHeight(body, Mathf.Max(HudQuestsSpec.Detail.height, y));
            }
            tabs[0] = Tab(f, "Chính", tab == 0, HudQuestsSpec.MainTab, () => Show(0));
            tabs[1] = Tab(f, "Phụ", tab == 1, HudQuestsSpec.SideTab, () => Show(1));
            Show(tab);
        }

        public void Friends()
        {
            HudState s = hud.State;
            const float W = HudFriendsSpec.ListW, H = HudFriendsSpec.ListH, RowH = FriendRowSpec.Height;
            RectTransform f = Win("Friends", "Bạn bè", HudFriendsSpec.Box);
            Panel(f, "List", HudFriendsSpec.ListX, HudFriendsSpec.ListY, W, H);
            RectTransform rows = Scroll(f, "Rows", HudFriendsSpec.ListX, HudFriendsSpec.ListY, W, H, out _);
            RectTransform popup = null;
            void Draw()
            {
                ClearA(rows);
                if (s.friends.Count == 0)
                    TA(rows, "Empty", "Chưa có bạn bè.", HudFontSpec.Size16, NavyA, false, TextAnchor.MiddleCenter, HudFriendsSpec.Empty);
                for (int i = 0; i < s.friends.Count; i++)
                {
                    HudState.Friend fr = s.friends[i];
                    float top = FriendRowSpec.Top + RowH * i;
                    Image row = Hu.Hit(rows, "Row " + i, FriendRowSpec.X, top, FriendRowSpec.W, RowH);
                    TA(rows, "Name " + i, fr.name, HudFontSpec.Size18, NavyA, false, TextAnchor.UpperLeft, FriendRowSpec.TextX, top, FriendRowSpec.TextW,
                        FriendRowSpec.NameH);
                    TA(rows, "Level " + i, "Lv " + fr.level + (fr.online ? " - Đang online" : " - Đang offline"), HudFontSpec.Size16,
                        fr.online ? GreenA : LightGrayA, false, TextAnchor.UpperLeft, FriendRowSpec.TextX, top + FriendRowSpec.LevelDy, FriendRowSpec.TextW,
                        FriendRowSpec.LevelH);
                    Hu.Img(rows, "Dot " + i, fr.online ? GroupA.Online : GroupA.Offline, FriendRowSpec.DotX, top + FriendRowSpec.DotDy,
                        FriendRowSpec.DotSize, FriendRowSpec.DotSize);
                    float rowY = top;
                    Hu.Click(row, () => Popup(fr, rowY)).transition = Selectable.Transition.None;
                }
                ContentHeight(rows, Mathf.Max(H, FriendRowSpec.ContentPad + RowH * s.friends.Count));
            }
            void Popup(HudState.Friend fr, float rowY)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = Hu.Node(f, "Popup", HudFriendsSpec.Box.width - PopupSpec.Right,
                    Mathf.Clamp(HudFriendsSpec.ListY + rowY + PopupSpec.Drop, PopupSpec.MinY, HudFriendsSpec.Box.height - PopupSpec.BottomPad),
                    PopupSpec.W, PopupSpec.H);
                Image bg = Hu.Nine(popup, "Panel", PopupSpec.Panel, PopupSpec.Slice, 0, 0, PopupSpec.W, PopupSpec.H);
                bg.raycastTarget = true;
                void Item(string text, float y, Action act)
                {
                    Image it = Hu.Img(popup, text, PopupSpec.Item, PopupSpec.ItemX, y, PopupSpec.ItemW, PopupSpec.ItemH);
                    TA(it.transform, "Label", text, PopupSpec.ItemSize, DarkInk, false, TextAnchor.MiddleCenter, 0, 0, PopupSpec.ItemW, PopupSpec.ItemH);
                    Hu.Click(it, act);
                }
                Item("Chat với " + fr.name, PopupSpec.ChatY, () => { UnityEngine.Object.Destroy(popup.gameObject); UiKit.Toast(f, "Chưa nối máy chủ"); });
                Item("Xóa", PopupSpec.DeleteY, () =>
                {
                    UnityEngine.Object.Destroy(popup.gameObject);
                    UiKit.Confirm(f, "Bạn bè", "Xóa " + fr.name + " khỏi danh sách bạn bè?", () => { s.friends.Remove(fr); Draw(); }, null, "Xóa", "Hủy");
                });
            }
            Draw();
        }

        const float ClanL = HudClanSpec.L, ClanW = HudClanSpec.W;

        public void Clan(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Clan", "Sứ quân", HudClanSpec.Box);
            if (string.IsNullOrEmpty(s.clanName)) ClanList(f, s);
            else ClanMine(f, s, tab);
        }

        void ClanList(RectTransform f, HudState s)
        {
            float L = ClanL, W = ClanW;
            FieldA(f, "Search", "Tìm theo tên sứ quân", ClanListSpec.SearchMax, L, ClanListSpec.SearchY, W - ClanListSpec.SearchPad, ClanListSpec.SearchH);
            BtnA(f, "Tìm", GroupA.Button.Blue, L + W - ClanListSpec.FindW, ClanListSpec.SearchY, ClanListSpec.FindW, ClanListSpec.SearchH, null);
            Panel(f, "List", ClanListSpec.Panel);
            RectTransform rows = Scroll(f, "Rows", ClanListSpec.Rows, out _);
            if (s.clans.Count == 0)
                TA(rows, "Empty", "Chưa có sứ quân nào.", HudFontSpec.Size16, SlateA, false, TextAnchor.MiddleCenter, 0, ClanListSpec.EmptyY, W,
                    ClanListSpec.EmptyH);
            const float RowH = ClanListSpec.RowH;
            for (int i = 0; i < s.clans.Count; i++)
            {
                HudState.Clan c = s.clans[i];
                Image row = Hu.Nine(rows, "Row " + i, GroupA.RowCard, GroupA.RowCardSlice, ClanListSpec.RowX, ClanListSpec.RowTop + RowH * i, W,
                    RowH - ClanListSpec.RowGap);
                Hu.Img(row.transform, "Flag", HudClanSpec.TagPrefix + Mathf.Clamp(c.flag, 0, HudClanSpec.MaxFlag), ClanListSpec.FlagX,
                    (RowH - ClanListSpec.RowGap - ClanListSpec.FlagH) / 2, ClanListSpec.FlagW, ClanListSpec.FlagH);
                TA(row.transform, "Name", c.name, HudFontSpec.Size18, NavyA, false, TextAnchor.UpperLeft, ClanListSpec.Name);
                TA(row.transform, "Info", "Cấp " + c.level + ", " + c.members + " / " + c.capacity + " quân", HudFontSpec.Size16, SlateA, false,
                    TextAnchor.UpperLeft, ClanListSpec.Info);
                TA(row.transform, "Leader", "Chủ soái: " + c.leader, HudFontSpec.Size14, GreyA, false, TextAnchor.UpperLeft, ClanListSpec.Leader);
                if (c.members < c.capacity)
                    BtnA(row.transform, "Xin vào", GroupA.Button.Blue, W - ClanListSpec.JoinRight, (RowH - ClanListSpec.RowGap - ClanListSpec.JoinH) / 2,
                        ClanListSpec.JoinW, ClanListSpec.JoinH, null, ClanListSpec.JoinSize);
            }
            ContentHeight(rows, Mathf.Max(ClanListSpec.MinContentH, RowH * s.clans.Count + ClanListSpec.ContentPad));
            float by = ClanListSpec.BottomY, bh = ClanListSpec.BottomH;
            BtnA(f, "<", GroupA.Button.Blue, L, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            TA(f, "Page", "Trang 1", HudFontSpec.Size16, SlateA, false, TextAnchor.MiddleCenter, L + ClanListSpec.PageDx, by, ClanListSpec.PageW, bh);
            BtnA(f, ">", GroupA.Button.Blue, L + ClanListSpec.NextDx, by, ClanListSpec.NavSize, ClanListSpec.NavSize, null);
            BtnA(f, "12 châu", GroupA.Button.Blue, L + W - ClanListSpec.ZonesRight, by, ClanListSpec.ZonesW, bh, null);
            BtnA(f, "Lập sứ quân", GroupA.Button.Yellow, L + W - ClanListSpec.CreateRight, by, ClanListSpec.CreateW, bh, null);
        }

        void ClanMine(RectTransform f, HudState s, int tab)
        {
            string[] names = { "Tổng quan", "Hoạt động", "Thành viên", "Nhật ký" };
            var tabs = new Image[names.Length];
            RectTransform page = Hu.Node(f, "Page", HudClanSpec.Page);
            void Show(int k)
            {
                for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                ClearA(page);
                switch (k)
                {
                    case 0: ClanOverview(page, s); break;
                    case 1: ClanActivity(page, s); break;
                    case 2: ClanMembers(page, s); break;
                    default: ClanLog(page, s); break;
                }
            }
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, names[i], i == tab, HudClanSpec.TabX + HudClanSpec.TabStep * i, HudClanSpec.TabY, HudClanSpec.TabW, HudClanSpec.TabH,
                    () => Show(k));
            }
            Show(Mathf.Clamp(tab, 0, names.Length - 1));
        }

        static void ClanOverview(RectTransform page, HudState s)
        {
            Hu.Img(page, "Banner", HudClanSpec.BannerPrefix + Mathf.Clamp(s.clanFlag, 0, HudClanSpec.MaxFlag), OverviewSpec.Banner);
            TA(page, "Name", s.clanName, HudFontSpec.Size18, NavyA, false, TextAnchor.UpperLeft, OverviewSpec.Name);
            int count = s.clanMembers.Count;
            TA(page, "Level", "Cấp " + s.clanLevel + ", " + count + " / " + s.clanCapacity + " quân", HudFontSpec.Size16, SlateA, false,
                TextAnchor.UpperLeft, OverviewSpec.Level);
            string leader = !string.IsNullOrEmpty(s.clanLeader) ? s.clanLeader : count > 0 ? s.clanMembers[0].name : "";
            TA(page, "Leader", "Chủ soái: " + leader, HudFontSpec.Size16, SlateA, false, TextAnchor.UpperLeft, OverviewSpec.Leader);
            (string label, string icon, string value, float ratio, string bar)[] rows =
            {
                ("Thanh thế", OverviewSpec.Prestige, Dots(s.clanPrestige) + " / " + Dots(s.clanPrestigeNext),
                    s.clanPrestigeNext > 0 ? (float)s.clanPrestige / s.clanPrestigeNext : 0, GroupA.BarPrestige),
                ("Quân lương", OverviewSpec.Fund, Dots(s.clanFund) + " / " + Dots(s.clanFundMax),
                    s.clanFundMax > 0 ? (float)s.clanFund / s.clanFundMax : 0, GroupA.BarExp),
                ("Quân công tuần", OverviewSpec.Merit, s.clanWeekMerit + "  (góp " + s.clanDonated + " / " + s.clanDonateMax + ")", -1, null),
                ("Duy trì / tuần", GroupA.Xu, Dots(s.clanUpkeep) + " Xu", -1, null),
            };
            for (int i = 0; i < rows.Length; i++)
            {
                float top = OverviewSpec.RowTop + OverviewSpec.RowStep * i;
                Hu.Img(page, rows[i].label + " Icon", rows[i].icon, OverviewSpec.IconX, top + OverviewSpec.IconDy, OverviewSpec.IconSize, OverviewSpec.IconSize);
                TA(page, rows[i].label, rows[i].label, HudFontSpec.Size16, NavyA, false, TextAnchor.UpperLeft, OverviewSpec.LabelX, top + OverviewSpec.TextDy,
                    OverviewSpec.LabelW, OverviewSpec.TextH);
                if (rows[i].bar != null)
                {
                    Hu.Img(page, rows[i].label + " Trough", GroupA.Trough, OverviewSpec.TroughX, top + OverviewSpec.TroughDy, OverviewSpec.TroughW,
                        OverviewSpec.TroughH);
                    Image fill = Hu.Img(page, rows[i].label + " Fill", rows[i].bar, OverviewSpec.FillX, top + OverviewSpec.FillDy, OverviewSpec.FillW,
                        OverviewSpec.FillH);
                    fill.type = Image.Type.Filled;
                    fill.fillMethod = Image.FillMethod.Horizontal;
                    fill.fillAmount = Mathf.Clamp01(rows[i].ratio);
                }
                TA(page, rows[i].label + " Value", rows[i].value, HudFontSpec.Size16, SlateA, false, TextAnchor.UpperRight, OverviewSpec.ValueX,
                    top + OverviewSpec.TextDy, OverviewSpec.ValueW, OverviewSpec.TextH);
            }
            Hu.Nine(page, "NoticeBox", GroupA.RowCard, GroupA.RowCardSlice, OverviewSpec.NoticeBox);
            TA(page, "Notice", string.IsNullOrEmpty(s.clanNotice) ? "Cáo thị: (chưa có)" : "Cáo thị: " + s.clanNotice, HudFontSpec.Size16, SlateA, false,
                TextAnchor.UpperLeft, OverviewSpec.Notice);
            BtnA(page, "Góp", GroupA.Button.Yellow, OverviewSpec.Donate, null);
            BtnA(page, "Rời", GroupA.Button.Red, OverviewSpec.Leave, null);
        }

        static void ClanActivity(RectTransform page, HudState s)
        {
            RectTransform c = Scroll(page, "Body", ActivitySpec.Body, out _);
            void Box(string name, float y, float h) => Hu.Nine(c, name, GroupA.RowCard, GroupA.RowCardSlice, ActivitySpec.BoxX, y, ClanW, h);
            void Act(string name, string icon, string title, string sub, float y)
            {
                Box(name, y, ActivitySpec.ActH);
                Hu.Img(c, name + " Icon", icon, ActivitySpec.IconX, y + ActivitySpec.IconDy, ActivitySpec.IconSize, ActivitySpec.IconSize);
                TA(c, name + " Title", title, HudFontSpec.Size18, NavyA, false, TextAnchor.UpperLeft, ActivitySpec.TextX, y + ActivitySpec.TitleDy,
                    ActivitySpec.TextW, ActivitySpec.TitleH);
                TA(c, name + " Sub", sub, HudFontSpec.Size14, GreyA, false, TextAnchor.UpperLeft, ActivitySpec.TextX, y + ActivitySpec.SubDy,
                    ActivitySpec.TextW, ActivitySpec.SubH);
            }
            Act("Raid", ActivitySpec.Raid, "Tiễu phỉ", $"Còn {s.clanRaidLeft} / {s.clanRaidMax} lượt tuần này", ActivitySpec.RaidY);
            Act("Boss", ActivitySpec.Boss, "Phỉ tướng", $"Còn {s.clanBossLeft} / {s.clanBossMax} lượt tuần này", ActivitySpec.BossY);
            Act("War", HudClanSpec.TagPrefix + Mathf.Clamp(s.clanFlag, 0, HudClanSpec.MaxFlag), "Tranh hùng 12 châu", "Công thành Chủ nhật 19:00 đến 21:00",
                ActivitySpec.WarY);
            BtnA(c, "Xem", GroupA.Button.Blue, ActivitySpec.View, null);
            Box("Status", ActivitySpec.StatusY, ActivitySpec.StatusH);
            TA(c, "Status Title", "Chưa có lượt nào đang diễn ra", HudFontSpec.Size16, NavyA, false, TextAnchor.UpperCenter, ActivitySpec.StatusTitle);
            TA(c, "Status Sub", "Gặp NPC Quân Sư Trại trong doanh trại để khởi binh (Thống lĩnh trở lên).", HudFontSpec.Size14, GreyA, false,
                TextAnchor.UpperCenter, ActivitySpec.StatusSub);
            TA(c, "GoalsTitle", "Mục tiêu tuần", HudFontSpec.Size16, NavyA, false, TextAnchor.UpperLeft, ActivitySpec.GoalsTitle);
            float y = ActivitySpec.GoalTop;
            for (int i = 0; i < s.clanGoals.Count; i++, y += ActivitySpec.GoalStep)
            {
                HudState.ClanGoal g = s.clanGoals[i];
                Box("Goal " + i, y, ActivitySpec.GoalH);
                Hu.Img(c, "Goal Icon " + i, HudClanSpec.GoalPrefix + Mathf.Clamp(g.icon, HudClanSpec.MinGoalIcon, HudClanSpec.MaxGoalIcon), ActivitySpec.GoalIconX,
                    y + ActivitySpec.GoalIconDy, ActivitySpec.GoalIconSize, ActivitySpec.GoalIconSize);
                TA(c, "Goal Name " + i, g.name, HudFontSpec.Size16, SlateA, false, TextAnchor.UpperLeft, ActivitySpec.GoalTextX, y + ActivitySpec.GoalNameDy,
                    ActivitySpec.GoalTextW, ActivitySpec.GoalNameH);
                TA(c, "Goal Mine " + i, "Bạn góp " + g.mine, HudFontSpec.Size14, GreyA, false, TextAnchor.UpperLeft, ActivitySpec.GoalTextX,
                    y + ActivitySpec.GoalMineDy, ActivitySpec.GoalTextW, ActivitySpec.GoalMineH);
                if (g.done)
                    TA(c, "Goal Done " + i, "Đã đạt", HudFontSpec.Size14, GoalDoneInk, false, TextAnchor.UpperRight, ActivitySpec.GoalBarX,
                        y + ActivitySpec.GoalDoneDy, ActivitySpec.GoalBarW, ActivitySpec.GoalDoneH);
                Hu.Img(c, "Goal Trough " + i, GroupA.Trough, ActivitySpec.GoalBarX, y + ActivitySpec.GoalTroughDy, ActivitySpec.GoalBarW,
                    ActivitySpec.GoalTroughH);
                Image fill = Hu.Img(c, "Goal Fill " + i, GroupA.BarPrestige, ActivitySpec.GoalFillX, y + ActivitySpec.GoalFillDy, ActivitySpec.GoalFillW,
                    ActivitySpec.GoalFillH);
                fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal;
                fill.fillAmount = Mathf.Clamp01(g.done ? 1 : g.progress);
            }
            ContentHeight(c, Mathf.Max(ActivitySpec.MinContentH, y + ActivitySpec.ContentPad));
        }

        static void ClanMembers(RectTransform page, HudState s)
        {
            TA(page, "HeadName", "Thành viên", HudFontSpec.Size16, NavyA, false, TextAnchor.UpperLeft, MembersSpec.HeadName);
            TA(page, "HeadLevel", "Cấp", HudFontSpec.Size16, NavyA, false, TextAnchor.UpperCenter, MembersSpec.HeadLevel);
            TA(page, "HeadRole", "Chức", HudFontSpec.Size16, NavyA, false, TextAnchor.UpperCenter, MembersSpec.HeadRole);
            TA(page, "HeadMerit", "Quân công", HudFontSpec.Size16, NavyA, false, TextAnchor.UpperRight, MembersSpec.HeadMerit);
            Panel(page, "List", MembersSpec.List);
            RectTransform rows = Scroll(page, "Rows", MembersSpec.List, out _);
            for (int i = 0; i < s.clanMembers.Count; i++)
            {
                HudState.ClanMember m = s.clanMembers[i];
                float top = MembersSpec.RowTop + MembersSpec.RowStep * i;
                Hu.Nine(rows, "Row " + i, GroupA.RowCard, GroupA.RowCardSlice, MembersSpec.RowX, top, MembersSpec.RowW, MembersSpec.RowH);
                bool leader = m.role == "Chủ soái";
                Hu.Img(rows, "Dot " + i, m.online ? GroupA.Online : GroupA.Offline, MembersSpec.DotX, top + MembersSpec.DotDy, MembersSpec.DotW, MembersSpec.DotH);
                Hu.Img(rows, "Role " + i, HudClanSpec.RolePrefix + (leader ? MembersSpec.RoleLeader : m.role == "Tinh binh" ? MembersSpec.RoleElite : MembersSpec.RoleNone),
                    MembersSpec.RoleX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                TA(rows, "Name " + i, m.name, HudFontSpec.Size16, leader ? NavyA : MemberInk, false, TextAnchor.UpperLeft, MembersSpec.NameX,
                    top + MembersSpec.TextDy, MembersSpec.NameW, MembersSpec.TextH);
                TA(rows, "Level " + i, m.level.ToString(), HudFontSpec.Size16, SlateA, false, TextAnchor.UpperCenter, MembersSpec.LevelX,
                    top + MembersSpec.TextDy, MembersSpec.LevelW, MembersSpec.TextH);
                TA(rows, "RoleName " + i, m.role, HudFontSpec.Size16, SlateA, false, TextAnchor.UpperCenter, MembersSpec.RoleNameX, top + MembersSpec.TextDy,
                    MembersSpec.RoleNameW, MembersSpec.TextH);
                Hu.Img(rows, "MeritIcon " + i, OverviewSpec.Merit, MembersSpec.MeritIconX, top + MembersSpec.TextDy, MembersSpec.IconSize, MembersSpec.IconSize);
                TA(rows, "Merit " + i, Dots(m.merit), HudFontSpec.Size16, SlateA, false, TextAnchor.UpperRight, MembersSpec.MeritX, top + MembersSpec.TextDy,
                    MembersSpec.MeritW, MembersSpec.TextH);
            }
            ContentHeight(rows, Mathf.Max(MembersSpec.MinContentH, MembersSpec.ContentPad + MembersSpec.RowStep * s.clanMembers.Count));
        }

        static void ClanLog(RectTransform page, HudState s)
        {
            Panel(page, "List", ClanLogSpec.List);
            RectTransform rows = Scroll(page, "Rows", ClanLogSpec.List, out _);
            if (s.clanLogs.Count == 0)
                TA(rows, "Empty", "Chưa có nhật ký.", HudFontSpec.Size16, SlateA, false, TextAnchor.MiddleCenter, ClanLogSpec.Empty);
            for (int i = 0; i < s.clanLogs.Count; i++)
            {
                HudState.ClanLog l = s.clanLogs[i];
                float top = ClanLogSpec.RowTop + ClanLogSpec.RowStep * i;
                Hu.Nine(rows, "Row " + i, GroupA.RowCard, GroupA.RowCardSlice, ClanLogSpec.RowX, top, ClanLogSpec.RowW, ClanLogSpec.RowH);
                TA(rows, "Time " + i, l.time, HudFontSpec.Size14, GreyA, false, TextAnchor.UpperLeft, ClanLogSpec.TextX, top + ClanLogSpec.TimeDy,
                    ClanLogSpec.TextW, ClanLogSpec.TimeH);
                TA(rows, "Text " + i, l.text, HudFontSpec.Size16, SlateA, false, TextAnchor.UpperLeft, ClanLogSpec.TextX, top + ClanLogSpec.TextDy,
                    ClanLogSpec.TextW, ClanLogSpec.TextH);
            }
            ContentHeight(rows, Mathf.Max(ClanLogSpec.MinContentH, ClanLogSpec.ContentPad + ClanLogSpec.RowStep * s.clanLogs.Count));
        }

        internal static void DemoClan(HudState s)
        {
            s.clanName = "SuQuanA"; s.clanLevel = 3; s.clanFlag = 0; s.clanCapacity = 30; s.clanLeader = "NguoiChoiA";
            s.clanPrestige = 12692; s.clanPrestigeNext = 9500; s.clanFund = 123011; s.clanFundMax = 150000;
            s.clanWeekMerit = 30; s.clanDonated = 0; s.clanDonateMax = 50; s.clanUpkeep = 15000;
            s.clanNotice = "Tối nay 21:00 đi Bạch Hổ.";
            s.clanRaidLeft = 2; s.clanRaidMax = 2; s.clanBossLeft = 1; s.clanBossMax = 1;
            s.clanMembers.Clear();
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiA", level = 124, role = "Chủ soái", merit = 36, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiB", level = 134, role = "Tinh binh", merit = 51, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiC", level = 131, role = "Tinh binh", merit = 36, online = true });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiD", level = 121, role = "Tinh binh", merit = 36 });
            s.clanMembers.Add(new HudState.ClanMember { name = "NguoiChoiE", level = 102, role = "Tinh binh", merit = 30 });
            s.clanGoals.Clear();
            s.clanGoals.Add(new HudState.ClanGoal { name = "Thắng trận đánh quái", icon = 1, progress = 1, done = true });
            s.clanGoals.Add(new HudState.ClanGoal { name = "Đi bản đồ", icon = 2, progress = 0.4f });
            s.clanLogs.Clear();
            s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = "Mục tiêu tuần 2026W48: đạt 3 / 3 mục, Thanh thế +900" });
            s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = "Đã trả duy trì tuần này 15.000 Xu" });
            foreach (string n in new[] { "NguoiChoiF", "NguoiChoiE", "NguoiChoiD", "NguoiChoiB" })
                s.clanLogs.Add(new HudState.ClanLog { time = "00:05 30/11", text = n + " được phong Tinh binh" });
        }
    }
}
