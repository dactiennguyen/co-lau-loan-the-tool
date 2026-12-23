using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MailContentSpec = Games.UI.Specs.HudMailSpec.Content;
using MailRowSpec = Games.UI.Specs.HudMailSpec.Row;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class MailWindow : HudWindowBase
    {
        public MailWindow(HudWindows host) : base(host) { }

        /// <summary>Người chơi mở Hòm thư: tab Danh sách thư, chưa chọn thư (Online: xin MailList).</summary>
        public void Open()
        {
            HudState s = Hud.State;
            s.Mail.Tab = 0;
            s.Mail.Selected = null;
            s.Mail.SentSelected = null;
            Hud.Mail.ListOpened(s);
            View();
        }

        /// <summary>Dựng cửa sổ theo <see cref="MailState.Tab"/> và thư đang chọn (mở, bấm, gói server về).</summary>
        public void View()
        {
            HudState s = Hud.State;
            HudMailSpec.Layout lay = HudMailSpec.Layout.Now;
            RectTransform f;
            if (StageMode.Portrait)
            {
                (int sw, int sh) = StageSize.Current();
                f = Dialog("Mail", L.T("mail.window.title"), FromStage(HudPortraitDialogSpec.Box(HudMailSpec.Portrait.W, HudMailSpec.Portrait.H, sw, sh)));
            }
            else f = Dialog("Mail", L.T("mail.window.title"), HudMailSpec.Box, HudMailSpec.Grow);
            string[] names = { L.T("mail.tab.list"), L.T("mail.tab.sent"), L.T("mail.tab.send") };
            float[] tx = lay.TabX, tw = lay.TabW;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                Tab(f, names[i], i == s.Mail.Tab, tx[i], lay.TabY, tw[i], lay.TabH, () =>
                {
                    if (s.Mail.Tab == k) return;
                    s.Mail.Tab = k;
                    if (k == 0) Hud.Mail.ListOpened(s);
                    else if (k == 1) Hud.Mail.SentOpened(s);
                    View();
                });
            }
            if (s.Mail.Tab == 2)
            {
                HudMailSendSpec.Layout send = HudMailSendSpec.Layout.Now;
                if (send.FormPanel) Panel(f, "List", send.Form);
                Panel(f, "Detail", send.Bag);
            }
            else
            {
                Panel(f, "List", lay.List);
                Panel(f, "Detail", lay.Detail);
            }
            if (s.Mail.Tab == 1) Host.MailSentTab(f, s);
            else if (s.Mail.Tab == 2) Host.MailSendTab(f, s);
            else MailListTab(f, s);
        }

        /// <summary>Vẽ lại Hòm thư giữ chỗ cuộn, rồi báo câu trả lời của việc vừa làm.</summary>
        void MailAct(string msg)
        {
            Host.KeepScroll(View);
            HudToast(msg);
        }

        void MailListTab(RectTransform f, HudState s)
        {
            if (s.Mail.Selected != null && !s.Mail.Inbox.Contains(s.Mail.Selected)) s.Mail.Selected = null;
            MailState.Mail sel = s.Mail.Selected;
            HudMailSpec.Layout lay = HudMailSpec.Layout.Now;
            RectTransform list = Scroll(f, "Rows", lay.List, out _);
            new ScrollList<MailState.Mail>(list, HudMailSpec.RowTop, HudMailSpec.RowStep, HudMailSpec.RowTop, lay.List.height, (_, i, top, m) =>
            {
                Image row = MailRow(list, m, HudMailSpec.RowX, top);
                UiKit.Click(row, () =>
                {
                    s.Mail.Selected = m;
                    MailAct(Hud.Mail.Open(s, m));
                });
            }).Fill(s.Mail.Inbox);
            DetailHints hints = Hints(f);
            Btn(f, L.T("mail.window.delete_all"), true, lay.DeleteAll,
                () => UiKit.Ask(CurrentRoot, MailMarketText.DeleteAllAsk, () => MailAct(Hud.Mail.DeleteSpent(s)), null));
            Btn(f, L.T("mail.window.delete"), sel != null, lay.Delete, () =>
            {
                if (sel == null) return;
                // Thư còn quà: server không xoá (game-server/docs/rules/mail.md), báo luôn thay cho câu hỏi mất quà của game gốc.
                if (sel.Claimable) HudToast(MailMarketText.DeleteGift);
                else UiKit.Ask(CurrentRoot, MailMarketText.DeleteAsk, () => MailAct(Hud.Mail.Delete(s, sel)), null);
            });
            Btn(f, L.T("mail.window.claim"), sel != null && sel.Claimable, lay.Claim, () =>
            {
                if (sel != null && sel.Claimable) MailAct(Hud.Mail.Claim(s, sel));
            });
            Btn(f, L.T("mail.window.claim_all"), true, lay.ClaimAll, () => MailAct(Hud.Mail.ClaimAll(s)));
            if (sel != null) MailContentView(f, hints, s, sel);
        }

        /// <summary>Chữ, dấu bên phải của dòng dời theo bề rộng dòng (sqdf.a15: neo ở rộng − 8, tiêu đề rộng − 118). Tab Thư đã gửi
        /// (<see cref="MailSendWindow"/>) dùng chung.</summary>
        internal static Rect Grow(Rect r, float dx, bool widen = false) => widen ? new Rect(r.x, r.y, r.width + dx, r.height) : new Rect(r.x + dx, r.y, r.width, r.height);

        static Image MailRow(RectTransform list, MailState.Mail m, float x, float y)
        {
            float g = HudMailSpec.Layout.Now.RowGrow;
            Image row = Card(list, m.Title, m.Read ? HudCommonSpec.RowCardDim : HudCommonSpec.RowCard, x, y, MailRowSpec.W + g, MailRowSpec.H);
            UiKit.Img(row.transform, "Icon", m.Read ? MailRowSpec.IconOpen : MailRowSpec.IconClosed, MailRowSpec.Icon);
            if (!m.Read) UiKit.Img(row.transform, "Dot", HudClusterSpec.BadgeDot, MailRowSpec.DotRect);
            UiKit.Txt(row.transform, "Title", m.Title, TextStyle.Heading(MailRowSpec.TitleSize, m.Read ? UiColor.Of(Palette.Gray) : Ink, TextAnchor.MiddleLeft), Grow(MailRowSpec.Title, g, true));
            UiKit.Txt(row.transform, "From", m.Sender, TextStyle.Body(MailRowSpec.SmallSize, m.Read ? UiColor.Of(Palette.Gray) : Ink, TextAnchor.MiddleLeft), MailRowSpec.From);
            UiKit.Txt(row.transform, "Time", m.Time, TextStyle.Body(MailRowSpec.SmallSize, UiColor.Of(Palette.Gray), TextAnchor.MiddleRight),
                (m.Claimed ? MailRowSpec.TimeClaimedX : MailRowSpec.TimeX) + g, MailRowSpec.TimeY, MailRowSpec.TimeW, MailRowSpec.TimeH);
            if (m.Claimed)
            {
                Image stamp = UiKit.Img(row.transform, "Claimed", MailRowSpec.Stamp, Grow(MailRowSpec.StampRect, g));
                stamp.rectTransform.localEulerAngles = new Vector3(0, 0, MailRowSpec.StampAngle);
            }
            else if (m.Gift) UiKit.Txt(row.transform, "Gift", L.T("mail.window.gift"), TextStyle.Body(MailRowSpec.SmallSize, UiColor.Of(Palette.Gdx.Orange), TextAnchor.MiddleRight),
                Grow(MailRowSpec.Gift, g));
            return row;
        }

        internal static List<(float x, float tint)> GiftCells(int count, bool claimed)
        {
            var cells = new List<(float x, float tint)>();
            for (int i = 0; i < count; i++) cells.Add((MailContentSpec.GiftX + MailContentSpec.GiftStep * i, claimed ? MailContentSpec.ClaimedTint : 1f));
            return cells;
        }

        static RectTransform GiftRow(RectTransform detail, int count)
        {
            float w = HudMailSpec.Layout.Now.Detail.width, h = MailContentSpec.GiftSize;
            RectTransform view = UiKit.Node(detail, "Gifts", 0, MailContentSpec.GiftY, w, h);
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

        /// <summary>Ô nội dung bên phải: tiêu đề, người gửi, nội dung, quà. Online: chưa có MailContent thì "Đang tải nội dung…".</summary>
        void MailContentView(RectTransform f, DetailHints hints, HudState s, MailState.Mail m)
        {
            s.Mail.Extras.TryGetValue(m, out MailState.MailExtra extra);
            Detail(f, hints, m.Title, L.F("mail.window.from", ("sender", m.Sender), ("time", m.Time)), extra != null ? extra.Body : MailMarketText.Loading, extra?.Items,
                m.Claimed, extra != null);
        }

        /// <summary>Phần cố định của ô chi tiết bên phải, dựng trước khi chọn thư: chữ "chọn thư", vạch chia, chữ "không có quà".</summary>
        internal readonly struct DetailHints
        {
            public readonly Text Pick, NoItem;
            public readonly Image Line;

            public DetailHints(Text pick, Image line, Text noItem)
            {
                Pick = pick;
                Line = line;
                NoItem = noItem;
            }
        }

        /// <summary>Dựng <see cref="DetailHints"/> trong khung <paramref name="f"/> (thư nhận, cả thư đã gửi của <see cref="MailSendWindow"/>).</summary>
        internal static DetailHints Hints(RectTransform f)
        {
            HudMailSpec.Layout lay = HudMailSpec.Layout.Now;
            Text pick = UiKit.Txt(f, "Pick", L.T("mail.window.pick"), TextStyle.Body(HudMailSpec.HintSize, Ink, TextAnchor.MiddleCenter), lay.Pick);
            Image line = UiKit.Image("Line", f, UiColor.Of(HudColorSpec.MailDivider));
            line.raycastTarget = false;
            UiKit.Put(line.rectTransform, lay.Line);
            Text noItem = UiKit.Txt(f, "NoItem", L.T("mail.window.no_item"), TextStyle.Body(HudMailSpec.HintSize, Ink, TextAnchor.MiddleCenter), lay.NoItem);
            return new DetailHints(pick, line, noItem);
        }

        /// <summary>Ô chi tiết bên phải (thư nhận, cả thư đã gửi của <see cref="MailSendWindow"/>).</summary>
        public void Detail(RectTransform f, DetailHints hints, string title, string from, string body, List<ItemStack> items, bool claimed, bool loaded)
        {
            float cg = HudMailSpec.Layout.Now.ContentGrow;
            RectTransform detail = UiKit.Node(f, "MailDetail", HudMailSpec.Layout.Now.Detail);
            hints.Pick.gameObject.SetActive(false);
            UiKit.Txt(detail, "Title", title, TextStyle.Heading(MailContentSpec.TitleSize, Ink, TextAnchor.MiddleLeft), Grow(MailContentSpec.Title, cg, true));
            UiKit.Txt(detail, "From", from, TextStyle.Body(MailContentSpec.TextSize, SqbGray, TextAnchor.MiddleLeft), Grow(MailContentSpec.From, cg, true));
            UiKit.Txt(detail, "Body", body ?? "", TextStyle.Body(MailContentSpec.TextSize, TextInk, TextAnchor.UpperLeft).Wrapped(), Grow(MailContentSpec.Body, cg, true));
            hints.Line.color = SqbPale;
            bool hasItems = items != null && items.Count > 0;
            hints.NoItem.gameObject.SetActive(loaded && !hasItems);
            if (hasItems)
            {
                List<(float x, float tint)> cells = GiftCells(items.Count, claimed);
                RectTransform row = GiftRow(detail, cells.Count);
                const float size = MailContentSpec.GiftSize;
                for (int i = 0; i < cells.Count; i++)
                {
                    ItemStack it = items[i];
                    RectTransform gift = UiKit.Node(row, "Gift " + i, cells[i].x, 0, size, size);
                    EmptySlot(gift, "Slot", 0, 0, size);
                    ItemSlot(gift, "Item", it, 0, 0, size, () => Host.ItemInfo(it, -1, -1));
                    if (cells[i].tint < 1) Tint(gift, cells[i].tint);
                }
            }
            if (claimed && hasItems)
                UiKit.Txt(detail, "Claimed", L.T("mail.window.claimed"), TextStyle.Body(MailContentSpec.TextSize, SqbGray, TextAnchor.MiddleRight), Grow(MailContentSpec.Claimed, cg, true));
        }
    }
}
