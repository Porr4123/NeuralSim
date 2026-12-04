using NeuralSim.Core.Worlds;

namespace NeuralSim.Play;

/// <summary>Como cada coisa é desenhada no console. Cada célula ocupa 2 caracteres de largura (fica quadrada).</summary>
internal static class Palette
{
    public static (string Glyph, ConsoleColor Fg, ConsoleColor Bg) Terrain(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => ("~ ", ConsoleColor.Blue, ConsoleColor.DarkBlue),
        TerrainType.Sand => (". ", ConsoleColor.Yellow, ConsoleColor.DarkYellow),
        TerrainType.Grass => (". ", ConsoleColor.Green, ConsoleColor.DarkGreen),
        TerrainType.Rock => ("^ ", ConsoleColor.Gray, ConsoleColor.DarkGray),
        _ => ("  ", ConsoleColor.Black, ConsoleColor.Black),
    };

    /// <summary>Letras pela inicial em português: Árvore, Pedra, Metal, Enxofre, Óleo, Laranja, Tomate.</summary>
    public static (char Glyph, ConsoleColor Fg) Node(NodeType type) => type switch
    {
        NodeType.Tree => ('A', ConsoleColor.Black),
        NodeType.Rock => ('P', ConsoleColor.White),
        NodeType.MetalVein => ('M', ConsoleColor.Cyan),
        NodeType.SulfurVein => ('E', ConsoleColor.Yellow),
        NodeType.OilSeep => ('O', ConsoleColor.Black),
        NodeType.OrangeBush => ('L', ConsoleColor.Yellow),
        NodeType.TomatoBush => ('T', ConsoleColor.Red),
        _ => ('?', ConsoleColor.Magenta),
    };

    public static string TerrainName(TerrainType terrain) => terrain switch
    {
        TerrainType.Water => "Água",
        TerrainType.Sand => "Areia",
        TerrainType.Grass => "Grama",
        TerrainType.Rock => "Rocha",
        _ => terrain.ToString(),
    };
}
