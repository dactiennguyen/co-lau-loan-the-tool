using System;
using System.Collections.Generic;
using System.Linq;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;
using Object = UnityEngine.Object;

namespace Games
{
    /// <summary>
    /// Kiểm tra, tải và nạp dữ liệu game tải sau cho màn splash (games/README.md mục "Dữ liệu tải sau"). Gọi
    /// <see cref="Begin"/> một lần rồi <see cref="Tick"/> mỗi khung hình:
    /// <list type="number">
    /// <item><see cref="Phase.Checking"/>: hỏi danh mục mới trên mạng, rồi tính phần chưa có trên máy. Mất mạng mà máy đã
    /// có dữ liệu (<see cref="OnDevice"/>) thì dùng dữ liệu đó, chưa có thì <see cref="Phase.Failed"/>.</item>
    /// <item><see cref="Phase.Ask"/>: còn thiếu <see cref="Bytes"/> byte; đợi người chơi bấm tải (<see cref="Download"/>).</item>
    /// <item><see cref="Phase.Downloading"/>: <see cref="Done"/> trên <see cref="Bytes"/>. Lỗi thì <see cref="Phase.Failed"/>,
    /// gói đã tải xong được giữ lại; <see cref="Retry"/> kiểm tra lại từ đầu và chỉ tải phần còn thiếu.</item>
    /// <item><see cref="Phase.Loading"/>: nạp các bộ ảnh màn trước bản đồ cần (<see cref="ContentSpec.BootLoad"/>) vào
    /// <see cref="GameContent"/>, rồi <see cref="Phase.Ready"/>; các bộ còn lại nạp nền (<see cref="GameContent.LoadInBackground"/>).</item>
    /// </list>
    /// Trong Editor bỏ qua hết, <see cref="Phase.Ready"/> ngay (ảnh đọc thẳng từ project).
    /// </summary>
    public sealed class ContentUpdater
    {
        public enum Phase { Checking, Ask, Downloading, Failed, Loading, Ready }

        Phase _state = Phase.Checking;

        public Phase State
        {
            get => _state;
            private set
            {
                _state = value;
                if (value == Phase.Failed) RestoreLoading();
                if (value == Phase.Ready) RestoreAfterBackground();
                if (value == Phase.Failed) CrashReports.Log($"ContentUpdater: lỗi ở bước {FailedAt} (HTTP {ErrorHttp}): {Error}");
            }
        }
        /// <summary>Dung lượng cần tải (byte) khi ở <see cref="Phase.Ask"/>, <see cref="Phase.Downloading"/>.</summary>
        public long Bytes { get; private set; }
        public long Done { get; private set; }
        /// <summary>
        /// Đã lấy lại gói từ kho đời trước (<see cref="ContentCache.AdoptAsync"/>): máy đã có dữ liệu,
        /// phần còn thiếu là bản cập nhật chứ không phải tải lần đầu.
        /// </summary>
        public bool Reused { get; private set; }
        /// <summary>Số bộ ảnh đã nạp ở <see cref="Phase.Loading"/> (trên <see cref="LoadTotal"/> = <see cref="ContentSpec.BootLoad"/>).</summary>
        public int LoadedCount { get; private set; }
        public int LoadTotal => ContentSpec.BootLoad.Length;
        /// <summary>Lý do lỗi khi <see cref="Phase.Failed"/> (chỉ ghi log, không hiện cho người chơi).</summary>
        public string Error { get; private set; }
        /// <summary>Mã HTTP của lỗi (0 khi không có).</summary>
        public long ErrorHttp { get; private set; }
        /// <summary>Bước bị lỗi khi <see cref="Phase.Failed"/>.</summary>
        public FailStep FailedAt { get; private set; }

        public enum FailStep { Check, Download, Load }

        /// <summary>Dữ liệu trên máy (cùng đời <see cref="ContentSpec.Generation"/>): chưa có, đang tải dở, đã nạp xong lần nào.</summary>
        public enum Saved { None, Partial, Ready }

        static string SavedKey => "content." + ContentSpec.Generation;
        public static Saved OnDevice => (Saved)PlayerPrefs.GetInt(SavedKey, 0);

        static void Save(Saved s)
        {
            PlayerPrefs.SetInt(SavedKey, (int)s);
            PlayerPrefs.Save();
        }

        AsyncOperationHandle _op;
        List<ContentCache.Bundle> _bundles = new List<ContentCache.Bundle>();
        ContentCache.Downloader _downloader;
        Action<AsyncOperationHandle> _then;
        readonly List<(string address, AsyncOperationHandle<Object> handle)> _loads =
            new List<(string, AsyncOperationHandle<Object>)>();

        public void Begin()
        {
            if (Application.isEditor)
            {
                State = Phase.Ready;
                return;
            }
            _downloader?.Abort();
            _downloader = null;
            State = Phase.Checking;
            Error = null;
            ErrorHttp = 0;
            Wait(Addressables.InitializeAsync(false), OnInitialized);
        }

        public void Retry() => Begin();

        // Lúc tải (chuyển LZ4) và nạp gói, cho Unity dành nhiều thời gian mỗi khung hình cho việc nạp nền; xong thì trả lại.
        ThreadPriority? _priority;

        void BoostLoading()
        {
            _priority ??= Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.High;
        }

        /// <summary>Giữ ưu tiên nạp cao tới khi các bộ nạp nền xong: đó là phần người chơi chờ lúc vào bản đồ.</summary>
        async void RestoreAfterBackground()
        {
            await GameContent.WhenBackgroundLoaded();
            RestoreLoading();
        }

        void RestoreLoading()
        {
            if (_priority is ThreadPriority p) Application.backgroundLoadingPriority = p;
            _priority = null;
        }

        public void Download()
        {
            if (State != Phase.Ask) return;
            State = Phase.Downloading;
            Done = 0;
            BoostLoading();
            if (OnDevice != Saved.Ready) Save(Saved.Partial);
            _downloader = new ContentCache.Downloader(_bundles.Where(b => !b.Cached));
        }

        public void Tick()
        {
            if (State == Phase.Downloading && _downloader != null)
            {
                _downloader.Tick();
                Done = Math.Max(Done, _downloader.Downloaded); // thanh không lùi khi tải lại một gói
                if (_downloader.Failed)
                {
                    Error = _downloader.Error;
                    ErrorHttp = _downloader.ErrorHttp;
                    FailedAt = FailStep.Download;
                    State = Phase.Failed;
                    _downloader = null;
                }
                else if (_downloader.Done)
                {
                    _downloader = null;
                    Done = Bytes;
                    StartLoads();
                }
                return;
            }
            if (State == Phase.Loading)
            {
                TickLoads();
                return;
            }
            if (_adopt != null)
            {
                if (!_adopt.IsCompleted) return;
                // Lỗi chỉ làm gói đó coi như thiếu (tải lại), không chặn màn tải.
                if (_adopt.Status == System.Threading.Tasks.TaskStatus.RanToCompletion && _adopt.Result > 0) Reused = true;
                _adopt = null;
                Measured();
                return;
            }
            if (!_op.IsValid() || !_op.IsDone) return;
            AsyncOperationHandle done = _op;
            Action<AsyncOperationHandle> then = _then;
            _op = default;
            _then = null;
            then(done);
            if (done.IsValid()) Addressables.Release(done);
        }

        void Wait(AsyncOperationHandle op, Action<AsyncOperationHandle> then)
        {
            _op = op;
            _then = then;
        }

        void OnInitialized(AsyncOperationHandle h)
        {
            if (!CheckFailed(h)) Wait(Addressables.CheckForCatalogUpdates(false), OnChecked);
        }

        /// <summary>
        /// Không hỏi được danh mục: máy đã có dữ liệu thì chơi tiếp bằng dữ liệu đó (như game gốc khi đã có bản đã nạp),
        /// chưa có thì báo lỗi.
        /// </summary>
        bool CheckFailed(AsyncOperationHandle h)
        {
            if (h.Status == AsyncOperationStatus.Succeeded) return false;
            if (OnDevice == Saved.Ready)
            {
                Debug.LogWarning($"ContentUpdater: không hỏi được danh mục, dùng dữ liệu đã có ({h.OperationException?.Message})");
                return false;
            }
            Fail(h, FailStep.Check);
            return true;
        }

        void OnChecked(AsyncOperationHandle h)
        {
            if (CheckFailed(h)) return;
            if (h.Status == AsyncOperationStatus.Succeeded && h.Result is List<string> catalogs && catalogs.Count > 0)
            {
                Wait(Addressables.UpdateCatalogs(catalogs, false), u =>
                {
                    if (!CheckFailed(u)) Measure();
                });
                return;
            }
            Measure();
        }

        /// <summary>Các gói mà nhãn <see cref="ContentSpec.Label"/> cần theo danh mục; còn thiếu trong kho thì phải tải.</summary>
        void Measure() => Wait(Addressables.LoadResourceLocationsAsync((object)ContentSpec.Label), OnMeasured);

        void OnMeasured(AsyncOperationHandle h)
        {
            if (h.Status != AsyncOperationStatus.Succeeded || !(h.Result is IList<IResourceLocation> locations))
            {
                Fail(h, FailStep.Check);
                return;
            }
            _bundles = ContentCache.Wanted(locations);
            // Gói không đổi từ đời trước (cùng tên, cùng khoá) đã có trên máy: lấy sang (chạy nền, Tick chờ) trước khi tính
            // phần phải tải.
            List<ContentCache.Bundle> missing = _bundles.Where(b => !b.Cached).ToList();
            if (missing.Count > 0)
            {
                _adopt = ContentCache.AdoptAsync(missing);
                return;
            }
            Measured();
        }

        System.Threading.Tasks.Task<int> _adopt;

        /// <summary>Tính phần còn phải tải sau khi lấy gói đời trước: thiếu thì hỏi tải, đủ thì nạp.</summary>
        void Measured()
        {
            Bytes = _bundles.Where(b => !b.Cached).Sum(b => b.Size);
            Done = 0;
            if (Bytes > 0) State = Phase.Ask;
            else StartLoads();
        }

        void StartLoads()
        {
            State = Phase.Loading;
            LoadedCount = 0;
            BoostLoading();
            _loadStarted = Time.realtimeSinceStartup;
            _loads.Clear();
            foreach (string address in ContentSpec.BootLoad)
            {
                _loads.Add((address, Addressables.LoadAssetAsync<Object>(address)));
            }
        }

        float _loadStarted;

        void TickLoads()
        {
            int done = 0;
            foreach ((_, AsyncOperationHandle<Object> handle) in _loads)
            {
                if (handle.IsDone) done++;
            }
            LoadedCount = done;
            if (done < _loads.Count) return;
            foreach ((string address, AsyncOperationHandle<Object> handle) in _loads)
            {
                if (handle.Status == AsyncOperationStatus.Succeeded) continue;
                Error = $"{address}: {handle.OperationException?.Message}";
                ErrorHttp = 0;
                FailedAt = FailStep.Load;
                foreach ((_, AsyncOperationHandle<Object> any) in _loads) Addressables.Release(any);
                _loads.Clear();
                State = Phase.Failed;
                return;
            }
            // Giữ các bộ ảnh suốt phiên chơi (không Release).
            foreach ((string address, AsyncOperationHandle<Object> handle) in _loads) GameContent.Put(address, handle.Result);
            _loads.Clear();
            GameContent.MarkReady();
            Debug.Log($"ContentUpdater: nạp {LoadTotal} bộ ảnh trong {Time.realtimeSinceStartup - _loadStarted:0.0}s");
            // Phần còn lại nạp nền lúc người chơi ở màn Đăng nhập; vào bản đồ thì chờ (GameApp.EnterGame).
            GameContent.LoadInBackground(ContentSpec.Addresses.Except(ContentSpec.BootLoad).Except(ContentSpec.OnDemand));
            Save(Saved.Ready);
            ContentCache.Prune(_bundles);
            State = Phase.Ready;
        }

        void Fail(AsyncOperationHandle h, FailStep step)
        {
            Exception e = h.OperationException;
            Error = e != null ? e.ToString() : h.Status.ToString();
            ErrorHttp = HttpStatus(Error);
            FailedAt = step;
            State = Phase.Failed;
        }

        /// <summary>Mã HTTP trong chữ lỗi của Addressables ("ResponseCode : 404", "HTTP/1.1 404 Not Found"), không có thì 0.</summary>
        public static long HttpStatus(string error)
        {
            if (string.IsNullOrEmpty(error)) return 0;
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(error,
                @"(?:ResponseCode\s*:\s*|HTTP/\d(?:\.\d)?\s+)(\d{3})");
            return m.Success ? long.Parse(m.Groups[1].Value) : 0;
        }
    }
}
