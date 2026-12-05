using Games.Core.Chat;
using Games.Core.Players;
using Games.UI;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.Core.Chat.NoticeTickerSpec;

namespace Games
{
    /// <summary>
    /// Màn giữ thanh tin chạy. Game gốc hiện cả trên bản đồ lẫn trong trận (<c>sqlf</c>); remake chỉ hiện trên bản đồ (chủ game
    /// chọn 05/12): trong trận thanh ẩn, tin chờ tới khi về bản đồ.
    /// </summary>
    public interface INoticeHost
    {
        /// <summary>Gắn thanh vào màn này, trên HUD và dưới cửa sổ / hộp thoại.</summary>
        void HostNotice(RectTransform ticker);
    }

    // docs/app/hud-windows.md#thanh-tin-chạy-comgosqi
    /// <summary>
    /// Thanh tin chạy của cả phiên chơi: nhận tin server (<see cref="RemotePlayers.ServerNotice"/>, kể cả lúc đang đánh), vẽ theo
    /// <see cref="NoticeTicker"/> trên màn bản đồ. Ngoài màn chơi thanh đứng yên, tin đến vẫn vào hàng
    /// đợi như <c>sqi.a(String)</c>; phiên mới thì bỏ hết tin.
    /// </summary>
    public sealed class NoticeTickerOverlay
    {
        readonly ScreenRouter _screens;
        readonly System.Func<RemotePlayers> _players;
        readonly NoticeTicker _ticker;
        RemotePlayers _heard;
        INoticeHost _host;
        RectTransform _root, _clip;
        Image _background;
        Text _prefix, _body;

        public NoticeTickerOverlay(ScreenRouter screens, System.Func<RemotePlayers> players)
        {
            _screens = screens;
            _players = players;
            _ticker = new NoticeTicker(Measure);
        }

        /// <summary>Đứng thời gian (UiMock): khung hình vẫn vẽ, tin không chạy theo giờ thật.</summary>
        public bool Frozen { get; set; }

        /// <summary>Trạng thái thanh (UiMock, chẩn đoán).</summary>
        public NoticeTicker Ticker => _ticker;

        /// <summary>Đưa một tin hệ thống lên thanh như tin server (UiMock, bản Offline).</summary>
        public void Add(string text) => _ticker.Add(NoticeKind.System, text);

        /// <summary>Gọi mỗi khung hình sau các màn.</summary>
        public void Tick(float dt)
        {
            if (Frozen) dt = 0;
            Listen(_players());
            INoticeHost host = _screens.Current as INoticeHost;
            if (host == null)
            {
                // Ngoài bản đồ (trận, sảnh): thanh ẩn và đứng yên, tin vẫn giữ trong hàng đợi. Giữ _host: về lại cùng màn bản đồ
                // thì không gắn lại (gắn lại sẽ đưa thanh lên trên lớp cửa sổ đang mở).
                if (_root != null) _root.gameObject.SetActive(false);
                return;
            }
            if (_root == null) Build();
            if (host != _host || _root.parent == null)
            {
                _host = host;
                host.HostNotice(_root);
            }
            // Màn đang ẩn (đang tải, chuyển màn): đứng yên như act() khi tổ tiên không hiện.
            if (!_root.parent.gameObject.activeInHierarchy) return;
            (int stageW, int stageH) = StageSize.Current();
            bool portrait = StageMode.Portrait;
            (int x, int top, int width) = NoticeTicker.Layout(stageW, false, portrait, portrait ? SafeTop(stageH) : 0);
            _ticker.Tick(dt, NoticeTicker.TextWidth(width));
            Draw(x, top, width);
        }

        void Listen(RemotePlayers players)
        {
            if (players == _heard) return;
            if (_heard != null) _heard.ServerNotice -= OnNotice;
            // Phiên mới (đăng nhập lại): bỏ tin của phiên cũ. [Đoán] gốc bỏ qua com.f.sqa.v(), chưa rõ ai gọi.
            _ticker.Reset();
            _heard = players;
            if (_heard != null) _heard.ServerNotice += OnNotice;
        }

        void OnNotice(ChatMessage m)
        {
            _ticker.Add(NoticeKind.System, m.Text); // sqi.a(String): luôn vào hàng đợi, hiện khi về bản đồ
        }

        void Build()
        {
            _root = UiKit.Node("NoticeTicker", null);
            _background = UiKit.Nine(_root, "Background", "ui/x1/notice_bg", new Vector4(Spec.SliceLeft, Spec.SliceRight, 0, 0),
                0, 0, Spec.MaxWidth, Spec.Height);
            _clip = UiKit.Node(_root, "Text", Spec.TextInset, 0, Spec.MaxWidth - 2 * Spec.TextInset, Spec.Height);
            _clip.gameObject.AddComponent<RectMask2D>();
            _prefix = Line("Prefix");
            _body = Line("Body");
            _root.gameObject.SetActive(false);
        }

        // Phông chelthmsd14: chelthm 14 có bóng đen 75 % lệch (2, 2) (docs/app/code-sources.md, LabelSpec.ShadowColor).
        Text Line(string name)
        {
            Text t = UiKit.Txt(_clip, name, "", TextStyle.Heading(HudFontSpec.Size14, Color.white), 0, 0, Spec.MaxWidth, Spec.Height);
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            Shadow shadow = t.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0, 0, 0, 0.75f);
            shadow.effectDistance = new Vector2(2, -2) * HudStageSpec.Scale;
            return t;
        }

        void Draw(int x, int top, int width)
        {
            bool shown = _ticker.Current != null || _ticker.BackgroundAlpha > 0;
            _root.gameObject.SetActive(shown);
            if (!shown) return;
            UiKit.Put(_root, Edge.TL, x, top, width, Spec.Height);
            UiKit.Box(_background.rectTransform, 0, 0, width, Spec.Height);
            _background.color = new Color(1, 1, 1, _ticker.BackgroundAlpha);
            UiKit.Box(_clip, Spec.TextInset, 0, NoticeTicker.TextWidth(width), Spec.Height);
            NoticeLine line = _ticker.Current;
            _prefix.enabled = _body.enabled = line != null && _ticker.TextAlpha > 0;
            if (!_body.enabled) return;
            (uint prefixRgb, uint bodyRgb) = Spec.Colors[line.Kind];
            float left = -_ticker.Offset;
            Show(_prefix, line.Prefix, prefixRgb, left, line.PrefixWidth);
            Show(_body, line.Body, bodyRgb, left + line.PrefixWidth, line.BodyWidth);
        }

        void Show(Text t, string text, uint rgb, float x, int width)
        {
            t.text = text;
            t.color = UiColor.Of(rgb, _ticker.TextAlpha);
            UiKit.Box(t.rectTransform, x, 0, width + Spec.TextInset, Spec.Height);
        }

        int Measure(string s)
        {
            if (_body == null) return 0;
            TextGenerationSettings settings = _body.GetGenerationSettings(Vector2.zero);
            float canvas = _body.cachedTextGeneratorForLayout.GetPreferredWidth(s, settings) / _body.pixelsPerUnit;
            return (int)(canvas / HudStageSpec.Scale);
        }

        // Vùng game đã chừa tai thỏ (StageSize.Insets, SafeAreaFit) thì không chừa lần nữa.
        static int SafeTop(int stageH) =>
            Screen.height > 0 && StageSize.Insets() == null
                ? (int)System.Math.Floor((Screen.height - Screen.safeArea.yMax) * stageH / Screen.height + 0.5) // Java Math.round (squ.d)
                : 0;
    }
}
