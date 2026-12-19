using System;
using System.Threading;
using System.Threading.Tasks;

namespace Games.Core.Net
{
    /// <summary>Kết quả một bước của lần thử nối lại.</summary>
    public enum ReconnectStepOutcome
    {
        Ok,

        /// <summary>Đứt mạng giữa chừng (nối không được, kết nối đóng không kèm câu báo, server im lặng): thử lại.</summary>
        Lost,

        /// <summary>Server trả lời "không" (sai mật khẩu vì đã đổi, khoá tài khoản, sai phiên bản, server đầy, vào game ở nơi khác):
        /// thôi, về màn Đăng nhập với câu đó.</summary>
        Refused,

        /// <summary>Như <see cref="Refused"/> nhưng bước nào cũng thôi ngay: bị đẩy ra (máy khác vừa vào game, thử nữa là đẩy máy đó ra
        /// lại), hay lỗi của app mà thử lại cũng gặp.</summary>
        Final,
    }

    public readonly struct ReconnectStepResult
    {
        ReconnectStepResult(ReconnectStepOutcome outcome, string? message)
        {
            Outcome = outcome;
            Message = message;
        }

        public ReconnectStepOutcome Outcome { get; }

        /// <summary>Câu báo của server (<see cref="ReconnectStepOutcome.Refused"/>) hay lý do mất kết nối.</summary>
        public string? Message { get; }

        public static ReconnectStepResult Ok => new ReconnectStepResult(ReconnectStepOutcome.Ok, null);

        public static ReconnectStepResult Lost(string? message) => new ReconnectStepResult(ReconnectStepOutcome.Lost, message);

        public static ReconnectStepResult Refused(string? message) => new ReconnectStepResult(ReconnectStepOutcome.Refused, message);

        public static ReconnectStepResult Final(string? message) => new ReconnectStepResult(ReconnectStepOutcome.Final, message);

        /// <summary>
        /// Một bước hỏng: bị đẩy ra (<paramref name="kicked"/>) thì thôi hẳn; kết nối còn mở là server đã trả lời từ chối; kết nối đã đóng thì xem <paramref name="cause"/>: server đóng
        /// kèm câu báo hay gói sai khung là từ chối, còn lại là đứt mạng.
        /// </summary>
        public static ReconnectStepResult Failed(bool stillConnected, CloseCause cause, string? message, bool kicked = false)
        {
            if (kicked && !stillConnected) return Final(message);
            if (stillConnected || cause == CloseCause.Server || cause == CloseCause.Protocol) return Refused(message);
            return Lost(message);
        }
    }

    /// <summary>Ba bước của một lần thử, do app làm (Unity: <c>GameApp</c>).</summary>
    public interface IReconnectSteps
    {
        /// <summary>Mở kết nối mới, bắt tay.</summary>
        Task<ReconnectStepResult> Connect();

        /// <summary>Đăng nhập bằng tài khoản, mật khẩu của phiên (<c>RemoteAuthService.Relogin</c>).</summary>
        Task<ReconnectStepResult> Login();

        /// <summary>Vào game với nhân vật của tài khoản (EnterGame), hiện lại màn bản đồ.</summary>
        Task<ReconnectStepResult> Enter();
    }

    public enum ReconnectEnd
    {
        /// <summary>Đã vào lại game.</summary>
        Entered,

        /// <summary>Server từ chối: về màn Đăng nhập với câu của server.</summary>
        Refused,

        /// <summary>Thử hết <see cref="ReconnectSpec.Window"/> mà vẫn đứt mạng: về màn Đăng nhập.</summary>
        GaveUp,

        /// <summary>Bị huỷ (đăng xuất, đổi chế độ, thoát game) giữa chừng.</summary>
        Cancelled,
    }

    public readonly struct ReconnectResult
    {
        public ReconnectResult(ReconnectEnd end, string? message, int attempts)
        {
            End = end;
            Message = message;
            Attempts = attempts;
        }

        public ReconnectEnd End { get; }

        /// <summary>Câu của server (<see cref="ReconnectEnd.Refused"/>) hay lý do của lần hỏng cuối.</summary>
        public string? Message { get; }

        /// <summary>Số lần thử đã bắt đầu.</summary>
        public int Attempts { get; }
    }

    /// <summary>
    /// Tự nối lại sau khi đứt mạng lúc đang trong game (games/README.md#kết-nối-lại): trong <see cref="ReconnectSpec.Window"/>, mỗi lần
    /// nối → đăng nhập → vào game, cách nhau <see cref="ReconnectSpec.RetryDelay"/>. Bước nào đứt mạng thì thử lại từ đầu; server từ chối
    /// thì dừng ngay, riêng bước vào game thì sau <see cref="ReconnectSpec.EnterRefusals"/> lần liền (<see cref="ReconnectStepOutcome.Final"/> thì ngay). Vào được
    /// rồi rớt tiếp trong <see cref="ReconnectSpec.StableAfter"/> thì lần chạy sau đếm tiếp số lần thử và chờ trước khi thử. Các bước chạy trên luồng gọi
    /// <see cref="Run"/> (Unity: luồng chính).
    /// </summary>
    public sealed class Reconnector
    {
        readonly IReconnectSteps _steps;
        readonly Func<TimeSpan, CancellationToken, Task> _delay;
        readonly Func<TimeSpan> _clock;
        TimeSpan? _enteredAt;

        /// <param name="delay">chờ giữa hai lần thử; null: <see cref="Task.Delay(TimeSpan, CancellationToken)"/>.</param>
        /// <param name="clock">đồng hồ tính <see cref="Window"/> (app đưa giờ app thật sự chạy); null: đồng hồ đơn điệu.</param>
        public Reconnector(IReconnectSteps steps, Func<TimeSpan, CancellationToken, Task>? delay = null, Func<TimeSpan>? clock = null)
        {
            _steps = steps ?? throw new ArgumentNullException(nameof(steps));
            _delay = delay ?? Task.Delay;
            if (clock == null)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                clock = () => watch.Elapsed;
            }
            _clock = clock;
        }

        public TimeSpan Window { get; set; } = ReconnectSpec.Window;
        public TimeSpan RetryDelay { get; set; } = ReconnectSpec.RetryDelay;

        /// <summary>Đang chạy <see cref="Run"/>.</summary>
        public bool Running { get; private set; }

        /// <summary>Lần thử đang chạy hay lần cuối đã chạy (từ 1), 0 khi chưa chạy.</summary>
        public int Attempt { get; private set; }

        /// <summary>Bắt đầu một lần thử (số lần thử, từ 1).</summary>
        public event Action<int>? AttemptStarted;

        public async Task<ReconnectResult> Run(CancellationToken ct = default)
        {
            if (Running) throw new InvalidOperationException("Reconnector.Run is already running");
            Running = true;
            bool unstable = _enteredAt is { } at && _clock() - at < ReconnectSpec.StableAfter;
            int first = unstable ? Attempt + 1 : 1;
            _enteredAt = null;
            Attempt = first - 1;
            string? last = null;
            int enterRefusals = 0;
            try
            {
                TimeSpan until = _clock() + Window;
                for (int i = first; ; i++)
                {
                    if (i > 1)
                    {
                        if (_clock() + RetryDelay > until) return new ReconnectResult(ReconnectEnd.GaveUp, last, Attempt);
                        try
                        {
                            await _delay(RetryDelay, ct);
                        }
                        catch (OperationCanceledException)
                        {
                            return new ReconnectResult(ReconnectEnd.Cancelled, last, Attempt);
                        }
                    }
                    if (ct.IsCancellationRequested) return new ReconnectResult(ReconnectEnd.Cancelled, last, Attempt);
                    Attempt = i;
                    AttemptStarted?.Invoke(i);
                    ReconnectStepResult r;
                    bool entering = false;
                    try
                    {
                        (r, entering) = await Try(ct);
                    }
                    catch (OperationCanceledException)
                    {
                        return new ReconnectResult(ReconnectEnd.Cancelled, last, i);
                    }
                    catch (Exception e)
                    {
                        // Bước nào ném lỗi lạ (không phải từ chối của server) thì coi như đứt mạng, thử lần sau.
                        r = ReconnectStepResult.Lost(e.Message);
                    }
                    if (ct.IsCancellationRequested) return new ReconnectResult(ReconnectEnd.Cancelled, r.Message ?? last, i);
                    switch (r.Outcome)
                    {
                        case ReconnectStepOutcome.Ok:
                            _enteredAt = _clock();
                            return new ReconnectResult(ReconnectEnd.Entered, null, i);
                        case ReconnectStepOutcome.Final:
                            return new ReconnectResult(ReconnectEnd.Refused, r.Message, i);
                        case ReconnectStepOutcome.Refused:
                            if (!entering || ++enterRefusals >= ReconnectSpec.EnterRefusals)
                                return new ReconnectResult(ReconnectEnd.Refused, r.Message, i);
                            last = r.Message ?? last;
                            break;
                        default:
                            enterRefusals = 0;
                            last = r.Message ?? last;
                            break;
                    }
                }
            }
            finally
            {
                Running = false;
            }
        }

        /// <summary>Một lần thử; <c>entering</c>: kết quả là của bước vào game.</summary>
        async Task<(ReconnectStepResult result, bool entering)> Try(CancellationToken ct)
        {
            ReconnectStepResult r = await Step(_steps.Connect(), ct);
            if (r.Outcome != ReconnectStepOutcome.Ok || ct.IsCancellationRequested) return (r, false);
            r = await Step(_steps.Login(), ct);
            if (r.Outcome != ReconnectStepOutcome.Ok || ct.IsCancellationRequested) return (r, false);
            return (await Step(_steps.Enter(), ct), true);
        }

        /// <summary>
        /// Chờ một bước nhưng thôi chờ ngay khi bị huỷ: bước vào game có thể chờ nạp nền tới cả phút, huỷ (đăng xuất) mà vẫn chờ thì
        /// <see cref="Running"/> còn true suốt lúc đó, app bỏ qua mọi lần mất kết nối của phiên mới. Bước bị bỏ lại tự chạy nốt
        /// (các bước tự thấy phiên đã đổi), lỗi của nó không bị bỏ sót thành lỗi không ai xem.
        /// </summary>
        static async Task<ReconnectStepResult> Step(Task<ReconnectStepResult> step, CancellationToken ct)
        {
            if (step.IsCompleted || !ct.CanBeCanceled) return await step;
            var cancelled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (ct.Register(() => cancelled.TrySetResult(true)))
            {
                if (await Task.WhenAny(step, cancelled.Task) != step)
                {
                    _ = step.ContinueWith(t => _ = t.Exception, TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously);
                    throw new OperationCanceledException(ct);
                }
            }
            return await step;
        }
    }
}
