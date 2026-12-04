using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>Kiểm tra phiên bản lúc mở game (docs/app/loading-screen.md mục "Kiểm tra phiên bản").</summary>
    public class AppVersionTests
    {
        const string Android = "{\"schema\":1,\"platform\":\"android\",\"minimumVersion\":\"0.1.80\",\"latestVersion\":\"0.1.85\"," +
                               "\"updateUrl\":\"https://example.com/a.apk\",\"message\":\"\"}";

        [Test]
        public void Versions_compare_number_by_number()
        {
            Assert.AreEqual(1, AppVersion.Compare("0.1.100", "0.1.99"), "so như số, không như chuỗi");
            Assert.AreEqual(-1, AppVersion.Compare("0.1.9", "0.1.10"));
            Assert.AreEqual(0, AppVersion.Compare("0.1.0", "0.1"));
            Assert.AreEqual(-1, AppVersion.Compare("0.9.9", "1.0.0"));
            Assert.IsNull(AppVersion.Compare("0.1.x", "0.1.2"));
            Assert.IsNull(AppVersion.Compare("", "0.1.2"));
            Assert.IsNull(AppVersion.Compare("0.1.-2", "0.1.2"));
        }

        [Test]
        public void Below_minimum_is_required_below_latest_is_newer()
        {
            VersionInfo info = AppVersion.Parse(Android, "android");
            Assert.IsNotNull(info);
            Assert.AreEqual(VersionVerdict.Required, AppVersion.Judge("0.1.79", info));
            Assert.AreEqual(VersionVerdict.Newer, AppVersion.Judge("0.1.80", info));
            Assert.AreEqual(VersionVerdict.Newer, AppVersion.Judge("0.1.84", info));
            Assert.AreEqual(VersionVerdict.Ok, AppVersion.Judge("0.1.85", info));
            Assert.AreEqual(VersionVerdict.Ok, AppVersion.Judge("0.1.90", info), "bản mới hơn file (chưa đăng) vẫn chơi");
            Assert.AreEqual(VersionVerdict.Ok, AppVersion.Judge("0.1.79", null), "không tải được: đi tiếp");
            Assert.AreEqual(VersionVerdict.Ok, AppVersion.Judge("dev", info), "phiên bản lạ: đi tiếp");
        }

        [Test]
        public void Bad_files_are_ignored()
        {
            Assert.IsNull(AppVersion.Parse("", "android"));
            Assert.IsNull(AppVersion.Parse("<html>Not Found</html>", "android"));
            Assert.IsNull(AppVersion.Parse(Android, "windows"), "file của nền tảng khác");
            Assert.IsNull(AppVersion.Parse(Android.Replace("\"schema\":1", "\"schema\":2"), "android"));
            Assert.IsNull(AppVersion.Parse(Android.Replace("https://example.com/a.apk", ""), "android"), "không có link cập nhật");
        }

        [Test]
        public void Message_of_the_file_replaces_the_default_text()
        {
            VersionInfo info = AppVersion.Parse(Android, "android");
            Assert.AreEqual(VersionSpec.Required, AppVersion.RequiredText(info));
            Assert.AreEqual("Đã có phiên bản mới, vui lòng cập nhật để tiếp tục chơi.", AppVersion.RequiredText(null));
            info.message = "Bảo trì xong, hãy tải bản mới";
            Assert.AreEqual("Bảo trì xong, hãy tải bản mới", AppVersion.RequiredText(info));
        }

        [Test]
        public void Only_production_android_windows_macos_are_checked()
        {
            Assert.IsTrue(AppVersion.ShouldCheck("production", RuntimePlatform.Android));
            Assert.IsTrue(AppVersion.ShouldCheck("production", RuntimePlatform.WindowsPlayer));
            Assert.IsTrue(AppVersion.ShouldCheck("production", RuntimePlatform.OSXPlayer));
            Assert.IsFalse(AppVersion.ShouldCheck("production", RuntimePlatform.IPhonePlayer), "iOS không kiểm (người dùng 04/12)");
            Assert.IsFalse(AppVersion.ShouldCheck("production", RuntimePlatform.OSXEditor));
            Assert.IsFalse(AppVersion.ShouldCheck("dev", RuntimePlatform.Android));
            Assert.IsFalse(AppVersion.ShouldCheck("editor", RuntimePlatform.WindowsPlayer));
            Assert.AreEqual("https://github.com/anhhungloanthe/anhhungloanthe-release/releases/latest/download/version-android.json",
                AppVersion.Url("android"));
        }
    }
}
