namespace TteokBangatgan.Phone.Games
{
    public sealed class TempleRandom
    {
        public ulong Seed { get; private set; }
        public TempleRandom(ulong seed) { Seed = seed; }

        public ulong Next()
        {
            // HolyC puts shifts before multiplication, bitwise XOR before addition.
            // Explicit Seed(nonzero) disables the original GetTSC XOR.
            unchecked
            {
                Seed = (6364136223846793005UL * Seed ^ ((Seed & 0xFFFFFFFF0000UL) >> 16))
                    + 1442695040888963407UL;
            }
            return Seed;
        }
        public uint U32() => (uint)Next();
        public ushort U16() => (ushort)Next();
        public double Uniform() => (Next() & 0x3FFFFFFFFFFFFFFFUL) / 4611686018427387904.0;
    }
}
