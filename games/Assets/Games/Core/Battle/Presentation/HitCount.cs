using FighterReact = Games.Core.Battle.Presentation.BattleFighterSpec.React;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-fighters.md#bộ-đếm-sqlle-và-phản-ứng-của-bên-bị-đánh
    public sealed class HitCount
    {
        public int Left { get; private set; }
        public int Queued { get; private set; }
        public bool Rush { get; private set; }

        public void Struck(int hits, bool rush)
        {
            Rush = rush;
            if (Left <= 0)
            {
                Left = hits;
                Queued = 0;
            }
            else if (Left > hits)
            {
                Queued = Left - hits;
                Left = hits;
            }
            else Queued = hits - Left > FighterReact.QueueMin ? hits - Left : 0;
        }

        public bool Step()
        {
            if (Left < 1) return false;
            Left--;
            bool react = Left == FighterReact.At && !Rush;
            if (Left == 0)
            {
                Rush = Queued > 0;
                Left = Queued;
                Queued = 0;
            }
            return react;
        }
    }
}
