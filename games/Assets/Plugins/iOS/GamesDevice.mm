// Kiểm tra thiết bị, phần native iOS (game-server/docs/rules/device.md). C# gọi games_device_scan qua [DllImport("__Internal")]
// (Games.DeviceProbe) trên luồng nền, sau chốt chặn crash.
//
// Luật an toàn: không ptrace, không fork (thử ghi ra ngoài sandbox thay cho fork), không đi con trỏ qua vùng nhớ của dyld: chỉ đọc
// tên thư viện qua _dyld_get_image_name (chép vào bộ đệm cố định). Mọi lời gọi file, socket kiểm lỗi; connect không chặn, chờ tối đa
// kPortTimeoutMs; bộ đệm cỡ cố định, ghi có kiểm biên. Bit cờ trùng Games.Core.Device.DeviceFlag và core::device::DeviceFlag.

#import <UIKit/UIKit.h>

#include <arpa/inet.h>
#include <ctype.h>
#include <errno.h>
#include <fcntl.h>
#include <mach-o/dyld.h>
#include <netinet/in.h>
#include <poll.h>
#include <stdint.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
#include <sys/socket.h>
#include <sys/stat.h>
#include <sys/sysctl.h>
#include <unistd.h>

namespace {

enum : uint32_t {
    kJailbreak = 1u << 1,
    kFrida = 1u << 3,
    kHook = 1u << 4,
    kDebugger = 1u << 5,
    kInjectedLib = 1u << 6,
};

const int kFridaPort = 27042;
const int kPortTimeoutMs = 250;
const int kMaxLines = 16;
const int kLineBytes = 96;
const uint32_t kMaxImages = 4000;

struct Out {
    char* buf;
    int cap;
    int len;
    int lines;
    uint32_t flags;
    uint32_t checked;

    void Check(uint32_t f) { checked |= f; }

    void Found(uint32_t f, const char* tag, const char* value) {
        flags |= f;
        checked |= f;
        if (buf == nullptr || cap <= 1 || lines >= kMaxLines) return;
        char line[kLineBytes];
        int n = snprintf(line, sizeof line, "%s:%s", tag, value != nullptr ? value : "");
        if (n < 0) return;
        if (n >= (int)sizeof line) n = (int)sizeof line - 1;
        for (int i = 0; i < n; i++) {
            if (line[i] == '\n' || line[i] == '\r' || line[i] == '\0') line[i] = ' ';
        }
        if (len < 0 || len + n + 1 >= cap) return;
        memcpy(buf + len, line, (size_t)n);
        len += n;
        buf[len++] = '\n';
        buf[len] = '\0';
        lines++;
    }
};

// Máy thường: sandbox chặn ghi ra /private. Ghi được là sandbox đã bị gỡ (jailbreak); xoá file ngay.
void SandboxWrite(Out& out) {
    out.Check(kJailbreak);
    const char* path = "/private/games_device_check.txt";
    FILE* f = fopen(path, "w");
    if (f == nullptr) return;
    fputs("x", f);
    fclose(f);
    unlink(path);
    out.Found(kJailbreak, "sandbox", "write");
}

// /Applications là symlink trên các bản jailbreak cũ (dời ứng dụng ra phân vùng khác).
void ApplicationsLink(Out& out) {
    out.Check(kJailbreak);
    struct stat st;
    if (lstat("/Applications", &st) == 0 && S_ISLNK(st.st_mode)) out.Found(kJailbreak, "link", "/Applications");
}

void Traced(Out& out) {
    out.Check(kDebugger);
    struct kinfo_proc info;
    memset(&info, 0, sizeof info);
    size_t size = sizeof info;
    int mib[4] = {CTL_KERN, KERN_PROC, KERN_PROC_PID, getpid()};
    if (sysctl(mib, 4, &info, &size, nullptr, 0) != 0 || size < sizeof info) return;
    if ((info.kp_proc.p_flag & P_TRACED) != 0) out.Found(kDebugger, "sysctl", "P_TRACED");
}

void InsertLibraries(Out& out) {
    out.Check(kInjectedLib);
    const char* v = getenv("DYLD_INSERT_LIBRARIES");
    if (v != nullptr && v[0] != '\0') out.Found(kInjectedLib, "env", "DYLD_INSERT_LIBRARIES");
}

struct Part {
    const char* text;
    uint32_t flag;
};

const Part kImageParts[] = {
    {"frida", kFrida},          {"gum-js", kFrida},         {"substrate", kHook},          {"substitute", kHook},
    {"libhooker", kHook},       {"ellekit", kHook},         {"tweakinject", kHook},        {"systemhook", kHook},
    {"cycript", kInjectedLib},  {"sslkillswitch", kInjectedLib}, {"flexing", kInjectedLib}, {"rocketbootstrap", kInjectedLib},
};

const char* BaseName(const char* path) {
    const char* slash = strrchr(path, '/');
    return slash != nullptr ? slash + 1 : path;
}

void Images(Out& out) {
    out.Check(kFrida | kHook | kInjectedLib);
    uint32_t count = _dyld_image_count();
    if (count > kMaxImages) count = kMaxImages;
    for (uint32_t i = 0; i < count; i++) {
        const char* name = _dyld_get_image_name(i);
        if (name == nullptr) continue;
        char copy[512];
        strlcpy(copy, name, sizeof copy);
        char lower[512];
        size_t n = strnlen(copy, sizeof copy);
        for (size_t k = 0; k < n; k++) lower[k] = (char)tolower((unsigned char)copy[k]);
        lower[n < sizeof lower ? n : sizeof lower - 1] = '\0';
        for (const Part& p : kImageParts) {
            if (strstr(lower, p.text) != nullptr) {
                out.Found(p.flag, "dyld", BaseName(copy));
                break;
            }
        }
    }
}

bool PortOpen(int port) {
    int fd = socket(AF_INET, SOCK_STREAM, 0);
    if (fd < 0) return false;
    bool open = false;
    int nosig = 1;
    setsockopt(fd, SOL_SOCKET, SO_NOSIGPIPE, &nosig, sizeof nosig);
    int fl = fcntl(fd, F_GETFL, 0);
    if (fl >= 0 && fcntl(fd, F_SETFL, fl | O_NONBLOCK) == 0) {
        struct sockaddr_in addr;
        memset(&addr, 0, sizeof addr);
        addr.sin_len = sizeof addr;
        addr.sin_family = AF_INET;
        addr.sin_port = htons((uint16_t)port);
        addr.sin_addr.s_addr = htonl(INADDR_LOOPBACK);
        int r = connect(fd, (struct sockaddr*)&addr, sizeof addr);
        if (r == 0) {
            open = true;
        } else if (errno == EINPROGRESS) {
            struct pollfd p;
            p.fd = fd;
            p.events = POLLOUT;
            p.revents = 0;
            if (poll(&p, 1, kPortTimeoutMs) == 1 && (p.revents & POLLOUT) != 0) {
                int err = 0;
                socklen_t len = sizeof err;
                if (getsockopt(fd, SOL_SOCKET, SO_ERROR, &err, &len) == 0 && err == 0) open = true;
            }
        }
    }
    close(fd);
    return open;
}

}  // namespace

extern "C" uint32_t games_device_scan(uint32_t* checked_out, char* buf, int cap) {
    Out out;
    out.buf = buf;
    out.cap = cap;
    out.len = 0;
    out.lines = 0;
    out.flags = 0;
    out.checked = 0;
    if (buf != nullptr && cap > 0) buf[0] = '\0';

    SandboxWrite(out);
    ApplicationsLink(out);
    Traced(out);
    InsertLibraries(out);
    Images(out);
    out.Check(kFrida);
    if (PortOpen(kFridaPort)) {
        char port[16];
        snprintf(port, sizeof port, "%d", kFridaPort);
        out.Found(kFrida, "port", port);
    }

    if (checked_out != nullptr) *checked_out = out.checked;
    return out.flags;
}

// App nguy hiểm (game-server/docs/rules/package-guard.md): máy có app mở được bằng "scheme://" không. iOS chỉ trả lời đúng cho tên có
// trong LSApplicationQueriesSchemes của Info.plist (Games.EditorTools.IosPackageSchemes); C# gọi trên luồng chính (UIKit). Trả 1 có,
// 0 không (int32_t, không phải bool: C# đọc cả 4 byte).
extern "C" int32_t games_can_open_scheme(const char* scheme) {
    if (scheme == NULL || scheme[0] == 0) return 0;
    @autoreleasepool {
        NSString* text = [NSString stringWithFormat:@"%s://", scheme];
        NSURL* url = [NSURL URLWithString:text];
        if (url == nil) return 0;
        return [[UIApplication sharedApplication] canOpenURL:url] ? 1 : 0;
    }
}
