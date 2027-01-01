using System;
using System.Collections.Generic;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Match3;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.BattleTrialSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Tuyệt chiêu của sứ quân trong trận Thập Nhị Ải: tên chiêu, số lượt còn lại, hai thanh Đỡ và Phản với loại viên phải ăn, chữ lớn khi có
    /// chuyện; thẻ Quân Lệnh đang mang. Ô bàn dưới viên cần ăn được tô màu (<see cref="BoardView.Tint"/>).
    /// </summary>
    sealed class BattleTrialView
    {
        readonly RectTransform _box, _back, _cards, _body;
        readonly Text _pop;
        readonly BoardView _board;
        readonly List<GameObject> _made = new List<GameObject>();
        TrialCharge _shown;
        /// <summary>Màu ô bàn theo loại viên của <see cref="_shown"/>; null: không tô.</summary>
        Func<int, int, Color?> _tint;
        /// <summary>Mép trên của vùng ngập đang vẽ, theo hàng: đuổi dần theo gói để nước dâng từ từ.</summary>
        float _water = BattleBoardSpec.Grid;
        /// <summary>Trận này đã có gạch; chưa có thì mỗi khung khỏi xét 64 ô.</summary>
        bool _walled;
        /// <summary>Gạch thành đang vẽ trên từng ô; null: ô đó không có.</summary>
        readonly Image[] _bricks = new Image[BattleBoardSpec.Grid * BattleBoardSpec.Grid];
        /// <summary>Vuốt hổ, cái vừa bị phá đang mờ đi, và ô trên trái vuốt đang chụp.</summary>
        Image _claw, _clawGone;
        int _clawAt;
        int _popLeft;
        bool _riposted;
        (int, int) _cardKey = (-1, 0);

        public BattleTrialView(Transform parent, BoardView board)
        {
            _board = board;
            _box = UiKit.Node(parent, "Trial", 0, 0, Spec.W, Spec.H);
            _back = Flat(_box, "Back", new Rect(0, 0, Spec.W, Spec.H), Spec.Back).rectTransform;
            _body = UiKit.Node(_box, "Body", 0, 0, Spec.W, Spec.H);
            _pop = Txt(_box, "Pop", "", Spec.PopSize, Color.white, TextAnchor.MiddleCenter, new Rect(-Spec.W / 2, Spec.H + Spec.PopGap, 2 * Spec.W, Spec.PopH));
            _cards = UiKit.Node(parent, "Trial Cards", 0, 0, Spec.W, 0);
        }

        /// <summary>Chuyện đang hiện bằng chữ lớn; rỗng khi không có (test).</summary>
        internal string PopText => _popLeft > 0 ? _pop.text : "";

        /// <param name="x">góc khung.</param>
        /// <param name="cardsX">góc cột thẻ.</param>
        public void Move(float x, float y, float cardsX, float cardsY)
        {
            UiKit.At(_box, x, y);
            UiKit.At(_cards, cardsX, cardsY);
        }

        static Image Flat(Transform parent, string name, Rect r, Color color)
        {
            Image i = UiKit.Image(name, parent, color, UiKit.Rounded);
            i.type = Image.Type.Sliced;
            i.raycastTarget = false;
            UiKit.Put(i.rectTransform, r);
            return i;
        }

        static Text Txt(Transform parent, string name, string text, float size, Color ink, TextAnchor align, Rect r)
        {
            Text t = UiKit.Txt(parent, name, text, TextStyle.Heading(size, ink, align).Outlined(HudFontSpec.Outline), r);
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Mỗi khung: vẽ lại khi gói TrialCharge đổi, tô ô bàn theo viên đang nằm đó.</summary>
        public void Present(TrialCharge c)
        {
            if (c != null && !ReferenceEquals(c, _shown))
            {
                bool broke = _shown != null && _shown.Shield > 0 && c.Shield == 0;
                _shown = c;
                if (c.Event == TrialEvent.Reclaimed) (_claw, _clawGone) = (_clawGone, _claw);
                _tint = c.Charging ? (cell, kind) => CellInk(c, cell, kind) : null;
                Draw(c);
                Cards(c);
                Pop(c, broke);
            }
            _board.Tint(_tint);
            Zone();
            Covers();
            _pop.color = Fade(_pop.color, _popLeft >= Spec.PopFade ? 1 : _popLeft / (float)Spec.PopFade);
        }

        public void Step()
        {
            if (_popLeft > 0) _popLeft--;
        }

        internal static Color? CellInk(TrialCharge t, int cell, int kind)
        {
            if (t.Trick == TrialTrick.Tide && t.InZone(cell)) return null;
            bool guarding = t.GuardHave < t.GuardNeed;
            if (t.Trick == TrialTrick.Shift) return t.InZone(cell) ? Spec.GuardHalf : Spec.CounterHalf;
            if (t.CounterKind == TrialGem.Bricks ? t.InZone(cell) : kind == t.CounterKind) return Spec.CounterCell;
            bool guards = t.GuardKind == TrialGem.Zone ? t.InZone(cell) : kind == t.GuardKind;
            return guards && guarding ? Spec.GuardCell : (Color?)null;
        }

        /// <summary>Vùng pháo ngắm (khung đỏ), nửa bàn để Đỡ hay mặt nước đang dâng trên bàn.</summary>
        void Zone()
        {
            const int n = BattleBoardSpec.Grid;
            TrialCharge c = _shown;
            bool tide = c != null && c.Charging && c.Trick == TrialTrick.Tide;
            int first = 0, count = 0;
            for (int i = 0; c != null && i < n; i++)
            {
                if (!c.InZone(tide ? i * n : i)) continue;
                if (count++ == 0) first = i;
            }
            _water = Mathf.MoveTowards(_water, tide && count > 0 ? first : n, Spec.WaterStep);
            if (c != null && c.Trick == TrialTrick.Cannon && count > 0) _board.Zone(new Rect(first, 0, count, n), Spec.AimFill, Spec.AimEdge, Spec.AimLine, true);
            else if (c != null && c.Trick == TrialTrick.Shift && count > 0) _board.Zone(new Rect(first, 0, count, n), Color.clear, Spec.HalfEdge, Spec.AimLine, true);
            else _board.Zone(new Rect(0, _water, n, n - _water), Spec.WaterFill, Spec.WaterEdge, Spec.WaterLine, false);
        }

        /// <summary>Gạch thành và vuốt hổ còn trên bàn. Mất vì người chơi phá thì to ra rồi mờ hẳn, mất vì đòn đã ra thì thôi luôn.</summary>
        void Covers()
        {
            TrialCharge c = _shown;
            bool charging = c != null && c.Charging, walled = charging && c.CounterKind == TrialGem.Bricks;
            bool clawed = charging && c.Trick == TrialTrick.Steal && c.Zone != 0, broke = charging || c != null && c.Event == TrialEvent.Countered;
            _walled |= walled;
            for (int i = 0; _walled && i < _bricks.Length; i++) Cover(ref _bricks[i], "Brick", Spec.Brick, i, 1, 0, walled && c.InZone(i), broke);
            for (int i = _bricks.Length - 1; clawed && i >= 0; i--)
                if (c.InZone(i)) _clawAt = i;
            Cover(ref _claw, "Claw", Spec.Claw, _clawAt, Spec.ClawSpan, Spec.ClawOver, clawed, false);
            Cover(ref _clawGone, "Claw", Spec.Claw, 0, Spec.ClawSpan, Spec.ClawOver, false, true);
        }

        /// <summary>Hình <paramref name="art"/> phủ lên <paramref name="span"/> × <paramref name="span"/> ô kể từ ô <paramref name="cell"/>, chìa ra mỗi bên <paramref name="over"/>.</summary>
        void Cover(ref Image cover, string name, string art, int cell, int span, float over, bool on, bool broke)
        {
            const int n = BattleBoardSpec.Grid, side = BattleBoardSpec.Cell;
            if (on)
            {
                float size = span * side + 2 * over;
                if (cover == null) cover = UiKit.Img(_board.Overlay, name, art, 0, 0, size, size);
                UiKit.CenterAt(cover.rectTransform, (cell % n + span / 2f) * side, (cell / n + span / 2f) * side, size, size);
                cover.color = Color.white;
                cover.transform.localScale = Vector3.one;
            }
            else if (cover != null && cover.color.a > 0)
            {
                float left = broke ? Mathf.Max(0, cover.color.a - Spec.CoverFade) : 0;
                cover.color = Fade(cover.color, left);
                cover.transform.localScale = Vector3.one * (1 + (1 - left) * Spec.CoverGrow);
            }
        }

        static Color Fade(Color c, float a)
        {
            c.a = a;
            return c;
        }

        /// <param name="broke">khiên vừa vỡ: lần đầu trong trận thì thẻ Phản Kích đánh trả, dù gói đang báo chuyện khác.</param>
        void Pop(TrialCharge c, bool broke)
        {
            string text = Spec.Banner(c.Event) ? "" : Spec.Pop(c.Event);
            bool riposte = broke && !_riposted && c.HandLevel(TrialCards.Riposte) > 0;
            _riposted |= riposte;
            if (riposte && c.Event != TrialEvent.Riposte) text = text.Length > 0 ? Spec.PopTwo(text, Spec.Pop(TrialEvent.Riposte)) : Spec.Pop(TrialEvent.Riposte);
            if (text.Length == 0) return;
            _pop.text = text;
            _pop.color = Spec.PopInk(c.Event);
            _popLeft = Spec.PopSteps;
        }

        /// <summary>Dòng nói phần riêng của chiêu; rỗng khi không có gì phải nói.</summary>
        static string TrickLine(TrialCharge c, out bool robbed)
        {
            bool claw = c.Charging && c.Trick == TrialTrick.Steal && c.Zone != 0, stealing = !c.Charging || c.Trick == TrialTrick.Steal;
            robbed = c.Stolen > 0 && stealing;
            if (robbed) return claw ? Spec.Clawed(c.Stolen) : Spec.Stolen(c.Stolen);
            // Vuốt đã bị phá trong lượt này, hay đòn sắp ra: trên bàn không còn gì để phá.
            if (stealing && !claw) return "";
            if (c.Trick == TrialTrick.Shift && c.GuardHave >= c.GuardNeed) return Spec.KeepGuard;
            return TrialTrickText.Short(c.Trick, c.Value, c.SwapLeft, c.Left);
        }

        void Draw(TrialCharge c)
        {
            Clear(_body);
            // Không tụ chiêu thì không có viên nào phải ăn: khung chỉ còn hai dòng chữ.
            string trick = TrickLine(c, out bool robbed);
            float down = trick.Length > 0 ? Spec.TrickH : 0, bottom = (c.Charging ? Spec.H : Spec.IdleH) + down;
            UiKit.Put(_back, new Rect(0, 0, Spec.W, bottom));
            UiKit.Put(_pop.rectTransform, new Rect(-Spec.W / 2, bottom + Spec.PopGap, 2 * Spec.W, Spec.PopH));
            if (c.Double || c.Stunned)
            {
                Txt(_body, "Title", Spec.OpenTitle, Spec.NameSize, Spec.Good, TextAnchor.MiddleLeft, Spec.Left);
                Txt(_body, "Text", Spec.OpenText(c.OpenPercent), Spec.SmallSize, Spec.Quiet, TextAnchor.MiddleLeft, Spec.Harm);
            }
            else if (!c.Charging)
            {
                Txt(_body, "Title", Spec.RestTitle, Spec.NameSize, Color.white, TextAnchor.MiddleLeft, Spec.Left);
                Txt(_body, "Text", Spec.Resting(c.Rest), Spec.SmallSize, Spec.Quiet, TextAnchor.MiddleLeft, Spec.Harm);
            }
            else
            {
                Txt(_body, "Blow", c.Blow, Spec.NameSize, Color.white, TextAnchor.MiddleLeft, Spec.Name);
                Turns(c);
                Txt(_body, "Harm", Spec.HarmText(c.Left, c.Percent), Spec.SmallSize, Spec.Quiet, TextAnchor.MiddleLeft, Spec.Harm);
            }
            if (down > 0) Txt(_body, "Trick", trick, Spec.SmallSize, robbed ? Spec.Danger : Spec.TrickInk, TextAnchor.MiddleLeft, new Rect(Spec.Harm.x, Spec.Harm.yMax, Spec.Harm.width, Spec.TrickH));
            if (!c.Charging) return;
            Row("Guard", Spec.Guard, down, c.GuardKind, c.GuardHave, c.GuardNeed, Spec.GuardInk);
            Row("Counter", Spec.Counter, down + Spec.RowStep, c.CounterKind, c.CounterHave, c.CounterNeed, Spec.CounterInk);
        }

        /// <summary>Các chấm lượt: còn mấy lượt thì sáng bấy nhiêu chấm.</summary>
        void Turns(TrialCharge c)
        {
            Color ink = c.Left <= Spec.LateTurns ? Spec.Danger : Spec.PipOn;
            if (c.Total > Spec.PipMax)
            {
                Txt(_body, "Turns", Spec.Turns(c.Left), Spec.NameSize, ink, TextAnchor.MiddleRight, Spec.Left);
                return;
            }
            RectTransform row = UiKit.Node(_body, "Turns", Spec.Left.xMax - c.Total * Spec.PipStep, Spec.Left.y + (Spec.Left.height - Spec.PipSize) / 2, 0, 0);
            for (int i = 0; i < c.Total; i++)
            {
                Image edge = UiKit.SpriteImg(row, "Pip " + i, UiKit.Circle, i * Spec.PipStep + Spec.PipStep - Spec.PipSize, 0, Spec.PipSize, Spec.PipSize);
                edge.color = Spec.PipLine;
                float inner = Spec.PipSize - 2 * Spec.PipEdge;
                UiKit.SpriteImg(edge.transform, "On", UiKit.Circle, Spec.PipEdge, Spec.PipEdge, inner, inner).color = i < c.Left ? ink : Spec.PipOff;
            }
        }

        void Row(string name, string label, float down, int kind, int have, int need, Color ink)
        {
            RectTransform r = UiKit.Node(_body, name, 0, Spec.RowY + down, Spec.W, Spec.RowStep);
            Txt(r, "Label", label, Spec.RowSize, ink, TextAnchor.MiddleLeft, new Rect(Spec.Name.x, 0, Spec.IconX, Spec.IconSize));
            float top = (Spec.IconSize - Spec.BarH) / 2;
            Flat(r, "Trough", new Rect(Spec.BarX, top, Spec.BarW, Spec.BarH), Spec.Trough);
            GemIcon(r, "Gem", kind, Spec.IconX, 0, Spec.IconSize);
            float full = Spec.BarW - 2 * Spec.BarInset, part = need > 0 ? Mathf.Clamp01(have / (float)need) : 0;
            if (part > 0) Flat(r, "Fill", new Rect(Spec.BarX + Spec.BarInset, top + Spec.BarInset, Mathf.Max(full * part, Spec.BarH), Spec.BarH - 2 * Spec.BarInset), ink);
            Txt(r, "Count", have + "/" + need, Spec.RowSize, Color.white, TextAnchor.MiddleCenter, new Rect(Spec.BarX, top, Spec.BarW, Spec.BarH));
        }

        /// <summary>Loại viên của gói (<see cref="Piece.KindIndex"/>) thành tấm hình của <see cref="PieceIcon"/>.</summary>
        internal static int Gem(int kind) => PieceMotion.SheetOf(kind >= 0 && kind < Piece.Kinds.Count ? Piece.Kinds[kind] : Piece.Sword);

        /// <summary>Hình của thứ phải ăn: viên, vùng pháo ngắm, nửa bàn (ô cùng màu), hay gạch thành.</summary>
        internal static void GemIcon(Transform parent, string name, int kind, float x, float y, float size)
        {
            const float pad = Spec.BadgePad;
            if (kind < TrialGem.Half)
            {
                PieceIcon.Put(parent, name, Gem(kind), x, y, size);
                return;
            }
            if (kind == TrialGem.Bricks)
            {
                UiKit.Img(parent, name, Spec.Brick, x + pad, y + pad, size - 2 * pad, size - 2 * pad).raycastTarget = false;
                return;
            }
            Image edge = Flat(parent, name, new Rect(x + pad, y + pad, size - 2 * pad, size - 2 * pad), Spec.Quiet);
            float inner = size - 2 * pad - 2 * Spec.BadgeLine;
            Flat(edge.transform, "Fill", new Rect(Spec.BadgeLine, Spec.BadgeLine, inner, inner), kind == TrialGem.Zone ? Spec.Trough : kind == TrialGem.Half ? Spec.GuardInk : Spec.CounterInk);
            if (kind == TrialGem.Zone) Flat(edge.transform, "Aim", new Rect(Spec.BadgeLine + (inner - Spec.BadgeAim) / 2, 0, Spec.BadgeAim, size - 2 * pad), Spec.AimEdge);
        }

        /// <summary>Số tầng, thẻ đang mang, rồi khiên đang còn.</summary>
        void Cards(TrialCharge c)
        {
            if (_cardKey == (c.Hand.Count, c.Shield)) return;
            _cardKey = (c.Hand.Count, c.Shield);
            Clear(_cards);
            Chip("Floor", 0, HudTrialsSpec.Gate(c.Floor), Spec.TrickInk);
            for (int i = 0; i < c.Hand.Count; i++) Chip("Card " + i, i + 1, TrialCardText.Name(c.Hand[i]), Color.white, HudTrialsSpec.CardArt.Icon(c.Hand[i].Id));
            if (c.Shield > 0) Chip("Shield", c.Hand.Count + 1, Spec.Shield(c.Shield), Spec.GuardInk, HudTrialsSpec.CardArt.Icon(Spec.ShieldIcon));
        }

        void Chip(string name, int row, string text, Color ink, string icon = null)
        {
            Image chip = Flat(_cards, name, new Rect(0, row * Spec.CardStep, Spec.CardW, Spec.CardH), Spec.Back);
            float x = 0;
            if (icon != null)
            {
                const float size = HudTrialsSpec.CardArt.IconSize, pad = (Spec.CardH - size) / 2;
                UiKit.Img(chip.transform, "Icon", icon, pad, pad, size, size);
                x = size + 4 * pad;
            }
            Txt(chip.transform, "Name", text, Spec.CardSize, ink, icon == null ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft, new Rect(x, 0, Spec.CardW - x, Spec.CardH));
        }

        void Clear(Transform node)
        {
            _made.Clear();
            foreach (Transform child in node) _made.Add(child.gameObject);
            foreach (GameObject g in _made)
            {
                g.transform.SetParent(null, false);
                if (Application.isPlaying) UnityEngine.Object.Destroy(g);
                else UnityEngine.Object.DestroyImmediate(g);
            }
        }
    }
}
