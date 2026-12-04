namespace NeuralSim.Core.Worlds;

public enum TerrainType : byte
{
    Water = 0,
    Sand = 1,
    Grass = 2,
    Rock = 3,
}

public static class TerrainTypeExtensions
{
    /// <summary>Só água é intransitável por enquanto.</summary>
    public static bool IsWalkable(this TerrainType terrain) => terrain != TerrainType.Water;
}
