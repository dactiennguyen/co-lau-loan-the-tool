using System.IO;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEditor;
using UnityEngine;

namespace Games.EditorTools
{
    public static class LoginAssetImport
    {
        const string Root = "Assets/GameAssets/";
        const string DirectoryPath = "Assets/Games/Resources";
        const string LoginPath = DirectoryPath + "/GameLogin.asset";

        [MenuItem("Games/Giao diện/Nhập assets đăng nhập")]
        public static void Import()
        {
            LoginArt art = AssetDatabase.LoadAssetAtPath<LoginArt>(LoginPath);
            bool create = art == null;
            if (create) art = ScriptableObject.CreateInstance<LoginArt>();
            art.background = Load<Sprite>("ui/x1/bg_login.jpg");
            art.splash = Load<Sprite>("ui/x1/splash.jpg");
            art.splashPortrait = Load<Sprite>("ui/x1/splash_portrait.jpg");
            art.backgroundPortrait = Load<Sprite>(LoginScreenSpec.Portrait.Background);
            art.logo = Load<Sprite>("ui/x1/logo.png");
            art.logoWide = Load<Sprite>("ui/x1/logo_wide.png");
            art.panel = Load<Sprite>("unclassified/panel-login-3.png");
            art.input = Load<Sprite>("unclassified/khung-12.png");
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
