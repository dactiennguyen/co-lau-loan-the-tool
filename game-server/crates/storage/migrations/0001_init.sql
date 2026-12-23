-- Cấu trúc database của game-server, một file.
--
-- Gộp ngày 23/12/2026 từ 86 migration cũ (0001 … 0088): kết quả giống hệt database dựng từ các file đó (đã so pg_dump).
-- Lịch sử từng bước nằm ở nhánh v1. Thay đổi sau này: thêm file mới 0002_…, không sửa file này (sqlx kiểm mã băm).


-- Hàm dùng trong chỉ mục và truy vấn.
CREATE FUNCTION admin_fold(t text) RETURNS text
    LANGUAGE sql IMMUTABLE PARALLEL SAFE
    AS $$
    SELECT translate(regexp_replace(lower(t), E'[\u0300-\u036f]', '', 'g'), 'àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐ', 'aaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyydaaaaaaaaaaaaaaaaaeeeeeeeeeeeiiiiiooooooooooooooooouuuuuuuuuuuyyyyyd')
$$;

CREATE FUNCTION gmail_key(email text) RETURNS text
    LANGUAGE sql IMMUTABLE PARALLEL SAFE
    AS $$
    SELECT CASE WHEN lower(email) LIKE '%@gmail.com'
        THEN replace(split_part(split_part(lower(email), '@', 1), '+', 1), '.', '') || '@gmail.com' END
$$;

-- Tài khoản: mật khẩu chỉ giữ dạng băm PBKDF2-SHA256 (hash 32 byte, salt 16 byte).
CREATE TABLE accounts (
    username text NOT NULL,
    full_name text NOT NULL,
    birth_date text NOT NULL,
    email text NOT NULL,
    salt bytea NOT NULL,
    hash bytea NOT NULL,
    iterations integer NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    locked_until bigint,
    lock_reason text,
    email_verified_at bigint,
    email_key text,
    CONSTRAINT accounts_hash_check CHECK ((octet_length(hash) = 32)),
    CONSTRAINT accounts_salt_check CHECK ((octet_length(salt) = 16)),
    CONSTRAINT accounts_pkey PRIMARY KEY (username)
);
CREATE INDEX accounts_email_key ON accounts USING btree (email_key) WHERE (email_key IS NOT NULL);
CREATE INDEX accounts_gmail_key ON accounts USING btree (gmail_key(email));

-- Nhân vật: mỗi tài khoản một nhân vật; tên không trùng (không phân biệt hoa thường).
CREATE TABLE characters (
    id BIGSERIAL,
    username text NOT NULL,
    name text NOT NULL,
    element smallint NOT NULL,
    level integer DEFAULT 1 NOT NULL,
    appearance bytea NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    exp bigint DEFAULT 0 NOT NULL,
    hp integer DEFAULT 0 NOT NULL,
    xu bigint DEFAULT 0 NOT NULL,
    map_id integer DEFAULT 1 NOT NULL,
    x integer DEFAULT 200 NOT NULL,
    y integer DEFAULT 300 NOT NULL,
    points integer DEFAULT 0 NOT NULL,
    skill_points integer DEFAULT 0 NOT NULL,
    p_power smallint DEFAULT 0 NOT NULL,
    p_vitality smallint DEFAULT 0 NOT NULL,
    p_inner smallint DEFAULT 0 NOT NULL,
    p_agility smallint DEFAULT 0 NOT NULL,
    exp_x2_until bigint DEFAULT 0 NOT NULL,
    xu_khoa bigint DEFAULT 0 NOT NULL,
    kim bigint DEFAULT 0 NOT NULL,
    level_reached_at bigint DEFAULT (floor((EXTRACT(epoch FROM clock_timestamp()) * (1000)::numeric)))::bigint NOT NULL,
    equip_plus integer DEFAULT 0 NOT NULL,
    plus_reached_at bigint DEFAULT 0 NOT NULL,
    bag_extra smallint DEFAULT 0 NOT NULL,
    hide_hat boolean DEFAULT false NOT NULL,
    keep_spot boolean DEFAULT false NOT NULL,
    duel_wins integer DEFAULT 0 NOT NULL,
    duel_losses integer DEFAULT 0 NOT NULL,
    fame bigint DEFAULT 0 NOT NULL,
    title integer DEFAULT 0 NOT NULL,
    title_until bigint DEFAULT 0 NOT NULL,
    fame_reached_at bigint DEFAULT 0 NOT NULL,
    gold_bar bigint DEFAULT 0 NOT NULL,
    hide_costume boolean DEFAULT false NOT NULL,
    exp_lock_until bigint DEFAULT 0 NOT NULL,
    hide_stats boolean DEFAULT false NOT NULL,
    pin_salt bytea,
    pin_hash bytea,
    pin_set_at bigint DEFAULT 0 NOT NULL,
    pin_auto_minutes integer,
    pin_open_until bigint DEFAULT 0 NOT NULL,
    pin_device text DEFAULT ''::text NOT NULL,
    pin_fails integer DEFAULT 0 NOT NULL,
    pin_blocked_until bigint DEFAULT 0 NOT NULL,
    CONSTRAINT characters_appearance_check CHECK ((octet_length(appearance) = 6)),
    CONSTRAINT characters_bag_extra_check CHECK (((bag_extra >= 0) AND (bag_extra <= 48))),
    CONSTRAINT characters_bag_extra_step CHECK ((((bag_extra)::integer % 6) = 0)),
    CONSTRAINT characters_element_check CHECK ((element = ANY (ARRAY[1, 2, 4]))),
    CONSTRAINT characters_equip_plus_check CHECK ((equip_plus >= 0)),
    CONSTRAINT characters_exp_check CHECK ((exp >= 0)),
    CONSTRAINT characters_exp_lock_until_check CHECK ((exp_lock_until >= 0)),
    CONSTRAINT characters_exp_x2_until_check CHECK ((exp_x2_until >= 0)),
    CONSTRAINT characters_gold_bar_check CHECK ((gold_bar >= 0)),
    CONSTRAINT characters_hp_check CHECK ((hp >= 0)),
    CONSTRAINT characters_kim_check CHECK ((kim >= 0)),
    CONSTRAINT characters_p_defense_check CHECK ((p_agility >= 0)),
    CONSTRAINT characters_p_energy_check CHECK ((p_inner >= 0)),
    CONSTRAINT characters_p_strength_check CHECK ((p_power >= 0)),
    CONSTRAINT characters_p_vitality_check CHECK ((p_vitality >= 0)),
    CONSTRAINT characters_points_check CHECK ((points >= 0)),
    CONSTRAINT characters_skill_points_check CHECK ((skill_points >= 0)),
    CONSTRAINT characters_xu_check CHECK ((xu >= 0)),
    CONSTRAINT characters_xu_khoa_check CHECK ((xu_khoa >= 0)),
    CONSTRAINT pin_lock_whole CHECK (((pin_salt IS NULL) = (pin_hash IS NULL))),
    CONSTRAINT characters_one_per_account UNIQUE (username),
    CONSTRAINT characters_pkey PRIMARY KEY (id),
    CONSTRAINT characters_username_fkey FOREIGN KEY (username) REFERENCES accounts(username) ON DELETE CASCADE
);
CREATE INDEX characters_fold_name ON characters USING btree (admin_fold(name) text_pattern_ops);
CREATE INDEX characters_fold_username ON characters USING btree (admin_fold(username) text_pattern_ops);
CREATE UNIQUE INDEX characters_name ON characters USING btree (lower(name));
CREATE INDEX characters_rank_element ON characters USING btree (element, level DESC, level_reached_at, id);
CREATE INDEX characters_rank_fame ON characters USING btree (fame DESC, fame_reached_at, id) WHERE (fame > 0);
CREATE INDEX characters_rank_level ON characters USING btree (level DESC, level_reached_at, id);
CREATE INDEX characters_rank_plus ON characters USING btree (equip_plus DESC, plus_reached_at, id) WHERE (equip_plus > 0);

-- Túi đồ: mỗi dòng một ô có đồ.
CREATE TABLE bag_items (
    character_id bigint NOT NULL,
    slot smallint NOT NULL,
    item_id integer NOT NULL,
    qty integer NOT NULL,
    durability integer NOT NULL,
    locked boolean DEFAULT false NOT NULL,
    plus smallint DEFAULT 0 NOT NULL,
    element smallint DEFAULT 0 NOT NULL,
    quality smallint DEFAULT 0 NOT NULL,
    roll bigint DEFAULT 0 NOT NULL,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT bag_items_durability_check CHECK ((durability >= 0)),
    CONSTRAINT bag_items_element_check CHECK ((element >= 0)),
    CONSTRAINT bag_items_plus_check CHECK (((plus >= 0) AND (plus <= 20))),
    CONSTRAINT bag_items_qty_check CHECK ((qty > 0)),
    CONSTRAINT bag_items_quality_check CHECK (((quality >= 0) AND (quality <= 3))),
    CONSTRAINT bag_items_roll_check CHECK ((roll >= 0)),
    CONSTRAINT bag_items_slot_check CHECK (((slot >= 0) AND (slot < 90))),
    CONSTRAINT bag_items_term_check CHECK ((term >= '-1'::integer)),
    CONSTRAINT bag_items_pkey PRIMARY KEY (character_id, slot),
    CONSTRAINT bag_items_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Tiến độ nhiệm vụ của nhân vật. Nội dung nhiệm vụ ở data/quests.toml, không ở database.
CREATE TABLE character_quests (
    character_id bigint NOT NULL,
    quest_id integer NOT NULL,
    step smallint NOT NULL,
    progress integer DEFAULT 0 NOT NULL,
    done boolean DEFAULT false NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT character_quests_progress_check CHECK ((progress >= 0)),
    CONSTRAINT character_quests_step_check CHECK ((step >= 0)),
    CONSTRAINT character_quests_pkey PRIMARY KEY (character_id, quest_id),
    CONSTRAINT character_quests_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Kỹ năng đã học và cấp.
CREATE TABLE character_skills (
    character_id bigint NOT NULL,
    skill_id integer NOT NULL,
    level smallint NOT NULL,
    CONSTRAINT character_skills_level_check CHECK ((level > 0)),
    CONSTRAINT character_skills_pkey PRIMARY KEY (character_id, skill_id),
    CONSTRAINT character_skills_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Đồ đang mặc: mỗi ô (0 vũ khí, 1 áo, 2 nón, 3 giày, 4 nhẫn, 5 dây chuyền) một món.
CREATE TABLE equipment (
    character_id bigint NOT NULL,
    slot smallint NOT NULL,
    item_id integer NOT NULL,
    durability integer NOT NULL,
    locked boolean DEFAULT false NOT NULL,
    plus smallint DEFAULT 0 NOT NULL,
    element smallint DEFAULT 0 NOT NULL,
    quality smallint DEFAULT 0 NOT NULL,
    roll bigint DEFAULT 0 NOT NULL,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT equipment_durability_check CHECK ((durability >= 0)),
    CONSTRAINT equipment_element_check CHECK ((element >= 0)),
    CONSTRAINT equipment_plus_check CHECK (((plus >= 0) AND (plus <= 20))),
    CONSTRAINT equipment_quality_check CHECK (((quality >= 0) AND (quality <= 3))),
    CONSTRAINT equipment_roll_check CHECK ((roll >= 0)),
    CONSTRAINT equipment_slot_check CHECK (((slot >= 0) AND (slot < 9))),
    CONSTRAINT equipment_term_check CHECK ((term >= '-1'::integer)),
    CONSTRAINT equipment_pkey PRIMARY KEY (character_id, slot),
    CONSTRAINT equipment_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Nhiệm vụ hằng ngày (src/daily.rs): mỗi nhân vật một dòng. Nội dung nhiệm vụ ở [daily] của data/world.toml, không ở
-- database. `day` là ngày (giờ Việt Nam) của các lượt đã nhận: khác hôm nay thì coi như chưa nhận lượt nào, nên
-- không cần việc chạy lúc 0 giờ. Lượt đã hủy vẫn tính trong `taken`.
CREATE TABLE character_daily (
    character_id bigint NOT NULL,
    day date,
    taken smallint DEFAULT 0 NOT NULL,
    quest_id integer,
    quest_level integer DEFAULT 0 NOT NULL,
    progress integer DEFAULT 0 NOT NULL,
    target integer DEFAULT 0 NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    CONSTRAINT character_daily_progress_check CHECK ((progress >= 0)),
    CONSTRAINT character_daily_quest_level_check CHECK ((quest_level >= 0)),
    CONSTRAINT character_daily_taken_check CHECK ((taken >= 0)),
    CONSTRAINT character_daily_target_check CHECK ((target >= 0)),
    CONSTRAINT character_daily_pkey PRIMARY KEY (character_id),
    CONSTRAINT character_daily_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Vật phẩm trong thư, như một ô túi (thuộc tính riêng như bag_items).
CREATE TABLE mail_items (
    mail_id bigint NOT NULL,
    pos smallint NOT NULL,
    item_id integer NOT NULL,
    qty integer NOT NULL,
    durability integer DEFAULT 0 NOT NULL,
    locked boolean DEFAULT false NOT NULL,
    plus smallint DEFAULT 0 NOT NULL,
    element smallint DEFAULT 0 NOT NULL,
    quality smallint DEFAULT 0 NOT NULL,
    roll bigint DEFAULT 0 NOT NULL,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT mail_items_element_check CHECK ((element >= 0)),
    CONSTRAINT mail_items_plus_check CHECK (((plus >= 0) AND (plus <= 20))),
    CONSTRAINT mail_items_qty_check CHECK ((qty > 0)),
    CONSTRAINT mail_items_quality_check CHECK (((quality >= 0) AND (quality <= 3))),
    CONSTRAINT mail_items_roll_check CHECK ((roll >= 0)),
    CONSTRAINT mail_items_term_check CHECK ((term >= '-1'::integer)),
    CONSTRAINT mail_items_pkey PRIMARY KEY (mail_id, pos)
);

-- Hòm thư (src/mail.rs), như game gốc (docs/app/events/14-npc.md#hòm-thư): mỗi thư thuộc một nhân vật, có tiêu đề,
-- nội dung, người gửi, giờ gửi, cờ đã đọc, đã nhận quà, hạn (không bắt buộc), tiền và vật phẩm. Giờ là ms Unix.
CREATE TABLE mails (
    id BIGSERIAL,
    character_id bigint NOT NULL,
    title text NOT NULL,
    body text NOT NULL,
    sender text NOT NULL,
    created_at bigint NOT NULL,
    expires_at bigint,
    read boolean DEFAULT false NOT NULL,
    claimed boolean DEFAULT false NOT NULL,
    xu bigint DEFAULT 0 NOT NULL,
    xu_khoa bigint DEFAULT 0 NOT NULL,
    kim bigint DEFAULT 0 NOT NULL,
    dedup_key text,
    CONSTRAINT mails_kim_check CHECK ((kim >= 0)),
    CONSTRAINT mails_xu_check CHECK ((xu >= 0)),
    CONSTRAINT mails_xu_khoa_check CHECK ((xu_khoa >= 0)),
    CONSTRAINT mails_pkey PRIMARY KEY (id),
    CONSTRAINT mails_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX mails_by_character ON mails USING btree (character_id, id DESC);
CREATE UNIQUE INDEX mails_dedup ON mails USING btree (character_id, dedup_key) WHERE (dedup_key IS NOT NULL);

-- Chợ trời (src/market.rs), như Ngọc Nga của game gốc (docs/app/events/14-npc.md#ngọc-nga). Mỗi dòng một lần đăng
-- bán; dòng không bị xoá khi bán được, thu hồi hay hết hạn (status đổi), để còn tra lại. Giờ là ms Unix.
CREATE TABLE market_listings (
    id BIGSERIAL,
    seller_id bigint NOT NULL,
    seller_name text NOT NULL,
    category smallint NOT NULL,
    item_id integer NOT NULL,
    qty integer NOT NULL,
    durability integer DEFAULT 0 NOT NULL,
    plus smallint DEFAULT 0 NOT NULL,
    element smallint DEFAULT 0 NOT NULL,
    quality smallint DEFAULT 0 NOT NULL,
    price bigint NOT NULL,
    listed_at bigint NOT NULL,
    expires_at bigint NOT NULL,
    status smallint DEFAULT 0 NOT NULL,
    buyer_id bigint,
    closed_at bigint,
    roll bigint DEFAULT 0 NOT NULL,
    currency smallint DEFAULT 0 NOT NULL,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT market_listings_category_check CHECK (((category >= 0) AND (category <= 8))),
    CONSTRAINT market_listings_currency_check CHECK ((currency = ANY (ARRAY[0, 2]))),
    CONSTRAINT market_listings_element_check CHECK ((element >= 0)),
    CONSTRAINT market_listings_plus_check CHECK (((plus >= 0) AND (plus <= 20))),
    CONSTRAINT market_listings_price_check CHECK ((price > 0)),
    CONSTRAINT market_listings_qty_check CHECK ((qty > 0)),
    CONSTRAINT market_listings_quality_check CHECK (((quality >= 0) AND (quality <= 3))),
    CONSTRAINT market_listings_roll_check CHECK ((roll >= 0)),
    CONSTRAINT market_listings_status_check CHECK (((status >= 0) AND (status <= 4))),
    CONSTRAINT market_listings_term_check CHECK ((term >= '-1'::integer)),
    CONSTRAINT market_listings_pkey PRIMARY KEY (id),
    CONSTRAINT market_listings_buyer_id_fkey FOREIGN KEY (buyer_id) REFERENCES characters(id) ON DELETE SET NULL,
    CONSTRAINT market_listings_seller_id_fkey FOREIGN KEY (seller_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX market_open_by_category ON market_listings USING btree (category, id DESC) WHERE (status = 0);
CREATE INDEX market_open_by_expiry ON market_listings USING btree (expires_at) WHERE (status = 0);
CREATE INDEX market_open_by_seller ON market_listings USING btree (seller_id, id DESC) WHERE (status = 0);
CREATE INDEX market_sold_at ON market_listings USING btree (closed_at) WHERE (status = 1);

-- Phúc lợi (crates/core/src/welfare/, docs/rules/welfare.md): mỗi nhân vật một dòng, đọc và ghi trong transaction của
-- update_player (khoá dòng nhân vật trước), nên một mốc không nhận được hai lần. Quà ở [welfare] của data/world.toml.
-- Không cần việc chạy lúc 0 giờ: tháng hay ngày đã lưu khác hôm nay thì coi như về 0.
CREATE TABLE character_welfare (
    character_id bigint NOT NULL,
    checkin_month integer DEFAULT 0 NOT NULL,
    checkin_days integer DEFAULT 0 NOT NULL,
    month_claimed integer[] DEFAULT '{}'::integer[] NOT NULL,
    level_claimed integer[] DEFAULT '{}'::integer[] NOT NULL,
    online_day date,
    online_secs integer DEFAULT 0 NOT NULL,
    online_claimed integer[] DEFAULT '{}'::integer[] NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    lucky_day date,
    lucky_flips integer DEFAULT 0 NOT NULL,
    activity_week date,
    activity_points integer DEFAULT 0 NOT NULL,
    activity_exchanged boolean DEFAULT false NOT NULL,
    activity_day date,
    activity_quests smallint DEFAULT 0 NOT NULL,
    activity_wins integer DEFAULT 0 NOT NULL,
    activity_boss boolean DEFAULT false NOT NULL,
    auto_bought_ms bigint DEFAULT 0 NOT NULL,
    auto_day date,
    auto_free_used_ms bigint DEFAULT 0 NOT NULL,
    shop_week date,
    shop_bought bigint[] DEFAULT '{}'::bigint[] NOT NULL,
    lucky_event bigint DEFAULT 0 NOT NULL,
    lucky_event_flips integer DEFAULT 0 NOT NULL,
    lucky_sent integer[] DEFAULT '{}'::integer[] NOT NULL,
    activity_spent integer DEFAULT 0 NOT NULL,
    activity_items integer[] DEFAULT '{}'::integer[] NOT NULL,
    activity_item_counts integer[] DEFAULT '{}'::integer[] NOT NULL,
    spend_event bigint DEFAULT 0 NOT NULL,
    spend_total bigint DEFAULT 0 NOT NULL,
    spend_claimed integer[] DEFAULT '{}'::integer[] NOT NULL,
    snow_event bigint DEFAULT 0 NOT NULL,
    snow_boxes integer DEFAULT 0 NOT NULL,
    snow_built integer DEFAULT 0 NOT NULL,
    snow_box_claimed integer[] DEFAULT '{}'::integer[] NOT NULL,
    snow_build_claimed integer[] DEFAULT '{}'::integer[] NOT NULL,
    snow_day date,
    snow_map_drops integer DEFAULT 0 NOT NULL,
    snow_ln_drops integer DEFAULT 0 NOT NULL,
    snow_free_taken boolean DEFAULT false NOT NULL,
    snow_quests integer DEFAULT 0 NOT NULL,
    snow_bought integer DEFAULT 0 NOT NULL,
    snow_built_at bigint DEFAULT 0 NOT NULL,
    snow_opened_items integer[] DEFAULT '{}'::integer[] NOT NULL,
    snow_opened_counts integer[] DEFAULT '{}'::integer[] NOT NULL,
    snow_crafted_items integer[] DEFAULT '{}'::integer[] NOT NULL,
    snow_crafted_counts integer[] DEFAULT '{}'::integer[] NOT NULL,
    CONSTRAINT character_welfare_activity_items_len CHECK ((cardinality(activity_items) = cardinality(activity_item_counts))),
    CONSTRAINT character_welfare_activity_points_check CHECK ((activity_points >= 0)),
    CONSTRAINT character_welfare_activity_quests_check CHECK ((activity_quests >= 0)),
    CONSTRAINT character_welfare_activity_spent_check CHECK ((activity_spent >= 0)),
    CONSTRAINT character_welfare_activity_wins_check CHECK ((activity_wins >= 0)),
    CONSTRAINT character_welfare_auto_bought_ms_check CHECK ((auto_bought_ms >= 0)),
    CONSTRAINT character_welfare_auto_free_used_ms_check CHECK ((auto_free_used_ms >= 0)),
    CONSTRAINT character_welfare_checkin_days_check CHECK ((checkin_days >= 0)),
    CONSTRAINT character_welfare_checkin_month_check CHECK ((checkin_month >= 0)),
    CONSTRAINT character_welfare_lucky_event_check CHECK ((lucky_event >= 0)),
    CONSTRAINT character_welfare_lucky_event_flips_check CHECK ((lucky_event_flips >= 0)),
    CONSTRAINT character_welfare_lucky_flips_check CHECK ((lucky_flips >= 0)),
    CONSTRAINT character_welfare_online_secs_check CHECK ((online_secs >= 0)),
    CONSTRAINT character_welfare_snow_bought_check CHECK ((snow_bought >= 0)),
    CONSTRAINT character_welfare_snow_boxes_check CHECK ((snow_boxes >= 0)),
    CONSTRAINT character_welfare_snow_built_at_check CHECK ((snow_built_at >= 0)),
    CONSTRAINT character_welfare_snow_built_check CHECK ((snow_built >= 0)),
    CONSTRAINT character_welfare_snow_crafted_len CHECK ((cardinality(snow_crafted_items) = cardinality(snow_crafted_counts))),
    CONSTRAINT character_welfare_snow_event_check CHECK ((snow_event >= 0)),
    CONSTRAINT character_welfare_snow_ln_drops_check CHECK ((snow_ln_drops >= 0)),
    CONSTRAINT character_welfare_snow_map_drops_check CHECK ((snow_map_drops >= 0)),
    CONSTRAINT character_welfare_snow_opened_len CHECK ((cardinality(snow_opened_items) = cardinality(snow_opened_counts))),
    CONSTRAINT character_welfare_snow_quests_check CHECK ((snow_quests >= 0)),
    CONSTRAINT character_welfare_spend_event_check CHECK ((spend_event >= 0)),
    CONSTRAINT character_welfare_spend_total_check CHECK ((spend_total >= 0)),
    CONSTRAINT character_welfare_pkey PRIMARY KEY (character_id),
    CONSTRAINT character_welfare_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX character_welfare_activity_exchanged ON character_welfare USING btree (activity_week) WHERE activity_exchanged;
CREATE INDEX character_welfare_activity_items ON character_welfare USING btree (activity_week) WHERE (cardinality(activity_items) > 0);
CREATE INDEX character_welfare_snow ON character_welfare USING btree (snow_event) WHERE (snow_event > 0);
CREATE INDEX character_welfare_snow_rank ON character_welfare USING btree (snow_event, snow_built DESC, snow_built_at, character_id) WHERE (snow_built > 0);
CREATE INDEX character_welfare_spend ON character_welfare USING btree (spend_event, spend_total DESC) WHERE (spend_event > 0);

-- API quản trị (docs/rules/admin.md): lịch sử thao tác, khoá tài khoản, gỡ tin Chợ trời.
CREATE TABLE admin_audit (
    id BIGSERIAL,
    at bigint NOT NULL,
    actor text NOT NULL,
    action text NOT NULL,
    target text,
    request jsonb NOT NULL,
    result jsonb,
    ok boolean NOT NULL,
    CONSTRAINT admin_audit_pkey PRIMARY KEY (id)
);

-- Bản sửa cấu hình của quản trị viên (docs/rules/admin.md#cấu-hình): mỗi lần sửa một dòng, bản đang chạy của mỗi
-- `key` là dòng mới nhất; giữ hết dòng cũ để xem lịch sử và quay lại.
CREATE TABLE config_versions (
    id BIGSERIAL,
    key text NOT NULL,
    value jsonb,
    at bigint NOT NULL,
    actor text NOT NULL,
    note text,
    base_hash text,
    CONSTRAINT config_versions_pkey PRIMARY KEY (id)
);
CREATE INDEX config_versions_key ON config_versions USING btree (key, id DESC);

-- Bạn bè (src/friends.rs, docs/rules/friends.md): kết bạn một chiều như game gốc (PL1), mỗi dòng là
-- "owner có friend trong danh sách". Xoá nhân vật thì xoá cả hai chiều.
CREATE TABLE friends (
    owner_id bigint NOT NULL,
    friend_id bigint NOT NULL,
    created_at bigint NOT NULL,
    CONSTRAINT friends_check CHECK ((owner_id <> friend_id)),
    CONSTRAINT friends_pkey PRIMARY KEY (owner_id, friend_id),
    CONSTRAINT friends_friend_id_fkey FOREIGN KEY (friend_id) REFERENCES characters(id) ON DELETE CASCADE,
    CONSTRAINT friends_owner_id_fkey FOREIGN KEY (owner_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Món đính kèm như lúc gửi (như mail_items).
CREATE TABLE sent_mail_items (
    mail_id bigint NOT NULL,
    pos smallint NOT NULL,
    item_id integer NOT NULL,
    qty integer NOT NULL,
    durability integer DEFAULT 0 NOT NULL,
    locked boolean DEFAULT false NOT NULL,
    plus smallint DEFAULT 0 NOT NULL,
    element smallint DEFAULT 0 NOT NULL,
    quality smallint DEFAULT 0 NOT NULL,
    roll bigint DEFAULT 0 NOT NULL,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT sent_mail_items_element_check CHECK ((element >= 0)),
    CONSTRAINT sent_mail_items_plus_check CHECK (((plus >= 0) AND (plus <= 20))),
    CONSTRAINT sent_mail_items_qty_check CHECK ((qty > 0)),
    CONSTRAINT sent_mail_items_quality_check CHECK (((quality >= 0) AND (quality <= 3))),
    CONSTRAINT sent_mail_items_roll_check CHECK ((roll >= 0)),
    CONSTRAINT sent_mail_items_term_check CHECK ((term >= '-1'::integer)),
    CONSTRAINT sent_mail_items_pkey PRIMARY KEY (mail_id, pos)
);

-- Thư đã gửi (src/mail.rs, docs/rules/mail.md#gửi-thư): mỗi thư người chơi gửi cho nhau một dòng, như tab Thư đã gửi
-- của game gốc (ML1, `s2c/1281`). Thư của người nhận nằm ở `mails`; dòng này giữ bản sao để người gửi vẫn xem được
-- khi người nhận đã xoá thư. `claimed` đổi trong cùng transaction với lần người nhận nhận quà. Giờ là ms Unix.
CREATE TABLE sent_mails (
    mail_id bigint NOT NULL,
    sender_id bigint NOT NULL,
    recipient_id bigint,
    recipient_name text NOT NULL,
    title text NOT NULL,
    body text NOT NULL,
    created_at bigint NOT NULL,
    claimed boolean DEFAULT false NOT NULL,
    CONSTRAINT sent_mails_pkey PRIMARY KEY (mail_id),
    CONSTRAINT sent_mails_recipient_id_fkey FOREIGN KEY (recipient_id) REFERENCES characters(id) ON DELETE SET NULL,
    CONSTRAINT sent_mails_sender_id_fkey FOREIGN KEY (sender_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX sent_mails_at ON sent_mails USING btree (created_at);
CREATE INDEX sent_mails_by_sender ON sent_mails USING btree (sender_id, created_at DESC);

-- Khoá chống gửi trùng của thư (mails.dedup_key) giữ lại cả khi thư bị xoá. Chỉ dựa vào chỉ mục mails_dedup thì
-- xoá thư là mất khoá: nhập lại mã quà tặng (khoá "gift:<MÃ>") sau khi nhận và xoá thư sẽ được thêm một thư quà.
-- Bộ nhớ trong RAM (MemoryStore) vốn giữ khoá mãi, bảng này cho PostgreSQL làm giống vậy.
CREATE TABLE mail_keys (
    character_id bigint NOT NULL,
    dedup_key text NOT NULL,
    at bigint,
    CONSTRAINT mail_keys_pkey PRIMARY KEY (character_id, dedup_key),
    CONSTRAINT mail_keys_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX mail_keys_at ON mail_keys USING btree (at) WHERE (at IS NOT NULL);
CREATE INDEX mail_keys_key ON mail_keys USING btree (dedup_key);

-- Lịch sử trận và nhận, mất đồ của người chơi (docs/rules/admin.md#lịch-sử-trận-và-đồ). Ghi theo lô từ một task
-- riêng (không làm chậm trận); giữ GAME_LOG_DAYS ngày (mặc định 60), task dọn mỗi ngày.
CREATE TABLE battle_log (
    id BIGSERIAL,
    at bigint NOT NULL,
    character_id bigint NOT NULL,
    mob_id integer NOT NULL,
    spawn integer NOT NULL,
    map integer NOT NULL,
    level integer NOT NULL,
    mob_level integer NOT NULL,
    result smallint NOT NULL,
    turns integer NOT NULL,
    ms bigint NOT NULL,
    exp bigint NOT NULL,
    xu bigint NOT NULL,
    drops jsonb NOT NULL,
    rolled boolean NOT NULL,
    drop_percent integer NOT NULL,
    xu_khoa_percent integer NOT NULL,
    auto boolean,
    actions integer,
    react_min_ms integer,
    react_med_ms integer,
    react_sd_ms integer,
    early integer,
    early_gap_ms integer,
    CONSTRAINT battle_log_pkey PRIMARY KEY (id)
);
CREATE INDEX battle_log_at ON battle_log USING btree (at);
CREATE INDEX battle_log_character ON battle_log USING btree (character_id, at DESC);

-- Lịch sử nhận, mất đồ và tiền của người chơi (docs/rules/admin.md#lịch-sử-trận-và-đồ), ghi và dọn như battle_log.
CREATE TABLE item_log (
    id BIGSERIAL,
    at bigint NOT NULL,
    character_id bigint NOT NULL,
    item_id integer NOT NULL,
    qty bigint NOT NULL,
    source text NOT NULL,
    roll bigint NOT NULL,
    quality smallint NOT NULL,
    plus smallint NOT NULL,
    balance_after bigint NOT NULL,
    element smallint,
    locked boolean,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT item_log_pkey PRIMARY KEY (id)
);
CREATE INDEX item_log_at ON item_log USING btree (at);
CREATE INDEX item_log_character ON item_log USING btree (character_id, at DESC);
CREATE INDEX item_log_item_at ON item_log USING btree (item_id, at);

-- Tài khoản quản trị (docs/rules/admin.md#tài-khoản-quản-trị): thay token chung, không chia vai trò.
CREATE TABLE admin_accounts (
    id BIGSERIAL,
    username text NOT NULL,
    password_hash text NOT NULL,
    locked boolean DEFAULT false NOT NULL,
    created_at bigint NOT NULL,
    last_login_at bigint,
    password_changed_at bigint NOT NULL,
    token_epoch bigint DEFAULT 0 NOT NULL,
    role text DEFAULT 'admin'::text NOT NULL,
    perms text[] DEFAULT '{}'::text[] NOT NULL,
    CONSTRAINT admin_accounts_pkey PRIMARY KEY (id),
    CONSTRAINT admin_accounts_username_key UNIQUE (username)
);

-- Từng mã của một lô mã quà tặng dùng một lần và người đã nhập.
CREATE TABLE gift_batch_codes (
    code text NOT NULL,
    batch_id bigint NOT NULL,
    used_by bigint,
    used_at bigint,
    CONSTRAINT gift_batch_codes_pkey PRIMARY KEY (code),
    CONSTRAINT gift_batch_codes_used_by_fkey FOREIGN KEY (used_by) REFERENCES characters(id) ON DELETE SET NULL
);
CREATE INDEX gift_batch_codes_batch ON gift_batch_codes USING btree (batch_id, code);

-- Lô mã quà tặng dùng một lần (docs/rules/giftcode.md#lô-mã). Mã dùng chung vẫn ở world.toml / config_versions.
CREATE TABLE gift_batches (
    id BIGSERIAL,
    name text NOT NULL,
    template jsonb NOT NULL,
    per_character boolean NOT NULL,
    disabled boolean DEFAULT false NOT NULL,
    created_by text NOT NULL,
    created_at bigint NOT NULL,
    CONSTRAINT gift_batches_pkey PRIMARY KEY (id)
);

-- Refresh token của trang quản trị (docs/rules/admin.md#đăng-nhập): access token là JWT 15 phút, refresh token ngẫu nhiên
-- nằm trong cookie HttpOnly, ở đây chỉ giữ băm sha256. Mỗi lần làm mới thì đổi token mới cùng `family` (một lần đăng
-- nhập); token đã dùng mà bị dùng lại sau thời gian ân hạn thì xoá cả family (token bị lộ).
CREATE TABLE admin_refresh_tokens (
    id BIGSERIAL,
    account_id bigint NOT NULL,
    family text NOT NULL,
    token_hash text NOT NULL,
    created_at bigint NOT NULL,
    expires_at bigint NOT NULL,
    used_at bigint,
    CONSTRAINT admin_refresh_tokens_pkey PRIMARY KEY (id),
    CONSTRAINT admin_refresh_tokens_token_hash_key UNIQUE (token_hash),
    CONSTRAINT admin_refresh_tokens_account_id_fkey FOREIGN KEY (account_id) REFERENCES admin_accounts(id) ON DELETE CASCADE
);
CREATE INDEX admin_refresh_tokens_account ON admin_refresh_tokens USING btree (account_id);
CREATE INDEX admin_refresh_tokens_family ON admin_refresh_tokens USING btree (family);

-- Số người online, mẫu mỗi 5 phút (at = ms Unix); giữ 90 ngày.
CREATE TABLE online_samples (
    at bigint NOT NULL,
    online integer NOT NULL,
    CONSTRAINT online_samples_online_check CHECK ((online >= 0)),
    CONSTRAINT online_samples_pkey PRIMARY KEY (at)
);

-- Số liệu vận hành (docs/rules/admin.md#số-liệu-vận-hành).
-- player_days: mỗi tài khoản một dòng mỗi ngày (giờ Việt Nam) có đăng ký (signup) hay vào game (active).
CREATE TABLE player_days (
    day date NOT NULL,
    username text NOT NULL,
    signup boolean DEFAULT false NOT NULL,
    active boolean DEFAULT false NOT NULL,
    CONSTRAINT player_days_pkey PRIMARY KEY (day, username),
    CONSTRAINT player_days_username_fkey FOREIGN KEY (username) REFERENCES accounts(username) ON DELETE CASCADE
);
CREATE INDEX player_days_signup ON player_days USING btree (day) WHERE signup;

-- Chặn chat và báo cáo người chơi khác (src/social.rs, docs/rules/social.md). Chặn chỉ là danh sách: client tự ẩn tin
-- của người bị chặn (như game gốc, MN2). Xoá nhân vật thì xoá cả hai chiều.
CREATE TABLE chat_blocks (
    owner_id bigint NOT NULL,
    blocked_id bigint NOT NULL,
    created_at bigint NOT NULL,
    CONSTRAINT chat_blocks_check CHECK ((owner_id <> blocked_id)),
    CONSTRAINT chat_blocks_pkey PRIMARY KEY (owner_id, blocked_id),
    CONSTRAINT chat_blocks_blocked_id_fkey FOREIGN KEY (blocked_id) REFERENCES characters(id) ON DELETE CASCADE,
    CONSTRAINT chat_blocks_owner_id_fkey FOREIGN KEY (owner_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Một dòng cho mỗi cặp người báo, người bị báo: báo lại thì đổi lý do và giờ, tăng `times`.
-- reason: 0 Khác, 1 Spam, 2 Xúc phạm, 3 Lừa đảo (mã của game gốc, c2s/1285).
CREATE TABLE reports (
    reporter_id bigint NOT NULL,
    target_id bigint NOT NULL,
    reason smallint NOT NULL,
    times integer DEFAULT 1 NOT NULL,
    created_at bigint NOT NULL,
    updated_at bigint NOT NULL,
    CONSTRAINT reports_check CHECK ((reporter_id <> target_id)),
    CONSTRAINT reports_reason_check CHECK (((reason >= 0) AND (reason <= 3))),
    CONSTRAINT reports_pkey PRIMARY KEY (reporter_id, target_id),
    CONSTRAINT reports_reporter_id_fkey FOREIGN KEY (reporter_id) REFERENCES characters(id) ON DELETE CASCADE,
    CONSTRAINT reports_target_id_fkey FOREIGN KEY (target_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX reports_updated_at ON reports USING btree (updated_at DESC);

-- Mỗi việc ở Pháp sư, đập trứng / mở rương, Chế tạo, Lật hình là một dòng.
CREATE TABLE action_log (
    id BIGSERIAL,
    at bigint NOT NULL,
    character_id bigint NOT NULL,
    kind text NOT NULL,
    result text NOT NULL,
    item_id integer NOT NULL,
    slot smallint,
    quality smallint NOT NULL,
    element_before smallint NOT NULL,
    element_after smallint NOT NULL,
    plus_before smallint NOT NULL,
    plus_after smallint NOT NULL,
    rate smallint,
    roll smallint,
    xu bigint NOT NULL,
    xu_khoa bigint NOT NULL,
    kim bigint NOT NULL,
    materials jsonb NOT NULL,
    received jsonb NOT NULL,
    recipe integer,
    item_roll bigint DEFAULT 0 NOT NULL,
    item_locked boolean DEFAULT true NOT NULL,
    item_term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT action_log_pkey PRIMARY KEY (id)
);
CREATE INDEX action_log_at ON action_log USING btree (at);
CREATE INDEX action_log_character ON action_log USING btree (character_id, at DESC);
CREATE INDEX action_log_kind ON action_log USING btree (kind, at DESC);

-- Nhật ký nhân vật: lên cấp, EXP ngoài trận, nhiệm vụ, điểm tiềm năng, kỹ năng, Tẩy điểm.
CREATE TABLE journal_log (
    id BIGSERIAL,
    at bigint NOT NULL,
    character_id bigint NOT NULL,
    kind text NOT NULL,
    source text NOT NULL,
    detail jsonb NOT NULL,
    CONSTRAINT journal_log_pkey PRIMARY KEY (id)
);
CREATE INDEX journal_log_at ON journal_log USING btree (at);
CREATE INDEX journal_log_character ON journal_log USING btree (character_id, at DESC);
CREATE INDEX journal_log_kind_at ON journal_log USING btree (kind, at);

-- Mỗi lần đăng nhập tới bước kiểm tài khoản (và Hello bị từ chối vì giao thức). Không có mật khẩu, token.
CREATE TABLE login_log (
    id BIGSERIAL,
    at bigint NOT NULL,
    username text NOT NULL,
    channel text NOT NULL,
    result text NOT NULL,
    ip text NOT NULL,
    protocol smallint,
    session bigint,
    character_id bigint,
    character_name text,
    entered_at bigint,
    ended_at bigint,
    end_reason text,
    end_note text,
    platform smallint,
    device_model text,
    device_os text,
    device_id text,
    CONSTRAINT login_log_pkey PRIMARY KEY (id)
);
CREATE INDEX login_log_at ON login_log USING btree (at);
CREATE INDEX login_log_device ON login_log USING btree (device_id, at DESC) WHERE (device_id IS NOT NULL);
CREATE INDEX login_log_ip ON login_log USING btree (ip, at DESC);
CREATE INDEX login_log_session ON login_log USING btree (session) WHERE (session IS NOT NULL);
CREATE INDEX login_log_username ON login_log USING btree (username, at DESC);

-- Thông báo hẹn giờ của trang quản trị (docs/rules/admin.md#thông-báo-hẹn-giờ). Server xem mỗi 10 giây, gửi ở kênh chat
-- Hệ Thống (s2c Chat kênh 2). last_slot là mốc lịch đã gửi: giữ mốc (UPDATE … WHERE last_slot < mốc) rồi mới gửi, nên
-- khởi động lại hay chạy hai server không gửi một mốc hai lần. Giờ là ms Unix.
CREATE TABLE announcements (
    id BIGSERIAL,
    text text NOT NULL,
    start_at bigint NOT NULL,
    end_at bigint,
    repeat_kind smallint NOT NULL,
    repeat_value integer DEFAULT 0 NOT NULL,
    mail_title text,
    enabled boolean DEFAULT true NOT NULL,
    last_slot bigint,
    sent_at bigint,
    sent_count integer DEFAULT 0 NOT NULL,
    mailed_at bigint,
    created_by text NOT NULL,
    created_at bigint NOT NULL,
    updated_by text NOT NULL,
    updated_at bigint NOT NULL,
    CONSTRAINT announcements_repeat_kind_check CHECK (((repeat_kind >= 0) AND (repeat_kind <= 2))),
    CONSTRAINT announcements_pkey PRIMARY KEY (id)
);

-- Cảnh báo bất thường: mỗi (luật, nhân vật) một cảnh báo đang mở, lần quét sau cập nhật.
CREATE TABLE alerts (
    id BIGSERIAL,
    rule text NOT NULL,
    character_id bigint NOT NULL,
    severity smallint NOT NULL,
    status text NOT NULL,
    evidence jsonb NOT NULL,
    first_seen bigint NOT NULL,
    last_seen bigint NOT NULL,
    hits integer DEFAULT 1 NOT NULL,
    note text DEFAULT ''::text NOT NULL,
    updated_by text,
    updated_at bigint,
    CONSTRAINT alerts_pkey PRIMARY KEY (id)
);
CREATE INDEX alerts_last_seen ON alerts USING btree (last_seen);
CREATE INDEX alerts_rule_character ON alerts USING btree (rule, character_id, id DESC);
CREATE INDEX alerts_status ON alerts USING btree (status, last_seen DESC);

-- Mỗi dòng lịch sử hoàn được một lần (khoá chính); thư hoàn có khoá chống trùng restore:<source>:<row_id>.
CREATE TABLE restores (
    source text NOT NULL,
    row_id bigint NOT NULL,
    character_id bigint NOT NULL,
    at bigint NOT NULL,
    actor text NOT NULL,
    reason text NOT NULL,
    mail_id bigint,
    sent jsonb NOT NULL,
    CONSTRAINT restores_pkey PRIMARY KEY (source, row_id)
);
CREATE INDEX restores_character ON restores USING btree (character_id, at DESC);

-- Đấu Trường xếp hạng (game-server/docs/rules/arena.md#đấu-trường-xếp-hạng): điểm tuần của từng nhân vật, một dòng mỗi
-- nhân vật (tuần đang tính; tuần mới hay lên bậc thì server ghi đè bằng dòng mới). Tuần, ngày tính theo giờ Việt Nam
-- (game_core::arena::ranked::week_of, vn_day).
CREATE TABLE arena_standings (
    character_id bigint NOT NULL,
    week bigint NOT NULL,
    bracket smallint NOT NULL,
    points integer NOT NULL,
    best integer NOT NULL,
    best_at bigint NOT NULL,
    day bigint NOT NULL,
    matches_day integer NOT NULL,
    matches_week integer NOT NULL,
    opponents bigint[] DEFAULT '{}'::bigint[] NOT NULL,
    CONSTRAINT arena_standings_pkey PRIMARY KEY (character_id),
    CONSTRAINT arena_standings_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX arena_standings_board ON arena_standings USING btree (week, bracket);

-- Mỗi nhân vật ở nhiều nhất một sứ quân; xoá nhân vật thì bỏ thành viên.
CREATE TABLE clan_members (
    character_id bigint NOT NULL,
    clan_id integer NOT NULL,
    CONSTRAINT clan_members_pkey PRIMARY KEY (character_id),
    CONSTRAINT clan_members_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX clan_members_clan ON clan_members USING btree (clan_id);

-- Rời sứ quân: chờ tới `until_ms` mới vào được sứ quân khác.
CREATE TABLE clan_waits (
    character_id bigint NOT NULL,
    until_ms bigint NOT NULL,
    CONSTRAINT clan_waits_pkey PRIMARY KEY (character_id),
    CONSTRAINT clan_waits_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Sứ quân (game-server/docs/rules/clan.md).
-- Cả sứ quân (thành viên, đơn xin, nhật ký, số tuần) là một tài liệu JSON (`game_core::clan::Clan`); server giữ mọi sứ
-- quân trong bộ nhớ và ghi đè cả tài liệu sau mỗi lệnh. `clan_members` giữ luật "mỗi nhân vật một sứ quân" trong database
-- và bỏ thành viên khi nhân vật bị xoá.
CREATE TABLE clans (
    id integer NOT NULL,
    name_key text NOT NULL,
    data jsonb NOT NULL,
    updated_at bigint NOT NULL,
    CONSTRAINT clans_name_key_key UNIQUE (name_key),
    CONSTRAINT clans_pkey PRIMARY KEY (id)
);

-- Thưởng tuần Đấu Trường xếp hạng (game-server/docs/rules/arena.md#thưởng-tuần): tuần đã trả xong thư thưởng tuần. Trả bù lúc
-- server lên lại không tính lại tuần đã trả (dòng điểm có thể đã sang tuần mới, hạng tính lại sẽ khác); khoá thư
-- arena:weekly:<tuần> vẫn chặn trùng từng người.
CREATE TABLE arena_weeks_paid (
    week bigint NOT NULL,
    paid_at bigint NOT NULL,
    CONSTRAINT arena_weeks_paid_pkey PRIMARY KEY (week)
);

-- Ủng hộ trên trang web (docs/rules/donate.md): mỗi giao dịch ngân hàng báo về một dòng, mã giao dịch không trùng (báo
-- lại cùng giao dịch không ghi hai lần). Quà gửi bằng thư có khoá chống trùng `donate:<tx_id>`.
CREATE TABLE donations (
    id BIGSERIAL,
    tx_id text NOT NULL,
    description text DEFAULT ''::text NOT NULL,
    amount bigint NOT NULL,
    incoming boolean NOT NULL,
    status text NOT NULL,
    username text,
    character_id bigint,
    kim bigint DEFAULT 0 NOT NULL,
    bonus_percent integer DEFAULT 0 NOT NULL,
    note text,
    actor text,
    created_at bigint NOT NULL,
    updated_at bigint NOT NULL,
    promo text,
    CONSTRAINT donations_amount_check CHECK ((amount >= 0)),
    CONSTRAINT donations_kim_check CHECK ((kim >= 0)),
    CONSTRAINT donations_pkey PRIMARY KEY (id),
    CONSTRAINT donations_tx_id_key UNIQUE (tx_id)
);
CREATE INDEX donations_created ON donations USING btree (created_at DESC, id DESC);
CREATE INDEX donations_status ON donations USING btree (status);
CREATE INDEX donations_username ON donations USING btree (username, created_at DESC);

-- Mọi dòng của bảng (người gây sát thương > 0), hạng trong bậc. Tên và cấp như lúc vào đánh.
CREATE TABLE boss_session_rows (
    session_id bigint NOT NULL,
    tier smallint NOT NULL,
    rank integer NOT NULL,
    character_id bigint NOT NULL,
    name text NOT NULL,
    level integer NOT NULL,
    damage bigint NOT NULL,
    reached boolean NOT NULL,
    CONSTRAINT boss_session_rows_pkey PRIMARY KEY (session_id, tier, rank)
);

-- Mỗi bậc (khung cấp) của phiên, như cấu hình lúc phiên hết.
CREATE TABLE boss_session_tiers (
    session_id bigint NOT NULL,
    tier smallint NOT NULL,
    min_level integer NOT NULL,
    max_level integer NOT NULL,
    threshold bigint NOT NULL,
    count integer NOT NULL,
    CONSTRAINT boss_session_tiers_pkey PRIMARY KEY (session_id, tier)
);

-- Lịch sử phiên boss thế giới (docs/rules/boss.md#lịch-sử-phiên; khác game gốc, chủ game chọn 08/12): mỗi phiên hết (bị
-- tiêu diệt hay tẩu thoát) ghi cả bảng, mọi bậc, mọi dòng, giữ mãi. Server ghi sau khi phiên hết, ngoài khoá boss; phiên
-- còn mở lúc server dừng thì mất. Giờ là ms Unix.
CREATE TABLE boss_sessions (
    id BIGSERIAL,
    spawn integer NOT NULL,
    session integer NOT NULL,
    started_at bigint NOT NULL,
    ended_at bigint NOT NULL,
    outcome smallint NOT NULL,
    hp bigint NOT NULL,
    max_hp bigint NOT NULL,
    participants integer NOT NULL,
    killer_id bigint,
    killer_name text,
    killer_tier smallint,
    killer_damage bigint,
    CONSTRAINT boss_sessions_outcome_check CHECK ((outcome = ANY (ARRAY[1, 2]))),
    CONSTRAINT boss_sessions_pkey PRIMARY KEY (id),
    CONSTRAINT boss_sessions_spawn_started_at_key UNIQUE (spawn, started_at)
);
CREATE INDEX boss_sessions_spawn_started ON boss_sessions USING btree (spawn, started_at DESC, id DESC);
CREATE INDEX boss_sessions_started ON boss_sessions USING btree (started_at DESC, id DESC);

-- Sổ danh hiệu của nhân vật (docs/rules/arena.md#danh-hiệu, giao thức 14): mỗi danh hiệu đang có một dòng, kể cả danh hiệu
-- đang đeo. `characters.title` vẫn là danh hiệu đang đeo (0 = không đeo) và `characters.title_until` là bản chép hạn của
-- dòng đang đeo, để dáng nhân vật và CharacterInfo không phải đọc bảng này.
CREATE TABLE character_titles (
    character_id bigint NOT NULL,
    title integer NOT NULL,
    until_ms bigint NOT NULL,
    CONSTRAINT character_titles_title_check CHECK ((title > 0)),
    CONSTRAINT character_titles_pkey PRIMARY KEY (character_id, title),
    CONSTRAINT character_titles_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Dòng này cũng là khoá của tài khoản lúc đổi thưởng (SELECT … FOR UPDATE sau khi đã khoá dòng nhân vật).
CREATE TABLE gold_bar_accounts (
    username text NOT NULL,
    first_day date,
    CONSTRAINT gold_bar_accounts_pkey PRIMARY KEY (username),
    CONSTRAINT gold_bar_accounts_username_fkey FOREIGN KEY (username) REFERENCES accounts(username) ON DELETE CASCADE
);

-- Lịch sử đổi thưởng thanh vàng (docs/rules/gold-bar.md).
CREATE TABLE gold_bar_log (
    id BIGSERIAL,
    at bigint NOT NULL,
    username text NOT NULL,
    character_id bigint NOT NULL,
    period_start date NOT NULL,
    tier smallint NOT NULL,
    currency smallint NOT NULL,
    amount bigint NOT NULL,
    cap bigint NOT NULL,
    bar_before bigint NOT NULL,
    bar_after bigint NOT NULL,
    CONSTRAINT gold_bar_log_currency_check CHECK ((currency = ANY (ARRAY[0, 1, 2]))),
    CONSTRAINT gold_bar_log_tier_check CHECK ((tier = ANY (ARRAY[1, 2]))),
    CONSTRAINT gold_bar_log_pkey PRIMARY KEY (id)
);
CREATE INDEX gold_bar_log_at ON gold_bar_log USING btree (at DESC, id DESC);
CREATE INDEX gold_bar_log_character ON gold_bar_log USING btree (character_id, at DESC);
CREATE INDEX gold_bar_log_username ON gold_bar_log USING btree (username, at DESC);

-- Kiểm tra thiết bị (docs/rules/device.md, crates/core/src/device/): bản báo cáo mới nhất client gửi (DeviceReport) của
-- mỗi nhân vật. Cảnh báo device_tamper, device_rooted nằm trong bảng alerts như các luật khác.
CREATE TABLE device_reports (
    character_id bigint NOT NULL,
    platform smallint NOT NULL,
    flags integer NOT NULL,
    checked integer NOT NULL,
    app_version text NOT NULL,
    model text NOT NULL,
    os text DEFAULT ''::text NOT NULL,
    device_id text DEFAULT ''::text NOT NULL,
    evidence text[] DEFAULT '{}'::text[] NOT NULL,
    first_at bigint NOT NULL,
    at bigint NOT NULL,
    reports integer DEFAULT 1 NOT NULL,
    CONSTRAINT device_reports_pkey PRIMARY KEY (character_id),
    CONSTRAINT device_reports_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX device_reports_device ON device_reports USING btree (device_id) WHERE (device_id <> ''::text);

-- Khoá webhook SieuThiCode đặt trên trang quản trị (docs/rules/donate.md#webhook): một dòng. Chỉ giữ SHA-256 của khoá,
-- không giữ khoá gốc; hint là 4 ký tự cuối để người vận hành nhận ra khoá nào đang dùng. Không có dòng: dùng biến môi
-- trường GAME_PUBLIC_DONATE_SECRET nếu có.
CREATE TABLE donate_webhook_key (
    id smallint NOT NULL,
    hash bytea NOT NULL,
    hint text NOT NULL,
    updated_at bigint NOT NULL,
    updated_by text NOT NULL,
    CONSTRAINT donate_webhook_key_id_check CHECK ((id = 1)),
    CONSTRAINT donate_webhook_key_pkey PRIMARY KEY (id)
);

-- Gửi email qua Resend (docs/rules/recover.md): cấu hình đặt trên trang quản trị, một dòng. Khác khoá webhook ủng hộ,
-- key Resend phải giữ nguyên văn vì server dùng nó để gọi Resend; trang quản trị chỉ hiện vài ký tự cuối.
-- Không có dòng: chưa cấu hình, quên mật khẩu tắt.
CREATE TABLE email_settings (
    id smallint NOT NULL,
    enabled boolean NOT NULL,
    api_key text NOT NULL,
    sender text NOT NULL,
    updated_at bigint NOT NULL,
    updated_by text NOT NULL,
    CONSTRAINT email_settings_id_check CHECK ((id = 1)),
    CONSTRAINT email_settings_pkey PRIMARY KEY (id)
);

-- Quà mốc tích luỹ đã gửi: một dòng mỗi tài khoản, kỳ (`all`, `w2026-12-07`, `m2026-12`), mốc. Thư quà có khoá chống trùng
-- `donate_ms:<kỳ>:<mốc>` theo nhân vật; bảng này để trang quản trị xem.
CREATE TABLE donate_milestones (
    id BIGSERIAL,
    username text NOT NULL,
    character_id bigint NOT NULL,
    period text NOT NULL,
    amount bigint NOT NULL,
    kim bigint DEFAULT 0 NOT NULL,
    items text DEFAULT '[]'::text NOT NULL,
    tx_id text NOT NULL,
    created_at bigint NOT NULL,
    CONSTRAINT donate_milestones_amount_check CHECK ((amount > 0)),
    CONSTRAINT donate_milestones_kim_check CHECK ((kim >= 0)),
    CONSTRAINT donate_milestones_pkey PRIMARY KEY (id),
    CONSTRAINT donate_milestones_username_period_amount_key UNIQUE (username, period, amount)
);
CREATE INDEX donate_milestones_created ON donate_milestones USING btree (created_at DESC, id DESC);

-- Luật đặt trên trang quản trị, một dòng; không có dòng: mặc định của core::verify::VerifyRules (tắt).
CREATE TABLE email_verify_settings (
    id smallint NOT NULL,
    rules jsonb NOT NULL,
    updated_at bigint NOT NULL,
    updated_by text NOT NULL,
    CONSTRAINT email_verify_settings_id_check CHECK ((id = 1)),
    CONSTRAINT email_verify_settings_pkey PRIMARY KEY (id)
);

-- Kho đồ (docs/rules/stash.md): như bag_items (một dòng mỗi ô có đồ, giữ đủ thuộc tính của món), 30 ô mỗi nhân vật.
CREATE TABLE stash_items (
    character_id bigint NOT NULL,
    slot smallint NOT NULL,
    item_id integer NOT NULL,
    qty integer NOT NULL,
    durability integer NOT NULL,
    locked boolean DEFAULT false NOT NULL,
    plus smallint DEFAULT 0 NOT NULL,
    element smallint DEFAULT 0 NOT NULL,
    quality smallint DEFAULT 0 NOT NULL,
    roll bigint DEFAULT 0 NOT NULL,
    term bigint DEFAULT 0 NOT NULL,
    CONSTRAINT stash_items_durability_check CHECK ((durability >= 0)),
    CONSTRAINT stash_items_qty_check CHECK ((qty > 0)),
    CONSTRAINT stash_items_roll_check CHECK ((roll >= 0)),
    CONSTRAINT stash_items_slot_check CHECK (((slot >= 0) AND (slot < 90))),
    CONSTRAINT stash_items_term_check CHECK ((term >= '-1'::integer)),
    CONSTRAINT stash_items_pkey PRIMARY KEY (character_id, slot),
    CONSTRAINT stash_items_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Phần thưởng của Khiêu chiến tự do (docs/rules/arena.md#phần-thưởng-khiêu-chiến): mỗi trận một dòng, giữ mãi. Tiền của hai bên
-- đã trừ khỏi ví khi có dòng status 0 (đang đánh); 1 đã trả người thắng (winner_id), 2 đã hoàn cả hai.
CREATE TABLE duel_prizes (
    id BIGSERIAL,
    a_id bigint NOT NULL,
    b_id bigint NOT NULL,
    currency smallint NOT NULL,
    stake bigint NOT NULL,
    fee_percent smallint NOT NULL,
    status smallint DEFAULT 0 NOT NULL,
    winner_id bigint,
    created_at bigint NOT NULL,
    closed_at bigint,
    CONSTRAINT duel_prizes_currency_check CHECK ((currency = ANY (ARRAY[0, 2]))),
    CONSTRAINT duel_prizes_fee_percent_check CHECK (((fee_percent >= 0) AND (fee_percent <= 100))),
    CONSTRAINT duel_prizes_stake_check CHECK ((stake > 0)),
    CONSTRAINT duel_prizes_status_check CHECK ((status = ANY (ARRAY[0, 1, 2]))),
    CONSTRAINT duel_prizes_pkey PRIMARY KEY (id)
);
CREATE INDEX duel_prizes_a ON duel_prizes USING btree (a_id, created_at);
CREATE INDEX duel_prizes_b ON duel_prizes USING btree (b_id, created_at);
CREATE INDEX duel_prizes_open ON duel_prizes USING btree (id) WHERE (status = 0);

-- Mã giới thiệu của từng nhân vật: chữ ngẫu nhiên, tạo lần đầu xem tab Giới thiệu, không đổi.
CREATE TABLE referral_codes (
    character_id bigint NOT NULL,
    code text NOT NULL,
    CONSTRAINT referral_codes_code_check CHECK ((code ~ '^[A-Z]{6}$'::text)),
    CONSTRAINT referral_codes_code_key UNIQUE (code),
    CONSTRAINT referral_codes_pkey PRIMARY KEY (character_id),
    CONSTRAINT referral_codes_character_id_fkey FOREIGN KEY (character_id) REFERENCES characters(id) ON DELETE CASCADE
);

-- Thưởng của từng lần ủng hộ: ghi trước khi gửi thư, nên gửi lại một giao dịch dùng đúng số đã tính. Không khoá ngoại: xoá
-- nhân vật thì vẫn còn lịch sử.
CREATE TABLE referral_grants (
    tx_id text NOT NULL,
    seq BIGSERIAL,
    inviter_id bigint NOT NULL,
    invitee_id bigint NOT NULL,
    amount bigint NOT NULL,
    inviter_kim bigint NOT NULL,
    invitee_kim bigint NOT NULL,
    inviter_rest smallint NOT NULL,
    invitee_rest smallint NOT NULL,
    inviter_credited boolean DEFAULT false NOT NULL,
    invitee_credited boolean DEFAULT false NOT NULL,
    created_at bigint NOT NULL,
    CONSTRAINT referral_grants_amount_check CHECK ((amount > 0)),
    CONSTRAINT referral_grants_invitee_kim_check CHECK ((invitee_kim >= 0)),
    CONSTRAINT referral_grants_invitee_rest_check CHECK (((invitee_rest >= 0) AND (invitee_rest <= 99))),
    CONSTRAINT referral_grants_inviter_kim_check CHECK ((inviter_kim >= 0)),
    CONSTRAINT referral_grants_inviter_rest_check CHECK (((inviter_rest >= 0) AND (inviter_rest <= 99))),
    CONSTRAINT referral_grants_pkey PRIMARY KEY (tx_id)
);
CREATE INDEX referral_grants_pair ON referral_grants USING btree (inviter_id, invitee_id);

-- Mã giới thiệu (docs/rules/referral.md): mỗi nhân vật nhập mã của một người, một lần.
CREATE TABLE referrals (
    invitee_id bigint NOT NULL,
    inviter_id bigint NOT NULL,
    created_at bigint NOT NULL,
    CONSTRAINT referrals_check CHECK ((invitee_id <> inviter_id)),
    CONSTRAINT referrals_pkey PRIMARY KEY (invitee_id),
    CONSTRAINT referrals_invitee_id_fkey FOREIGN KEY (invitee_id) REFERENCES characters(id) ON DELETE CASCADE,
    CONSTRAINT referrals_inviter_id_fkey FOREIGN KEY (inviter_id) REFERENCES characters(id) ON DELETE CASCADE
);
CREATE INDEX referrals_inviter ON referrals USING btree (inviter_id, created_at DESC);

-- Tranh Bá Sứ Quân: điểm của từng sứ quân theo tuần.
CREATE TABLE clan_war_clans (
    week bigint NOT NULL,
    clan_id bigint NOT NULL,
    name text NOT NULL,
    flag smallint DEFAULT 0 NOT NULL,
    damage bigint DEFAULT 0 NOT NULL,
    damage_at bigint DEFAULT 0 NOT NULL,
    points bigint DEFAULT 0 NOT NULL,
    points_at bigint DEFAULT 0 NOT NULL,
    eligible jsonb DEFAULT '[]'::jsonb NOT NULL,
    CONSTRAINT clan_war_clans_damage_check CHECK ((damage >= 0)),
    CONSTRAINT clan_war_clans_points_check CHECK ((points >= 0)),
    CONSTRAINT clan_war_clans_pkey PRIMARY KEY (week, clan_id)
);

-- Thư quà đã gửi (thư có khoá `clan-war:{tuần}:{bảng}:{nhân vật}`, như khoá chính nên gửi lại không thành hai thư).
CREATE TABLE clan_war_mails (
    week bigint NOT NULL,
    board smallint NOT NULL,
    character_id bigint NOT NULL,
    rank integer NOT NULL,
    clan_id bigint NOT NULL,
    clan_name text NOT NULL,
    name text NOT NULL,
    sent_at bigint NOT NULL,
    CONSTRAINT clan_war_mails_board_check CHECK ((board = ANY (ARRAY[0, 1]))),
    CONSTRAINT clan_war_mails_pkey PRIMARY KEY (week, board, character_id)
);

-- Tranh Bá Sứ Quân (docs/rules/clan.md#tranh-bá-sứ-quân): điểm, sát thương, chuỗi Liên Trảm của từng người và từng sứ quân
-- theo tuần (ghi sau mỗi trận Tàn Sát và mỗi vài giây khi đánh boss, nên server khởi động lại giữa buổi không mất gì), kết
-- quả đã chốt và thư quà đã gửi. Không khoá ngoại: xoá nhân vật, giải tán sứ quân thì vẫn còn lịch sử.
CREATE TABLE clan_war_people (
    week bigint NOT NULL,
    character_id bigint NOT NULL,
    clan_id bigint NOT NULL,
    name text NOT NULL,
    points bigint DEFAULT 0 NOT NULL,
    damage bigint DEFAULT 0 NOT NULL,
    streak integer DEFAULT 0 NOT NULL,
    best_streak integer DEFAULT 0 NOT NULL,
    wins integer DEFAULT 0 NOT NULL,
    losses integer DEFAULT 0 NOT NULL,
    beaten jsonb DEFAULT '{}'::jsonb NOT NULL,
    zone smallint,
    CONSTRAINT clan_war_people_best_streak_check CHECK ((best_streak >= 0)),
    CONSTRAINT clan_war_people_damage_check CHECK ((damage >= 0)),
    CONSTRAINT clan_war_people_losses_check CHECK ((losses >= 0)),
    CONSTRAINT clan_war_people_points_check CHECK ((points >= 0)),
    CONSTRAINT clan_war_people_streak_check CHECK ((streak >= 0)),
    CONSTRAINT clan_war_people_wins_check CHECK ((wins >= 0)),
    CONSTRAINT clan_war_people_pkey PRIMARY KEY (week, character_id)
);

-- Kết quả đã chốt: hai bảng [{rank, clan, name, flag, value, at}]; `pending` là các thư quà chụp lúc chốt (người nhận,
-- hạng); `mailed` khi đã gửi xong.
CREATE TABLE clan_war_results (
    week bigint NOT NULL,
    settled_at bigint NOT NULL,
    boss jsonb NOT NULL,
    pk jsonb NOT NULL,
    mailed boolean DEFAULT false NOT NULL,
    pending jsonb DEFAULT '[]'::jsonb NOT NULL,
    CONSTRAINT clan_war_results_pkey PRIMARY KEY (week)
);

-- Luật, một dòng; không có dòng: mặc định của core::register_guard::GuardRules (captcha tắt).
CREATE TABLE register_guard_settings (
    id smallint NOT NULL,
    rules jsonb NOT NULL,
    updated_at bigint NOT NULL,
    updated_by text NOT NULL,
    CONSTRAINT register_guard_settings_id_check CHECK ((id = 1)),
    CONSTRAINT register_guard_settings_pkey PRIMARY KEY (id)
);

-- Mỗi lần lập nick thành công (trong game hay trên web). Giữ 7 ngày (dọn lúc ghi).
CREATE TABLE signup_log (
    at bigint NOT NULL,
    ip text NOT NULL,
    subnet text NOT NULL
);
CREATE INDEX signup_log_at ON signup_log USING btree (at);
CREATE INDEX signup_log_ip ON signup_log USING btree (ip, at);
CREATE INDEX signup_log_subnet ON signup_log USING btree (subnet, at);

-- Ghi nhớ máy (docs/rules/remember.md) [project đặt]: sau lần đăng nhập đúng mật khẩu, bản game xin một mã ngẫu nhiên riêng
-- của máy rồi đăng nhập lại (tự nối lại, Ghi nhớ đăng nhập) bằng mã đó thay cho mật khẩu. Server chỉ giữ SHA-256 của mã,
-- nên lộ bảng này không đăng nhập được.
CREATE TABLE login_tokens (
    token_hash bytea NOT NULL,
    username text NOT NULL,
    device_id text DEFAULT ''::text NOT NULL,
    created_at bigint NOT NULL,
    last_used_at bigint NOT NULL,
    expires_at bigint NOT NULL,
    CONSTRAINT login_tokens_pkey PRIMARY KEY (token_hash),
    CONSTRAINT login_tokens_username_fkey FOREIGN KEY (username) REFERENCES accounts(username) ON DELETE CASCADE
);
CREATE INDEX login_tokens_username ON login_tokens USING btree (username);

-- Dãy số riêng và khoá ngoại trỏ tới bảng tạo sau.
CREATE SEQUENCE clan_id_seq AS integer START WITH 1 INCREMENT BY 1 NO MINVALUE NO MAXVALUE CACHE 1;
ALTER TABLE mail_items ADD CONSTRAINT mail_items_mail_id_fkey FOREIGN KEY (mail_id) REFERENCES mails(id) ON DELETE CASCADE;
ALTER TABLE sent_mail_items ADD CONSTRAINT sent_mail_items_mail_id_fkey FOREIGN KEY (mail_id) REFERENCES sent_mails(mail_id) ON DELETE CASCADE;
ALTER TABLE gift_batch_codes ADD CONSTRAINT gift_batch_codes_batch_id_fkey FOREIGN KEY (batch_id) REFERENCES gift_batches(id) ON DELETE CASCADE;
ALTER TABLE clan_members ADD CONSTRAINT clan_members_clan_id_fkey FOREIGN KEY (clan_id) REFERENCES clans(id) ON DELETE CASCADE;
ALTER TABLE boss_session_rows ADD CONSTRAINT boss_session_rows_session_id_fkey FOREIGN KEY (session_id) REFERENCES boss_sessions(id) ON DELETE CASCADE;
ALTER TABLE boss_session_tiers ADD CONSTRAINT boss_session_tiers_session_id_fkey FOREIGN KEY (session_id) REFERENCES boss_sessions(id) ON DELETE CASCADE;
