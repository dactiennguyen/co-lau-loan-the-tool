using System;
using System.Collections.Generic;

namespace Games.Core.Chat
{
    /// <summary>Loại tin của thanh tin chạy (<c>com.g.o.sqb</c>); game 1.1.2 không dùng hai loại Sứ quân.</summary>
    public enum NoticeKind
    {
        /// <summary>Tin của server (s2c/45).</summary>
        System,
        World,
        Private,
        Arena,
    }

    /// <summary>Bước của một tin trên thanh (<c>sqp</c>).</summary>
    public enum NoticePhase
    {
        FadeIn,
        Hold,
        Scroll,
        HoldTail,
        FadeOut,
    }

    public sealed class NoticeLine
    {
        public NoticeKind Kind;
        public string Prefix = "", Body = "";
        /// <summary>Rộng chữ (số nguyên) đo lúc tin lên thanh.</summary>
        public int PrefixWidth, BodyWidth;
    }

    /// <summary>
    /// Thanh tin chạy trên cùng màn chơi (<c>com.g.o.sqi</c>): hai hàng đợi (tin hệ thống, Đấu Trường trước tin thế giới, tin
    /// riêng), mỗi tin hiện mờ dần vào, giữ, chữ dài thì chạy sang trái rồi giữ ở cuối, mờ dần ra; tin sau lên ngay khung đó.
    /// Nền hiện theo có tin hay không. Số đo: <see cref="NoticeTickerSpec"/>; docs/app/hud-windows.md#thanh-tin-chạy-comgosqi.
    /// </summary>
    public sealed class NoticeTicker
    {
        readonly Func<string, int> _measure;
        readonly List<NoticeLine> _priority = new List<NoticeLine>(), _normal = new List<NoticeLine>();
        float _time, _frozenOffset;
        int _overflow;

        /// <param name="measure">rộng một chuỗi theo phông của thanh (đơn vị sân khấu, số nguyên).</param>
        public NoticeTicker(Func<string, int> measure) => _measure = measure;

        public NoticeLine? Current { get; private set; }
        public NoticePhase Phase { get; private set; }
        /// <summary>Độ đậm của nền 0–1.</summary>
        public float BackgroundAlpha { get; private set; }
        /// <summary>Số tin đang chờ.</summary>
        public int Waiting => _priority.Count + _normal.Count;

        /// <summary>Độ đậm của chữ 0–1.</summary>
        public float TextAlpha => Current == null ? 0 : Phase switch
        {
            NoticePhase.FadeIn => Math.Min(1, _time / NoticeTickerSpec.FadeInSeconds),
            NoticePhase.FadeOut => Math.Max(0, Math.Min(1, 1 - _time / NoticeTickerSpec.FadeOutSeconds)),
            _ => 1,
        };

        /// <summary>Chữ đã chạy sang trái bao nhiêu.</summary>
        public float Offset => Current == null ? 0 : Phase switch
        {
            NoticePhase.Scroll => Math.Min(_overflow, _time * NoticeTickerSpec.ScrollPerSecond),
            NoticePhase.HoldTail => _overflow,
            NoticePhase.FadeOut => _frozenOffset,
            _ => 0,
        };

        /// <summary>CR, LF, TAB thành dấu cách rồi bỏ mọi ký tự ≤ U+0020 ở hai đầu như Java <c>trim()</c> (<c>sqa.d</c>).</summary>
        public static string Clean(string? s)
        {
            string t = (s ?? "").Replace("\r\n", " ").Replace('\r', ' ').Replace('\n', ' ').Replace('\t', ' ');
            int a = 0, b = t.Length;
            while (a < b && t[a] <= ' ') a++;
            while (b > a && t[b - 1] <= ' ') b--;
            return t.Substring(a, b - a);
        }

        /// <summary>Đưa một tin vào hàng đợi; thân trống thì bỏ. Không bỏ tin trùng.</summary>
        public bool Add(NoticeKind kind, string? body, string prefix = "")
        {
            string text = Clean(body);
            if (text.Length == 0) return false;
            List<NoticeLine> queue = kind == NoticeKind.System || kind == NoticeKind.Arena ? _priority : _normal;
            queue.Add(new NoticeLine { Kind = kind, Prefix = prefix, Body = text });
            if (queue.Count > NoticeTickerSpec.QueueMax) queue.RemoveAt(0);
            return true;
        }

        /// <summary>Bỏ hết tin, nền tắt ngay (<c>sqi.reset</c>).</summary>
        public void Reset()
        {
            _priority.Clear();
            _normal.Clear();
            Current = null;
            _time = _frozenOffset = 0;
            _overflow = 0;
            BackgroundAlpha = 0;
        }

        /// <param name="textWidth">rộng vùng chữ của thanh (w − 112).</param>
        public void Tick(float dt, int textWidth)
        {
            if (Current == null) Next(textWidth);
            if (Current != null)
            {
                _time += dt;
                if (Advance()) Next(textWidth);
            }
            float step = dt / NoticeTickerSpec.BackgroundFadeSeconds;
            BackgroundAlpha = Current != null ? Math.Min(1, BackgroundAlpha + step) : Math.Max(0, BackgroundAlpha - step);
        }

        /// <summary>Qua các bước đã hết giờ, giữ phần dư sang bước sau. true khi tin xong.</summary>
        bool Advance()
        {
            while (_time >= Duration(Phase))
            {
                _time -= Duration(Phase);
                switch (Phase)
                {
                    case NoticePhase.FadeIn:
                        Phase = NoticePhase.Hold;
                        break;
                    case NoticePhase.Hold:
                        Phase = _overflow > 0 ? NoticePhase.Scroll : NoticePhase.FadeOut;
                        _frozenOffset = 0;
                        break;
                    case NoticePhase.Scroll:
                        Phase = NoticePhase.HoldTail;
                        break;
                    case NoticePhase.HoldTail:
                        Phase = NoticePhase.FadeOut;
                        _frozenOffset = _overflow;
                        break;
                    default:
                        return true;
                }
            }
            return false;
        }

        float Duration(NoticePhase p) => p switch
        {
            NoticePhase.FadeIn => NoticeTickerSpec.FadeInSeconds,
            NoticePhase.Hold => _overflow > 0 ? NoticeTickerSpec.HoldScrollSeconds
                : Waiting > 0 ? NoticeTickerSpec.HoldQueuedSeconds : NoticeTickerSpec.HoldSeconds,
            NoticePhase.Scroll => _overflow / NoticeTickerSpec.ScrollPerSecond,
            NoticePhase.HoldTail => NoticeTickerSpec.HoldTailSeconds,
            _ => NoticeTickerSpec.FadeOutSeconds,
        };

        /// <summary>
        /// Tin kế: hàng ưu tiên trước; xong tin trước thì tin sau bắt đầu từ 0 ngay khung đó. Độ tràn tính một lần lúc tin lên
        /// thanh (<c>sqg.a(F)</c> → <c>sqp.a(FFZ)</c>); thanh đổi rộng giữa chừng không đổi nó.
        /// </summary>
        void Next(int textWidth)
        {
            List<NoticeLine> queue = _priority.Count > 0 ? _priority : _normal;
            if (queue.Count == 0)
            {
                Current = null;
                return;
            }
            NoticeLine line = queue[0];
            queue.RemoveAt(0);
            line.PrefixWidth = line.Prefix.Length > 0 ? _measure(line.Prefix) : 0;
            line.BodyWidth = _measure(line.Body);
            _overflow = Math.Max(0, line.PrefixWidth + line.BodyWidth - textWidth);
            Current = line;
            Phase = NoticePhase.FadeIn;
            _time = _frozenOffset = 0;
        }

        /// <summary>Chỗ của thanh trên stage (đơn vị sân khấu, y tính từ mép trên): <c>sqi.d</c> → <c>sqc.a(IZZI)</c>.</summary>
        /// <param name="safeTop">lề an toàn phía trên (chỉ màn dọc).</param>
        public static (int x, int top, int width) Layout(int stageWidth, bool battle, bool portrait, int safeTop)
        {
            int w = stageWidth;
            if (portrait)
            {
                int pw = Math.Min(NoticeTickerSpec.MaxWidth, w - NoticeTickerSpec.Portrait.SideRoom);
                int px = Math.Max(NoticeTickerSpec.Portrait.MinX, (w - pw) / 2);
                return (px, (battle ? NoticeTickerSpec.Portrait.BattleTop : NoticeTickerSpec.Portrait.MapTop) + safeTop, pw);
            }
            if (battle)
            {
                int bw = Math.Max(0, Math.Min(NoticeTickerSpec.MaxWidth, w - NoticeTickerSpec.Landscape.BattleSideRoom));
                int bx = Math.Max(NoticeTickerSpec.Landscape.BattleMinX, Math.Min((w - bw) / 2, w - bw - NoticeTickerSpec.Landscape.BattleRightMargin));
                return (bx, NoticeTickerSpec.Landscape.BattleTop, bw);
            }
            int mw = Math.Max(0, Math.Min(NoticeTickerSpec.MaxWidth, w - NoticeTickerSpec.Landscape.MapSideRoom));
            return (NoticeTickerSpec.Landscape.MapX, NoticeTickerSpec.Landscape.MapTop, mw);
        }

        /// <summary>Rộng vùng chữ của thanh rộng <paramref name="width"/>.</summary>
        public static int TextWidth(int width) => Math.Max(0, width - 2 * NoticeTickerSpec.TextInset);
    }
}
