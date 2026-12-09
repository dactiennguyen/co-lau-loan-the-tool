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
    /// <item>Thưởng mốc (project đặt, giao thức 16): <see cref="Event"/> là đợt, số lượt đã lật trong đợt và các mốc (gói
    /// LuckyMilestones); chạm rương chọn một mốc (<see cref="Chest"/>) để khung chi tiết hiện quà của mốc.</item>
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

        /// <summary>Một mốc (mã món của client): lật đủ <see cref="Need"/> lượt trong đợt thì quà vào Hòm thư.</summary>
        public sealed class Milestone
        {
            public readonly int Id, Need;
            public readonly bool Sent;
            public readonly IReadOnlyList<Card> Items;

            public Milestone(int id, int need, bool sent, IReadOnlyList<Card> items)
            {
                Id = id;
                Need = need;
                Sent = sent;
                Items = items ?? new Card[0];
            }
        }

        /// <summary>Đợt thưởng mốc nhìn từ nhân vật: trạng thái, giờ (ms Unix), số lượt đã lật trong đợt, mốc theo số lượt tăng dần.</summary>
        public sealed class MilestoneEvent
        {
            public readonly LuckyEventState State;
            public readonly long StartMs, EndMs;
            public readonly int Flips;
            public readonly IReadOnlyList<Milestone> Milestones;

            public MilestoneEvent(LuckyEventState state, long startMs, long endMs, int flips, IReadOnlyList<Milestone> milestones)
            {
                State = state;
                StartMs = startMs;
                EndMs = endMs;
                Flips = flips;
                Milestones = milestones ?? new Milestone[0];
            }

            /// <summary>Không có đợt: cửa sổ không hiện gì về mốc.</summary>
            public static readonly MilestoneEvent None = new MilestoneEvent(LuckyEventState.Off, 0, 0, 0, null);

            /// <summary>Có đợt để hiện (chưa bắt đầu, đang diễn ra, đã kết thúc) và có mốc.</summary>
            public bool Shown => State != LuckyEventState.Off && Milestones.Count > 0;

            /// <summary>
            /// Server đã gửi quà mốc, hay đợt chưa kết thúc mà đã đủ lượt (server gửi ngay khi lật, vào game, mở cửa sổ). Đợt đã kết
            /// thúc thì chỉ mốc đã gửi: quản trị hạ số lượt hay thêm mốc sau khi đợt hết thì server không gửi nữa, rương phải đóng.
            /// </summary>
            public bool Reached(Milestone m) => m != null && (m.Sent || (State != LuckyEventState.Ended && Flips >= m.Need));

            /// <summary>
            /// Phần đã đầy của thanh tiến độ (0–1). Rương đứng cách đều trên thanh (rương i ở (i + 1) / n), nên thanh đầy theo từng
            /// đoạn: giữa mốc trước và mốc kế thì đầy theo tỉ lệ lượt trong đoạn đó. Thanh dừng ở rương đầu tiên chưa đạt
            /// (<see cref="Reached"/>): đợt đã kết thúc mà mốc đủ lượt chưa gửi thì thanh không đi qua rương đóng đó.
            /// </summary>
            public float Progress()
            {
                int n = Milestones.Count;
                if (n == 0) return 0;
                int prev = 0;
                for (int i = 0; i < n; i++)
                {
                    int need = Milestones[i].Need;
                    if (Flips < need || !Reached(Milestones[i]))
                    {
                        float part = need > prev ? (float)(Flips - prev) / (need - prev) : 0;
                        return (i + Math.Max(0, Math.Min(1, part))) / n;
                    }
                    prev = need;
                }
                return 1;
            }

            /// <summary>Mốc kế chưa đạt; đạt hết thì mốc cuối; null khi không có mốc.</summary>
            public Milestone Next()
            {
                if (Milestones.Count == 0) return null;
                foreach (Milestone m in Milestones)
                    if (!Reached(m)) return m;
                return Milestones[Milestones.Count - 1];
            }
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

        /// <summary>Chữ kết quả (<c>sqk.bA</c>), chỉ dòng đầu "Bạn nhận được: …"; "" thì ẩn.</summary>
        public string Text { get; private set; } = "";

        /// <summary>Các dòng sau <c>\n</c> của chữ LuckyResult (giao thức 16): "Đạt mốc N lượt: quà đã gửi vào Hòm thư", hiện trong
        /// khung chi tiết (trên dòng "Đã lật trong đợt") để chữ kết quả dưới lưới giữ nguyên số dòng như game gốc.</summary>
        public IReadOnlyList<string> MilestoneLines => _milestoneLines;

        readonly List<string> _milestoneLines = new List<string>();

        /// <summary>Tăng mỗi lần trạng thái đổi: cửa sổ vẽ lại.</summary>
        public int Version { get; private set; }

        public IReadOnlyList<Card> Cards => _cards;

        /// <summary>Thưởng mốc của đợt (gói LuckyMilestones); <see cref="MilestoneEvent.None"/> khi không có đợt.</summary>
        public MilestoneEvent Event { get; private set; } = MilestoneEvent.None;

        /// <summary>Rương mốc đang chọn (chỉ số trong <see cref="MilestoneEvent.Milestones"/>), −1 khi không chọn: khung chi tiết hiện
        /// quà của mốc thay cho thẻ của ô.</summary>
        public int Chest { get; private set; } = -1;

        /// <summary>Mốc của rương đang chọn, null khi không chọn.</summary>
        public Milestone ChosenMilestone => Chest >= 0 && Chest < Event.Milestones.Count ? Event.Milestones[Chest] : null;

        /// <summary>
        /// Mốc mà khung chi tiết hiện quà: rương đang chọn; không chọn rương và ô đang chọn chưa có món (hay chưa chọn ô) thì mốc kế
        /// chưa đạt (đạt hết thì mốc cuối). null khi không có đợt, hay ô đang chọn có món (khung hiện thẻ của ô).
        /// </summary>
        public Milestone ShownMilestone
        {
            get
            {
                if (!Event.Shown) return null;
                Milestone chosen = ChosenMilestone;
                if (chosen != null) return chosen;
                return Selected >= 0 && !_cards[Selected].Empty ? null : Event.Next();
            }
        }

        /// <summary>Server (hay nguồn giả) gửi thông tin mốc mới.</summary>
        public void SetEvent(MilestoneEvent e)
        {
            Event = e ?? MilestoneEvent.None;
            if (Chest >= Event.Milestones.Count) Chest = -1;
            Version++;
        }

        /// <summary>Chạm rương <paramref name="index"/>: chọn mốc đó; chạm lại rương đang chọn thì bỏ chọn.</summary>
        public void SelectChest(int index)
        {
            if (index < 0 || index >= Event.Milestones.Count) return;
            Chest = index == Chest ? -1 : index;
            Version++;
        }

        /// <summary>"23/50": đã lật trong đợt / số lượt của mốc kế (đạt hết thì của mốc cuối).</summary>
        public string FlipCount
        {
            get
            {
                Milestone next = Event.Next();
                return next == null ? Amount(Event.Flips) : L.F("lucky.event.count", ("n", Amount(Event.Flips)), ("need", Amount(next.Need)));
            }
        }

        /// <summary>
        /// Dòng cuối của cụm mốc: "Đã lật 23/50 lượt · Kết thúc: 09:00 09/12", hay hai dòng khi <paramref name="wrap"/>.
        /// <paramref name="count"/> thay <see cref="FlipCount"/> (cửa sổ tô màu nhấn).
        /// </summary>
        public string StatusLine(bool wrap, string count = null) =>
            L.F(wrap ? "lucky.event.progress_wrap" : "lucky.event.progress", ("count", count ?? FlipCount), ("time", TimeLine));

        /// <summary>Dòng giờ dưới rương: giờ mở (chưa bắt đầu), giờ kết thúc (đang diễn ra), hay "đã kết thúc"; giờ Việt Nam.</summary>
        public string TimeLine => Event.State switch
        {
            LuckyEventState.Upcoming => L.F("lucky.event.starts", ("time", VnTime(Event.StartMs))),
            LuckyEventState.Running => L.F("lucky.event.ends", ("time", VnTime(Event.EndMs))),
            LuckyEventState.Ended => L.T("lucky.event.ended"),
            _ => "",
        };

        /// <summary>Đầu khung quà của một mốc: "Quà mốc 20 lượt", đã gửi thì thêm "đã gửi vào Hòm thư".</summary>
        public static string GiftTitle(Milestone m, string need = null) =>
            L.F(m.Sent ? "lucky.event.gift_sent" : "lucky.event.gift", ("need", need ?? Amount(m.Need)));

        /// <summary>Chữ LuckyResult → (dòng đầu, các dòng mốc sau <c>\n</c>, bỏ dòng trống).</summary>
        public static (string first, string[] rest) SplitResult(string text)
        {
            string[] parts = (text ?? "").Split('\n');
            var rest = new List<string>(parts.Length);
            for (int i = 1; i < parts.Length; i++)
                if (parts[i].Trim().Length > 0) rest.Add(parts[i].Trim());
            return (parts[0].TrimEnd('\r'), rest.ToArray());
        }

        /// <summary>Dòng thêm vào chữ kết quả khi lần lật vượt mốc (server gửi sẵn; nguồn giả Offline ghép bằng khoá này).</summary>
        public static string MailedLine(int need) => L.F("lucky.text.milestone_mailed", ("need", Amount(need)));

        const long MinUnixMs = -62135596800000L, MaxUnixMs = 253402300799999L - 7 * 3600_000L;

        /// <summary>Giờ Việt Nam (UTC+7) <c>HH:mm dd/MM</c> của <paramref name="ms"/> (ms Unix).</summary>
        public static string VnTime(long ms) =>
            DateTimeOffset.FromUnixTimeMilliseconds(Math.Clamp(ms, MinUnixMs, MaxUnixMs)).ToOffset(TimeSpan.FromHours(7)).ToString("HH:mm dd/MM", CultureInfo.InvariantCulture);
        public IReadOnlyList<Card> Rewards => _rewards;

        /// <summary>Chữ nút đầu (<c>sqcp.u</c>).</summary>
        public string ChooseLabel => Shown ? Continue : Choose;

        /// <summary>Chạm một ô: chọn ô đó (khung chi tiết hiện thẻ của ô).</summary>
        public void Select(int cell)
        {
            if (cell < 0 || cell >= Cells || (cell == Selected && Chest < 0)) return;
            Selected = cell;
            Chest = -1;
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
            var (first, lines) = SplitResult(text);
            Text = first;
            _milestoneLines.Clear();
            _milestoneLines.AddRange(lines);
            Selected = cell >= 0 && cell < Cells ? cell : -1;
            Shown = true;
        }

        /// <summary><c>sqcp.d()</c>: 9 ô trống, bỏ chọn, xoá chữ và quà, nút Chọn.</summary>
        public void Reset()
        {
            for (int i = 0; i < Cells; i++) _cards[i] = Card.None;
            _rewards.Clear();
            Text = "";
            _milestoneLines.Clear();
            Selected = -1;
            Chest = -1;
            Shown = false;
            Version++;
        }

        /// <summary>Mất kết nối, đăng xuất: hết chờ, đặt lại, quên thông tin mốc của phiên cũ.</summary>
        public void Drop()
        {
            Waiting = false;
            Event = MilestoneEvent.None;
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
            string list = ItemList(rewards);
            return list.Length == 0 ? "" : Received + list;
        }

        /// <summary>"Đá cấp 5 x2, Xu khóa x1.500": phần sau "Bạn nhận được: " của <see cref="ReceivedText"/> (cùng tên thì gộp), dùng cả
        /// cho tên quà của mốc. Không có món thì "".</summary>
        public static string ItemList(IEnumerable<Card> items)
        {
            var names = new List<string>();
            var sums = new List<long>();
            if (items != null)
                foreach (Card c in items)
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
            return string.Join(", ", parts);
        }

        /// <summary>Số có dấu chấm ngăn nghìn: 5 → "5", 1500 → "1.500".</summary>
        public static string Amount(long v) => v.ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');
    }
}
