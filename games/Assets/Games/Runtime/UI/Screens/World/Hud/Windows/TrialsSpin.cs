using System;
using Games.Core.Smith;
using Games.Core.Text;
using Games.Core.Trials;
using Games.UI.Specs;
using UnityEngine;
using MoveSpec = Games.UI.Specs.HudTrialsSpec.CardMove;
using Spec = Games.UI.Specs.HudTrialsSpec;
using SpinSpec = Games.UI.Specs.HudTrialsSpec.Spin;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Quay nâng thẻ sau khi qua một ải (game-server/docs/rules/trials.md): vệt sáng chạy qua các lá đang mang, chậm dần rồi dừng ở lá server đã quay; trúng thì
    /// lá đó lật sang bậc mới, trượt thì lắc nhẹ, giữ nguyên. Kết quả có sẵn trong gói, ở đây chỉ diễn.
    /// </summary>
    sealed class TrialsSpin : MonoBehaviour
    {
        TrialsCard[] _cards;
        int _target, _lit = -2;
        bool _shown, _hit, _shone;
        float _start;
        Action _next;

        /// <param name="shown">đã dừng: hiện kết quả.</param>
        /// <param name="start">giây bắt đầu bước này.</param>
        /// <param name="next">sang bước kế: đang quay thì hiện kết quả, đã hiện thì đóng.</param>
        public static void Draw(RectTransform root, float w, TrialInfo i, TrialSpin spin, bool shown, float start, Action next)
        {
            UiKit.Txt(root, "Head", L.F("trials.spin.head", ("percent", i.SpinPercent)), TextStyle.Heading(Spec.BodySize, GroupInk, TextAnchor.MiddleLeft), new Rect(0, Spec.HeadY, w, Spec.HeadH));
            RectTransform host = UiKit.Node(root, "Spin", 0, 0, w, 0);
            // Dưới mọi dòng chữ: tia sáng không che chữ.
            host.SetAsFirstSibling();
            TrialsSpin s = host.gameObject.AddComponent<TrialsSpin>();
            int n = i.Hand.Count;
            (s._cards, s._shown, s._hit, s._start, s._next) = (new TrialsCard[n], shown, spin.Hit, start, next);
            for (int c = 0; c < n; c++)
            {
                TrialCard card = i.Hand[c];
                bool rolled = card.Id == spin.Card.Id, up = rolled && spin.Hit;
                if (rolled) s._target = c;
                var old = new TrialCard(card.Id, card.Level - 1);
                // Trong gói thẻ đã lên bậc: chưa dừng thì vẽ bậc cũ.
                s._cards[c] = TrialsCard.Draw(host, w, c, n, i, up && !shown ? old : card, up && shown ? old.Level : 0, null);
                if (up && shown) s._cards[c].Rising(i, old);
            }
            if (shown)
                UiKit.Txt(root, "Spin Result", spin.Hit ? L.F("trials.spin.hit", ("name", TrialCardText.Name(spin.Card))) : L.T("trials.spin.miss"),
                    TextStyle.Heading(SpinSpec.ResultSize, spin.Hit ? Spec.DoneInk : Muted, TextAnchor.MiddleCenter), new Rect(0, Spec.HandY - 2, w, SpinSpec.ResultH));
            Btn(root, shown ? L.T("trials.spin.next") : L.T("trials.spin.skip"), shown, (w - Spec.ButtonW) / 2, Spec.ButtonY, Spec.ButtonW, Spec.ButtonH, next);
            s.Pose(GameClock.UnscaledTime - start);
        }

        void Update() => Pose(GameClock.UnscaledTime - _start);

        /// <summary>Đặt các lá như ở giây <paramref name="age"/>.</summary>
        void Pose(float age)
        {
            if (_shown)
            {
                Result(age);
                return;
            }
            int step = SpinSpec.StepAt(age);
            if (step >= SpinSpec.Steps)
            {
                // Pose đầu tiên chạy lúc đang dựng cửa sổ: chuyển bước ở khung sau.
                if (_lit != -2) _next();
                else _lit = -1;
                return;
            }
            int lit = SpinSpec.Lit(step, _cards.Length, _target);
            if (lit == _lit) return;
            if (_lit != -2 && lit >= 0) MapSounds.Play(MoveSpec.TurnSound);
            _lit = lit;
            for (int c = 0; c < _cards.Length; c++)
            {
                _cards[c].Fade.alpha = c == lit ? 1 : SpinSpec.Dim;
                _cards[c].Pose(0, 0, c == lit ? SpinSpec.LitZoom : 1);
            }
        }

        void Result(float age)
        {
            TrialsCard card = _cards[_target];
            const float shineAt = MoveSpec.Flip / 2;
            if (_hit)
            {
                card.Turn(age / MoveSpec.Flip);
                card.Stamp((age - shineAt) / MoveSpec.StampTime);
            }
            else
            {
                float left = Mathf.Clamp01(1 - age / SpinSpec.ShakeTime);
                card.Pose(Mathf.Sin(left * Mathf.PI * 6) * SpinSpec.ShakeBy * left, 0, 1);
            }
            if (_shone || _hit && age < shineAt) return;
            _shone = true;
            if (age < shineAt + MoveSpec.StampTime) MapSounds.Play(_hit ? HudSmithSpec.Fx.TierUpSound : HudSmithSpec.Fx.FailSound);
            if (_hit) card.Shine(transform, SmithFxKind.TierUp, _start + shineAt);
        }
    }
}
