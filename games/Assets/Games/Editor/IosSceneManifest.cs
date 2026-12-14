#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Games.EditorTools
{
    // Khai vòng đời UIScene trong Info.plist của bản iOS, trỏ tới GamesSceneDelegate (Assets/Plugins/iOS/GamesScene.mm). Build bằng
    // iOS 27 SDK mà thiếu khoá này thì iOS 27 giết app ngay lúc mở (13/12); Unity 2022.3 không tự thêm.
    static class IosSceneManifest
    {
        const string Key = "UIApplicationSceneManifest", Delegate = "GamesSceneDelegate";

        [PostProcessBuild(100)]
        static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            PlistElementDict manifest = plist.root.CreateDict(Key);
            manifest.SetBoolean("UIApplicationSupportsMultipleScenes", false);
            PlistElementDict config = manifest.CreateDict("UISceneConfigurations")
                .CreateArray("UIWindowSceneSessionRoleApplication").AddDict();
            config.SetString("UISceneConfigurationName", "Default Configuration");
            config.SetString("UISceneDelegateClassName", Delegate);
            plist.WriteToFile(file);
        }
    }
}
#endif
