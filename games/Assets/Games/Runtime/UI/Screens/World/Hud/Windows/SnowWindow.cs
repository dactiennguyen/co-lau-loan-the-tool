using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Snow;
using Games.Core.Spend;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using PageC = Games.UI.Specs.HudWelfarePageSpec.Common;
using Spec = Games.UI.Specs.HudSnowSpec;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel): thẻ Chế tạo (hộp quà, Hoa Tuyết), Quà mốc (số hộp đã mở), Người Tuyết (đắp
    /// Khối Tuyết). Mọi tên, số, công thức, quà lấy từ SnowInfo, số món từ túi. Thiếu nguyên liệu hay tiền vẫn gửi: server báo thiếu gì.
    /// </summary>
    sealed class SnowWindow : HudWindowBase
    {
        public const string Name = "Snow";

        public SnowWindow(HudWindows host) : base(host) { }

        static readonly SnowTab[] TabOrder = { SnowTab.Craft, SnowTab.Boxes, SnowTab.Build };

        readonly HudQuantityBox _quantity = new HudQuantityBox();
        SnowTab _tab = SnowTab.Craft;
        object _shown;
        bool _stale;

        HudState S => Hud.State;
        SnowInfo Info => S.Snow;

        public void Open(SnowTab tab)
        {
            if (Info.State == SnowState.Off) return;
            _tab = tab;
            Draw();
        }

        void Draw()
        {
            Spec.Layout lay = Spec.Layout.Now;
            (int sw, int sh) = StageMode.Portrait ? StageSize.Current() : ((int)HudStageSpec.Width, (int)HudStageSpec.Height);
            Rect box = HudPortraitDialogSpec.Box(lay.W, lay.H, sw, sh);
            RectTransform f = Dialog(Name, Info.Name, StageMode.Portrait ? FromStage(box) : box);
            _shown = Key();
            _stale = false;
            for (int i = 0; i < TabOrder.Length; i++)
            {
                SnowTab tab = TabOrder[i];
                Image bg = Tab(f, TabName(tab), tab == _tab, lay.Body.x + (lay.TabW + Spec.Tabs.Gap) * i, Spec.Tabs.Y, lay.TabW, Spec.Tabs.H, () => Open(tab));
                if (Ready(tab)) UiKit.Img(bg.transform, "Dot", HudClusterSpec.BadgeDot, lay.TabW - Spec.Tabs.DotSize - Spec.Tabs.DotInset, Spec.Tabs.DotInset,
                    Spec.Tabs.DotSize, Spec.Tabs.DotSize);
            }
            UiKit.Txt(f, "Time", SnowBoard.TimeLine(Info, DateTimeOffset.UtcNow),
                TextStyle.Heading(Spec.TextSize, GroupInk, StageMode.Portrait ? TextAnchor.MiddleCenter : TextAnchor.MiddleRight).Wrapped(), lay.Time);
            if (_tab == SnowTab.Craft) Craft(f, lay);
            else if (_tab == SnowTab.Boxes) Track(f, SnowTrack.Boxes, lay.Body);
            else Build(f, lay);
        }

        static string TabName(SnowTab tab) =>
            L.T(tab == SnowTab.Craft ? "snow.tab.craft" : tab == SnowTab.Boxes ? "snow.tab.boxes" : "snow.tab.build");

        bool Ready(SnowTab tab) => tab == SnowTab.Boxes ? SnowBoard.Ready(Info.BoxRows) : tab == SnowTab.Build ? SnowBoard.Ready(Info.BuildRows) : FreeReady;

        bool FreeReady => Info.Running && Info.Token.ItemId != 0 && Info.Token.Free > 0 && !Info.Token.FreeTaken;

        // ---- Thẻ Chế tạo ----

        void Craft(RectTransform f, Spec.Layout lay)
        {
            Rect b = lay.Body;
            bool token = Info.Token.ItemId != 0;
            float listH = token ? b.height - lay.TokenH - Spec.Recipe.Gap : b.height, cardW = (b.width - Spec.Recipe.Gap * (lay.RecipeCols - 1)) / lay.RecipeCols;
            RectTransform list = Scroll(f, "Recipes", b.x, b.y, b.width, listH, out _);
            int rows = (Info.Recipes.Count + lay.RecipeCols - 1) / lay.RecipeCols;
            ContentHeight(list, Mathf.Max(listH, rows * (Spec.Recipe.H + Spec.Recipe.Gap) - Spec.Recipe.Gap));
            for (int i = 0; i < Info.Recipes.Count; i++)
                RecipeCard(list, i, Info.Recipes[i], (cardW + Spec.Recipe.Gap) * (i % lay.RecipeCols), (Spec.Recipe.H + Spec.Recipe.Gap) * (i / lay.RecipeCols), cardW);
            if (token) TokenPanel(f, lay, new Rect(b.x, b.yMax - lay.TokenH, b.width, lay.TokenH));
        }

        void RecipeCard(RectTransform list, int index, SnowRecipe r, float x, float y, float w)
        {
            RectTransform card = Panel(list, "Recipe " + index, x, y, w, Spec.Recipe.H).rectTransform;
            int can = SnowBoard.Craftable(r, S.Carried, S.Purse);
            Cell(card, "Box", new LuckyCard(r.ItemId, r.Name, 1, true), false, Spec.Recipe.Pad, Spec.Recipe.Pad, Spec.Recipe.Icon);
            float textW = w - Spec.Recipe.TextX - Spec.Recipe.ButtonW - 2 * Spec.Recipe.Pad;
            UiKit.Txt(card, "Name", r.Name, TextStyle.Heading(Spec.TitleSize, Ink, TextAnchor.MiddleLeft), Spec.Recipe.TextX, Spec.Recipe.NameY, textW, Spec.Recipe.NameH);
            UiKit.Txt(card, "Craftable", L.F("snow.text.craftable", ("n", can)), TextStyle.Heading(Spec.TextSize, can > 0 ? OwnedInk : Muted, TextAnchor.MiddleLeft),
                Spec.Recipe.TextX, Spec.Recipe.CraftableY, textW, Spec.Recipe.LineH);
            UiKit.Txt(card, "Fee", r.Fee > 0 ? L.F("snow.text.fee", ("price", Dots(Long(r.Fee))), ("currency", Currency(r.Currency))) : L.T("snow.text.no_fee"),
                TextStyle.Heading(Spec.TextSize, r.Fee == 0 || S.Purse(r.Currency) >= Long(r.Fee) ? Muted : GdxRed, TextAnchor.MiddleLeft), Spec.Recipe.TextX, Spec.Recipe.FeeY,
                textW, Spec.Recipe.LineH);
            Btn(card, L.T("snow.button.craft"), can > 0, w - Spec.Recipe.Pad - Spec.Recipe.ButtonW, Spec.Recipe.ButtonY, Spec.Recipe.ButtonW, Spec.Recipe.ButtonH,
                () => Ask(r.ItemId, can, L.T("snow.button.craft"), L.T("snow.button.craft"), n => Hud.SnowHandler.Craft(r.ItemId, n)));
            for (int i = 0; i < r.Materials.Count; i++)
            {
                LuckyCard m = r.Materials[i];
                float cx = Spec.Recipe.Pad + Spec.Recipe.Step * i;
                long have = S.Carried(m.ItemId);
                Cell(card, "Material " + i, new LuckyCard(m.ItemId, m.Name, 1, false), false, cx, Spec.Recipe.MaterialY, Spec.Recipe.Cell);
                UiKit.Txt(card, "Count " + i, L.F("snow.text.have_need", ("have", ShortQty((int)Math.Min(have, int.MaxValue))), ("need", m.Quantity)),
                    TextStyle.Heading(Spec.CountSize, have >= m.Quantity ? OwnedInk : GdxRed, TextAnchor.MiddleCenter), cx - (Spec.Recipe.Step - Spec.Recipe.Cell) / 2,
                    Spec.Recipe.CountY, Spec.Recipe.Step, Spec.Recipe.CountH);
            }
        }

        void TokenPanel(RectTransform f, Spec.Layout lay, Rect r)
        {
            SnowToken t = Info.Token;
            RectTransform p = Panel(f, "Token", r).rectTransform;
            Cell(p, "TokenItem", new LuckyCard(t.ItemId, t.Name, 1, false), false, Spec.Token.Pad, Spec.Token.Pad, Spec.Token.Icon);
            float buttons = 2 * Spec.Token.ButtonW + Spec.Token.ButtonGap;
            float textW = r.width - Spec.Token.TextX - Spec.Token.Pad - (lay.TokenButtonsBelow ? 0 : buttons + Spec.Token.ButtonRight);
            UiKit.Txt(p, "Owned", L.F("snow.text.owned", ("name", t.Name), ("n", Dots(S.Carried(t.ItemId)))), TextStyle.Heading(Spec.TitleSize, Ink, TextAnchor.MiddleLeft),
                Spec.Token.TextX, Spec.Token.OwnedY, textW, Spec.Token.LineH);
            UiKit.Txt(p, "Price", TokenLine(t), TextStyle.Heading(Spec.TextSize, Muted, TextAnchor.MiddleLeft), Spec.Token.TextX, Spec.Token.LineY, textW, Spec.Token.LineH);
            if (!Info.Running) return;
            float by = lay.TokenButtonsBelow ? r.height - Spec.Token.ButtonH - Spec.Token.Pad : (r.height - Spec.Token.ButtonH) / 2;
            float bx = r.width - Spec.Token.ButtonRight - Spec.Token.ButtonW;
            if (t.BuyLeft > 0)
            {
                int max = (int)Math.Min(t.BuyLeft, t.Price > 0 ? Math.Max(1, S.Purse(t.Currency) / Long(t.Price)) : t.BuyLeft);
                Btn(p, L.T("snow.button.buy"), true, bx, by, Spec.Token.ButtonW, Spec.Token.ButtonH,
                    () => Ask(t.ItemId, max, L.F("snow.title.buy", ("name", t.Name)), L.T("snow.button.buy"), n => Hud.SnowHandler.Buy(n), 1));
                bx -= Spec.Token.ButtonW + Spec.Token.ButtonGap;
            }
            if (t.Free == 0) return;
            string label = t.FreeTaken ? L.T("snow.button.free_taken") : L.F("snow.button.free", ("n", t.Free));
            GiftBtn(p, label, !t.FreeTaken, bx, by, Spec.Token.ButtonW, Spec.Token.ButtonH, () => { if (!t.FreeTaken) Send(() => Hud.SnowHandler.Free()); });
        }

        string TokenLine(SnowToken t) =>
            !Info.Running ? L.T("snow.text.buy_over")
            : t.BuyLeft == 0 ? L.T("snow.text.buy_sold_out")
            : L.F("snow.text.buy_left", ("price", Dots(Long(t.Price))), ("currency", Currency(t.Currency)), ("left", t.BuyLeft));

        // ---- Thẻ Người Tuyết ----

        void Build(RectTransform f, Spec.Layout lay)
        {
            RectTransform p = Panel(f, "Snowman", lay.Snowman).rectTransform;
            UiKit.Img(p, "Picture", Spec.StagePrefix + SnowBoard.Stage(Info), lay.Picture);
            long have = S.Carried(Info.SnowItem);
            UiKit.Txt(p, "Owned", L.F("snow.text.owned", ("name", Info.SnowName), ("n", Dots(have))), TextStyle.Heading(Spec.TitleSize, have > 0 ? OwnedInk : Muted, TextAnchor.MiddleCenter),
                lay.Owned);
            int all = (int)Math.Min(Math.Max(1, have), ushort.MaxValue);
            Btn(p, L.T("snow.button.build_one"), have > 0, lay.BuildOne, () => Send(() => Hud.SnowHandler.Build(1)));
            Btn(p, L.T("snow.button.build_all"), have > 0, lay.BuildAll, () => Send(() => Hud.SnowHandler.Build(all)));
            Track(f, SnowTrack.Build, lay.BuildList);
        }

        // ---- Bảng mốc (Quà mốc, Người Tuyết) ----

        void Track(RectTransform f, SnowTrack track, Rect r)
        {
            bool boxes = track == SnowTrack.Boxes;
            IReadOnlyList<SpendMilestone> rows = boxes ? Info.BoxRows : Info.BuildRows;
            uint total = boxes ? Info.Boxes : Info.Built;
            bool ready = SnowBoard.Ready(rows);
            UiKit.Txt(f, "Total", L.F(boxes ? "snow.text.boxes" : "snow.text.built", ("n", Dots(total))), TextStyle.Heading(Spec.TitleSize, Ink, TextAnchor.MiddleLeft), r.x, r.y,
                r.width - Spec.Track.ButtonW - Spec.Row.Gap, Spec.Track.HeadH);
            GiftBtn(f, L.T("snow.button.claim_all"), ready, r.xMax - Spec.Track.ButtonW, r.y, Spec.Track.ButtonW, Spec.Track.HeadH,
                () => { if (ready) Send(() => Hud.SnowHandler.Claim(track, SnowMessages.All)); });
            float barY = r.y + Spec.Track.BarY, fill = (r.width - 2 * PageC.BarInset) * Mathf.Clamp01(SnowBoard.Progress(rows, total));
            GiftFrame(f, "Bar", WelfareSpec.Frames.BarTrack, r.x, barY, r.width, PageC.BarH);
            if (fill > 0) GiftFrame(f, "BarFill", WelfareSpec.Frames.BarFill, r.x + PageC.BarInset, barY + PageC.BarInset, fill, PageC.BarFillH);
            UiKit.Txt(f, "BarText", SnowBoard.BarLine(rows, total), TextStyle.Heading(Spec.TextSize, GiftInk, TextAnchor.MiddleCenter), r.x, barY, r.width, PageC.BarH);

            float listH = r.height - Spec.Track.ListY, y = 0;
            RectTransform list = Scroll(f, "Milestones", r.x, r.y + Spec.Track.ListY, r.width, listH, out _);
            foreach (SpendMilestone m in rows) y += MilestoneRow(list, track, m, y, r.width) + Spec.Row.Gap;
            ContentHeight(list, Mathf.Max(listH, y - Spec.Row.Gap));
        }

        /// <returns>chiều cao của dòng.</returns>
        float MilestoneRow(RectTransform list, SnowTrack track, SpendMilestone m, float y, float w)
        {
            int cols = Spec.Row.Cols(w);
            float h = Spec.Row.H(m.Items.Count, cols);
            GiftCardState state = CardState(m.Status);
            bool claimed = state == GiftCardState.Claimed;
            RectTransform row = GiftFrame(list, "Milestone " + m.Id, claimed ? WelfareSpec.Frames.CodeRowUsed : WelfareSpec.Frames.CodeRow, 0, y, w, h).rectTransform;
            UiKit.Txt(row, "Need", L.F(track == SnowTrack.Boxes ? "snow.text.milestone_boxes" : "snow.text.milestone_build", ("n", Dots(m.Need))),
                TextStyle.Heading(Spec.TitleSize, claimed ? Muted : Ink, TextAnchor.MiddleCenter), 0, 0, Spec.Row.Pad + Spec.Row.LabelW, h);
            for (int i = 0; i < m.Items.Count; i++)
                Cell(row, "Gift " + i, m.Items[i], claimed, Spec.Row.Pad + Spec.Row.LabelW + Spec.Row.Step * (i % cols), Spec.Row.Pad + Spec.Row.Step * (i / cols), Spec.Row.Cell);
            float bx = w - Spec.Row.Pad - Spec.Row.ButtonW, by = (h - Spec.Row.ButtonH) / 2;
            if (state == GiftCardState.Claimable)
                GiftBtn(row, L.T("snow.button.claim"), true, bx, by, Spec.Row.ButtonW, Spec.Row.ButtonH, () => Send(() => Hud.SnowHandler.Claim(track, m.Id)));
            else
                UiKit.Txt(row, "Status", L.T(claimed ? "snow.text.claimed" : "snow.text.not_yet"), TextStyle.Heading(Spec.TextSize, Muted, TextAnchor.MiddleCenter), bx, by,
                    Spec.Row.ButtonW, Spec.Row.ButtonH);
            return h;
        }

        /// <summary>Ô món: chạm thì mở Chi tiết món.</summary>
        void Cell(RectTransform parent, string name, LuckyCard c, bool dim, float x, float y, float size)
        {
            WelfareState.Reward r = SpendState.Reward(c);
            GiftCell(parent, name, r, dim, x, y, size);
            if (c.Quantity <= 1) HideQuantity(parent.Find(name));
            Image tap = UiKit.Image(name + " Hit", parent, new Color(0, 0, 0, 0));
            UiKit.Put(tap.rectTransform, x, y, size, size);
            var shown = new ItemStack { ItemId = r.ItemId, Quantity = r.Quantity, Locked = r.Locked };
            UiKit.Click(tap, () => Host.ItemInfo(shown, -1, -1)).transition = Selectable.Transition.None;
        }

        static void HideQuantity(Transform cell)
        {
            Transform qty = cell != null ? cell.Find("Qty") : null;
            if (qty != null) qty.gameObject.SetActive(false);
        }

        // ---- Gửi lệnh ----

        /// <summary>Làm được trên 1 thì hỏi số lượng; không làm được vẫn gửi 1 để server báo thiếu gì.</summary>
        void Ask(uint item, int max, string title, string ok, Func<int, string> send, int start = 0)
        {
            void Go(int n) => Send(() => send(n));
            if (max > 1) _quantity.Open(CurrentRoot, new ItemStack { ItemId = ServerItemIds.ClientItemId(item), Quantity = max }, title, ok, Go, start);
            else Go(1);
        }

        void Send(Func<string> send)
        {
            if (Hud.SnowHandler == null)
            {
                HudToast(Offline);
                return;
            }
            string error = send();
            if (!string.IsNullOrEmpty(error)) HudToast(error);
            else if (Hud.SnowHandler.Waiting)
                UiTimedWait.Show(Host.HudRoot, () => Hud.SnowHandler == null || !Hud.SnowHandler.Waiting, () => HudToast(TimedWaitSpec.TimeoutText));
        }

        // ---- Cập nhật ----

        /// <summary>SnowInfo, túi hay tiền vừa đổi: vẽ lại, giữ thẻ và chỗ cuộn. Sự kiện đóng hẳn thì đóng cửa sổ.</summary>
        public void ServerUpdated()
        {
            if (Current != Name) return;
            if (Info.State == SnowState.Off)
            {
                Close();
                return;
            }
            _stale = !Equals(_shown, Key());
            Retry();
        }

        /// <summary>Vẽ lại khi có dữ liệu mới và không còn hộp số lượng hay Chi tiết món đang mở trên cửa sổ.</summary>
        public void Retry()
        {
            if (!_stale || Current != Name || _quantity.OpenIn(CurrentRoot) || Host.PopupOpen(ItemInfoWindow.PopupName)) return;
            Host.KeepScroll(Draw);
        }

        /// <summary>Mọi thứ cửa sổ vẽ: gói SnowInfo, số món liên quan trong túi, tiền.</summary>
        object Key()
        {
            var counts = new System.Text.StringBuilder();
            foreach (SnowRecipe r in Info.Recipes)
                foreach (LuckyCard m in r.Materials) counts.Append(S.Carried(m.ItemId)).Append(' ');
            return (Info, counts.ToString(), S.Carried(Info.Token.ItemId), S.Carried(Info.SnowItem), S.Money.Xu, S.Money.XuLock, S.Money.Luong);
        }

        static string Currency(int currency) =>
            L.T(currency == 2 ? "common.currency.ken" : currency == 1 ? "common.currency.xu_locked" : "common.currency.xu");

        static long Long(ulong v) => (long)Math.Min(v, long.MaxValue);
    }
}
