// Dữ liệu mẫu (`npm run sample`) của các khoá thêm 08/12 và `[gear.wing]`: chép JSON `GET /config/<khoá>` của
// world.toml lúc thêm.
import type { ItemGroup, WingRules } from '@/types'
import type { ActivityRules, ArenaRules, AutoRules, BattleRules, CampRules, CharacterRules, ClanRules, ElementDef, GoldBarRules, GroundRules, MobAiRules, RaidRules, SiegeRules, PinLockRules, WarRules } from '@/types/rules'

export const BATTLE_DEFAULT: BattleRules = {
  "crit_cap": 100,
  "crit_k": 100.0,
  "crit_mode": "flat",
  "crit_multiplier": 1.5,
  "defense_k": 200.0,
  "exp_bonus_levels": 8,
  "exp_gap_bonus": 0.025,
  "exp_gap_penalty": 0.01,
  "exp_per_drop": 2,
  "exp_per_star": 4,
  "level_gap": 0.0175,
  "lose_exp_mul": 0.615,
  "lose_exp_pow": 1.36,
  "lose_hp_percent": 100,
  "miss_scale": 130.0,
  "miss_mode": "logistic",
  "miss_k": 3.0,
  "miss_min": 0,
  "miss_max": 100,
  "mob_exp_mul": 1.113,
  "mob_exp_pow": 1.522,
  "mob_skill_chance": 0.5,
  "mob_skill_level": 1,
  "rage_full": 100,
  "skill_crit_multiplier": 1.5,
  "skill_crit_on_k": true,
  "skill_crit_rate": 0,
  "skill_miss_rate": 0,
  "revive_hp_percent": 30,
  "reward_max_gap": 20,
  "timed_blow_secs": [
    25,
    31
  ],
  "turn_secs": 30,
  "wear_hit_chance": 0.04,
  "wear_skill_chance": 0.1
}

export const CHARACTER_DEFAULT: CharacterRules = {
  "crit_base": 5.0,
  "crit_base_max": 30.0,
  "defense_per_agility": 0.5,
  "heart_per_vitality": 0.116667,
  "mp_max": 100,
  "peach_base": 4.133333,
  "peach_per_power": 0.032362,
  "points_per_level": 4,
  "skill_points_per_level": 1,
  "vitality_per_level": 1,
  "yin_per_sqrt_inner": 0.62
}

/** `[[element]]` như world.toml (khoá `elements`). */
export const ELEMENTS_DEFAULT: ElementDef[] = [
  { id: 1, name: 'Hỏa', start: [20, 10, 10, 10], attack_stat: 'power', attack_mul: 1.0, attack_power_mul: 0.0, attack_add: 0.0, hp_per_vitality: 6, accuracy_per_agility: 3.0, evasion_per_agility: 2.0, crit_agility_divisor: 8.0 },
  { id: 2, name: 'Lôi', start: [10, 10, 20, 10], attack_stat: 'agility', attack_mul: 0.8, attack_power_mul: 0.15625, attack_add: 0.0, hp_per_vitality: 4, accuracy_per_agility: 3.0, evasion_per_agility: 1.5, crit_agility_divisor: 8.0 },
  { id: 4, name: 'Thủy', start: [10, 20, 10, 10], attack_stat: 'inner', attack_mul: 1.3, attack_power_mul: 0.0, attack_add: 0.0, hp_per_vitality: 5, accuracy_per_agility: 2.0, evasion_per_agility: 3.0, crit_agility_divisor: 8.0 },
]

/** `[[item_group]]` mẫu (khoá `item_groups`, `GET /items/groups`); `bao_ruong` không bảng rơi mẫu nào trỏ tới. */
export const ITEM_GROUPS_DEFAULT: ItemGroup[] = [
  { key: 'nguyen_lieu_1', name: 'Nguyên liệu Bậc 1', items: [592, 598, 604, 610] },
  { key: 'nguyen_lieu_2', name: 'Nguyên liệu Bậc 2', items: [593, 599, 605, 611] },
  { key: 'nguyen_lieu_3', name: 'Nguyên liệu Bậc 3', items: [594, 600, 606, 612] },
  { key: 'linh_chau', name: 'Linh Châu', items: [18, 19, 20] },
  { key: 'trung_thu', name: 'Trứng thú', items: [10003, 10004] },
  { key: 'tien', name: 'Tiền', items: [41, 40] },
  { key: 'bao_ruong', name: 'Bảo rương', items: [720, 721, 722, 730, 642] },
]

export const AUTO_DEFAULT: AutoRules = {
  "free_minutes": 60,
  "level": 10,
  "unlimited": true
}

export const ACTIVITY_DEFAULT: ActivityRules = {
  "boss_level": 30,
  "boss_points": 3,
  "cost_percent": 110,
  "items": [
    {
      "item": 415,
      "qty": 5,
      "locked": true,
      "points": 50,
      "weekly": 1,
      "slots": 500
    }
  ],
  "label": "Điểm năng động",
  "need": 100,
  "npc": 102,
  "quest_max": 3,
  "quest_points": 5,
  "slots": 500,
  "win_points": 2,
  "win_steps": [
    10,
    20,
    30
  ],
  "xu_per_10_levels": 1000
}

export const ARENA_DEFAULT: ArenaRules = {
  "cooldown_secs": 30,
  "duel_level": 10,
  "enter_label": "Vào Đấu Trường",
  "enter_npc": 111,
  "enter_x": 392,
  "enter_y": 544,
  "first": {
    "cap": 80,
    "duel": "agility",
    "ranked": "agility"
  },
  "invite_secs": 20,
  "judge_npc": 168,
  "leave_label": "Rời Đấu Trường",
  "leave_map": 1,
  "leave_npc": 170,
  "leave_x": 1183,
  "leave_y": 704,
  "map": 29,
  "matches_label": "Danh sách trận đấu",
  "prize": {
    "enabled": false,
    "fee_percent": 10,
    "kim": true,
    "kim_max": 1000,
    "kim_min": 10,
    "per_day": 10,
    "xu": true,
    "xu_max": 1000000,
    "xu_min": 1000
  },
  "ranked": {
    "board_label": "Bảng xếp hạng",
    "daily_fame": 10,
    "daily_matches": 3,
    "daily_rewards": [
      {
        "items": [
          [
            716,
            3
          ]
        ],
        "xu_khoa": 800
      },
      {
        "items": [
          [
            716,
            3
          ]
        ],
        "xu_khoa": 1300
      },
      {
        "items": [
          [
            716,
            3
          ]
        ],
        "xu_khoa": 2000
      },
      {
        "items": [
          [
            716,
            3
          ]
        ],
        "xu_khoa": 2800
      }
    ],
    "days": [
      1,
      2,
      3,
      4,
      5,
      6
    ],
    "gap": 50,
    "gap_max": 1000,
    "gap_per_sec": 10,
    "k": 20,
    "leave_label": "Rời hàng chờ",
    "minutes": 45,
    "miss_limit": 3,
    "points_label": "Điểm của tôi",
    "requeue_secs": 5,
    "signup_label": "Báo danh",
    "start": "20:00",
    "start_points": 1000,
    "week_matches": 15,
    "week_opponents": 5,
    "weekly_rewards": [
      {
        "fame": 100,
        "items": [
          [
            [
              716,
              40
            ],
            [
              9,
              3
            ],
            [
              5,
              1
            ],
            [
              723,
              1
            ]
          ],
          [
            [
              716,
              40
            ],
            [
              9,
              3
            ],
            [
              10,
              3
            ],
            [
              5,
              1
            ],
            [
              723,
              1
            ]
          ],
          [
            [
              716,
              40
            ],
            [
              9,
              3
            ],
            [
              10,
              3
            ],
            [
              5,
              1
            ],
            [
              723,
              1
            ]
          ],
          [
            [
              716,
              40
            ],
            [
              9,
              3
            ],
            [
              10,
              3
            ],
            [
              5,
              1
            ],
            [
              723,
              1
            ]
          ]
        ],
        "to": 1,
        "xu": [
          30000,
          50000,
          80000,
          100000
        ]
      },
      {
        "fame": 60,
        "items": [
          [
            [
              716,
              30
            ],
            [
              9,
              2
            ],
            [
              724,
              1
            ]
          ],
          [
            [
              716,
              30
            ],
            [
              9,
              2
            ],
            [
              10,
              2
            ],
            [
              724,
              1
            ]
          ],
          [
            [
              716,
              30
            ],
            [
              9,
              2
            ],
            [
              10,
              2
            ],
            [
              724,
              1
            ]
          ],
          [
            [
              716,
              30
            ],
            [
              9,
              2
            ],
            [
              10,
              2
            ],
            [
              724,
              1
            ]
          ]
        ],
        "to": 2,
        "xu": [
          25000,
          40000,
          60000,
          80000
        ]
      },
      {
        "fame": 40,
        "items": [
          [
            [
              716,
              20
            ],
            [
              9,
              1
            ],
            [
              725,
              1
            ]
          ],
          [
            [
              716,
              20
            ],
            [
              9,
              1
            ],
            [
              10,
              1
            ],
            [
              725,
              1
            ]
          ],
          [
            [
              716,
              20
            ],
            [
              9,
              1
            ],
            [
              10,
              1
            ],
            [
              725,
              1
            ]
          ],
          [
            [
              716,
              20
            ],
            [
              9,
              1
            ],
            [
              10,
              1
            ],
            [
              725,
              1
            ]
          ]
        ],
        "to": 3,
        "xu": [
          20000,
          30000,
          50000,
          70000
        ]
      },
      {
        "fame": 30,
        "items": [
          [
            [
              716,
              15
            ],
            [
              737,
              1
            ]
          ],
          [
            [
              716,
              15
            ],
            [
              737,
              1
            ]
          ],
          [
            [
              716,
              15
            ],
            [
              737,
              1
            ]
          ],
          [
            [
              716,
              15
            ],
            [
              737,
              1
            ]
          ]
        ],
        "to": 5,
        "xu": [
          15000,
          25000,
          40000,
          60000
        ]
      },
      {
        "fame": 20,
        "items": [
          [
            [
              716,
              10
            ],
            [
              737,
              1
            ]
          ],
          [
            [
              716,
              10
            ],
            [
              737,
              1
            ]
          ],
          [
            [
              716,
              10
            ],
            [
              737,
              1
            ]
          ],
          [
            [
              716,
              10
            ],
            [
              737,
              1
            ]
          ]
        ],
        "to": 10,
        "xu": [
          10000,
          20000,
          30000,
          50000
        ]
      }
    ]
  },
  "reward_label": "Thưởng",
  "reward_text": "Thưởng ngày: đánh đủ 3 trận trong một phiên, hết phiên nhận qua thư:\n- Bậc 30-50: 800 Xu khóa, 3 Lệnh bài\n- Bậc 51-100: 1.300 Xu khóa, 3 Lệnh bài\n- Bậc 101-150: 2.000 Xu khóa, 3 Lệnh bài\n- Bậc 151+: 2.800 Xu khóa, 3 Lệnh bài\nMỗi ngày thêm 10 danh vọng.\n\nThưởng tuần: chốt sau phiên thứ Bảy, cần đủ 15 trận và gặp ít nhất 5 đối thủ khác nhau. Top 10 mỗi bậc nhận Xu theo hạng:\n- Bậc 30-50: hạng 1 30.000 Xu, hạng 2 25.000 Xu, hạng 3 20.000 Xu, hạng 4-5 15.000 Xu, hạng 6-10 10.000 Xu\n- Bậc 51-100: hạng 1 50.000 Xu, hạng 2 40.000 Xu, hạng 3 30.000 Xu, hạng 4-5 25.000 Xu, hạng 6-10 20.000 Xu\n- Bậc 101-150: hạng 1 80.000 Xu, hạng 2 60.000 Xu, hạng 3 50.000 Xu, hạng 4-5 40.000 Xu, hạng 6-10 30.000 Xu\n- Bậc 151+: hạng 1 100.000 Xu, hạng 2 80.000 Xu, hạng 3 70.000 Xu, hạng 4-5 60.000 Xu, hạng 6-10 50.000 Xu\nMọi bậc kèm Lệnh bài Lôi Đài và danh vọng:\n- Hạng 1: 40 Lệnh bài, 100 danh vọng\n- Hạng 2: 30 Lệnh bài, 60 danh vọng\n- Hạng 3: 20 Lệnh bài, 40 danh vọng\n- Hạng 4-5: 15 Lệnh bài, 30 danh vọng\n- Hạng 6-10: 10 Lệnh bài, 20 danh vọng\nHạng 1 đến 3 còn có Kim Thạch (từ bậc 51-100 thêm Huyết Thạch), hạng 1 thêm trứng, kèm thẻ danh hiệu Đấu trường 7 ngày.\nHạng k nhận Xu khi bậc có từ 2k người được xếp hạng, ít hơn thì nhận cùng số Xu khóa.\nLệnh bài đổi vật phẩm ở Thương nhân Lôi Đài.",
  "rules_label": "Luật",
  "rules_text": "Trong Đấu Trường, từ cấp 10, chạm vào người chơi khác để khiêu chiến tự do. Trận cho xem sẽ được báo khắp nơi và hiện ở \"Danh sách trận đấu\".\nĐấu trường mở lúc 20:00-20:45 các ngày có phiên. Từ cấp 30, gặp Lôi Đài Quan để báo danh.\nGhép với người cùng bậc cấp (30-50, 51-100, 101-150, 151+), điểm gần nhau. Bậc theo cấp hiện tại: lên bậc giữa tuần thì điểm và số trận tuần tính lại từ đầu ở bậc mới.\nMỗi tuần bắt đầu 1.000 điểm, thắng cộng, thua trừ. Không dùng bình trong trận.\nKhông sẵn sàng hoặc treo máy là thua và ra khỏi hàng. Kết thúc sớm: bên thắng không được điểm.\nĐánh đủ 3 trận một phiên nhận Xu khóa và Lệnh bài. Đủ 15 trận một tuần được xếp hạng, top 10 mỗi bậc nhận thưởng.\nCần gặp ít nhất 5 đối thủ khác nhau trong tuần. Hạng k nhận Xu khi bậc có từ 2*k người được xếp hạng (Ví dụ để hạng 10 được nhận Xu thì phải có 2*10 = 20 người tham gia), ít hơn thì nhận Xu khóa.",
  "titles": [
    {
      "days": 7,
      "item": 723,
      "title": 723
    },
    {
      "days": 7,
      "item": 724,
      "title": 724
    },
    {
      "days": 7,
      "item": 725,
      "title": 725
    },
    {
      "days": 30,
      "item": 726,
      "title": 726
    },
    {
      "days": 7,
      "item": 737,
      "title": 726
    }
  ]
}

export const CAMP_DEFAULT: CampRules = {
  "enter_label": "Vào doanh trại",
  "enter_npc": 111,
  "enter_x": 392,
  "enter_y": 544,
  "fixed_maps": [
    27,
    28
  ],
  "leave_label": "Rời doanh trại",
  "leave_map": 1,
  "leave_npc": 164,
  "leave_x": 1183,
  "leave_y": 704,
  "logistics_npc": 167,
  "map": 26,
  "stay_days": 3,
  "supplies_label": "Quân nhu",
  "supply": [
    {
      "clan_level": 1,
      "item": 10003,
      "price": 7,
      "row": 1,
      "week": 7
    },
    {
      "clan_level": 1,
      "item": 21,
      "price": 35,
      "row": 2,
      "week": 10
    },
    {
      "clan_level": 2,
      "item": 10004,
      "price": 29,
      "row": 3,
      "week": 3
    },
    {
      "clan_level": 3,
      "item": 16,
      "price": 110,
      "row": 4,
      "week": 3
    },
    {
      "clan_level": 5,
      "item": 5,
      "price": 77,
      "row": 5,
      "week": 1
    },
    {
      "clan_level": 8,
      "item": 6,
      "price": 230,
      "row": 6,
      "week": 1
    },
    {
      "clan_level": 9,
      "item": 12,
      "price": 550,
      "row": 7,
      "week": 1
    }
  ],
  "tactic": [
    {
      "bonus": [
        2,
        4,
        6,
        8,
        10
      ],
      "clan_level": 2,
      "costs": [
        50000,
        100000,
        200000,
        400000,
        800000
      ],
      "desc": "Tăng EXP nhận được khi đánh quái cho mọi thành viên.",
      "effect": "mob_exp",
      "effects": [
        "+2% EXP đánh quái",
        "+4% EXP đánh quái",
        "+6% EXP đánh quái",
        "+8% EXP đánh quái",
        "+10% EXP đánh quái"
      ],
      "id": 1,
      "name": "Luyện binh"
    },
    {
      "bonus": [
        2,
        4,
        6,
        8,
        10
      ],
      "clan_level": 3,
      "costs": [
        50000,
        100000,
        200000,
        400000,
        800000
      ],
      "desc": "Tăng sát thương và sinh lực khi đánh Tiễu phỉ, Phỉ tướng.",
      "effect": "raid_power",
      "effects": [
        "+2% sát thương, +2% sinh lực",
        "+4% sát thương, +4% sinh lực",
        "+6% sát thương, +6% sinh lực",
        "+8% sát thương, +8% sinh lực",
        "+10% sát thương, +10% sinh lực"
      ],
      "id": 2,
      "name": "Trận pháp"
    },
    {
      "bonus": [
        0,
        0,
        0,
        0,
        1
      ],
      "clan_level": 4,
      "costs": [
        50000,
        100000,
        200000,
        400000,
        800000
      ],
      "desc": "Thêm lượt Tiễu phỉ mỗi tuần khi đạt cấp tối đa.",
      "effect": "raid_turns",
      "effects": [
        "Chưa có tác dụng",
        "Chưa có tác dụng",
        "Chưa có tác dụng",
        "Chưa có tác dụng",
        "+1 lượt Tiễu phỉ mỗi tuần"
      ],
      "id": 3,
      "name": "Tiếp tế"
    },
    {
      "bonus": [
        1,
        2,
        3,
        4,
        5
      ],
      "clan_level": 5,
      "costs": [
        50000,
        100000,
        200000,
        400000,
        800000
      ],
      "desc": "Tăng Xu khóa nhặt được trên bản đồ cho mọi thành viên.",
      "effect": "map_xu_khoa",
      "effects": [
        "+1% Xu khóa nhặt trên bản đồ",
        "+2% Xu khóa nhặt trên bản đồ",
        "+3% Xu khóa nhặt trên bản đồ",
        "+4% Xu khóa nhặt trên bản đồ",
        "+5% Xu khóa nhặt trên bản đồ"
      ],
      "id": 4,
      "name": "Lương thảo"
    },
    {
      "bonus": [
        10,
        20,
        30,
        40,
        50
      ],
      "clan_level": 6,
      "costs": [
        50000,
        100000,
        200000,
        400000,
        800000
      ],
      "desc": "Tăng quân công thưởng Phỉ tướng; cấp tối đa thêm một lượt Phỉ tướng mỗi tuần.",
      "effect": "warlord_merit",
      "effects": [
        "+10% quân công Phỉ tướng",
        "+20% quân công Phỉ tướng",
        "+30% quân công Phỉ tướng",
        "+40% quân công Phỉ tướng",
        "+50% quân công Phỉ tướng, +1 lượt Phỉ tướng mỗi tuần"
      ],
      "id": 5,
      "name": "Hiệu triệu",
      "warlord_turns": [
        0,
        0,
        0,
        0,
        1
      ]
    },
    {
      "bonus": [
        2,
        4,
        6,
        8,
        10
      ],
      "clan_level": 7,
      "costs": [
        50000,
        100000,
        200000,
        400000,
        800000
      ],
      "desc": "Tăng quân công và Xu khóa thưởng cuối lượt Tiễu phỉ.",
      "effect": "raid_merit",
      "effects": [
        "+2% quân công và Xu khóa thưởng cuối Tiễu phỉ",
        "+4% quân công và Xu khóa thưởng cuối Tiễu phỉ",
        "+6% quân công và Xu khóa thưởng cuối Tiễu phỉ",
        "+8% quân công và Xu khóa thưởng cuối Tiễu phỉ",
        "+10% quân công và Xu khóa thưởng cuối Tiễu phỉ"
      ],
      "id": 6,
      "name": "Hậu cần"
    },
    {
      "bonus": [
        1
      ],
      "clan_level": 10,
      "costs": [
        500000
      ],
      "desc": "Dấu hiệu uy danh của sứ quân (cờ hiệu viền vàng, danh hiệu Danh tướng cho Chủ soái).",
      "effect": "renown",
      "effects": [
        "Cờ hiệu viền vàng trên thẻ sứ quân, Chủ soái có danh hiệu Danh tướng"
      ],
      "id": 7,
      "name": "Uy danh"
    }
  ],
  "tactics_label": "Binh pháp"
}

export const RAID_DEFAULT: RaidRules = {
  "attack_pow": 1.3964,
  "base_level": 124,
  "battles": 12,
  "check_secs": 5,
  "chief": 49004,
  "chief_fund": 10000,
  "chief_prestige": 500,
  "defense_pow": 0.5256,
  "end_merit": 5,
  "enter_x": 104,
  "enter_y": 672,
  "exp_permille": 278,
  "gate_label": "Vào ải",
  "gate_npc": 166,
  "hp_pow": 1.0398,
  "map": 27,
  "merit_every": 6,
  "minutes": 60,
  "mob": 49003,
  "return_secs": 10,
  "reward": [
    [
      10003,
      1
    ]
  ],
  "stage_prestige": 200,
  "stages": [
    20,
    30,
    40
  ],
  "start_label": "Tiễu phỉ",
  "start_npc": 165,
  "warlord": 49005,
  "warlord_battles": 6,
  "warlord_clan_level": 3,
  "warlord_fund": 8000,
  "warlord_hits": 40,
  "warlord_label": "Phỉ tướng",
  "warlord_merit": 10,
  "warlord_minutes": 30,
  "warlord_prestige": 800,
  "warlord_reward": [
    [
      10003,
      2
    ]
  ],
  "warlord_weekly": 1,
  "weekly": 2
}

/** `[clan_siege]` của world.toml (Lính Thủ Thành 49010, Tướng Trấn Thành 49011; quà Chủ soái: Trứng Phượng Hoàng). */
export const SIEGE_DEFAULT: SiegeRules = {
  declare_days: [0, 1, 2, 3, 4, 5],
  siege_day: 6,
  start_minute: 1140,
  end_minute: 1260,
  enter_label: "Vào Công thành",
  leave_label: "Rời Công thành",
  soldier: 49010,
  general: 49011,
  soldier_points: 1,
  general_points: 3,
  min_points: 1,
  base_level: 124,
  hp_pow: 1.0398,
  attack_pow: 1.3964,
  defense_pow: 0.5256,
  exp_permille: 500,
  tax_xu: 10000,
  tax_xu_per_level: 1000,
  tax_prestige: 1000,
  leader_reward: [[6, 1]],
  stay_days: 3,
  win_merit: 10,
  check_secs: 5,
  chau: [
    { id: 1, name: "Hồng Giang", map: 4, npc: 131, level: 20, xu_khoa_percent: 4, stone_percent: 0, raid_turns: 0, warlord_turns: 0 },
    { id: 2, name: "Cửu Phong", map: 10, npc: 132, level: 30, xu_khoa_percent: 0, stone_percent: 0, raid_turns: 1, warlord_turns: 0 },
    { id: 3, name: "Lạc Cốc", map: 5, npc: 133, level: 40, xu_khoa_percent: 4, stone_percent: 0, raid_turns: 0, warlord_turns: 0 },
    { id: 4, name: "Bạch Nham", map: 8, npc: 134, level: 50, xu_khoa_percent: 0, stone_percent: 25, raid_turns: 0, warlord_turns: 0 },
    { id: 5, name: "Phong Nguyên", map: 13, npc: 147, level: 60, xu_khoa_percent: 6, stone_percent: 0, raid_turns: 0, warlord_turns: 0 },
    { id: 6, name: "Tiên Cốc", map: 11, npc: 117, level: 70, xu_khoa_percent: 0, stone_percent: 30, raid_turns: 0, warlord_turns: 0 },
    { id: 7, name: "Tam Khê", map: 12, npc: 136, level: 80, xu_khoa_percent: 0, stone_percent: 0, raid_turns: 1, warlord_turns: 0 },
    { id: 8, name: "Huyền Hồ", map: 14, npc: 137, level: 90, xu_khoa_percent: 0, stone_percent: 30, raid_turns: 0, warlord_turns: 0 },
    { id: 9, name: "Nguyệt Đàm", map: 7, npc: 138, level: 100, xu_khoa_percent: 8, stone_percent: 0, raid_turns: 0, warlord_turns: 0 },
    { id: 10, name: "Tân Trạch", map: 6, npc: 139, level: 110, xu_khoa_percent: 8, stone_percent: 0, raid_turns: 0, warlord_turns: 0 },
    { id: 11, name: "Lam Lĩnh", map: 9, npc: 118, level: 120, xu_khoa_percent: 0, stone_percent: 0, raid_turns: 1, warlord_turns: 1 },
    { id: 12, name: "Cổ Phong", map: 3, npc: 140, level: 130, xu_khoa_percent: 0, stone_percent: 35, raid_turns: 0, warlord_turns: 0 },
  ],
}

export const WING_DEFAULT: WingRules = {
  "lines": 3,
  "plus_cap": [
    {
      "max_level": 100,
      "plus": 8
    },
    {
      "max_level": 150,
      "plus": 12
    },
    {
      "max_level": 65535,
      "plus": 16
    }
  ],
  "pool": [
    {
      "cap": 25,
      "max": 10,
      "min": 5,
      "stat": "hp_pct",
      "weight": 1
    },
    {
      "cap": 25,
      "max": 10,
      "min": 5,
      "stat": "attack_pct",
      "weight": 1
    },
    {
      "cap": 25,
      "max": 10,
      "min": 5,
      "stat": "absorb",
      "weight": 1
    },
    {
      "cap": 20,
      "max": 5,
      "min": 1,
      "stat": "pierce",
      "weight": 1
    },
    {
      "cap": 20,
      "max": 5,
      "min": 1,
      "stat": "block",
      "weight": 1
    },
    {
      "cap": 20,
      "max": 5,
      "min": 1,
      "stat": "revive",
      "weight": 1
    }
  ],
  "step": [
    1,
    3
  ]
}

/** `[pin_lock]` như world.toml. */
export const PIN_LOCK_DEFAULT: PinLockRules = { open_hours: 8 }

/** `[gold_bar]` mặc định: 2 điểm mỗi thỏi vàng, đầy ở 10.000, lần đầu trong tuần 10 Kim, các lần sau 10.000 Xu. */
export const GOLD_BAR_DEFAULT: GoldBarRules = {
  points_per_gold: 2,
  cap: 10_000,
  period: 'week',
  first: { currency: 2, amount: 10 },
  next: { currency: 0, amount: 10_000 },
  via_mail: true,
}

/** `[[ai_tier]]` + `[ai_boss]` như world.toml: bậc 1–9 (20%, chủ game thêm 09/12) và bốn bậc fit trên quái game gốc. */
export const MOB_AI_DEFAULT: MobAiRules = {
  tiers: [
    { max_level: 9, ai: { piece: [0.262, 0.209, 0.161, 0.114, 0.027, 0.016, 0.012], cascade: -0.023, extra_turn: 0.714, first_found: 0.508 } },
    { max_level: 29, ai: { piece: [0.539, 0.429, 0.331, 0.234, 0.055, 0.033, 0.024], cascade: -0.048, extra_turn: 1.47, first_found: 1.045 } },
    { max_level: 46, ai: { piece: [0.582, 0.446, 0.282, 0.217, -0.055, -0.024, -0.053], cascade: -0.073, extra_turn: 1.856, first_found: 0.754 } },
    { max_level: 83, ai: { piece: [0.827, 0.641, 0.496, 0.362, 0.005, 0.002, 0.008], cascade: -0.085, extra_turn: 2.385, first_found: 0.965 } },
    { max_level: 65535, ai: { piece: [1.3, 0.988, 0.666, 0.497, 0.084, 0.103, 0.065], cascade: -0.104, extra_turn: 3.695, first_found: 1.211 } },
  ],
  boss: { piece: [1.558, 1.119, 0.766, 0.564, 0.028, 0.052, 0.045], cascade: -0.118, extra_turn: 4.199, first_found: 1.459 },
}

export const GROUND_DEFAULT: GroundRules = { protect_secs: 16, expire_secs: 600, max_per_map: 200, spacing: 32, xu_khoa_percent: 100 }

export const CLAN_RULES_DEFAULT: ClanRules = {
  "filter": {
    "words": ["đm", "dm", "đmm", "vcl", "vkl", "địt", "dit", "đụ", "lồn", "cặc", "buồi", "đĩ", "óc chó", "súc vật"],
    "fold_tones": false,
    "joined": false
  },
  "boss": {
    "prestige": 20,
    "prestige_max": 400,
    "fund": 1000,
    "fund_max": 20000,
    "merit": 3,
    "lead_prestige": 200,
    "reached_only": true,
    "on_escape": false
  }
}

export const COSTUME_DEFAULT: WingRules = {
  lines: 3,
  plus_cap: [{ max_level: 1000, plus: 8 }],
  step: [1, 3],
  plus_percent: 10,
  pool: [
    { stat: 'power', min: 10, max: 20, cap: 0, weight: 1 },
    { stat: 'inner', min: 10, max: 20, cap: 0, weight: 1 },
    { stat: 'agility', min: 10, max: 20, cap: 0, weight: 1 },
    { stat: 'vitality', min: 10, max: 20, cap: 0, weight: 1 },
    { stat: 'attack', min: 10, max: 20, cap: 0, weight: 1 },
    { stat: 'defense', min: 10, max: 20, cap: 0, weight: 1 },
    { stat: 'hp', min: 100, max: 200, cap: 0, weight: 1 },
  ],
}

/** `[clan_war]` của world.toml (Đại Thú Vương spawn 49020 ở M32; quà từng hạng để trống: chủ game điền). Bản mẫu bật để xem màn. */
export const CLAN_WAR_DEFAULT: WarRules = {
  enabled: true,
  day: 6,
  open_minute: 1195,
  start_minute: 1200,
  switch_minute: 1230,
  entry_end_minute: 1255,
  end_minute: 1260,
  map: 32,
  enter_npc: 111,
  enter_label: "Vào Tranh Bá",
  leave_npc: 189,
  leave_label: "Rời Tranh Bá",
  leave_map: 1,
  leave_x: 1183,
  leave_y: 704,
  spots: [[200, 544], [600, 544], [1450, 544], [1850, 544]],
  min_level: 30,
  zones: 10,
  zone_max: 30,
  clan_zone_max: 10,
  hold_secs: 120,
  boss_spawn: 49020,
  boss_hp: 10_000_000,
  boss_respawn_secs: 60,
  boss_spots: [],
  boss_tiers: [
    { min_level: 30, attack: 250, defense: 100 },
    { min_level: 51, attack: 550, defense: 100 },
    { min_level: 101, attack: 1200, defense: 100 },
    { min_level: 151, attack: 2000, defense: 100 },
  ],
  win_points: 10,
  streak_bonus: [
    { from: 5, points: 2 },
    { from: 7, points: 4 },
    { from: 8, points: 6 },
    { from: 9, points: 8 },
    { from: 10, points: 10 },
  ],
  end_streak_min: 5,
  end_streak_points: 5,
  protect_secs: 15,
  same_foe_max: 3,
  min_turns_for_points: 3,
  same_device_points: false,
  same_device_days: 30,
  announce_every: 5,
  first: "challenger",
  stay_days: 3,
  min_merit: 1,
  join_merit: 1,
  boss_prizes: [{ from: 1, to: 1, xu: 0, xu_khoa: 500_000, items: [[6, 1]] }],
  pk_prizes: [],
  check_secs: 5,
  flush_secs: 10,
  settle_grace_secs: 300,
}
