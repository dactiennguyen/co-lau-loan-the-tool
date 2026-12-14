using Games.Core.Battle.Presentation;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using BubbleLayout = Games.Core.Battle.Presentation.BattleLayoutSpec.Bubble;
using BubbleUi = Games.UI.Specs.BattleUiSpec.Bubble;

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
            _root = UiKit.Node(parent, "Chat Bubble");
            _box = UiKit.Nine(_root, "Box", UiArt.Battle, BubbleUi.Box, BubbleUi.Slice, 0, 0, 0, 0);
            _tail = UiKit.Img(_root, "Tail", UiArt.Battle, BubbleUi.Tail, 0, 0);
            _text = UiKit.Txt(_root, "Text", "", TextStyle.Heading(BubbleUi.Font, Color.black, TextAnchor.UpperCenter).WithFont(UiArt.Body), 0, 0, 0, 0);
            // Câu chat của người khác: không đọc thẻ <color>, <size> (chữ hiện nguyên văn).
            _text.supportRichText = false;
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
            UiKit.Box(_box.rectTransform, x, y, _width, h);
            Vector2 tail = BattleArt.Load() != null ? BattleArt.Load().Size(BubbleUi.Tail) : Vector2.zero;
            UiKit.Box(_tail.rectTransform, tx - tail.x / 2, ty, tail.x, tail.y);
            UiKit.Box(_text.rectTransform, x + BubbleLayout.TextX, y + BubbleLayout.TextY, wrap, h - BubbleLayout.TextY);
        }

        int Lines(int wrap)
        {
            TextGenerationSettings settings = _text.GetGenerationSettings(new Vector2(wrap * HudStageSpec.Scale, 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            TextGenerator gen = _text.cachedTextGeneratorForLayout;
            gen.Populate(_text.text, settings);
            return Mathf.Max(1, gen.lineCount);
        }
    }
}
