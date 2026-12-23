using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Craft
{
    /// <summary>
    /// Nơi cửa sổ / menu Chế tạo lấy công thức và gửi lệnh chế: server (Online, <see cref="RemoteCraft"/>) hay nguồn giả của
    /// Games.Dev (Offline). Event chạy trên luồng gọi Pump (Unity: luồng chính); nguồn giả trả lời ngay.
    /// </summary>
    public interface ICraftService
    {
        /// <summary>Bảng công thức; null khi chưa có (Online: tới sau CraftList).</summary>
        IReadOnlyList<CraftRecipe>? Recipes { get; }

        /// <summary>Hỏi bảng công thức nếu chưa có hay chưa hỏi; false khi không gửi được.</summary>
        bool EnsureRecipes();

        /// <summary>Gửi một lệnh chế; false khi không gửi được (mất kết nối).</summary>
        bool Craft(int id, int times);

        /// <summary>Đã gửi Craft, chưa có kết quả hay lời từ chối.</summary>
        bool Waiting { get; }

        /// <summary>Mỗi khung (giây) khi cửa sổ đang mở: đếm hạn chờ trả lời, tới hạn thì báo <see cref="Refused"/>.</summary>
        void Tick(float dt);

        event Action RecipesChanged;
        event Action<CraftResultRow> Crafted;

        /// <summary>
        /// Lệnh chế đang chờ không được làm: lời để báo. Online: server từ chối (Notice rồi Refused), quá hạn an toàn mà server không trả
        /// lời, hay mất kết nối lúc đang chờ. Cửa sổ nhả hộp bận.
        /// </summary>
        event Action<string> Refused;

        /// <summary>
        /// Lời của <see cref="Refused"/> đang báo đã hiện trên màn (Online: Notice của server qua RemoteWorld; mất kết nối thì màn nối lại
        /// báo), cửa sổ không báo lại. False với lời của client (hết hạn chờ) và ở Offline: cửa sổ tự báo. Đọc trong lúc nghe Refused.
        /// </summary>
        bool RefusalShown { get; }

        /// <summary>Lời báo kèm một lần chế được (Offline; Online server gửi Notice).</summary>
        event Action<string> Said;
    }

    /// <summary>
    /// Chế tạo của chế độ Online (bước 6 của docs/remake/client-server-plan.md): CraftList 160 (hỏi một lần mỗi phiên, phải đứng
    /// gần Pháp sư) và Craft 161. Server trả CraftResult rồi Notice, CharacterInfo, BagSlots; không được thì Notice rồi Refused.
    /// Lệnh chế chờ tới khi CraftResult về, server báo Refused của Craft (lời là Notice ngay trước), quá
    /// <see cref="CraftSpec.AnswerWait"/> giây không có gì về, hay mất kết nối (<see cref="PendingRequests"/>). Notice tới lúc đang
    /// chờ không phải lời từ chối (thư thưởng boss cũng là Notice). Server cũ không có Refused: <see cref="NoticeGuess"/>.
    /// </summary>
    public sealed class RemoteCraft : ICraftService
    {
        readonly Func<int, byte[], bool> _send;
        readonly Func<int> _protocol;
        readonly PendingRequests _requests;
        readonly NoticeGuess _old = new NoticeGuess();
        bool _asked, _listPending;
        /// <summary>Giây đã đếm qua <see cref="Tick"/>: đồng hồ của hạn an toàn.</summary>
        double _time;
        /// <summary>Mất kết nối lúc đang chờ (<see cref="Reset"/>), chưa báo cho cửa sổ đang mở.</summary>
        bool _dropped;

        public bool RefusalShown { get; private set; } = true;

        public RemoteCraft(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send, () => net.ServerVersion) { }

        /// <summary>
        /// Dựng trên router và hàm gửi bất kỳ (test). <paramref name="protocol"/>: số giao thức đã bắt tay
        /// (<see cref="NetClient.ServerVersion"/>); null là <see cref="Opcodes.ProtocolVersion"/>.
        /// </summary>
        public RemoteCraft(PacketRouter r, Func<int, byte[], bool> send, Func<int>? protocol = null)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _protocol = protocol ?? (() => Opcodes.ProtocolVersion);
            _requests = new PendingRequests(r, () => _time, CraftSpec.AnswerWait);
            _requests.Refused += (_, text) => Refuse(text, true);
            _requests.TimedOut += _ => Refuse(CraftSpec.NoAnswer, false);
            r.On(Opcodes.S2C.CraftList, f =>
            {
                _listPending = false;
                Recipes = CraftMessages.CraftList(f.Payload);
                RecipesChanged?.Invoke();
            });
            // Hỏi bảng bị từ chối (xa Pháp sư): hỏi lại ở lần sau. Không phải lần chờ có hộp bận nên không qua _requests.
            r.On(Opcodes.S2C.Refused, f =>
            {
                if (_listPending && SessionMessages.Refused(f.Payload) == Opcodes.C2S.CraftList) ListRefused();
            });
            r.On(Opcodes.S2C.CraftResult, f =>
            {
                CraftResultRow v = CraftMessages.CraftResult(f.Payload);
                _requests.Answered();
                _old.Answered();
                Crafted?.Invoke(v);
            });
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (Explicit) return;
                if (_listPending) ListRefused();
                if (_old.Waiting) _old.Noticed(WorldMessages.Notice(f.Payload));
            });
        }

        public IReadOnlyList<CraftRecipe>? Recipes { get; private set; }
        public bool Waiting => _requests.Any || _old.Waiting;

        public event Action? RecipesChanged;
        public event Action<CraftResultRow>? Crafted;
        public event Action<string>? Refused;
        public event Action<string>? Said { add { } remove { } }

        /// <summary>Server của kết nối này báo từ chối bằng gói Refused.</summary>
        bool Explicit => _protocol() >= Opcodes.RefusedProtocol;

        /// <summary>Lần hỏi bảng bị từ chối: hỏi lại ở lần sau.</summary>
        void ListRefused()
        {
            _listPending = false;
            _asked = false;
        }

        void Refuse(string text, bool shown)
        {
            RefusalShown = shown;
            Refused?.Invoke(text);
        }

        public bool EnsureRecipes()
        {
            if (Recipes != null || _asked) return true;
            if (!_send(Opcodes.C2S.CraftList, Array.Empty<byte>())) return false;
            _asked = _listPending = true;
            return true;
        }

        public bool Craft(int id, int times)
        {
            if (id < 0 || id > ushort.MaxValue || times < 0 || times > ushort.MaxValue) return false;
            if (!_send(Opcodes.C2S.Craft, CraftMessages.Craft(id, times))) return false;
            _dropped = false;
            if (Explicit) _requests.Sent(Opcodes.C2S.Craft);
            else _old.Sent();
            return true;
        }

        public void Tick(float dt)
        {
            _time += Math.Max(0, dt);
            if (_dropped)
            {
                // Lời đã có màn nối lại / Đăng nhập báo: cửa sổ đang mở chỉ nhả hộp bận.
                _dropped = false;
                Refuse(CraftSpec.Lost, true);
            }
            _requests.Expire();
            string? text = _old.Tick(dt);
            if (text != null) Refuse(text, true);
        }

        /// <summary>
        /// Đăng xuất, mất kết nối: quên bảng và lần chờ của phiên cũ. Đang chờ lệnh chế theo Refused thì <see cref="Tick"/> kế báo
        /// <see cref="Refused"/> một lần (cửa sổ còn mở nhả hộp bận); không ai đếm (cửa sổ đã đóng) thì lần chế sau xoá.
        /// </summary>
        public void Reset()
        {
            Recipes = null;
            _asked = _listPending = false;
            _dropped = _requests.Clear() > 0;
            _old.Answered();
        }

        /// <summary>
        /// Server cũ hơn <see cref="Opcodes.RefusedProtocol"/> từ chối chỉ bằng Notice: Notice đầu tiên tới lúc đang chờ chỉ tính là lời từ
        /// chối khi CraftResult không về trong <see cref="CraftSpec.RejectWait"/> giây. Giữ nguyên cách đoán cũ; xoá lớp này khi
        /// <see cref="Opcodes.MinServerProtocol"/> lên tới <see cref="Opcodes.RefusedProtocol"/>.
        /// </summary>
        sealed class NoticeGuess
        {
            string? _notice;
            float _noticeAge;

            public bool Waiting { get; private set; }

            public void Sent()
            {
                Waiting = true;
                _notice = null;
            }

            public void Noticed(string text)
            {
                if (!Waiting || _notice != null) return;
                _notice = text;
                _noticeAge = 0;
            }

            public void Answered()
            {
                Waiting = false;
                _notice = null;
            }

            /// <summary>Lời từ chối khi Notice đang giữ vừa hết hạn chờ; null khi chưa.</summary>
            public string? Tick(float dt)
            {
                if (!Waiting || _notice == null) return null;
                _noticeAge += Math.Max(0, dt);
                if (_noticeAge < CraftSpec.RejectWait) return null;
                string text = _notice;
                Answered();
                return text;
            }
        }
    }
}
