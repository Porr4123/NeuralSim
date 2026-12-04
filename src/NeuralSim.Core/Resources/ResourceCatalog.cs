namespace NeuralSim.Core.Resources;

/// <summary>Um recurso (item). De onde ele vem e quanto rende está em <see cref="Worlds.NodeCatalog"/>.</summary>
public sealed record ResourceDefinition(ResourceType Type, string Name);

/// <summary>Tabela central de recursos. A ordem TEM que seguir o enum <see cref="ResourceType"/>.</summary>
public static class ResourceCatalog
{
    public static readonly IReadOnlyList<ResourceDefinition> All = new[]
    {
        new ResourceDefinition(ResourceType.Wood,   "Madeira"),
        new ResourceDefinition(ResourceType.Stone,  "Pedra"),
        new ResourceDefinition(ResourceType.Metal,  "Metal"),
        new ResourceDefinition(ResourceType.Sulfur, "Enxofre"),
        new ResourceDefinition(ResourceType.Oil,    "Petróleo"),
        new ResourceDefinition(ResourceType.Orange, "Laranja"),
        new ResourceDefinition(ResourceType.Tomato, "Tomate"),
    };

    public static int Count => All.Count;

    public static ResourceDefinition Get(ResourceType type) => All[(int)type];
}
