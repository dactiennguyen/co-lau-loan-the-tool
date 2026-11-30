using Games.UI.Specs;
using UnityEngine;

namespace Games
{
    public static class AppPrefs
    {
        public static bool Remember
        {
            get => PlayerPrefs.GetInt(AppSpec.Prefs.Remember, 1) == 1;
            set { PlayerPrefs.SetInt(AppSpec.Prefs.Remember, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static string LastUser
        {
            get => PlayerPrefs.GetString(AppSpec.Prefs.LastUser, "");
            set { PlayerPrefs.SetString(AppSpec.Prefs.LastUser, value ?? ""); PlayerPrefs.Save(); }
        }
    }
}
