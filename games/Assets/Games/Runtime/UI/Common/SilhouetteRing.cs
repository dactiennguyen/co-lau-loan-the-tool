using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI
{
    /// <summary>
    /// Vẽ hình của Image thành tám bản lệch đều quanh một vòng bán kính <see cref="Distance"/> (đơn vị canvas) rồi bản gốc. Đi với vật liệu
    /// "Games/UI Silhouette" để có viền đặc màu ôm theo hình sprite; tám hướng cho đỉnh nhọn tròn đều hơn bốn hướng chéo của
    /// <see cref="Outline"/> (docs/app/character-sprites.md#uy-danh-trên-thẻ-remake).
    /// </summary>
    public sealed class SilhouetteRing : BaseMeshEffect
    {
        const int Copies = 8;

        public float Distance;

        readonly List<UIVertex> _source = new List<UIVertex>();
        readonly List<UIVertex> _ring = new List<UIVertex>();

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || Distance <= 0) return;
            _source.Clear();
            _ring.Clear();
            vh.GetUIVertexStream(_source);
            for (int k = 0; k < Copies; k++)
            {
                float angle = k * Mathf.PI * 2 / Copies;
                var shift = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * Distance;
                foreach (UIVertex v in _source)
                {
                    UIVertex moved = v;
                    moved.position += shift;
                    _ring.Add(moved);
                }
            }
            _ring.AddRange(_source);
            vh.Clear();
            vh.AddUIVertexTriangleStream(_ring);
        }
    }
}
