// Vòng đời UIScene cho bản iOS (13/12). App build bằng iOS 27 SDK mà không khai UIApplicationSceneManifest thì iOS 27 giết
// ngay lúc mở, trước khi Unity chạy (EXC_BREAKPOINT ở _UIApplicationEvaluateRuntimeIssueForNoSceneLifecycleAdoption). Unity
// 2022.3.62f3 chưa tự dùng UIScene, nên IosSceneManifest (Editor) khai GamesSceneDelegate trong Info.plist và file này làm hai
// việc:
// - GamesAppController hoãn khởi động Unity: lúc didFinishLaunching chưa có scene nào, Unity tạo cửa sổ không gắn scene thì
//   chỉ thấy màn đen. Unity khởi động ở applicationDidBecomeActive, đúng đường "mở app ở nền" sẵn có của Unity, khi đó
//   pickStartupWindowScene tìm được scene đang sáng.
// - GamesSceneDelegate chuyển sự kiện của scene (ra/vào nền, mất/có focus, mở link) sang UnityAppController. Có scene thì
//   UIKit không gọi các hàm applicationDidBecomeActive... của app delegate nữa, thiếu bước này OnApplicationPause không chạy.
#import <UIKit/UIKit.h>
#include "UnityAppController.h"

// Có trong UnityAppController.mm, không có trong header: nạp lõi Unity (chưa đồ hoạ) trước khi đưa link vào, như
// application:willFinishLaunchingWithOptions: của Unity làm với link lúc mở app.
@interface UnityAppController (GamesSceneInit)
- (void)initUnityApplicationNoGraphics;
@end

@interface GamesAppController : UnityAppController
@end

@implementation GamesAppController

- (BOOL)application:(UIApplication*)application didFinishLaunchingWithOptions:(NSDictionary*)launchOptions
{
    if ([[NSBundle mainBundle] objectForInfoDictionaryKey: @"UIApplicationSceneManifest"] == nil)
        return [super application: application didFinishLaunchingWithOptions: launchOptions];

    // Phần còn lại của UnityAppController.didFinishLaunching, trừ initUnityWithApplication.
    if ([UIDevice currentDevice].generatesDeviceOrientationNotifications == NO)
        [[UIDevice currentDevice] beginGeneratingDeviceOrientationNotifications];
    return YES;
}

@end

IMPL_APP_CONTROLLER_SUBCLASS(GamesAppController)

@interface GamesSceneDelegate : UIResponder<UIWindowSceneDelegate>
@end

@implementation GamesSceneDelegate

// UIKit đọc cửa sổ của scene qua đây: trả cửa sổ của Unity, không giữ cửa sổ riêng.
- (UIWindow*)window                 { return GetAppController().window; }
- (void)setWindow:(UIWindow*)window {}

- (void)scene:(UIScene*)scene willConnectToSession:(UISceneSession*)session options:(UISceneConnectionOptions*)connectionOptions
{
    // Lần đầu Unity chưa có cửa sổ (tạo ở sceneDidBecomeActive). Scene bị iOS bỏ lúc app ở nền lâu rồi nối scene mới thì cửa
    // sổ cũ vẫn gắn scene đã bỏ: chuyển sang scene mới.
    UIWindow* window = GetAppController().window;
    if (window != nil && [scene isKindOfClass: [UIWindowScene class]])
    {
        window.windowScene = (UIWindowScene*)scene;
        [window makeKeyAndVisible];
    }
    [self openURLContexts: connectionOptions.URLContexts];
    for (NSUserActivity* activity in connectionOptions.userActivities)
        [self scene: scene continueUserActivity: activity];
}

- (void)sceneWillEnterForeground:(UIScene*)scene
{
    [GetAppController() applicationWillEnterForeground: [UIApplication sharedApplication]];
}

- (void)sceneDidBecomeActive:(UIScene*)scene
{
    [GetAppController() applicationDidBecomeActive: [UIApplication sharedApplication]];
}

- (void)sceneWillResignActive:(UIScene*)scene
{
    [GetAppController() applicationWillResignActive: [UIApplication sharedApplication]];
}

- (void)sceneDidEnterBackground:(UIScene*)scene
{
    [GetAppController() applicationDidEnterBackground: [UIApplication sharedApplication]];
}

- (void)scene:(UIScene*)scene openURLContexts:(NSSet<UIOpenURLContext*>*)URLContexts
{
    [self openURLContexts: URLContexts];
}

- (void)scene:(UIScene*)scene continueUserActivity:(NSUserActivity*)userActivity
{
    [GetAppController() initUnityApplicationNoGraphics];
    [GetAppController() application: [UIApplication sharedApplication] continueUserActivity: userActivity
        restorationHandler: ^(NSArray<id<UIUserActivityRestoring> >* objects) {}];
}

- (void)openURLContexts:(NSSet<UIOpenURLContext*>*)contexts
{
    if (contexts.count == 0) return;
    [GetAppController() initUnityApplicationNoGraphics];
    for (UIOpenURLContext* context in contexts)
        [GetAppController() application: [UIApplication sharedApplication] openURL: context.URL options: @{}];
}

@end
