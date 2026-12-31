using System;
using System.Collections.Generic;
using Games.Core.Smith;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MoveSpec = Games.UI.Specs.HudTrialsSpec.CardMove;
using Spec = Games.UI.Specs.HudTrialsSpec;
using CardSpec = Games.UI.Specs.HudTrialsSpec.CardArt;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Một lá bài Quân Lệnh: tranh, khung và số sao theo bậc. Thẻ được đưa ra có nhãn "Nâng cấp" (đang mang thẻ đó: sao mới nhấp nháy, chữ ghi số cũ và số
    /// mới) hay "Thẻ mới". Lá lật được từ mặt sau hay từ bậc cũ (<see cref="Turn"/>).
    /// </summary>
    sealed class TrialsCard
    {
        public readonly RectTransform Root;
        public readonly CanvasGroup Fade;
        readonly Rect _place;
        readonly RectTransform _face;
        RectTransform _other, _tag;
        RectTransform _newStar;

        TrialsCard(Transform root, string name, Rect place)
        {
            _place = place;
            Root = UiKit.Node(root, name, place);
            UiKit.CenterAt(Root, place.center.x, place.center.y, place.width, place.height);
            Fade = Root.gameObject.AddComponent<CanvasGroup>();
            _face = Side("Face");
        }

        RectTransform Side(string name)
        {
            RectTransform side = UiKit.Node(Root, name, 0, 0, _place.width, _place.height);
            UiKit.CenterAt(side, _place.width / 2, _place.height / 2, _place.width, _place.height);
            return side;
        }

        /// <param name="at">thứ tự trong hàng <paramref name="count"/> lá.</param>
        /// <param name="from">bậc đang mang khi lá này nâng nó lên; 0: không phải nâng cấp.</param>
        public static TrialsCard Draw(Transform root, float w, int at, int count, TrialInfo i, TrialCard c, int from, Action click)
        {
            var card = new TrialsCard(root, "Card " + at, CardSpec.Place(at, count, w));
            Image frame = Front(card._face, i, c, from, out card._newStar);
            if (click == null) return card;
            // Vùng chạm phủ cả lá, không theo mặt nào: đang lật vẫn bấm được.
            Image hit = UiKit.Image("Tile " + at, card.Root, Color.clear);
            UiKit.Put(hit.rectTransform, 0, 0, card._place.width, card._place.height);
            UiKit.Click(hit, click).targetGraphic = frame;
            return card;
        }

        /// <summary>Nhãn ở mép trên: thẻ này là nâng cấp hay thẻ mới.</summary>
        public TrialsCard Tagged(bool upgrade)
        {
            _tag = UiKit.Node(Root, "Tag", 0, 0, CardSpec.TagW, CardSpec.TagH);
            UiKit.CenterAt(_tag, _place.width / 2, CardSpec.TagY, CardSpec.TagW, CardSpec.TagH);
            Plate(_tag, "Edge", CardSpec.TagEdgeInk, 0);
            Plate(_tag, "Fill", upgrade ? CardSpec.UpInk : CardSpec.NewInk, CardSpec.TagEdge);
            UiKit.Txt(_tag, "Text", upgrade ? L.T("trials.card.upgrade") : L.T("trials.card.fresh"),
                TextStyle.Heading(CardSpec.TagSize, Color.white, TextAnchor.MiddleCenter), new Rect(0, 0, CardSpec.TagW, CardSpec.TagH));
            return this;
        }

        static void Plate(Transform parent, string name, Color ink, float inset)
        {
            Image plate = UiKit.Image(name, parent, ink, UiKit.Rounded);
            plate.type = Image.Type.Sliced;
            plate.raycastTarget = false;
            UiKit.Put(plate.rectTransform, inset, inset, CardSpec.TagW - 2 * inset, CardSpec.TagH - 2 * inset);
        }

        /// <summary>Thêm mặt sau của bộ bài: lật từ đó ra.</summary>
        public TrialsCard Backed()
        {
            _other = Side("Back");
            UiKit.Img(_other, "Picture", CardSpec.Back, 0, 0, _place.width, _place.height).raycastTarget = false;
            return this;
        }

        /// <summary>Thêm mặt của bậc cũ: lật từ đó sang bậc mới.</summary>
        public TrialsCard Rising(TrialInfo i, TrialCard old)
        {
            _other = Side("Old");
            Front(_other, i, old, 0, out _);
            return this;
        }

        static Image Front(RectTransform side, TrialInfo i, TrialCard c, int from, out RectTransform newStar)
        {
            UiKit.Img(side, "Picture", CardSpec.Picture(c.Id), CardSpec.Window);
            Image frame = UiKit.Img(side, "Frame", CardSpec.Frame(c.Level), 0, 0, CardSpec.W, CardSpec.H);
            newStar = null;
            for (int s = 0; s < TrialCards.LevelMax; s++)
            {
                Rect r = CardSpec.Star(s);
                RectTransform star = UiKit.Img(side, "Star " + (s + 1), s < c.Level ? HudGemSpec.StarOn : HudGemSpec.StarOff, r).rectTransform;
                UiKit.CenterAt(star, r.center.x, r.center.y, r.width, r.height);
                if (from > 0 && s == c.Level - 1) newStar = star;
            }
            UiKit.Txt(side, "Name", TrialCardText.Plain(c.Id), TextStyle.Heading(CardSpec.NameSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), CardSpec.Plate);
            UiKit.Txt(side, "About", TrialCardText.About(c, i.Rule(c.Id), from), TextStyle.Body(Spec.SmallSize, TextInk, TextAnchor.MiddleCenter).Wrapped(), CardSpec.About);
            return frame;
        }

        /// <summary>Đang lật tới phần <paramref name="t"/> (0: mặt kia, 1: mặt này). Quá nửa thì đổi mặt.</summary>
        public void Turn(float t)
        {
            t = Mathf.Clamp01(t);
            bool front = _other == null || t >= 0.5f;
            _face.gameObject.SetActive(front);
            if (_other != null) _other.gameObject.SetActive(!front);
            var side = new Vector3(_other == null ? 1 : Mathf.Abs(Mathf.Cos(t * Mathf.PI)), 1, 1);
            _face.localScale = side;
            if (_other != null) _other.localScale = side;
        }

        /// <summary>Đặt lá lệch khỏi chỗ của nó bấy nhiêu, to bấy nhiêu lần.</summary>
        public void Pose(float dx, float dy, float zoom)
        {
            UiKit.At(Root, _place.center.x + dx, _place.center.y + dy);
            Root.localScale = Vector3.one * zoom;
        }

        public float CenterX => _place.center.x;

        /// <summary>Nhãn bật lên, phần <paramref name="t"/>; sao của bậc mới to nhỏ đều theo giây <paramref name="now"/>.</summary>
        public void Lively(float t, float now)
        {
            if (_tag != null) _tag.localScale = Vector3.one * MoveSpec.Spring(t);
            if (_newStar != null) _newStar.localScale = Vector3.one * (1 + MoveSpec.StarBeat * Mathf.Abs(Mathf.Sin(now * MoveSpec.StarSpeed)));
        }

        /// <summary>Sao của bậc mới từ to rơi vào chỗ.</summary>
        public void Stamp(float t)
        {
            if (_newStar != null) _newStar.localScale = Vector3.one * Mathf.Lerp(MoveSpec.StampZoom, 1, UiSlide.EaseOut(t));
        }

        /// <summary>Tia sáng, sao toả quanh lá này, như lúc đập đồ thành công.</summary>
        public void Shine(Transform stack, SmithFxKind kind, float start)
        {
            float size = _place.width;
            RectTransform slot = UiKit.Node(stack, "Shine", 0, 0, size, size);
            slot.SetSiblingIndex(Root.GetSiblingIndex());
            UiKit.CenterAt(slot, Root.anchoredPosition.x / HudStageSpec.Scale, -Root.anchoredPosition.y / HudStageSpec.Scale, size, size);
            SmithFxView.Attach((RectTransform)stack, slot, size, new SmithFxShot(kind), start);
        }
    }

    /// <summary>Các lá được đưa ra: bay lên lần lượt, lật từ mặt sau, rồi bật nhãn.</summary>
    sealed class TrialsDeal : MonoBehaviour
    {
        IReadOnlyList<TrialsCard> _cards;
        float _start;
        int _heard;

        public static void Run(RectTransform host, IReadOnlyList<TrialsCard> cards, float start)
        {
            TrialsDeal d = host.gameObject.AddComponent<TrialsDeal>();
            (d._cards, d._start) = (cards, start);
            float age = GameClock.UnscaledTime - start;
            while (d._heard < cards.Count && age > MoveSpec.DealAt(d._heard) + MoveSpec.Rise) d._heard++;
            d.Pose(age);
        }

        void Update()
        {
            float age = GameClock.UnscaledTime - _start;
            if (_heard < _cards.Count && age >= MoveSpec.DealAt(_heard) + MoveSpec.Rise)
            {
                _heard++;
                MapSounds.Play(MoveSpec.TurnSound);
            }
            Pose(age);
        }

        void Pose(float age)
        {
            for (int c = 0; c < _cards.Count; c++)
            {
                float t = age - MoveSpec.DealAt(c), up = UiSlide.EaseOut(t / MoveSpec.Rise);
                _cards[c].Fade.alpha = Mathf.Clamp01(up * 2);
                _cards[c].Fade.blocksRaycasts = t >= MoveSpec.Rise + MoveSpec.Flip;
                _cards[c].Pose(0, (1 - up) * MoveSpec.RiseFrom, 1);
                _cards[c].Turn((t - MoveSpec.Rise) / MoveSpec.Flip);
                _cards[c].Lively((t - MoveSpec.Rise - MoveSpec.Flip) / MoveSpec.TagTime, age);
            }
        }
    }

    /// <summary>
    /// Vừa chọn một lá: các lá kia rơi xuống mờ dần, lá chọn vào giữa rồi toả sáng; nâng cấp thì lật từ bậc cũ sang bậc mới, sao mới đóng xuống. Xong mới gửi
    /// lệnh; chạm vào lá thì gửi ngay.
    /// </summary>
    sealed class TrialsTake : MonoBehaviour
    {
        IReadOnlyList<TrialsCard> _cards;
        TrialsCard _taken;
        Text _words;
        bool _upgrade, _shone;
        float _start, _w;
        Action _done;

        /// <param name="taken">lá thứ mấy trong <paramref name="cards"/>.</param>
        public static void Run(RectTransform host, float w, IReadOnlyList<TrialsCard> cards, int taken, bool upgrade, string words, float start, Action done)
        {
            TrialsTake t = host.gameObject.AddComponent<TrialsTake>();
            (t._cards, t._taken, t._upgrade, t._start, t._w, t._done) = (cards, cards[taken], upgrade, start, w, done);
            t._taken.Root.SetAsLastSibling();
            t._words = UiKit.Txt(host.parent, "Taken", words, TextStyle.Heading(Spec.Spin.ResultSize, upgrade ? Spec.DoneInk : GroupInk, TextAnchor.MiddleCenter), new Rect(0, MoveSpec.WordsY, w, Spec.Spin.ResultH));
            t.Pose(GameClock.UnscaledTime - start);
        }

        void Update()
        {
            float age = GameClock.UnscaledTime - _start;
            Pose(age);
            if (age < MoveSpec.TakeLength(_upgrade) || _done == null) return;
            Action done = _done;
            _done = null;
            done();
        }

        void Pose(float age)
        {
            float gone = UiSlide.EaseOut(age / MoveSpec.Gather), flip = (age - MoveSpec.Gather) / MoveSpec.Flip;
            for (int k = 0; k < _cards.Count; k++)
            {
                TrialsCard c = _cards[k];
                c.Fade.blocksRaycasts = c == _taken;
                if (c == _taken) continue;
                c.Fade.alpha = 1 - gone;
                c.Pose(0, gone * MoveSpec.RiseFrom, 1);
            }
            _taken.Pose((_w / 2 - _taken.CenterX) * gone, 0, Mathf.Lerp(1, MoveSpec.TakenZoom, gone));
            _taken.Turn(flip);
            float shineAt = MoveSpec.Gather + (_upgrade ? MoveSpec.Flip / 2 : 0);
            _taken.Stamp((age - shineAt) / MoveSpec.StampTime);
            Color ink = _words.color;
            ink.a = Mathf.Clamp01((age - shineAt) / MoveSpec.TagTime);
            _words.color = ink;
            if (_shone || age < shineAt) return;
            _shone = true;
            _taken.Shine(transform, _upgrade ? SmithFxKind.TierUp : SmithFxKind.Done, _start + shineAt);
            if (age < shineAt + MoveSpec.StampTime) MapSounds.Play(_upgrade ? HudSmithSpec.Fx.TierUpSound : HudSmithSpec.Fx.SuccessSound);
        }
    }
}
