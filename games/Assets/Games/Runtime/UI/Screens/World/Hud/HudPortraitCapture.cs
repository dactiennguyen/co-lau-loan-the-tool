using UnityEngine;
using Spec = Games.UI.Specs.HudInfoSpec.Capture;

namespace Games.UI.Screens
{
    // docs/app/texture-filter.md#ảnh-dựng-lúc-chạy
    sealed class HudPortraitCapture
    {
        readonly GameObject _host;
        readonly Camera _camera;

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
            var stage = new GameObject("Stage", typeof(RectTransform)) { layer = Spec.Layer };
            stage.transform.SetParent(_host.transform, false);
            Canvas canvas = stage.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = _camera;
            canvas.planeDistance = 1;
            Stage = (RectTransform)stage.transform;
        }

        public GameObject Host => _host;

        public void Render()
        {
            if (_host == null) return;
            foreach (Transform t in Stage.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Spec.Layer;
            Canvas.ForceUpdateCanvases();
            _camera.Render();
        }

        public void Dispose()
        {
            if (_host != null) Object.Destroy(_host);
            Texture.Release();
            Object.Destroy(Texture);
        }
    }
}
