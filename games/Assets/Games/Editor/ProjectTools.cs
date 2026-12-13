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
            PlayerSettings.productName = "Anh Hùng Loạn Thế";
            PlayerSettings.defaultIsNativeResolution = false;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
            if (!ContentBuild.Build(null, out string contentError))
            {
                Debug.LogError($"Build dữ liệu tải sau lỗi: {contentError}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
                return;
            }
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

    public sealed class LicensedTextureImporter : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            bool bundled = assetPath.StartsWith("Assets/GameAssets/", System.StringComparison.Ordinal);
            if (!bundled && !assetPath.StartsWith("Assets/Licensed/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = TextureFilterSpec.Mipmaps(assetPath);
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.filterMode = TextureFilterSpec.Filter(assetPath);
            if (bundled)
            {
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
                if (CompressArt && !assetPath.StartsWith("Assets/GameAssets/fonts/"))
                {
                    // Nén theo định dạng GPU (ảnh nằm nén cả trong RAM): Android và iOS ASTC 4×4 (8 bit/điểm ảnh, không cần
                    // cạnh chia hết cho 4), máy tính BC7 (8 bit/điểm ảnh; ảnh có cạnh không chia hết cho 4 thì Unity để nguyên
                    // RGBA32). Font (msdf, bitmap) giữ không nén. iOS thiếu dòng này tới build 7 nên ảnh để RGBA32, hơn 1,5 GB
                    // RAM lúc vào bản đồ: iPhone 4 GB bị iOS đóng app (Crashlytics 06/12, "Previous run ended abruptly").
                    // Tấm trong TextureFilterSpec.UncompressedFiles (đồ 151 nhiều chi tiết, ASTC làm nhoè) để RGBA32 mọi nền tảng.
                    bool raw = TextureFilterSpec.Uncompressed(assetPath);
                    foreach (string platform in new[] { "Android", "iPhone" })
                        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                        {
                            name = platform, overridden = true, maxTextureSize = 4096,
                            format = raw ? TextureImporterFormat.RGBA32 : TextureImporterFormat.ASTC_4x4,
                            compressionQuality = (int)UnityEditor.TextureCompressionQuality.Best,
                        });
                    importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
                    {
                        name = "Standalone", overridden = true, maxTextureSize = 4096,
                        format = raw ? TextureImporterFormat.RGBA32 : TextureImporterFormat.BC7,
                        compressionQuality = (int)UnityEditor.TextureCompressionQuality.Normal,
                    });
                }
                else
                {
                    importer.ClearPlatformTextureSettings("Android");
                    importer.ClearPlatformTextureSettings("iPhone");
                    importer.ClearPlatformTextureSettings("Standalone");
                }
            }
        }

        /// <summary>Nén ảnh GameAssets theo định dạng GPU (games/README.md mục "Dữ liệu tải sau"); tắt thì mọi ảnh RGBA32 không nén.</summary>
        public const bool CompressArt = true;
    }
}
