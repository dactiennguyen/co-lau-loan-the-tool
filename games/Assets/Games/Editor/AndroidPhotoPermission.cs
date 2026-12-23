#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;

namespace Games.EditorTools
{
    /// <summary>Quyền ghi ảnh cho Android 7–9 (Games.PhotoSaver); Android 10+ ghi qua MediaStore nên giới hạn maxSdkVersion 28.</summary>
    sealed class AndroidPhotoPermission : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android", Name = "android.permission.WRITE_EXTERNAL_STORAGE";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) return;
            var doc = new XmlDocument();
            doc.Load(file);
            XmlElement root = doc.DocumentElement;
            foreach (XmlNode n in root.SelectNodes("uses-permission"))
                if (n is XmlElement el && el.GetAttribute("name", Ns) == Name) return;
            XmlElement p = doc.CreateElement("uses-permission");
            p.SetAttribute("name", Ns, Name);
            p.SetAttribute("maxSdkVersion", Ns, "28");
            root.PrependChild(p);
            doc.Save(file);
        }
    }
}
#endif
