using System;
using System.Collections.Generic;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MailRowSpec = Games.UI.Specs.HudMailSpec.Row;
using BossRowSpec = Games.UI.Specs.HudBachHoSpec.Row;
using CheckinWindowSpec = Games.UI.Specs.HudCheckinSpec.Window;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Mail()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Mail", "HÒM THƯ", HudMailSpec.Box, HudMailSpec.Grow);
            string[] names = { "Danh sách thư", "Thư đã gửi", "Gửi thư" };
            var tabs = new Image[names.Length];
            float[] tx = HudMailSpec.TabX, tw = HudMailSpec.TabW;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, names[i], i == 0, tx[i], HudMailSpec.TabY, tw[i], HudMailSpec.TabH, () => { for (int j = 0; j < names.Length; j++) SetTab(tabs[j], j == k); });
            }
            Panel(f, "List", HudMailSpec.List);
            Panel(f, "Detail", HudMailSpec.Detail);
            RectTransform list = Scroll(f, "Rows", HudMailSpec.List, out _);
            for (int i = 0; i < s.mails.Count; i++) MailRow(list, s.mails[i], HudMailSpec.RowX, HudMailSpec.RowTop + HudMailSpec.RowStep * i);
            ContentHeight(list, Mathf.Max(HudMailSpec.List.height, HudMailSpec.RowTop + HudMailSpec.RowStep * s.mails.Count));
            Label(f, "Pick", "Chọn thư để xem nội dung.", HudMailSpec.HintSize, Ink, false, TextAnchor.MiddleCenter, HudMailSpec.Pick);
            Image line = UiKit.Image("Line", f, UiColor.Of(HudColorSpec.MailDivider));
            line.raycastTarget = false;
            Hu.Put(line.rectTransform, HudMailSpec.Line);
            Label(f, "NoItem", "(Không có vật phẩm)", HudMailSpec.HintSize, Ink, false, TextAnchor.MiddleCenter, HudMailSpec.NoItem);
            Btn(f, "Xóa hết", true, HudMailSpec.DeleteAll, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            Btn(f, "Xóa", false, HudMailSpec.Delete, null);
            Btn(f, "Nhận", false, HudMailSpec.Claim, null);
            Btn(f, "Nhận hết", true, HudMailSpec.ClaimAll, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            MockMail(f, list, s);
        }

        static void MailRow(RectTransform list, HudState.Mail m, float x, float y)
        {
            Image row = Card(list, m.title, m.read ? HudGroupASpec.RowCardDim : HudGroupASpec.RowCard, x, y, MailRowSpec.W, MailRowSpec.H);
            Hu.Img(row.transform, "Icon", m.read ? MailRowSpec.IconOpen : MailRowSpec.IconClosed, MailRowSpec.Icon);
            if (!m.read) Hu.Img(row.transform, "Dot", HudClusterSpec.BadgeDot, MailRowSpec.DotRect);
            Label(row.transform, "Title", m.title, MailRowSpec.TitleSize, m.read ? UiColor.Of(Palette.Gray) : Ink, true,
                TextAnchor.MiddleLeft, MailRowSpec.Title);
            Label(row.transform, "From", m.sender, MailRowSpec.SmallSize, m.read ? UiColor.Of(Palette.Gray) : Ink, false, TextAnchor.MiddleLeft, MailRowSpec.From);
            Label(row.transform, "Time", m.time, MailRowSpec.SmallSize, UiColor.Of(Palette.Gray), false, TextAnchor.MiddleRight,
                m.claimed ? MailRowSpec.TimeClaimedX : MailRowSpec.TimeX, MailRowSpec.TimeY, MailRowSpec.TimeW, MailRowSpec.TimeH);
            if (m.claimed)
            {
                Image stamp = Hu.Img(row.transform, "Claimed", MailRowSpec.Stamp, MailRowSpec.StampRect);
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, MailRowSpec.StampAngle);
            }
            else if (m.gift) Label(row.transform, "Gift", "quà", MailRowSpec.SmallSize, UiColor.Of(Palette.Gdx.Orange), false, TextAnchor.MiddleRight, MailRowSpec.Gift);
        }

        public void Zone()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Zone", "Khu vực", HudZoneSpec.Box, HudZoneSpec.Grow);
            Label(f, "Map", hud.MapName, HudZoneSpec.LabelSize, Ink, false, TextAnchor.MiddleLeft, HudZoneSpec.Map);
            Label(f, "Current", "Khu vực: " + s.zone, HudZoneSpec.LabelSize, UiColor.Of(Palette.Gdx.Orange), false, TextAnchor.MiddleRight, HudZoneSpec.Current);
            Panel(f, "Inner", HudZoneSpec.Inner);
            RectTransform list = Scroll(f, "Zones", HudZoneSpec.Inner, out _);
            int rows = (s.zoneCount + 1) / HudZoneSpec.Columns;
            for (int i = 0; i < s.zoneCount; i++)
            {
                int zone = i;
                float x = i % HudZoneSpec.Columns == 0 ? HudZoneSpec.CellXEven : HudZoneSpec.CellXOdd, y = HudZoneSpec.CellTop + HudZoneSpec.CellStep * (i / HudZoneSpec.Columns);
                Image cell = Card(list, "Zone " + i, HudGroupASpec.RowCard, x, y, HudZoneSpec.CellW, HudZoneSpec.CellH);
                Image box = Hu.Img(cell.transform, "Number", HudZoneSpec.NumberBox, HudZoneSpec.Number);
                int popN = i < s.zonePopulation.Length ? s.zonePopulation[i] : 0;
                bool full = (i < s.zoneStatus.Length ? s.zoneStatus[i] : 0) == HudZoneSpec.FullStatus;
                Hu.Txt(box.transform, "N", i.ToString(), HudZoneSpec.NumberSize, full ? Color.red : Color.white, true, TextAnchor.MiddleCenter,
                    HudZoneSpec.Number, Edge.TL, HudFontSpec.Outline, Color.black);
                int pop = i < s.zonePopulation.Length ? s.zonePopulation[i] : 0;
                Label(cell.transform, "Population",
                    full ? $"Dân số: {HudZoneSpec.FullOpen}{pop}/{s.zoneCapacity}{HudZoneSpec.FullClose}" : $"Dân số: {pop}/{s.zoneCapacity}",
                    HudZoneSpec.LabelSize, Color.black, false, TextAnchor.MiddleLeft, HudZoneSpec.Population);
                Hu.Click(cell, () => { Close(); hud.SelectZone(zone); });
            }
            ContentHeight(list, Mathf.Max(HudZoneSpec.Inner.height, HudZoneSpec.CellTop + HudZoneSpec.CellStep * rows));
        }

        public void Events()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Events", "Lật hình may mắn", HudEventsSpec.Box, HudEventsSpec.Grow);
            Panel(f, "Cards", HudEventsSpec.Cards);
            Panel(f, "Info", HudEventsSpec.Info);
            Hu.Para(f, "Text", "Chọn vật phẩm để xem thông tin.", HudEventsSpec.TextSize, Color.black, false,
                TextAnchor.MiddleCenter, HudEventsSpec.Text);
            for (int r = 0; r < HudEventsSpec.Rows; r++)
                for (int c = 0; c < HudEventsSpec.Columns; c++)
                {
                    Image card = Card(f, $"Card {r}{c}", HudGroupASpec.RowCard, HudEventsSpec.CardX + HudEventsSpec.CardStepX * c,
                        HudEventsSpec.CardY + HudEventsSpec.CardStepY * r, HudEventsSpec.CardSize, HudEventsSpec.CardSize);
                    card.color = UiColor.Of(HudColorSpec.LuckyCard);
                    Hu.Img(card.transform, "Mark", HudEventsSpec.Mark, HudEventsSpec.MarkRect);
                    Hu.Click(card, null);
                }
            Label(f, "Flips", "Số lượt lật còn lại của bạn là: " + s.luckyFlips, HudEventsSpec.TextSize, Color.black, false, TextAnchor.MiddleCenter,
                HudEventsSpec.Flips);
            Btn(f, "Chọn", true, HudEventsSpec.Choose, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            Btn(f, "Lật x10", true, HudEventsSpec.Flip10, () => UiKit.Toast(f, "Chưa nối máy chủ"));
        }

        public void BaoDien()
        {
            RectTransform root = Begin("BaoDien", false);
            Image bg = Hu.Img(root, "Background", HudFrameSpec.FullScreen.Background, 0, 0, 0, 0);
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            var fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = HudFrameSpec.FullScreen.Aspect;
            Image plate = Hu.Nine(root, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, HudBaoDienSpec.PlateRect, Edge.T);
            Hu.Txt(plate.transform, "Title", "Bảo Điển", HudBaoDienSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, HudBaoDienSpec.Title,
                Edge.TL, HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke));
            RectTransform top = Hu.Node(root, "Tabs", HudBaoDienSpec.Tabs, Edge.T);
            Image content = Panel(root, "Content", 0, 0, 0, 0);
            content.rectTransform.anchorMin = new Vector2(0, 0);
            content.rectTransform.anchorMax = new Vector2(1, 1);
            content.rectTransform.offsetMin = new Vector2(HudBaoDienSpec.ContentMin.x * HudStageSpec.Scale, HudBaoDienSpec.ContentMin.y * HudStageSpec.Scale);
            content.rectTransform.offsetMax = new Vector2(HudBaoDienSpec.ContentMax.x * HudStageSpec.Scale, HudBaoDienSpec.ContentMax.y * HudStageSpec.Scale);
            Text empty = Hu.Txt(content.transform, "Empty", "Hiện chưa có mùa Bảo Điển nào", HudBaoDienSpec.EmptySize, UiColor.Of(Palette.Gray), false,
                TextAnchor.MiddleCenter, 0, 0, 0, 0);
            UiKit.Stretch(empty.rectTransform);
            string[] names = { "Bảo Điển", "Nhiệm vụ" };
            var tabs = new Image[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(top, names[i], i == 0, HudBaoDienSpec.TabX + HudBaoDienSpec.TabStep * i, HudBaoDienSpec.TabY, HudBaoDienSpec.TabW,
                    HudBaoDienSpec.TabH, () =>
                {
                    for (int j = 0; j < names.Length; j++) SetTab(tabs[j], j == k);
                    empty.gameObject.SetActive(k == 0);
                });
            }
            Image close = Hu.Img(root, "Close", HudFrameSpec.Dialog.Close, HudBaoDienSpec.CloseRect, Edge.TR);
            Hu.Click(close, Close);
        }

        public void BachHo()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("BachHo", "Kết quả Bạch Hổ", HudBachHoSpec.Box, HudBachHoSpec.Grow);
            Label(f, "Status", s.bossStatus, HudBachHoSpec.StatusSize, Ink, false,
                TextAnchor.MiddleCenter, HudBachHoSpec.Status);
            Label(f, "Session", s.bossSession, HudBachHoSpec.SessionSize, UiColor.Of(Palette.Gdx.DarkGray), false,
                TextAnchor.MiddleCenter, HudBachHoSpec.Session);
            Label(f, "Killer", s.bossKiller, HudBachHoSpec.KillerSize, UiColor.Of(Palette.Red), false,
                TextAnchor.MiddleCenter, HudBachHoSpec.Killer);
            Text info = Label(f, "TierInfo", "", HudBachHoSpec.TierInfoSize, UiColor.Of(Palette.Gdx.DarkGray), false,
                TextAnchor.MiddleCenter, HudBachHoSpec.TierInfo);
            Panel(f, "List", HudBachHoSpec.List);
            RectTransform list = Scroll(f, "Rows", HudBachHoSpec.List, out ScrollRect scroll);
            var tabs = new Image[HudBachHoSpec.Tiers];
            void Fill(int tier)
            {
                foreach (Transform child in list) UnityEngine.Object.Destroy(child.gameObject);
                info.text = s.bossTierInfo.Length > tier ? s.bossTierInfo[tier] : "";
                List<HudState.BossRow> rows = s.bossTiers.Length > tier ? s.bossTiers[tier] : new List<HudState.BossRow>();
                for (int i = 0; i < rows.Count; i++) BossRow(list, i, rows[i]);
                ContentHeight(list, Mathf.Max(HudBachHoSpec.List.height, BossRowSpec.Top + BossRowSpec.Step * rows.Count));
                scroll.verticalNormalizedPosition = 1;
            }
            for (int i = 0; i < HudBachHoSpec.Tiers; i++)
            {
                int k = i;
                tabs[i] = Tab(f, "Bậc " + (i + 1), i == s.bossTier, HudBachHoSpec.TabX + HudBachHoSpec.TabStep * i, HudBachHoSpec.TabY,
                    HudBachHoSpec.TabW, HudBachHoSpec.TabH, () =>
                {
                    for (int j = 0; j < HudBachHoSpec.Tiers; j++) SetTab(tabs[j], j == k);
                    Fill(k);
                });
            }
            Fill(s.bossTier);
            Label(f, "Mine", s.bossMine, HudBachHoSpec.MineSize, Ink, false, TextAnchor.MiddleLeft, HudBachHoSpec.Mine);
            Label(f, "MineValue", s.bossMineValue, HudBachHoSpec.MineSize, Ink, false, TextAnchor.MiddleRight, HudBachHoSpec.MineValue);
            Btn(f, "Làm mới", true, HudBachHoSpec.Refresh, () => UiKit.Toast(f, "Chưa nối máy chủ"));
        }

        static void BossRow(RectTransform list, int i, HudState.BossRow r)
        {
            bool top3 = i < BossRowSpec.TopRanks;
            Image row = UiKit.Image("Row " + i, list, top3 ? UiColor.Of(HudColorSpec.BossTopRow) : UiColor.Of(HudColorSpec.BossRow));
            row.raycastTarget = false;
            Hu.Put(row.rectTransform, BossRowSpec.X, BossRowSpec.Top + BossRowSpec.Step * i, BossRowSpec.W, BossRowSpec.H);
            Color rank = i == 0 ? Color.red : i == 1 ? Color.blue : i == 2 ? UiColor.Of(Palette.Gdx.Orange) : Color.black;
            Label(row.transform, "Rank", (i + 1).ToString(), BossRowSpec.Size, rank, true, TextAnchor.MiddleCenter, BossRowSpec.Rank);
            Label(row.transform, "Name", r.name, BossRowSpec.Size, Color.black, false,
                TextAnchor.MiddleLeft, BossRowSpec.Name);
            Label(row.transform, "Level", "Lv " + r.level, BossRowSpec.Size, Color.black, false, TextAnchor.MiddleLeft, BossRowSpec.Level);
            Label(row.transform, "Damage", Dots(r.damage), BossRowSpec.Size, Color.black, false, TextAnchor.MiddleRight, BossRowSpec.Damage);
        }

        public void Welfare()
        {
            HudState s = hud.State;
            RectTransform root = Begin("Welfare", false);
            RectTransform fit = Hu.Fill(root, "Fit");
            fit.gameObject.AddComponent<HudFitWidth>().width = HudStageSpec.Width;
            RectTransform w = Hu.Node(fit, "Window", CheckinWindowSpec.Box, Edge.C);
            Image frame = Hu.Nine(w, "Frame", HudWelfareSpec.Frame, HudWelfareSpec.FrameSlice, CheckinWindowSpec.FrameRect);
            frame.raycastTarget = true;
            Image plate = Hu.Img(w, "TitlePlate", HudWelfareSpec.TitlePlum, CheckinWindowSpec.PlateRect);
            Text title = Hu.Txt(plate.transform, "Title", "Điểm Danh", CheckinWindowSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, CheckinWindowSpec.Title,
                Edge.TL, HudFontSpec.Outline, Color.black);
            Image close = Hu.Img(w, "Close", HudWelfareSpec.Close, CheckinWindowSpec.CloseRect);
            Hu.Click(close, Close);

            RectTransform page = Hu.Node(w, "Page", CheckinWindowSpec.Page);
            string[] names = { "Online", "Tri ân", "Mua chung", "Điểm danh", "Giftcode", "Nạp đầu" };
            string[] icons = CheckinWindowSpec.TabIcons;
            var tabs = new Image[CheckinWindowSpec.TabCount];
            void Show(int k)
            {
                foreach (Transform child in page) UnityEngine.Object.Destroy(child.gameObject);
                title.text = WelfareTitle(k, names, title.transform.parent);
                for (int j = 0; j < CheckinWindowSpec.TabCount; j++)
                {
                    tabs[j].sprite = Hu.Art != null ? Hu.Art.Get(j == k ? CheckinWindowSpec.TabOn : CheckinWindowSpec.Tab) : null;
                    WelfareTabLabel(tabs[j], j == k);
                }
                if (k == CheckinWindowSpec.CheckinTab) Checkin(page, s);
                else WelfareTab(k, page, s, hud.Character != null ? hud.Character.level : 0);
            }
            for (int i = 0; i < CheckinWindowSpec.TabCount; i++)
            {
                int k = i;
                tabs[i] = Hu.Img(w, names[i], i == CheckinWindowSpec.CheckinTab ? CheckinWindowSpec.TabOn : CheckinWindowSpec.Tab, CheckinWindowSpec.TabX,
                    CheckinWindowSpec.TabY + CheckinWindowSpec.TabStep * i, CheckinWindowSpec.TabW, CheckinWindowSpec.TabH);
                Hu.Img(tabs[i].transform, "Icon", icons[i], CheckinWindowSpec.TabIcon);
                Hu.Txt(tabs[i].transform, "Label", names[i], CheckinWindowSpec.TabLabelSize, Color.white, true, TextAnchor.MiddleCenter, CheckinWindowSpec.TabLabel);
                Hu.Click(tabs[i], () => Show(k));
            }
            if (s.welfareDot) Hu.Img(w, "Dot", HudClusterSpec.BadgeDot, CheckinWindowSpec.DotRect);
            Show(CheckinWindowSpec.CheckinTab);
        }

        static void Checkin(RectTransform page, HudState s)
        {
            page = CheckinScroll(page);
            Hu.Nine(page, "Trough", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, HudCheckinSpec.TroughRect);
            Image label = Hu.Img(page, "Today", HudWelfareSpec.Header.Gold, HudCheckinSpec.Today);
            Hu.Txt(label.transform, "Text", "Quà hôm nay", HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Ink), true, TextAnchor.MiddleCenter,
                HudCheckinSpec.TodayText);
            Hu.Img(page, "DayCard", s.checkedIn ? HudWelfareSpec.Card.Done : HudWelfareSpec.Card.On, HudCheckinSpec.DayCard);
            Hu.Txt(page, "Day", "Ngày " + s.checkinDay, HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Dark), true, TextAnchor.MiddleCenter,
                HudCheckinSpec.Day);
            Hu.Img(page, "Chest", HudCheckinSpec.Chest, HudCheckinSpec.ChestRect);
            Hu.Txt(page, "Can", "Có thể nhận được", HudCheckinSpec.CanSize, UiColor.Of(Palette.Gift.Accent), true, TextAnchor.MiddleCenter,
                HudCheckinSpec.Can);
            CheckinCells(page, s);
            Rect b = HudCheckinSpec.ButtonRect;
            GiftBtn(page, s.checkedIn ? "Đã điểm danh" : "Điểm danh", s.checkedIn ? HudCheckinSpec.ButtonDisabled : HudWelfareSpec.Button.Yellow, false,
                b.x, b.y, b.width, b.height, null);
            Hu.Nine(page, "Month", HudWelfareSpec.Trough, HudWelfareSpec.TroughSlice, HudCheckinSpec.Month);
            Hu.Txt(page, "MonthLabel", "Mốc tháng", HudCheckinSpec.TitleSize, UiColor.Of(Palette.Gift.Ink), true, TextAnchor.MiddleLeft,
                HudCheckinSpec.MonthLabel);
            CheckinCalendar(page, s);
        }

        public void WorldMap()
        {
            RectTransform root = Begin("WorldMap", false);
            Image bg = UiKit.Image("Sand", root, UiColor.Of(HudColorSpec.WorldSand));
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            RectTransform map = Hu.Node(root, "Map", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Hu.Put(map, Edge.C, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            var towns = HudWorldMapSpec.Towns;
            int level = hud.Character != null ? hud.Character.level : 0;
            var names = new Text[towns.Length];
            Image hand = null;
            void Select(int k)
            {
                for (int j = 0; j < names.Length; j++) names[j].color = j == k ? Color.red : Color.white;
                Hu.Put(hand.rectTransform, towns[k].x - HudWorldMapSpec.HandDx, towns[k].y - HudWorldMapSpec.HandDy, HudWorldMapSpec.HandW,
                    HudWorldMapSpec.HandH);
            }
            for (int i = 0; i < towns.Length; i++)
            {
                var t = towns[i];
                int k = i;
                names[i] = Hu.Txt(map, t.name, t.name, HudWorldMapSpec.NameSize, Color.white, true, TextAnchor.MiddleCenter,
                    t.x - HudWorldMapSpec.NameW / 2, t.y - HudWorldMapSpec.NameH / 2, HudWorldMapSpec.NameW, HudWorldMapSpec.NameH, Edge.TL,
                    HudWorldMapSpec.NameOutline, Color.black);
                if (Hu.Art != null && Hu.Art.title != null) names[i].font = Hu.Art.title;
                Hu.Click(names[i], () => Select(k));
                if (t.level >= 0)
                    Hu.Txt(map, t.name + " Lv", $"(Lv.{t.level})", HudWorldMapSpec.LevelSize, level < t.level ? UiColor.Of(HudColorSpec.TownLocked) : Color.black, false,
                        TextAnchor.MiddleCenter, t.lx - HudWorldMapSpec.LevelW / 2, t.ly - HudWorldMapSpec.LevelH / 2, HudWorldMapSpec.LevelW,
                        HudWorldMapSpec.LevelH);
            }
            hand = Hu.Img(map, "Hand", HudWorldMapSpec.Hand, HudWorldMapSpec.HandRect);
            Select(HudWorldMapSpec.DefaultTown);
            Btn(root, "Vào thành", true, HudWorldMapSpec.Enter, Close).transform.SetAsLastSibling();
            Hu.Put((RectTransform)root.Find("Vào thành"), Edge.B, HudWorldMapSpec.Enter);
            Image close = Hu.Img(root, "Close", HudFrameSpec.Dialog.Close, HudWorldMapSpec.CloseRect, Edge.TR);
            Hu.Click(close, Close);
        }
    }
}
