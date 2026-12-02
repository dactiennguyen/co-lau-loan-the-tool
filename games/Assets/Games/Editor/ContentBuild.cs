using System.Collections.Generic;
using System.IO;
using System.Linq;
using Games.UI.Screens;
using Games.UI.Specs;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.AddressableAssets.Settings.GroupSchemas;
using UnityEngine;

namespace Games.EditorTools
{
    /// <summary>
    /// Dữ liệu game tải sau (games/README.md mục "Dữ liệu tải sau"): mọi bộ ảnh trong <see cref="ContentSpec.Folder"/> vào
    /// nhóm Addressables <see cref="GroupName"/>, mỗi bộ một gói nén LZMA, để trên mạng (<see cref="ContentSpec.RemoteUrl"/>).
    /// <see cref="Configure"/> đặt lại toàn bộ cấu hình từ code mỗi lần build, nên không phải chỉnh tay trong cửa sổ Groups.
    /// Build xong, các file cần đăng nằm trong <c>ServerData/&lt;BuildTarget&gt;</c> (danh mục <c>catalog_&lt;đời&gt;.json</c>,
    /// <c>.hash</c> và các gói <c>.bundle</c>).
    /// </summary>
    public static class ContentBuild
    {
        /// <summary>Mã hoá tại chỗ mọi gói <c>.bundle</c> trong <paramref name="folder"/> (danh mục <c>.json</c>, <c>.hash</c> để nguyên).</summary>
        public static void Encrypt(string folder)
        {
            foreach (string file in Directory.GetFiles(folder, "*.bundle"))
            {
                string tmp = file + ".enc";
                ContentCrypto.Transform(file, tmp, Path.GetFileName(file));
                File.Delete(file);
                File.Move(tmp, file);
            }
        }

        public const string GroupName = "GameArt";
        public const string ServerData = "ServerData";

        [MenuItem("Games/Dữ liệu tải sau/Cấu hình Addressables")]
        public static void ConfigureMenu() => Configure(null);

        [MenuItem("Games/Dữ liệu tải sau/Build dữ liệu (nền tảng đang chọn)")]
        public static void BuildMenu()
        {
            if (!Build(null, out string error)) Debug.LogError(error);
        }

        /// <param name="remoteUrl">Chỗ để dữ liệu; null là <see cref="ContentSpec.RemoteUrl"/> (repo tải game).</param>
        public static AddressableAssetSettings Configure(string remoteUrl)
        {
            AddressableAssetSettings settings = AddressableAssetSettingsDefaultObject.GetSettings(true);
            settings.BuildRemoteCatalog = true;
            settings.OverridePlayerVersion = ContentSpec.Generation;
            // Màn splash tự kiểm tra danh mục mới (ContentUpdater), để còn hỏi người chơi trước khi tải.
            settings.DisableCatalogUpdateOnStartup = true;
            // Build() tự build dữ liệu rồi mã hoá; để Addressables build lại lúc build bản cài sẽ ghi đè gói mã hoá bằng gói thường.
            settings.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.DoNotBuildWithPlayer;

            AddressableAssetProfileSettings profiles = settings.profileSettings;
            string profile = settings.activeProfileId;
            profiles.SetValue(profile, AddressableAssetSettings.kRemoteBuildPath, ServerData + "/[BuildTarget]");
            profiles.SetValue(profile, AddressableAssetSettings.kRemoteLoadPath, remoteUrl ?? ContentSpec.RemoteUrl);
            settings.RemoteCatalogBuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            settings.RemoteCatalogLoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);

            AddressableAssetGroup group = settings.FindGroup(GroupName) ?? settings.CreateGroup(GroupName, false, false, true, null,
                typeof(BundledAssetGroupSchema), typeof(ContentUpdateGroupSchema));
            var bundled = group.GetSchema<BundledAssetGroupSchema>() ?? group.AddSchema<BundledAssetGroupSchema>();
            bundled.BuildPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteBuildPath);
            bundled.LoadPath.SetVariableByName(settings, AddressableAssetSettings.kRemoteLoadPath);
            bundled.Compression = BundledAssetGroupSchema.BundleCompressionMode.LZMA;
            bundled.BundleMode = BundledAssetGroupSchema.BundlePackingMode.PackSeparately;
            bundled.BundleNaming = BundledAssetGroupSchema.BundleNamingStyle.AppendHash;
            bundled.UseAssetBundleCache = true;
            bundled.UseAssetBundleCrc = true;
            bundled.RetryCount = 3;
            // Gói mã hoá (ContentCrypto): app tự tải vào kho riêng (ContentCache) rồi nạp qua provider này.
            // Setter của AssetBundleProviderType là internal: ghi thẳng trường được lưu.
            typeof(BundledAssetGroupSchema)
                .GetField("m_AssetBundleProviderType", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                ?.SetValue(bundled, new UnityEngine.ResourceManagement.Util.SerializedType { Value = typeof(EncryptedBundleProvider) });
            EditorUtility.SetDirty(bundled);
            bundled.IncludeInBuild = true;
            var update = group.GetSchema<ContentUpdateGroupSchema>() ?? group.AddSchema<ContentUpdateGroupSchema>();
            update.StaticContent = false;

            var wanted = new HashSet<string>();
            foreach (string address in ContentSpec.Addresses)
            {
                string path = ContentSpec.Folder + "/" + address + ".asset";
                string guid = AssetDatabase.AssetPathToGUID(path);
                if (string.IsNullOrEmpty(guid) || !File.Exists(path)) throw new FileNotFoundException("Thiếu bộ ảnh tải sau", path);
                AddressableAssetEntry entry = settings.CreateOrMoveEntry(guid, group, false, false);
                entry.address = address;
                entry.SetLabel(ContentSpec.Label, true, true, false);
                wanted.Add(guid);
            }
            foreach (AddressableAssetEntry stale in group.entries.Where(e => !wanted.Contains(e.guid)).ToList())
            {
                group.RemoveAssetEntry(stale, false);
            }

            settings.SetDirty(AddressableAssetSettings.ModificationEvent.BatchModification, null, true, true);
            MakeBootArt();
            AssetDatabase.SaveAssets();
            return settings;
        }

        public const string BootArtPath = "Assets/Games/Resources/" + ContentSpec.BootArt + ".asset";

        /// <summary>
        /// Bộ ảnh khởi động (<see cref="ContentSpec.BootArt"/>, trong bản cài): chép các ảnh <see cref="ContentSpec.BootKeys"/>
        /// và ba font từ <c>Content/HudArt</c>, để màn tải, hộp hỏi tải, hộp báo lỗi vẽ được khi chưa có dữ liệu tải sau.
        /// </summary>
        [MenuItem("Games/Dữ liệu tải sau/Dựng bộ ảnh khởi động")]
        public static void MakeBootArt()
        {
            HudArt full = AssetDatabase.LoadAssetAtPath<HudArt>(ContentSpec.Folder + "/" + HudArtSpec.Resource + ".asset");
            if (full == null) throw new FileNotFoundException("Thiếu HudArt", ContentSpec.Folder);
            HudArt boot = AssetDatabase.LoadAssetAtPath<HudArt>(BootArtPath);
            bool created = boot == null;
            if (created) boot = ScriptableObject.CreateInstance<HudArt>();
            boot.sprites = new List<HudArt.Entry>();
            foreach (string key in ContentSpec.BootKeys)
            {
                Sprite sprite = full.Get(key);
                if (sprite == null) throw new KeyNotFoundException($"HudArt không có ảnh {key}");
                boot.sprites.Add(new HudArt.Entry { key = key, sprite = sprite });
            }
            boot.heading = full.heading;
            boot.body = full.body;
            boot.title = full.title;
            if (created) AssetDatabase.CreateAsset(boot, BootArtPath);
            else EditorUtility.SetDirty(boot);
        }

        /// <summary>Cấu hình rồi build dữ liệu cho nền tảng đang chọn (gọi trước khi build bản cài).</summary>
        public static bool Build(string remoteUrl, out string error)
        {
            Configure(remoteUrl);
            string output = Path.Combine(ServerData, EditorUserBuildSettings.activeBuildTarget.ToString());
            if (Directory.Exists(output)) Directory.Delete(output, true);
            AddressableAssetSettings.BuildPlayerContent(out AddressablesPlayerBuildResult result);
            error = result.Error;
            if (!string.IsNullOrEmpty(error)) return false;
            Encrypt(output);
            long bytes = Directory.Exists(output) ? Directory.GetFiles(output).Sum(f => new FileInfo(f).Length) : 0;
            Debug.Log($"ContentBuild {EditorUserBuildSettings.activeBuildTarget}: {bytes / (1024 * 1024)} MB trong {output}");
            return true;
        }
    }
}
