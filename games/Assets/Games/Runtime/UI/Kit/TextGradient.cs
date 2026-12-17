using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>Chữ chuyển màu từ đầu chữ (màu của <see cref="Text"/>) xuống chân chữ (<see cref="Foot"/>).</summary>
    public sealed class TextGradient : BaseMeshEffect
    {
        public Color Foot;

        readonly List<UIVertex> _vertices = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount == 0) return;
            _vertices.Clear();
            vh.GetUIVertexStream(_vertices);
            float low = float.MaxValue, high = float.MinValue;
            foreach (UIVertex v in _vertices)
            {
                low = Mathf.Min(low, v.position.y);
                high = Mathf.Max(high, v.position.y);
            }
            for (int i = 0; i < _vertices.Count; i++)
            {
                UIVertex v = _vertices[i];
                Color top = v.color;
                var foot = new Color(Foot.r, Foot.g, Foot.b, top.a);
                v.color = Color.Lerp(foot, top, Mathf.InverseLerp(low, high, v.position.y));
                _vertices[i] = v;
            }
            vh.Clear();
            vh.AddUIVertexTriangleStream(_vertices);
        }
    }
}
