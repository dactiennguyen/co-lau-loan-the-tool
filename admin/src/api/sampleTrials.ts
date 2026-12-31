// Thập Nhị Ải của bản mẫu (`npm run sample`): chép từ `[trials]` của game-server/data/world.toml (bật để xem màn), thống kê bịa.
import type { TrialGroup, TrialRules, TrialStats } from "@/types/trials";

export const TRIALS_DEFAULT: TrialRules = {
  "enabled": false,
  "npc": 111,
  "label": "Vượt Tháp",
  "min_level": 51,
  "charge_turns": 4,
  "rest_turns": 2,
  "guard_need": 7,
  "counter_need": 6,
  "open_percent": 100,
  "hand_max": 3,
  "card_every": 2,
  "spin_percent": 30,
  "camps": [
    3,
    6,
    9
  ],
  "camp_heal": 30,
  "risk_percent": 25,
  "replays": 1,
  "cards": {
    "fire_attack": 20,
    "chain": 12,
    "nourish": 15,
    "last_stand": 30,
    "last_stand_below": 30,
    "vigor": 30,
    "breaker": 30,
    "blaze": 20,
    "fire_board": 3,
    "blood_shield": 40,
    "blood_shield_cap": 15,
    "riposte": 3,
    "riposte_shield": 10,
    "thrift": 15,
    "seize": 30,
    "level2_percent": 150,
    "level3_percent": 200,
    "damage_cap": 100
  },
  "gates": [
    {
      "name": "Ngô Nhật Khánh",
      "sprite": 103000,
      "level": 51,
      "plus": 4,
      "hp": 1800,
      "attack": 110,
      "defense": 30,
      "accuracy": 670,
      "evasion": 280,
      "continues": 2,
      "continue_kim": 10,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Lăng Vân Kiếm",
        "skill": 4007,
        "percent": 50,
        "guard": "yin_yang",
        "counter": "star",
        "swap": null,
        "trick": "opening",
        "trick_value": 2
      },
      "more": []
    },
    {
      "name": "Kiều Thuận",
      "sprite": 103010,
      "level": 60,
      "plus": 5,
      "hp": 5900,
      "attack": 280,
      "defense": 40,
      "accuracy": 790,
      "evasion": 330,
      "continues": 2,
      "continue_kim": 10,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Hồi Xuân",
        "skill": 4001,
        "percent": 35,
        "guard": "heart",
        "counter": "drop",
        "swap": null,
        "trick": "heal",
        "trick_value": 30
      },
      "more": []
    },
    {
      "name": "Kiều Công Hãn",
      "sprite": 103020,
      "level": 70,
      "plus": 6,
      "hp": 7500,
      "attack": 265,
      "defense": 45,
      "accuracy": 920,
      "evasion": 390,
      "continues": 2,
      "continue_kim": 10,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": true,
      "peach": 9.0,
      "fury": 0,
      "blow": {
        "name": "Loạn Tiễn",
        "skill": 1004,
        "percent": 55,
        "guard": "peach",
        "counter": "star",
        "swap": null,
        "trick": "volley",
        "trick_value": 6
      },
      "more": []
    },
    {
      "name": "Nguyễn Thủ Tiệp",
      "sprite": 103030,
      "level": 85,
      "plus": 7,
      "hp": 13000,
      "attack": 430,
      "defense": 100,
      "accuracy": 1120,
      "evasion": 470,
      "continues": 2,
      "continue_kim": 20,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Thiết Thuẫn",
        "skill": 1006,
        "percent": 55,
        "guard": "yin_yang",
        "counter": "gold",
        "swap": null,
        "trick": "ward",
        "trick_value": 50
      },
      "more": []
    },
    {
      "name": "Nguyễn Khoan",
      "sprite": 103040,
      "level": 100,
      "plus": 8,
      "hp": 22500,
      "attack": 620,
      "defense": 70,
      "accuracy": 1310,
      "evasion": 560,
      "continues": 2,
      "continue_kim": 20,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Hiệu Triệu",
        "skill": 2004,
        "percent": 55,
        "guard": "heart",
        "counter": "star",
        "swap": null,
        "trick": "rally",
        "trick_value": 25
      },
      "more": []
    },
    {
      "name": "Lý Khuê",
      "sprite": 103050,
      "level": 115,
      "plus": 9,
      "hp": 35000,
      "attack": 960,
      "defense": 80,
      "accuracy": 1510,
      "evasion": 640,
      "continues": 2,
      "continue_kim": 20,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Hấp Tinh",
        "skill": 4002,
        "percent": 55,
        "guard": "peach",
        "counter": "drop",
        "swap": null,
        "trick": "sap",
        "trick_value": 100
      },
      "more": []
    },
    {
      "name": "Phạm Bạch Hổ",
      "sprite": 103060,
      "level": 130,
      "plus": 10,
      "hp": 66000,
      "attack": 1730,
      "defense": 120,
      "accuracy": 1710,
      "evasion": 720,
      "continues": 2,
      "continue_kim": 30,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Bạch Hổ Đoạt Phách",
        "skill": 2006,
        "percent": 40,
        "guard": "heart",
        "counter": "gold",
        "swap": null,
        "trick": "steal",
        "trick_value": 10
      },
      "more": []
    },
    {
      "name": "Nguyễn Siêu",
      "sprite": 103070,
      "level": 145,
      "plus": 12,
      "hp": 112000,
      "attack": 2700,
      "defense": 90,
      "accuracy": 1900,
      "evasion": 810,
      "continues": 2,
      "continue_kim": 30,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Hỏa Lôi Đạn",
        "skill": 1008,
        "percent": 75,
        "guard": "peach",
        "counter": "gold",
        "swap": null,
        "trick": "cannon",
        "trick_value": 2
      },
      "more": []
    },
    {
      "name": "Trần Lãm",
      "sprite": 103080,
      "level": 155,
      "plus": 13,
      "hp": 184000,
      "attack": 4800,
      "defense": 110,
      "accuracy": 2040,
      "evasion": 860,
      "continues": 2,
      "continue_kim": 30,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Thủy Triều",
        "skill": 4005,
        "percent": 55,
        "guard": "heart",
        "counter": "drop",
        "swap": null,
        "trick": "tide",
        "trick_value": 1
      },
      "more": []
    },
    {
      "name": "Lữ Đường",
      "sprite": 103090,
      "level": 170,
      "plus": 15,
      "hp": 245000,
      "attack": 6700,
      "defense": 120,
      "accuracy": 2230,
      "evasion": 950,
      "continues": 2,
      "continue_kim": 50,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Biến Trận",
        "skill": 4003,
        "percent": 95,
        "guard": "yin_yang",
        "counter": "star",
        "swap": null,
        "trick": "shift",
        "trick_value": 8
      },
      "more": []
    },
    {
      "name": "Đỗ Cảnh Thạc",
      "sprite": 103100,
      "level": 185,
      "plus": 17,
      "hp": 325000,
      "attack": 8000,
      "defense": 200,
      "accuracy": 2430,
      "evasion": 1030,
      "continues": 2,
      "continue_kim": 50,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 0,
      "blow": {
        "name": "Phá Thành Trảm",
        "skill": 1005,
        "percent": 75,
        "guard": "yin_yang",
        "counter": "gold",
        "swap": null,
        "trick": "wall",
        "trick_value": 60
      },
      "more": []
    },
    {
      "name": "Ngô Xương Xí",
      "sprite": 103110,
      "level": 200,
      "plus": 18,
      "hp": 1300000,
      "attack": 16500,
      "defense": 230,
      "accuracy": 2630,
      "evasion": 1110,
      "continues": 2,
      "continue_kim": 80,
      "charge_turns": null,
      "rest_turns": null,
      "guard_need": null,
      "counter_need": null,
      "element": 0,
      "crit": 0,
      "enraged": false,
      "peach": null,
      "fury": 35,
      "blow": {
        "name": "Vương Kiếm",
        "skill": 2008,
        "percent": 45,
        "guard": "yin_yang",
        "counter": "star",
        "swap": null,
        "trick": "decree",
        "trick_value": 8
      },
      "more": [
        {
          "name": "Thiên Uy",
          "skill": 1007,
          "percent": 45,
          "guard": "peach",
          "counter": "gold",
          "swap": null,
          "trick": "cannon",
          "trick_value": 2
        },
        {
          "name": "Định Quốc",
          "skill": 4008,
          "percent": 45,
          "guard": "heart",
          "counter": "drop",
          "swap": null,
          "trick": "tide",
          "trick_value": 1
        }
      ]
    }
  ],
  "gifts": [
    {
      "from": 51,
      "to": 100,
      "rows": [
        {
          "gate": 1,
          "picks": [
            {
              "item": 414,
              "min": 2,
              "max": 2,
              "weight": 7000,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 3000,
              "locked": true
            }
          ]
        },
        {
          "gate": 2,
          "picks": [
            {
              "item": 414,
              "min": 3,
              "max": 3,
              "weight": 6500,
              "locked": true
            },
            {
              "item": 910,
              "min": 1,
              "max": 1,
              "weight": 3500,
              "locked": true
            }
          ]
        },
        {
          "gate": 3,
          "picks": [
            {
              "item": 415,
              "min": 1,
              "max": 1,
              "weight": 6500,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 3500,
              "locked": true
            }
          ]
        },
        {
          "gate": 4,
          "picks": [
            {
              "item": 415,
              "min": 1,
              "max": 1,
              "weight": 6000,
              "locked": true
            },
            {
              "item": 910,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 35,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 5,
          "picks": [
            {
              "item": 415,
              "min": 2,
              "max": 2,
              "weight": 6000,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 35,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 6,
          "picks": [
            {
              "item": 415,
              "min": 3,
              "max": 3,
              "weight": 5500,
              "locked": true
            },
            {
              "item": 717,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 35,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 7,
          "picks": [
            {
              "item": 416,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 9,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 10,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 8,
          "picks": [
            {
              "item": 416,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 2,
              "max": 2,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 912,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 9,
          "picks": [
            {
              "item": 416,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 910,
              "min": 2,
              "max": 2,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 35,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 10,
          "picks": [
            {
              "item": 416,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 912,
              "min": 2,
              "max": 2,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 11,
          "picks": [
            {
              "item": 416,
              "min": 3,
              "max": 3,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 3,
              "max": 3,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 12,
          "picks": [
            {
              "item": 417,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 912,
              "min": 2,
              "max": 2,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        }
      ]
    },
    {
      "from": 101,
      "to": 150,
      "rows": [
        {
          "gate": 1,
          "picks": [
            {
              "item": 415,
              "min": 1,
              "max": 1,
              "weight": 6000,
              "locked": true
            },
            {
              "item": 9,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            },
            {
              "item": 10,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 2,
          "picks": [
            {
              "item": 415,
              "min": 2,
              "max": 2,
              "weight": 6000,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 4000,
              "locked": true
            }
          ]
        },
        {
          "gate": 3,
          "picks": [
            {
              "item": 415,
              "min": 2,
              "max": 2,
              "weight": 6000,
              "locked": true
            },
            {
              "item": 910,
              "min": 1,
              "max": 1,
              "weight": 4000,
              "locked": true
            }
          ]
        },
        {
          "gate": 4,
          "picks": [
            {
              "item": 415,
              "min": 3,
              "max": 3,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 9,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 10,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 5,
          "picks": [
            {
              "item": 415,
              "min": 3,
              "max": 3,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 35,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 6,
          "picks": [
            {
              "item": 416,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 910,
              "min": 1,
              "max": 1,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 912,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 7,
          "picks": [
            {
              "item": 416,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 9,
              "min": 3,
              "max": 3,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 10,
              "min": 3,
              "max": 3,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 8,
          "picks": [
            {
              "item": 416,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 2,
              "max": 2,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 912,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 9,
          "picks": [
            {
              "item": 416,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 910,
              "min": 2,
              "max": 2,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 10,
          "picks": [
            {
              "item": 416,
              "min": 3,
              "max": 3,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 912,
              "min": 2,
              "max": 2,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 11,
          "picks": [
            {
              "item": 417,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 3,
              "max": 3,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 12,
          "picks": [
            {
              "item": 417,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 912,
              "min": 3,
              "max": 3,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 37,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        }
      ]
    },
    {
      "from": 151,
      "to": 65535,
      "rows": [
        {
          "gate": 1,
          "picks": [
            {
              "item": 415,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 9,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 10,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 2,
          "picks": [
            {
              "item": 415,
              "min": 3,
              "max": 3,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 910,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 3,
          "picks": [
            {
              "item": 416,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 9,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 10,
              "min": 2,
              "max": 2,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 4,
          "picks": [
            {
              "item": 416,
              "min": 1,
              "max": 1,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 717,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 912,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 5,
          "picks": [
            {
              "item": 416,
              "min": 2,
              "max": 2,
              "weight": 5000,
              "locked": true
            },
            {
              "item": 910,
              "min": 1,
              "max": 1,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 35,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 6,
          "picks": [
            {
              "item": 416,
              "min": 2,
              "max": 2,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 9,
              "min": 3,
              "max": 3,
              "weight": 1500,
              "locked": true
            },
            {
              "item": 10,
              "min": 3,
              "max": 3,
              "weight": 1500,
              "locked": true
            },
            {
              "item": 919,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 7,
          "picks": [
            {
              "item": 417,
              "min": 1,
              "max": 1,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 717,
              "min": 2,
              "max": 2,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 912,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 8,
          "picks": [
            {
              "item": 417,
              "min": 1,
              "max": 1,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 910,
              "min": 2,
              "max": 2,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 919,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 9,
          "picks": [
            {
              "item": 417,
              "min": 2,
              "max": 2,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 9,
              "min": 4,
              "max": 4,
              "weight": 2000,
              "locked": true
            },
            {
              "item": 10,
              "min": 4,
              "max": 4,
              "weight": 2000,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 1500,
              "locked": true
            }
          ]
        },
        {
          "gate": 10,
          "picks": [
            {
              "item": 417,
              "min": 2,
              "max": 2,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 912,
              "min": 2,
              "max": 2,
              "weight": 3000,
              "locked": true
            },
            {
              "item": 919,
              "min": 1,
              "max": 1,
              "weight": 2500,
              "locked": true
            }
          ]
        },
        {
          "gate": 11,
          "picks": [
            {
              "item": 418,
              "min": 1,
              "max": 1,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 717,
              "min": 3,
              "max": 3,
              "weight": 3500,
              "locked": true
            },
            {
              "item": 36,
              "min": 1,
              "max": 1,
              "weight": 2000,
              "locked": true
            }
          ]
        },
        {
          "gate": 12,
          "picks": [
            {
              "item": 418,
              "min": 1,
              "max": 1,
              "weight": 4500,
              "locked": true
            },
            {
              "item": 912,
              "min": 3,
              "max": 3,
              "weight": 2500,
              "locked": true
            },
            {
              "item": 919,
              "min": 2,
              "max": 2,
              "weight": 2000,
              "locked": true
            },
            {
              "item": 37,
              "min": 1,
              "max": 1,
              "weight": 1000,
              "locked": true
            }
          ]
        }
      ]
    }
  ]
};

const row = (level: number, cleared: number, end: TrialGroup["end"], runs: number): TrialGroup => ({
  level, cleared, end, runs, guarded: runs * (cleared + 1), partial: runs, countered: runs * cleared, hit: Math.ceil(runs / 2), kim: 10 * cleared * Math.ceil(runs / 4),
});

export const trialStatsSample = (days: number): TrialStats => ({
  days,
  players: 41,
  groups: [
    row(60, 1, "lost", 5), row(60, 2, "lost", 9), row(60, 3, "quit", 2), row(66, 2, "lost", 4), row(75, 2, "lost", 6), row(75, 3, "lost", 11),
    row(88, 4, "lost", 8), row(88, 5, "quit", 3), row(120, 0, "dropped", 1), row(120, 4, "lost", 12), row(134, 5, "lost", 7), row(134, 8, "quit", 2),
    row(160, 5, "day", 1), row(160, 7, "lost", 6), row(205, 9, "lost", 5), row(212, 12, "won", 1),
  ],
  cards: [{ card: 1, runs: 12 }, { card: 2, runs: 21 }, { card: 3, runs: 58 }, { card: 4, runs: 17 }, { card: 5, runs: 44 }, { card: 6, runs: 39 }, { card: 7, runs: 11 }, { card: 8, runs: 19 }, { card: 9, runs: 33 }, { card: 10, runs: 26 }, { card: 11, runs: 15 }, { card: 12, runs: 22 }],
});
