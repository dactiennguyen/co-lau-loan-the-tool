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
            // Canvas chính của app, cộng các canvas gốc khác đang hiện (vd. màn treo máy "Power Saver", thứ tự 1000).
            var canvases = new System.Collections.Generic.List<Canvas> { app.GetComponentInChildren<Canvas>() };
            foreach (Canvas other in UnityEngine.Object.FindObjectsOfType<Canvas>())
                if (other.isRootCanvas && other.enabled && other.renderMode == RenderMode.ScreenSpaceOverlay && !canvases.Contains(other)) canvases.Add(other);
            Camera camera = Camera.main;
            var oldMode = new RenderMode[canvases.Count];
            var oldCamera = new Camera[canvases.Count];
            var oldPlane = new float[canvases.Count];
            var oldScale = new float[canvases.Count];
            float oldAspect = camera.aspect;
            for (int i = 0; i < canvases.Count; i++)
            {
                oldMode[i] = canvases[i].renderMode;
                oldCamera[i] = canvases[i].worldCamera;
                oldPlane[i] = canvases[i].planeDistance;
                oldScale[i] = canvases[i].scaleFactor;
            }
            RenderTexture oldTarget = camera.targetTexture;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            target.Create();
            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)width / height;
                foreach (Canvas canvas in canvases)
                {
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 5;
                    canvas.GetComponent<CanvasScaler>().enabled = false;
                    canvas.scaleFactor = height / (Games.UI.StageSize.Of(width, height).h * Games.UI.Specs.HudStageSpec.Scale);
                }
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
                for (int i = 0; i < canvases.Count; i++)
                {
                    if (canvases[i] == null) continue;
                    canvases[i].renderMode = oldMode[i];
                    canvases[i].worldCamera = oldCamera[i];
                    canvases[i].planeDistance = oldPlane[i];
                    canvases[i].scaleFactor = oldScale[i];
                    canvases[i].GetComponent<CanvasScaler>().enabled = true;
                }
                camera.targetTexture = oldTarget;
                camera.aspect = oldAspect;
                target.Release();
                UnityEngine.Object.Destroy(target);
            }
        }
    }
}
