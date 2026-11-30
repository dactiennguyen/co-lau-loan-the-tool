using Games.Core.Specs;

namespace Games.Core.World
{
    public sealed class PetRandom
    {
        ulong _state;

        public PetRandom(long seed) => _state = unchecked((ulong)seed);

        public static PetRandom Mix(long seed, int salt) => new PetRandom(unchecked(seed * (long)PetSpec.Random.Golden ^ salt));

        public ulong State => _state;

        public ulong Next()
        {
            unchecked
            {
                _state += PetSpec.Random.Golden;
                ulong z = _state;
                z = (z ^ (z >> 30)) * PetSpec.Random.MixA;
                z = (z ^ (z >> 27)) * PetSpec.Random.MixB;
                return z ^ (z >> 31);
            }
        }

        public int Below(int n) => n <= 1 ? 0 : (int)((Next() >> 1) % (ulong)n);

        public int Range(int lo, int hi) => hi - lo <= 0 ? lo : lo + Below(hi - lo + 1);

        public double Unit() => (Next() >> 11) * PetSpec.Random.UnitScale;
    }
}
