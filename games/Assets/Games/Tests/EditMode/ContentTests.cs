using System.IO;
using System.Linq;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;

namespace Games.Tests
{
    /// <summary>Dữ liệu tải sau (games/README.md mục "Dữ liệu tải sau").</summary>
    public sealed class ContentTests
    {
        [Test]
        public void EveryAddressIsAFileInContentAndNotInResources()
        {
            foreach (string address in ContentSpec.Addresses)
            {
                Assert.IsTrue(File.Exists($"{ContentSpec.Folder}/{address}.asset"), address);
                Assert.IsFalse(File.Exists($"Assets/Games/Resources/{address}.asset"), $"{address} còn trong Resources: sẽ vào bản cài");
            }
            Assert.AreEqual(ContentSpec.Addresses.Length, ContentSpec.Addresses.Distinct().Count());
        }

        [Test]
        public void ContentFolderHoldsOnlyListedSets()
        {
            string[] files = Directory.GetFiles(ContentSpec.Folder, "*.asset").Select(Path.GetFileNameWithoutExtension).ToArray();
            CollectionAssert.AreEquivalent(ContentSpec.Addresses, files, "Thêm bộ ảnh vào Content thì thêm vào ContentSpec.Addresses");
        }

        [Test]
        public void EditorLoadsSetsStraightFromProject()
        {
            Assert.NotNull(HudArt.Load());
            Assert.NotNull(ItemArt.Load());
            Assert.NotNull(GameContent.Load<MapArt>(MapViewSpec.ArtResource));
            Assert.IsNull(GameContent.Load<MapArt>("KhongCo"));
        }

        [Test]
        public void SplashArtStaysInInstall()
        {
            // Màn splash chạy trước khi tải: ảnh của nó phải nằm trong bản cài.
            Assert.IsTrue(File.Exists($"Assets/Games/Resources/{LoginScreenSpec.ArtResource}.asset"));
            CollectionAssert.DoesNotContain(ContentSpec.Addresses, LoginScreenSpec.ArtResource);
        }

        [Test]
        public void BootArtHoldsEverythingTheLoadingScreenDraws()
        {
            HudArt boot = UnityEngine.Resources.Load<HudArt>(ContentSpec.BootArt);
            Assert.NotNull(boot, "Thiếu Resources/BootArt (menu Games › Dữ liệu tải sau › Dựng bộ ảnh khởi động)");
            foreach (string key in ContentSpec.BootKeys) Assert.NotNull(boot.Get(key), key);
            Assert.NotNull(boot.title);
            Assert.NotNull(boot.heading);
            Assert.NotNull(boot.body);
            Assert.LessOrEqual(boot.sprites.Count, ContentSpec.BootKeys.Length, "Bộ khởi động chỉ giữ ảnh cần trước khi tải");
        }

        [Test]
        public void AddressablesGroupMatchesSpec()
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.Settings;
            Assert.NotNull(settings, "Chưa có Assets/AddressableAssetsData (menu Games › Dữ liệu tải sau › Cấu hình)");
            AddressableAssetGroup group = settings.FindGroup(EditorTools.ContentBuild.GroupName);
            Assert.NotNull(group);
            CollectionAssert.AreEquivalent(ContentSpec.Addresses, group.entries.Select(e => e.address).ToArray());
            Assert.IsTrue(group.entries.All(e => e.labels.Contains(ContentSpec.Label)));
            var bundled = group.GetSchema<BundledAssetGroupSchema>();
            Assert.AreEqual(BundledAssetGroupSchema.BundleCompressionMode.LZMA, bundled.Compression);
            Assert.AreEqual(AddressableAssetSettings.kRemoteLoadPath, bundled.LoadPath.GetName(settings));
            Assert.IsTrue(settings.BuildRemoteCatalog);
            Assert.AreEqual(ContentSpec.Generation, settings.OverridePlayerVersion);
        }

        // Ví dụ chạy giả lập com.mh.c.sqi.a(long) trong lib.
        [TestCase(512, "512 B")]
        [TestCase(1024, "1 KB")]
        [TestCase(1048576, "1,00 MB")]
        [TestCase(12635340, "12,04 MB")]
        public void SizeReadsLikeTheGame(long bytes, string text) => Assert.AreEqual(text, ContentSpec.Size(bytes));

        // Ví dụ chạy giả lập sqa.j() (sqb.h() + sqi.a(done, total)).
        [TestCase(346031, 1048576, "33%  (0,33/1,00 MB)")]
        [TestCase(3670016, 12582912, "29%  (3,50/12,00 MB)")]
        [TestCase(0, 2048, "0%  (0/2 KB)")]
        [TestCase(1024, 1047552, "0%  (1/1023 KB)")]
        [TestCase(999, 1000, "99%  (999/1000 B)")]
        [TestCase(5, 0, "0%")]
        [TestCase(-3, 1000, "0%  (0/1000 B)")]
        [TestCase(2000, 1000, "100%  (1000/1000 B)")]
        public void PercentTextReadsLikeTheGame(long done, long total, string text) =>
            Assert.AreEqual(text, ContentSpec.PercentText(done, total));

        [Test]
        public void AskTextHasHeadingSizeAndQuestion()
        {
            Assert.AreEqual("Cần tải dữ liệu game!\nDung lượng cần tải: 1,00 MB\nBạn có muốn tải về không?", ContentSpec.AskText(1048576, false));
            StringAssert.StartsWith("Phát hiện có bản cập nhật mới!\n", ContentSpec.AskText(1, true));
        }

        [TestCase(404, "", "\n(Mã lỗi: M-H404)")]
        [TestCase(0, "java.net.UnknownHostException", "\n(Mã lỗi: M-DNS)")]
        [TestCase(0, "Request timeout", "\n(Mã lỗi: M-TO)")]
        [TestCase(0, "Connection refused", "\n(Mã lỗi: M-CONN)")]
        [TestCase(0, "SSL CA certificate error", "\n(Mã lỗi: M-SSL)")]
        [TestCase(0, "Unknown Error", "\n(Mã lỗi: M-NET)")]
        public void ErrorCodeLikeTheGame(long http, string error, string code) => Assert.AreEqual(code, ContentSpec.ErrorCode(http, error));

        [TestCase("RemoteProviderException : Unable to load asset bundle from : https://x/a.bundle\nUnityWebRequest result : ProtocolError : HTTP/1.1 404 Not Found\nResponseCode : 404, Method : GET", 404)]
        [TestCase("Cannot connect to destination host", 0)]
        public void HttpStatusFromAddressablesError(string error, long status) => Assert.AreEqual(status, ContentUpdater.HttpStatus(error));
    }
}
