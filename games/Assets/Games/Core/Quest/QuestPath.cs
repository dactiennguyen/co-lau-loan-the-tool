using System.Collections.Generic;
using Games.Core.Map;

namespace Games.Core.Quest
{
    // docs/app/quest-pathfind.md
    /// <summary>
    /// "Ấn để tìm đường" như <c>com.mh.b.sqa</c> của game gốc, phần đã đọc: bắt đầu từ bước nhiệm vụ đang làm, mỗi tick
    /// tìm đích trên bản đồ hiện tại, bấm phím ảo qua <see cref="KeyFeed"/> (đường phím của người chơi) tới hộp đích, tới nơi
    /// thì nhả phím, chọn và nói chuyện với NPC. Dừng khi bước nhiệm vụ đổi, khi người chơi chạm/bấm, khi có hộp thoại, khi
    /// không thấy đích, hay sau lần đi hỏng thứ tư ("Bị kẹt…").
    /// </summary>
    public sealed class QuestPath
    {
        public bool Active { get; private set; }
        public int Kind { get; private set; }
        public long Target { get; private set; } = -1;
        public int QuestId { get; private set; } = -1;
        public int StepIndex { get; private set; } = -1;
        public int Failures { get; private set; }

        List<int>? _masks;
        int _next;
        PathSearch? _search;

        /// <summary>
        /// sqa.a(sqpo) 0x1a2c978 rồi sqe.a(ZZ, sqj) 0x1a6a83c: bước không tự tìm đường được (com.mh.b.sqz.a 0x1b52c5c sai) thì
        /// trả <see cref="QuestPathError.NotRoutable"/> ("Bước này không tự tìm đường được") và không bắt đầu; được thì ghi mã nhiệm vụ,
        /// chỉ số bước (sqa.l, sqa.m), q = 0 và trả <see cref="QuestPathError.None"/>. Remake mới đi được loại 1 (NPC); loại 2–4 còn mở (docs/app/quest-pathfind.md#còn-mở).
        /// </summary>
        public QuestPathError Start(int kind, long target, int questId, int stepIndex)
        {
            Stop();
            if (kind != QuestPathSpec.KindNpc || target < 0) return QuestPathError.NotRoutable;
            Active = true;
            Kind = kind;
            Target = target;
            QuestId = questId;
            StepIndex = stepIndex;
            Failures = 0;
            return QuestPathError.None;
        }

        /// <summary>sqa.e() / sqa.g(): dừng, quên đường.</summary>
        public void Stop()
        {
            Active = false;
            _masks = null;
            _search = null;
            _next = 0;
            Target = -1;
            Kind = QuestPathSpec.KindNone;
        }

        /// <summary>Bản đồ đổi hay server kéo nhân vật về: đường đang đi không còn đúng, tìm lại ở tick sau.</summary>
        public void Replan()
        {
            _masks = null;
            _search = null;
        }

        /// <summary>Server sửa vị trí (gói Position) trong lúc đi: tính là một lần đi hỏng rồi tìm lại.</summary>
        public void Corrected()
        {
            if (!Active) return;
            _masks = null;
            _search = null;
            Failures++;
        }

        public enum Outcome { Walking, Arrived, Stopped }

        /// <summary>
        /// Một tick 40 ms (sqa.a(sqir) 0x1a393fc). <paramref name="mask"/> là bit cần ảo phải đưa vào <see cref="KeyFeed"/> trước
        /// <see cref="PlatformBody.Step()"/>; <paramref name="error"/> là lý do khi dừng (<see cref="QuestPathError.None"/>: dừng im).
        /// </summary>
        public Outcome Tick(PlatformBody body, KeyFeed feed, IReadOnlyList<MapPlace> places, int questId, int stepIndex,
            out int mask, out MapPlace? npc, out QuestPathError error)
        {
            mask = 0;
            npc = null;
            error = QuestPathError.None;
            if (!Active || body == null) return Outcome.Stopped;
            // sqe.a(l, m, sqmj.a, sqmj.h) 0x1a6aee0: nhiệm vụ hay bước đổi thì sqa.e(), không nhắn.
            if (questId != QuestId || stepIndex != StepIndex)
            {
                Stop();
                return Outcome.Stopped;
            }
            npc = FindNpc(places, Target);
            if (npc == null)
            {
                // sqa.a(sqlp, sqs) 0x1a4649c: loại 1 mà sqa.a(int) không thấy chỗ có mã đó.
                error = QuestPathError.NoRoute;
                Stop();
                return Outcome.Stopped;
            }
            int left = NpcPlacement.RecordLeft(npc.x), top = NpcPlacement.RecordTop(npc.y);
            if (InGoal(body, left, top))
            {
                Stop();
                return Arrived(body, left, top) ? Outcome.Arrived : Outcome.Stopped;
            }
            if (_masks == null || _next >= _masks.Count)
            {
                if (_search == null)
                {
                    if (_masks != null) Failures++;
                    _masks = null;
                    if (Failures > QuestPathSpec.StuckAfter)
                    {
                        error = QuestPathError.Stuck;
                        Stop();
                        return Outcome.Stopped;
                    }
                    // Nhả hết phím ảo trước, để bản sao bắt đầu với bảng phím trống giống bản thật trong lúc chờ tìm.
                    if (feed != null && feed.Bits != 0) return Outcome.Walking;
                    _search = new PathSearch(body, feed, b => InGoal(b, left, top), GoalX(left));
                }
                // Mỗi tick chỉ tìm tới ngân sách (PathPlannerSpec.SearchBudgetMs); trong lúc tìm nhân vật đứng yên (mask 0).
                PathSearch.State st = _search.Step(PathPlannerSpec.SearchBudgetMs);
                if (st == PathSearch.State.Running) return Outcome.Walking;
                if (st == PathSearch.State.Failed)
                {
                    error = QuestPathError.NoRoute;
                    Stop();
                    return Outcome.Stopped;
                }
                bool same = _search.StartsAt(body);
                List<int>? found = _search.Result;
                _search = null;
                if (!same) return Outcome.Walking; // nhân vật đã dời trong lúc tìm: tìm lại từ chỗ mới
                _masks = found;
                _next = 0;
                if (_masks!.Count == 0)
                {
                    _masks = null;
                    Failures++;
                    return Outcome.Walking;
                }
            }
            mask = _masks[_next++];
            return Outcome.Walking;
        }

        static MapPlace? FindNpc(IReadOnlyList<MapPlace> places, long id)
        {
            if (places == null) return null;
            foreach (MapPlace p in places)
                if (p.type == MapPlace.Npc && p.id == id) return p;
            return null;
        }

        static int HeroLeft(PlatformBody b) => (int)(b.X - PhysicsSpec.Width / 2);
        static int HeroTop(PlatformBody b) => (int)(b.Y - PhysicsSpec.Height);
        static int HeroWidth => (int)PhysicsSpec.Width;
        static int HeroHeight => (int)PhysicsSpec.Height;

        static int GoalX(int recordLeft) => recordLeft + HeroWidth / 2;

        /// <summary>sqe.a(IIIIII) 0x1a6b764 với hộp sqa.a(sqkv, sqlp) 0x1a4470c.</summary>
        public static bool InGoal(PlatformBody b, int recordLeft, int recordTop)
        {
            int cx = HeroLeft(b) + HeroWidth / 2, bottom = HeroTop(b) + HeroHeight;
            return System.Math.Abs(cx - GoalX(recordLeft)) <= QuestPathSpec.GoalDx && System.Math.Abs(bottom - (recordTop + HeroHeight)) <= QuestPathSpec.GoalDy;
        }

        /// <summary>sqe.b(IIII) 0x1a6bf20 trong sqa.a(sqir, sqlp, sqc) 0x1a5a9a4.</summary>
        public static bool Arrived(PlatformBody b, int recordLeft, int recordTop) =>
            System.Math.Abs(HeroLeft(b) - recordLeft) < QuestPathSpec.ArriveDx && System.Math.Abs(HeroTop(b) - recordTop) < QuestPathSpec.ArriveDy;
    }
}
