using System;
using System.Collections.Generic;
using Games.Core.Arena;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudArenaMatchesSpec;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Cửa sổ "Trận đang diễn ra" của Lôi Đài Quan (<c>com.g.m.sqa</c>; game-server/docs/rules/arena.md#xem-trận). Server mở (WatchList
    /// có cờ mở) sau dòng "Danh sách trận đấu"; trận mới, số người xem, trận hết tới bằng WatchMatch; Làm mới gửi WatchList 0; đóng gửi
    /// WatchList 1; chạm một dòng gửi WatchStart (trận tới bằng WatchStart qua <c>RemoteBattleSession</c>). Giây đã đánh client tự đếm.
    /// Như hộp Khiêu chiến, nằm trên lớp phủ của HUD.
    /// </summary>
    sealed class ArenaMatches : HudWindowBase
    {
        readonly ArenaMatchList _list = new ArenaMatchList();
        GameObject _go;
        RectTransform _content;
        float _viewW, _viewH;
        readonly List<Text> _clocks = new List<Text>();

        public ArenaMatches(HudWindows host) : base(host) { }

        internal bool IsOpen => _go != null;
        /// <summary>Các trận đang hiện (test, mock).</summary>
        internal ArenaMatchList List => _list;
        /// <summary>Các dòng đang vẽ (test, mock).</summary>
        internal RectTransform Content => _content;

        /// <summary>Giờ (ms) để đếm giây đã đánh; test đặt giờ giả.</summary>
        internal Func<long> NowMs = () => (long)(GameClock.UnscaledTimeAsDouble * 1000);

        /// <summary>WatchList tới: <paramref name="open"/> thì mở (hay vẽ lại) cửa sổ; trả lời Làm mới chỉ vẽ lại khi đang mở.</summary>
        internal void Listed(bool open, IReadOnlyList<ArenaMatch> rows)
        {
            if (!open && _go == null) return;
            _list.Set(rows, NowMs());
            if (_go == null) Build();
            else Rows();
        }

        /// <summary>WatchMatch loại 0: trận mới hay vừa đổi số người xem.</summary>
        internal void Changed(ArenaMatch m)
        {
            if (_go == null || m == null) return;
            _list.Put(m, NowMs());
            Rows();
        }

        /// <summary>WatchMatch loại 1: trận đã hết.</summary>
        internal void Removed(ulong id)
        {
            if (_go == null || !_list.Remove(id)) return;
            Rows();
        }

        /// <summary>Đóng cửa sổ (nút X, bắt đầu xem, màn thế giới ẩn): báo server thôi gửi WatchMatch (WatchList 1).</summary>
        internal void CloseList()
        {
            if (_go == null) return;
            GameObject go = _go;
            Forget();
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
            Hud.ArenaWatch?.Close();
        }

        /// <summary>Cửa sổ bị huỷ từ ngoài (HUD dựng lại, cảnh đổi) mà chưa đóng: vẫn báo server thôi gửi.</summary>
        void Gone(GameObject go)
        {
            if (!ReferenceEquals(_go, go)) return;
            Forget();
            Hud.ArenaWatch?.Close();
        }

        void Forget()
        {
            _go = null;
            _content = null;
            _clocks.Clear();
        }

        void Build()
        {
            Image block = UiKit.Image("Arena Matches", UiKit.Overlay(Host.HudRoot), new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            _go = block.gameObject;
            _go.AddComponent<UiModal>();
            float w = Spec.WidthFor(StageMode.Portrait, StageSize.Current().w);
            float listH = StageMode.Portrait ? Spec.ListHPortrait : Spec.ListH;
            float footerY = Spec.ListTop + listH + Spec.FooterTop;
            float h = footerY + Spec.FooterH + Spec.Spacer;
            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(w, h);
            BagDialog.Shell(block.transform, Spec.Title, box, CloseList);
            // Nội dung đặt trong một nút trùng ô nội dung của khung (neo giữa như khung), toạ độ con tính từ góc trên trái ô.
            RectTransform pane = UiKit.Node(block.transform, "Pane", box.Pane, Edge.C);
            var panel = new Rect(Spec.PanelInset, Spec.ListTop + Spec.PanelInset, w - Spec.PanelInset * 2, listH - Spec.PanelInset * 2);
            Panel(pane, "List Panel", panel);
            (_viewW, _viewH) = (panel.width, panel.height);
            _content = HudChrome.Scroll(pane, "List", panel, out ScrollRect _);
            UiKit.Txt(pane, "Hint", Spec.Hint, TextStyle.Heading(Spec.HintFont, Ink, TextAnchor.MiddleLeft), Spec.HintLeft, footerY,
                w - Spec.HintLeft - Spec.ButtonW - Spec.ButtonRight, Spec.FooterH);
            SkinBtn(pane, Spec.Refresh, HudFrameSpec.Button.Blue, w - Spec.ButtonRight - Spec.ButtonW, footerY + (Spec.FooterH - Spec.ButtonH) / 2, Spec.ButtonW,
                Spec.ButtonH, () => Hud.ArenaWatch?.Refresh(), Spec.ButtonFont);
            GameObject built = _go;
            _go.AddComponent<ArenaMatchClock>().Begin(Tick, () => Gone(built));
            Rows();
        }

        /// <summary>Vẽ lại các dòng (hay chữ trống) từ <see cref="_list"/>.</summary>
        void Rows()
        {
            if (_content == null) return;
            _content.ClearChildren(detach: true, immediateOutsidePlay: true);
            _clocks.Clear();
            float viewW = _viewW, viewH = _viewH;
            if (_list.Count == 0)
            {
                Empty(viewW, viewH);
                ContentHeight(_content, viewH);
                return;
            }
            long now = NowMs();
            float x = Mathf.Floor((viewW - Spec.RowW) / 2), y = Spec.RowTop;
            for (int i = 0; i < _list.Count; i++, y += Spec.RowH + Spec.RowGap) Row(_list[i], _list.Seconds(i, now), x, y);
            ContentHeight(_content, Mathf.Max(viewH, y - Spec.RowGap + Spec.RowTop));
        }

        void Empty(float viewW, float viewH)
        {
            float textH = Spec.EmptyFont + 4;
            float top = Mathf.Floor((viewH - textH - Spec.EmptyGap - Spec.EmptyH) / 2);
            var gray = new Color(Spec.EmptyGray, Spec.EmptyGray, Spec.EmptyGray, 1);
            UiKit.Txt(_content, "Empty", Spec.Empty, TextStyle.Body(Spec.EmptyFont, gray, TextAnchor.MiddleCenter), 0, top, viewW, textH);
            UiKit.Img(_content, "Empty Art", Spec.EmptyArt, Mathf.Floor((viewW - Spec.EmptyW) / 2), top + textH + Spec.EmptyGap, Spec.EmptyW, Spec.EmptyH);
        }

        void Row(ArenaMatch m, long seconds, float x, float y)
        {
            Image card = Card(_content, "Match " + m.Id, HudCommonSpec.RowCard, x, y, Spec.RowW, Spec.RowH);
            Transform row = card.transform;
            float mid = (Spec.RowH - Spec.Row.KindSize) / 2;
            string kind = Spec.Row.KindOf(m.Ranked, m.Bracket);
            if (kind != null) UiKit.Img(row, "Kind", kind, Spec.Row.KindX, mid, Spec.Row.KindSize, Spec.Row.KindSize);
            if (m.NoSkills) UiKit.Img(row, "No Skills", Spec.Row.NoSkills, Spec.Row.NoSkillsX, Spec.Row.NoSkillsY, Spec.Row.NoSkillsSize, Spec.Row.NoSkillsSize);
            Side(row, "A", m.AName, m.ALevel, Spec.Row.AX);
            float vs = (Spec.RowH - Spec.Row.VersusSize) / 2;
            UiKit.Img(row, "Versus", Spec.Row.Versus, Spec.Row.VersusX, vs, Spec.Row.VersusSize, Spec.Row.VersusSize);
            Side(row, "B", m.BName, m.BLevel, Spec.Row.BX);
            float markY = (Spec.RowH - Spec.Row.MarkSize) / 2;
            UiKit.Img(row, "View", Spec.Row.View, Spec.Row.ViewX, markY, Spec.Row.MarkSize, Spec.Row.MarkSize);
            UiKit.Txt(row, "Viewers", m.Viewers.ToString(System.Globalization.CultureInfo.InvariantCulture), TextStyle.Body(Spec.Row.CountFont, Ink, TextAnchor.MiddleLeft),
                Spec.Row.ViewX + Spec.Row.MarkSize + Spec.Row.MarkGap, markY, Spec.Row.CountW, Spec.Row.MarkSize);
            UiKit.Img(row, "Time", Spec.Row.Time, Spec.Row.TimeX, markY, Spec.Row.MarkSize, Spec.Row.MarkSize);
            _clocks.Add(UiKit.Txt(row, "Clock", ArenaMatchList.Clock(seconds), TextStyle.Body(Spec.Row.CountFont, Ink, TextAnchor.MiddleLeft),
                Spec.Row.TimeX + Spec.Row.MarkSize + Spec.Row.MarkGap, markY, Spec.Row.CountW + 24, Spec.Row.MarkSize));
            ulong id = m.Id;
            UiKit.Click(card, () => Watch(id)).transition = Selectable.Transition.None;
        }

        static void Side(Transform row, string tag, string name, int level, float x)
        {
            Text n = UiKit.Txt(row, "Name " + tag, name ?? "", TextStyle.Heading(Spec.Row.NameFont, Ink, TextAnchor.MiddleLeft), x, Spec.Row.NameY, Spec.Row.NameW,
                Spec.Row.LineH);
            Fit(n, Spec.Row.NameW);
            UiKit.Txt(row, "Level " + tag, L.F(Spec.LevelKey, ("level", level)), TextStyle.Body(Spec.Row.LevelFont, UiColor.Of(Spec.Row.LevelInk), TextAnchor.MiddleLeft),
                x, Spec.Row.LevelY, Spec.Row.NameW, Spec.Row.LineH);
        }

        /// <summary>Tên dài hơn ô thì cắt và thêm "..." (ảnh DT1: "ThanhLong...").</summary>
        static void Fit(Text t, float w)
        {
            string s = t.text;
            if (TextWidth(t) <= w) return;
            while (s.Length > 1)
            {
                s = s.Substring(0, s.Length - 1);
                t.text = s + "...";
                if (TextWidth(t) <= w) return;
            }
        }

        void Watch(ulong id)
        {
            IArenaWatch service = Hud.ArenaWatch;
            if (service == null || !service.Watch(id)) UiKit.Toast(Host.HudRoot, WorldHud.NotConnected);
        }

        /// <summary>Mỗi giây: đếm tiếp giờ đã đánh của các dòng.</summary>
        void Tick()
        {
            long now = NowMs();
            for (int i = 0; i < _clocks.Count && i < _list.Count; i++)
                if (_clocks[i] != null)
                    _clocks[i].text = ArenaMatchList.Clock(_list.Seconds(i, now));
        }
    }

    /// <summary>Nhịp một giây của cửa sổ "Trận đang diễn ra" (giờ đã đánh của từng trận) và báo lúc cửa sổ bị huỷ (chạy cả ngoài Play:
    /// mock, test EditMode).</summary>
    [ExecuteAlways]
    sealed class ArenaMatchClock : MonoBehaviour
    {
        Action _tick, _gone;
        float _left = 1;

        /// <param name="gone">cửa sổ bị huỷ (kể cả từ ngoài).</param>
        internal void Begin(Action tick, Action gone) => (_tick, _gone) = (tick, gone);

        void OnDestroy() => _gone?.Invoke();

        void Update() => Step(Time.unscaledDeltaTime);

        internal void Step(float seconds)
        {
            _left -= seconds;
            if (_left > 0) return;
            _left += 1;
            if (_left <= 0) _left = 1;
            _tick?.Invoke();
        }
    }
}
