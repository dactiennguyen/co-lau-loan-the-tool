using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Networking;
using UnityEngine.ResourceManagement.ResourceLocations;
using UnityEngine.ResourceManagement.ResourceProviders;

namespace Games
{
    /// <summary>
    /// Kho gói dữ liệu tải sau trên máy (games/README.md mục "Dữ liệu tải sau"), như <c>files/dyncache</c> của game gốc: mỗi
    /// gói một file ở <see cref="Folder"/>, vẫn mã hoá (<see cref="ContentCrypto"/>), tên file có mã băm nên có file là có đúng
    /// bản đó. Trên mạng gói là LZMA (tải nhỏ nhất); tải xong <see cref="Downloader"/> chuyển sang LZ4 một lần rồi mới lưu, để
    /// lúc nạp đọc tới đâu bung tới đó.
    /// </summary>
    public static class ContentCache
    {
        static string _folder;

        /// <summary>
        /// Thư mục kho: <c>content/&lt;đời&gt;-&lt;mã khoá&gt;</c>. Đổi đời dữ liệu hay đổi khoá (<see cref="ContentCrypto.KeyId"/>)
        /// là thư mục mới; đổi đời mà cùng khoá thì gói không đổi được lấy sang từ thư mục cũ (<see cref="AdoptAsync"/>),
        /// đổi khoá thì tải lại từ đầu. Thư mục cũ bị <see cref="Prune"/> xoá.
        /// </summary>
        public static string Folder => _folder ??= Path.Combine(Root, ContentSpec.Generation + "-" + ContentCrypto.KeyId);

        static string Root => Path.Combine(Application.persistentDataPath, "content");

        public static string FileName(string url)
        {
            int q = url.IndexOfAny(new[] { '?', '#' });
            return Path.GetFileName(q >= 0 ? url.Substring(0, q) : url);
        }

        public static string PathFor(string fileName) => Path.Combine(Folder, fileName);

        public sealed class Bundle
        {
            public string Url, Name;
            public long Size;
            public uint Crc;
            public bool Cached => File.Exists(PathFor(Name));
        }

        /// <summary>Các gói mà các mục <paramref name="assets"/> cần (theo danh mục đang dùng), mỗi gói một lần.</summary>
        public static List<Bundle> Wanted(IEnumerable<IResourceLocation> assets)
        {
            var found = new Dictionary<string, Bundle>();
            var stack = new Stack<IResourceLocation>(assets);
            while (stack.Count > 0)
            {
                IResourceLocation loc = stack.Pop();
                // Chỉ gói mã hoá tải từ máy chủ (nhóm GameArt); gói cục bộ khác (nếu có) để Addressables tự nạp.
                if (loc.Data is AssetBundleRequestOptions options && loc.ProviderId == typeof(EncryptedBundleProvider).FullName)
                {
                    string url = Addressables.ResourceManager.TransformInternalId(loc);
                    string name = FileName(url);
                    if (!found.ContainsKey(name))
                        found[name] = new Bundle { Url = url, Name = name, Size = options.BundleSize, Crc = options.Crc };
                }
                if (loc.HasDependencies)
                    foreach (IResourceLocation dep in loc.Dependencies) stack.Push(dep);
            }
            return found.Values.OrderBy(b => b.Name, StringComparer.Ordinal).ToList();
        }

        /// <summary>
        /// Lấy sang kho đời này các gói còn thiếu mà kho của đời khác (cùng khoá) đã có, trước khi tính phần phải tải: tên
        /// gói có mã băm nội dung và gói mã hoá theo tên + khoá, nên cùng tên cùng khoá là đúng file đó. Nhờ vậy tăng đời
        /// (<see cref="ContentSpec.Generation"/>) chỉ bắt tải các gói đã đổi, không tải lại cả bộ. Phải gọi trước
        /// <see cref="Prune"/> (nó xoá kho đời khác). Trả số gói đã lấy; lỗi chỉ ghi log, gói đó coi như thiếu và tải lại.
        /// Chạy nền (luồng khác): đổi tên thì tức thì, nhưng không đổi tên được thì phải chép, không để màn splash đứng hình.
        /// Đường dẫn đọc trên luồng chính trước (<see cref="Application.persistentDataPath"/> chỉ gọi được ở đó).
        /// </summary>
        public static System.Threading.Tasks.Task<int> AdoptAsync(IEnumerable<Bundle> wanted)
        {
            string root = Root, folder = Folder, keyId = ContentCrypto.KeyId;
            List<string> names = wanted.Select(b => b.Name).ToList();
            return System.Threading.Tasks.Task.Run(() => Adopt(root, folder, keyId, names));
        }

        /// <summary>
        /// <see cref="AdoptAsync"/> trên thư mục cho trước (test): tìm từng file <paramref name="names"/> chưa có
        /// trong <paramref name="folder"/> ở các thư mục anh em trong <paramref name="root"/> có tên kết thúc bằng
        /// <c>-&lt;keyId&gt;</c>, chuyển (rename; không được thì chép) vào <paramref name="folder"/>.
        /// </summary>
        internal static int Adopt(string root, string folder, string keyId, IEnumerable<string> names)
        {
            int taken = 0;
            try
            {
                if (!Directory.Exists(root)) return 0;
                string self = Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string suffix = "-" + keyId;
                List<string> others = Directory.GetDirectories(root)
                    .Where(d => Path.GetFileName(d).EndsWith(suffix, StringComparison.Ordinal))
                    .Where(d => !string.Equals(Path.GetFullPath(d).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar),
                        self, StringComparison.Ordinal))
                    .OrderBy(d => d, StringComparer.Ordinal)
                    .ToList();
                if (others.Count == 0) return 0;
                foreach (string name in names)
                {
                    string target = Path.Combine(folder, name);
                    if (File.Exists(target)) continue;
                    foreach (string dir in others)
                    {
                        string source = Path.Combine(dir, name);
                        if (!File.Exists(source)) continue;
                        if (Take(source, target))
                        {
                            taken++;
                            break;
                        }
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning($"ContentCache: không lấy được gói từ kho đời khác: {e.Message}");
            }
            if (taken > 0) Debug.Log($"ContentCache: lấy {taken} gói từ kho đời khác, không phải tải lại");
            return taken;
        }

        /// <summary>
        /// Chuyển <paramref name="source"/> thành <paramref name="target"/>: đổi tên (cùng ổ, tức thì), không được thì chép qua
        /// file tạm rồi đổi tên, để kho không bao giờ có gói chép dở mang tên thật.
        /// </summary>
        static bool Take(string source, string target)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                File.Move(source, target);
                return true;
            }
            catch (Exception move)
            {
                string temp = target + ".adopt";
                try
                {
                    File.Copy(source, temp, true);
                    File.Move(temp, target);
                    try { File.Delete(source); }
                    catch (Exception) { } // kho đời khác: Prune xoá sau
                    return true;
                }
                catch (Exception copy)
                {
                    Debug.LogWarning($"ContentCache: không lấy được {Path.GetFileName(target)} ({move.Message}; {copy.Message}), sẽ tải lại");
                    try
                    {
                        if (File.Exists(temp)) File.Delete(temp);
                    }
                    catch (Exception) { } // file tạm: Prune dọn
                    return false;
                }
            }
        }

        /// <summary>
        /// Xoá file không thuộc <paramref name="keep"/> (gói bản cũ, file tạm dở), thư mục kho của đời/khoá khác, và kho
        /// AssetBundle của Unity (gói đời g1 nạp bằng provider mặc định). Lỗi chỉ ghi log: dọn không được thì lần sau dọn.
        /// </summary>
        public static void Prune(IEnumerable<Bundle> keep)
        {
            var names = new HashSet<string>(keep.Select(b => b.Name));
            try
            {
                if (Directory.Exists(Folder))
                    foreach (string file in Directory.GetFiles(Folder))
                        if (!names.Contains(Path.GetFileName(file))) File.Delete(file);
                foreach (string dir in Directory.GetDirectories(Root))
                    if (!string.Equals(Path.GetFullPath(dir), Path.GetFullPath(Folder), StringComparison.Ordinal)) Directory.Delete(dir, true);
                foreach (string file in Directory.GetFiles(Root)) File.Delete(file); // đời g1 trở về trước không có thư mục kho
                if (Caching.cacheCount > 0) Caching.ClearCache();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"ContentCache: dọn kho chưa xong: {e.Message}");
            }
        }

        /// <summary>Xoá một gói hỏng (nạp không được) để lần thử lại tải lại gói đó.</summary>
        public static void Discard(string fileName)
        {
            try
            {
                string path = PathFor(fileName);
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"ContentCache: không xoá được gói hỏng {fileName}: {e.Message}");
            }
        }

        /// <summary>
        /// Tải lần lượt các gói còn thiếu. Mỗi gói: tải về file tạm (thử lại <see cref="Tries"/> lần), giải mã, chuyển LZ4 kèm
        /// kiểm CRC (<c>AssetBundle.RecompressAssetBundleAsync</c>), mã hoá lại rồi mới đổi tên thành file trong kho; hỏng giữa
        /// chừng thì gói đó coi như chưa có, các gói xong trước vẫn giữ. Gọi <see cref="Tick"/> mỗi khung hình.
        /// </summary>
        public sealed class Downloader
        {
            public const int Tries = 3;

            /// <summary>Không nhận thêm byte nào trong chừng này giây thì bỏ lượt tải đó (tính một lần thử hỏng).</summary>
            public const float StallSeconds = 30f;

            // Phần của mỗi gói trên thanh tiến trình: tải về, rồi giải mã, chuyển LZ4, mã hoá lại (chạy nền, không chặn khung
            // hình, nhưng trên máy yếu mất vài giây mỗi gói nên phải tính vào thanh, không thì thanh đứng như treo).
            const double FetchShare = 0.6, DecryptShare = 0.1, RecompressShare = 0.2, EncryptShare = 0.1;

            enum Stage { Fetch, Decrypt, Recompress, Encrypt }

            readonly List<Bundle> _queue;
            int _index;
            long _finished;
            Stage _stage;
            int _try;
            UnityWebRequest _request;
            Task _task;
            AssetBundleRecompressOperation _recompress;
            long _taskDone, _taskTotal; // byte đã giải mã / mã hoá của gói đang xử lý (luồng nền ghi, Interlocked)
            ulong _seenBytes;
            float _seenAt;
            float _stageAt;
            readonly float[] _took = new float[4]; // giây mỗi bước của gói đang làm, ghi log khi xong gói

            public bool Done { get; private set; }
            public bool Failed { get; private set; }
            public string Error { get; private set; }
            public long ErrorHttp { get; private set; }

            /// <summary>
            /// Số byte coi như đã xong, để vẽ thanh và chữ "x/y MB": các gói xong tính đủ; gói đang làm tính theo bước
            /// (<see cref="FetchShare"/>…), nên thanh nhích cả lúc giải mã và chuyển LZ4. Tải lại một gói (lỗi mạng) thì lùi về đầu gói đó.
            /// </summary>
            public long Downloaded
            {
                get
                {
                    if (Done || _index >= _queue.Count) return _finished;
                    return _finished + (long)(_queue[_index].Size * CurrentShare());
                }
            }

            double CurrentShare()
            {
                double Part(long done, long total) => total > 0 ? Math.Min(1.0, (double)done / total) : 0;
                switch (_stage)
                {
                    case Stage.Fetch:
                        return _request != null ? FetchShare * Part((long)_request.downloadedBytes, _queue[_index].Size) : 0;
                    case Stage.Decrypt:
                        return FetchShare + DecryptShare * Part(Interlocked.Read(ref _taskDone), _taskTotal);
                    case Stage.Recompress:
                        return FetchShare + DecryptShare + RecompressShare * (_recompress != null ? _recompress.progress : 1);
                    default:
                        return FetchShare + DecryptShare + RecompressShare + EncryptShare * Part(Interlocked.Read(ref _taskDone), _taskTotal);
                }
            }

            public Downloader(IEnumerable<Bundle> missing)
            {
                _queue = missing.ToList();
                try
                {
                    Directory.CreateDirectory(Folder);
                    Next();
                }
                catch (Exception e)
                {
                    Fail($"không tạo được kho: {e.Message}", 0);
                }
            }

            string Temp(string ext) => PathFor(_queue[_index].Name + ext);

            void Next()
            {
                if (_index >= _queue.Count)
                {
                    Done = true;
                    return;
                }
                _try = 0;
                Array.Clear(_took, 0, _took.Length);
                _stageAt = Time.realtimeSinceStartup;
                Fetch();
            }

            void Fetch()
            {
                _stage = Stage.Fetch;
                Bundle b = _queue[_index];
                _request = new UnityWebRequest(b.Url, UnityWebRequest.kHttpVerbGET)
                {
                    downloadHandler = new DownloadHandlerFile(Temp(".dl")) { removeFileOnAbort = true },
                };
                _request.SendWebRequest();
                _seenBytes = 0;
                _seenAt = Time.realtimeSinceStartup;
            }

            public void Tick()
            {
                if (Done || Failed) return;
                try
                {
                    Step();
                }
                catch (Exception e)
                {
                    // Lỗi file (đầy bộ nhớ, bị xoá giữa chừng…) phải ra hộp lỗi có nút Thử lại, không để thanh đứng mãi.
                    _request?.Dispose();
                    _request = null;
                    if (_index < _queue.Count) Cleanup();
                    Fail($"{(_index < _queue.Count ? _queue[_index].Name : "?")}: {e.Message}", 0);
                }
            }

            void Step()
            {
                switch (_stage)
                {
                    case Stage.Fetch:
                        if (!_request.isDone)
                        {
                            if (_request.downloadedBytes != _seenBytes)
                            {
                                _seenBytes = _request.downloadedBytes;
                                _seenAt = Time.realtimeSinceStartup;
                            }
                            else if (Time.realtimeSinceStartup - _seenAt > StallSeconds)
                            {
                                _request.Abort(); // isDone ở khung sau, result = ConnectionError: thử lại như lỗi mạng
                            }
                            return;
                        }
                        TickFetched();
                        break;
                    case Stage.Decrypt:
                    case Stage.Encrypt:
                        if (!_task.IsCompleted) return;
                        TickTask();
                        break;
                    case Stage.Recompress:
                        if (!_recompress.isDone) return;
                        TickRecompressed();
                        break;
                }
            }

            void TickFetched()
            {
                Bundle b = _queue[_index];
                bool ok = _request.result == UnityWebRequest.Result.Success;
                long http = _request.responseCode;
                string error = _request.error;
                _request.Dispose();
                _request = null;
                string file = Temp(".dl");
                if (ok && b.Size > 0 && new FileInfo(file).Length != b.Size)
                {
                    ok = false;
                    error = $"sai dung lượng {new FileInfo(file).Length}/{b.Size}";
                }
                if (!ok)
                {
                    Delete(file);
                    if (++_try < Tries && (http <= 0 || http == 408 || http == 429 || http >= 500))
                    {
                        Fetch();
                        return;
                    }
                    Fail($"{b.Name}: {error}", http);
                    return;
                }
                Enter(Stage.Decrypt);
                string plain = Temp(".plain"), name = b.Name;
                _task = RunTransform(file, plain, name);
            }

            void TickTask()
            {
                Bundle b = _queue[_index];
                if (_task.IsFaulted)
                {
                    Cleanup();
                    Fail($"{b.Name}: {_task.Exception?.GetBaseException().Message}", 0);
                    return;
                }
                if (_stage == Stage.Decrypt)
                {
                    Delete(Temp(".dl"));
                    Enter(Stage.Recompress);
                    _recompress = AssetBundle.RecompressAssetBundleAsync(Temp(".plain"), Temp(".lz4"), BuildCompression.LZ4Runtime, b.Crc);
                    return;
                }
                string part = Temp(".part"), final = PathFor(b.Name);
                Delete(Temp(".lz4"));
                Delete(final);
                File.Move(part, final);
                Enter(Stage.Fetch);
                Debug.Log($"ContentCache: {b.Name} {b.Size / 1048576f:0.0} MB: tải {_took[0]:0.0}s, giải mã {_took[1]:0.0}s, " +
                          $"LZ4 {_took[2]:0.0}s, mã hoá {_took[3]:0.0}s");
                _finished += b.Size;
                _index++;
                Next();
            }

            void TickRecompressed()
            {
                Bundle b = _queue[_index];
                bool ok = _recompress.success;
                string why = _recompress.humanReadableResult;
                _recompress = null;
                Delete(Temp(".plain"));
                if (!ok)
                {
                    Cleanup();
                    Fail($"{b.Name}: chuyển LZ4 hỏng ({why})", 0);
                    return;
                }
                Enter(Stage.Encrypt);
                string lz4 = Temp(".lz4"), part = Temp(".part"), name = b.Name;
                _task = RunTransform(lz4, part, name);
            }

            Task RunTransform(string source, string target, string name)
            {
                Interlocked.Exchange(ref _taskDone, 0);
                _taskTotal = new FileInfo(source).Length;
                return Task.Run(() => ContentCrypto.Transform(source, target, name, n => Interlocked.Exchange(ref _taskDone, n)));
            }

            void Enter(Stage next)
            {
                float now = Time.realtimeSinceStartup;
                _took[(int)_stage] += now - _stageAt;
                _stageAt = now;
                _stage = next;
            }

            void Cleanup()
            {
                foreach (string ext in new[] { ".dl", ".plain", ".lz4", ".part" }) Delete(Temp(ext));
            }

            void Fail(string error, long http)
            {
                Error = error;
                ErrorHttp = http;
                Failed = true;
            }

            /// <summary>Dừng (thoát màn): bỏ lượt tải đang chạy.</summary>
            public void Abort()
            {
                _request?.Abort();
                _request?.Dispose();
                _request = null;
            }

            static void Delete(string path)
            {
                try
                {
                    if (File.Exists(path)) File.Delete(path);
                }
                catch (Exception) { } // file tạm: không xoá được thì lần sau ghi đè hoặc Prune dọn
            }
        }
    }
}
