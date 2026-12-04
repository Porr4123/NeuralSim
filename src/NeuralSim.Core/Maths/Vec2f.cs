using System.Globalization;

namespace NeuralSim.Core.Maths;

/// <summary>
/// Posição/velocidade contínua. Convenção do mundo: 1.0 = 1 célula, e a célula (cx, cy)
/// cobre [cx, cx+1) x [cy, cy+1). Ou seja, o centro da célula (3,5) é (3.5, 5.5).
/// </summary>
public readonly record struct Vec2f(float X, float Y)
{
    public static readonly Vec2f Zero = new(0f, 0f);

    public static Vec2f operator +(Vec2f a, Vec2f b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2f operator -(Vec2f a, Vec2f b) => new(a.X - b.X, a.Y - b.Y);
    public static Vec2f operator *(Vec2f a, float s) => new(a.X * s, a.Y * s);
    public static Vec2f operator /(Vec2f a, float s) => new(a.X / s, a.Y / s);
    public static Vec2f operator -(Vec2f a) => new(-a.X, -a.Y);

    public float Length => MathF.Sqrt(X * X + Y * Y);

    public static implicit operator Vec2f(Vec2i v) => new(v.X, v.Y);

    public override string ToString() =>
        $"({X.ToString("0.00", CultureInfo.InvariantCulture)}, {Y.ToString("0.00", CultureInfo.InvariantCulture)})";
}
