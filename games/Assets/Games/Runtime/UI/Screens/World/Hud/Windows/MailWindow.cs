using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MailContentSpec = Games.UI.Specs.HudMailSpec.Content;
using MailRowSpec = Games.UI.Specs.HudMailSpec.Row;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Mail()
        {
            HudState s = _hud.State;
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
            for (int i = 0; i < s.Mails.Count; i++) MailRow(list, s.Mails[i], HudMailSpec.RowX, HudMailSpec.RowTop + HudMailSpec.RowStep * i);
            ContentHeight(list, Mathf.Max(HudMailSpec.List.height, HudMailSpec.RowTop + HudMailSpec.RowStep * s.Mails.Count));
            Label(f, "Pick", "Chọn thư để xem nội dung.", HudMailSpec.HintSize, Ink, false, TextAnchor.MiddleCenter, HudMailSpec.Pick);
            Image line = UiKit.Image("Line", f, UiColor.Of(HudColorSpec.MailDivider));
            line.raycastTarget = false;
            Hu.Put(line.rectTransform, HudMailSpec.Line);
            Label(f, "NoItem", "(Không có vật phẩm)", HudMailSpec.HintSize, Ink, false, TextAnchor.MiddleCenter, HudMailSpec.NoItem);
            Btn(f, "Xóa hết", true, HudMailSpec.DeleteAll, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            Btn(f, "Xóa", false, HudMailSpec.Delete, null);
            Btn(f, "Nhận", false, HudMailSpec.Claim, null);
            Btn(f, "Nhận hết", true, HudMailSpec.ClaimAll, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            MailDetail(f, list, s);
        }

        static void MailRow(RectTransform list, HudState.Mail m, float x, float y)
        {
            Image row = Card(list, m.Title, m.Read ? HudCommonSpec.RowCardDim : HudCommonSpec.RowCard, x, y, MailRowSpec.W, MailRowSpec.H);
            Hu.Img(row.transform, "Icon", m.Read ? MailRowSpec.IconOpen : MailRowSpec.IconClosed, MailRowSpec.Icon);
            if (!m.Read) Hu.Img(row.transform, "Dot", HudClusterSpec.BadgeDot, MailRowSpec.DotRect);
            Label(row.transform, "Title", m.Title, MailRowSpec.TitleSize, m.Read ? UiColor.Of(Palette.Gray) : Ink, true,
                TextAnchor.MiddleLeft, MailRowSpec.Title);
            Label(row.transform, "From", m.Sender, MailRowSpec.SmallSize, m.Read ? UiColor.Of(Palette.Gray) : Ink, false, TextAnchor.MiddleLeft, MailRowSpec.From);
            Label(row.transform, "Time", m.Time, MailRowSpec.SmallSize, UiColor.Of(Palette.Gray), false, TextAnchor.MiddleRight,
                m.Claimed ? MailRowSpec.TimeClaimedX : MailRowSpec.TimeX, MailRowSpec.TimeY, MailRowSpec.TimeW, MailRowSpec.TimeH);
            if (m.Claimed)
            {
                Image stamp = Hu.Img(row.transform, "Claimed", MailRowSpec.Stamp, MailRowSpec.StampRect);
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, MailRowSpec.StampAngle);
            }
            else if (m.Gift) Label(row.transform, "Gift", "quà", MailRowSpec.SmallSize, UiColor.Of(Palette.Gdx.Orange), false, TextAnchor.MiddleRight, MailRowSpec.Gift);
        }

        internal static List<(float x, float tint)> GiftCells(int count, bool claimed)
        {
            var cells = new List<(float x, float tint)>();
            for (int i = 0; i < count; i++) cells.Add((MailContentSpec.GiftX + MailContentSpec.GiftStep * i, claimed ? MailContentSpec.ClaimedTint : 1f));
            return cells;
        }

        internal static void Tint(Transform node, float k)
        {
            foreach (Graphic g in node.GetComponentsInChildren<Graphic>(true))
                if (!(g is Text)) g.color = new Color(g.color.r * k, g.color.g * k, g.color.b * k, g.color.a);
        }

        static RectTransform GiftRow(RectTransform detail, int count)
        {
            float w = HudMailSpec.Detail.width, h = MailContentSpec.GiftSize;
            RectTransform view = Hu.Node(detail, "Gifts", 0, MailContentSpec.GiftY, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = MailContentSpec.GiftX * 2 + MailContentSpec.GiftStep * Mathf.Max(0, count - 1) + h;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }

        void MailDetail(RectTransform f, RectTransform list, HudState s)
        {
            if (s.MailExtras.Count == 0) return;
            Transform pick = f.Find("Pick"), none = f.Find("NoItem");
            RectTransform detail = Hu.Node(f, "MailDetail", HudMailSpec.Detail);
            HudState.Mail selected = null;

            void Show(HudState.Mail m)
            {
                selected = m;
                m.Read = true;
                for (int i = detail.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(detail.GetChild(i).gameObject);
                if (pick != null) pick.gameObject.SetActive(false);
                s.MailExtras.TryGetValue(m, out HudState.MailExtra extra);
                Label(detail, "Title", m.Title, MailContentSpec.TitleSize, Ink, true, TextAnchor.MiddleLeft, MailContentSpec.Title);
                Label(detail, "From", "Người gửi: " + m.Sender + "    " + m.Time, MailContentSpec.TextSize, SqbGray, false, TextAnchor.MiddleLeft,
                    MailContentSpec.From);
                Hu.Para(detail, "Body", extra?.Body ?? "", MailContentSpec.TextSize, TextInk, false, TextAnchor.UpperLeft, MailContentSpec.Body);
                if (f.Find("Line") is Transform ln && ln.GetComponent<Image>() is Image li) li.color = SqbPale;
                bool hasItems = extra != null && extra.Items.Count > 0;
                if (none != null) none.gameObject.SetActive(!hasItems);
                if (hasItems)
                {
                    List<(float x, float tint)> cells = GiftCells(extra.Items.Count, m.Claimed);
                    RectTransform row = GiftRow(detail, cells.Count);
                    const float size = MailContentSpec.GiftSize;
                    for (int i = 0; i < cells.Count; i++)
                    {
                        ItemStack it = extra.Items[i];
                        RectTransform gift = Hu.Node(row, "Gift " + i, cells[i].x, 0, size, size);
                        EmptySlot(gift, "Slot", 0, 0, size);
                        ItemSlot(gift, "Item", it, 0, 0, size, () => ItemInfo(it, -1, -1));
                        if (cells[i].tint < 1) Tint(gift, cells[i].tint);
                    }
                }
                if (m.Claimed && hasItems)
                    Label(detail, "Claimed", "Đã nhận", MailContentSpec.TextSize, SqbGray, false, TextAnchor.MiddleRight, MailContentSpec.Claimed);
            }

            for (int i = 0; i < list.childCount && i < s.Mails.Count; i++)
            {
                HudState.Mail m = s.Mails[i];
                if (list.GetChild(i).GetComponent<Image>() is Image row) Hu.Click(row, () => Show(m));
            }
            void Claim(bool all)
            {
                string msg = "";
                foreach (HudState.Mail m in all ? new List<HudState.Mail>(s.Mails) : new List<HudState.Mail> { selected })
                    if (m != null && !m.Claimed && s.MailExtras.TryGetValue(m, out HudState.MailExtra e) && e.Items.Count > 0) msg = WorldData.Source?.ClaimMail(s, m);
                s.MailDot = s.Mails.Exists(m => !m.Read);
                Mail();
                HudToast(msg);
            }
            foreach ((string label, bool all) in new[] { ("Nhận", false), ("Nhận hết", true) })
                if (f.Find(label)?.GetComponent<Button>() is Button b)
                {
                    b.onClick.RemoveAllListeners();
                    bool a = all;
                    b.onClick.AddListener(() => Claim(a));
                }
        }
    }
}
