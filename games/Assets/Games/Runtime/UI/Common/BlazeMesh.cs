using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Lưới uGUI dựng lại từng tick, toạ độ là điểm ảnh tấm nhân vật (y xuống).</summary>
    sealed class BlazeMesh : MaskableGraphic
    {
        struct Vertex
        {
            public Vector2 At;
            public Vector4 Uv, Look;
            public Color32 Tint;
        }

        readonly List<Vertex> _vertices = new List<Vertex>();
        readonly List<int> _triangles = new List<int>();
        float _zoom = 1;
        Texture _texture, _lastTexture;
        bool _shown;

        public static BlazeMesh Create(string name, RectTransform parent, float zoom, Material material)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(BlazeMesh));
            BlazeMesh m = go.GetComponent<BlazeMesh>();
            RectTransform rt = m.rectTransform;
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = parent.sizeDelta;
            m.raycastTarget = false;
            m._zoom = zoom;
            if (material != null) m.material = material;
            return m;
        }

        public override Texture mainTexture => _texture != null ? _texture : s_WhiteTexture;

        public bool IsEmpty => !_shown;

        public void Begin(Texture texture = null)
        {
            _vertices.Clear();
            _triangles.Clear();
            _texture = texture;
        }

        public void Clear()
        {
            if (!_shown) return;
            Begin(_texture);
            _shown = false;
            SetVerticesDirty();
        }

        public void End()
        {
            if (_vertices.Count == 0)
            {
                Clear();
                return;
            }
            _shown = true;
            Canvas c = canvas;
            if (c != null) c.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            if (_texture != _lastTexture)
            {
                _lastTexture = _texture;
                SetMaterialDirty();
            }
            SetVerticesDirty();
        }

        public int Add(Vector2 at, Vector4 uv, Vector4 look, Color32 tint)
        {
            _vertices.Add(new Vertex { At = at, Uv = uv, Look = look, Tint = tint });
            return _vertices.Count - 1;
        }

        /// <summary>Hai tam giác nối hai hàng đỉnh (trái a, b; phải a + 1, b + 1) của một dải.</summary>
        public void Join(int a, int b)
        {
            _triangles.Add(a); _triangles.Add(a + 1); _triangles.Add(b + 1);
            _triangles.Add(b + 1); _triangles.Add(b); _triangles.Add(a);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_shown) return;
            UIVertex v = UIVertex.simpleVert;
            foreach (Vertex p in _vertices)
            {
                v.position = new Vector3(p.At.x * _zoom, -p.At.y * _zoom);
                v.uv0 = p.Uv;
                v.uv1 = p.Look;
                v.color = p.Tint;
                vh.AddVert(v);
            }
            for (int i = 0; i < _triangles.Count; i += 3) vh.AddTriangle(_triangles[i], _triangles[i + 1], _triangles[i + 2]);
        }
    }
}
