using System;
using Games.Core.Battle;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Games.Core.Specs;
using B = Games.UI.Specs.BattleViewSpec.Buttons;
using L = Games.Core.Specs.BattleLayoutSpec.Buttons;
using M = Games.UI.Specs.BattleViewSpec.ButtonMode;
using P = Games.UI.Specs.BattleViewSpec.Portrait;

namespace Games.UI.Screens
{
    sealed class ButtonBar
    {
        readonly Image[] _main = new Image[3];
        readonly Text[] _labels = new Text[3];
        readonly Image _chat, _settings;
        readonly Text _chatLabel;
        readonly bool _portrait;
        bool _auto;
        int _mode = -1;

        public event Action Skill, Bag, Surrender, Auto, Chat, Settings;

        public ButtonBar(Transform leftEdge, Transform rightEdge, int width, int height, bool autoFight, float safeInset = 0, bool portrait = false)
        {
            _auto = autoFight;
            _portrait = portrait;
            RectTransform root = Bu.Node(leftEdge, "Buttons");
            RectTransform right = Bu.Node(rightEdge, "Buttons");
            for (int i = 0; i < _main.Length; i++)
            {
                int k = i;
                bool auto = i == 0 && _auto;
                string key = auto ? B.Auto : B.Main[i];
                _main[i] = Bu.Img(root, key, key, 0, 0, L.Size, L.Size);
                Hu.Down(_main[i], () => Press(k));
                _labels[i] = Bu.Txt(root, key + " Label", auto ? B.AutoLabel : B.Labels[i], B.LabelFont, Color.white, TextAnchor.UpperCenter, 0, 0, 2 * L.Size,
                    L.Size / 2f, Bu.Title, 1);
            }
            _chat = Bu.Img(right, B.Chat, B.Chat, 0, 0, L.Small, L.Small);
            Hu.Click(_chat, () => Chat?.Invoke());
            if (portrait)
                _chatLabel = Bu.Txt(right, B.Chat + " Label", B.ChatLabel, B.LabelFont, Color.white, TextAnchor.UpperCenter, 0, 0, 2 * L.Size, L.Size / 2f,
                    Bu.Title, 1);
            _settings = Bu.Img(right, B.Settings, B.Settings, 0, 0, L.Small, L.Small);
            Hu.Click(_settings, () => Settings?.Invoke());
            Layout(width, height, safeInset);
        }

        public RectTransform SettingsButton => _settings.rectTransform;

        public void Layout(int width, int height, float safeInset = 0)
        {
            if (_portrait)
            {
                LayoutPortrait(width, height);
                return;
            }
            int left = BattleGeometry.ButtonLeft(safeInset);
            for (int i = 0; i < _main.Length; i++)
            {
                Bu.Box(_main[i].rectTransform, left, BattleGeometry.ButtonTop(height, i), L.Size, L.Size);
                Bu.Box(_labels[i].rectTransform, left + L.LabelX - L.Size, BattleGeometry.LabelTop(height, i), 2 * L.Size, L.Size / 2f);
            }
            Bu.Box(_chat.rectTransform, BattleGeometry.ChatX(width), 0, L.Small, L.Small);
            Bu.Box(_settings.rectTransform, BattleGeometry.SettingsX(width), 0, L.Small, L.Small);
        }

        // docs/remake/portrait-mode.md#trận-đánh
        void LayoutPortrait(int width, int height)
        {
            int top = BattlePortrait.ButtonTop(height), labelTop = BattlePortrait.LabelTop(height);
            for (int i = 0; i < _main.Length; i++)
            {
                int x = BattlePortrait.ButtonX(width, i);
                Bu.Box(_main[i].rectTransform, x, top, L.Size, L.Size);
                Bu.Box(_labels[i].rectTransform, x + L.LabelX - L.Size, labelTop, 2 * L.Size, L.Size / 2f);
            }
            int chat = BattlePortrait.ChatX(width);
            Bu.Box(_chat.rectTransform, chat + P.ChatInset, top + P.ChatInset, L.Small, L.Small);
            Bu.Box(_chatLabel.rectTransform, chat + L.LabelX - L.Size, labelTop, 2 * L.Size, L.Size / 2f);
            Bu.Box(_settings.rectTransform, BattlePortrait.SettingsX(width), 0, L.Small, L.Small);
        }

        void Press(int i)
        {
            if (i == 0 && _auto) Auto?.Invoke();
            else if (i == 0) Skill?.Invoke();
            else if (i == 1) Bag?.Invoke();
            else Surrender?.Invoke();
        }

        public int Mode => _mode < 0 ? M.Theirs : _mode;

        public void SetMode(int mode)
        {
            if (mode == _mode) return;
            _mode = mode;
            for (int i = _auto ? 1 : 0; i < _main.Length; i++) Paint(i, Enabled(i, mode));
        }

        public static bool Enabled(int button, int mode) => button == B.Surrender ? mode != M.Off : mode == M.Mine;

        public static bool Toasts(int button, int mode) => !Enabled(button, mode) && mode == M.Theirs;

        void Paint(int i, bool on, string key = null)
        {
            Sprite s = Bu.Art != null ? Bu.Art.Get(key ?? (on ? B.Main[i] : B.Disabled[i])) : null;
            if (s != null) _main[i].sprite = s;
            float ink = on ? 1 : B.DisabledInk;
            _labels[i].color = new Color(ink, ink, ink, 1);
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public void SetAuto(bool on)
        {
            _auto = on;
            _labels[0].text = on ? B.AutoLabel : B.Labels[0];
            if (on) Paint(0, true, B.Auto);
            else Paint(0, Enabled(0, Mode));
        }

        public void SetKind(int kind)
        {
            bool leave = kind == BattleSkillSpec.Kind.NoSkills;
            _labels[2].text = leave ? B.Leave : B.Labels[2];
            for (int i = 0; i < 2; i++)
            {
                _main[i].gameObject.SetActive(!leave);
                _labels[i].gameObject.SetActive(!leave);
            }
        }

    }
}
