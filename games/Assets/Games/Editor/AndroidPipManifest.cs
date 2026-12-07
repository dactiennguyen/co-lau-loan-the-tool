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
                if (name != UnityActivity && name != AndroidPip.JavaClass) continue;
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
}
#endif
