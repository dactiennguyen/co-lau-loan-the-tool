using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Games.Core.Auth;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        static readonly Dictionary<string, int> CreateRows = new Dictionary<string, int>
        {
            { "gender", CharacterOptionSet.Gender }, { "element", CharacterOptionSet.Element }, { "face", CharacterOptionSet.Face },
            { "hair", CharacterOptionSet.Hair }, { "haircolor", CharacterOptionSet.HairColor }, { "skin", CharacterOptionSet.Skin },
        };

        /// <summary><c>create:gender=1+hair=2+haircolor=6…</c>: mở màn Tạo nhân vật rồi chọn lựa chọn số n (từ 0) của từng hàng; giới tính
        /// chọn trước vì đổi giới tính đưa Khuôn mặt và Kiểu tóc về lựa chọn đầu.</summary>
        static async Task<bool> CreateWith(GameApp app, LocalAuthService auth, string spec)
        {
            await SignIn(app, auth);
            app.Character = null;
            CharacterCreateScreen screen = app.Show<CharacterCreateScreen>();
            var picks = new List<KeyValuePair<string, int>>();
            foreach (string part in spec.Split(new[] { '+' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] kv = part.Split('=');
                if (kv.Length != 2 || !CreateRows.ContainsKey(kv[0].Trim()) || !int.TryParse(kv[1], out int n) || n < 0)
                    throw new ArgumentException($"create:{spec}: '{part}' không hợp lệ. Khoá: {string.Join(", ", CreateRows.Keys)}");
                picks.Add(new KeyValuePair<string, int>(kv[0].Trim(), n));
            }
            picks.Sort((x, y) => (y.Key == "gender").CompareTo(x.Key == "gender"));
            foreach (KeyValuePair<string, int> p in picks)
                if (p.Value != 0 && !screen.Pick(CreateRows[p.Key], p.Value))
                    throw new ArgumentException($"create:{spec}: hàng '{p.Key}' không có lựa chọn số {p.Value}");
            return true;
        }
    }
}
