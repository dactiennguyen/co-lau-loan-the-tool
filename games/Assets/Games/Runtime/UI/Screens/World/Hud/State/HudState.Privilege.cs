using System.Collections.Generic;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        // docs/app/hud-windows.md#đặc-quyền-comgesqfn
        public bool PrivilegeEnabled;

        public sealed class PrivilegeProgram
        {
            public bool Open;
            public string Name = "";
            public long EndsAt;
            public int Progress;
            public bool ProgressLoaded;
            public List<Milestone> Milestones = new List<Milestone>();
        }

        public PrivilegeProgram Privilege;
    }
}
