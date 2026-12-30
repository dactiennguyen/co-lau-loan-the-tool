using System;
using System.Collections.Generic;
using System.Globalization;
using Games.Core.Battle.Presentation;
using Games.Core.Match3;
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
        Func<int, Color?> _tint;
        int _popLeft;
        int _cardCount = -1;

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
                _shown = c;
                _tint = c.Charging ? kind => Cell(c, kind) : null;
                Draw(c);
                Cards(c.Hand);
                Pop(c);
            }
            _board.Tint(_tint);
            _pop.color = Fade(_pop.color, _popLeft >= Spec.PopFade ? 1 : _popLeft / (float)Spec.PopFade);
        }

        public void Step()
        {
            if (_popLeft > 0) _popLeft--;
        }

        static Color? Cell(TrialCharge t, int kind) =>
            kind == t.CounterKind ? Spec.CounterCell : kind == t.GuardKind && t.GuardHave < t.GuardNeed ? Spec.GuardCell : (Color?)null;

        static Color Fade(Color c, float a)
        {
            c.a = a;
            return c;
        }

        void Pop(TrialCharge c)
        {
            string text = Spec.Pop(c.Event, c.Blow);
            if (text.Length == 0) return;
            _pop.text = text;
            _pop.color = Spec.PopInk(c.Event);
            _popLeft = Spec.PopSteps;
        }

        void Draw(TrialCharge c)
        {
            Clear(_body);
            // Không tụ chiêu thì không có viên nào phải ăn: khung chỉ còn hai dòng chữ.
            UiKit.Put(_back, new Rect(0, 0, Spec.W, c.Charging ? Spec.H : Spec.IdleH));
            if (c.Double || c.Stunned)
            {
                Txt(_body, "Title", Spec.OpenTitle, Spec.NameSize, Spec.Good, TextAnchor.MiddleLeft, Spec.Left);
                Txt(_body, "Text", Spec.OpenText, Spec.SmallSize, Spec.Quiet, TextAnchor.MiddleLeft, Spec.Harm);
            }
            else if (!c.Charging)
            {
                Txt(_body, "Title", Spec.RestTitle, Spec.NameSize, Color.white, TextAnchor.MiddleLeft, Spec.Left);
                Txt(_body, "Text", Spec.Resting(c.Rest), Spec.SmallSize, Spec.Quiet, TextAnchor.MiddleLeft, Spec.Harm);
            }
            else
            {
                Txt(_body, "Blow", c.Blow, Spec.NameSize, Color.white, TextAnchor.MiddleLeft, Spec.Name);
                Txt(_body, "Turns", Spec.Turns(c.Left), Spec.NameSize, c.Left <= Spec.LateTurns ? Spec.Danger : Color.white, TextAnchor.MiddleRight, Spec.Left);
                Txt(_body, "Harm", Spec.HarmText(c.Percent), Spec.SmallSize, Spec.Quiet, TextAnchor.MiddleLeft, Spec.Harm);
            }
            if (!c.Charging) return;
            Row("Guard", Spec.Guard, 0, c.GuardKind, c.GuardHave * TrialCharge.Piece, c.GuardNeed * TrialCharge.Piece, Spec.GuardInk);
            Row("Counter", Spec.Counter, 1, c.CounterKind, c.CounterHave, c.CounterNeed, Spec.CounterInk);
        }

        void Row(string name, string label, int row, int kind, int have, int need, Color ink)
        {
            float y = Spec.RowY + row * Spec.RowStep;
            RectTransform r = UiKit.Node(_body, name, 0, y, Spec.W, Spec.RowStep);
            Txt(r, "Label", label, Spec.RowSize, ink, TextAnchor.MiddleLeft, new Rect(Spec.Name.x, 0, Spec.IconX, Spec.IconSize));
            float top = (Spec.IconSize - Spec.BarH) / 2;
            Flat(r, "Trough", new Rect(Spec.BarX, top, Spec.BarW, Spec.BarH), Spec.Trough);
            PieceIcon.Put(r, "Gem", Gem(kind), Spec.IconX, 0, Spec.IconSize);
            float full = Spec.BarW - 2 * Spec.BarInset, part = need > 0 ? Mathf.Clamp01(have / (float)need) : 0;
            if (part > 0) Flat(r, "Fill", new Rect(Spec.BarX + Spec.BarInset, top + Spec.BarInset, Mathf.Max(full * part, Spec.BarH), Spec.BarH - 2 * Spec.BarInset), ink);
            Txt(r, "Count", Pieces(have) + "/" + Pieces(need), Spec.RowSize, Color.white, TextAnchor.MiddleCenter, new Rect(Spec.BarX, top, Spec.BarW, Spec.BarH));
        }

        /// <summary>Loại viên của gói (<see cref="Piece.KindIndex"/>) thành tấm hình của <see cref="PieceIcon"/>.</summary>
        internal static int Gem(int kind) => PieceMotion.SheetOf(kind >= 0 && kind < Piece.Kinds.Count ? Piece.Kinds[kind] : Piece.Sword);

        static readonly NumberFormatInfo Comma = new NumberFormatInfo { NumberDecimalSeparator = "," };

        /// <summary>Số viên từ phần trăm viên: "4", "4,5".</summary>
        internal static string Pieces(int hundredths) => (hundredths / (double)TrialCharge.Piece).ToString("0.##", Comma);

        void Cards(IReadOnlyList<TrialCard> hand)
        {
            if (_cardCount == hand.Count) return;
            _cardCount = hand.Count;
            Clear(_cards);
            for (int i = 0; i < hand.Count; i++)
            {
                Image chip = Flat(_cards, "Card " + i, new Rect(0, i * Spec.CardStep, Spec.CardW, Spec.CardH), Spec.Back);
                Txt(chip.transform, "Name", TrialCardText.Name(hand[i]), Spec.CardSize, Color.white, TextAnchor.MiddleCenter, new Rect(0, 0, Spec.CardW, Spec.CardH));
            }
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
