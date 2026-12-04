# games/ (bản Unity)

Trước khi viết hay sửa code C# trong `games/`, đọc và làm theo:

- [README.md#quy-tắc-viết-code](README.md#quy-tắc-viết-code): chia theo nghiệp vụ, không `static` đọc/ghi, tên rõ, `enum` thay số trần, chữ hiển thị qua khoá i18n theo tính năng (`smith.tab.upgrade`), mỗi cửa sổ HUD một class, quy tắc test.
- [README.md#thêm-một-tính-năng-mới](README.md#thêm-một-tính-năng-mới): các bước thêm một tính năng.
- [../docs/remake/unity-refactor.md](../docs/remake/unity-refactor.md): kế hoạch refactor đang làm dở. Xem bảng giai đoạn để biết phần nào đã chuyển; làm một giai đoạn thì cập nhật cột Trạng thái và Nhật ký.

Không chạy test Unity trong project này khi nó đang mở: dùng mirror qua `.claude/skills/mock-ui/scripts/unity-tests.sh` (`.claude/skills/mock-ui/REA.md`). Dời file `.cs` luôn kèm `.cs.meta`.
