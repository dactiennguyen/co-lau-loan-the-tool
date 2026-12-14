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
}
#endif
