using Games.UI.Screens;

namespace Games.Dev
{
    public static class MovePoses
    {
        public static bool Drive(WorldScreen screen, int frames, string keys)
        {
            MapView view = screen.View;
            if (view?.Body == null) return false;
            int dir = keys.Contains("r") ? 1 : keys.Contains("l") ? -1 : 0;
            int vertical = keys.Contains("u") ? -1 : keys.Contains("d") ? 1 : 0;
            bool jump = keys.Contains("j");
            for (int f = 0; f < frames; f++)
            {
                view.Move(MovePosesSpec.Frame, dir, vertical, jump && f == 0, (jump && f == 0) || vertical < 0);
                view.Follow();
            }
            screen.Unfollow();
            view.Layout();
            return true;
        }
    }

    // docs/app/events/06-map-mobs.md#làm-mượt-khi-vẽ
    static class MovePosesSpec
    {
        public const float Frame = 1 / 60f;
    }
}
