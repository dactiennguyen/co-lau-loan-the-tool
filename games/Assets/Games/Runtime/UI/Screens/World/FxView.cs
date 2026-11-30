using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed class FxView
    {
        readonly RectTransform root;
        readonly List<RawImage> pieces = new List<RawImage>();
        readonly FxSheet sheet;
        readonly Texture2D texture;
        readonly float unit;
        FxAction lastAction;
        int lastStep;
        bool lastFlip, shown;

        public FxView(string name, Transform parent, FxSheet sheet, Texture2D texture, float unit)
        {
            this.sheet = sheet;
            this.texture = texture;
            this.unit = unit;
            root = UiKit.Node(name, parent);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(0, 1);
            root.sizeDelta = Vector2.zero;
        }

        public RectTransform Root => root;
        public FxSheet Sheet => sheet;

        public void Show(FxAction action, int step, bool flip)
        {
            if (shown && action == lastAction && step == lastStep && flip == lastFlip) return;
            shown = true;
            lastAction = action;
            lastStep = step;
            lastFlip = flip;
            int used = 0;
            if (action != null && texture != null && step >= 0 && step < action.steps.Length)
            {
                foreach (FxPiece p in action.steps[step])
                {
                    FxFrame f = sheet.frames[p.frame];
                    if (f.width == 0 || f.height == 0) continue;
                    RawImage img = Piece(used++);
                    float u = f.x / (float)texture.width, v = 1 - (f.y + f.height) / (float)texture.height;
                    float uw = f.width / (float)texture.width, vh = f.height / (float)texture.height;
                    float x = p.dx;
                    if (flip)
                    {
                        x = action.width - p.dx - f.width;
                        img.uvRect = new Rect(u + uw, v, -uw, vh);
                    }
                    else img.uvRect = new Rect(u, v, uw, vh);
                    img.rectTransform.sizeDelta = new Vector2(f.width, f.height) * (FxViewSpec.PixelScale * unit);
                    img.rectTransform.anchoredPosition = new Vector2(x, -p.dy) * (FxViewSpec.PixelScale * unit);
                }
            }
            for (int i = 0; i < pieces.Count; i++) pieces[i].enabled = i < used;
        }

        RawImage Piece(int i)
        {
            while (pieces.Count <= i)
            {
                var img = new GameObject("Piece", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage)).GetComponent<RawImage>();
                img.rectTransform.SetParent(root, false);
                img.rectTransform.anchorMin = img.rectTransform.anchorMax = img.rectTransform.pivot = new Vector2(0, 1);
                img.texture = texture;
                img.raycastTarget = false;
                pieces.Add(img);
            }
            return pieces[i];
        }

        public void Place(float x, float y) => root.anchoredPosition = new Vector2(x, -y) * unit;
    }
}
