-- Chợ trời bán bằng Xu hoặc Ken (docs/rules/market.md#bán-bằng-ken; khác game gốc, chủ game chọn 13/12). `currency` là
-- mã tiền của giá (`wallet::Currency`): 0 Xu, 2 Ken. Dòng cũ là Xu. Người mua trả, người bán nhận (qua thư) bằng tiền này;
-- phí đăng bán, gia hạn vẫn là Xu. (Số 0068 để cho nhánh donate-promo.)
ALTER TABLE market_listings
    ADD COLUMN currency SMALLINT NOT NULL DEFAULT 0 CHECK (currency IN (0, 2));
