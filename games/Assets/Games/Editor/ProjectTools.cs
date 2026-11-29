using System.IO;
using System.Linq;
using Games;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Games.EditorTools
{
    /// <summary>Menu "Games": tạo scene chính, build bản macOS. Build từ dòng lệnh:
    /// <c>Unity -batchmode -quit -projectPath games -executeMethod Games.EditorTools.ProjectTools.BuildMac</c></summary>
    public static class ProjectTools
    {
        public const string MainScene = "Assets/Games/Scenes/Main.unity";
        public const string MacOutput = "Builds/macOS/Game.app";

        [MenuItem("Games/Tạo hoặc mở scene chính")]
        public static void OpenMain()
        {
            EnsureMainScene();
            EditorSceneManager.OpenScene(MainScene);
        }

        [MenuItem("Games/Build macOS")]
        public static void BuildMac()
        {
            EnsureMainScene();
            PlayerSettings.productName = "Game";
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            // Không dừng game khi cửa sổ bị che hay mất focus (sau này còn giữ kết nối server).
            PlayerSettings.runInBackground = true;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = MacOutput,
                target = BuildTarget.StandaloneOSX,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            Debug.Log($"Build macOS: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {MacOutput}");
            if (Application.isBatchMode && report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        /// <summary>Scene chính chỉ có GameApp (GameApp tự dựng camera và giao diện).</summary>
        public static void EnsureMainScene()
        {
            if (!File.Exists(MainScene))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(MainScene));
                Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("GameApp").AddComponent<GameApp>();
                EditorSceneManager.SaveScene(scene, MainScene);
                AssetDatabase.Refresh();
            }
            if (!EditorBuildSettings.scenes.Any(s => s.path == MainScene))
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) }
                    .Concat(EditorBuildSettings.scenes).ToArray();
        }
    }

    /// <summary>Nhập hình trong kho GameAssets và theme cục bộ, giữ nguyên kích thước tấm sprite.</summary>
    public sealed class LicensedTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool bundled = assetPath.StartsWith("Assets/GameAssets/", System.StringComparison.Ordinal);
            if (!bundled && !assetPath.StartsWith("Assets/Licensed/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = FilterMode.Bilinear;
            if (bundled)
            {
                // Bộ login dùng toàn ảnh ở kích thước thiết kế. Cắt 9 mảnh làm gãy
                // cung góc khi nút cao 96 px bị thu xuống 41 đơn vị giao diện.
                importer.spriteBorder = Vector4.zero;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.maxTextureSize = 4096;
                importer.npotScale = TextureImporterNPOTScale.None;
                if (assetPath.StartsWith("Assets/GameAssets/fonts/msdf/"))
                {
                    importer.textureType = TextureImporterType.Default;
                    importer.sRGBTexture = false;
                    importer.alphaIsTransparency = false;
                }
                importer.wrapMode = TextureWrapMode.Clamp;
            }
        }
    }
}
