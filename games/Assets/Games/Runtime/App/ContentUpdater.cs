using System;
using System.Collections.Generic;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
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
    /// <item><see cref="Phase.Loading"/>: nạp mọi bộ ảnh vào <see cref="GameContent"/>, rồi <see cref="Phase.Ready"/>.</item>
    /// </list>
    /// Trong Editor bỏ qua hết, <see cref="Phase.Ready"/> ngay (ảnh đọc thẳng từ project).
    /// </summary>
    public sealed class ContentUpdater
    {
        public enum Phase { Checking, Ask, Downloading, Failed, Loading, Ready }

        public Phase State { get; private set; } = Phase.Checking;
        /// <summary>Dung lượng cần tải (byte) khi ở <see cref="Phase.Ask"/>, <see cref="Phase.Downloading"/>.</summary>
        public long Bytes { get; private set; }
        public long Done { get; private set; }
        /// <summary>Số bộ ảnh đã nạp ở <see cref="Phase.Loading"/>.</summary>
        public int LoadedCount { get; private set; }
        public int LoadTotal => ContentSpec.Addresses.Length;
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
            State = Phase.Checking;
            Error = null;
            ErrorHttp = 0;
            Wait(Addressables.InitializeAsync(false), OnInitialized);
        }

        public void Retry() => Begin();

        public void Download()
        {
            if (State != Phase.Ask) return;
            State = Phase.Downloading;
            Done = 0;
            if (OnDevice != Saved.Ready) Save(Saved.Partial);
            Wait(Addressables.DownloadDependenciesAsync((object)ContentSpec.Label, false), OnDownloaded);
        }

        public void Tick()
        {
            if (State == Phase.Downloading && _op.IsValid())
            {
                DownloadStatus s = _op.GetDownloadStatus();
                Done = s.DownloadedBytes;
                if (s.TotalBytes > 0) Bytes = s.TotalBytes;
            }
            if (State == Phase.Loading)
            {
                TickLoads();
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

        void Measure() => Wait(Addressables.GetDownloadSizeAsync((object)ContentSpec.Label), OnMeasured);

        void OnMeasured(AsyncOperationHandle h)
        {
            if (h.Status != AsyncOperationStatus.Succeeded)
            {
                Fail(h, FailStep.Check);
                return;
            }
            Bytes = (long)h.Result;
            Done = 0;
            if (Bytes > 0) State = Phase.Ask;
            else StartLoads();
        }

        void OnDownloaded(AsyncOperationHandle h)
        {
            if (h.Status != AsyncOperationStatus.Succeeded)
            {
                Fail(h, FailStep.Download);
                return;
            }
            Done = Bytes;
            StartLoads();
        }

        void StartLoads()
        {
            State = Phase.Loading;
            LoadedCount = 0;
            _loads.Clear();
            foreach (string address in ContentSpec.Addresses)
            {
                _loads.Add((address, Addressables.LoadAssetAsync<Object>(address)));
            }
        }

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
            Save(Saved.Ready);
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
