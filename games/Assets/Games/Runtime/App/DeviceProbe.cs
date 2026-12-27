#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
#define DEVICE_NATIVE_PLUGIN
#endif
#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Threading;
using Games.Core.Device;
using Games.Core.Net;
using Games.UI.Specs;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Games
{
    /// <summary>
    /// Dựng Kiểm tra thiết bị cho bản chạy thật (game-server/docs/rules/device.md). Editor, bản Development và bản Dev (<c>CLLT_MOCK</c>)
    /// không kiểm: không dựng gì, DeviceCheck của server không ai nhận, không báo cáo, không nhắc. Gọi trên luồng chính.
    /// </summary>
    public static class DeviceChecks
    {
        public static RemoteDevice? Create(NetClient client)
        {
#if CLLT_MOCK
            return null;
#else
            if (Application.isEditor || Debug.isDebugBuild) return null;
            try
            {
                string version = Application.version;
                DeviceMachine machine = DeviceIds.Machine;
                var probe = new DeviceProbe(machine.Model);
                var guard = new DeviceCrashGuard(version);
                return new RemoteDevice(client.Router, client.Send, probe, guard, RunInBackground, version, machine);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DeviceChecks: off ({e.GetType().Name})");
                return null;
            }
#endif
        }

        /// <summary>Đọc một thông tin máy; lỗi (nền tảng lạ, plugin hỏng) thì rỗng, không tắt cả phần kiểm.</summary>
        static string Read(Func<string> get)
        {
            try
            {
                return get() ?? "";
            }
            catch (Exception)
            {
                return "";
            }
        }

        /// <summary>Luồng nền riêng, ưu tiên thấp. Mọi lỗi trong việc đã bị bắt ở <see cref="RemoteDevice"/>; bắt thêm ở đây cho chắc.</summary>
        static void RunInBackground(Action job)
        {
            var thread = new Thread(() =>
            {
                try
                {
                    job();
                }
                catch (Exception)
                {
                    // Không để lỗi của phần quét làm văng game.
                }
            })
            {
                IsBackground = true,
                Priority = System.Threading.ThreadPriority.BelowNormal,
                Name = "games-chk",
            };
            thread.Start();
        }
    }

    /// <summary>
    /// Hỏi máy một gói của App nguy hiểm (game-server/docs/rules/package-guard.md), trên luồng chính. Android: app có Activity mở được
    /// từ màn hình chính (<c>getLaunchIntentForPackage</c>; từ Android 11 chỉ thấy app khớp <c>&lt;queries&gt;</c> MAIN/LAUNCHER mà
    /// <c>AndroidPackageQueries</c> thêm vào manifest). iOS: <c>canOpenURL("tên://")</c>, chỉ đúng cho tên có trong
    /// <see cref="Games.Core.Auth.PackageGuardSpec.IosSchemes"/> (Info.plist). Nền tảng khác, Editor, lỗi: không có.
    /// </summary>
    public static class PackageProbe
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject? _packages;
#endif

        public static bool Installed(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                if (_packages == null)
                {
                    using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                    _packages = activity.Call<AndroidJavaObject>("getPackageManager");
                }
                using AndroidJavaObject? intent = _packages.Call<AndroidJavaObject>("getLaunchIntentForPackage", name);
                return intent != null;
#elif UNITY_IOS && !UNITY_EDITOR
                return games_can_open_scheme(name) != 0;
#else
                return false;
#endif
            }
            catch (Exception)
            {
                return false;
            }
        }

#if UNITY_IOS && !UNITY_EDITOR
        /// <summary>GamesDevice.mm: <c>canOpenURL</c> của "tên://", 1 có, 0 không; phải gọi trên luồng chính (UIKit).</summary>
        [DllImport("__Internal")]
        static extern int games_can_open_scheme(string scheme);
#endif
    }

    /// <summary>
    /// Cờ "đang kiểm" là một file rỗng trong persistentDataPath (<see cref="DeviceCrashPolicy"/>); số lần chết và bản app nằm trong
    /// PlayerPrefs. Dùng file vì <see cref="End"/> chạy trên luồng quét, nơi không gọi được PlayerPrefs: app bị đưa xuống nền giữa lúc
    /// kiểm thì luồng chính dừng, nhưng cờ vẫn được xoá khi quét xong. Mất focus (xuống nền) giữa lúc kiểm thì ghi đè cờ thành
    /// <see cref="Backgrounded"/>: hệ điều hành giết app nền (iOS, Android thiếu RAM) không tính là chết vì phần kiểm.
    /// </summary>
    sealed class DeviceCrashGuard : IDeviceCrashGuard
    {
        const string RunningFile = "dev_chk_running";
        const byte Foreground = 1, Backgrounded = 2;
        readonly string _running = "";
        volatile bool _scanning;

        public DeviceCrashGuard(string appVersion)
        {
            try
            {
                _running = Path.Combine(Application.persistentDataPath, RunningFile);
                bool versionChanged = PlayerPrefs.GetString(AppSpec.Prefs.DeviceCheckVersion, "") != appVersion;
                bool leftRunning = LeftRunningInForeground(_running);
                int crashes = PlayerPrefs.GetInt(AppSpec.Prefs.DeviceCheckCrashes, 0);
                DeviceCrashVerdict v = DeviceCrashPolicy.Decide(leftRunning, crashes, versionChanged);
                NativeAllowed = v.NativeAllowed;
                Crashed = v.Crashed;
                PlayerPrefs.SetString(AppSpec.Prefs.DeviceCheckVersion, appVersion);
                PlayerPrefs.SetInt(AppSpec.Prefs.DeviceCheckCrashes, v.Crashes);
                PlayerPrefs.Save();
                File.Delete(_running);
                if (leftRunning) Debug.LogWarning($"DeviceChecks: last native check did not finish ({v.Crashes}), native off this run");
                Application.focusChanged += OnFocusChanged;
            }
            catch (Exception)
            {
                NativeAllowed = false;
                Crashed = false;
            }
        }

        public bool NativeAllowed { get; }
        public bool Crashed { get; }

        /// <summary>Tạo file cờ; lỗi thì ném để <see cref="RemoteDevice"/> bỏ phần native lượt này.</summary>
        public void Begin()
        {
            if (_running.Length == 0) throw new InvalidOperationException("no data path");
            File.WriteAllBytes(_running, new[] { Foreground });
            _scanning = true;
        }

        /// <summary>Xoá file cờ; chạy trên luồng quét (chỉ dùng System.IO).</summary>
        public void End()
        {
            _scanning = false;
            if (_running.Length > 0) File.Delete(_running);
        }

        /// <summary>Xuống nền giữa lúc kiểm: đánh dấu cờ. Chạy đua với <see cref="End"/> thì có thể để lại file <see cref="Backgrounded"/>,
        /// lần mở sau không tính là chết và xoá đi.</summary>
        void OnFocusChanged(bool focused)
        {
            if (focused || !_scanning) return;
            try
            {
                File.WriteAllBytes(_running, new[] { Backgrounded });
            }
            catch (Exception)
            {
                // Không ghi được thì lần mở sau coi như chết giữa lúc kiểm, như trước.
            }
        }

        /// <summary>Lần trước để lại cờ mà app không xuống nền giữa lúc kiểm: chết vì phần kiểm.</summary>
        static bool LeftRunningInForeground(string path)
        {
            if (!File.Exists(path)) return false;
            byte[] b = File.ReadAllBytes(path);
            return b.Length == 0 || b[0] != Backgrounded;
        }
    }

    /// <summary>
    /// Mã máy của bản game (<see cref="DeviceIdentity"/>, game-server/docs/rules/device.md#mã-máy): đọc một lần trên luồng chính, dùng chung
    /// cho Hello, DeviceReport và ghi nhớ đăng nhập, để mỗi máy chỉ có một mã ở server.
    /// </summary>
    public static class DeviceIds
    {
        static DeviceHello? _hello;

        /// <summary>Nền tảng và máy gửi trong Hello. Gọi trên luồng chính (SystemInfo, PlayerPrefs).</summary>
        public static DeviceHello Hello => _hello ??= Create();

        public static DeviceMachine Machine => Hello.Machine;

        static DeviceHello Create()
        {
            try
            {
                string id = DeviceIdentity.Resolve(Read(() => SystemInfo.deviceUniqueIdentifier),
                    () => PlayerPrefs.GetString(AppSpec.Prefs.DeviceFallbackId, ""),
                    v => { PlayerPrefs.SetString(AppSpec.Prefs.DeviceFallbackId, v); PlayerPrefs.Save(); });
                var machine = new DeviceMachine(Read(() => SystemInfo.deviceModel), Read(() => SystemInfo.operatingSystem), id);
                return new DeviceHello(DeviceProbe.Current, machine);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DeviceIds: không đọc được máy ({e.GetType().Name})");
                return new DeviceHello(DeviceProbe.Current, DeviceMachine.Unknown);
            }
        }

        static string Read(Func<string> get)
        {
            try
            {
                return get() ?? "";
            }
            catch (Exception)
            {
                return "";
            }
        }
    }

    /// <summary>
    /// Các phần kiểm của từng nền tảng. <see cref="Scan"/> chạy trên luồng nền: không gọi API Unity (tên máy nhận sẵn lúc dựng), mỗi
    /// phần kiểm bọc try/catch riêng (thiếu thư viện, thiếu hàm, bị từ chối quyền, tiến trình đã thoát…), không bao giờ ném ra ngoài.
    /// Phần "native" (plugin C/C++ trên Android, .mm trên iOS, P/Invoke trên PC) nằm sau chốt chặn crash; phần đọc file bằng C#
    /// chạy cả khi native bị chặn.
    /// </summary>
    sealed class DeviceProbe : IDeviceProbe
    {
        readonly string _model;

        public DeviceProbe(string model) => _model = model ?? "";

        public DevicePlatform Platform => Current;

        /// <summary>Nền tảng của bản build đang chạy.</summary>
        public static DevicePlatform Current =>
#if UNITY_ANDROID
            DevicePlatform.Android;
#elif UNITY_IOS
            DevicePlatform.Ios;
#elif UNITY_STANDALONE_WIN
            DevicePlatform.Windows;
#elif UNITY_STANDALONE_OSX
            DevicePlatform.MacOs;
#elif UNITY_STANDALONE_LINUX
            DevicePlatform.Linux;
#else
            DevicePlatform.Unknown;
#endif

        public DeviceScan Scan(bool native)
        {
            var scan = new DeviceScan();
            DevicePlatform platform = Platform;
            if (platform == DevicePlatform.Android || platform == DevicePlatform.Linux) Safe(() => ProcFiles(scan, platform));
            if (platform == DevicePlatform.Android)
            {
                Safe(() => DeviceSignatures.ScanPaths(DeviceSignatures.AndroidRootPaths, PathExists, scan));
                Safe(() => DeviceSignatures.ScanPaths(DeviceSignatures.AndroidEmulatorPaths, PathExists, scan));
                Safe(() => Model(scan));
            }
            if (platform == DevicePlatform.Ios) Safe(() => DeviceSignatures.ScanPaths(DeviceSignatures.IosJailbreakPaths, PathExists, scan));
            if (platform == DevicePlatform.Windows || platform == DevicePlatform.MacOs || platform == DevicePlatform.Linux)
            {
                Safe(() => Processes(scan));
                Safe(() => Port(scan));
            }
            if (platform == DevicePlatform.Windows) Safe(() => WindowsModules(scan));
            if (platform == DevicePlatform.MacOs) Safe(() => InsertLibraries(scan));
            if (native) Safe(() => Native(scan));
            return scan;
        }

        static void Safe(Action check)
        {
            try
            {
                check();
            }
            catch (Exception)
            {
                // DllNotFoundException, EntryPointNotFoundException, Win32Exception, UnauthorizedAccessException, IOException…: bỏ phần đó.
            }
        }

        static bool PathExists(string path) => File.Exists(path) || Directory.Exists(path);

        /// <summary>Đọc từng dòng một file /proc (cỡ báo 0 nên không dùng ReadAllText theo cỡ); lỗi thì rỗng.</summary>
        static IEnumerable<string> Lines(string path)
        {
            var lines = new List<string>();
            try
            {
                using (var reader = new StreamReader(path))
                {
                    string? line;
                    while ((line = reader.ReadLine()) != null && lines.Count < DeviceSpec.MaxLines) lines.Add(line);
                }
            }
            catch (Exception)
            {
                // Không đọc được (SELinux, file không có): coi như rỗng.
            }
            return lines;
        }

        /// <summary>/proc/self: TracerPid (debugger), maps (thư viện chèn vào), tên luồng (Frida), mounts (Magisk), /proc/net/tcp (cổng Frida).</summary>
        static void ProcFiles(DeviceScan scan, DevicePlatform platform)
        {
            Safe(() =>
            {
                scan.Check(DeviceFlag.Debugger);
                int tracer = DeviceSignatures.TracerPid(string.Join("\n", Lines("/proc/self/status")));
                if (tracer > 0) scan.Found(DeviceFlag.Debugger, "tracer:" + tracer);
            });
            Safe(() => DeviceSignatures.ScanMaps(Lines("/proc/self/maps"), scan));
            Safe(() =>
            {
                scan.Check(DeviceFlag.Frida);
                string[] tasks = Directory.GetDirectories("/proc/self/task");
                for (int i = 0; i < tasks.Length && i < 512; i++)
                {
                    string comm = "";
                    Safe(() => comm = File.ReadAllText(Path.Combine(tasks[i], "comm")).Trim());
                    if (DeviceSignatures.FridaThread(comm)) scan.Found(DeviceFlag.Frida, "thread:" + comm);
                }
            });
            if (platform == DevicePlatform.Android)
            {
                Safe(() =>
                {
                    scan.Check(DeviceFlag.Root);
                    foreach (string line in Lines("/proc/self/mounts"))
                        if (DeviceSignatures.RootMount(line)) { scan.Found(DeviceFlag.Root, "mount:magisk"); break; }
                });
            }
            Safe(() =>
            {
                // Cổng nghe ở /proc/net/tcp: "sl local_address rem_address st ...", 0A = LISTEN. Android 10 trở lên chặn file này.
                string port = ":" + DeviceSpec.FridaPort.ToString("X4");
                foreach (string line in Lines("/proc/net/tcp"))
                {
                    string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length > 3 && parts[1].EndsWith(port, StringComparison.Ordinal) && parts[3] == "0A")
                    {
                        scan.Found(DeviceFlag.Frida, "tcp:" + DeviceSpec.FridaPort);
                        break;
                    }
                }
            });
        }

        void Model(DeviceScan scan)
        {
            scan.Check(DeviceFlag.Emulator);
            if (DeviceSignatures.EmulatorModel(_model)) scan.Found(DeviceFlag.Emulator, "model:" + _model);
        }

        /// <summary>Danh sách tiến trình (PC): mỗi thuộc tính bọc riêng vì có tiến trình ném lỗi khi đọc (đã thoát, của hệ thống, bị từ chối).</summary>
        static void Processes(DeviceScan scan)
        {
            Process[] all;
            try
            {
                all = Process.GetProcesses();
            }
            catch (Exception)
            {
                return;
            }
            scan.Check(DeviceFlag.CheatProcess | DeviceFlag.Frida);
            for (int i = 0; i < all.Length; i++)
            {
                Process p = all[i];
                if (i < DeviceSpec.MaxProcesses)
                {
                    string name = "";
                    string title = "";
                    try
                    {
                        name = p.ProcessName;
                    }
                    catch (Exception)
                    {
                        // tiến trình đã thoát hay bị từ chối
                    }
                    try
                    {
                        title = p.MainWindowTitle;
                    }
                    catch (Exception)
                    {
                        // không có cửa sổ, không có quyền, nền tảng không hỗ trợ
                    }
                    DeviceFlag flag = DeviceSignatures.Process(name);
                    if (flag != DeviceFlag.None) scan.Found(flag, "proc:" + name);
                    else
                    {
                        DeviceFlag byTitle = DeviceSignatures.WindowTitle(title);
                        if (byTitle != DeviceFlag.None) scan.Found(byTitle, "window:" + title);
                    }
                }
                try
                {
                    p.Dispose();
                }
                catch (Exception)
                {
                    // bỏ qua
                }
            }
        }

        /// <summary>Thử nối cổng frida-server trên máy mình, không chặn quá <see cref="DeviceSpec.PortTimeoutMs"/>.</summary>
        static void Port(DeviceScan scan)
        {
            scan.Check(DeviceFlag.Frida);
            using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp))
            {
                IAsyncResult pending = socket.BeginConnect(IPAddress.Loopback, DeviceSpec.FridaPort, null, null);
                bool open = false;
                if (pending.AsyncWaitHandle.WaitOne(DeviceSpec.PortTimeoutMs))
                {
                    try
                    {
                        socket.EndConnect(pending);
                        open = socket.Connected;
                    }
                    catch (Exception)
                    {
                        open = false;
                    }
                }
                if (open) scan.Found(DeviceFlag.Frida, "port:" + DeviceSpec.FridaPort);
            }
        }

        /// <summary>Thư viện đã nạp vào game (Windows): mỗi thư viện bọc riêng.</summary>
        static void WindowsModules(DeviceScan scan)
        {
            scan.Check(DeviceFlag.Frida | DeviceFlag.Hook | DeviceFlag.InjectedLib);
            using (Process self = Process.GetCurrentProcess())
            {
                ProcessModuleCollection modules = self.Modules;
                for (int i = 0; i < modules.Count && i < DeviceSpec.MaxProcesses; i++)
                {
                    string name = "";
                    try
                    {
                        name = modules[i].ModuleName;
                    }
                    catch (Exception)
                    {
                        // thư viện vừa gỡ
                    }
                    DeviceFlag flag = DeviceSignatures.Module(name);
                    if (flag != DeviceFlag.None) scan.Found(flag, "module:" + name);
                }
            }
        }

        static void InsertLibraries(DeviceScan scan)
        {
            scan.Check(DeviceFlag.InjectedLib);
            string? inserted = Environment.GetEnvironmentVariable("DYLD_INSERT_LIBRARIES");
            if (!string.IsNullOrEmpty(inserted)) scan.Found(DeviceFlag.InjectedLib, "env:DYLD_INSERT_LIBRARIES=" + DeviceSignatures.BaseName(inserted));
        }

        void Native(DeviceScan scan)
        {
#if DEVICE_NATIVE_PLUGIN
            var text = new byte[DeviceSpec.NativeBufferBytes];
            uint flags = games_device_scan(out uint checkedFlags, text, text.Length);
            scan.MergeNative(flags, checkedFlags, text);
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
            Safe(() =>
            {
                scan.Check(DeviceFlag.Debugger);
                if (IsDebuggerPresent()) scan.Found(DeviceFlag.Debugger, "win:IsDebuggerPresent");
            });
            Safe(() =>
            {
                bool remote = false;
                if (CheckRemoteDebuggerPresent(GetCurrentProcess(), ref remote) && remote) scan.Found(DeviceFlag.Debugger, "win:RemoteDebugger");
            });
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
            Safe(() => MacTraced(scan));
            Safe(() => MacImages(scan));
            Safe(() =>
            {
                scan.Check(DeviceFlag.SipOff);
                if (csr_get_active_config(out uint config) == 0 && (config & CsrAllowUnrestrictedFs) != 0) scan.Found(DeviceFlag.SipOff, "sip:off");
            });
#endif
        }

#if DEVICE_NATIVE_PLUGIN
        /// <summary>Plugin GamesDevice.cpp (Android, IL2CPP biên dịch cùng game) hay GamesDevice.mm (iOS): trả cờ, ghi cờ đã kiểm và các
        /// dòng bằng chứng (cách nhau bằng '\n', kết thúc 0) vào bộ đệm cỡ <paramref name="capacity"/>.</summary>
        [DllImport("__Internal")]
        static extern uint games_device_scan(out uint checkedFlags, byte[] text, int capacity);
#endif

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("kernel32.dll")]
        static extern bool IsDebuggerPresent();

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool CheckRemoteDebuggerPresent(IntPtr process, ref bool present);
#endif

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string LibSystem = "/usr/lib/libSystem.dylib";
        const int CtlKern = 1, KernProc = 14, KernProcPid = 1;
        /// <summary>Cỡ <c>struct kinfo_proc</c> 64-bit và vị trí <c>kp_proc.p_flag</c> trong đó (macOS SDK, sys/sysctl.h, sys/proc.h).</summary>
        const int KinfoProcBytes = 648, PFlagOffset = 32;
        const int PTraced = 0x800;
        const uint CsrAllowUnrestrictedFs = 0x2;

        [DllImport(LibSystem)]
        static extern int sysctl(int[] name, uint nameLength, byte[] oldValue, ref UIntPtr oldLength, IntPtr newValue, UIntPtr newLength);

        [DllImport(LibSystem)]
        static extern int getpid();

        [DllImport(LibSystem)]
        static extern uint _dyld_image_count();

        [DllImport(LibSystem)]
        static extern IntPtr _dyld_get_image_name(uint index);

        [DllImport(LibSystem)]
        static extern int csr_get_active_config(out uint config);

        static void MacTraced(DeviceScan scan)
        {
            scan.Check(DeviceFlag.Debugger);
            int[] mib = { CtlKern, KernProc, KernProcPid, getpid() };
            var info = new byte[KinfoProcBytes];
            var size = new UIntPtr((uint)info.Length);
            if (sysctl(mib, (uint)mib.Length, info, ref size, IntPtr.Zero, UIntPtr.Zero) != 0) return;
            if (size.ToUInt64() < PFlagOffset + 4) return;
            int flags = BitConverter.ToInt32(info, PFlagOffset);
            if ((flags & PTraced) != 0) scan.Found(DeviceFlag.Debugger, "sysctl:P_TRACED");
        }

        /// <summary>Tên các thư viện dyld đã nạp (chỉ tên, đọc qua API của dyld).</summary>
        static void MacImages(DeviceScan scan)
        {
            scan.Check(DeviceFlag.Frida | DeviceFlag.Hook | DeviceFlag.InjectedLib);
            uint count = _dyld_image_count();
            for (uint i = 0; i < count && i < DeviceSpec.MaxProcesses; i++)
            {
                IntPtr p = _dyld_get_image_name(i);
                if (p == IntPtr.Zero) continue;
                string? name = Marshal.PtrToStringAnsi(p);
                DeviceFlag flag = DeviceSignatures.Module(name);
                if (flag != DeviceFlag.None) scan.Found(flag, "dyld:" + DeviceSignatures.BaseName(name));
            }
        }
#endif
    }
}
