// Số đo cho báo crash (Games.CrashReports): số build CFBundleVersion, bộ nhớ app thật (phys_footprint, con số iOS dùng để
// giết app khi thiếu bộ nhớ, gồm cả ảnh GPU mà Profiler của Unity không đếm) và bộ nhớ còn lại trước khi bị giết.
#import <Foundation/Foundation.h>
#include <mach/mach.h>
#include <os/proc.h>
#include <string.h>
#include <stdlib.h>

extern "C" {

// Trả chuỗi malloc: Mono/IL2CPP tự free sau khi đổi sang string của C#.
const char* GamesCrash_BuildNumber()
{
    NSString* build = [[NSBundle mainBundle] objectForInfoDictionaryKey:@"CFBundleVersion"];
    const char* s = build != nil ? [build UTF8String] : "";
    char* copy = (char*)malloc(strlen(s) + 1);
    strcpy(copy, s);
    return copy;
}

long long GamesCrash_Footprint()
{
    task_vm_info_data_t info;
    mach_msg_type_number_t count = TASK_VM_INFO_COUNT;
    if (task_info(mach_task_self(), TASK_VM_INFO, (task_info_t)&info, &count) != KERN_SUCCESS) return -1;
    return (long long)info.phys_footprint;
}

long long GamesCrash_Available()
{
    if (@available(iOS 13.0, *)) return (long long)os_proc_available_memory();
    return -1;
}

}
