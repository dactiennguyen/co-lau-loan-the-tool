using System.IO;
using Games.UI.Screens;
using UnityEditor;
using UnityEngine;

namespace Games.EditorTools
{
    public static class LoginAssetImport
    {
        const string Root = "Assets/GameAssets/";
        const string DirectoryPath = "Assets/Games/Resources";
        const string LoginPath = DirectoryPath + "/GameLogin.asset";

        // Giữ GUID của GameLogin.asset khi cập nhật liên kết để các tham chiếu hiện có vẫn dùng được.
        [MenuItem("Games/Giao diện/Nhập assets đăng nhập")]
        public static void Import()
        {
            var art = AssetDatabase.LoadAssetAtPath<LoginArt>(LoginPath);
            bool create = art == null;
            if (create) art = ScriptableObject.CreateInstance<LoginArt>();
            art.background = Load<Sprite>("ui/x1/bg_login.jpg");
            art.panel = Load<Sprite>("unclassified/panel-login-3.png");
            art.input = Load<Sprite>("unclassified/input-tf-0.png");
            art.orange = Load<Sprite>("unclassified/btn-orange-2.png");
            art.green = Load<Sprite>("unclassified/btn-green-2.png");
            art.red = Load<Sprite>("ui/x1/btn_red.png");
            art.checkOff = Load<Sprite>("unclassified/checkbox-0.png");
            art.checkOn = Load<Sprite>("unclassified/checkbox-1.png");
            art.age = Load<Sprite>("ui/x1/age_banner.png");
            art.body = Load<Font>("fonts/ttf/chelthm_regular.ttf");
            art.heading = Load<Font>("fonts/ttf/chelthm.ttf");
            art.field = Load<Font>("fonts/ttf/barmene_bold.ttf");
            if (create)
            {
                if (!AssetDatabase.IsValidFolder(DirectoryPath))
                    AssetDatabase.CreateFolder("Assets/Games", "Resources");
                AssetDatabase.CreateAsset(art, LoginPath);
            }
            EditorUtility.SetDirty(art);
            AssetDatabase.SaveAssets();
        }

        static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(Root + path) ?? throw new FileNotFoundException(path);
    }
}
