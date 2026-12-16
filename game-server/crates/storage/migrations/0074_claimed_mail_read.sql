-- Nhận quà là đã đọc (docs/rules/mail.md#luật, 16/12/2026): thư đã nhận bằng Nhận hết trước đây còn "chưa đọc", giữ chấm đỏ mãi.
UPDATE mails SET read = true WHERE claimed AND NOT read;
