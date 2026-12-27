#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Games.EditorTools
{
    /// <summary>Lời xin quyền thêm ảnh của iOS (Games.PhotoSaver): thiếu khoá này iOS đóng app khi lưu ảnh.</summary>
    static class IosPhotoPlist
    {
        [PostProcessBuild(101)]
        static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            plist.root.SetString("NSPhotoLibraryAddUsageDescription", "Lưu ảnh mã QR donate vào thư viện ảnh.");
            plist.WriteToFile(file);
        }
    }

    /// <summary>
    /// App nguy hiểm (game-server/docs/rules/package-guard.md): iOS chỉ trả lời <c>canOpenURL</c> cho tên đường dẫn khai trong
    /// <c>LSApplicationQueriesSchemes</c> (tối đa 50). Khai <see cref="Games.Core.Auth.PackageGuardSpec.IosSchemes"/>, giữ các tên đã có.
    /// </summary>
    static class IosPackageSchemes
    {
        [PostProcessBuild(102)]
        static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            const string key = "LSApplicationQueriesSchemes";
            PlistElementArray list = plist.root.values.TryGetValue(key, out PlistElement old) && old is PlistElementArray had ? had : plist.root.CreateArray(key);
            var have = new System.Collections.Generic.HashSet<string>();
            foreach (PlistElement e in list.values) have.Add(e.AsString());
            foreach (string scheme in Games.Core.Auth.PackageGuardSpec.IosSchemes)
            {
                if (have.Add(scheme)) list.AddString(scheme);
            }
            plist.WriteToFile(file);
        }
    }
}
#endif
