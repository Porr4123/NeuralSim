namespace NeuralSim.Core.Worlds;

public struct Tile
{
    public TerrainType Terrain;
    public float Elevation;
    public ResourceNode? Node;

    /// <summary>Terreno transitável e sem nó de recurso em cima.</summary>
    public readonly bool IsFree => Node is null && Terrain.IsWalkable();

    /// <summary>O que <see cref="World.GetTile"/> devolve para posições fora do mapa.</summary>
    public static readonly Tile OutOfBounds = new() { Terrain = TerrainType.Water };
}
