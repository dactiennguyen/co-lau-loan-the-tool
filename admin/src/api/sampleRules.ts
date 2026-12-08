// Dữ liệu mẫu (`npm run sample`) của các khoá thêm 08/12 và `[gear.wing]`: chép JSON `GET /config/<khoá>` của
// world.toml lúc thêm.
import type { WingRules } from '@/types'
import type { ActivityRules, ArenaRules, AutoRules, BattleRules, CampRules, CharacterRules, GroundRules, RaidRules } from '@/types/rules'

export const BATTLE_DEFAULT: BattleRules = {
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
  "mob_exp_mul": 1.113,
  "mob_exp_pow": 1.522,
  "mob_skill_chance": 0.5,
  "mob_skill_level": 1,
  "rage_full": 100,
  "revive_hp_percent": 30,
  "reward_max_gap": 20,
  "timed_blow_secs": [
    25,
    31
  ],
  "turn_secs": 30,
  "wear_hit_chance": 0.04,
  "wear_skill_chance": 0.1,
  "xu_per_gold": 2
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

export const AUTO_DEFAULT: AutoRules = {
  "free_minutes": 60,
  "level": 10,
  "unlimited": true
}

export const ACTIVITY_DEFAULT: ActivityRules = {
  "boss_level": 30,
  "boss_points": 3,
  "cost_percent": 110,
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
  "invite_secs": 20,
  "judge_npc": 168,
  "leave_label": "Rời Đấu Trường",
  "leave_map": 1,
  "leave_npc": 170,
  "leave_x": 1183,
  "leave_y": 704,
  "map": 29,
  "matches_label": "Danh sách trận đấu",
  "ranked": {
    "board_label": "Bảng xếp hạng",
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
        "items": [
          [
            [
              716,
              30
            ],
            [
              9,
              2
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
        "items": [
          [
            [
              716,
              20
            ],
            [
              9,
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
        "items": [
          [
            [
              716,
              15
            ]
          ],
          [
            [
              716,
              15
            ]
          ],
          [
            [
              716,
              15
            ]
          ],
          [
            [
              716,
              15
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
        "items": [
          [
            [
              716,
              10
            ]
          ],
          [
            [
              716,
              10
            ]
          ],
          [
            [
              716,
              10
            ]
          ],
          [
            [
              716,
              10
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
  "rules_text": "Trong Đấu Trường, từ cấp 10, chạm vào người chơi khác để khiêu chiến tự do. Trận cho xem sẽ được báo khắp nơi và hiện ở \"Danh sách trận đấu\".\nĐấu trường mở lúc 20:00-20:45 các ngày có phiên. Từ cấp 30, gặp Lôi Đài Quan để báo danh.\nGhép với người cùng bậc cấp (30-50, 51-100, 101-150, 151+), điểm gần nhau. Bậc theo cấp hiện tại: lên bậc giữa tuần thì điểm và số trận tuần tính lại từ đầu ở bậc mới.\nMỗi tuần bắt đầu 1.000 điểm, thắng cộng, thua trừ. Không dùng bình trong trận.\nKhông sẵn sàng hoặc treo máy là thua và ra khỏi hàng. Kết thúc sớm: bên thắng không được điểm.\nĐánh đủ 3 trận một phiên nhận Xu khóa và Lệnh bài. Đủ 15 trận một tuần được xếp hạng, top 10 mỗi bậc nhận thưởng.\nCần gặp ít nhất 5 đối thủ khác nhau trong tuần. Hạng k nhận Xu khi bậc có từ 2*k người được xếp hạng (Ví dụ để hạng 10 được nhận Xu thì phải có 2*10 = 20 người tham gia), ít hơn thì nhận Xu khóa."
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

/** `[ground]` như world.toml. */
export const GROUND_DEFAULT: GroundRules = { protect_secs: 16, expire_secs: 600, max_per_map: 200, spacing: 32, xu_khoa_percent: 100 }
