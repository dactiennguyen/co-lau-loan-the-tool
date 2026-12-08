using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hạt bay trước nền, sau đất (AmbientSpec): một mesh, mỗi hạt một ô vuông. Vị trí chỉ tính từ thời gian + camera + hạt
    /// giống cố định của từng hạt (không giữ trạng thái), nên khi GameClock đứng yên (UiMock) ảnh chụp lần nào cũng giống nhau.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class AmbientLayer : MaskableGraphic
    {
        Texture2D _dot;
        IReadOnlyList<AmbientSpec.Group> _groups;
        Vector2 _view, _camera;
        Color _tint = Color.white;
        double _time;

        public override Texture mainTexture => Dot;

        public static AmbientLayer Create(RectTransform parent, IReadOnlyList<AmbientSpec.Group> groups)
        {
            AmbientLayer layer = new GameObject("Ambient", typeof(RectTransform), typeof(CanvasRenderer), typeof(AmbientLayer))
                .GetComponent<AmbientLayer>();
            RectTransform rt = layer.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = Vector2.zero;
            layer.raycastTarget = false;
            layer._groups = groups;
            return layer;
        }

        /// <param name="view">cỡ màn (đơn vị stage)</param>
        /// <param name="camera">góc trên-trái camera trên bản đồ (đơn vị stage)</param>
        public void Place(Vector2 view, Vector2 camera, Color tint, double time)
        {
            _view = view;
            _camera = camera;
            _tint = tint;
            _time = time;
            rectTransform.sizeDelta = view * HudStageSpec.Scale;
            SetVerticesDirty();
        }

        internal static int Count(AmbientSpec.Group g, Vector2 view)
        {
            float w = view.x + 2 * AmbientSpec.Margin, h = view.y + 2 * AmbientSpec.Margin;
            return Mathf.Clamp(Mathf.RoundToInt(g.Density * w * h / 1_000_000f), 0, AmbientSpec.MaxPerGroup);
        }

        /// <summary>Số ngẫu nhiên [0, 1) cố định theo (nhóm, hạt, kênh).</summary>
        internal static float Hash(int group, int index, int channel)
        {
            unchecked
            {
                uint h = (uint)(group * 73856093) ^ (uint)(index * 19349663) ^ (uint)(channel * 83492791);
                h ^= h >> 16;
                h *= 0x7feb352d;
                h ^= h >> 15;
                h *= 0x846ca68b;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777216f;
            }
        }

        /// <summary>Tâm hạt trong khung màn (đơn vị stage, y xuống), đã quấn vòng trong màn + Margin mỗi phía.</summary>
        internal static Vector2 Position(AmbientSpec.Group g, int group, int i, Vector2 view, Vector2 camera, double t)
        {
            float w = view.x + 2 * AmbientSpec.Margin, h = view.y + 2 * AmbientSpec.Margin;
            float fall = Mathf.Lerp(g.FallMin, g.FallMax, Hash(group, i, 2));
            float phase = Hash(group, i, 3) * Mathf.PI * 2;
            double x = Hash(group, i, 0) * 4096.0 + g.Wind * t - camera.x * g.Parallax
                       + g.Sway * Mathf.Sin((float)(t * g.SwayHz * Mathf.PI * 2 % (Mathf.PI * 2)) + phase);
            double y = Hash(group, i, 1) * 4096.0 + fall * t - camera.y * g.Parallax;
            return new Vector2(Wrap(x, w) - AmbientSpec.Margin, Wrap(y, h) - AmbientSpec.Margin);
        }

        static float Wrap(double v, float size) => (float)(v - System.Math.Floor(v / size) * size);

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (_groups == null || _view.x <= 0) return;
            float s = HudStageSpec.Scale;
            for (int gi = 0; gi < _groups.Count; gi++)
            {
                AmbientSpec.Group g = _groups[gi];
                int n = Count(g, _view);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = Position(g, gi, i, _view, _camera, _time);
                    float size = Mathf.Lerp(g.SizeMin, g.SizeMax, Hash(gi, i, 4)) * s / 2;
                    Color c = Color.Lerp(g.ColorA, g.ColorB, Hash(gi, i, 5)) * _tint;
                    if (g.Flicker > 0)
                    {
                        float f = Mathf.Sin((float)(_time * g.FlickerHz * Mathf.PI * 2 % (Mathf.PI * 2)) + Hash(gi, i, 6) * Mathf.PI * 2);
                        c.a *= 1 - g.Flicker * (0.5f + 0.5f * f);
                    }
                    Color32 c32 = c;
                    float cx = p.x * s, cy = -p.y * s;
                    float u0 = g.Soft >= 0.5f ? 0 : 0.5f, u1 = u0 + 0.5f;   // nửa trái: mép mờ; nửa phải: mép gọn hơn
                    int k = vh.currentVertCount;
                    vh.AddVert(new Vector3(cx - size, cy - size), c32, new Vector2(u0, 0));
                    vh.AddVert(new Vector3(cx - size, cy + size), c32, new Vector2(u0, 1));
                    vh.AddVert(new Vector3(cx + size, cy + size), c32, new Vector2(u1, 1));
                    vh.AddVert(new Vector3(cx + size, cy - size), c32, new Vector2(u1, 0));
                    vh.AddTriangle(k, k + 1, k + 2);
                    vh.AddTriangle(k + 2, k + 3, k);
                }
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_dot == null) return;
            if (Application.isPlaying) Destroy(_dot);
            else DestroyImmediate(_dot);
        }

        /// <summary>Ảnh chấm tròn sinh bằng code: nửa trái mép mờ, nửa phải mép gọn (viền mềm 1–2 px).</summary>
        Texture2D Dot
        {
            get
            {
                if (_dot != null) return _dot;
                int n = AmbientSpec.DotTexture;
                _dot = new Texture2D(n * 2, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "AmbientDot" };
                var px = new Color32[n * 2 * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float d = new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude / (n / 2f);
                        float soft = Mathf.Clamp01(1 - d);
                        soft = soft * soft * (3 - 2 * soft);
                        float hard = Mathf.Clamp01((1 - d) * n / 4f);
                        px[y * n * 2 + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(soft * 1.6f)));
                        px[y * n * 2 + n + x] = new Color32(255, 255, 255, (byte)(255 * hard));
                    }
                _dot.SetPixels32(px);
                _dot.Apply(false, true);
                return _dot;
            }
        }
    }
}
