-- App nguy hiểm trong máy (docs/rules/package-guard.md): mỗi máy có gói khớp nhóm của trang quản trị một dòng. Khoá là mã
-- máy đã băm (core::device::device_id), hay 'ip:<IP>' khi client không có mã máy. `groups`: các nhóm khớp ở lần gần nhất,
-- `[{name, allow, packages: [..]}]`; `username`: tài khoản gần nhất đăng nhập trên máy khi có gói khớp ('' khi chưa ai);
-- `hits`: số kết nối đã thấy gói khớp.
CREATE TABLE package_hits (
    device_key text NOT NULL,
    platform smallint NOT NULL,
    model text NOT NULL,
    os text NOT NULL,
    device_id text NOT NULL,
    ip text NOT NULL,
    username text NOT NULL,
    groups jsonb NOT NULL,
    blocked boolean NOT NULL,
    first_at bigint NOT NULL,
    at bigint NOT NULL,
    hits integer NOT NULL,
    CONSTRAINT package_hits_pkey PRIMARY KEY (device_key)
);

CREATE INDEX package_hits_at ON package_hits (at DESC);
