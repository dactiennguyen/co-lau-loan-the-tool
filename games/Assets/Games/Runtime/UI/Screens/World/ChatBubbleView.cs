using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Chat;
using Games.Core.Common;
using Games.Core.Map;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    // docs/app/map-players.md#bóng-chat-trên-bản-đồ
    sealed class ChatBubbleView
    {
        static readonly Color Ink = UiColor.Of(Palette.Black);

        public readonly ChatBubble Bubble = new ChatBubble();
        readonly RectTransform _root;
        readonly float _unit;
        readonly Font _font;
        readonly List<Text> _lines = new List<Text>();
        readonly Image _frame;
        readonly RawImage _tail;
        Text _probe;
        string _shown;
        int _variant = -1;

        public ChatBubbleView(RectTransform parent, float unit)
        {
            _unit = unit;
            _font = HudArt.Load() is HudArt fonts ? fonts.body : null;
            _root = UiKit.Node("ChatBubble", parent);
            _root.anchorMin = _root.anchorMax = _root.pivot = new Vector2(0, 1);
            _root.sizeDelta = Vector2.zero;
            _frame = UiKit.Image("Frame", _root, Color.white);
            _frame.raycastTarget = false;
            _frame.rectTransform.anchorMin = _frame.rectTransform.anchorMax = _frame.rectTransform.pivot = new Vector2(0, 1);
            _tail = new GameObject("Tail", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
            _tail.rectTransform.SetParent(_root, false);
            _tail.rectTransform.anchorMin = _tail.rectTransform.anchorMax = _tail.rectTransform.pivot = new Vector2(0, 1);
            _tail.raycastTarget = false;
            _root.gameObject.SetActive(false);
        }

        public RectTransform Root => _root;
        public IReadOnlyList<Text> Lines => _lines;

        public void Place(float anchorX, float above, int variant)
        {
            string text = Bubble.Text;
            if (text == null)
            {
                if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
                _shown = null;
                return;
            }
            _root.SetAsLastSibling();
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            if (text != _shown || variant != _variant) Build(text, variant);
            _root.anchoredPosition = new Vector2(ChatBubble.AnchorFromLeft(anchorX) - PhysicsSpec.Width / 2, Mathf.RoundToInt(above)) * _unit;
        }

        void Build(string text, int variant)
        {
            _shown = text;
            _variant = variant;
            MapExtraArt art = MapExtraArt.Load();
            Texture2D body = art != null && variant < art.bubbles.Length ? art.bubbles[variant] : null;
            Texture2D tail = art != null && variant < art.tails.Length ? art.tails[variant] : null;
            Sprite patch = art != null ? art.NinePatch(body, ChatBubbleSpec.Border) : null;
            if (patch != null)
            {
                _frame.sprite = patch;
                _frame.type = Image.Type.Sliced;
                _frame.pixelsPerUnitMultiplier = MapExtraViewSpec.BubbleTexelsPerUnit / _unit;
                _frame.color = Color.white;
            }
            List<string> lines = ChatBubble.Wrap(text, Measure, ChatBubbleSpec.Width - ChatBubbleSpec.WrapTrim);
            (int left, int top, int width, int height) = ChatBubble.Frame(0, 0, lines.Count, ChatBubbleSpec.LineHeight);
            _frame.rectTransform.anchoredPosition = new Vector2(left, -top) * _unit;
            _frame.rectTransform.sizeDelta = new Vector2(width, height) * _unit;
            (int tailLeft, int tailTop) = ChatBubble.Tail(0, 0);
            _tail.texture = tail;
            _tail.enabled = tail != null;
            _tail.rectTransform.anchoredPosition = new Vector2(tailLeft, -tailTop) * _unit;
            _tail.rectTransform.sizeDelta = new Vector2(ChatBubbleSpec.TailWidth, ChatBubbleSpec.TailHeight) * _unit;
            _tail.rectTransform.SetAsLastSibling();
            foreach (Text t in _lines) Object.Destroy(t.gameObject);
            _lines.Clear();
            (int textLeft, int textTop, int textWidth) = ChatBubble.TextBox(left, top);
            for (int i = 0; i < lines.Count; i++)
            {
                Text t = Label("Line " + i, lines[i]);
                t.rectTransform.anchoredPosition = new Vector2(textLeft, -(textTop + i * ChatBubbleSpec.LineHeight)) * _unit;
                t.rectTransform.sizeDelta = new Vector2(textWidth, ChatBubbleSpec.LineHeight) * _unit;
                _lines.Add(t);
            }
        }

        float Measure(string s)
        {
            if (_probe == null)
            {
                _probe = Label("Probe", "");
                _probe.color = Color.clear;
            }
            _probe.text = s;
            return _probe.cachedTextGeneratorForLayout.GetPreferredWidth(s, _probe.GetGenerationSettings(Vector2.zero)) / _probe.pixelsPerUnit / _unit;
        }

        Text Label(string name, string text)
        {
            Text t = UiKit.Label(name, _root, text, TextStyle.Body(Mathf.RoundToInt(ChatBubbleSpec.FontSize * _unit), Ink, TextAnchor.UpperCenter));
            if (_font != null) t.font = _font;
            t.raycastTarget = false;
            // Chữ của người chơi khác: tắt rich text để "<size=300>…" không phủ màn hay làm bóng vô hình. Probe của Measure cũng
            // dựng ở đây nên bề rộng đo khớp chữ vẽ (thẻ tính như chữ thường khi xuống dòng).
            t.supportRichText = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = t.rectTransform.pivot = new Vector2(0, 1);
            return t;
        }

        public static float AnchorAbove(CharacterRig rig) => rig == null ? PhysicsSpec.Height : rig.FrameTopAbove;
    }
}
