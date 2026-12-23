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
        public void SplashLoadsOnlyPreMapSetsTheRestLoadsInBackground()
        {
            CollectionAssert.IsSubsetOf(ContentSpec.BootLoad, ContentSpec.Addresses);
            Assert.AreEqual(ContentSpec.BootLoad.Length, ContentSpec.BootLoad.Distinct().Count());
            // Màn tải, hộp thoại, bảng vật phẩm, hộp chờ, màn tạo nhân vật: phải có trước màn Đăng nhập.
            foreach (string pre in new[] { HudArtSpec.Resource, ItemArtSpec.Resource, BattleViewSpec.ArtResource, CharacterCreateSpec.ArtResource,
                         CharacterRigSpec.SheetsResource, CharacterRigSpec.ExtraArtResource })
                CollectionAssert.Contains(ContentSpec.BootLoad, pre);
            // Bộ lớn chỉ bản đồ dùng thì nạp nền.
            foreach (string map in new[] { MapViewSpec.ArtResource, MapEntityViewSpec.ArtResource, CharacterRigSpec.FxArtResource, AttackViewSpec.ArtResource })
                CollectionAssert.DoesNotContain(ContentSpec.BootLoad, map);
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
            Assert.AreEqual(AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer, settings.BuildAddressablesWithPlayerBuild);
            Assert.AreEqual(typeof(EncryptedBundleProvider), bundled.AssetBundleProviderType.Value);
        }

        [Test]
        public void CryptoRoundTripsAndChangesEveryFile()
        {
            string dir = Path.Combine(Path.GetTempPath(), "ahlt-crypto-" + System.Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var data = new byte[100_003];
                new System.Random(7).NextBytes(data);
                for (int i = 0; i < 4096; i++) data[i] = 0; // khối giống nhau: CTR không được lộ hình mẫu như ECB
                string plain = Path.Combine(dir, "a"), enc = Path.Combine(dir, "b"), back = Path.Combine(dir, "c");
                File.WriteAllBytes(plain, data);
                ContentCrypto.Transform(plain, enc, "x_abc.bundle");
                byte[] e = File.ReadAllBytes(enc);
                Assert.AreEqual(data.Length, e.Length, "CTR không thêm byte");
                CollectionAssert.AreNotEqual(e.Take(16).ToArray(), e.Skip(16).Take(16).ToArray());
                ContentCrypto.Transform(enc, back, "x_abc.bundle");
                CollectionAssert.AreEqual(data, File.ReadAllBytes(back));

                ContentCrypto.Transform(plain, back, "x_khac.bundle");
                CollectionAssert.AreNotEqual(e, File.ReadAllBytes(back), "tên khác thì nonce khác");

                using (var s = new ContentCrypto.DecryptStream(enc, "x_abc.bundle"))
                {
                    var buf = new byte[37];
                    foreach (long at in new long[] { 99_000, 5, 4090, 0, 65_530 })
                    {
                        s.Position = at;
                        int n = s.Read(buf, 0, buf.Length);
                        CollectionAssert.AreEqual(data.Skip((int)at).Take(n).ToArray(), buf.Take(n).ToArray(), $"đọc ở {at}");
                    }
                    Assert.AreEqual(data.Length, s.Length);
                }
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Test]
        public void KeyStreamMatchesAesCtrBlockByBlock()
        {
            // Dòng khoá sinh theo đoạn phải trùng AES-CTR từng khối (nonce ‖ chỉ số khối, big-endian), kể cả qua ranh giới đoạn.
            var key = (byte[])typeof(ContentCrypto).GetMethod("Key", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, null);
            const string name = "x_abc.bundle";
            ulong nonce = ContentCrypto.Nonce(name);
            var stream = new byte[600 * ContentCrypto.Block + 5];
            using (var ks = new ContentCrypto.KeyStream(name)) ks.Apply(stream, 0, stream.Length, 0);
            // Đọc từng mẩu nhỏ, nhảy lùi nhảy tới (như Unity đọc gói) phải ra cùng dòng khoá.
            var pieces = new byte[stream.Length];
            using (var ks = new ContentCrypto.KeyStream(name))
            {
                var spans = new (int at, int n)[] { (4000, 7), (5, 3), (4090, 20), (0, 5), (8, 3992), (4110, 700), (4007, 83), (4810, stream.Length - 4810) };
                foreach ((int at, int n) in spans) ks.Apply(pieces, at, n, at);
            }
            CollectionAssert.AreEqual(stream, pieces, "đọc từng mẩu");
            using (var aes = System.Security.Cryptography.Aes.Create())
            {
                aes.Mode = System.Security.Cryptography.CipherMode.ECB;
                aes.Padding = System.Security.Cryptography.PaddingMode.None;
                aes.Key = key;
                using (var enc = aes.CreateEncryptor())
                {
                    var counter = new byte[16];
                    var block = new byte[16];
                    foreach (long index in new long[] { 0, 1, 255, 256, 257, 299, 556, 599 })
                    {
                        for (int i = 0; i < 8; i++)
                        {
                            counter[i] = (byte)(nonce >> (56 - 8 * i));
                            counter[8 + i] = (byte)(index >> (56 - 8 * i));
                        }
                        enc.TransformBlock(counter, 0, 16, block, 0);
                        CollectionAssert.AreEqual(block, stream.Skip((int)index * 16).Take(16).ToArray(), $"khối {index}");
                    }
                }
            }
            StringAssert.IsMatch("^[0-9a-f]{8}$", ContentCrypto.KeyId);
        }

        [Test]
        public void CacheFileNameDropsFolderAndQuery()
        {
            Assert.AreEqual("a_1.bundle", ContentCache.FileName("https://h/x/assets-Android-g1/a_1.bundle"));
            Assert.AreEqual("a_1.bundle", ContentCache.FileName("http://127.0.0.1:8765/StandaloneOSX/a_1.bundle?t=1"));
        }

        [Test]
        public void NewGenerationTakesUnchangedBundlesFromOldCacheWithSameKey()
        {
            string root = Path.Combine(Path.GetTempPath(), "content-adopt-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                string old = Path.Combine(root, "g4-abcd1234"), otherKey = Path.Combine(root, "g4-ffff0000");
                string folder = Path.Combine(root, "g5-abcd1234");
                Directory.CreateDirectory(old);
                Directory.CreateDirectory(otherKey);
                File.WriteAllText(Path.Combine(old, "map_1.bundle"), "cũ map");
                File.WriteAllText(Path.Combine(old, "hud_1.bundle"), "cũ hud");
                File.WriteAllText(Path.Combine(old, "gone_1.bundle"), "gói không còn dùng");
                File.WriteAllText(Path.Combine(otherKey, "item_1.bundle"), "khoá khác");

                int taken = ContentCache.Adopt(root, folder, "abcd1234", new[] { "map_1.bundle", "hud_1.bundle", "item_1.bundle", "new_2.bundle" });

                Assert.AreEqual(2, taken);
                Assert.AreEqual("cũ map", File.ReadAllText(Path.Combine(folder, "map_1.bundle")));
                Assert.AreEqual("cũ hud", File.ReadAllText(Path.Combine(folder, "hud_1.bundle")));
                Assert.IsFalse(File.Exists(Path.Combine(old, "map_1.bundle")), "chuyển chứ không chép: kho không phình gấp đôi");
                Assert.IsFalse(File.Exists(Path.Combine(folder, "item_1.bundle")), "gói mã hoá bằng khoá khác không dùng được");
                Assert.IsFalse(File.Exists(Path.Combine(folder, "new_2.bundle")));
                Assert.IsTrue(File.Exists(Path.Combine(old, "gone_1.bundle")), "gói không cần để Prune xoá cùng thư mục cũ");
                CollectionAssert.AreEquivalent(new[] { "map_1.bundle", "hud_1.bundle" },
                    Directory.GetFiles(folder).Select(Path.GetFileName).ToArray(), "không để lại file tạm");
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void AdoptKeepsBundleAlreadyInCacheAndSurvivesMissingFolders()
        {
            string root = Path.Combine(Path.GetTempPath(), "content-adopt-" + System.Guid.NewGuid().ToString("N"));
            try
            {
                Assert.AreEqual(0, ContentCache.Adopt(root, Path.Combine(root, "g5-abcd1234"), "abcd1234", new[] { "a_1.bundle" }));

                string old = Path.Combine(root, "g4-abcd1234"), folder = Path.Combine(root, "g5-abcd1234");
                Directory.CreateDirectory(old);
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(old, "a_1.bundle"), "cũ");
                File.WriteAllText(Path.Combine(folder, "a_1.bundle"), "mới");

                Assert.AreEqual(0, ContentCache.Adopt(root, folder, "abcd1234", new[] { "a_1.bundle" }));
                Assert.AreEqual("mới", File.ReadAllText(Path.Combine(folder, "a_1.bundle")));
                Assert.AreEqual(0, ContentCache.Adopt(root, folder, "abcd1234", new string[0]));
            }
            finally
            {
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        [Test]
        public void DevBuildReadsItsOwnAssetRelease()
        {
            StringAssert.EndsWith("/assets-[BuildTarget]-" + ContentSpec.Generation, ContentSpec.RemoteUrl);
            Assert.AreEqual(ContentSpec.RemoteUrl + "-dev", ContentSpec.DevRemoteUrl);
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

        [TestCase(0, 10, "0%  (0/10)")]
        [TestCase(3, 10, "30%  (3/10)")]
        [TestCase(10, 10, "100%  (10/10)")]
        [TestCase(0, 0, "0%  (0/0)")]
        public void LoadTextCountsArtSets(int done, int total, string text) =>
            Assert.AreEqual(text, ContentSpec.LoadText(done, total));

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
