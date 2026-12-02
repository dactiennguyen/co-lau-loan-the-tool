using System;
using System.Collections.Generic;
using System.Text;
using Games.Core.Specs;

namespace Games.Core.World
{
    // docs/app/map-players.md#bóng-chat-trên-bản-đồ
    public sealed class ChatBubble
    {
        readonly List<string> _queue = new List<string>();

        public string Text { get; private set; }
        public int Left { get; private set; }
        public int Queued => _queue.Count;

        public void Say(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (_queue.Count >= ChatBubbleSpec.QueueMax) _queue.RemoveAt(0);
            _queue.Add(text);
        }

        public void Tick()
        {
            if (Text != null)
            {
                if (--Left <= 0) Text = null;
                return;
            }
            if (_queue.Count == 0) return;
            Text = _queue[0];
            _queue.RemoveAt(0);
            Left = ChatBubbleSpec.Ticks;
        }

        public static int Variant(bool self, int ownClan, int otherClan) =>
            self ? ChatBubbleSpec.Self : ownClan > 0 && otherClan == ownClan ? ChatBubbleSpec.Clan : ChatBubbleSpec.Other;

        public static List<string> Wrap(string text, Func<string, float> width, float max)
        {
            var lines = new List<string>();
            foreach (string paragraph in (text ?? "").Replace("\r", "").Split('\n'))
            {
                var line = new StringBuilder();
                foreach (string word in paragraph.Split(' '))
                {
                    string next = line.Length == 0 ? word : line + " " + word;
                    if (line.Length > 0 && width(next) > max)
                    {
                        lines.Add(line.ToString());
                        line.Clear();
                        next = word;
                    }
                    while (next.Length > 1 && width(next) > max)
                    {
                        int cut = next.Length - 1;
                        while (cut > 1 && width(next.Substring(0, cut)) > max) cut--;
                        lines.Add(next.Substring(0, cut));
                        next = next.Substring(cut);
                    }
                    line.Clear().Append(next);
                }
                lines.Add(line.ToString());
            }
            return lines;
        }

        public static int AnchorFromLeft(float frameCenterX) => (int)Math.Floor(frameCenterX + PhysicsSpec.Width / 2);

        public static int Height(int lines, int lineHeight) => lines * lineHeight + ChatBubbleSpec.HeightPad;

        public static (int left, int top, int width, int height) Frame(int x, int y, int lines, int lineHeight)
        {
            int h = Height(lines, lineHeight);
            return (x - ChatBubbleSpec.Width / 2, y - h, ChatBubbleSpec.Width, h);
        }

        // docs/app/map-players.md#đuôi-bóng-chat
        public static (int left, int top) Tail(int x, int y) => (x, y - ChatBubbleSpec.TailRaise);

        public static (int left, int top, int width) TextBox(int frameLeft, int frameTop) =>
            (frameLeft + ChatBubbleSpec.TextLeft, frameTop + ChatBubbleSpec.TextTop, ChatBubbleSpec.Width - ChatBubbleSpec.WrapTrim);
    }
}
