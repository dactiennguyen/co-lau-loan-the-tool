// Kiểm tra thiết bị, phần native Android (game-server/docs/rules/device.md). IL2CPP biên dịch file này cùng game; C# gọi
// games_device_scan qua [DllImport("__Internal")] (Games.DeviceProbe) trên luồng nền, sau chốt chặn crash.
//
// Luật an toàn: không ptrace, không fork, không đi con trỏ qua các vùng nhớ đọc từ /proc/self/maps. Chỉ đọc vài byte đầu của
// hàm libc lấy bằng dlsym trong chính tiến trình, khi con trỏ khác null và vùng chứa nó có quyền đọc ('r' trong maps, đọc như chữ).
// Mọi lời gọi file, socket kiểm lỗi; connect không chặn, chờ tối đa kPortTimeoutMs; bộ đệm cỡ cố định, ghi có kiểm biên.
// Bit cờ trùng Games.Core.Device.DeviceFlag và core::device::DeviceFlag của server.

#include <arpa/inet.h>
#include <dlfcn.h>
#include <errno.h>
#include <fcntl.h>
#include <netinet/in.h>
#include <poll.h>
#include <stdint.h>
#include <stdio.h>
#include <string.h>
#include <sys/socket.h>
#include <sys/system_properties.h>
#include <unistd.h>

namespace {

enum : uint32_t {
    kRoot = 1u << 0,
    kEmulator = 1u << 2,
    kFrida = 1u << 3,
    kHook = 1u << 4,
    kSystemDebuggable = 1u << 9,
};

const int kFridaPort = 27042;
const int kPortTimeoutMs = 250;
const int kMaxLines = 16;
const int kLineBytes = 96;
const int kMapsLineBytes = 512;
const int kMapsMaxLines = 20000;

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
        if (len < 0 || len + n + 1 >= cap) return;  // chừa một byte cho số 0 cuối
        memcpy(buf + len, line, (size_t)n);
        len += n;
        buf[len++] = '\n';
        buf[len] = '\0';
        lines++;
    }
};

bool Prop(const char* name, char (&value)[PROP_VALUE_MAX]) {
    value[0] = '\0';
    int n = __system_property_get(name, value);
    if (n <= 0 || n >= PROP_VALUE_MAX) {
        value[0] = '\0';
        return false;
    }
    value[n] = '\0';
    return true;
}

bool Contains(const char* haystack, const char* needle) {
    return haystack != nullptr && needle != nullptr && strstr(haystack, needle) != nullptr;
}

void Properties(Out& out) {
    char v[PROP_VALUE_MAX];
    out.Check(kSystemDebuggable | kRoot | kEmulator);
    if (Prop("ro.debuggable", v) && strcmp(v, "1") == 0) out.Found(kSystemDebuggable, "prop", "ro.debuggable=1");
    if (Prop("ro.secure", v) && strcmp(v, "0") == 0) out.Found(kSystemDebuggable, "prop", "ro.secure=0");
    if (Prop("ro.build.tags", v) && Contains(v, "test-keys")) out.Found(kSystemDebuggable, "prop", "ro.build.tags=test-keys");
    if (Prop("ro.kernel.qemu", v) && strcmp(v, "1") == 0) out.Found(kEmulator, "prop", "ro.kernel.qemu=1");
    if (Prop("ro.boot.qemu", v) && strcmp(v, "1") == 0) out.Found(kEmulator, "prop", "ro.boot.qemu=1");
    if (Prop("ro.hardware", v) && (Contains(v, "goldfish") || Contains(v, "ranchu") || Contains(v, "vbox86") || Contains(v, "nox") ||
                                   Contains(v, "ttvm"))) {
        char line[kLineBytes];
        snprintf(line, sizeof line, "ro.hardware=%s", v);
        out.Found(kEmulator, "prop", line);
    }
    if (Prop("ro.product.cpu.abi", v) && (strcmp(v, "x86") == 0 || strcmp(v, "x86_64") == 0)) {
        // Máy thật x86 gần như không còn; giả lập PC (LDPlayer, Nox, MEmu, BlueStacks) phần lớn là x86.
        char line[kLineBytes];
        snprintf(line, sizeof line, "abi=%s", v);
        out.Found(kEmulator, "prop", line);
    }
}

// Nối thử 127.0.0.1:port không chặn; true khi nối được trong kPortTimeoutMs.
bool PortOpen(int port) {
    int fd = socket(AF_INET, SOCK_STREAM, 0);
    if (fd < 0) return false;
    bool open = false;
    int fl = fcntl(fd, F_GETFL, 0);
    if (fl >= 0 && fcntl(fd, F_SETFL, fl | O_NONBLOCK) == 0) {
        sockaddr_in addr;
        memset(&addr, 0, sizeof addr);
        addr.sin_family = AF_INET;
        addr.sin_port = htons((uint16_t)port);
        addr.sin_addr.s_addr = htonl(INADDR_LOOPBACK);
        int r = connect(fd, (sockaddr*)&addr, sizeof addr);
        if (r == 0) {
            open = true;
        } else if (errno == EINPROGRESS) {
            pollfd p;
            p.fd = fd;
            p.events = POLLOUT;
            p.revents = 0;
            int ready = poll(&p, 1, kPortTimeoutMs);
            if (ready == 1 && (p.revents & POLLOUT) != 0) {
                int err = 0;
                socklen_t len = sizeof err;
                if (getsockopt(fd, SOL_SOCKET, SO_ERROR, &err, &len) == 0 && err == 0) open = true;
            }
        }
    }
    close(fd);
    return open;
}

// Vùng nhớ chứa addr có quyền đọc không, theo chữ của /proc/self/maps; [start, end) của vùng ghi vào *end_out.
bool Readable(uintptr_t addr, uintptr_t* end_out) {
    FILE* f = fopen("/proc/self/maps", "re");
    if (f == nullptr) return false;
    char line[kMapsLineBytes];
    bool readable = false;
    int count = 0;
    while (count++ < kMapsMaxLines && fgets(line, sizeof line, f) != nullptr) {
        size_t n = strnlen(line, sizeof line);
        bool whole = n > 0 && line[n - 1] == '\n';
        unsigned long start = 0, end = 0;
        char perms[5] = {0};
        if (sscanf(line, "%lx-%lx %4s", &start, &end, perms) == 3 && addr >= start && addr < end) {
            readable = perms[0] == 'r';
            if (end_out != nullptr) *end_out = (uintptr_t)end;
            break;
        }
        // Dòng dài hơn bộ đệm: bỏ phần còn lại của dòng.
        while (!whole) {
            if (fgets(line, sizeof line, f) == nullptr) break;
            n = strnlen(line, sizeof line);
            whole = n > 0 && line[n - 1] == '\n';
        }
    }
    fclose(f);
    return readable;
}

// Đầu hàm là lệnh nhảy kiểu inline hook (Frida Interceptor và các khung hook tương tự).
bool LooksHooked(const uint8_t* b, size_t n) {
#if defined(__aarch64__)
    // LDR X16|X17, #8 ; BR X16|X17
    if (n < 8) return false;
    uint32_t a, c;
    memcpy(&a, b, 4);
    memcpy(&c, b + 4, 4);
    return (a == 0x58000050u || a == 0x58000051u) && (c == 0xd61f0200u || c == 0xd61f0220u);
#elif defined(__arm__)
    // ARM: LDR PC, [PC, #-4] ; Thumb-2: LDR.W PC, [PC, #0]
    if (n < 4) return false;
    uint32_t a;
    memcpy(&a, b, 4);
    return a == 0xe51ff004u || a == 0xf000f8dfu;
#elif defined(__x86_64__) || defined(__i386__)
    // JMP [RIP+0] ; PUSH imm32, RET
    if (n >= 6 && b[0] == 0xff && b[1] == 0x25 && b[2] == 0 && b[3] == 0 && b[4] == 0 && b[5] == 0) return true;
    return n >= 6 && b[0] == 0x68 && b[5] == 0xc3;
#else
    (void)b;
    (void)n;
    return false;
#endif
}

void Trampolines(Out& out) {
    out.Check(kHook);
    void* libc = dlopen("libc.so", RTLD_NOW | RTLD_NOLOAD);
    void* handle = libc != nullptr ? libc : RTLD_DEFAULT;
    static const char* const kNames[] = {"open", "read", "connect", "fopen", "strstr", "dlopen"};
    for (const char* name : kNames) {
        void* sym = dlsym(handle, name);
        if (sym == nullptr) continue;
        uintptr_t addr = (uintptr_t)sym;
#if defined(__arm__)
        addr &= ~(uintptr_t)1;  // bit Thumb
#endif
        uintptr_t end = 0;
        if (!Readable(addr, &end) || end <= addr) continue;
        size_t n = end - addr < 8 ? (size_t)(end - addr) : 8;
        uint8_t head[8] = {0};
        memcpy(head, (const void*)addr, n);
        if (LooksHooked(head, n)) out.Found(kHook, "hook", name);
    }
    if (libc != nullptr) dlclose(libc);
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

    Properties(out);
    out.Check(kFrida);
    if (PortOpen(kFridaPort)) {
        char port[16];
        snprintf(port, sizeof port, "%d", kFridaPort);
        out.Found(kFrida, "port", port);
    }
    Trampolines(out);

    if (checked_out != nullptr) *checked_out = out.checked;
    return out.flags;
}
