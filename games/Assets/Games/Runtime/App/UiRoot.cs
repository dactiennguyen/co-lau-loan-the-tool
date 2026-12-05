using Games.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Games
{
    public static class UiRoot
    {
        public static RectTransform Build(Transform owner)
        {
            EnsureCamera();
            UiKit.EnsureEventSystem();
            Canvas canvas = UiKit.Canvas("UI");
            canvas.transform.SetParent(owner, false);
            Image bg = UiKit.Image("Background", canvas.transform, UiKit.Theme.background, UiKit.Theme.backgroundSprite);
            UiKit.Stretch(bg.rectTransform);
            if (UiKit.Theme.backgroundSprite != null) bg.preserveAspect = false;
            RectTransform screens = UiKit.Stretch(UiKit.Node("Screens", canvas.transform));
            screens.gameObject.AddComponent<SafeAreaFit>(); // chơi dọc: vùng game tránh tai thỏ và thanh home (iOS)
            return screens;
        }

        static void EnsureCamera()
        {
            if (Camera.main != null) return;
            Camera cam = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = UiKit.Theme.background;
            cam.orthographic = true;
        }
    }
}
