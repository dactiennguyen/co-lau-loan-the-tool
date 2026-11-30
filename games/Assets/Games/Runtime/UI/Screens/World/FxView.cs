using System.Collections.Generic;
using Games.Core.Art;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Vẽ một bước của động tác <c>.fx</c> (<see cref="FxSheet"/>) bằng RawImage: mỗi mảnh là khung cắt trên tấm, đặt ở (dx, dy)
    /// trong hộp động tác, như <c>com.mh.sqdx.a(sql, …)</c>. Tấm là bản ×2 nên một điểm ảnh tấm là nửa đơn vị stage
    /// (<see cref="PixelScale"/>, như nhân vật và ô bản đồ). Lật ngang là lật cả hộp. Gốc của <see cref="Root"/> là góc
    /// trên-trái hộp.
    /// </summary>
    sealed class FxView
    {
        /// <summary>Đơn vị stage cho một điểm ảnh tấm (<c>sqdx.c</c> = 2). Frida 30/11: <c>sqdx.c</c> = 2 ở mọi NPC, quái, cổng của M1; C × D của <c>sqfa</c> = hộp ÷ 2 (Hương Lão 94 × 138 → 47 × 69). [Đo Frida]</summary>
        public const float PixelScale = 0.5f;

        readonly RectTransform root;
        readonly List<RawImage> pieces = new List<RawImage>();
        readonly FxSheet sheet;
        readonly Texture2D texture;
        readonly float unit;
        FxAction lastAction;
        int lastStep;
        bool lastFlip, shown;

        /// <param name="unit">Đơn vị giao diện cho một đơn vị stage (MapView.Scale).</param>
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

        /// <summary>Vẽ bước <paramref name="step"/> của <paramref name="action"/> (−1: không vẽ gì).</summary>
        public void Show(FxAction action, int step, bool flip)
        {
            // NPC và cổng gọi mỗi tick (25 lần/giây) dù bước chưa đổi: bỏ qua để khỏi làm bẩn lưới vẽ của uGUI.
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
                    img.rectTransform.sizeDelta = new Vector2(f.width, f.height) * (PixelScale * unit);
                    img.rectTransform.anchoredPosition = new Vector2(x, -p.dy) * (PixelScale * unit);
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

        /// <summary>Đặt góc trên-trái hộp ở (<paramref name="x"/>, <paramref name="y"/>) đơn vị stage trong cha (y xuống dưới).</summary>
        public void Place(float x, float y) => root.anchoredPosition = new Vector2(x, -y) * unit;
    }
}
