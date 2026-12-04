#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

namespace Games.EditorTools
{
    // docs/remake/portrait-mode.md#ios: Player Settings chỉ cho xoay ngang, nhưng Cài đặt › Hướng: Dọc khoá màn hình dọc lúc mở game
    // (StageMode.ApplyScreen). iOS không cho đặt Screen.orientation sang hướng không có trong Info.plist, nên thêm Portrait vào danh
    // sách; khi ngang, StageMode tắt autorotateToPortrait nên máy vẫn chỉ xoay ngang.
    static class IosPortraitPlist
    {
        const string Key = "UISupportedInterfaceOrientations", Portrait = "UIInterfaceOrientationPortrait";

        [PostProcessBuild(100)]
        static void OnPostprocessBuild(BuildTarget target, string path)
        {
            if (target != BuildTarget.iOS) return;
            string file = Path.Combine(path, "Info.plist");
            var plist = new PlistDocument();
            plist.ReadFromFile(file);
            foreach (string key in new[] { Key, Key + "~ipad" })
            {
                PlistElementArray list = plist.root[key] as PlistElementArray ?? plist.root.CreateArray(key);
                bool has = false;
                foreach (PlistElement e in list.values) has |= e.AsString() == Portrait;
                if (!has) list.AddString(Portrait);
            }
            plist.WriteToFile(file);
        }
    }
}
#endif
