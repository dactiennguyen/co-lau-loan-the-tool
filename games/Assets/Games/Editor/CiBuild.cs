using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Games.EditorTools
{
    /// <summary>
    /// Build trên CI (.github/workflows/game.yml, games/README.md mục "Build trên CI"). GameCI (game-ci/unity-builder) gọi
    /// <c>-executeMethod Games.EditorTools.CiBuild.Build</c> với các tham số <c>-customBuildTarget</c>,
    /// <c>-customBuildPath</c>, <c>-buildVersion</c>, <c>-androidVersionCode</c>, <c>-androidKeystoreName</c> (file keystore
    /// GameCI giải mã vào thư mục project), <c>-androidKeystorePass</c>, <c>-androidKeyaliasName</c>,
    /// <c>-androidKeyaliasPass</c>.
    /// Tên game, bundle id, phiên bản và cách ký chỉ đặt trong lần build này (ProjectSettings trên máy không đổi).
    /// Thêm <c>-flavor dev|production</c> và <c>-serverUri tcp://host:port</c> (qua <c>customParameters</c>):
    /// <list type="bullet">
    /// <item><c>production</c> (mặc định): chế độ Online tới <c>-serverUri</c>, không có dữ liệu giả.</item>
    /// <item><c>dev</c>: thêm define <c>CLLT_MOCK</c> (có assembly Games.Dev: dữ liệu giả, chạy Offline để thử giao
    /// diện), mặc định Offline, đổi được sang server <c>-serverUri</c>; tên và bundle id có hậu tố Dev để cài cạnh bản
    /// production.</item>
    /// </list>
    /// Chế độ và URI ghi vào <c>Assets/Games/Resources/NetConfig.json</c> (chỉ trên máy build, không lên git).
    /// Thêm <c>-contentUrl</c> để đổi chỗ để dữ liệu tải sau (mặc định repo tải game: bản thường <c>ContentSpec.RemoteUrl</c>,
    /// bản dev <c>ContentSpec.DevRemoteUrl</c>, <see cref="ContentBuild"/>); dữ liệu
    /// build ra <c>ServerData/&lt;BuildTarget&gt;</c> cạnh bản cài.
    /// iOS: project Xcode chưa ký (<see cref="ConfigureIos"/>), CI build bằng xcodebuild trên macOS để kiểm biên dịch.
    /// Android: IL2CPP, ARM64 + ARMv7, API 24 trở lên (Firebase), file APK ký bằng keystore riêng của game, kèm file
    /// symbols cho Crashlytics. Bản thường có Crashlytics khi CI đặt <c>Assets/google-services.json</c> (secret
    /// GAME_FIREBASE_ANDROID_JSON, games/README.md mục "Báo crash"). Windows, macOS: Mono, cửa sổ 1280×720
    /// như <see cref="ProjectTools.BuildMac"/>.
    /// </summary>
    public static class CiBuild
    {
        public const string ProductName = "Anh Hùng Loạn Thế";
        public const string CompanyName = "Anh Hung Loan The";
        public const string BundleId = "com.anh.hung.loan.the.org";
        /// <summary>Bundle id riêng của iOS (chủ game đổi 10/12/2026): app mới trên App Store Connect, khác app cũ không đuôi.</summary>
        public const string IosBundleId = BundleId + ".vn";
        public const string NetConfigPath = "Assets/Games/Resources/NetConfig.json";

        public static void Build()
        {
            Dictionary<string, string> args = ParseArgs(Environment.GetCommandLineArgs());
            if (!args.TryGetValue("customBuildTarget", out string targetName) ||
                !Enum.TryParse(targetName, out BuildTarget target))
            {
                Fail($"Thiếu hay sai -customBuildTarget: {targetName}");
                return;
            }
            if (!args.TryGetValue("customBuildPath", out string path) || string.IsNullOrEmpty(path))
            {
                Fail("Thiếu -customBuildPath");
                return;
            }

            string flavor = args.TryGetValue("flavor", out string f) && f == "dev" ? "dev" : "production";
            string serverUri = args.TryGetValue("serverUri", out string u) && !string.IsNullOrEmpty(u)
                ? u
                : flavor == "dev" ? NetConfig.DevUri : NetConfig.ProductionUri;
            if (!Games.Core.Net.ServerUri.TryParse(serverUri, out _, out string uriError))
            {
                Fail(uriError);
                return;
            }
            WriteNetConfig(flavor, serverUri);
            bool dev = flavor == "dev";

            BuildTargetGroup group = BuildPipeline.GetBuildTargetGroup(target);
            PlayerSettings.productName = dev ? ProductName + " Dev" : ProductName;
            PlayerSettings.companyName = CompanyName;
            string id = target == BuildTarget.iOS ? IosBundleId : BundleId;
            PlayerSettings.SetApplicationIdentifier(group, dev ? id + ".dev" : id);
            if (args.TryGetValue("buildVersion", out string version) && !string.IsNullOrEmpty(version) && version != "none")
            {
                PlayerSettings.bundleVersion = version;
            }

            if (target == BuildTarget.Android)
            {
                if (!ConfigureAndroid(args))
                {
                    return;
                }
            }
            else if (target == BuildTarget.iOS)
            {
                ConfigureIos(args);
            }
            else
            {
                PlayerSettings.defaultIsNativeResolution = false;
                PlayerSettings.defaultScreenWidth = 1280;
                PlayerSettings.defaultScreenHeight = 720;
                PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
                PlayerSettings.resizableWindow = true;
                PlayerSettings.runInBackground = true;
            }

            // Dữ liệu tải sau (ContentBuild): build trước bản cài, vì bản cài mang danh mục của nó. -contentUrl đổi chỗ để
            // dữ liệu (thử trên máy); http:// thì cho phép tải không mã hoá trong bản này.
            if (EditorUserBuildSettings.activeBuildTarget != target) EditorUserBuildSettings.SwitchActiveBuildTarget(group, target);
            // Bản dev đọc chỗ riêng (ContentSpec.DevRemoteUrl): CI đăng dữ liệu bản dev mỗi lần push, không đụng chỗ của người chơi.
            string contentUrl = args.TryGetValue("contentUrl", out string c) && !string.IsNullOrEmpty(c) ? c
                : dev ? Games.UI.Specs.ContentSpec.DevRemoteUrl : null;
            if (contentUrl != null && contentUrl.StartsWith("http://")) PlayerSettings.insecureHttpOption = InsecureHttpOption.AlwaysAllowed;
            if (!ContentBuild.Build(contentUrl, out string contentError))
            {
                Fail($"Build dữ liệu tải sau lỗi: {contentError}");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            if (scenes.Length == 0)
            {
                scenes = new[] { ProjectTools.MainScene };
            }
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = target,
                targetGroup = group,
                options = BuildOptions.None,
                extraScriptingDefines = dev ? new[] { "CLLT_MOCK" } : new string[0],
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;
            Debug.Log($"CiBuild {target} {flavor} {serverUri} {PlayerSettings.bundleVersion}: {summary.result}, " +
                      $"{summary.totalSize / (1024 * 1024)} MB, {summary.totalErrors} lỗi, {path}");
            EditorApplication.Exit(summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        /// <summary>Ghi chế độ mặc định và URI server vào Resources để <see cref="NetConfig.Load"/> đọc lúc chạy.</summary>
        private static void WriteNetConfig(string flavor, string serverUri)
        {
            var cfg = new NetConfig
            {
                flavor = flavor,
                mode = flavor == "dev" ? nameof(NetMode.Offline) : nameof(NetMode.Online),
                serverUri = serverUri,
            };
            File.WriteAllText(NetConfigPath, JsonUtility.ToJson(cfg, true));
            AssetDatabase.ImportAsset(NetConfigPath, ImportAssetOptions.ForceUpdate);
            Debug.Log($"CiBuild: {NetConfigPath} = {cfg}");
        }

        /// <summary>
        /// iOS: ra project Xcode (Unity-iPhone), CI build tiếp trên máy macOS. <c>-iosBuildNumber</c> là CFBundleVersion (số
        /// lần chạy CI, như versionCode Android; TestFlight bắt mỗi bản tải lên một số lớn hơn). Firebase Crashlytics iOS là
        /// Swift Package (EDM4U thêm vào project), cần iOS 15.
        /// Ký: không tự ký. Workflow kiểm biên dịch (game.yml) để trống; workflow TestFlight (game-ios-testflight.yml) đưa
        /// <c>-iosTeamId</c> và <c>-iosProfileId</c> (UUID provisioning profile App Store) để Unity ghi ký tay vào target app.
        /// </summary>
        private static void ConfigureIos(Dictionary<string, string> args)
        {
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.iOS.targetOSVersionString = "15.0";
            PlayerSettings.iOS.targetDevice = iOSTargetDevice.iPhoneAndiPad;
            // Game chỉ chơi màn ngang (ProjectSettings: chỉ xoay ngang trái/phải): không cần chia đôi màn hình iPad.
            PlayerSettings.iOS.requiresFullScreen = true;
            PlayerSettings.iOS.appleEnableAutomaticSigning = false;
            PlayerSettings.iOS.buildNumber =
                args.TryGetValue("iosBuildNumber", out string n) && int.TryParse(n, out int number) && number > 0
                    ? number.ToString()
                    : "1";
            if (args.TryGetValue("iosTeamId", out string team) && !string.IsNullOrEmpty(team))
            {
                PlayerSettings.iOS.appleDeveloperTeamID = team;
            }
            if (args.TryGetValue("iosProfileId", out string profile) && !string.IsNullOrEmpty(profile))
            {
                PlayerSettings.iOS.iOSManualProvisioningProfileID = profile;
                PlayerSettings.iOS.iOSManualProvisioningProfileType = ProvisioningProfileType.Distribution;
            }
        }

        private static bool ConfigureAndroid(Dictionary<string, string> args)
        {
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            // Google Play bắt buộc có 64 bit.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            // Firebase (Crashlytics, Assets/Plugins/Android/mainTemplate.gradle) cần Android 7.0 (API 24) trở lên.
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            // File symbols IL2CPP (*.symbols.zip cạnh APK): CI tải lên Crashlytics để crash native có tên hàm.
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Public;
            EditorUserBuildSettings.buildAppBundle = false;
            if (args.TryGetValue("androidVersionCode", out string code) && int.TryParse(code, out int versionCode) &&
                versionCode > 0)
            {
                PlayerSettings.Android.bundleVersionCode = versionCode;
            }

            if (!args.TryGetValue("androidKeystoreName", out string keystore) || string.IsNullOrEmpty(keystore))
            {
                // Không có keystore (pull request, chạy thử): Unity ký bằng khoá debug, chỉ dùng để thử.
                PlayerSettings.Android.useCustomKeystore = false;
                Debug.LogWarning("CiBuild: không có -androidKeystoreName, APK ký bằng khoá debug");
                return true;
            }
            string keystorePath = Path.GetFullPath(keystore);
            if (!File.Exists(keystorePath))
            {
                Fail($"Không thấy keystore {keystorePath}");
                return false;
            }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
            PlayerSettings.Android.keystorePass = Get(args, "androidKeystorePass");
            PlayerSettings.Android.keyaliasName = Get(args, "androidKeyaliasName");
            PlayerSettings.Android.keyaliasPass = Get(args, "androidKeyaliasPass");
            return true;
        }

        /// <summary>Tham số dạng <c>-ten giá_trị</c>; tham số không kèm giá trị (cờ) có giá trị rỗng.</summary>
        public static Dictionary<string, string> ParseArgs(string[] argv)
        {
            var result = new Dictionary<string, string>();
            for (int i = 0; i < argv.Length; i++)
            {
                string a = argv[i];
                if (!a.StartsWith("-") || a.Length < 2)
                {
                    continue;
                }
                string name = a.TrimStart('-');
                string value = i + 1 < argv.Length && !argv[i + 1].StartsWith("-") ? argv[++i] : "";
                result[name] = value;
            }
            return result;
        }

        private static string Get(Dictionary<string, string> args, string name)
        {
            return args.TryGetValue(name, out string v) ? v : "";
        }

        private static void Fail(string message)
        {
            Debug.LogError("CiBuild: " + message);
            EditorApplication.Exit(1);
        }
    }
}
