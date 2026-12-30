using System;
using System.Collections.Generic;
using Games.Core.Craft;
using Games.Core.Map;
using Games.Core.Net;

namespace Games.Core.Smith
{
    /// <summary>
    /// Nơi cửa sổ Pháp sư gửi yêu cầu và nhận trả lời: server (chế độ Online, <see cref="RemoteSmith"/>) hay nguồn giả của
    /// Games.Dev (Offline). Event chạy trên luồng gọi Pump (Unity: luồng chính); nguồn giả trả lời ngay trong <see cref="Send"/>.
    /// </summary>
    public interface ISmithService
    {
        /// <summary>Gửi một lần hỏi giá / bắt đầu; false khi không gửi được (mất kết nối).</summary>
        bool Send(SmithRequest request);

        event Action<SmithQuote> Quoted;
        event Action<SmithResult> Finished;
        event Action<SmithPreview> Previewed;

        /// <summary>
        /// Số bùa nhiều nhất mỗi lần Ghép bùa theo mã bùa (server gửi khi cửa sổ trống hỏi giá, trước báo giá); null khi chưa có (server
        /// cũ, Offline).
        /// </summary>
        IReadOnlyDictionary<int, int>? CharmLimits { get; }

        /// <summary>
        /// Một yêu cầu đang chờ không được làm: lời để báo. Online: server từ chối (Notice như <c>s2c/1256</c> của game gốc, rồi Refused),
        /// quá hạn an toàn mà server không trả lời, hay mất kết nối lúc đang chờ. Cửa sổ nhả hộp bận.
        /// </summary>
        event Action<string> Refused;

        /// <summary>
        /// Lời của <see cref="Refused"/> đang báo đã hiện trên màn (Online: Notice của server qua RemoteWorld; mất kết nối thì màn nối lại
        /// báo), cửa sổ không báo lại. False với lời của client (hết hạn chờ) và ở Offline: cửa sổ tự báo. Đọc trong lúc nghe Refused.
        /// </summary>
        bool RefusalShown { get; }

        /// <summary>
        /// Opcode c2s của yêu cầu mà <see cref="Refused"/> đang báo: 0 khi mất kết nối (mọi yêu cầu đang chờ đã bỏ), −1 khi không biết (server
        /// cũ đoán bằng Notice, Offline). Đọc trong lúc nghe Refused.
        /// </summary>
        int RefusedOpcode { get; }

        /// <summary>Số yêu cầu đã gửi chưa có trả lời (đọc trong lúc nghe báo giá: không tính báo giá đang tới). Nguồn giả trả lời ngay: luôn 0.</summary>
        int Pending { get; }

        /// <summary>Mỗi khung (giây) khi cửa sổ đang mở: đếm hạn chờ trả lời, tới hạn thì báo <see cref="Refused"/>.</summary>
        void Tick(float dt);

        /// <summary>
        /// Server làm Tự chọn đá (cờ <see cref="SmithMessages.FeatureAutoStones"/> của SmithFeatures, game-server/docs/rules/smith.md#tự-chọn-đá).
        /// False (server cũ, Offline): cửa sổ ẩn nút.
        /// </summary>
        bool CanAutoStones { get; }

        /// <summary>
        /// Xin server chọn đá cho lần nâng món ở ô <paramref name="item"/>; trả lời qua <see cref="AutoPicked"/>, từ chối qua <see cref="Refused"/>
        /// với <see cref="RefusedOpcode"/> là <see cref="Opcodes.C2S.SmithAutoStones"/>. False khi không gửi được hay server không làm.
        /// </summary>
        bool AutoStones(int item, bool careful);

        event Action<SmithAutoPick> AutoPicked;

        /// <summary>
        /// Server nhận cánh, cải trang đang mặc (cờ <see cref="SmithMessages.FeatureWorn"/>, mã ô <see cref="SmithWorn"/>). False (server cũ,
        /// Offline): bảng chọn chỉ hiện món trong túi.
        /// </summary>
        bool TakesWorn { get; }

        /// <summary>
        /// Server nhận thêm vũ khí, áo, nón, giày, nhẫn, dây chuyền đang mặc (cờ <see cref="SmithMessages.FeatureWornGear"/>). False: chỉ cánh,
        /// cải trang (khi <see cref="TakesWorn"/>).
        /// </summary>
        bool TakesWornGear { get; }
    }

    /// <summary>
    /// Pháp sư của chế độ Online (bước 6 của docs/remake/client-server-plan.md): gửi SmithUpgrade/Fuse/Split/Transmute/Reelement/RingMerge/
    /// Spirit/Charm/GearWash/Gem (110–113, 116–119, 124, 125) và Tự chọn đá (126), nhận SmithQuote 110, SmithResult 111, SmithCharmLimits 112,
    /// GemRules 113, SmithAutoStones 116, SmithFeatures 117, UpgradePreview 151.
    /// Một yêu cầu chờ tới khi SmithQuote / SmithResult của nó về, server báo Refused đúng opcode (lời là Notice ngay trước), quá
    /// <see cref="CraftSpec.AnswerWait"/> giây không có gì về (đếm bằng <see cref="Tick"/>), hay mất kết nối (<see cref="PendingRequests"/>).
    /// Notice tới lúc đang chờ không phải lời từ chối: Notice cũng tới vì việc khác (thư thưởng boss, Hiệu triệu của sứ quân, Đấu Trường),
    /// coi nó là từ chối khi kết quả về chậm thì người chơi bấm lại và trả tiền hai lần. Server cũ không có Refused: <see cref="NoticeGuess"/>.
    /// </summary>
    public sealed class RemoteSmith : ISmithService
    {
        readonly Func<int, byte[], bool> _send;
        readonly Func<int> _protocol;
        readonly PendingRequests _requests;
        readonly NoticeGuess _old = new NoticeGuess();
        /// <summary>Giây đã đếm qua <see cref="Tick"/>: đồng hồ của hạn an toàn.</summary>
        double _time;
        /// <summary>Mất kết nối lúc đang chờ (<see cref="Reset"/>), chưa báo cho cửa sổ đang mở.</summary>
        bool _dropped;

        public RemoteSmith(NetClient net) : this((net ?? throw new ArgumentNullException(nameof(net))).Router, net.Send, () => net.ServerVersion) { }

        /// <summary>
        /// Dựng trên router và hàm gửi bất kỳ (test). <paramref name="protocol"/>: số giao thức đã bắt tay
        /// (<see cref="NetClient.ServerVersion"/>); null là <see cref="Opcodes.ProtocolVersion"/>.
        /// </summary>
        public RemoteSmith(PacketRouter r, Func<int, byte[], bool> send, Func<int>? protocol = null)
        {
            _send = send ?? throw new ArgumentNullException(nameof(send));
            _protocol = protocol ?? (() => Opcodes.ProtocolVersion);
            _requests = new PendingRequests(r, () => _time, CraftSpec.AnswerWait);
            _requests.Refused += (op, text) => Refuse(text, true, op);
            _requests.TimedOut += op => Refuse(CraftSpec.NoAnswer, false, op);
            r.On(Opcodes.S2C.SmithQuote, f =>
            {
                SmithQuote q = SmithMessages.Quote(f.Payload);
                Answered(q.Job);
                Quoted?.Invoke(q);
            });
            r.On(Opcodes.S2C.SmithResult, f =>
            {
                SmithResult d = SmithMessages.Result(f.Payload);
                Answered(d.Job);
                Finished?.Invoke(d);
            });
            r.On(Opcodes.S2C.SmithCharmLimits, f => CharmLimits = SmithMessages.CharmLimits(f.Payload));
            // Luật số bảo thạch: nơi chung cho bàn Pháp sư và bảng chi tiết món (GemSpec.Rules); không thuộc yêu cầu đang chờ nào.
            r.On(Opcodes.S2C.GemRules, f => GemSpec.Rules = SmithMessages.GemRules(f.Payload));
            // % mỗi sao chỉ để bảng chi tiết món tách phần đá + sao: không đổi báo giá nên không báo RulesChanged.
            r.On(Opcodes.S2C.GemStars, f => GemSpec.Rules.StarPct = SmithMessages.GemStars(f.Payload));
            r.On(Opcodes.S2C.UpgradePreview, f => Previewed?.Invoke(SmithMessages.Preview(f.Payload)));
            r.On(Opcodes.S2C.SmithFeatures, f => _features = SmithMessages.Features(f.Payload));
            r.On(Opcodes.S2C.SmithAutoStones, f =>
            {
                SmithAutoPick p = SmithMessages.AutoStones(f.Payload);
                _requests.Answered(Opcodes.C2S.SmithAutoStones);
                AutoPicked?.Invoke(p);
            });
            r.On(Opcodes.S2C.Notice, f =>
            {
                if (_old.Pending > 0) _old.Noticed(WorldMessages.Notice(f.Payload));
            });
        }

        public event Action<SmithQuote>? Quoted;
        public event Action<SmithResult>? Finished;
        public event Action<SmithPreview>? Previewed;
        public event Action<string>? Refused;
        public event Action<SmithAutoPick>? AutoPicked;

        public IReadOnlyDictionary<int, int>? CharmLimits { get; private set; }

        /// <summary>Cờ SmithFeatures của server đang nối; 0 tới khi nhận (server cũ không gửi).</summary>
        int _features;

        public bool CanAutoStones => Explicit && (_features & SmithMessages.FeatureAutoStones) != 0;

        public bool TakesWorn => Explicit && (_features & SmithMessages.FeatureWorn) != 0;

        public bool TakesWornGear => TakesWorn && (_features & SmithMessages.FeatureWornGear) != 0;

        public bool AutoStones(int item, bool careful)
        {
            if (!CanAutoStones || item < 0) return false;
            if (!_send(Opcodes.C2S.SmithAutoStones, SmithMessages.AutoStonesRequest(item, careful))) return false;
            _dropped = false;
            _requests.Sent(Opcodes.C2S.SmithAutoStones, true);
            return true;
        }

        /// <summary>Số yêu cầu đã gửi chưa có trả lời.</summary>
        public int Pending => _requests.Count + _old.Pending;

        public bool RefusalShown { get; private set; } = true;

        public int RefusedOpcode { get; private set; } = -1;

        /// <summary>Server của kết nối này báo từ chối bằng gói Refused.</summary>
        bool Explicit => _protocol() >= Opcodes.RefusedProtocol;

        /// <summary>
        /// SmithQuote / SmithResult của việc <paramref name="job"/> về: yêu cầu cũ nhất đang chờ của opcode gửi việc đó có trả lời. Không lấy
        /// yêu cầu cũ nhất bất kỳ: trả lời trễ của một yêu cầu đã quá hạn (đã bỏ khỏi hàng) không được lấy mất chỗ của yêu cầu khác, nhất là
        /// việc Bảo thạch không bao giờ quá hạn (Refused của nó không còn gì để khớp, hộp bận kẹt). Server cũ: đếm như trước.
        /// </summary>
        void Answered(SmithJob job)
        {
            if (Explicit) _requests.Answered(SmithRequest.OpcodeOf(job));
            else _old.Answered();
        }

        void Refuse(string text, bool shown, int opcode)
        {
            RefusalShown = shown;
            RefusedOpcode = opcode;
            Refused?.Invoke(text);
        }

        public bool Send(SmithRequest request)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));
            if (request.Opcode < 0) return false;
            if (!_send(request.Opcode, SmithMessages.Request(request))) return false;
            _dropped = false;
            // SmithGem (việc Bảo thạch) không quá hạn khi còn kết nối: server luôn trả lời theo thứ tự (báo giá, kết quả hay Refused; sai bố cục
            // thì cắt kết nối), nên không có trả lời trễ bị gán cho yêu cầu sau hay áp vào món người chơi đã đổi.
            if (Explicit) _requests.Sent(request.Opcode, request.Opcode != Opcodes.C2S.SmithGem);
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
                Refuse(CraftSpec.Lost, true, 0);
            }
            _requests.Expire();
            string? text = _old.Tick(dt);
            if (text != null) Refuse(text, true, -1);
        }

        /// <summary>
        /// Đăng xuất, mất kết nối: bỏ các yêu cầu đang chờ. Đang chờ theo Refused thì <see cref="Tick"/> kế báo <see cref="Refused"/> một
        /// lần (cửa sổ còn mở nhả hộp bận); không ai đếm (cửa sổ đã đóng) thì lần gửi sau xoá.
        /// </summary>
        public void Reset()
        {
            _dropped = _requests.Clear() > 0;
            _old.Reset();
            CharmLimits = null;
            _features = 0;
            GemSpec.Rules = GemRules.Default();
        }

        /// <summary>
        /// Server cũ hơn <see cref="Opcodes.RefusedProtocol"/> từ chối chỉ bằng Notice: Notice tới lúc đang chờ chỉ tính là lời từ chối khi
        /// SmithQuote / SmithResult không về trong <see cref="CraftSpec.RejectWait"/> giây. Giữ nguyên cách đoán cũ; xoá lớp này (và
        /// <see cref="CraftSpec.RejectWait"/>) khi <see cref="Opcodes.MinServerProtocol"/> lên tới <see cref="Opcodes.RefusedProtocol"/>.
        /// </summary>
        sealed class NoticeGuess
        {
            int _pending;
            string? _notice;
            float _noticeAge;
            /// <summary><see cref="Tick"/> đã đếm hạn của Notice đang giữ (cửa sổ đang mở); false: Notice tới khi không ai đếm.</summary>
            bool _noticeCounted;

            public int Pending => _pending;

            // Giữ Notice, chưa coi là từ chối: trả lời của yêu cầu có thể tới ngay sau (Notice của việc khác chen giữa). Notice mới
            // hơn thay cái đang giữ: lời từ chối của yêu cầu mới nhất tới sau Notice của việc khác.
            public void Noticed(string text)
            {
                if (_pending == 0) return;
                _notice = text;
                _noticeAge = 0;
                _noticeCounted = false;
            }

            /// <summary>
            /// Một yêu cầu có trả lời. Notice đang giữ chỉ bỏ khi không còn yêu cầu nào chờ: còn yêu cầu khác thì Notice có thể là lời từ
            /// chối của nó (hai yêu cầu cùng chờ, một được một không).
            /// </summary>
            public void Answered()
            {
                if (_pending > 0) _pending--;
                if (_pending == 0) _notice = null;
            }

            public void Sent()
            {
                // Notice còn giữ từ trước mà không ai đếm hạn (cửa sổ đóng): tính là lời từ chối của một yêu cầu cũ, không báo nữa (lời đã
                // hiện qua RemoteWorld) để yêu cầu mới không bị báo từ chối thay. Notice đang được đếm hạn (cửa sổ mở, bấm tiếp trong hạn
                // chờ) thì chưa biết là của việc khác hay không: giữ, đếm lại hạn cho yêu cầu mới. Trước đây bỏ luôn một yêu cầu đang chờ,
                // nên trả lời của yêu cầu cũ làm số chờ về 0 và lời từ chối của yêu cầu mới bị bỏ qua (hộp bận đứng tới hết giờ).
                if (_notice != null && !_noticeCounted)
                {
                    Answered();
                    _notice = null;
                }
                _noticeAge = 0;
                _pending++;
            }

            /// <summary>Lời từ chối khi Notice đang giữ vừa hết hạn chờ; null khi chưa.</summary>
            public string? Tick(float dt)
            {
                if (_pending == 0 || _notice == null) return null;
                _noticeCounted = true;
                _noticeAge += Math.Max(0, dt);
                if (_noticeAge < CraftSpec.RejectWait) return null;
                string text = _notice;
                Answered();
                _notice = null;
                return text;
            }

            public void Reset()
            {
                _pending = 0;
                _notice = null;
            }
        }
    }
}
