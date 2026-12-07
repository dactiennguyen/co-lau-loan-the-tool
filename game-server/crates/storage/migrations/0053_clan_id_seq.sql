-- Mã sứ quân không bao giờ cấp lại (game-server/docs/rules/clan.md#lưu-trữ). Trước đây server cấp "lớn nhất + 1" nên
-- sứ quân mới nhất bị giải tán thì mã của nó được cấp lại. Số 0053 vì 0052 dành cho nhánh khác; trùng lúc merge thì đổi
-- tên file sang số kế tiếp (chỉ cần bảng clans của 0051).
CREATE SEQUENCE clan_id_seq AS INT MINVALUE 1;
-- Bắt đầu sau mã lớn nhất đang có (nextval kế tiếp trả đúng giá trị này).
SELECT setval('clan_id_seq', COALESCE((SELECT MAX(id) FROM clans), 0) + 1, false);
