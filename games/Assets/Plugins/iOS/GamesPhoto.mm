// Lưu một ảnh PNG vào thư viện Ảnh (C#: Games.PhotoSaver). Info.plist phải có NSPhotoLibraryAddUsageDescription (Editor/IosPhotoPlist.cs),
// thiếu thì iOS đóng app.
#import <UIKit/UIKit.h>

typedef void (*GamesPhotoDone)(int ok);

@interface GamesPhotoSaver : NSObject
@property(nonatomic, assign) GamesPhotoDone done;
@end

@implementation GamesPhotoSaver

- (void)image:(UIImage*)image didFinishSavingWithError:(NSError*)error contextInfo:(void*)context
{
    GamesPhotoDone done = self.done;
    if (error != nil) NSLog(@"GamesPhoto: %@", error);
    // C# dùng UI nên báo trên luồng chính.
    dispatch_async(dispatch_get_main_queue(), ^{
        if (done != NULL) done(error == nil ? 1 : 0);
    });
    CFRelease((__bridge CFTypeRef)self);
}

@end

extern "C" void games_photo_save(const void* bytes, int length, GamesPhotoDone done)
{
    UIImage* image = bytes != NULL && length > 0 ? [UIImage imageWithData:[NSData dataWithBytes:bytes length:(NSUInteger)length]] : nil;
    if (image == nil)
    {
        if (done != NULL) done(0);
        return;
    }
    GamesPhotoSaver* saver = [GamesPhotoSaver new];
    saver.done = done;
    CFRetain((__bridge CFTypeRef)saver); // sống tới khi iOS báo xong
    UIImageWriteToSavedPhotosAlbum(image, saver, @selector(image:didFinishSavingWithError:contextInfo:), NULL);
}
