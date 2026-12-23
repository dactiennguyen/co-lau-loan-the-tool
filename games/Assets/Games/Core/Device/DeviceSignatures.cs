using System;
using System.Collections.Generic;

namespace Games.Core.Device
{
    /// <summary>Một đường dẫn mà có mặt trên máy là dấu vết của một cờ.</summary>
    public readonly struct DevicePath
    {
        public readonly string Path;
        public readonly DeviceFlag Flag;

        public DevicePath(string path, DeviceFlag flag)
        {
            Path = path;
            Flag = flag;
        }
    }

    /// <summary>
    /// Dấu vết đã biết và cách đọc chúng, không đụng tới file hay hệ điều hành (phần đọc ở <c>Games.DeviceProbe</c>): đường dẫn root,
    /// jailbreak, giả lập; tên thư viện, tiến trình, luồng của Frida, hook, công cụ gian lận; dòng /proc/self/status, /proc/self/maps.
    /// Chỉ thêm dấu vết ít khi gặp ở máy thường: báo nhầm làm admin mất thời gian (không khoá ai, nhưng vẫn là nhiễu).
    /// </summary>
    public static class DeviceSignatures
    {
        /// <summary>su, Magisk, KernelSU, APatch, SuperSU trên Android (thư mục /data/adb thường bị SELinux chặn: không thấy thì thôi).</summary>
        public static readonly IReadOnlyList<DevicePath> AndroidRootPaths = new[]
        {
            new DevicePath("/system/bin/su", DeviceFlag.Root),
            new DevicePath("/system/xbin/su", DeviceFlag.Root),
            new DevicePath("/sbin/su", DeviceFlag.Root),
            new DevicePath("/system/su", DeviceFlag.Root),
            new DevicePath("/system/bin/.ext/su", DeviceFlag.Root),
            new DevicePath("/system/usr/we-need-root/su", DeviceFlag.Root),
            new DevicePath("/system/xbin/daemonsu", DeviceFlag.Root),
            new DevicePath("/data/local/su", DeviceFlag.Root),
            new DevicePath("/data/local/bin/su", DeviceFlag.Root),
            new DevicePath("/data/local/xbin/su", DeviceFlag.Root),
            new DevicePath("/su/bin/su", DeviceFlag.Root),
            new DevicePath("/cache/su", DeviceFlag.Root),
            new DevicePath("/dev/su", DeviceFlag.Root),
            new DevicePath("/system/app/Superuser.apk", DeviceFlag.Root),
            new DevicePath("/system/app/SuperSU.apk", DeviceFlag.Root),
            new DevicePath("/sbin/.magisk", DeviceFlag.Root),
            new DevicePath("/data/adb/magisk", DeviceFlag.Root),
            new DevicePath("/data/adb/ksu", DeviceFlag.Root),
            new DevicePath("/data/adb/ksud", DeviceFlag.Root),
            new DevicePath("/data/adb/ap", DeviceFlag.Root),
            new DevicePath("/data/local/tmp/frida-server", DeviceFlag.Frida),
            new DevicePath("/data/local/tmp/re.frida.server", DeviceFlag.Frida),
        };

        /// <summary>File riêng của máy ảo Android (QEMU/goldfish của Android Studio, Nox, MEmu, LDPlayer, Genymotion, VirtualBox).</summary>
        public static readonly IReadOnlyList<DevicePath> AndroidEmulatorPaths = new[]
        {
            new DevicePath("/dev/qemu_pipe", DeviceFlag.Emulator),
            new DevicePath("/dev/goldfish_pipe", DeviceFlag.Emulator),
            new DevicePath("/dev/socket/qemud", DeviceFlag.Emulator),
            new DevicePath("/sys/qemu_trace", DeviceFlag.Emulator),
            new DevicePath("/system/bin/qemu-props", DeviceFlag.Emulator),
            new DevicePath("/system/lib/libc_malloc_debug_qemu.so", DeviceFlag.Emulator),
            new DevicePath("/system/bin/nox-prop", DeviceFlag.Emulator),
            new DevicePath("/system/bin/microvirt-prop", DeviceFlag.Emulator),
            new DevicePath("/system/bin/ldinit", DeviceFlag.Emulator),
            new DevicePath("/system/bin/androVM-prop", DeviceFlag.Emulator),
            new DevicePath("/dev/vboxguest", DeviceFlag.Emulator),
            new DevicePath("/dev/vboxuser", DeviceFlag.Emulator),
        };

        /// <summary>Đường dẫn của máy jailbreak (rootful và rootless /var/jb) và của Frida trên iOS. Máy thường: sandbox chặn, không thấy.</summary>
        public static readonly IReadOnlyList<DevicePath> IosJailbreakPaths = new[]
        {
            new DevicePath("/Applications/Cydia.app", DeviceFlag.Jailbreak),
            new DevicePath("/Applications/Sileo.app", DeviceFlag.Jailbreak),
            new DevicePath("/Applications/Zebra.app", DeviceFlag.Jailbreak),
            new DevicePath("/Applications/Filza.app", DeviceFlag.Jailbreak),
            new DevicePath("/var/jb", DeviceFlag.Jailbreak),
            new DevicePath("/var/binpack", DeviceFlag.Jailbreak),
            new DevicePath("/private/var/lib/apt", DeviceFlag.Jailbreak),
            new DevicePath("/private/var/lib/cydia", DeviceFlag.Jailbreak),
            new DevicePath("/etc/apt", DeviceFlag.Jailbreak),
            new DevicePath("/bin/bash", DeviceFlag.Jailbreak),
            new DevicePath("/usr/sbin/sshd", DeviceFlag.Jailbreak),
            new DevicePath("/usr/libexec/cydia", DeviceFlag.Jailbreak),
            new DevicePath("/.installed_unc0ver", DeviceFlag.Jailbreak),
            new DevicePath("/.bootstrapped_electra", DeviceFlag.Jailbreak),
            new DevicePath("/Library/MobileSubstrate/MobileSubstrate.dylib", DeviceFlag.Hook),
            new DevicePath("/usr/lib/libsubstrate.dylib", DeviceFlag.Hook),
            new DevicePath("/usr/lib/TweakInject", DeviceFlag.Hook),
            new DevicePath("/usr/sbin/frida-server", DeviceFlag.Frida),
            new DevicePath("/usr/lib/frida", DeviceFlag.Frida),
        };

        /// <summary>Mẩu tên (chữ thường) của thư viện nạp vào tiến trình: Frida, khung hook, công cụ gian lận chèn vào.</summary>
        static readonly (string Part, DeviceFlag Flag)[] ModuleParts =
        {
            ("frida", DeviceFlag.Frida),
            ("gum-js", DeviceFlag.Frida),
            ("linjector", DeviceFlag.Frida),
            ("substrate", DeviceFlag.Hook),
            ("substitute", DeviceFlag.Hook),
            ("libhooker", DeviceFlag.Hook),
            ("ellekit", DeviceFlag.Hook),
            ("tweakinject", DeviceFlag.Hook),
            ("xposed", DeviceFlag.Hook),
            ("lsposed", DeviceFlag.Hook),
            ("edxp", DeviceFlag.Hook),
            ("sandhook", DeviceFlag.Hook),
            ("libriru", DeviceFlag.Hook),
            ("speedhack", DeviceFlag.Hook),
            ("cycript", DeviceFlag.InjectedLib),
            ("sslkillswitch", DeviceFlag.InjectedLib),
            ("cheatengine", DeviceFlag.InjectedLib),
            ("vehdebug", DeviceFlag.Debugger),
        };

        /// <summary>Tên tiến trình (chữ thường, bỏ ".exe") phải trùng hẳn: tên ngắn dễ là một phần của tên khác ("ida" trong "nvidia").</summary>
        static readonly HashSet<string> ProcessNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "ida", "ida64", "idaq", "idaq64", "x64dbg", "x32dbg", "ollydbg", "ghidra", "ghidrarun", "dnspy", "scylla", "rpe",
            "fiddler", "charles", "lldb-server", "gdbserver",
        };

        /// <summary>Mẩu tên tiến trình hay tiêu đề cửa sổ (chữ thường) của công cụ gian lận, sửa bộ nhớ, bắt gói.</summary>
        static readonly string[] ProcessParts =
        {
            "cheatengine", "cheat engine", "artmoney", "processhacker", "process hacker", "systeminformer", "httpdebugger", "wpe pro",
            "gameguardian", "speedhack", "frida",
        };

        /// <summary>Đầu tiêu đề cửa sổ của công cụ (Cheat Engine đổi tên file exe vẫn giữ tiêu đề "Cheat Engine 7.5").</summary>
        static readonly string[] TitlePrefixes =
        {
            "cheat engine", "artmoney", "process hacker", "system informer", "x64dbg", "x32dbg", "ollydbg", "dnspy",
        };

        /// <summary>Tên luồng (/proc/self/task/*/comm) của Frida chạy trong tiến trình.</summary>
        // "gmain" (luồng của Frida) bỏ: GLib đặt cùng tên cho luồng của mọi thư viện dùng GLib, dễ báo nhầm.
        static readonly string[] FridaThreads = { "gum-js-loop", "pool-frida", "frida", "linjector" };

        /// <summary>Mẩu tên máy (chữ thường) của máy ảo.</summary>
        static readonly string[] EmulatorModels =
        {
            "google_sdk", "sdk_gphone", "android sdk built for", "emulator", "genymotion", "bluestacks", "ldplayer", "nox", "memu", "mumu",
            "vbox86", "virtualbox",
        };

        /// <summary>Mẩu (chữ thường) của dòng /proc/self/mounts khi Magisk gắn file vào hệ thống.</summary>
        static readonly string[] RootMountParts = { "magisk", "/sbin/.core", "/debug_ramdisk" };

        /// <summary>Cờ của một thư viện theo tên hay đường dẫn; None khi không phải dấu vết.</summary>
        public static DeviceFlag Module(string? path)
        {
            if (string.IsNullOrEmpty(path)) return DeviceFlag.None;
            string name = path!.ToLowerInvariant();
            foreach ((string part, DeviceFlag flag) in ModuleParts)
                if (name.Contains(part)) return flag;
            return DeviceFlag.None;
        }

        /// <summary>Tên tiến trình hay tiêu đề cửa sổ là công cụ gian lận (Frida thì cờ Frida).</summary>
        public static DeviceFlag Process(string? name)
        {
            string n = Normalize(name);
            if (n.Length == 0) return DeviceFlag.None;
            if (n.StartsWith("frida", StringComparison.Ordinal)) return DeviceFlag.Frida;
            if (ProcessNames.Contains(n)) return DeviceFlag.CheatProcess;
            foreach (string part in ProcessParts)
                if (n.Contains(part)) return part == "frida" ? DeviceFlag.Frida : DeviceFlag.CheatProcess;
            return DeviceFlag.None;
        }

        /// <summary>
        /// Tiêu đề cửa sổ là của công cụ: bắt đầu bằng tên công cụ và không có dấu " - " / " — " (trình duyệt, trình soạn thảo luôn
        /// ghép tên trang với tên ứng dụng, như "Cheat Engine tutorial - YouTube - Google Chrome": không tính).
        /// </summary>
        public static DeviceFlag WindowTitle(string? title)
        {
            string n = (title ?? "").Trim().ToLowerInvariant();
            if (n.Length == 0 || n.Contains(" - ") || n.Contains(" \u2014 ") || n.Contains(" \u2013 ")) return DeviceFlag.None;
            foreach (string prefix in TitlePrefixes)
                if (n.StartsWith(prefix, StringComparison.Ordinal)) return DeviceFlag.CheatProcess;
            return DeviceFlag.None;
        }

        /// <summary>Tên luồng (/proc/self/task/*/comm) là của Frida.</summary>
        public static bool FridaThread(string? comm)
        {
            string n = (comm ?? "").Trim().ToLowerInvariant();
            if (n.Length == 0) return false;
            foreach (string t in FridaThreads)
                if (n == t || (t.Length > 5 && n.StartsWith(t, StringComparison.Ordinal))) return true;
            return false;
        }

        /// <summary>Tên máy (SystemInfo.deviceModel) của máy ảo.</summary>
        public static bool EmulatorModel(string? model)
        {
            string n = (model ?? "").ToLowerInvariant();
            if (n.Length == 0) return false;
            foreach (string part in EmulatorModels)
                if (n.Contains(part)) return true;
            return false;
        }

        /// <summary>Dòng /proc/self/mounts có dấu Magisk.</summary>
        public static bool RootMount(string? line)
        {
            string n = (line ?? "").ToLowerInvariant();
            foreach (string part in RootMountParts)
                if (n.Contains(part)) return true;
            return false;
        }

        /// <summary>Mã tiến trình đang debug mình từ chữ của /proc/self/status (dòng "TracerPid:"); 0 khi không có.</summary>
        public static int TracerPid(string? status)
        {
            if (string.IsNullOrEmpty(status)) return 0;
            foreach (string raw in status!.Split('\n'))
            {
                string line = raw.Trim();
                if (!line.StartsWith("TracerPid:", StringComparison.Ordinal)) continue;
                return int.TryParse(line.Substring("TracerPid:".Length).Trim(), out int pid) && pid > 0 ? pid : 0;
            }
            return 0;
        }

        /// <summary>Đường dẫn ở cuối một dòng /proc/self/maps ("" khi vùng nhớ không có file).</summary>
        public static string MapsPath(string? line)
        {
            if (string.IsNullOrEmpty(line)) return "";
            // "start-end perms offset dev inode   path": path là phần sau trường thứ 5, có thể chứa dấu cách.
            int field = 0, i = 0;
            string s = line!;
            while (i < s.Length && field < 5)
            {
                while (i < s.Length && s[i] != ' ') i++;
                while (i < s.Length && s[i] == ' ') i++;
                field++;
            }
            return field == 5 && i < s.Length ? s.Substring(i).Trim() : "";
        }

        /// <summary>Tên file cuối của một đường dẫn (bằng chứng ngắn, không lộ thư mục riêng của người chơi).</summary>
        public static string BaseName(string? path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            string p = path!.TrimEnd('/', '\\');
            int cut = Math.Max(p.LastIndexOf('/'), p.LastIndexOf('\\'));
            return cut >= 0 ? p.Substring(cut + 1) : p;
        }

        /// <summary>Quét các dòng /proc/self/maps: thư viện lạ thêm cờ và một dòng "maps:tên" mỗi thư viện.</summary>
        public static void ScanMaps(IEnumerable<string> lines, DeviceScan scan)
        {
            scan.Check(DeviceFlag.Frida | DeviceFlag.Hook | DeviceFlag.InjectedLib);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            int n = 0;
            foreach (string line in lines)
            {
                if (++n > DeviceSpec.MaxLines) break;
                string path = MapsPath(line);
                if (path.Length == 0 || !seen.Add(path)) continue;
                DeviceFlag flag = Module(path);
                if (flag != DeviceFlag.None) scan.Found(flag, "maps:" + BaseName(path));
            }
        }

        /// <summary>Kiểm một danh sách đường dẫn bằng hàm <paramref name="exists"/> (lỗi của một đường dẫn coi như không có).</summary>
        public static void ScanPaths(IReadOnlyList<DevicePath> paths, Func<string, bool> exists, DeviceScan scan)
        {
            foreach (DevicePath p in paths)
            {
                scan.Check(p.Flag);
                bool found;
                try
                {
                    found = exists(p.Path);
                }
                catch (Exception)
                {
                    found = false;
                }
                if (found) scan.Found(p.Flag, "path:" + p.Path);
            }
        }

        static string Normalize(string? name)
        {
            string n = (name ?? "").Trim().ToLowerInvariant();
            if (n.EndsWith(".exe", StringComparison.Ordinal)) n = n.Substring(0, n.Length - 4);
            if (n.EndsWith(".app", StringComparison.Ordinal)) n = n.Substring(0, n.Length - 4);
            return n;
        }
    }
}
