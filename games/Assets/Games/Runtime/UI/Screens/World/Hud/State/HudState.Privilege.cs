using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public PrivilegeState Privilege { get; } = new PrivilegeState();
    }

    public sealed class PrivilegeState
    {
        // docs/app/hud-windows.md#đặc-quyền-comgesqfn
        public bool Enabled;

        public sealed class PrivilegeProgram
        {
            public bool Open;
            public string Name = "";
            public long EndsAt;
            public int Progress;
            public bool ProgressLoaded;
            public List<WelfareState.Milestone> Milestones = new List<WelfareState.Milestone>();
        }

        public PrivilegeProgram Program;
    }
}
