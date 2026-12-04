using System.Collections.Generic;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-fighters.md#âm-thanh
    public static class SoundSpec
    {
        public const int Master = 80, Percent = 100;
        public const int Voices = 6, GapMs = 50;
        public const float PitchSpread = 0.03f, Pan = 0;
        public const int BytesPerSample = 2, BytesPerSecond = 88200, EmptyMs = 1000, NoVariant = -1;

        public static readonly IReadOnlyDictionary<string, IReadOnlyList<float>> Volumes = new Dictionary<string, IReadOnlyList<float>>
        {
            { "board_sword", new[] { 1f } },
            { "board_heart", new[] { 1f } },
            { "board_yinyang", new[] { 1f } },
            { "board_peach", new[] { 1f } },
            { "board_water", new[] { 1f } },
            { "board_star", new[] { 0.61f } },
            { "board_gold", new[] { 0.64f } },
            { "board_firesword", new[] { 0.68f, 0.93f } },
            { "board_combo", new[] { 0.95f } },
            { "board_extra_turn", new[] { 1f } },
            { "board_upgrade", new[] { 0.43f } },
            { "board_turn", new[] { 1f } },
            { "board_swap", new[] { 1f, 1f } },
            { "board_swap_fail", new[] { 1f, 1f } },
            { "board_drop", new[] { 1f, 0.95f } },
            { "board_fill", new[] { 0.78f } },
            { "move_step_l", new[] { 0.71f } },
            { "move_step_r", new[] { 0.46f } },
            { "move_jump", new[] { 0.9f, 0.54f } },
            { "move_wing_feather", new[] { 0.62f, 1f } },
            { "move_wing_demon", new[] { 0.61f, 0.34f } },
            { "move_fall", new[] { 0.38f } },
            { "move_land", new[] { 0.89f, 0.56f, 0.69f } },
            { "move_land_heavy", new[] { 1f, 1f } },
            { "move_climb", new[] { 0.62f, 0.84f, 0.71f } },
            { "atk_dash", new[] { 0.69f } },
            { "atk_swing", new[] { 0.42f } },
            { "atk_hit", new[] { 0.68f } },
            { "atk_hit_heavy", new[] { 0.93f, 0.71f } },
            { "atk_block", new[] { 0.71f, 0.67f } },
            { "atk_miss", new[] { 0.47f, 0.45f } },
            { "atk_revive", new[] { 0.47f } },
            { "atk_vs", new[] { 0.92f } },
            { "ui_item_use", new[] { 0.34f } },
            { "ui_level_up", new[] { 0.64f } },
            { "boss_tiger_roar", new[] { 0.8f } },
            { "skill_cast_fire", new[] { 0.35f } },
            { "skill_cast_lightning", new[] { 0.29f } },
            { "skill_cast_ice", new[] { 0.34f } },
            { "skill_buff_up", new[] { 0.26f } },
            { "skill_debuff", new[] { 0.32f } },
            { "skill_slash_fire", new[] { 0.89f } },
            { "skill_slash_lightning", new[] { 0.48f } },
            { "skill_slash_ice", new[] { 0.56f } },
            { "skill_1000", new[] { 0.62f } },
            { "skill_1001", new[] { 0.63f } },
            { "skill_1004", new[] { 0.54f } },
            { "skill_1005", new[] { 0.93f } },
            { "skill_1006", new[] { 0.6f } },
            { "skill_1007", new[] { 0.52f } },
            { "skill_1008", new[] { 0.84f } },
            { "skill_2000", new[] { 0.68f } },
            { "skill_2003", new[] { 0.48f } },
            { "skill_2004", new[] { 0.72f } },
            { "skill_2006", new[] { 0.93f } },
            { "skill_2007", new[] { 0.92f } },
            { "skill_2008", new[] { 0.47f } },
            { "skill_4000", new[] { 0.94f } },
            { "skill_4001", new[] { 0.78f } },
            { "skill_4002", new[] { 0.52f } },
            { "skill_4003", new[] { 1f } },
            { "skill_4005", new[] { 0.92f } },
            { "skill_4006", new[] { 0.95f } },
            { "skill_4007", new[] { 0.93f } },
            { "skill_4008", new[] { 0.93f } },
        };
    }
}
