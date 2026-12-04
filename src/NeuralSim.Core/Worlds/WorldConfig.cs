namespace NeuralSim.Core.Worlds;

/// <summary>
/// Regra de geração de um tipo de nó. Cada regra cria "manchas" (florestas, jazidas, poças)
/// usando um campo de ruído próprio:
///  - ClusterCoverage: fração (0..1) dos tiles elegíveis que fica dentro de manchas.
///  - Density: chance de um tile DENTRO da mancha receber um nó.
///  - ClusterScale: tamanho típico da mancha em tiles (maior = manchas maiores).
/// A ordem da lista é a prioridade: regras raras primeiro, para não serem "comidas" pelas comuns.
/// </summary>
public sealed record ResourceSpawnRule(
    NodeType Node,
    TerrainType[] Terrains,
    float ClusterCoverage,
    float Density,
    float ClusterScale);

/// <summary>Tudo que define um mundo. Mesma config + mesma seed = mesmo mundo, sempre.</summary>
public sealed record WorldConfig
{
    public int Width { get; init; } = 1000;
    public int Height { get; init; } = 1000;
    public int Seed { get; init; } = 12345;

    /// <summary>Tamanho típico das grandes formas do relevo, em células (180 dá uns 5-6 "continentes de relevo" em 1000 células).</summary>
    public float TerrainScale { get; init; } = 180f;

    // Frações do mapa (0..1). O que sobra é grama.
    public float WaterFraction { get; init; } = 0.15f;
    public float BeachFraction { get; init; } = 0.04f;
    public float RockFraction { get; init; } = 0.22f;
    public float DryFraction { get; init; } = 0.10f;

    /// <summary>Raio (em tiles) livre de recursos em volta do ponto de spawn.</summary>
    public int SpawnClearRadius { get; init; } = 3;

    public IReadOnlyList<ResourceSpawnRule> ResourceRules { get; init; } = DefaultRules;

    public static readonly IReadOnlyList<ResourceSpawnRule> DefaultRules = new[]
    {
        // Raros primeiro.
        new ResourceSpawnRule(NodeType.OilSeep,    new[] { TerrainType.Sand },  ClusterCoverage: 0.30f, Density: 0.10f, ClusterScale: 10f),
        new ResourceSpawnRule(NodeType.SulfurVein, new[] { TerrainType.Rock },  ClusterCoverage: 0.12f, Density: 0.25f, ClusterScale: 8f),
        new ResourceSpawnRule(NodeType.MetalVein,  new[] { TerrainType.Rock },  ClusterCoverage: 0.18f, Density: 0.25f, ClusterScale: 9f),

        // Comuns: jazidas de pedra nas montanhas, pedras soltas na grama.
        new ResourceSpawnRule(NodeType.Rock,  new[] { TerrainType.Rock },  ClusterCoverage: 0.85f, Density: 0.12f, ClusterScale: 12f),
        new ResourceSpawnRule(NodeType.Rock,  new[] { TerrainType.Grass }, ClusterCoverage: 0.10f, Density: 0.03f, ClusterScale: 10f),

        // Florestas densas + árvores isoladas.
        new ResourceSpawnRule(NodeType.Tree,   new[] { TerrainType.Grass }, ClusterCoverage: 0.50f, Density: 0.35f, ClusterScale: 14f),
        new ResourceSpawnRule(NodeType.Tree,   new[] { TerrainType.Grass }, ClusterCoverage: 1.00f, Density: 0.01f, ClusterScale: 10f),

        // Arbustos de fruta: ficam por último e só ocupam a grama que sobrou.
        // Cada tipo usa o próprio campo de ruído, então laranjais e tomatais ficam em manchas diferentes.
        new ResourceSpawnRule(NodeType.OrangeBush, new[] { TerrainType.Grass }, ClusterCoverage: 0.20f, Density: 0.08f, ClusterScale: 12f),
        new ResourceSpawnRule(NodeType.TomatoBush, new[] { TerrainType.Grass }, ClusterCoverage: 0.20f, Density: 0.08f, ClusterScale: 12f),
    };
}
