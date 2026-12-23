using UnityEngine;
using UnityEngine.Rendering;
using Spec = Games.UI.Specs.HudInfoSpec.Capture;

namespace Games.UI.Screens
{
    // docs/app/texture-filter.md#ảnh-dựng-lúc-chạy
    sealed class HudPortraitCapture
    {
        /// <summary>Số khung hình camera chân dung chạy sau mỗi lần xin vẽ: khung đầu có thể chưa có ảnh nhân vật.</summary>
        const int RenderFrames = 2;

        readonly GameObject _host;
        readonly Camera _camera;
        readonly RenderOnce _once;

        public readonly RenderTexture Texture;
        public readonly RectTransform Stage;

        public HudPortraitCapture(string name)
        {
            Texture = new RenderTexture(Spec.Pixels, Spec.Pixels, 0, RenderTextureFormat.ARGB32)
            {
                name = name, filterMode = Spec.Filter, wrapMode = TextureWrapMode.Clamp,
            };
            _host = new GameObject(name) { layer = Spec.Layer };
            _camera = _host.AddComponent<Camera>();
            _camera.enabled = false;
            _camera.orthographic = true;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Color.clear;
            _camera.cullingMask = 1 << Spec.Layer;
            _camera.targetTexture = Texture;
            _once = _host.AddComponent<RenderOnce>();
            _once.target = _camera;
            var stage = new GameObject("Stage", typeof(RectTransform)) { layer = Spec.Layer };
            stage.transform.SetParent(_host.transform, false);
            Canvas canvas = stage.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1;
            Stage = (RectTransform)stage.transform;
        }

        public GameObject Host => _host;

        /// <summary>Vẽ lại chân dung. Lúc chơi: bật camera vài khung hình để Unity tự vẽ trong vòng lặp. Không gọi
        /// Canvas.ForceUpdateCanvases + Camera.Render giữa khung hình: iOS văng trong UI::UIGeometryJob / UI::Populate
        /// (Crashlytics 05/12, luồng chính đứng trong Camera.Render của chân dung).</summary>
        public void Render()
        {
            if (_host == null) return;
            foreach (Transform t in Stage.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Spec.Layer;
            if (Application.isPlaying)
            {
                _once.Request(RenderFrames);
                return;
            }
            // EditMode (UiMock, test): không có vòng lặp khung hình, vẽ ngay.
            Canvas.ForceUpdateCanvases();
            _camera.Render();
        }

        public void Dispose()
        {
            if (_host != null) Object.Destroy(_host);
            // Không Release() ngay: RawImage có thể còn trong lô vẽ của khung này; Destroy giải phóng cuối khung.
            Object.Destroy(Texture);
        }

        /// <summary>Giữ camera bật đúng số khung hình đã xin, rồi tắt.</summary>
        sealed class RenderOnce : MonoBehaviour
        {
            public Camera target;
            int _frames;

            public void Request(int frames)
            {
                if (frames > _frames) _frames = frames;
                if (target != null) target.enabled = true;
            }

            void LateUpdate()
            {
                if (target == null) return;
                // Khung không vẽ (DesktopWindow.DrawWhenVisible lúc cửa sổ bị che) không tính: hiện lại mới vẽ đủ số khung đã xin.
                if (_frames > 0)
                {
                    if (OnDemandRendering.willCurrentFrameRender) _frames--;
                }
                else if (target.enabled) target.enabled = false;
            }
        }
    }
}
