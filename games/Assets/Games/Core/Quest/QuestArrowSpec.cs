using Games.Core.Map;

namespace Games.Core.Quest
{
    /// <summary>
    /// Mũi tên nhiệm vụ <c>com.mh.sqmk</c> ("QuestArrow", APK 1.1.2), toán ở <c>com.mh.sqml</c>: docs/app/quest-pathfind.md#mũi-tên-nhiệm-vụ.
    /// </summary>
    public static class QuestArrowSpec
    {
        /// <summary>Cỡ vẽ 28 × 28 (<c>sqmk.a</c> = 28; <c>sql.a(region, x, y, 28, 28, góc)</c> ở 0x13545b8), tâm ở (x, y).</summary>
        public const float Size = 28f;

        /// <summary>Khung hình: <c>sqh.s</c> = pointer_arrow, dải dọc khung vuông (<c>sqh.c(cao, rộng)</c> 0x1d640fc = cao / rộng);
        /// mỗi khung 0,08 s (<c>sqml.a</c> = 0.08f), khung = floor(d / 0,08) mod số khung (<c>sqh.a(FFI)I</c> 0x1d63dd8).</summary>
        public const float FrameSeconds = 0.08f;

        /// <summary>Đồng hồ <c>sqmk.d += min(sqfr.a, 0.1)</c> (0x134f6e0) mỗi lần vẽ.</summary>
        public const float MaxStep = 0.1f;

        /// <summary>NPC coi là trong màn khi tâm cách mép ≥ lề: 48 khi đang ngoài màn, 16 khi đã trong màn
        /// (<c>sqml.a(ZFFFFII)Z</c> 0x135a1f4 gọi với 48, 16; <c>sqml.b</c> = 48, <c>c</c> = 16).</summary>
        public const int EnterMargin = 48, StayMargin = 16;

        /// <summary>Kẹp tâm mũi tên vào [18, rộng − 18] × [18, cao − 18] (<c>sqml.b(FFF)F</c> 0x135af54 = kẹp; 18 ở 0x13540e0).</summary>
        public const float EdgeInset = 18f;

        /// <summary>NPC trong màn: mũi tên trên đầu NPC chỉ xuống, góc −90 (<c>sqmk.c</c> = −90f); y = (B + 7) − (10 + cao dấu hỏi)
        /// − 28/2 − 2 (<c>sqml.a(FFF)F</c> 0x135aeb4 = a − b − 2 − c/2; <c>sqmk.a(sqii)</c> 0x13579d0 = 10 + <c>sqkv.d()</c> với NPC).</summary>
        public const float OnScreenAngle = -90f;
        public const float AboveGap = 2f;
        public const int NpcMarkGap = 10;

        /// <summary>NPC ngoài màn: mũi tên trên elip quanh tâm nhân vật, bán trục max(28, cao · 0,7) và max(28, cao · 0,62)
        /// (<c>sqml.d</c> = 0.7f, <c>e</c> = 0.62f, <c>Math.max</c> ở 0x13533a4 / 0x13536f8), điểm theo hướng tới NPC
        /// (<c>sqml.a(FFFFFF[F)V</c> 0x135a7a4); góc = toDegrees(atan2(−dy, dx)) (<c>sqml.a(FF)F</c> 0x135a3f4).</summary>
        public const float RadiusX = 0.7f, RadiusY = 0.62f, MinRadius = 28f;

        /// <summary>Hướng gần như trùng tâm (độ dài &lt; 0,0001): điểm = (tâm x + bán trục x, tâm y) (0x135ac64).</summary>
        public const float Epsilon = 0.0001f;

        /// <summary>Tâm NPC: (A + C/2, B + D/2 + 7) với 7 = <c>sqjp.a(5)</c> (0x1351764), cùng độ dời lớp vật <see cref="MapEntitySpec.Drop"/>.</summary>
        public const int NpcDrop = MapEntitySpec.Drop;

        /// <summary>
        /// Tâm nhân vật: <c>sqlp.d_()</c> (0x125f4ac) = m.a − (C − m.c)/2, <c>sqlp.l()</c> (0x125fe24) = m.b + ai, ai = m.d − D;
        /// C × D = khung chung 84 × 81 (<c>sqci.m()/n()</c>, gán ở 0x1225d78 / 0x12261d0); cộng <c>sqjp.a(7)</c> = 10 vì
        /// <c>sqlp.x()</c> = 10 (so 0xa ở 0x1352aac). m = hitbox 25 × 48.
        /// </summary>
        public const int HeroFrameWidth = 84, HeroFrameHeight = 81, HeroDrop = 10;
    }
}
