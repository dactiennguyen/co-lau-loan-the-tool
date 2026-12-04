using System;
using Games.Core.Items;
using Games.Core.Lucky;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudEventsSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class EventsWindow : HudWindowBase
    {
        public EventsWindow(HudWindows host) : base(host) { }

        /// <summary>Nút Sự kiện: cửa sổ "Lật hình may mắn" (<c>com.g.e.sqcp</c>). Mở cửa sổ thì đặt lại như <c>sqcp.show</c> → <c>d()</c>.</summary>
        public void Open()
        {
            LuckyBoard board = Hud.State.Lucky;
            if (!board.Waiting) board.Reset();
            Build();
        }

        /// <summary>Vẽ lại cửa sổ Sự kiện đang mở theo <see cref="HudState.Lucky"/> (không đặt lại).</summary>
        public void Refresh()
        {
            if (Current == "Events") Build();
        }

        /// <summary>Số lượt còn lại: Online là số Vé may mắn trong túi (<c>sqin.a(39)</c>), Offline là số của nguồn giả.</summary>
        int LuckyTickets() => Hud.LuckyHandler != null ? LuckyBoard.Tickets(Hud.State.Items.Bag) : Hud.State.Welfare.LuckyFlips;

        void Build()
        {
            HudState s = Hud.State;
            LuckyBoard board = s.Lucky;
            RectTransform f = Dialog("Events", L.T("events.lucky.title"), Spec.Box, Spec.Grow);
            Panel(f, "Cards", Spec.Cards);
            Panel(f, "Info", Spec.Info);
            LuckyInfo(f, board);
            for (int r = 0; r < Spec.Rows; r++)
                for (int c = 0; c < Spec.Columns; c++)
                {
                    int cell = r * Spec.Columns + c;
                    float x = Spec.CardX + Spec.CardStepX * c, y = Spec.CardY + Spec.CardStepY * r;
                    Graphic hit = LuckyCell(f, $"Card {r}{c}", board.Cards[cell], x, y);
                    UiKit.Click(hit, () =>
                    {
                        board.Select(cell);
                        Refresh();
                    });
                }
            if (board.Selected >= 0)
            {
                int sr = board.Selected / Spec.Columns, sc = board.Selected % Spec.Columns;
                LuckyFocus.Make(f).At(new Rect(Spec.CardX + Spec.CardStepX * sc, Spec.CardY + Spec.CardStepY * sr, Spec.CardSize, Spec.CardSize));
            }

            // Phần dưới hàng trên theo thứ tự của sqcp.b(): hai hàng quà, chữ kết quả, số lượt, hàng nút; cửa sổ lớn thêm ở giữa màn.
            float y0 = Spec.BodyBottom, extra = 0;
            int rows = Math.Min(Spec.RewardRows, (board.Rewards.Count + Spec.RewardPerRow - 1) / Spec.RewardPerRow);
            if (rows > 0)
            {
                extra += Spec.RewardPad;
                for (int row = 0; row < rows; row++)
                {
                    extra += Spec.RewardRowPad;
                    int from = row * Spec.RewardPerRow, n = Math.Min(Spec.RewardPerRow, board.Rewards.Count - from);
                    float x0 = (Spec.Box.width - (n * Spec.RewardStep - (Spec.RewardStep - Spec.RewardCell))) / 2;
                    for (int i = 0; i < n; i++)
                    {
                        LuckyBoard.Card it = board.Rewards[from + i];
                        ItemDef d = Items.Get(it.ItemId);
                        ItemCell(f, $"Reward {from + i}", d?.icon ?? -1, it.Name, it.Quantity, d?.Stackable ?? true, it.Locked,
                            x0 + Spec.RewardStep * i, y0 + extra, Spec.RewardCell);
                    }
                    extra += Spec.RewardRowH;
                }
            }
            if (board.Text.Length > 0)
            {
                extra += Spec.ResultPad;
                float rx = (Spec.Box.width - Spec.ResultW) / 2;
                Text result = UiKit.Txt(f, "Result", board.Text, TextStyle.Body(Spec.ResultSize, UiColor.Of(Spec.ResultInk), TextAnchor.UpperCenter).Wrapped(),
                    rx, y0 + extra, Spec.ResultW, Spec.Flips.height);
                float h = Math.Max(Spec.Flips.height, result.preferredHeight / HudStageSpec.Scale);
                UiKit.Put(result.rectTransform, rx, y0 + extra, Spec.ResultW, h);
                extra += h;
            }
            Rect flips = Spec.Flips, choose = Spec.Choose, flip10 = Spec.Flip10;
            flips.y += extra;
            choose.y += extra;
            flip10.y += extra;
            UiKit.Txt(f, "Flips", LuckyBoard.FlipsLabel + LuckyTickets(), TextStyle.Body(Spec.TextSize, Color.black, TextAnchor.MiddleCenter), flips);
            Btn(f, board.ChooseLabel, true, choose, () => LuckyPress(LuckyMessages.Single));
            Btn(f, LuckyBoard.Flip10, true, flip10, () => LuckyPress(LuckyMessages.Batch));
            GrowDialog(f, Host.DialogCorners, extra);

            LuckyView view = f.gameObject.AddComponent<LuckyView>();
            (view.board, view.tickets, view.rebuild) = (board, LuckyTickets, Refresh);
            view.Sync();
        }

        /// <summary>Ô của lưới: chưa lật là thẻ úp (ảnh đo trên máy), có món là <c>slot_empty</c> 48 rồi icon (<c>sqfs</c>). Trả
        /// vùng chạm.</summary>
        Graphic LuckyCell(RectTransform f, string name, LuckyBoard.Card card, float x, float y)
        {
            if (card.Empty)
            {
                Image back = Card(f, name, HudCommonSpec.RowCard, x, y, Spec.CardSize, Spec.CardSize);
                back.color = UiColor.Of(HudColorSpec.LuckyCard);
                UiKit.Img(back.transform, "Mark", Spec.Mark, Spec.MarkRect);
                return back;
            }
            RectTransform node = UiKit.Node(f, name, x, y, Spec.CardSize, Spec.CardSize);
            ItemDef d = Items.Get(card.ItemId);
            ItemCell(node, "Item", d?.icon ?? -1, card.Name, card.Quantity, d?.Stackable ?? true, card.Locked, 0, 0, Spec.CardSize);
            Image hit = UiKit.Image("Hit", node, new Color(0, 0, 0, 0));
            UiKit.Stretch(hit.rectTransform);
            return hit;
        }

        /// <summary>Khung chi tiết (<c>sqcn</c>): ô đang chọn có món thì tên và mô tả, không thì lời nhắc.</summary>
        void LuckyInfo(RectTransform f, LuckyBoard board)
        {
            LuckyBoard.Card card = board.Selected >= 0 ? board.Cards[board.Selected] : LuckyBoard.Card.None;
            if (card.Empty)
            {
                UiKit.Txt(f, "Text", L.T("shop.window.placeholder"), TextStyle.Body(Spec.TextSize, Color.black, TextAnchor.MiddleCenter).Wrapped(), Spec.Text);
                return;
            }
            ItemDef d = Items.Get(card.ItemId);
            string name = (d != null && d.name.Length > 0 ? d.name : card.Name) + (card.Quantity > 1 ? " x" + LuckyBoard.Amount(card.Quantity) : "");
            UiKit.Txt(f, "Name", name, TextStyle.Heading(Spec.TextSize, Color.black, TextAnchor.MiddleCenter).Wrapped(), Spec.InfoName);
            UiKit.Txt(f, "Text", d?.description ?? "", TextStyle.Body(Spec.TextSize, Color.black, TextAnchor.UpperCenter).Wrapped(), Spec.InfoDesc);
        }

        /// <summary>Chọn (<c>sqcp.h</c>) / Lật x10 (<c>sqcp.i</c>).</summary>
        void LuckyPress(int mode)
        {
            HudState s = Hud.State;
            LuckyBoard board = s.Lucky;
            LuckyOutcome offline = null;
            Func<int, int, string> send = Hud.LuckyHandler;
            WorldHud.OfflineLuckyFlip flip = Hud.Mocks?.Lucky;
            if (send == null && flip != null)
                send = (m, c) =>
                {
                    offline = flip(s, m, c, out string error);
                    return offline != null ? "" : string.IsNullOrEmpty(error) ? LuckyBoard.NotConnected : error;
                };
            string say = board.Press(mode, send);
            if (offline != null) board.Result(true, offline.Cell, offline.Board, offline.Rewards, offline.Text);
            else if (board.Waiting) UiWait.Show(Host.HudRoot); // màn chờ com.f.sqa.q().z(), tắt khi có trả lời
            HudToast(say);
            Refresh();
        }

        /// <summary>Cửa sổ lớn thêm <paramref name="extra"/> theo chiều dọc, giữ tâm (bảng fill-parent canh giữa re-pack,
        /// <c>sqcp</c> 0x2a5c070): khung, nội dung, hai góc dưới.</summary>
        static void GrowDialog(RectTransform content, FrameCorners corners, float extra)
        {
            if (extra <= 0) return;
            float k = extra * HudStageSpec.Scale;
            var frame = (RectTransform)content.parent;
            frame.sizeDelta += new Vector2(0, k);
            frame.anchoredPosition += new Vector2(0, k / 2);
            content.sizeDelta += new Vector2(0, k);
            corners.BottomLeft.rectTransform.anchoredPosition -= new Vector2(0, k);
            corners.BottomRight.rectTransform.anchoredPosition -= new Vector2(0, k);
        }
    }

    /// <summary>Cửa sổ Sự kiện đang mở: vẽ lại khi <see cref="LuckyBoard"/> đổi (kết quả, đặt lại) hay số vé đổi; tắt màn chờ khi
    /// server trả lời.</summary>
    sealed class LuckyView : MonoBehaviour
    {
        public LuckyBoard board;
        public Func<int> tickets;
        public Action rebuild;
        int _version = -1, _tickets = -1;
        bool _waiting;

        public void Sync()
        {
            if (board == null) return;
            _version = board.Version;
            _tickets = tickets != null ? tickets() : 0;
            _waiting = board.Waiting;
        }

        void Update()
        {
            if (board == null) return;
            if (_waiting && !board.Waiting) UiWait.Hide();
            int t = tickets != null ? tickets() : 0;
            if (board.Version != _version || t != _tickets)
            {
                Sync();
                rebuild?.Invoke();
            }
            _waiting = board.Waiting;
        }
    }

    /// <summary>Dấu chọn ô <c>com.g.t.sqbv</c> trên ô 48 của lưới: 4 góc <c>slot-focus</c>, nảy vào trong mỗi 5 nhịp.</summary>
    sealed class LuckyFocus : MonoBehaviour
    {
        readonly Image[] _corners = new Image[4];
        Rect _box;

        public static LuckyFocus Make(Transform parent)
        {
            RectTransform root = UiKit.Node(parent, "Focus", 0, 0, Spec.CardSize, Spec.CardSize);
            LuckyFocus f = root.gameObject.AddComponent<LuckyFocus>();
            Vector2 size = BattleArt.Load() != null ? BattleArt.Load().Size(Spec.Focus) : Vector2.zero;
            float src = Spec.FocusSrc * size.x / Spec.FocusImage;
            for (int i = 0; i < 4; i++)
            {
                float sx = i % 2 == 0 ? 0 : size.x - src, sy = i < 2 ? 0 : size.y - src;
                f._corners[i] = UiKit.Img(root, "Corner " + i, "", 0, 0, Spec.FocusSize, Spec.FocusSize);
                f._corners[i].sprite = BattleArt.Load() != null ? BattleArt.Load().Region(Spec.Focus, new Rect(sx, sy, src, src)) : null;
                f._corners[i].color = f._corners[i].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                f._corners[i].raycastTarget = false;
            }
            return f;
        }

        public static float Offset(long tick) => (Math.Max(0, tick) / Spec.FocusTicks) % 2 == 1 ? -Spec.FocusBounce : 0;

        public void At(Rect box)
        {
            _box = box;
            transform.SetAsLastSibling();
            Place();
        }

        void Update() => Place();

        void Place()
        {
            float off = Offset(GameTicker.LogicTick);
            float near = off, far = _box.width - (Spec.FocusSize + off);
            UiKit.Put((RectTransform)transform, _box.x, _box.y, _box.width, _box.height);
            for (int i = 0; i < 4; i++)
                UiKit.Put(_corners[i].rectTransform, i % 2 == 0 ? near : far, i < 2 ? near : far, Spec.FocusSize, Spec.FocusSize);
        }
    }
}
