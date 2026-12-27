#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace Games.EditorTools
{
    // docs/app/auto-power-saver.md#android-thu-nhỏ-pip
    /// <summary>
    /// Sửa manifest của unityLibrary sau khi Unity sinh project Gradle: Activity chính (có MAIN/LAUNCHER) đổi thành
    /// <see cref="AndroidPip.JavaClass"/> (Assets/Plugins/Android/PipActivity.java), bật <c>supportsPictureInPicture</c> và
    /// <c>resizeableActivity</c> (Player Settings để Resizable Window tắt, Unity ghi <c>false</c>; sửa ở đây để không đụng
    /// ProjectSettings).
    /// </summary>
    sealed class AndroidPipManifest : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android";
        const string UnityActivity = "com.unity3d.player.UnityPlayerActivity";

        public int callbackOrder => 1;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) return;
            var doc = new XmlDocument();
            doc.Load(file);
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("android", Ns);
            bool changed = false;
            foreach (XmlNode n in doc.SelectNodes("/manifest/application/activity", ns))
            {
                if (n is not XmlElement activity) continue;
                string name = activity.GetAttribute("name", Ns);
                // Cả tên PipActivity của gói cũ (com.ahlt.game): project Gradle trong Library cache của CI giữ manifest
                // đã sửa từ trước khi đổi gói, để nguyên thì app mở lên văng ngay vì không có class đó (bản Dev 0.1.177).
                if (name != UnityActivity && name != AndroidPip.JavaClass && !name.EndsWith(".PipActivity")) continue;
                if (activity.SelectSingleNode("intent-filter/action[@android:name='android.intent.action.MAIN']", ns) == null) continue;
                activity.SetAttribute("name", Ns, AndroidPip.JavaClass);
                activity.SetAttribute("supportsPictureInPicture", Ns, "true");
                activity.SetAttribute("resizeableActivity", Ns, "true");
                changed = true;
            }
            if (changed) doc.Save(file);
            else UnityEngine.Debug.LogWarning("AndroidPipManifest: không thấy Activity chính trong " + file);
        }
    }

    /// <summary>
    /// App nguy hiểm (game-server/docs/rules/package-guard.md): từ Android 11 app chỉ thấy app khác khi manifest khai
    /// <c>&lt;queries&gt;</c>. Khai các app có Activity MAIN/LAUNCHER (app có biểu tượng ở màn hình chính, Google Play cho phép, không cần
    /// quyền QUERY_ALL_PACKAGES) để <see cref="Games.PackageProbe"/> hỏi được <c>getLaunchIntentForPackage</c>. Manifest của unityLibrary
    /// được gộp vào app.
    /// </summary>
    sealed class AndroidPackageQueries : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 2;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) return;
            var doc = new XmlDocument();
            doc.Load(file);
            var ns = new XmlNamespaceManager(doc.NameTable);
            ns.AddNamespace("android", Ns);
            XmlElement manifest = doc.DocumentElement;
            if (manifest == null) return;
            const string launcher = "queries/intent[action/@android:name='android.intent.action.MAIN' and category/@android:name='android.intent.category.LAUNCHER']";
            if (manifest.SelectSingleNode(launcher, ns) != null) return;
            XmlElement queries = manifest.SelectSingleNode("queries", ns) as XmlElement;
            if (queries == null)
            {
                queries = doc.CreateElement("queries");
                manifest.AppendChild(queries);
            }
            XmlElement intent = doc.CreateElement("intent");
            XmlElement action = doc.CreateElement("action");
            action.SetAttribute("name", Ns, "android.intent.action.MAIN");
            XmlElement category = doc.CreateElement("category");
            category.SetAttribute("name", Ns, "android.intent.category.LAUNCHER");
            intent.AppendChild(action);
            intent.AppendChild(category);
            queries.AppendChild(intent);
            doc.Save(file);
        }
    }
}
#endif
