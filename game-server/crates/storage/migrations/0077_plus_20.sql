-- Vũ khí +17…+20 (docs/rules/smith.md#vũ-khí-17-20): cấp + của món tới 20 thay cho 16. Kho đồ (0076) không chặn cấp +.
ALTER TABLE bag_items DROP CONSTRAINT bag_items_plus_check;
ALTER TABLE bag_items ADD CONSTRAINT bag_items_plus_check CHECK (plus BETWEEN 0 AND 20);
ALTER TABLE equipment DROP CONSTRAINT equipment_plus_check;
ALTER TABLE equipment ADD CONSTRAINT equipment_plus_check CHECK (plus BETWEEN 0 AND 20);
ALTER TABLE mail_items DROP CONSTRAINT mail_items_plus_check;
ALTER TABLE mail_items ADD CONSTRAINT mail_items_plus_check CHECK (plus BETWEEN 0 AND 20);
ALTER TABLE sent_mail_items DROP CONSTRAINT sent_mail_items_plus_check;
ALTER TABLE sent_mail_items ADD CONSTRAINT sent_mail_items_plus_check CHECK (plus BETWEEN 0 AND 20);
ALTER TABLE market_listings DROP CONSTRAINT market_listings_plus_check;
ALTER TABLE market_listings ADD CONSTRAINT market_listings_plus_check CHECK (plus BETWEEN 0 AND 20);
