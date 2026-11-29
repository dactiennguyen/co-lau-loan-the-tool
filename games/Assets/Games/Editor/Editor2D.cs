using UnityEditor;

namespace Games.EditorTools
{
    /// <summary>
    /// Game 2D: mỗi lần mở Editor, project ở chế độ 2D (hình mới nhập thành Sprite, scene mới mở dạng 2D)
    /// và khung Scene nhìn thẳng dạng 2D thay vì góc nhìn 3D.
    /// </summary>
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
