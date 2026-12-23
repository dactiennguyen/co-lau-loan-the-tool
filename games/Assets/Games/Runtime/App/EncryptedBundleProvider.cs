using System;
using System.ComponentModel;
using System.IO;
using UnityEngine;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace Games
{
    /// <summary>
    /// Nạp gói Addressables đã mã hoá (<see cref="ContentCrypto"/>) từ kho trên máy (<see cref="ContentCache"/>). Không tự tải:
    /// màn splash tải trước (<see cref="ContentUpdater"/>); gói chưa có thì báo lỗi. Gói trong kho là LZ4, đọc qua
    /// <see cref="ContentCrypto.DecryptStream"/> nên đọc tới đâu giải tới đó, không bung cả gói ra RAM hay ra đĩa.
    /// <c>ContentBuild</c> đặt lớp này làm provider của nhóm <c>GameArt</c>.
    /// </summary>
    [DisplayName("Encrypted AssetBundle Provider"), UnityEngine.Scripting.Preserve]
    public sealed class EncryptedBundleProvider : AssetBundleProvider
    {
        public override void Provide(ProvideHandle handle) => new EncryptedBundle().Start(handle);

        public override Type GetDefaultType(IResourceLocation location) => typeof(IAssetBundleResource);

        public override void Release(IResourceLocation location, object asset) => (asset as EncryptedBundle)?.Unload();

        sealed class EncryptedBundle : IAssetBundleResource
        {
            AssetBundle _bundle;
            Stream _stream;

            public AssetBundle GetAssetBundle() => _bundle;

            ProvideHandle _handle;
            AssetBundleCreateRequest _request;
            string _name;
            bool _finished;

            public void Start(ProvideHandle handle)
            {
                _handle = handle;
                _name = ContentCache.FileName(handle.ResourceManager.TransformInternalId(handle.Location));
                string path = ContentCache.PathFor(_name);
                if (!File.Exists(path))
                {
                    _finished = true;
                    handle.Complete<EncryptedBundle>(null, false, new FileNotFoundException("Chưa tải gói dữ liệu", _name));
                    return;
                }
                _stream = new ContentCrypto.DecryptStream(path, _name);
                _request = AssetBundle.LoadFromStreamAsync(_stream);
                _request.completed += _ => Finish();
                // GameContent.Get gọi WaitForCompletion cho bộ ảnh chưa nạp sẵn: đọc assetBundle bắt Unity nạp xong ngay.
                handle.SetWaitForCompletionCallback(() =>
                {
                    Finish();
                    return true;
                });
            }

            void Finish()
            {
                if (_finished) return;
                _finished = true;
                _bundle = _request.assetBundle;
                if (_bundle != null)
                {
                    _handle.Complete(this, true, null);
                    return;
                }
                Unload();
                // Gói trong kho hỏng (khoá khác, file cụt): xoá để Thử lại tải lại gói này thay vì lỗi mãi.
                ContentCache.Discard(_name);
                var error = new InvalidDataException($"Không mở được gói {_name}");
                CrashReports.Report(error);
                _handle.Complete<EncryptedBundle>(null, false, error);
            }

            public void Unload()
            {
                if (_bundle != null) _bundle.Unload(true);
                _bundle = null;
                _stream?.Dispose();
                _stream = null;
            }
        }
    }
}
