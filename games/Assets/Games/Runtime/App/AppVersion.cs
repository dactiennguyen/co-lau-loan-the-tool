using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.Networking;

namespace Games
{
    /// <summary>
    /// Một file <c>version-&lt;nền tảng&gt;.json</c>, cùng tên trường với JSON của game gốc (<c>com.mh.c.sqp.a</c>: schema,
    /// platform, minimumVersion, latestVersion, updateUrl, message; assetBaseUrl bản làm lại không dùng).
    /// </summary>
    [Serializable]
    public sealed class VersionInfo
    {
        public int schema;
        public string platform;
        public string minimumVersion;
        public string latestVersion;
        public string updateUrl;
        public string message;
    }

    public enum VersionVerdict
    {
        /// <summary>Đủ mới, hay không kiểm được (fail-open như game gốc).</summary>
        Ok,
        /// <summary>Có bản mới hơn, chưa bắt buộc.</summary>
        Newer,
        /// <summary>Thấp hơn <c>minimumVersion</c>: phải cập nhật mới chơi được.</summary>
        Required,
    }

    /// <summary>Luật kiểm tra phiên bản (docs/app/loading-screen.md mục "Kiểm tra phiên bản").</summary>
    public static class AppVersion
    {
        /// <summary>
        /// Tên nền tảng trong file. iOS không kiểm (người dùng 04/12: iOS cập nhật qua TestFlight, App Store), Editor và
        /// các nền tảng khác cũng không: null.
        /// </summary>
        public static string Platform(RuntimePlatform p) => p switch
        {
            RuntimePlatform.Android => "android",
            RuntimePlatform.WindowsPlayer => "windows",
            RuntimePlatform.OSXPlayer => "macos",
            _ => null,
        };

        /// <summary>Chỉ bản production mới kiểm: bản dev (dữ liệu giả, chạy Offline) và Editor bỏ qua.</summary>
        public static bool ShouldCheck(string flavor, RuntimePlatform p) => flavor == "production" && Platform(p) != null;

        public static string Url(string platform) => VersionSpec.BaseUrl + platform + ".json";

        /// <summary>Đọc file; hỏng, sai schema, sai nền tảng hay thiếu link thì null (bỏ qua, như "fail-open" của game gốc).</summary>
        public static VersionInfo Parse(string json, string platform)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            VersionInfo info;
            try
            {
                info = JsonUtility.FromJson<VersionInfo>(json);
            }
            catch (Exception)
            {
                return null;
            }
            if (info == null || info.schema != VersionSpec.Schema || info.platform != platform) return null;
            if (string.IsNullOrWhiteSpace(info.updateUrl)) return null;
            return info;
        }

        /// <summary>So hai phiên bản dạng <c>a.b.c</c> theo từng số (0.1.100 &gt; 0.1.99); sai dạng thì null.</summary>
        public static int? Compare(string a, string b)
        {
            int[] x = Numbers(a), y = Numbers(b);
            if (x == null || y == null) return null;
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                int p = i < x.Length ? x[i] : 0, q = i < y.Length ? y[i] : 0;
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        static int[] Numbers(string v)
        {
            if (string.IsNullOrWhiteSpace(v)) return null;
            string[] parts = v.Trim().Split('.');
            var n = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                if (!int.TryParse(parts[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out n[i])) return null;
            }
            return n;
        }

        /// <summary>Bản <paramref name="current"/> so với file: thấp hơn minimumVersion là Required, thấp hơn latestVersion là Newer.</summary>
        public static VersionVerdict Judge(string current, VersionInfo info)
        {
            if (info == null) return VersionVerdict.Ok;
            if (Compare(current, info.minimumVersion) < 0) return VersionVerdict.Required;
            if (Compare(current, info.latestVersion) < 0) return VersionVerdict.Newer;
            return VersionVerdict.Ok;
        }

        /// <summary>Chữ hộp bắt buộc: <c>message</c> của file, không có thì chữ của game gốc (<c>sqp.b</c>).</summary>
        public static string RequiredText(VersionInfo info) =>
            info != null && !string.IsNullOrWhiteSpace(info.message) ? info.message : VersionSpec.Required;
    }

    /// <summary>
    /// Tải file phiên bản cho màn splash: <see cref="Begin"/> một lần rồi <see cref="Tick"/> mỗi khung hình tới khi
    /// <see cref="Done"/>. Mỗi lần chờ tối đa <see cref="VersionSpec.TimeoutSeconds"/>, thử <see cref="VersionSpec.Tries"/> lần;
    /// lỗi thì <see cref="Info"/> null và game đi tiếp.
    /// </summary>
    public sealed class VersionCheck
    {
        UnityWebRequest _request;
        string _platform;
        int _tries;

        public bool Done { get; private set; }
        public VersionInfo Info { get; private set; }

        public void Begin(string platform)
        {
            _platform = platform;
            _tries = 0;
            Done = false;
            Info = null;
            Send();
        }

        void Send()
        {
            _tries++;
            _request = UnityWebRequest.Get(AppVersion.Url(_platform));
            _request.timeout = VersionSpec.TimeoutSeconds;
            _request.SendWebRequest();
        }

        public void Tick()
        {
            if (Done || _request == null || !_request.isDone) return;
            bool ok = _request.result == UnityWebRequest.Result.Success;
            string text = ok ? _request.downloadHandler.text : null;
            string error = _request.error;
            long code = _request.responseCode;
            _request.Dispose();
            _request = null;
            if (!ok && code != 404 && _tries < VersionSpec.Tries)
            {
                Send();
                return;
            }
            Info = ok ? AppVersion.Parse(text, _platform) : null;
            if (Info == null) Debug.Log($"Kiểm tra phiên bản bỏ qua (fail-open): {(ok ? "file không hợp lệ" : $"{code} {error}")}");
            Done = true;
        }
    }
}
