using NeuralSim.Core.Resources;

namespace NeuralSim.Core.Worlds;

/// <summary>
/// Um resultado possível de uma coleta: quantidade sorteada entre Min e Max (inclusive).
/// Weight é o peso relativo da chance dentro do nó (50/50 = pesos iguais).
/// </summary>
public readonly record struct NodeDrop(ResourceType Resource, int Min, int Max, float Weight = 1f);

/// <summary>
/// Propriedades de um tipo de nó.
///  Harvestable  = pode ser coletado direto à mão. Falso para o petróleo (precisa de bomba).
///  Hits         = quantas coletas até o nó se esgotar.
///  RespawnTicks = ticks até reaparecer depois de esgotado (0 = nunca).
///  Drops        = a cada coleta é sorteado UM destes resultados, conforme os pesos.
/// </summary>
public sealed record NodeDefinition(
    NodeType Type,
    string Name,
    bool Harvestable,
    int Hits,
    int RespawnTicks,
    IReadOnlyList<NodeDrop> Drops);

/// <summary>Tabela central de nós. A ordem TEM que seguir o enum <see cref="NodeType"/>.</summary>
public static class NodeCatalog
{
    public static readonly IReadOnlyList<NodeDefinition> All = new[]
    {
        new NodeDefinition(NodeType.Tree, "Árvore", Harvestable: true, Hits: 20, RespawnTicks: 3000,
            Drops: new[] { new NodeDrop(ResourceType.Wood, 10, 10) }),

        new NodeDefinition(NodeType.Rock, "Pedra", Harvestable: true, Hits: 20, RespawnTicks: 6000,
            Drops: new[] { new NodeDrop(ResourceType.Stone, 15, 15) }),

        // Recursos nobres: quantidade reduzida e, a cada golpe, 50% de chance de vir só pedra.
        new NodeDefinition(NodeType.MetalVein, "Metal", Harvestable: true, Hits: 25, RespawnTicks: 9000,
            Drops: new[]
            {
                new NodeDrop(ResourceType.Metal, 3, 5, Weight: 1f),
                new NodeDrop(ResourceType.Stone, 5, 8, Weight: 1f),
            }),

        new NodeDefinition(NodeType.SulfurVein, "Enxofre", Harvestable: true, Hits: 25, RespawnTicks: 9000,
            Drops: new[]
            {
                new NodeDrop(ResourceType.Sulfur, 3, 5, Weight: 1f),
                new NodeDrop(ResourceType.Stone, 5, 8, Weight: 1f),
            }),

        // Não coletável à mão: precisa de uma bomba (construção que ainda não existe).
        new NodeDefinition(NodeType.OilSeep, "Petróleo", Harvestable: false, Hits: 0, RespawnTicks: 0,
            Drops: Array.Empty<NodeDrop>()),

        new NodeDefinition(NodeType.OrangeBush, "Arbusto de laranja", Harvestable: true, Hits: 1, RespawnTicks: 4000,
            Drops: new[] { new NodeDrop(ResourceType.Orange, 4, 5) }),

        new NodeDefinition(NodeType.TomatoBush, "Arbusto de tomate", Harvestable: true, Hits: 1, RespawnTicks: 4000,
            Drops: new[] { new NodeDrop(ResourceType.Tomato, 4, 5) }),
    };

    public static int Count => All.Count;

    public static NodeDefinition Get(NodeType type) => All[(int)type];
}
