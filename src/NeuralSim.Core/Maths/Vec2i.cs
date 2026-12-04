namespace NeuralSim.Core.Maths;

/// <summary>Posição ou direção inteira na grade do mundo. X cresce para a direita, Y para baixo.</summary>
public readonly record struct Vec2i(int X, int Y)
{
    public static readonly Vec2i Zero = new(0, 0);
    public static readonly Vec2i Up = new(0, -1);
    public static readonly Vec2i Right = new(1, 0);
    public static readonly Vec2i Down = new(0, 1);
    public static readonly Vec2i Left = new(-1, 0);

    /// <summary>As 4 direções cardeais, em sentido horário a partir de cima.</summary>
    public static readonly Vec2i[] Cardinals = { Up, Right, Down, Left };

    public static Vec2i operator +(Vec2i a, Vec2i b) => new(a.X + b.X, a.Y + b.Y);
    public static Vec2i operator -(Vec2i a, Vec2i b) => new(a.X - b.X, a.Y - b.Y);

    public int Manhattan(Vec2i other) => Math.Abs(X - other.X) + Math.Abs(Y - other.Y);
    public int Chebyshev(Vec2i other) => Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));

    public override string ToString() => $"({X},{Y})";
}
