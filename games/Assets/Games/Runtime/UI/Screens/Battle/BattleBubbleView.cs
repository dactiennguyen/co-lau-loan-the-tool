using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using K = Games.Core.Specs.BattleLayoutSpec.Bubble;
using V = Games.UI.Specs.BattleUiSpec.Bubble;

namespace Games.UI.Screens
{
    // docs/app/battle-ui.md#bong-bóng-chat-commhsqch
    sealed class BattleBubbleView
    {
        readonly RectTransform _root;
        readonly Image _box, _tail;
        readonly Text _text;
        readonly BattleBubble _model = new BattleBubble();
        int _playerX, _playerTop, _width, _stageWidth;

        public BattleBubbleView(Transform parent)
        {
            _root = Bu.Node(parent, "Chat Bubble");
            _box = Bu.Nine(_root, "Box", V.Box, V.Slice, 0, 0, 0, 0);
            _tail = Bu.Img(_root, "Tail", V.Tail, 0, 0);
            _text = Bu.Txt(_root, "Text", "", V.Font, Color.black, TextAnchor.UpperCenter, 0, 0, 0, 0, Bu.Body);
            _text.horizontalOverflow = HorizontalWrapMode.Wrap;
            _text.verticalOverflow = VerticalWrapMode.Overflow;
            _root.gameObject.SetActive(false);
        }

        public void Move(int playerX, int playerTop, int opponentX, int opponentW, int stageWidth)
        {
            _playerX = playerX;
            _playerTop = playerTop;
            _width = BattleBubble.Width(playerX, opponentX, opponentW);
            _stageWidth = stageWidth;
            Present();
        }

        public void Say(string text, int side)
        {
            _model.Say(text, side);
            Present();
        }

        public void Step() => _model.Step();

        public void Present()
        {
            _root.gameObject.SetActive(_model.Visible);
            if (!_model.Visible) return;
            int wrap = BattleBubble.Wrap(_width);
            _text.text = _model.Text;
            int h = BattleBubble.Height(Lines(wrap));
            (int x, int y, int tx, int ty) = BattleBubble.Place(_playerX, _playerTop, _width, h, _model.Side, _stageWidth);
            Bu.Box(_box.rectTransform, x, y, _width, h);
            Vector2 tail = Bu.Art != null ? Bu.Art.Size(V.Tail) : Vector2.zero;
            Bu.Box(_tail.rectTransform, tx - tail.x / 2, ty, tail.x, tail.y);
            Bu.Box(_text.rectTransform, x + K.TextX, y + K.TextY, wrap, h - K.TextY);
        }

        int Lines(int wrap)
        {
            TextGenerationSettings settings = _text.GetGenerationSettings(new Vector2(wrap * Bu.S, 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            TextGenerator gen = _text.cachedTextGeneratorForLayout;
            gen.Populate(_text.text, settings);
            return Mathf.Max(1, gen.lineCount);
        }
    }
}
