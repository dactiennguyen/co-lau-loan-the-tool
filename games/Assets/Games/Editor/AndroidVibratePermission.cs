#if UNITY_ANDROID
using System.IO;
using System.Xml;
using UnityEditor.Android;
using FighterHaptics = Games.Core.Battle.Presentation.BattleFighterSpec.Haptics;

namespace Games.EditorTools
{
    // docs/app/battle-fighters.md#chuỗi-xung-rung-máy
    sealed class AndroidVibratePermission : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android";

        public int callbackOrder => 0;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(file)) return;
            var doc = new XmlDocument();
            doc.Load(file);
            XmlElement root = doc.DocumentElement;
            foreach (XmlNode n in root.SelectNodes("uses-permission"))
                if (n is XmlElement el && el.GetAttribute("name", Ns) == FighterHaptics.Permission) return;
            XmlElement p = doc.CreateElement("uses-permission");
            p.SetAttribute("name", Ns, FighterHaptics.Permission);
            root.PrependChild(p);
            doc.Save(file);
        }
    }
}
#endif
