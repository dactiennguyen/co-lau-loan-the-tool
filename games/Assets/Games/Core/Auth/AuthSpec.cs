using Games.Core.Text;

namespace Games.Core.Auth
{
    // docs/app/code-sources.md#coreauthauthservicecs
    public static class AuthSpec
    {
        public const int Iterations = 60000;
        public const int SaltBytes = 16, HashBytes = 32, TokenBytes = 24;
        public const string TrialPrefix = "thu_";
        public const string TrialTimeFormat = "HHmmss";
        public static string TrialCharacterName => L.T("auth.trial.character_name");
    }
}
