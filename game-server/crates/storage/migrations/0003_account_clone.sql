-- Tài khoản clone (docs/rules/admin.md#tài-khoản-clone): quản trị đánh dấu nick phụ; mã quà bật `no_clone` từ chối tài khoản này.
ALTER TABLE accounts ADD COLUMN clone boolean DEFAULT false NOT NULL;
CREATE INDEX accounts_clone ON accounts USING btree (username) WHERE clone;
