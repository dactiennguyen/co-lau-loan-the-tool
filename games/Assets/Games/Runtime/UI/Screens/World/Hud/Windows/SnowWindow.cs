using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Snow;
using Games.Core.Social;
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
    /// Cửa sổ Sự kiện Noel (docs/app/hud-windows.md#sự-kiện-noel): thẻ Chế tạo (hộp quà, Hoa Tuyết), Quà mốc (mỗi loại hộp một bảng mốc
    /// sử dụng, chọn bằng hàng nút tên hộp), Người Tuyết (đắp
    /// Khối Tuyết), Xếp hạng (số khối đã đắp, chạm dòng xem thông tin người đó). Mọi tên, số, công thức, quà lấy từ SnowInfo, số món từ túi.
    /// Thiếu nguyên liệu hay tiền vẫn gửi: server báo thiếu gì.
    /// </summary>
    sealed class SnowWindow : HudWindowBase
    {
        public const string Name = "Snow";

        public SnowWindow(HudWindows host) : base(host) { }

        static readonly SnowTab[] TabOrder = { SnowTab.Craft, SnowTab.Boxes, SnowTab.Build, SnowTab.Ranking };

        readonly HudQuantityBox _quantity = new HudQuantityBox();
        SnowTab _tab = SnowTab.Craft;

        /// <summary>Hộp của bảng mốc đang xem ở thẻ Quà mốc; không còn bảng đó thì lấy bảng đầu.</summary>
        uint _boxTable;
        object _shown;
        bool _stale;

        HudState S => Hud.State;
        SnowInfo Info => S.Snow;

        public void Open(SnowTab tab)
        {
            if (Info.State == SnowState.Off) return;
            // Mỗi lần mở thẻ Xếp hạng thì hỏi lại; bảng cũ (nếu có) hiện trong lúc chờ.
            if (tab == SnowTab.Ranking && (_tab != tab || Current != Name)) Hud.SnowHandler?.AskRanking();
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
            else if (_tab == SnowTab.Boxes) Boxes(f, lay.Body);
            else if (_tab == SnowTab.Ranking) Ranking(f, lay.Body);
            else Build(f, lay);
        }

        static string TabName(SnowTab tab) => L.T(tab switch
        {
            SnowTab.Craft => "snow.tab.craft",
            SnowTab.Boxes => "snow.tab.boxes",
            SnowTab.Ranking => "snow.tab.ranking",
            _ => "snow.tab.build",
        });

        bool Ready(SnowTab tab) => tab switch
        {
            SnowTab.Boxes => SnowBoard.Ready(Info.BoxTables),
            SnowTab.Build => SnowBoard.Ready(Info.BuildRows),
            SnowTab.Craft => FreeReady,
            _ => false,
        };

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
            SnowLimit? limit = SnowBoard.Limit(S.SnowLimits, r.ItemId);
            int can = SnowBoard.Craftable(r, S.Carried, S.Purse, limit);
            Cell(card, "Box", new LuckyCard(r.ItemId, r.Name, 1, true), false, Spec.Recipe.Pad, Spec.Recipe.Pad, Spec.Recipe.Icon);
            float textW = w - Spec.Recipe.TextX - Spec.Recipe.ButtonW - 2 * Spec.Recipe.Pad;
            UiKit.Txt(card, "Name", r.Name, TextStyle.Heading(Spec.TitleSize, Ink, TextAnchor.MiddleLeft), Spec.Recipe.TextX, Spec.Recipe.NameY, textW, Spec.Recipe.NameH);
            UiKit.Txt(card, "Craftable", L.F("snow.text.craftable", ("n", can)), TextStyle.Heading(Spec.TextSize, can > 0 ? OwnedInk : Muted, TextAnchor.MiddleLeft),
                Spec.Recipe.TextX, Spec.Recipe.CraftableY, textW, Spec.Recipe.LineH);
            UiKit.Txt(card, "Fee", r.Fee > 0 ? L.F("snow.text.fee", ("price", Dots(Long(r.Fee))), ("currency", Currency(r.Currency))) : L.T("snow.text.no_fee"),
                TextStyle.Heading(Spec.TextSize, r.Fee == 0 || S.Purse(r.Currency) >= Long(r.Fee) ? Muted : GdxRed, TextAnchor.MiddleLeft), Spec.Recipe.TextX, Spec.Recipe.FeeY,
                textW, Spec.Recipe.LineH);
            if (limit is SnowLimit l)
                UiKit.Txt(card, "Limit", L.F("snow.text.crafted", ("n", Dots(l.Crafted)), ("max", Dots(l.Max))),
                    TextStyle.Heading(Spec.TextSize, l.Left > 0 ? Muted : GdxRed, TextAnchor.MiddleRight), w - Spec.Recipe.Pad - Spec.Recipe.LimitW, Spec.Recipe.FeeY,
                    Spec.Recipe.LimitW, Spec.Recipe.LineH);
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
            Track(f, SnowTrack.Build, Info.BuildRows, Info.Built, L.F("snow.text.built", ("n", Dots(Info.Built))), lay.BuildList);
        }

        // ---- Thẻ Quà mốc: mỗi loại hộp một bảng ----

        void Boxes(RectTransform f, Rect r)
        {
            IReadOnlyList<SnowBoxTable> tables = Info.BoxTables;
            if (tables.Count == 0) return;
            SnowBoxTable shown = tables[0];
            foreach (SnowBoxTable t in tables)
                if (t.ItemId == _boxTable) shown = t;
            _boxTable = shown.ItemId;
            if (tables.Count > 1)
            {
                float w = Mathf.Min(Spec.BoxTabs.MaxW, (r.width - Spec.BoxTabs.Gap * (tables.Count - 1)) / tables.Count);
                for (int i = 0; i < tables.Count; i++)
                {
                    SnowBoxTable t = tables[i];
                    Image bg = Tab(f, SnowBoard.BoxName(Info, t.ItemId), t == shown, r.x + (w + Spec.BoxTabs.Gap) * i, r.y, w, Spec.BoxTabs.H, () =>
                    {
                        _boxTable = t.ItemId;
                        Draw();
                    });
                    bg.name = "Box " + t.ItemId;
                    if (SnowBoard.Ready(t.Rows)) UiKit.Img(bg.transform, "Dot", HudClusterSpec.BadgeDot, w - Spec.Tabs.DotSize - Spec.Tabs.DotInset, Spec.Tabs.DotInset,
                        Spec.Tabs.DotSize, Spec.Tabs.DotSize);
                }
                float down = Spec.BoxTabs.H + Spec.BoxTabs.Below;
                r = new Rect(r.x, r.y + down, r.width, r.height - down);
            }
            Track(f, SnowTrack.Boxes, shown.Rows, shown.Opened, L.F("snow.text.box_head", ("name", SnowBoard.BoxName(Info, shown.ItemId))), r);
        }

        // ---- Bảng mốc (Quà mốc, Người Tuyết) ----

        /// <param name="total">số đã làm mà các mốc này đếm.</param>
        /// <param name="head">dòng đầu bảng.</param>
        void Track(RectTransform f, SnowTrack track, IReadOnlyList<SpendMilestone> rows, uint total, string head, Rect r)
        {
            bool ready = SnowBoard.Ready(rows);
            UiKit.Txt(f, "Total", head, TextStyle.Heading(Spec.TitleSize, Ink, TextAnchor.MiddleLeft), r.x, r.y,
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

        // ---- Thẻ Xếp hạng ----

        void Ranking(RectTransform f, Rect b)
        {
            SnowRanking board = S.SnowRanking;
            float x0 = Spec.Board.Pad, nameW = b.width - 2 * Spec.Board.Pad - Spec.Board.RankW - Spec.Board.ValueW;
            TextStyle head = TextStyle.Heading(Spec.Board.HeadSize, Muted, TextAnchor.MiddleCenter);
            UiKit.Txt(f, "HeadRank", L.T("ranking.head.rank"), head, b.x + x0, b.y, Spec.Board.RankW, Spec.Board.HeadH);
            UiKit.Txt(f, "HeadName", L.T("ranking.head.name"), head, b.x + x0 + Spec.Board.RankW, b.y, nameW, Spec.Board.HeadH);
            UiKit.Txt(f, "HeadValue", L.T("snow.ranking.column"), head, b.xMax - x0 - Spec.Board.ValueW, b.y, Spec.Board.ValueW, Spec.Board.HeadH);

            float listY = b.y + Spec.Board.HeadH, listH = b.height - Spec.Board.HeadH - Spec.Board.MineH - Spec.Board.MineGap;
            RectTransform list = Scroll(f, "Rows", b.x, listY, b.width, listH, out _);
            int n = board != null ? board.Rows.Count : 0;
            string me = Hud.Character != null ? Hud.Character.name : null;
            for (int i = 0; i < n; i++)
            {
                SnowRankRow r = board.Rows[i];
                Rect at = new Rect(0, (Spec.Board.RowH + Spec.Board.RowGap) * i, b.width, Spec.Board.RowH);
                Image row = GiftFrame(list, "Row " + i, r.Name == me ? WelfareSpec.Frames.CodeRowUsed : WelfareSpec.Frames.CodeRow, at);
                RankCells(row.transform, r.Rank, r.Name, r.Blocks, b.width);
                if (r.Name != me) UiKit.Click(row, () => Host.PlayerInfo((long)r.Id, r.Name, InfoFrom.Ranking, () => Open(SnowTab.Ranking))).transition = Selectable.Transition.None;
            }
            ContentHeight(list, Mathf.Max(listH, (Spec.Board.RowH + Spec.Board.RowGap) * n - Spec.Board.RowGap));
            if (n == 0)
                UiKit.Txt(f, "Empty", L.T(board == null ? "common.text.loading" : "snow.ranking.empty"), TextStyle.Heading(Spec.TextSize, Muted, TextAnchor.MiddleCenter),
                    b.x, listY, b.width, listH);

            Rect mine = new Rect(b.x, b.yMax - Spec.Board.MineH, b.width, Spec.Board.MineH);
            Image mineRow = Card(f, "Mine", HudCommonSpec.RowCardSelected, mine);
            if (board == null) return;
            if (board.MyRank == 0)
                UiKit.Txt(mineRow.transform, "None", L.T("snow.ranking.not_ranked"), TextStyle.Heading(Spec.TextSize, Ink, TextAnchor.MiddleCenter), 0, 0, mine.width, mine.height);
            else RankCells(mineRow.transform, board.MyRank, me ?? "", board.MyBlocks, mine.width, mine.height);
        }

        /// <summary>Hạng (1–3 có huy chương), tên, số khối trong một dòng rộng <paramref name="w"/>.</summary>
        static void RankCells(Transform row, uint rank, string name, uint blocks, float w, float h = Spec.Board.RowH)
        {
            float x0 = Spec.Board.Pad, nameW = w - 2 * Spec.Board.Pad - Spec.Board.RankW - Spec.Board.ValueW;
            if (rank >= 1 && rank <= HudRankingSpec.Row.MedalCount)
            {
                UiKit.Img(row, "Medal", HudRankingSpec.Row.MedalPrefix + rank, x0 + (Spec.Board.RankW - Spec.Board.MedalW) / 2, (h - Spec.Board.MedalH) / 2,
                    Spec.Board.MedalW, Spec.Board.MedalH);
                UiKit.Txt(row, "Rank", rank.ToString(), TextStyle.Heading(Spec.Board.RankSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                    x0, 0, Spec.Board.RankW, h);
            }
            else UiKit.Txt(row, "Rank", rank.ToString(), TextStyle.Heading(Spec.Board.RankSize, Ink, TextAnchor.MiddleCenter), x0, 0, Spec.Board.RankW, h);
            UiKit.Txt(row, "Name", NoTags(name), TextStyle.Heading(Spec.Board.NameSize, Ink, TextAnchor.MiddleCenter), x0 + Spec.Board.RankW, 0, nameW, h);
            UiKit.Txt(row, "Value", L.F("snow.ranking.blocks", ("n", Dots(blocks))), TextStyle.Heading(Spec.Board.ValueSize, OwnedInk, TextAnchor.MiddleCenter),
                w - x0 - Spec.Board.ValueW, 0, Spec.Board.ValueW, h);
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

        /// <summary>Mọi thứ cửa sổ vẽ: gói SnowInfo, giới hạn chế, số món liên quan trong túi, tiền.</summary>
        object Key()
        {
            var counts = new System.Text.StringBuilder();
            foreach (SnowRecipe r in Info.Recipes)
                foreach (LuckyCard m in r.Materials) counts.Append(S.Carried(m.ItemId)).Append(' ');
            return (Info, counts.ToString(), S.Carried(Info.Token.ItemId), S.Carried(Info.SnowItem), S.Money.Xu, S.Money.XuLock, S.Money.Luong, S.SnowRanking, S.SnowLimits);
        }

        static string Currency(int currency) =>
            L.T(currency == 2 ? "common.currency.ken" : currency == 1 ? "common.currency.xu_locked" : "common.currency.xu");

        static long Long(ulong v) => (long)Math.Min(v, long.MaxValue);
    }
}
