using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Games.Core.Net;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Tự nối lại (games/README.md#kết-nối-lại): khi nào nối lại, thử lại, bỏ cuộc, server từ chối, huỷ.</summary>
    public class ReconnectorTests
    {
        static readonly ReconnectContext InGame = new ReconnectContext(online: true, inGame: true, canRelogin: true, reconnecting: false);

        [Test]
        public void Only_a_transport_drop_reconnects()
        {
            Assert.IsTrue(ReconnectPolicy.ShouldReconnect(CloseCause.Transport, InGame), "đứt mạng, hết giờ chờ của server, gói giữ kết nối không trả lời");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Server, InGame), "Kicked/Error: vào game nơi khác, khoá tài khoản, quản trị viên");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Client, InGame), "đăng xuất, đổi chế độ");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Protocol, InGame), "gói sai khung");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.None, InGame));
        }

        [Test]
        public void No_reconnect_offline_outside_the_game_without_credentials_or_while_reconnecting()
        {
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Transport, new ReconnectContext(false, true, true, false)), "Offline");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Transport, new ReconnectContext(true, false, true, false)), "màn Đăng nhập, Tạo nhân vật");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Transport, new ReconnectContext(true, true, false, false)), "không còn mật khẩu của phiên");
            Assert.IsFalse(ReconnectPolicy.ShouldReconnect(CloseCause.Transport, new ReconnectContext(true, true, true, true)), "đang thử");
        }

        [Test]
        public void A_failed_step_is_a_refusal_when_the_server_answered()
        {
            Assert.AreEqual(ReconnectStepOutcome.Refused, ReconnectStepResult.Failed(true, CloseCause.None, "Sai mật khẩu").Outcome,
                "kết nối còn mở: server trả lời không");
            Assert.AreEqual(ReconnectStepOutcome.Refused, ReconnectStepResult.Failed(false, CloseCause.Server, "Server đầy").Outcome);
            Assert.AreEqual(ReconnectStepOutcome.Refused, ReconnectStepResult.Failed(false, CloseCause.Protocol, "gói sai").Outcome);
            Assert.AreEqual(ReconnectStepOutcome.Lost, ReconnectStepResult.Failed(false, CloseCause.Transport, "đứt").Outcome);
            Assert.AreEqual(ReconnectStepOutcome.Lost, ReconnectStepResult.Failed(false, CloseCause.Client, "hết giờ").Outcome);
            Assert.AreEqual(ReconnectStepOutcome.Final, ReconnectStepResult.Failed(false, CloseCause.Server, "Vào game ở nơi khác", true).Outcome, "bị đẩy ra");
            Assert.AreEqual("Server đầy", ReconnectStepResult.Failed(false, CloseCause.Server, "Server đầy").Message);
        }

        /// <summary>Các bước theo kịch bản: mỗi lần gọi lấy kết quả kế tiếp của bước đó (hết thì Ok).</summary>
        sealed class ScriptedSteps : IReconnectSteps
        {
            public readonly Queue<ReconnectStepResult> ConnectResults = new Queue<ReconnectStepResult>();
            public readonly Queue<ReconnectStepResult> LoginResults = new Queue<ReconnectStepResult>();
            public readonly Queue<ReconnectStepResult> EnterResults = new Queue<ReconnectStepResult>();
            public readonly List<string> Calls = new List<string>();
            public Action OnLogin;

            static Task<ReconnectStepResult> Next(Queue<ReconnectStepResult> q) =>
                Task.FromResult(q.Count > 0 ? q.Dequeue() : ReconnectStepResult.Ok);

            public Task<ReconnectStepResult> Connect()
            {
                Calls.Add("connect");
                return Next(ConnectResults);
            }

            public Task<ReconnectStepResult> Login()
            {
                Calls.Add("login");
                OnLogin?.Invoke();
                return Next(LoginResults);
            }

            public Task<ReconnectStepResult> Enter()
            {
                Calls.Add("enter");
                return Next(EnterResults);
            }
        }

        sealed class FakeDelay
        {
            public readonly List<TimeSpan> Waits = new List<TimeSpan>();
            public TimeSpan Now;

            public TimeSpan Clock() => Now;

            public Task Wait(TimeSpan t, CancellationToken ct)
            {
                Waits.Add(t);
                Now += t;
                ct.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            }
        }

        static ReconnectResult Run(Reconnector r, CancellationToken ct = default) => r.Run(ct).GetAwaiter().GetResult();

        [Test]
        public void First_attempt_connects_logs_in_and_enters_without_waiting()
        {
            var steps = new ScriptedSteps();
            var delay = new FakeDelay();
            var attempts = new List<int>();
            var r = new Reconnector(steps, delay.Wait);
            r.AttemptStarted += attempts.Add;
            ReconnectResult result = Run(r);
            Assert.AreEqual(ReconnectEnd.Entered, result.End);
            Assert.AreEqual(1, result.Attempts);
            CollectionAssert.AreEqual(new[] { "connect", "login", "enter" }, steps.Calls);
            CollectionAssert.AreEqual(new[] { 1 }, attempts);
            Assert.IsEmpty(delay.Waits, "lần đầu thử ngay");
            Assert.IsFalse(r.Running);
        }

        [Test]
        public void A_lost_step_retries_from_connect_after_the_delay()
        {
            var steps = new ScriptedSteps();
            steps.ConnectResults.Enqueue(ReconnectStepResult.Lost("không nối được"));
            steps.EnterResults.Enqueue(ReconnectStepResult.Lost("đứt lúc vào game"));
            var delay = new FakeDelay();
            ReconnectResult result = Run(new Reconnector(steps, delay.Wait));
            Assert.AreEqual(ReconnectEnd.Entered, result.End);
            Assert.AreEqual(3, result.Attempts);
            CollectionAssert.AreEqual(new[] { "connect", "connect", "login", "enter", "connect", "login", "enter" }, steps.Calls);
            CollectionAssert.AreEqual(new[] { ReconnectSpec.RetryDelay, ReconnectSpec.RetryDelay }, delay.Waits);
        }

        [Test]
        public void Keeps_trying_for_the_whole_window_then_gives_up_with_the_last_reason()
        {
            var steps = new ScriptedSteps();
            for (int i = 1; i <= 500; i++) steps.ConnectResults.Enqueue(ReconnectStepResult.Lost("lần " + i));
            var delay = new FakeDelay { Now = TimeSpan.FromHours(2) };
            ReconnectResult result = Run(new Reconnector(steps, delay.Wait, delay.Clock));
            int attempts = (int)(ReconnectSpec.Window.TotalSeconds / ReconnectSpec.RetryDelay.TotalSeconds) + 1;
            Assert.AreEqual(ReconnectEnd.GaveUp, result.End);
            Assert.AreEqual(attempts, result.Attempts);
            Assert.AreEqual("lần " + attempts, result.Message);
            Assert.AreEqual(attempts, steps.Calls.Count, "không đăng nhập khi chưa nối được");
            Assert.AreEqual(TimeSpan.FromHours(2) + ReconnectSpec.Window, delay.Now, "mất mạng 5 phút vẫn còn thử");
        }

        // Kết nối cũ của nhân vật chưa lưu xong ("Nhân vật đang thoát ở nơi khác"), lỗi database: lần sau thường vào được.
        [Test]
        public void A_refusal_when_entering_is_tried_again_a_few_times()
        {
            var steps = new ScriptedSteps();
            steps.EnterResults.Enqueue(ReconnectStepResult.Refused("Nhân vật đang thoát"));
            ReconnectResult result = Run(new Reconnector(steps, new FakeDelay().Wait));
            Assert.AreEqual((ReconnectEnd.Entered, 2), (result.End, result.Attempts));

            steps = new ScriptedSteps();
            for (int i = 0; i < 10; i++) steps.EnterResults.Enqueue(ReconnectStepResult.Refused("Nhân vật đang thoát"));
            result = Run(new Reconnector(steps, new FakeDelay().Wait));
            Assert.AreEqual((ReconnectEnd.Refused, ReconnectSpec.EnterRefusals), (result.End, result.Attempts));
            Assert.AreEqual("Nhân vật đang thoát", result.Message);
        }

        // Máy khác đăng nhập đúng lúc đang vào lại: thử nữa là đẩy máy đó ra.
        [Test]
        public void Being_kicked_while_entering_stops_at_once()
        {
            var steps = new ScriptedSteps();
            steps.EnterResults.Enqueue(ReconnectStepResult.Final("Tài khoản vừa vào game ở nơi khác"));
            var delay = new FakeDelay();
            ReconnectResult result = Run(new Reconnector(steps, delay.Wait));
            Assert.AreEqual((ReconnectEnd.Refused, 1), (result.End, result.Attempts));
            Assert.AreEqual("Tài khoản vừa vào game ở nơi khác", result.Message);
            Assert.IsEmpty(delay.Waits);
        }

        [Test]
        public void Dropping_right_after_entering_waits_and_keeps_counting()
        {
            var steps = new ScriptedSteps();
            var delay = new FakeDelay();
            var attempts = new List<int>();
            var r = new Reconnector(steps, delay.Wait, delay.Clock);
            r.AttemptStarted += attempts.Add;
            Assert.AreEqual((ReconnectEnd.Entered, 1), (Run(r).End, r.Attempt));
            Assert.IsEmpty(delay.Waits);

            // Vào được rồi rớt ngay, hai lần liền: chờ rồi mới thử, số lần đếm tiếp nên hộp chờ có nút về màn Đăng nhập.
            delay.Now += TimeSpan.FromSeconds(1);
            Assert.AreEqual(ReconnectEnd.Entered, Run(r).End);
            delay.Now += TimeSpan.FromSeconds(1);
            Assert.AreEqual(ReconnectEnd.Entered, Run(r).End);
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, attempts);
            CollectionAssert.AreEqual(new[] { ReconnectSpec.RetryDelay, ReconnectSpec.RetryDelay }, delay.Waits);

            // Chơi yên một lúc rồi mới rớt: như lần đầu, thử ngay.
            delay.Now += ReconnectSpec.StableAfter;
            Assert.AreEqual((ReconnectEnd.Entered, 1), (Run(r).End, r.Attempt));
            Assert.AreEqual(2, delay.Waits.Count);
        }

        [Test]
        public void A_server_refusal_stops_at_once()
        {
            var steps = new ScriptedSteps();
            steps.LoginResults.Enqueue(ReconnectStepResult.Refused("Sai mật khẩu"));
            var delay = new FakeDelay();
            ReconnectResult result = Run(new Reconnector(steps, delay.Wait));
            Assert.AreEqual(ReconnectEnd.Refused, result.End);
            Assert.AreEqual("Sai mật khẩu", result.Message);
            CollectionAssert.AreEqual(new[] { "connect", "login" }, steps.Calls, "không vào game, không thử lại");
            Assert.IsEmpty(delay.Waits);
        }

        [Test]
        public void An_unexpected_exception_counts_as_lost()
        {
            var steps = new ScriptedSteps();
            int logins = 0;
            steps.OnLogin = () =>
            {
                if (logins++ == 0) throw new InvalidOperationException("lạ");
            };
            ReconnectResult result = Run(new Reconnector(steps, new FakeDelay().Wait));
            Assert.AreEqual(ReconnectEnd.Entered, result.End);
            Assert.AreEqual(2, result.Attempts);
        }

        [Test]
        public void Cancelling_stops_before_the_next_attempt()
        {
            var steps = new ScriptedSteps();
            steps.ConnectResults.Enqueue(ReconnectStepResult.Lost("đứt"));
            var cts = new CancellationTokenSource();
            var r = new Reconnector(steps, (t, ct) =>
            {
                cts.Cancel();
                ct.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            });
            ReconnectResult result = Run(r, cts.Token);
            Assert.AreEqual(ReconnectEnd.Cancelled, result.End);
            CollectionAssert.AreEqual(new[] { "connect" }, steps.Calls);
            Assert.IsFalse(r.Running);
        }

        [Test]
        public void Cancelled_during_a_step_does_not_go_on()
        {
            var steps = new ScriptedSteps();
            var cts = new CancellationTokenSource();
            steps.OnLogin = cts.Cancel;
            ReconnectResult result = Run(new Reconnector(steps, new FakeDelay().Wait), cts.Token);
            Assert.AreEqual(ReconnectEnd.Cancelled, result.End);
            CollectionAssert.AreEqual(new[] { "connect", "login" }, steps.Calls, "đăng xuất giữa chừng: không vào game");
        }

        /// <summary>Bước vào game chờ tới khi test cho xong (như chờ nạp nền bộ ảnh).</summary>
        sealed class WaitingEnterSteps : IReconnectSteps
        {
            public readonly TaskCompletionSource<ReconnectStepResult> EnterDone = new TaskCompletionSource<ReconnectStepResult>();
            public readonly ManualResetEventSlim Entering = new ManualResetEventSlim();

            public Task<ReconnectStepResult> Connect() => Task.FromResult(ReconnectStepResult.Ok);

            public Task<ReconnectStepResult> Login() => Task.FromResult(ReconnectStepResult.Ok);

            public Task<ReconnectStepResult> Enter()
            {
                Entering.Set();
                return EnterDone.Task;
            }
        }

        [Test]
        public void Cancelling_while_a_step_waits_ends_the_run_at_once()
        {
            var steps = new WaitingEnterSteps();
            var r = new Reconnector(steps, new FakeDelay().Wait);
            var cts = new CancellationTokenSource();
            // Chạy ngoài SynchronizationContext của Unity: test chờ chặn luồng chính.
            Task<ReconnectResult> run = Task.Run(() => r.Run(cts.Token));
            Assert.IsTrue(steps.Entering.Wait(TimeSpan.FromSeconds(5)));
            Assert.IsTrue(r.Running);
            cts.Cancel();
            Assert.IsTrue(run.Wait(TimeSpan.FromSeconds(5)), "không chờ bước vào game xong");
            Assert.AreEqual(ReconnectEnd.Cancelled, run.Result.End);
            Assert.IsFalse(r.Running, "đăng xuất rồi đăng nhập lại: lần mất kết nối sau vẫn được xử lý");
            steps.EnterDone.SetResult(ReconnectStepResult.Ok);
        }
    }
}
