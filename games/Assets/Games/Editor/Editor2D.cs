using UnityEditor;

namespace Games.EditorTools
{
    [InitializeOnLoad]
    static class Editor2D
    {
        static Editor2D()
        {
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;
            EditorApplication.delayCall += SceneViewsTo2D;
            UnityEditor.SceneManagement.EditorSceneManager.sceneOpened += (_, __) => SceneViewsTo2D();
        }

        public static void SceneViewsTo2D()
        {
            foreach (SceneView view in SceneView.sceneViews)
            {
                if (view.in2DMode) continue;
                view.in2DMode = true;
                view.Repaint();
            }
        }
    }
}
