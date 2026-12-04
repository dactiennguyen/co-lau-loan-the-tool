namespace Games.Core.Art
{
    public sealed class FxCounter
    {
        int _entry, _sub;

        public FxAction? Action { get; private set; }
        public int Entry => _entry;

        public int Step => Action == null || Action.Length == 0 ? -1 : Action.StepAt(_entry);

        public void Set(FxAction action)
        {
            if (action != Action) _entry = 0;
            Action = action;
        }

        public void Restart() => _entry = 0;

        public void Tick()
        {
            if (Action == null || Action.Length == 0) return;
            _sub++;
            if (_sub < Action.Hold) return;
            _sub = 0;
            _entry++;
            if (_entry >= Action.Length) _entry = Action.Loop ? 0 : Action.Length - 1;
        }
    }
}
