namespace NeuralSim.Core.Worlds;

/// <summary>Ruído de valor com fBm. Sem dependências e determinístico para uma mesma seed.</summary>
internal static class Noise
{
    /// <summary>Soma de várias oitavas de ruído, normalizada para 0..1.</summary>
    public static float Fbm(float x, float y, int seed, int octaves = 4)
    {
        float sum = 0f, amplitude = 1f, norm = 0f, frequency = 1f;
        for (int o = 0; o < octaves; o++)
        {
            sum += amplitude * Value(x * frequency, y * frequency, seed + o * 131);
            norm += amplitude;
            amplitude *= 0.5f;
            frequency *= 2f;
        }
        return sum / norm;
    }

    private static float Value(float x, float y, int seed)
    {
        int x0 = (int)MathF.Floor(x), y0 = (int)MathF.Floor(y);
        float tx = Smooth(x - x0), ty = Smooth(y - y0);

        float a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed);
        float c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);

        return Lerp(Lerp(a, b, tx), Lerp(c, d, tx), ty);
    }

    private static float Smooth(float t) => t * t * (3f - 2f * t);
    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFFFFu) / (float)0x1000000;
        }
    }
}
