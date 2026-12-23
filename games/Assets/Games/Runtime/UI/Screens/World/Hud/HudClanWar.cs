using System;
using Games.Core.ClanWar;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudClanWarSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Khung Tranh Bá trên bản đồ (docs/remake/clan-war-plan.md mục 9): giai đoạn và đồng hồ, số của sứ quân mình và của mình, chuỗi Liên
    /// Trảm hay giây miễn PK, nút Xếp hạng. Chỉ hiện ở chiến trường; luật chữ, đồng hồ ở <see cref="ClanWarText"/>, <see cref="ClanWarRules"/>.
    /// </summary>
    sealed class HudClanWarFrame
    {
        readonly Text _phase, _clock, _clanLabel, _clanValue, _mineLabel, _mineValue, _status;
        readonly Image _button;
        Signature _drawn;
        bool _hasDrawn;

        public GameObject Root { get; }

        public HudClanWarFrame(RectTransform hudRoot, bool portrait, Action ranking)
        {
            // Tên nút con đều có "War" đầu: tìm theo tên trong HUD (test, mock) không vấp phải khung này.
            RectTransform root = UiKit.Node(hudRoot, "ClanWar", Spec.Box(portrait), Edge.TR);
            Root = root.gameObject;
            Image backing = UiKit.Nine(root, "War Backing", HudClusterSpec.DimOverlay, HudClusterSpec.DimSlice, 0, 0, Spec.W, Spec.H);
            backing.raycastTarget = true; // chạm vào khung không đi xuống bản đồ
            _phase = Line("War Phase", 0, Spec.TitleSize, Spec.Phase, TextAnchor.MiddleLeft);
            _clock = Line("War Clock", 0, Spec.TitleSize, Spec.Clock, TextAnchor.MiddleRight);
            _clanLabel = Line("War Clan Label", 1, Spec.TextSize, Spec.Label, TextAnchor.MiddleLeft);
            _clanValue = Line("War Clan Value", 1, Spec.TextSize, Spec.Value, TextAnchor.MiddleRight);
            _mineLabel = Line("War Mine Label", 2, Spec.TextSize, Spec.Label, TextAnchor.MiddleLeft);
            _mineValue = Line("War Mine Value", 2, Spec.TextSize, Spec.Value, TextAnchor.MiddleRight);
            _status = Line("War Status", 3, Spec.TextSize, Spec.Protected, TextAnchor.MiddleLeft);

            float bx = Spec.W - Spec.PadX - Spec.ButtonW + 4, by = Spec.H - Spec.ButtonBottom - Spec.ButtonH;
            _button = UiKit.Nine(root, "War Ranking", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, bx, by, Spec.ButtonW, Spec.ButtonH);
            Text label = UiKit.Txt(_button.transform, "War Ranking Label", L.T("clan_war.hud.ranking"),
                TextStyle.Heading(Spec.ButtonLabelSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.ButtonW, Spec.ButtonH);
            label.raycastTarget = false;
            UiKit.Click(_button, () => ranking?.Invoke());
            Root.SetActive(false);
        }

        Text Line(string name, int row, float size, Color color, TextAnchor align)
        {
            Text t = UiKit.Txt(Root.transform, name, "", TextStyle.Heading(size, color, align).Outlined(HudFontSpec.Outline),
                Spec.PadX, Spec.Rows[row] - Spec.LineH / 2, Spec.W - 2 * Spec.PadX, Spec.LineH);
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Nút Xếp hạng (test, mock).</summary>
        internal Image RankingButton => _button;

        /// <summary>Vẽ theo trạng thái và giờ máy; chỉ đặt chữ khi giai đoạn, số hay giây hiện đổi (gọi mỗi khung).</summary>
        /// <param name="playVisible">nhóm HUD chơi đang hiện (ẩn lúc hộp VS, lúc đổi cảnh): khung ẩn theo.</param>
        public void Show(ClanWarPanelState panel, bool playVisible)
        {
            if (!panel.OnField || !playVisible)
            {
                if (Root.activeSelf) Root.SetActive(false);
                return;
            }
            if (!Root.activeSelf) Root.SetActive(true);
            long now = panel.Clock();
            ClanWarStatus s = panel.Status;
            var sig = new Signature(s, now);
            if (_hasDrawn && sig.Equals(_drawn)) return;
            _drawn = sig;
            _hasDrawn = true;

            if (s == null)
            {
                _phase.text = ClanWarText.Title;
                _clock.text = "";
                _clanLabel.text = L.T("common.text.loading");
                _clanValue.text = _mineLabel.text = _mineValue.text = _status.text = "";
                return;
            }
            // Giai đoạn theo giờ (gói tới mỗi 5 giây): sang Tàn Sát, hết giờ thì khung đổi ngay.
            ClanWarPhase phase = ClanWarRules.PhaseAt(s, now);
            _phase.text = ClanWarText.PhaseName(phase);
            _clock.text = ClanWarText.Clock(s, now);
            _clock.color = phase == ClanWarPhase.Slaughter || phase == ClanWarPhase.Boss ? Spec.Clock : Spec.ClockEnded;
            _clanLabel.text = ClanWarText.ClanLabel(s, now);
            _clanValue.text = ClanWarText.ClanValue(s, now);
            _mineLabel.text = ClanWarText.MineLabel;
            _mineValue.text = ClanWarText.MineValue(s, now);
            long shield = ClanWarRules.ProtectionSecondsLeft(s, now);
            if (shield > 0)
            {
                _status.text = ClanWarText.ProtectionLine(shield);
                _status.color = Spec.Protected;
            }
            else
            {
                _status.text = ClanWarText.StreakLine(s, now);
                _status.color = ClanWarRules.StreakPays(s.Streak) ? Spec.StreakPaying : Spec.Streak;
            }
        }

        /// <summary>Những gì chữ của khung phụ thuộc: chỉ vẽ lại khi trạng thái hay số giây hiện đổi.</summary>
        readonly struct Signature : IEquatable<Signature>
        {
            readonly ClanWarStatus _status;
            readonly ClanWarPhase _phase;
            readonly long _left, _shield;
            readonly ulong _clanDamage, _myDamage;
            readonly uint _clanPoints, _myPoints;
            readonly int _streak, _bossRank, _pkRank;

            public Signature(ClanWarStatus s, long now)
            {
                _status = s;
                _phase = s != null ? ClanWarRules.PhaseAt(s, now) : ClanWarPhase.Closed;
                _left = s != null ? ClanWarRules.PhaseSecondsLeft(s, now) : 0;
                _shield = s != null ? ClanWarRules.ProtectionSecondsLeft(s, now) : 0;
                _clanDamage = s?.ClanDamage ?? 0;
                _myDamage = s?.MyDamage ?? 0;
                _clanPoints = s?.ClanPoints ?? 0;
                _myPoints = s?.MyPoints ?? 0;
                _streak = s?.Streak ?? 0;
                _bossRank = s?.ClanBossRank ?? 0;
                _pkRank = s?.ClanPkRank ?? 0;
            }

            public bool Equals(Signature o) =>
                ReferenceEquals(_status, o._status) && _phase == o._phase && _left == o._left && _shield == o._shield && _clanDamage == o._clanDamage
                && _myDamage == o._myDamage && _clanPoints == o._clanPoints && _myPoints == o._myPoints && _streak == o._streak && _bossRank == o._bossRank
                && _pkRank == o._pkRank;

            public override bool Equals(object obj) => obj is Signature o && Equals(o);

            public override int GetHashCode() => (int)(_left ^ _shield ^ (long)_clanPoints ^ _streak);
        }
    }
}
