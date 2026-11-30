using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using B = Games.UI.Specs.BattleViewSpec.Buttons;
using O = Games.UI.Specs.BattleViewSpec.Open;

namespace Games.UI.Screens
{
    sealed class ButtonBar
    {
        readonly Image[] _main = new Image[3];
        readonly Text _leaveLabel;
        readonly Image _auto;
        bool _enabled = true;

        public event Action Skill, Bag, Surrender, Auto, Chat, Settings;

        public ButtonBar(Transform leftEdge, Transform rightEdge, float width)
        {
            RectTransform root = Bu.Node(leftEdge, "Buttons");
            RectTransform right = Bu.Node(rightEdge, "Buttons");
            for (int i = 0; i < _main.Length; i++)
            {
                int k = i;
                _main[i] = Button(root, B.Main[i], B.Main[i], B.Labels[i], O.ButtonX, O.ButtonY[i], B.Size, () => Press(k));
            }
            _leaveLabel = _main[2].transform.parent.Find(B.Main[2] + " Label").GetComponent<Text>();
            _auto = Button(root, B.Auto, B.Auto, B.AutoLabel, O.ButtonX, O.AutoY, B.Size, () => Auto?.Invoke());
            Image chat = Bu.Img(right, B.Chat, B.Chat, width - B.ChatRight - B.SmallSize, 0, B.SmallSize, B.SmallSize);
            Hu.Click(chat, () => Chat?.Invoke());
            Image settings = Bu.Img(right, B.Settings, B.Settings, width - O.SettingsRight - B.SmallSize / 2f, O.SettingsY - B.SmallSize / 2f, B.SmallSize, B.SmallSize);
            Hu.Click(settings, () => Settings?.Invoke());
            SettingsButton = settings.rectTransform;
        }

        public RectTransform SettingsButton { get; }

        static Image Button(RectTransform root, string name, string key, string label, float cx, float cy, float size, Action click)
        {
            Image img = Bu.Img(root, name, key, cx - size / 2, cy - size / 2, size, size);
            Hu.Click(img, click);
            Bu.Txt(root, name + " Label", label, B.LabelFont, Color.white, TextAnchor.MiddleCenter, cx - size, cy + O.LabelDrop - size / 4, size * 2, size / 2, Bu.Title, 1);
            return img;
        }

        void Press(int i)
        {
            if (i == 0) Skill?.Invoke();
            else if (i == 1) Bag?.Invoke();
            else Surrender?.Invoke();
        }

        public bool Enabled => _enabled;

        public void SetEnabled(bool all)
        {
            _enabled = all;
            for (int i = 0; i < 2; i++)
            {
                Sprite s = Bu.Art != null ? Bu.Art.Get(all ? B.Main[i] : B.Disabled[i]) : null;
                if (s != null) _main[i].sprite = s;
            }
        }

        public void SetLeave(bool leave) => _leaveLabel.text = leave ? B.Leave : B.Labels[2];

        public Image AutoButton => _auto;
    }
}
