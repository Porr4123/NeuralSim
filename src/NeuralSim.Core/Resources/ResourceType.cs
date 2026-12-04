namespace NeuralSim.Core.Resources;

/// <summary>
/// Os itens/recursos que existem no jogo (o que vai para o inventário).
/// O valor numérico é estável e serve de índice (inventários, entradas da rede neural etc.).
/// Laranja e Tomate ainda não têm função: por enquanto só podem ser coletados.
/// </summary>
public enum ResourceType
{
    Wood = 0,
    Stone = 1,
    Metal = 2,
    Sulfur = 3,
    Oil = 4,
    Orange = 5,
    Tomato = 6,
}
