using System.Collections.Generic;
using Games.Core.Art;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.Rendering;

namespace Games.UI
{
    /// <summary>
    /// Viền người cho sét +19/+20, dùng chung cho mọi nhân vật (nằm trên <see cref="WeaponBlazeArt"/>): chỗ có hình của từng tấm
    /// nhân vật / cánh, các viền đã tính theo khoá khung hình (bỏ cái cũ nhất khi đầy), và giới hạn một lần tính viền mới mỗi
    /// khung hình để nhiều người cùng hiện ra không làm giật. docs/app/character-sprites.md#vũ-khí-17-20
    /// </summary>
    public sealed class BodyOutlines
    {
        readonly Dictionary<int, AlphaMap> _maps = new Dictionary<int, AlphaMap>();
        readonly Dictionary<long, BoltContour> _outlines = new Dictionary<long, BoltContour>();
        readonly Queue<long> _order = new Queue<long>();
        readonly Silhouette _silhouette = new Silhouette();
        int _tracedFrame = -1;

        public bool TryGet(long key, out BoltContour outline) => _outlines.TryGetValue(key, out outline);

        /// <summary>Bóng trống để ghép mảnh cho một viền mới; null khi khung hình này đã tính một viền (gọi lại ở khung sau).</summary>
        public Silhouette Begin()
        {
            if (Time.frameCount == _tracedFrame) return null;
            _tracedFrame = Time.frameCount;
            _silhouette.Clear();
            return _silhouette;
        }

        /// <summary>Lấy viền của bóng vừa ghép và giữ lại theo <paramref name="key"/>.</summary>
        public BoltContour Finish(long key)
        {
            BoltContour outline = _silhouette.Trace(WeaponBlazeSpec.OutlineClose, WeaponBlazeSpec.OutlineSmooth);
            while (_order.Count >= CharacterRigSpec.MaxOutlines) _outlines.Remove(_order.Dequeue());
            _outlines[key] = outline;
            _order.Enqueue(key);
            return outline;
        }

        /// <summary>
        /// Chỗ có hình của một tấm. Tấm trong game nén và không đọc được điểm ảnh, nên chép qua GPU (Blit rồi ReadPixels) một
        /// lần mỗi tấm và giữ 1 bit mỗi điểm ảnh. Không có thiết bị đồ hoạ thì trả null (không vẽ sét).
        /// </summary>
        public AlphaMap Alpha(Texture texture)
        {
            if (texture == null || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return null;
            int id = texture.GetInstanceID();
            if (_maps.TryGetValue(id, out AlphaMap map)) return map;
            int w = texture.width, h = texture.height;
            RenderTexture target = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear);
            RenderTexture active = RenderTexture.active;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false, true);
            try
            {
                Graphics.Blit(texture, target);
                RenderTexture.active = target;
                copy.ReadPixels(new Rect(0, 0, w, h), 0, 0, false);
                Color32[] pixels = copy.GetPixels32();
                map = new AlphaMap(w, h);
                for (int y = 0, i = 0; y < h; y++)
                    for (int x = 0; x < w; x++, i++)
                        if (pixels[i].a > WeaponBlazeViewSpec.OutlineAlpha) map.Set(x, y);
            }
            finally
            {
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
                if (Application.isPlaying) Object.Destroy(copy);
                else Object.DestroyImmediate(copy);
            }
            _maps[id] = map;
            return map;
        }
    }
}
