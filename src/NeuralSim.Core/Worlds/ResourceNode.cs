using NeuralSim.Core.Maths;

namespace NeuralSim.Core.Worlds;

/// <summary>Um ponto de coleta (árvore, rocha, arbusto...). Ocupa 1 tile e bloqueia a passagem.</summary>
public sealed class ResourceNode
{
    public NodeType Type { get; }
    public Vec2i Position { get; }
    public int HitsRemaining { get; internal set; }
    public int MaxHits => NodeCatalog.Get(Type).Hits;

    internal ResourceNode(NodeType type, Vec2i position)
    {
        Type = type;
        Position = position;
        HitsRemaining = MaxHits;
    }
}
