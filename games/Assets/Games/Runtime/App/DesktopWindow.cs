using System;
using System.Runtime.InteropServices;
using Games.Core.Common;
using UnityEngine;
using UnityEngine.Rendering;

namespace Games
{
    // docs/app/auto-power-saver.md#máy-tính-bấm-x-khi-đang-tự-động
    /// <summary>
    /// Lệnh hệ điều hành của bản máy tính, gọi thẳng API hệ thống (không plugin):
    /// <list type="bullet">
    /// <item>Windows: <c>user32.ShowWindow</c> thu nhỏ cửa sổ xuống thanh tác vụ (và đưa lên lại); <c>kernel32.SetThreadExecutionState</c> không cho máy
    /// tự ngủ khi đang treo.</item>
    /// <item>macOS: qua <c>libobjc</c>: <c>[NSApp hide:]</c> ẩn app (như Cmd+H), <c>unhide:</c> hiện lại; <c>NSProcessInfo beginActivityWithOptions:</c> không cho App
    /// Nap làm chậm game khi ẩn, và (khi bật "Giữ màn hình sáng") không cho máy tự ngủ.</item>
    /// </list>
    /// Game vẫn chạy khi ẩn vì project bật <c>runInBackground</c>; trên macOS còn phải thôi vẽ khi cửa sổ không thấy được
    /// (<see cref="DrawWhenVisible"/>). Nền tảng khác (điện thoại, Editor): không làm gì.
    /// </summary>
    public sealed class DesktopWindow
    {
        /// <summary>Đang chạy bản Windows hay macOS (không phải Editor).</summary>
        public static bool IsPlayer =>
            Application.platform == RuntimePlatform.WindowsPlayer || Application.platform == RuntimePlatform.OSXPlayer;

        bool _busy, _keepAwake;
        readonly DrawGate _draw = new DrawGate();
        int _vSync;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        IntPtr _window;
#endif
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        IntPtr _activity, _app, _occlusionState;
        bool _occlusionBroken;
#endif

        /// <summary>Ẩn game, game vẫn chạy: Windows thu nhỏ xuống thanh tác vụ, macOS ẩn app (bấm biểu tượng ở Dock để mở lại).</summary>
        public void Hide()
        {
            if (!IsPlayer) return;
            try
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                IntPtr window = Window();
                if (window != IntPtr.Zero) ShowWindow(window, SwMinimize);
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
                Send(App(), sel_registerName("hide:"), IntPtr.Zero);
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DesktopWindow.Hide: {e.Message}");
            }
        }

        /// <summary>
        /// Đưa game lên lại trước khi hiện hộp hỏi: người chơi có thể bấm Close ở thanh tác vụ (Windows) hay Quit ở Dock (macOS) khi
        /// game đang ẩn, hộp hỏi phải thấy được.
        /// </summary>
        public void Show()
        {
            if (!IsPlayer) return;
            try
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                IntPtr window = Window();
                if (window == IntPtr.Zero) return;
                if (IsIconic(window)) ShowWindow(window, SwRestore);
                SetForegroundWindow(window);
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
                IntPtr app = App();
                Send(app, sel_registerName("unhide:"), IntPtr.Zero);
                Send(app, sel_registerName("activateIgnoringOtherApps:"), (IntPtr)1);
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DesktopWindow.Show: {e.Message}");
            }
        }

        /// <summary>
        /// Gọi mỗi khung. macOS: cửa sổ bị che kín, thu nhỏ hay ẩn thì thôi vẽ (<see cref="DrawGate"/>), không thì mỗi lần vẽ chờ khung
        /// hình tới 1 giây, trận chậm đi nhiều lần trong khi server vẫn đếm giờ lượt
        /// (docs/app/auto-power-saver.md#macos-cửa-sổ-bị-che). Lúc thôi vẽ cũng tắt đồng bộ màn hình để
        /// <see cref="Application.targetFrameRate"/> giữ nhịp, không chạy hết tốc độ màn hình.
        /// </summary>
        public void DrawWhenVisible(float dt)
        {
            if (!_draw.Tick(Visible, Input.anyKeyDown, dt)) return;
            if (_draw.Draws)
            {
                QualitySettings.vSyncCount = _vSync;
                OnDemandRendering.renderFrameInterval = 1;
            }
            else
            {
                _vSync = QualitySettings.vSyncCount;
                QualitySettings.vSyncCount = 0;
                OnDemandRendering.renderFrameInterval = DrawGate.SkipInterval;
            }
        }

        /// <summary>Cửa sổ game đang thấy được, dù chỉ một phần. Chỉ macOS biết (<c>NSApplication.occlusionState</c>); nơi khác, hay hỏi không
        /// được: coi như thấy.</summary>
        bool Visible
        {
            get
            {
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
                if (_occlusionBroken) return true;
                try
                {
                    if (_occlusionState == IntPtr.Zero)
                    {
                        _app = App();
                        _occlusionState = sel_registerName("occlusionState");
                    }
                    return ((long)Send(_app, _occlusionState) & NsApplicationOcclusionStateVisible) != 0;
                }
                catch (Exception e)
                {
                    _occlusionBroken = true;
                    Debug.LogWarning($"DesktopWindow.Visible: {e.Message}");
                }
#endif
                return true;
            }
        }

        /// <summary>Gọi mỗi khung; chỉ gọi hệ thống khi trạng thái đổi.</summary>
        /// <param name="running">tự động đang chạy (không tạm dừng): không cho App Nap làm chậm game.</param>
        /// <param name="keepAwake">thêm: không cho máy tự ngủ (ô "Giữ màn hình sáng khi tự động").</param>
        public void SetBusy(bool running, bool keepAwake)
        {
            keepAwake &= running;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Nhớ cửa sổ lúc game đang ở trước: khi đã thu nhỏ, GetActiveWindow trả về 0.
            if (_window == IntPtr.Zero && IsPlayer) Window();
#endif
            if (running == _busy && keepAwake == _keepAwake) return;
            _busy = running;
            _keepAwake = keepAwake;
            if (!IsPlayer) return;
            try
            {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                SetThreadExecutionState(keepAwake ? EsContinuous | EsSystemRequired : EsContinuous);
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
                EndActivity();
                if (running) BeginActivity(keepAwake ? NsActivityUserInitiated : NsActivityUserInitiatedAllowingIdleSystemSleep);
#endif
            }
            catch (Exception e)
            {
                Debug.LogWarning($"DesktopWindow.SetBusy: {e.Message}");
            }
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        const int SwMinimize = 6, SwRestore = 9;
        const uint EsContinuous = 0x80000000, EsSystemRequired = 0x00000001;

        [DllImport("user32.dll")] static extern IntPtr GetActiveWindow();
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);

        IntPtr Window()
        {
            if (_window == IntPtr.Zero) _window = GetActiveWindow();
            return _window;
        }
#endif

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        // NSActivityOptions (Foundation/NSProcessInfo.h).
        const ulong NsActivityIdleSystemSleepDisabled = 1UL << 20;
        const ulong NsActivityUserInitiated = 0x00FFFFFFUL | NsActivityIdleSystemSleepDisabled;
        const ulong NsActivityUserInitiatedAllowingIdleSystemSleep = NsActivityUserInitiated & ~NsActivityIdleSystemSleepDisabled;
        // NSApplicationOcclusionStateVisible (AppKit/NSApplication.h).
        const long NsApplicationOcclusionStateVisible = 1L << 1;
        const string ObjC = "/usr/lib/libobjc.A.dylib";

        [DllImport(ObjC)] static extern IntPtr objc_getClass(string name);
        [DllImport(ObjC)] static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr receiver, IntPtr selector);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr receiver, IntPtr selector, IntPtr arg);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr receiver, IntPtr selector, ulong options, IntPtr reason);

        static IntPtr App() => Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));

        static IntPtr ProcessInfo() => Send(objc_getClass("NSProcessInfo"), sel_registerName("processInfo"));

        void BeginActivity(ulong options)
        {
            IntPtr text = Marshal.StringToHGlobalAnsi("Auto farming");
            try
            {
                IntPtr reason = Send(objc_getClass("NSString"), sel_registerName("stringWithUTF8String:"), text);
                _activity = Send(ProcessInfo(), sel_registerName("beginActivityWithOptions:reason:"), options, reason);
                if (_activity != IntPtr.Zero) Send(_activity, sel_registerName("retain"));
            }
            finally
            {
                Marshal.FreeHGlobal(text);
            }
        }

        void EndActivity()
        {
            if (_activity == IntPtr.Zero) return;
            Send(ProcessInfo(), sel_registerName("endActivity:"), _activity);
            Send(_activity, sel_registerName("release"));
            _activity = IntPtr.Zero;
        }
#endif
    }
}
