using System;
using Games.Core.Specs;

namespace Games.Core.World
{
    /// <summary>
    /// Mũi tên nhiệm vụ như <c>com.mh.sqmk.b(sql, ox, oy, hx, hy, rộng, cao)</c> (0x134f1b4), vẽ sau nhân vật trong
    /// <c>sqjl.a(sql, II, sqno)</c> (0x1007598): chỉ tới NPC của bước nhiệm vụ đang làm (cùng mã chỗ với dấu hỏi). Toạ độ màn
    /// hình (y xuống), đơn vị client. docs/app/quest-pathfind.md#mũi-tên-nhiệm-vụ.
    /// </summary>
    public sealed class QuestArrow
    {
        /// <summary>Hộp X, Y, Width, Height của NPC (A, B, C, D: <c>sqfk.d_/l/m/n</c>) và cao dấu hỏi (<c>sqkv.d()</c>).</summary>
        public struct Npc
        {
            public long Id;
            public float X, Y, Width, Height;
            public int MarkHeight;
        }

        public struct Pose
        {
            public bool Visible;
            public float X, Y, Angle;
            public bool OnScreen;
        }

        /// <summary><c>sqmk.d</c>: đồng hồ khung hình (giây).</summary>
        public float Time { get; private set; }

        /// <summary><c>sqmk.e</c>: NPC đích đang trong màn (có trễ 48 / 16).</summary>
        public bool OnScreen { get; private set; }

        long _target = long.MinValue;

        /// <summary>Đầu mỗi lần vẽ (0x134f440…0x134f800): d += min(Δt, 0,1); quấn theo cả dải khung (<c>sqmk.a()</c>).</summary>
        public void Advance(float dt, int frames)
        {
            Time += Math.Min(Math.Max(dt, 0f), QuestArrowSpec.MaxStep);
            float period = frames * QuestArrowSpec.FrameSeconds;
            if (period > 0) while (Time >= period) Time -= period;
        }

        /// <summary><c>sqh.c(cao, rộng)</c> 0x1d640fc: số khung của dải dọc = cao / rộng (rộng &lt; 1 thì 0).</summary>
        public static int Frames(int textureWidth, int textureHeight) => textureWidth >= 1 ? textureHeight / textureWidth : 0;

        /// <summary><c>sqh.a(d, 0.08, n)</c> 0x1d63dd8: floor(d / 0,08) mod n; n &lt; 1 thì 0.</summary>
        public int Frame(int frames)
        {
            if (frames < 1) return 0;
            int k = (int)Math.Floor(Time / QuestArrowSpec.FrameSeconds);
            return k % frames;
        }

        /// <summary>
        /// Một lần vẽ. <paramref name="npc"/> null khi không có đích (<c>sqml.a(sqmj)</c> 0x1358df8 = <c>f[h].e</c>, rồi
        /// <c>sqmk.a(int)</c> 0x1356860 tìm trong <c>sqjl.f</c> chỗ có mã đó). Ẩn khi: không có NPC; NPC đang được chọn
        /// (<c>sqlp.H</c>); nhân vật ẩn (<c>sqfk.y()</c> = <c>F</c>); HUD ẩn (<c>sqlf.p.isVisible()</c>).
        /// <paramref name="heroLeft"/>, <paramref name="heroTop"/> là góc trên-trái hitbox 25 × 48 (m.a, m.b) đã trừ camera.
        /// </summary>
        public Pose Place(Npc? npc, bool selected, bool heroVisible, bool hudVisible, float heroLeft, float heroTop, float viewWidth, float viewHeight)
        {
            long id = npc?.Id ?? long.MinValue;
            if (id != _target)
            {
                _target = id;
                OnScreen = false; // 0x1350754: đổi đích thì e = false
            }
            var pose = new Pose();
            if (npc == null || selected || !heroVisible || !hudVisible) return pose;
            Npc n = npc.Value;

            float tx = n.X + n.Width * 0.5f, ty = n.Y + n.Height * 0.5f + QuestArrowSpec.NpcDrop;
            OnScreen = InView(OnScreen, tx, ty, viewWidth, viewHeight, QuestArrowSpec.EnterMargin, QuestArrowSpec.StayMargin);

            float x, y, angle;
            if (OnScreen)
            {
                x = tx;
                y = Above(n.Y + QuestArrowSpec.NpcDrop, QuestArrowSpec.NpcMarkGap + n.MarkHeight, QuestArrowSpec.Size);
                angle = QuestArrowSpec.OnScreenAngle;
            }
            else
            {
                (float hx, float hy) = HeroCenter(heroLeft, heroTop);
                float dx = tx - hx, dy = ty - hy;
                float rx = Math.Max(QuestArrowSpec.MinRadius, QuestArrowSpec.HeroFrameHeight * QuestArrowSpec.RadiusX);
                float ry = Math.Max(QuestArrowSpec.MinRadius, QuestArrowSpec.HeroFrameHeight * QuestArrowSpec.RadiusY);
                (x, y) = OnEllipse(hx, hy, dx, dy, rx, ry);
                angle = Angle(dx, dy);
            }
            pose.Visible = true;
            pose.OnScreen = OnScreen;
            pose.X = Clamp(x, QuestArrowSpec.EdgeInset, viewWidth - QuestArrowSpec.EdgeInset);
            pose.Y = Clamp(y, QuestArrowSpec.EdgeInset, viewHeight - QuestArrowSpec.EdgeInset);
            pose.Angle = angle;
            return pose;
        }

        /// <summary><c>sqml.a(ZFFFFII)Z</c> 0x135a1f4: lề m = (đang trong màn ? 16 : 48); trong màn khi m ≤ x ≤ rộng − m và m ≤ y ≤ cao − m.</summary>
        public static bool InView(bool was, float x, float y, float width, float height, int enter, int stay)
        {
            float m = was ? stay : enter;
            return m <= x && m <= y && x <= width - m && y <= height - m;
        }

        /// <summary><c>sqml.a(FFF)F</c> 0x135aeb4 = (a − b) − 2 − c · 0,5.</summary>
        public static float Above(float top, float gap, float size) => top - gap - QuestArrowSpec.AboveGap - size * 0.5f;

        /// <summary>Tâm nhân vật: (<c>d_()</c> + C/2, <c>l()</c> + D/2 + 10), <c>d_()</c> = m.a − (C − m.c)/2 (chia nguyên Java),
        /// <c>l()</c> = m.b + (m.d − D).</summary>
        public static (float x, float y) HeroCenter(float heroLeft, float heroTop)
        {
            int c = QuestArrowSpec.HeroFrameWidth, d = QuestArrowSpec.HeroFrameHeight;
            int mc = (int)PhysicsSpec.Width, md = (int)PhysicsSpec.Height;
            float left = heroLeft - (c - mc) / 2;
            float top = heroTop + (md - d);
            return (left + c * 0.5f, top + d * 0.5f + QuestArrowSpec.HeroDrop);
        }

        /// <summary><c>sqml.a(cx, cy, dx, dy, rx, ry, out)</c> 0x135a7a4: điểm trên elip theo hướng (dx, dy).</summary>
        public static (float x, float y) OnEllipse(float cx, float cy, float dx, float dy, float rx, float ry)
        {
            float len = (float)Math.Sqrt(dx * (double)dx + dy * (double)dy);
            if (len < QuestArrowSpec.Epsilon || rx <= 0 || ry <= 0) return (cx + rx, cy);
            float ux = dx / len, uy = dy / len;
            float a = ux / rx, b = uy / ry;
            float k = (float)(1.0 / Math.Sqrt(a * a + b * b));
            return (cx + ux * k, cy + uy * k);
        }

        /// <summary><c>sqml.a(FF)F</c> 0x135a3f4 = toDegrees(atan2(−dy, dx)): 0 phải, 90 lên, 180 trái, −90 xuống (ngược kim đồng hồ).</summary>
        public static float Angle(float dx, float dy) => (float)(Math.Atan2(-dy, dx) * 180.0 / Math.PI);

        static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }
}
