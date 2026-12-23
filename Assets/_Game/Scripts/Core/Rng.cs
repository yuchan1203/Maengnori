namespace Maengnori.Core
{
    /// <summary>시드가 같으면 언제나 같은 수열을 내는 작은 난수기. 저장과 재현에 쓴다.</summary>
    public struct Rng
    {
        ulong _state;

        public Rng(ulong seed)
        {
            _state = seed * 0x9E3779B97F4A7C15UL + 0xD1B54A32D192ED03UL;
            NextULong();
            NextULong();
        }

        public ulong State
        {
            get => _state;
            set => _state = value;
        }

        public ulong NextULong()
        {
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        /// <summary>0 이상 1 미만.</summary>
        public float NextFloat() => (NextULong() >> 40) * (1f / (1 << 24));

        public float Range(float min, float max) => min + (max - min) * NextFloat();

        /// <summary>0 이상 max 미만 정수.</summary>
        public int Range(int max) => max <= 0 ? 0 : (int)(NextULong() % (ulong)max);
    }
}
