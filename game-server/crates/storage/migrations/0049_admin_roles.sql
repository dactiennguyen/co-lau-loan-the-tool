-- Loại tài khoản và quyền của tài khoản quản trị (docs/rules/admin.md#vai-trò-và-quyền): `super` Super admin (mọi quyền,
-- kể cả quản lý tài khoản admin) hay `admin` Admin thường (đúng các quyền đã tích trong `perms`). Mã quyền như
-- `world.edit`, `gift` (`game_core::admin::perms::Perm::code`).
-- Mọi tài khoản đã có thành Super admin (không ai mất quyền); tài khoản tạo sau là Admin thường.
ALTER TABLE admin_accounts ADD COLUMN role TEXT NOT NULL DEFAULT 'super';
ALTER TABLE admin_accounts ALTER COLUMN role SET DEFAULT 'admin';
ALTER TABLE admin_accounts ADD COLUMN perms TEXT[] NOT NULL DEFAULT '{}';
