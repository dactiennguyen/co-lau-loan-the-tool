using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Items;
using Games.Core.Text;

namespace Games.Core.Lucky
{
    /// <summary>
    /// Trạng thái cửa sổ "Lật hình may mắn" (nút Sự kiện), theo <c>com.g.e.sqcp</c> và <c>com.d.sqk</c> của game gốc 1.1.2
    /// (captures/evidence-luckyflip-0212/README.md, game-server/docs/rules/lucky.md):
    /// <list type="bullet">
    /// <item>Mở cửa sổ (<c>show</c> → <c>d()</c>) hay bấm khi đang hiện kết quả: <see cref="Reset"/>: 9 ô trống, bỏ chọn, xoá chữ
    /// và quà, nút Chọn.</item>
    /// <item>Chọn / Lật x10 (<c>sqcp.h</c>, <c>sqcp.i</c>): chưa chọn ô thì "Vui lòng chọn 1 ô để lật", không gửi; có ô thì gửi
    /// <c>(chế độ, ô)</c> và chờ. Client không kiểm số vé (server kiểm).</item>
    /// <item>Kết quả (<c>sqk.a(int, Array, sqs)</c> → <c>sqcp.a(int)</c>): lưới 9 thẻ, chọn ô đã lật, chữ "Bạn nhận được: …",
    /// quà; nút Chọn đổi thành "Tiếp tục".</item>
    /// <item>Số lượt còn lại là số Vé may mắn (món 39) trong túi (<c>sqin.a(39)</c>).</item>
    /// </list>
    /// </summary>
    public sealed class LuckyBoard
    {
        public const int Cells = 9;

        /// <summary>Vé may mắn.</summary>
        public const int Ticket = 39;

        public static string Pick => L.T("lucky.error.pick");
        public static string Choose => L.T("common.button.choose");
        public static string Continue => L.T("common.button.continue");
        public static string Flip10 => L.T("lucky.button.flip10");
        public static string FlipsLabel => L.T("lucky.text.flips");
        public static string Received => L.T("lucky.text.received");
        public static string NotConnected => L.T("common.error.not_connected");

        /// <summary>Một thẻ (mã của client); <see cref="ItemId"/> &lt; 0 là ô trống.</summary>
        public struct Card
        {
            public int ItemId, Quantity;
            public string Name;
            public bool Locked;

            public bool Empty => ItemId < 0;

            public Card(int item, string name, int quantity, bool locked)
            {
                ItemId = item;
                Name = name ?? "";
                Quantity = quantity;
                Locked = locked;
            }

            public static readonly Card None = new Card(-1, "", 0, false);
        }

        readonly Card[] _cards = new Card[Cells];
        readonly List<Card> _rewards = new List<Card>();

        public LuckyBoard() => Reset();

        /// <summary>Đang hiện kết quả (<c>sqcp.x</c> = 1): nút đầu là "Tiếp tục", bấm nút nào cũng chỉ đặt lại.</summary>
        public bool Shown { get; private set; }

        /// <summary>Ô đang chọn, −1 khi chưa chọn.</summary>
        public int Selected { get; private set; }

        /// <summary>
        /// Đã gửi, chưa có trả lời (màn chờ). Quá <see cref="WaitLimit"/> mà chưa có LuckyResult thì thôi chờ, để cửa sổ không
        /// kẹt cả phiên khi trả lời bị mất.
        /// </summary>
        public bool Waiting
        {
            get => _waiting && DateTime.UtcNow - _waitSince < WaitLimit;
            private set
            {
                _waiting = value;
                if (value) _waitSince = DateTime.UtcNow;
            }
        }

        /// <summary>Chờ trả lời tối đa bao lâu (như hộp chờ 10 s của các cửa sổ khác, thêm chút cho mạng chậm).</summary>
        public static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(15);

        bool _waiting;
        DateTime _waitSince;

        /// <summary>Chữ kết quả (<c>sqk.bA</c>); "" thì ẩn.</summary>
        public string Text { get; private set; } = "";

        /// <summary>Tăng mỗi lần trạng thái đổi: cửa sổ vẽ lại.</summary>
        public int Version { get; private set; }

        public IReadOnlyList<Card> Cards => _cards;
        public IReadOnlyList<Card> Rewards => _rewards;

        /// <summary>Chữ nút đầu (<c>sqcp.u</c>).</summary>
        public string ChooseLabel => Shown ? Continue : Choose;

        /// <summary>Chạm một ô: chọn ô đó (khung chi tiết hiện thẻ của ô).</summary>
        public void Select(int cell)
        {
            if (cell < 0 || cell >= Cells || cell == Selected) return;
            Selected = cell;
            Version++;
        }

        /// <summary>
        /// Bấm Chọn (<paramref name="mode"/> 0) hay Lật x10 (1). <paramref name="send"/> gửi <c>(chế độ, ô)</c>, trả câu lỗi hay ""
        /// khi đã gửi. Trả lời để báo người chơi ("" khi không có gì).
        /// </summary>
        public string Press(int mode, Func<int, int, string> send)
        {
            if (Waiting) return "";
            if (Shown)
            {
                Reset();
                return "";
            }
            if (Selected < 0) return Pick;
            string error = send != null ? send(mode, Selected) : NotConnected;
            if (!string.IsNullOrEmpty(error)) return error;
            Waiting = true;
            Version++;
            return "";
        }

        /// <summary>Server trả lời. Không được thì chỉ hết chờ (server đã gửi Notice); được thì hiện lưới, ô đã lật, chữ, quà.</summary>
        public void Result(bool ok, int cell, IList<Card> board, IList<Card> rewards, string text)
        {
            Waiting = false;
            Version++;
            if (!ok) return;
            for (int i = 0; i < Cells; i++) _cards[i] = board != null && i < board.Count ? board[i] : Card.None;
            _rewards.Clear();
            if (rewards != null) _rewards.AddRange(rewards);
            Text = text ?? "";
            Selected = cell >= 0 && cell < Cells ? cell : -1;
            Shown = true;
        }

        /// <summary><c>sqcp.d()</c>: 9 ô trống, bỏ chọn, xoá chữ và quà, nút Chọn.</summary>
        public void Reset()
        {
            for (int i = 0; i < Cells; i++) _cards[i] = Card.None;
            _rewards.Clear();
            Text = "";
            Selected = -1;
            Shown = false;
            Version++;
        }

        /// <summary>Mất kết nối, đăng xuất: hết chờ và đặt lại.</summary>
        public void Drop()
        {
            Waiting = false;
            Reset();
        }

        /// <summary>Số lượt còn lại: tổng số Vé may mắn trong túi (<c>com.mh.sqin.a(39)</c>).</summary>
        public static int Tickets(IEnumerable<ItemStack> bag)
        {
            int n = 0;
            if (bag != null)
                foreach (ItemStack it in bag)
                    if (it != null && it.ItemId == Ticket) n += it.Quantity;
            return n;
        }

        /// <summary>
        /// "Bạn nhận được: Đá cấp 5 x2, Xu khóa x1.500" (<c>com.mh.s.sqs.a(String[], int[])</c>): cùng tên thì gộp và cộng số
        /// lượng, theo thứ tự nhận; số có dấu chấm ngăn nghìn (<c>com.mh.v.sqb.e</c>). Không có quà thì "".
        /// </summary>
        public static string ReceivedText(IEnumerable<Card> rewards)
        {
            var names = new List<string>();
            var sums = new List<long>();
            if (rewards != null)
                foreach (Card c in rewards)
                {
                    int i = names.IndexOf(c.Name ?? "");
                    if (i < 0)
                    {
                        names.Add(c.Name ?? "");
                        sums.Add(c.Quantity);
                    }
                    else sums[i] += c.Quantity;
                }
            if (names.Count == 0) return "";
            var parts = new string[names.Count];
            for (int i = 0; i < names.Count; i++) parts[i] = names[i] + " x" + Amount(sums[i]);
            return Received + string.Join(", ", parts);
        }

        /// <summary>Số có dấu chấm ngăn nghìn: 5 → "5", 1500 → "1.500".</summary>
        public static string Amount(long v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
