using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        public static async Task Capture(GameApp app, int width, int height, string file)
        {
            Canvas canvas = app.GetComponentInChildren<Canvas>();
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Camera camera = Camera.main;
            RenderMode oldMode = canvas.renderMode;
            Camera oldCamera = canvas.worldCamera;
            float oldPlane = canvas.planeDistance, oldScale = canvas.scaleFactor, oldAspect = camera.aspect;
            RenderTexture oldTarget = camera.targetTexture;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            target.Create();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = camera;
                canvas.planeDistance = 5;
                scaler.enabled = false;
                canvas.scaleFactor = height / (Games.UI.StageSize.Of(width, height).h * Games.UI.Specs.HudStageSpec.Scale);
                await Task.Delay(150);
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture oldActive = RenderTexture.active;
                RenderTexture.active = target;
                var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
                pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                pixels.Apply();
                File.WriteAllBytes(file, pixels.EncodeToPNG());
                UnityEngine.Object.Destroy(pixels);
                RenderTexture.active = oldActive;
            }
            finally
            {
                canvas.renderMode = oldMode;
                canvas.worldCamera = oldCamera;
                canvas.planeDistance = oldPlane;
                canvas.scaleFactor = oldScale;
                scaler.enabled = true;
                camera.targetTexture = oldTarget;
                camera.aspect = oldAspect;
                target.Release();
                UnityEngine.Object.Destroy(target);
            }
        }
    }
}
