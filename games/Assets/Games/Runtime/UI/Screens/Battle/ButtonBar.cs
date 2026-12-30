using System;
using Games.Core.Battle.Presentation;
using Games.Core.Skills;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ButtonsView = Games.UI.Specs.BattleViewSpec.Buttons;
using ButtonsLayout = Games.Core.Battle.Presentation.BattleLayoutSpec.Buttons;
using ButtonMode = Games.UI.Specs.BattleViewSpec.ButtonMode;
using PortraitView = Games.UI.Specs.BattleViewSpec.Portrait;

namespace Games.UI.Screens
{
    sealed class ButtonBar
    {
        readonly Image[] _main = new Image[3];
        readonly Text[] _labels = new Text[3];
        readonly Image _chat, _settings;
        readonly Text _chatLabel;
        readonly bool _portrait;
        readonly RectTransform _root;
        // Nút Đánh hộ (AllowAssist); null: trận không có nút này.
        Image _assist;
        Text _assistLabel;
        bool _auto, _noBag;
        int _mode = -1;
        int _width, _height;
        float _safeInset;

        public event Action Skill, Bag, Surrender, Auto, Assist, Chat, Settings;

        public ButtonBar(Transform leftEdge, Transform rightEdge, int width, int height, bool autoFight, float safeInset = 0, bool portrait = false)
        {
            _auto = autoFight;
            _portrait = portrait;
            RectTransform root = _root = UiKit.Node(leftEdge, "Buttons");
            RectTransform right = UiKit.Node(rightEdge, "Buttons");
            for (int i = 0; i < _main.Length; i++)
            {
                int k = i;
                bool auto = i == 0 && _auto;
                string key = auto ? ButtonsView.Auto : ButtonsView.Main[i];
                _main[i] = UiKit.Img(root, key, UiArt.Battle, key, 0, 0, ButtonsLayout.Size, ButtonsLayout.Size);
                UiKit.Down(_main[i], () => Press(k));
                _labels[i] = Label(root, key, auto ? ButtonsView.AutoLabel : ButtonsView.Labels[i]);
            }
            _chat = UiKit.Img(right, ButtonsView.Chat, UiArt.Battle, ButtonsView.Chat, 0, 0, ButtonsLayout.Small, ButtonsLayout.Small);
            UiKit.Click(_chat, () => Chat?.Invoke());
            if (portrait)
                _chatLabel = Label(right, ButtonsView.Chat, ButtonsView.ChatLabel);
            _settings = UiKit.Img(right, ButtonsView.Settings, UiArt.Battle, ButtonsView.Settings, 0, 0, ButtonsLayout.Small, ButtonsLayout.Small);
            UiKit.Click(_settings, () => Settings?.Invoke());
            Layout(width, height, safeInset);
        }

        static Text Label(Transform parent, string key, string text) => UiKit.Txt(parent, key + " Label", text,
            TextStyle.Heading(ButtonsView.LabelFont, Color.white, TextAnchor.UpperCenter).WithFont(UiArt.Title).Outlined(1), 0, 0, 2 * ButtonsLayout.Size, ButtonsLayout.Size / 2f);

        // docs/app/auto-fight-original.md#đánh-hộ
        /// <summary>Trận đánh quái: thêm nút "Đánh hộ" ở ô đầu, trước Kỹ năng (ngang: trên cùng cột; dọc: bên trái hàng, ba nút gốc lùi một
        /// ô vì nút trò chuyện đã ẩn), hiện khi đang đánh tay. Bản làm lại, game gốc không có.</summary>
        /// <param name="label">chữ của nút; null: "Đánh hộ".</param>
        public void AllowAssist(string label = null)
        {
            if (_assist != null) return;
            _assist = UiKit.Img(_root, ButtonsView.Assist, UiArt.Battle, ButtonsView.Assist, 0, 0, ButtonsLayout.Size, ButtonsLayout.Size);
            UiKit.Down(_assist, () => Assist?.Invoke());
            _assistLabel = Label(_root, ButtonsView.Assist, label ?? ButtonsView.AssistLabel);
            ShowAssist();
            Layout(_width, _height, _safeInset);
        }

        void ShowAssist()
        {
            if (_assist == null) return;
            _assist.gameObject.SetActive(!_auto);
            _assistLabel.gameObject.SetActive(!_auto);
        }

        public RectTransform SettingsButton => _settings.rectTransform;

        /// <summary>Đỉnh nút cài đặt so với đỉnh vùng game; âm khi nút lên cạnh tai thỏ.</summary>
        public int SettingsTop { get; private set; }

        /// <summary>Ẩn nút trò chuyện (trận đánh quái: không có ai để nói, chủ game bỏ nút). Bản làm lại, game gốc luôn hiện.</summary>
        public void HideChat()
        {
            _chat.gameObject.SetActive(false);
            if (_chatLabel != null) _chatLabel.gameObject.SetActive(false);
        }

        /// <summary>Bỏ nút Túi đồ (Thập Nhị Ải không dùng được vật phẩm), Đầu hàng lùi vào chỗ của nó.</summary>
        public void HideBag()
        {
            _noBag = true;
            _main[ButtonsView.Bag].gameObject.SetActive(false);
            _labels[ButtonsView.Bag].gameObject.SetActive(false);
            Layout(_width, _height, _safeInset);
        }

        /// <summary>Nút thứ <paramref name="i"/> đứng ở ô nào trong cột hay hàng bốn nút.</summary>
        int Slot(int i, bool withAssist) => (withAssist ? i + 1 : i) - (_noBag && i > ButtonsView.Bag ? 1 : 0);

        public void Layout(int width, int height, float safeInset = 0)
        {
            (_width, _height, _safeInset) = (width, height, safeInset);
            if (_portrait)
            {
                LayoutPortrait(width, height);
                return;
            }
            int left = BattleGeometry.ButtonLeft(safeInset);
            bool withAssist = _assist != null;
            for (int i = 0; i < _main.Length; i++)
            {
                int slot = Slot(i, withAssist);
                Place(_main[i], _labels[i], left, BattleGeometry.ButtonTop(height, slot, withAssist), BattleGeometry.LabelTop(height, slot, withAssist));
            }
            if (withAssist) Place(_assist, _assistLabel, left, BattleGeometry.ButtonTop(height, 0, true), BattleGeometry.LabelTop(height, 0, true));
            UiKit.Box(_chat.rectTransform, BattleGeometry.ChatX(width), 0, ButtonsLayout.Small, ButtonsLayout.Small);
            UiKit.Box(_settings.rectTransform, BattleGeometry.SettingsX(width), 0, ButtonsLayout.Small, ButtonsLayout.Small);
        }

        static void Place(Image button, Text label, int x, int top, int labelTop)
        {
            UiKit.Box(button.rectTransform, x, top, ButtonsLayout.Size, ButtonsLayout.Size);
            UiKit.Box(label.rectTransform, x + ButtonsLayout.LabelX - ButtonsLayout.Size, labelTop, 2 * ButtonsLayout.Size, ButtonsLayout.Size / 2f);
        }

        // docs/remake/portrait-mode.md#trận-đánh
        void LayoutPortrait(int width, int height)
        {
            int top = BattlePortrait.ButtonTop(height), labelTop = BattlePortrait.LabelTop(height);
            for (int i = 0; i < _main.Length; i++)
                Place(_main[i], _labels[i], _assist != null ? BattlePortrait.SlotX(width, Slot(i, true)) : BattlePortrait.ButtonX(width, i), top, labelTop);
            if (_assist != null) Place(_assist, _assistLabel, BattlePortrait.SlotX(width, 0), top, labelTop);
            int chat = BattlePortrait.ChatX(width);
            UiKit.Box(_chat.rectTransform, chat + PortraitView.ChatInset, top + PortraitView.ChatInset, ButtonsLayout.Small, ButtonsLayout.Small);
            UiKit.Box(_chatLabel.rectTransform, chat + ButtonsLayout.LabelX - ButtonsLayout.Size, labelTop, 2 * ButtonsLayout.Size, ButtonsLayout.Size / 2f);
            int settings = BattlePortrait.SettingsX(width);
            SettingsTop = BattlePortrait.SettingsTop(StageSize.TopInset(settings, width));
            UiKit.Box(_settings.rectTransform, settings, SettingsTop, ButtonsLayout.Small, ButtonsLayout.Small);
        }

        void Press(int i)
        {
            if (i == 0 && _auto) Auto?.Invoke();
            else if (i == 0) Skill?.Invoke();
            else if (i == 1) Bag?.Invoke();
            else Surrender?.Invoke();
        }

        public int Mode => _mode < 0 ? ButtonMode.Theirs : _mode;

        public void SetMode(int mode)
        {
            if (mode == _mode) return;
            _mode = mode;
            for (int i = _auto ? 1 : 0; i < _main.Length; i++) Paint(i, Enabled(i, mode));
        }

        public static bool Enabled(int button, int mode) => button == ButtonsView.Surrender ? mode != ButtonMode.Off : mode == ButtonMode.Mine;

        public static bool Toasts(int button, int mode) => !Enabled(button, mode) && mode == ButtonMode.Theirs;

        void Paint(int i, bool on, string key = null)
        {
            Sprite s = BattleArt.Load() != null ? BattleArt.Load().Get(key ?? (on ? ButtonsView.Main[i] : ButtonsView.Disabled[i])) : null;
            if (s != null) _main[i].sprite = s;
            float ink = on ? 1 : ButtonsView.DisabledInk;
            _labels[i].color = new Color(ink, ink, ink, 1);
        }

        // docs/app/battle-screen.md#nút-trong-trận-comgtsqad
        public void SetAuto(bool on)
        {
            _auto = on;
            _labels[0].text = on ? ButtonsView.AutoLabel : ButtonsView.Labels[0];
            if (on) Paint(0, true, ButtonsView.Auto);
            else Paint(0, Enabled(0, Mode));
            ShowAssist();
        }

        public void SetKind(int kind)
        {
            bool leave = kind == BattleSkillSpec.Kind.NoSkills;
            _labels[2].text = leave ? ButtonsView.Leave : ButtonsView.Labels[2];
            for (int i = 0; i < 2; i++)
            {
                _main[i].gameObject.SetActive(!leave);
                _labels[i].gameObject.SetActive(!leave);
            }
        }

    }
}
