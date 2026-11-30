using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI.Screens;
using UnityEngine;
using UnityEngine.UI;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static readonly Dictionary<string, string> CreateRows = new Dictionary<string, string>
        {
            { "gender", "Giới Tính" }, { "element", "Hệ" }, { "face", "Khuôn Mặt" },
            { "hair", "Kiểu Tóc" }, { "haircolor", "Màu Tóc" }, { "skin", "Màu Da" },
        };

        static async Task<bool> CreateWith(GameApp app, LocalAuthService auth, string spec)
        {
            await SignIn(app, auth);
            app.Server = app.Servers[0];
            app.Character = null;
            CharacterCreateScreen screen = app.Show<CharacterCreateScreen>();
            screen.OnShow();
            Transform form = screen.Root.Find("Form");
            var picks = new List<KeyValuePair<string, int>>();
            foreach (string part in spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || !CreateRows.ContainsKey(kv[0].Trim()) || !int.TryParse(kv[1], out int n) || n < 0)
                    throw new ArgumentException($"create:{spec}: '{part}' không hợp lệ. Khoá: {string.Join(", ", CreateRows.Keys)}");
                picks.Add(new KeyValuePair<string, int>(kv[0].Trim(), n));
            }
            picks.Sort((x, y) => (y.Key == "gender").CompareTo(x.Key == "gender"));
            foreach (var p in picks)
                for (int i = 0; i < p.Value; i++) Click(Find<Button>(form, CreateRows[p.Key] + "/Next"));
            return true;
        }
    }
}
